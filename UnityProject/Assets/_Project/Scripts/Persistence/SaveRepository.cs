using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chu2uDungeon.Persistence
{
    /// <summary>
    /// High-level persistence repository orchestrating envelope verification, schema migration,
    /// structural/domain validation, atomic writes, quarantine, and .bak recovery.
    /// </summary>
    public sealed class SaveRepository<TDto> where TDto : class
    {
        private readonly ISaveStorageBackend _storage;
        private readonly SaveMigrationPipeline _migrationPipeline;
        private readonly ISaveValidator<TDto> _validator;
        private readonly string _appVersion;

        public string FormatId { get; }
        public int CurrentSchemaVersion { get; }
        public ISaveStorageBackend Storage => _storage;

        public SaveRepository(
            string formatId,
            int currentSchemaVersion,
            ISaveStorageBackend storage,
            SaveMigrationPipeline migrationPipeline = null,
            ISaveValidator<TDto> validator = null,
            string appVersion = null)
        {
            if (string.IsNullOrWhiteSpace(formatId))
                throw new ArgumentException("formatId cannot be null or whitespace.", nameof(formatId));
            if (currentSchemaVersion < 1)
                throw new ArgumentOutOfRangeException(nameof(currentSchemaVersion), "currentSchemaVersion must be >= 1.");

            FormatId = formatId;
            CurrentSchemaVersion = currentSchemaVersion;
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _migrationPipeline = migrationPipeline ?? new SaveMigrationPipeline(formatId, currentSchemaVersion);

            if (!string.Equals(_migrationPipeline.FormatId, FormatId, StringComparison.Ordinal) ||
                _migrationPipeline.CurrentVersion != CurrentSchemaVersion)
            {
                throw new ArgumentException("Migration pipeline FormatId/CurrentVersion does not match repository.");
            }

            _validator = validator;
            _appVersion = appVersion;
        }

        public SaveWriteResult Save(string slotKey, TDto dto, bool prettyPrint = true)
        {
            if (!SaveSlotKeyValidator.TryValidate(slotKey, out string reason))
                return SaveWriteResult.Fail("InvalidSlotKey", reason);
            if (dto == null)
                return SaveWriteResult.Fail("NullDto", "Cannot save a null DTO.");

            string envelopeJson = ExportPortableJson(dto, prettyPrint);
            return _storage.WriteSlotAtomic(slotKey, envelopeJson);
        }

        public SaveLoadResult<TDto> Load(string slotKey)
        {
            var log = new SaveDiagnosticLog();
            if (!SaveSlotKeyValidator.TryValidate(slotKey, out string reason))
            {
                log.AddError("InvalidSlotKey", reason);
                return SaveLoadResult<TDto>.Failure(SaveLoadStatus.IncompatibleVersion, log);
            }

            SaveStorageReadResult read = _storage.ReadSlot(slotKey);
            if (!read.Found)
            {
                log.AddInfo("SlotNotFound", $"Save slot '{slotKey}' does not exist.");
                return SaveLoadResult<TDto>.NotFound(log);
            }

            if (read.HasPrimary)
            {
                SaveLoadResult<TDto> primaryResult = TryDecodeMigrateValidate(read.PrimaryJson, log);
                if (primaryResult.IsSuccess)
                    return primaryResult;

                // Never quarantine or silently downgrade newer/foreign format files.
                if (primaryResult.Status == SaveLoadStatus.IncompatibleVersion)
                    return primaryResult;

                if (_storage.TryQuarantinePrimary(slotKey, "PrimaryCorrupted", out string quarantineLoc))
                {
                    log.AddWarning(
                        "PrimaryQuarantined",
                        $"Corrupted primary save '{slotKey}' was quarantined to '{quarantineLoc}'.");
                }
            }

            if (read.HasBackup)
            {
                var backupLog = new SaveDiagnosticLog();
                SaveLoadResult<TDto> backupResult = TryDecodeMigrateValidate(read.BackupJson, backupLog);
                MergeDiagnostics(log, backupLog);

                if (backupResult.IsSuccess)
                {
                    log.AddWarning("RecoveredFromBackup", $"Recovered slot '{slotKey}' from .bak backup.");
                    return new SaveLoadResult<TDto>(
                        SaveLoadStatus.RecoveredFromBackup,
                        backupResult.Value,
                        log,
                        backupResult.WasMigrated,
                        backupResult.SourceSchemaVersion,
                        backupResult.LoadedSchemaVersion);
                }
            }

            log.AddError("UnrecoverableSave", $"Save slot '{slotKey}' and its backup are corrupted or unreadable.");
            return SaveLoadResult<TDto>.Failure(SaveLoadStatus.Corrupted, log);
        }

        public string ExportPortableJson(TDto dto, bool prettyPrint = true)
        {
            if (dto == null)
                throw new ArgumentNullException(nameof(dto));

            string payloadJson = JsonUtility.ToJson(dto, prettyPrint);
            SaveEnvelope envelope = SaveEnvelopeCodec.Wrap(FormatId, CurrentSchemaVersion, payloadJson, _appVersion);
            return SaveEnvelopeCodec.SerializeEnvelope(envelope, prettyPrint);
        }

        public SaveLoadResult<TDto> LoadFromRawEnvelopeJson(string rawEnvelopeJson)
        {
            var log = new SaveDiagnosticLog();
            return TryDecodeMigrateValidate(rawEnvelopeJson, log);
        }

        public bool Delete(string slotKey, bool includeBackup = true)
        {
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;
            return _storage.DeleteSlot(slotKey, includeBackup);
        }

        public IReadOnlyList<string> ListSlotKeys()
        {
            return _storage.ListSlotKeys();
        }

        private SaveLoadResult<TDto> TryDecodeMigrateValidate(string rawEnvelopeJson, SaveDiagnosticLog log)
        {
            if (!SaveEnvelopeCodec.TryParseAndVerify(
                    rawEnvelopeJson,
                    FormatId,
                    out SaveEnvelope envelope,
                    out SaveLoadStatus envelopeFail,
                    log))
            {
                return SaveLoadResult<TDto>.Failure(envelopeFail, log, envelope?.schemaVersion ?? 0);
            }

            if (!_migrationPipeline.TryMigrate(
                    envelope.schemaVersion,
                    envelope.payloadJson,
                    out string migratedPayloadJson,
                    out bool wasMigrated,
                    out SaveLoadStatus migrationFail,
                    log))
            {
                return SaveLoadResult<TDto>.Failure(migrationFail, log, envelope.schemaVersion);
            }

            TDto dto;
            try
            {
                dto = JsonUtility.FromJson<TDto>(migratedPayloadJson);
            }
            catch (Exception ex)
            {
                log.AddError("PayloadDeserializationError", $"Failed to deserialize payload DTO: {ex.Message}");
                return SaveLoadResult<TDto>.Failure(SaveLoadStatus.Corrupted, log, envelope.schemaVersion);
            }

            if (dto == null)
            {
                log.AddError("PayloadNull", "Deserialized payload DTO was null.");
                return SaveLoadResult<TDto>.Failure(SaveLoadStatus.Corrupted, log, envelope.schemaVersion);
            }

            if (_validator != null && !_validator.ValidateAndSanitize(dto, log))
            {
                log.AddError("ValidationRejected", "DTO validator rejected the loaded save data.");
                return SaveLoadResult<TDto>.Failure(SaveLoadStatus.Corrupted, log, envelope.schemaVersion);
            }

            SaveLoadStatus status = log.HasWarnings
                ? SaveLoadStatus.LoadedWithWarnings
                : SaveLoadStatus.Success;

            return new SaveLoadResult<TDto>(
                status,
                dto,
                log,
                wasMigrated,
                envelope.schemaVersion,
                CurrentSchemaVersion);
        }

        private static void MergeDiagnostics(SaveDiagnosticLog target, SaveDiagnosticLog source)
        {
            if (source == null)
                return;

            for (int i = 0; i < source.Entries.Count; i++)
            {
                SaveDiagnosticEntry entry = source.Entries[i];
                switch (entry.Severity)
                {
                    case SaveDiagnosticSeverity.Info:
                        target.AddInfo(entry.Code, entry.Message);
                        break;
                    case SaveDiagnosticSeverity.Warning:
                        target.AddWarning(entry.Code, entry.Message);
                        break;
                    case SaveDiagnosticSeverity.Error:
                        target.AddError(entry.Code, entry.Message);
                        break;
                }
            }
        }
    }
}
