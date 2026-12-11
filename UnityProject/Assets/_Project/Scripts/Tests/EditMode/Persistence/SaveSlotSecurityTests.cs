using System;
using System.IO;
using Chu2uDungeon.Persistence;
using NUnit.Framework;

namespace Chu2uDungeon.Tests.EditMode.Persistence
{
    public class SaveSlotSecurityTests
    {
        private static readonly string[] InvalidKeys =
        {
            null,
            "",
            "   ",
            ".",
            "..",
            "../evil",
            "..\\evil",
            "sub/slot",
            "sub\\slot",
            "slot:name",
            "slot*name",
            "slot?name",
            "slot\"name",
            "slot<name>",
            "slot|name",
            ".hidden",
            "-leadingdash",
            "_leadingunderscore",
            "CON",
            "nul",
            "COM1",
            "slot with spaces",
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" // 65 chars (> 64)
        };

        [Test]
        public void InvalidSlotKeys_AreStrictlyRejectedAcrossValidatorBackendAndRepository()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "chu2u_sec_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                var disk = new FileAtomicSaveStorage(tempDir);
                var repo = new SaveRepository<SandboxLayoutDtoV1>(
                    SandboxSaveFormats.LayoutFormatId,
                    SandboxSaveFormats.CurrentLayoutSchemaVersion,
                    disk);
                var dto = new SandboxLayoutDtoV1 { layoutName = "SecurityTest" };

                foreach (string key in InvalidKeys)
                {
                    Assert.IsFalse(SaveSlotKeyValidator.IsValid(key), $"Expected key '{key}' to be rejected.");

                    SaveWriteResult writeRes = repo.Save(key, dto);
                    Assert.IsFalse(writeRes.Success, $"Save should reject unsafe key '{key}'.");
                    Assert.AreEqual("InvalidSlotKey", writeRes.ErrorCode);

                    SaveLoadResult<SandboxLayoutDtoV1> loadRes = repo.Load(key);
                    Assert.IsFalse(loadRes.IsSuccess, $"Load should reject unsafe key '{key}'.");
                    Assert.IsTrue(loadRes.Diagnostics.ContainsCode("InvalidSlotKey"));

                    Assert.Throws<ArgumentException>(() => disk.ReadSlot(key));
                }

                // Ensure no files were ever created on disk
                Assert.IsFalse(Directory.Exists(tempDir));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void ValidSlotKeysAndSanitizer_ProduceSafeWhitelistKeys()
        {
            Assert.IsTrue(SaveSlotKeyValidator.IsValid("Party_Showcase-01"));
            Assert.IsTrue(SaveSlotKeyValidator.IsValid("a"));

            string sanitizedCn = SaveSlotKeyValidator.SanitizeToSlotKey("全员大合照 01", "layout");
            Assert.IsTrue(SaveSlotKeyValidator.IsValid(sanitizedCn));
            Assert.IsTrue(sanitizedCn.StartsWith("01_"));

            string sanitizedTraversal = SaveSlotKeyValidator.SanitizeToSlotKey("../../evil.json", "layout");
            Assert.IsTrue(SaveSlotKeyValidator.IsValid(sanitizedTraversal));
            Assert.IsFalse(sanitizedTraversal.Contains(".."));
            Assert.IsFalse(sanitizedTraversal.Contains("/"));
        }
    }
}
