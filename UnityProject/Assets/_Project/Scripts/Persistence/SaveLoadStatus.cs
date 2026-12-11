using System;
using System.Collections.Generic;
using System.Text;

namespace Chu2uDungeon.Persistence
{
    public enum SaveLoadStatus
    {
        Success = 0,
        LoadedWithWarnings = 1,
        RecoveredFromBackup = 2,
        NotFound = 3,
        Corrupted = 4,
        IncompatibleVersion = 5
    }

    public enum SaveDiagnosticSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    [Serializable]
    public sealed class SaveDiagnosticEntry
    {
        public SaveDiagnosticSeverity Severity { get; }
        public string Code { get; }
        public string Message { get; }

        public SaveDiagnosticEntry(SaveDiagnosticSeverity severity, string code, string message)
        {
            Severity = severity;
            Code = code ?? string.Empty;
            Message = message ?? string.Empty;
        }

        public override string ToString()
        {
            return $"[{Severity}:{Code}] {Message}";
        }
    }

    public sealed class SaveDiagnosticLog
    {
        private readonly List<SaveDiagnosticEntry> _entries = new List<SaveDiagnosticEntry>();

        public IReadOnlyList<SaveDiagnosticEntry> Entries => _entries;
        public bool HasWarnings { get; private set; }
        public bool HasErrors { get; private set; }

        public void AddInfo(string code, string message)
        {
            _entries.Add(new SaveDiagnosticEntry(SaveDiagnosticSeverity.Info, code, message));
        }

        public void AddWarning(string code, string message)
        {
            HasWarnings = true;
            _entries.Add(new SaveDiagnosticEntry(SaveDiagnosticSeverity.Warning, code, message));
        }

        public void AddError(string code, string message)
        {
            HasErrors = true;
            _entries.Add(new SaveDiagnosticEntry(SaveDiagnosticSeverity.Error, code, message));
        }

        public bool ContainsCode(string code)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].Code, code, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public string BuildSummary(SaveDiagnosticSeverity minSeverity = SaveDiagnosticSeverity.Warning)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Severity < minSeverity)
                    continue;
                if (sb.Length > 0)
                    sb.AppendLine();
                sb.Append(_entries[i].Message);
            }
            return sb.ToString();
        }
    }

    public sealed class SaveLoadResult<T>
    {
        public SaveLoadStatus Status { get; }
        public T Value { get; }
        public bool WasMigrated { get; }
        public int SourceSchemaVersion { get; }
        public int LoadedSchemaVersion { get; }
        public SaveDiagnosticLog Diagnostics { get; }

        public bool IsSuccess =>
            Status == SaveLoadStatus.Success ||
            Status == SaveLoadStatus.LoadedWithWarnings ||
            Status == SaveLoadStatus.RecoveredFromBackup;

        public bool HasWarnings =>
            Status == SaveLoadStatus.LoadedWithWarnings ||
            (Diagnostics != null && Diagnostics.HasWarnings);

        public SaveLoadResult(
            SaveLoadStatus status,
            T value,
            SaveDiagnosticLog diagnostics,
            bool wasMigrated = false,
            int sourceSchemaVersion = 0,
            int loadedSchemaVersion = 0)
        {
            Status = status;
            Value = value;
            Diagnostics = diagnostics ?? new SaveDiagnosticLog();
            WasMigrated = wasMigrated;
            SourceSchemaVersion = sourceSchemaVersion;
            LoadedSchemaVersion = loadedSchemaVersion;
        }

        public static SaveLoadResult<T> NotFound(SaveDiagnosticLog log = null)
        {
            return new SaveLoadResult<T>(SaveLoadStatus.NotFound, default, log);
        }

        public static SaveLoadResult<T> Failure(SaveLoadStatus status, SaveDiagnosticLog log = null, int sourceVersion = 0)
        {
            return new SaveLoadResult<T>(status, default, log, false, sourceVersion, 0);
        }
    }

    public readonly struct SaveWriteResult
    {
        public bool Success { get; }
        public string ErrorCode { get; }
        public string ErrorMessage { get; }
        public string ResolvedLocation { get; }

        public SaveWriteResult(bool success, string errorCode, string errorMessage, string resolvedLocation)
        {
            Success = success;
            ErrorCode = errorCode ?? string.Empty;
            ErrorMessage = errorMessage ?? string.Empty;
            ResolvedLocation = resolvedLocation ?? string.Empty;
        }

        public static SaveWriteResult Ok(string resolvedLocation = "")
        {
            return new SaveWriteResult(true, string.Empty, string.Empty, resolvedLocation);
        }

        public static SaveWriteResult Fail(string errorCode, string errorMessage, string resolvedLocation = "")
        {
            return new SaveWriteResult(false, errorCode, errorMessage, resolvedLocation);
        }
    }
}
