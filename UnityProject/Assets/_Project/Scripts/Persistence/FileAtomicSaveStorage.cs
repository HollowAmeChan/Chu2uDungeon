using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Chu2uDungeon.Persistence
{
    /// <summary>
    /// Desktop / Editor atomic disk backend:
    /// 1) Write .tmp and flush; 2) Read-back verify; 3) Rotate existing primary to .bak; 4) Atomically replace primary.
    /// Corrupt primary files are moved into Quarantine/ rather than silently deleted.
    /// </summary>
    public sealed class FileAtomicSaveStorage : ISaveStorageBackend
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        private readonly string _rootDirectory;
        private readonly string _rootPrefixWithSep;

        public string RootDirectory => _rootDirectory;
        public string QuarantineDirectory { get; }

        public FileAtomicSaveStorage(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("Root directory cannot be null or whitespace.", nameof(rootDirectory));

            _rootDirectory = Path.GetFullPath(rootDirectory);
            _rootPrefixWithSep = _rootDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                 + Path.DirectorySeparatorChar;
            QuarantineDirectory = Path.Combine(_rootDirectory, "Quarantine");
        }

        public bool Exists(string slotKey)
        {
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;

            string primaryPath = ResolveSafeSlotPath(slotKey, ".json");
            string backupPath = ResolveSafeSlotPath(slotKey, ".json.bak");
            return File.Exists(primaryPath) || File.Exists(backupPath);
        }

        public SaveStorageReadResult ReadSlot(string slotKey)
        {
            SaveSlotKeyValidator.ValidateOrThrow(slotKey);

            string primaryPath = ResolveSafeSlotPath(slotKey, ".json");
            string backupPath = ResolveSafeSlotPath(slotKey, ".json.bak");

            string primaryJson = File.Exists(primaryPath) ? SafeReadAllText(primaryPath) : null;
            string backupJson = File.Exists(backupPath) ? SafeReadAllText(backupPath) : null;

            bool found = File.Exists(primaryPath) || File.Exists(backupPath);
            return new SaveStorageReadResult(found, primaryJson, backupJson);
        }

        public SaveWriteResult WriteSlotAtomic(string slotKey, string envelopeJson)
        {
            if (!SaveSlotKeyValidator.TryValidate(slotKey, out string reason))
                return SaveWriteResult.Fail("InvalidSlotKey", reason);

            if (envelopeJson == null)
                return SaveWriteResult.Fail("NullEnvelope", "Envelope JSON cannot be null.");

            string primaryPath = ResolveSafeSlotPath(slotKey, ".json");
            string tmpPath = ResolveSafeSlotPath(slotKey, ".json.tmp");
            string bakPath = ResolveSafeSlotPath(slotKey, ".json.bak");

            try
            {
                Directory.CreateDirectory(_rootDirectory);

                byte[] expectedBytes = Utf8NoBom.GetBytes(envelopeJson);
                using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(expectedBytes, 0, expectedBytes.Length);
                    fs.Flush(flushToDisk: true);
                }

                // Step 2: Read-back verification of .tmp file length and exact content.
                var info = new FileInfo(tmpPath);
                if (!info.Exists || info.Length != expectedBytes.Length)
                    return SaveWriteResult.Fail("TempVerifyFailed", "Temporary save file length mismatch after flush.", primaryPath);

                string readBack = File.ReadAllText(tmpPath, Utf8NoBom);
                if (!string.Equals(readBack, envelopeJson, StringComparison.Ordinal))
                    return SaveWriteResult.Fail("TempVerifyFailed", "Temporary save file content mismatch after flush.", primaryPath);

                // Step 3 & 4: Rotate primary -> .bak and atomically swap .tmp -> primary.
                if (File.Exists(primaryPath))
                {
                    try
                    {
                        File.Replace(tmpPath, primaryPath, bakPath, ignoreMetadataErrors: true);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(primaryPath, bakPath, overwrite: true);
                        File.Delete(primaryPath);
                        File.Move(tmpPath, primaryPath);
                    }
                }
                else
                {
                    File.Move(tmpPath, primaryPath);
                }

                return SaveWriteResult.Ok(primaryPath);
            }
            catch (Exception ex)
            {
                return SaveWriteResult.Fail("WriteFailed", $"Atomic save write failed: {ex.Message}", primaryPath);
            }
            finally
            {
                TryDeleteSilent(tmpPath);
            }
        }

        public bool TryQuarantinePrimary(string slotKey, string reasonTag, out string quarantineLocation)
        {
            quarantineLocation = string.Empty;
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;

            string primaryPath = ResolveSafeSlotPath(slotKey, ".json");
            if (!File.Exists(primaryPath))
                return false;

            try
            {
                Directory.CreateDirectory(QuarantineDirectory);
                string timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
                string suffix = Guid.NewGuid().ToString("N").Substring(0, 6);
                string fileName = $"{slotKey}_{timestamp}_{suffix}.corrupt.json";
                string destPath = Path.GetFullPath(Path.Combine(QuarantineDirectory, fileName));

                if (!destPath.StartsWith(_rootPrefixWithSep, StringComparison.OrdinalIgnoreCase))
                    return false;

                File.Move(primaryPath, destPath);
                quarantineLocation = destPath;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool DeleteSlot(string slotKey, bool includeBackup = true)
        {
            if (!SaveSlotKeyValidator.IsValid(slotKey))
                return false;

            bool deletedAny = false;
            string primaryPath = ResolveSafeSlotPath(slotKey, ".json");
            string tmpPath = ResolveSafeSlotPath(slotKey, ".json.tmp");
            string bakPath = ResolveSafeSlotPath(slotKey, ".json.bak");

            if (File.Exists(primaryPath))
            {
                File.Delete(primaryPath);
                deletedAny = true;
            }

            TryDeleteSilent(tmpPath);

            if (includeBackup && File.Exists(bakPath))
            {
                File.Delete(bakPath);
                deletedAny = true;
            }

            return deletedAny;
        }

        public IReadOnlyList<string> ListSlotKeys()
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(_rootDirectory))
                return Array.Empty<string>();

            foreach (string file in Directory.GetFiles(_rootDirectory, "*.json", SearchOption.TopDirectoryOnly))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (SaveSlotKeyValidator.IsValid(name))
                    keys.Add(name);
            }

            foreach (string file in Directory.GetFiles(_rootDirectory, "*.json.bak", SearchOption.TopDirectoryOnly))
            {
                string fileName = Path.GetFileName(file);
                if (fileName.EndsWith(".json.bak", StringComparison.OrdinalIgnoreCase))
                {
                    string name = fileName.Substring(0, fileName.Length - ".json.bak".Length);
                    if (SaveSlotKeyValidator.IsValid(name))
                        keys.Add(name);
                }
            }

            var list = new List<string>(keys);
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public string GetPrimaryFilePath(string slotKey) => ResolveSafeSlotPath(slotKey, ".json");
        public string GetBackupFilePath(string slotKey) => ResolveSafeSlotPath(slotKey, ".json.bak");

        private string ResolveSafeSlotPath(string slotKey, string extension)
        {
            SaveSlotKeyValidator.ValidateOrThrow(slotKey);
            string fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, slotKey + extension));
            if (!fullPath.StartsWith(_rootPrefixWithSep, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException($"Resolved path escapes save root: {fullPath}");
            return fullPath;
        }

        private static string SafeReadAllText(string path)
        {
            try
            {
                return File.ReadAllText(path, Utf8NoBom);
            }
            catch
            {
                return null;
            }
        }

        private static void TryDeleteSilent(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Best-effort cleanup of temp artifact.
            }
        }
    }
}
