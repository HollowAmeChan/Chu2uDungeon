using System.Collections.Generic;

namespace Chu2uDungeon.Persistence
{
    public readonly struct SaveStorageReadResult
    {
        public bool Found { get; }
        public string PrimaryJson { get; }
        public string BackupJson { get; }

        public bool HasPrimary => !string.IsNullOrEmpty(PrimaryJson);
        public bool HasBackup => !string.IsNullOrEmpty(BackupJson);

        public SaveStorageReadResult(bool found, string primaryJson, string backupJson)
        {
            Found = found;
            PrimaryJson = primaryJson;
            BackupJson = backupJson;
        }

        public static SaveStorageReadResult NotFoundResult => new SaveStorageReadResult(false, null, null);
    }

    public interface ISaveStorageBackend
    {
        bool Exists(string slotKey);
        SaveStorageReadResult ReadSlot(string slotKey);
        SaveWriteResult WriteSlotAtomic(string slotKey, string envelopeJson);
        bool TryQuarantinePrimary(string slotKey, string reasonTag, out string quarantineLocation);
        bool DeleteSlot(string slotKey, bool includeBackup = true);
        IReadOnlyList<string> ListSlotKeys();
    }
}
