using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Chu2uDungeon.Persistence
{
    public interface ISaveKvStore
    {
        bool HasKey(string key);
        string GetString(string key, string defaultValue = "");
        void SetString(string key, string value);
        void DeleteKey(string key);
        void Save();
    }

    public sealed class PlayerPrefsKvStore : ISaveKvStore
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public string GetString(string key, string defaultValue = "") => PlayerPrefs.GetString(key, defaultValue);
        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
        public void Save() => PlayerPrefs.Save();
    }

    public sealed class InMemoryKvStore : ISaveKvStore
    {
        private readonly Dictionary<string, string> _store = new Dictionary<string, string>(StringComparer.Ordinal);

        public bool HasKey(string key) => _store.ContainsKey(key);
        public string GetString(string key, string defaultValue = "") =>
            _store.TryGetValue(key, out string value) ? value : defaultValue;
        public void SetString(string key, string value) => _store[key] = value ?? string.Empty;
        public void DeleteKey(string key) => _store.Remove(key);
        public void Save() { }
    }

    /// <summary>
    /// WebGL2-compatible KV backend preserving primary + backup slots and quarantined snapshots.
    /// </summary>
    public sealed class WebGlSaveStorage : ISaveStorageBackend
    {
        [Serializable]
        private sealed class KeyIndexWrapper
        {
            public List<string> keys = new List<string>();
        }

        private readonly ISaveKvStore _kv;
        private readonly string _namespacePrefix;

        public WebGlSaveStorage(string namespacePrefix = "Chu2uSave", ISaveKvStore kvStore = null)
        {
            if (string.IsNullOrWhiteSpace(namespacePrefix))
                throw new ArgumentException("namespacePrefix cannot be empty.", nameof(namespacePrefix));

            _namespacePrefix = namespacePrefix.Trim();
            _kv = kvStore ?? new PlayerPrefsKvStore();
        }

        public bool Exists(string slotKey)
        {
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;
            return _kv.HasKey(PrimaryKey(slotKey)) || _kv.HasKey(BackupKey(slotKey));
        }

        public SaveStorageReadResult ReadSlot(string slotKey)
        {
            SaveSlotKeyValidator.ValidateOrThrow(slotKey);
            string pKey = PrimaryKey(slotKey);
            string bKey = BackupKey(slotKey);

            bool hasP = _kv.HasKey(pKey);
            bool hasB = _kv.HasKey(bKey);
            if (!hasP && !hasB)
                return SaveStorageReadResult.NotFoundResult;

            string primary = hasP ? _kv.GetString(pKey, null) : null;
            string backup = hasB ? _kv.GetString(bKey, null) : null;
            return new SaveStorageReadResult(true, primary, backup);
        }

        public SaveWriteResult WriteSlotAtomic(string slotKey, string envelopeJson)
        {
            if (!SaveSlotKeyValidator.TryValidate(slotKey, out string reason))
                return SaveWriteResult.Fail("InvalidSlotKey", reason);
            if (envelopeJson == null)
                return SaveWriteResult.Fail("NullEnvelope", "Envelope JSON cannot be null.");

            string pKey = PrimaryKey(slotKey);
            string bKey = BackupKey(slotKey);

            try
            {
                if (_kv.HasKey(pKey))
                {
                    string existing = _kv.GetString(pKey, string.Empty);
                    if (!string.IsNullOrEmpty(existing))
                        _kv.SetString(bKey, existing);
                }

                _kv.SetString(pKey, envelopeJson);
                RegisterSlotKey(slotKey);
                _kv.Save();
                return SaveWriteResult.Ok(pKey);
            }
            catch (Exception ex)
            {
                return SaveWriteResult.Fail("WebGlWriteFailed", $"KV storage write failed: {ex.Message}", pKey);
            }
        }

        public bool TryQuarantinePrimary(string slotKey, string reasonTag, out string quarantineLocation)
        {
            quarantineLocation = string.Empty;
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;

            string pKey = PrimaryKey(slotKey);
            if (!_kv.HasKey(pKey))
                return false;

            string raw = _kv.GetString(pKey, string.Empty);
            string qKey = $"{_namespacePrefix}.quarantine.{slotKey}.{DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture)}";
            _kv.SetString(qKey, raw);
            _kv.DeleteKey(pKey);
            _kv.Save();
            quarantineLocation = qKey;
            return true;
        }

        public bool DeleteSlot(string slotKey, bool includeBackup = true)
        {
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;

            bool removed = false;
            string pKey = PrimaryKey(slotKey);
            string bKey = BackupKey(slotKey);

            if (_kv.HasKey(pKey))
            {
                _kv.DeleteKey(pKey);
                removed = true;
            }

            if (includeBackup && _kv.HasKey(bKey))
            {
                _kv.DeleteKey(bKey);
                removed = true;
            }

            if (!Exists(slotKey))
                UnregisterSlotKey(slotKey);

            _kv.Save();
            return removed;
        }

        public IReadOnlyList<string> ListSlotKeys()
        {
            KeyIndexWrapper index = LoadIndex();
            var result = new List<string>();
            for (int i = 0; i < index.keys.Count; i++)
            {
                string key = index.keys[i];
                if (SaveSlotKeyValidator.IsValid(key) && Exists(key))
                    result.Add(key);
            }
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        private string PrimaryKey(string slotKey) => $"{_namespacePrefix}.{slotKey}.primary";
        private string BackupKey(string slotKey) => $"{_namespacePrefix}.{slotKey}.bak";
        private string IndexKey => $"{_namespacePrefix}.slot_index";

        private KeyIndexWrapper LoadIndex()
        {
            if (!_kv.HasKey(IndexKey))
                return new KeyIndexWrapper();

            string raw = _kv.GetString(IndexKey, string.Empty);
            if (string.IsNullOrWhiteSpace(raw))
                return new KeyIndexWrapper();

            try
            {
                return JsonUtility.FromJson<KeyIndexWrapper>(raw) ?? new KeyIndexWrapper();
            }
            catch
            {
                return new KeyIndexWrapper();
            }
        }

        private void RegisterSlotKey(string slotKey)
        {
            KeyIndexWrapper index = LoadIndex();
            for (int i = 0; i < index.keys.Count; i++)
            {
                if (string.Equals(index.keys[i], slotKey, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            index.keys.Add(slotKey);
            _kv.SetString(IndexKey, JsonUtility.ToJson(index, false));
        }

        private void UnregisterSlotKey(string slotKey)
        {
            KeyIndexWrapper index = LoadIndex();
            int removed = index.keys.RemoveAll(k => string.Equals(k, slotKey, StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
                _kv.SetString(IndexKey, JsonUtility.ToJson(index, false));
        }
    }
}
