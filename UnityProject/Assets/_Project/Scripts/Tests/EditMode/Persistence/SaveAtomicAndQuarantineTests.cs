using System;
using System.IO;
using Chu2uDungeon.Persistence;
using NUnit.Framework;

namespace Chu2uDungeon.Tests.EditMode.Persistence
{
    public class SaveAtomicAndQuarantineTests
    {
        [Test]
        public void TruncatedPrimary_QuarantinesCorruptFileAndRecoversFromBackup()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "chu2u_quarantine_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                var disk = new FileAtomicSaveStorage(tempDir);
                var repo = new SaveRepository<SandboxLayoutDtoV1>(
                    SandboxSaveFormats.LayoutFormatId,
                    SandboxSaveFormats.CurrentLayoutSchemaVersion,
                    disk);

                var layoutA = new SandboxLayoutDtoV1
                {
                    layoutName = "Version_A",
                    gridSnapMode = 1
                };
                layoutA.actors.Add(new SandboxActorRecordDto { instanceId = "a1", actorId = "Chu2u", localX = -2f, localZ = 1f });

                var layoutB = new SandboxLayoutDtoV1
                {
                    layoutName = "Version_B",
                    gridSnapMode = 2
                };
                layoutB.actors.Add(new SandboxActorRecordDto { instanceId = "b1", actorId = "Sumire", localX = 3f, localZ = -1f });

                Assert.IsTrue(repo.Save("showcase", layoutA).Success);
                Assert.IsTrue(repo.Save("showcase", layoutB).Success);

                string primaryPath = disk.GetPrimaryFilePath("showcase");
                string backupPath = disk.GetBackupFilePath("showcase");
                Assert.IsTrue(File.Exists(primaryPath));
                Assert.IsTrue(File.Exists(backupPath));

                // Simulate power-loss truncation of primary file
                string rawPrimary = File.ReadAllText(primaryPath);
                string truncated = rawPrimary.Substring(0, rawPrimary.Length / 2);
                File.WriteAllText(primaryPath, truncated);

                SaveLoadResult<SandboxLayoutDtoV1> recovered = repo.Load("showcase");
                Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, recovered.Status);
                Assert.IsTrue(recovered.IsSuccess);
                Assert.IsNotNull(recovered.Value);
                Assert.AreEqual("Version_A", recovered.Value.layoutName);
                Assert.AreEqual(1, recovered.Value.actors.Count);
                Assert.AreEqual("Chu2u", recovered.Value.actors[0].actorId);

                Assert.IsTrue(Directory.Exists(disk.QuarantineDirectory));
                string[] quarantinedFiles = Directory.GetFiles(disk.QuarantineDirectory, "*.corrupt.json");
                Assert.AreEqual(1, quarantinedFiles.Length);
                Assert.AreEqual(truncated, File.ReadAllText(quarantinedFiles[0]));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void BothPrimaryAndBackupCorrupted_QuarantinesPrimaryAndReturnsCorrupted()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "chu2u_both_corrupt_" + Guid.NewGuid().ToString("N"));
            try
            {
                var disk = new FileAtomicSaveStorage(tempDir);
                var repo = new SaveRepository<SandboxLayoutDtoV1>(
                    SandboxSaveFormats.LayoutFormatId,
                    SandboxSaveFormats.CurrentLayoutSchemaVersion,
                    disk);

                Assert.IsTrue(repo.Save("broken_slot", new SandboxLayoutDtoV1 { layoutName = "First" }).Success);
                Assert.IsTrue(repo.Save("broken_slot", new SandboxLayoutDtoV1 { layoutName = "Second" }).Success);

                File.WriteAllText(disk.GetPrimaryFilePath("broken_slot"), "{corrupt primary");
                File.WriteAllText(disk.GetBackupFilePath("broken_slot"), "{corrupt backup");

                SaveLoadResult<SandboxLayoutDtoV1> result = repo.Load("broken_slot");
                Assert.AreEqual(SaveLoadStatus.Corrupted, result.Status);
                Assert.IsFalse(result.IsSuccess);
                Assert.AreEqual(1, Directory.GetFiles(disk.QuarantineDirectory, "*.corrupt.json").Length);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void WebGlKvStorage_RotatesBackupAndRecoversFromCorruption()
        {
            var kv = new InMemoryKvStore();
            var webgl = new WebGlSaveStorage("UnitTestWebGl", kv);
            var repo = new SaveRepository<SandboxLayoutDtoV1>(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                webgl);

            Assert.IsTrue(repo.Save("stage1", new SandboxLayoutDtoV1 { layoutName = "WebGL_V1" }).Success);
            Assert.IsTrue(repo.Save("stage1", new SandboxLayoutDtoV1 { layoutName = "WebGL_V2" }).Success);

            // Corrupt primary key in KV store
            kv.SetString("UnitTestWebGl.stage1.primary", "{\"magic\":\"CHU2U_SAVE\",\"broken\":");

            SaveLoadResult<SandboxLayoutDtoV1> recovered = repo.Load("stage1");
            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, recovered.Status);
            Assert.AreEqual("WebGL_V1", recovered.Value.layoutName);
        }
    }
}
