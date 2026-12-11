using System;
using System.Collections.Generic;
using System.Globalization;

namespace Chu2uDungeon.Persistence
{
    /// <summary>
    /// Zero-IO in-memory backend for fast EditMode unit tests with full primary/.bak/quarantine semantics.
    /// </summary>
    public sealed class InMemorySaveStorage : ISaveStorageBackend
    {
        private readonly Dictionary<string, string> _primary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _backup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _quarantine = new Dictionary<string, string>(StringComparer.Ordinal);

        public IReadOnlyDictionary<string, string> QuarantinedEntries => _quarantine;

        public bool Exists(string slotKey)
        {
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;
            return _primary.ContainsKey(slotKey) || _backup.ContainsKey(slotKey);
        }

        public SaveStorageReadResult ReadSlot(string slotKey)
        {
            SaveSlotKeyValidator.ValidateOrThrow(slotKey);
            bool hasP = _primary.TryGetValue(slotKey, out string primary);
            bool hasB = _backup.TryGetValue(slotKey, out string backup);
            if (!hasP && !hasB)
                return SaveStorageReadResult.NotFoundResult;
            return new SaveStorageReadResult(true, primary, backup);
        }

        public SaveWriteResult WriteSlotAtomic(string slotKey, string envelopeJson)
        {
            if (!SaveSlotKeyValidator.TryValidate(slotKey, out string reason))
                return SaveWriteResult.Fail("InvalidSlotKey", reason);
            if (envelopeJson == null)
                return SaveWriteResult.Fail("NullEnvelope", "Envelope JSON cannot be null.");

            if (_primary.TryGetValue(slotKey, out string previous) && previous != null)
                _backup[slotKey] = previous;

            _primary[slotKey] = envelopeJson;
            return SaveWriteResult.Ok($"mem://{slotKey}");
        }

        public bool TryQuarantinePrimary(string slotKey, string reasonTag, out string quarantineLocation)
        {
            quarantineLocation = string.Empty;
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;
            if (!_primary.TryGetValue(slotKey, out string corruptData))
                return false;

            string key = $"{slotKey}_{DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture)}_{_quarantine.Count}.corrupt.json";
            _quarantine[key] = corruptData;
            _primary.Remove(slotKey);
            quarantineLocation = key;
            return true;
        }

        public bool DeleteSlot(string slotKey, bool includeBackup = true)
        {
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;

            bool removed = _primary.Remove(slotKey);
            if (includeBackup)
                removed |= _backup.Remove(slotKey);
            return removed;
        }

        public IReadOnlyList<string> ListSlotKeys()
        {
            var keys = new HashSet<string>(_primary.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (string key in _backup.Keys)
                keys.Add(key);
            var list = new List<string>(keys);
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public void CorruptPrimaryForTest(string slotKey, string rawCorruptJson)
        {
            SaveSlotKeyValidator.ValidateOrThrow(slotKey);
            _primary[slotKey] = rawCorruptJson;
        }

        public string GetRawPrimaryForTest(string slotKey)
        {
            return _primary.TryGetValue(slotKey, out string val) ? val : null;
        }

        public string GetRawBackupForTest(string slotKey)
        {
            return _backup.TryGetValue(slotKey, out string val) ? val : null;
        }
    }
}
