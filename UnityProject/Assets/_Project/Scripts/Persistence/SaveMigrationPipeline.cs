using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Persistence
{
    /// <summary>
    /// Validates contiguous schema migration steps at construction time and upgrades older payloads step by step.
    /// </summary>
    public sealed class SaveMigrationPipeline
    {
        private readonly Dictionary<int, ISaveMigrationStep> _stepsByFromVersion = new Dictionary<int, ISaveMigrationStep>();

        public string FormatId { get; }
        public int CurrentVersion { get; }

        public SaveMigrationPipeline(string formatId, int currentVersion, IEnumerable<ISaveMigrationStep> steps = null)
        {
            if (string.IsNullOrWhiteSpace(formatId))
                throw new ArgumentException("formatId cannot be null or whitespace.", nameof(formatId));
            if (currentVersion < 1)
                throw new ArgumentOutOfRangeException(nameof(currentVersion), "currentVersion must be >= 1.");

            FormatId = formatId;
            CurrentVersion = currentVersion;

            if (steps != null)
            {
                foreach (ISaveMigrationStep step in steps)
                {
                    if (step == null)
                        throw new ArgumentException("Migration step cannot be null.", nameof(steps));
                    if (!string.Equals(step.FormatId, FormatId, StringComparison.Ordinal))
                        throw new ArgumentException($"Migration step formatId '{step.FormatId}' does not match pipeline '{FormatId}'.");
                    if (step.FromVersion < 1)
                        throw new ArgumentException($"Migration step FromVersion must be >= 1 (got {step.FromVersion}).");
                    if (step.ToVersion != step.FromVersion + 1)
                        throw new ArgumentException($"Migration step {step.FromVersion}->{step.ToVersion} is non-sequential; ToVersion must equal FromVersion + 1.");
                    if (step.ToVersion > CurrentVersion)
                        throw new ArgumentException($"Migration step target version {step.ToVersion} exceeds CurrentVersion {CurrentVersion}.");
                    if (_stepsByFromVersion.ContainsKey(step.FromVersion))
                        throw new ArgumentException($"Duplicate migration step registered for FromVersion {step.FromVersion}.");

                    _stepsByFromVersion.Add(step.FromVersion, step);
                }
            }

            // Enforce contiguous chain 1 -> 2 -> ... -> CurrentVersion
            for (int v = 1; v < CurrentVersion; v++)
            {
                if (!_stepsByFromVersion.ContainsKey(v))
                {
                    throw new InvalidOperationException(
                        $"Migration chain for '{FormatId}' is incomplete: missing step {v} -> {v + 1} (CurrentVersion={CurrentVersion}).");
                }
            }
        }

        public bool TryMigrate(
            int sourceVersion,
            string payloadJson,
            out string migratedPayloadJson,
            out bool wasMigrated,
            out SaveLoadStatus failureStatus,
            SaveDiagnosticLog log = null)
        {
            migratedPayloadJson = payloadJson;
            wasMigrated = false;
            failureStatus = SaveLoadStatus.Success;

            if (sourceVersion < 1)
            {
                failureStatus = SaveLoadStatus.Corrupted;
                log?.AddError("InvalidSchemaVersion", $"Schema version {sourceVersion} is invalid.");
                return false;
            }

            if (sourceVersion > CurrentVersion)
            {
                failureStatus = SaveLoadStatus.IncompatibleVersion;
                log?.AddError(
                    "NewerSchemaUnsupported",
                    $"Save schemaVersion {sourceVersion} is newer than supported version {CurrentVersion}.");
                return false;
            }

            if (sourceVersion == CurrentVersion)
                return true;

            string currentJson = payloadJson;
            for (int v = sourceVersion; v < CurrentVersion; v++)
            {
                if (!_stepsByFromVersion.TryGetValue(v, out ISaveMigrationStep step))
                {
                    failureStatus = SaveLoadStatus.IncompatibleVersion;
                    log?.AddError("MissingMigrationStep", $"No migration step from v{v} to v{v + 1}.");
                    return false;
                }

                try
                {
                    currentJson = step.MigratePayloadJson(currentJson, log);
                }
                catch (Exception ex)
                {
                    failureStatus = SaveLoadStatus.Corrupted;
                    log?.AddError("MigrationStepFailed", $"Migration v{v}->v{v + 1} threw an exception: {ex.Message}");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(currentJson))
                {
                    failureStatus = SaveLoadStatus.Corrupted;
                    log?.AddError("MigrationReturnedEmpty", $"Migration v{v}->v{v + 1} returned empty payload.");
                    return false;
                }
            }

            migratedPayloadJson = currentJson;
            wasMigrated = true;
            log?.AddInfo("SchemaMigrated", $"Migrated '{FormatId}' payload from v{sourceVersion} to v{CurrentVersion}.");
            return true;
        }
    }
}
