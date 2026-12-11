using Chu2uDungeon.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace Chu2uDungeon.Tests.EditMode.Persistence
{
    public class SaveEnvelopeAndTamperTests
    {
        private static SaveRepository<SandboxLayoutDtoV1> CreateInMemoryRepo()
        {
            return new SaveRepository<SandboxLayoutDtoV1>(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                new InMemorySaveStorage());
        }

        [Test]
        public void TamperedPayloadSingleChar_ReturnsCorrupted()
        {
            var storage = new InMemorySaveStorage();
            SaveRepository<SandboxLayoutDtoV1> repo = new SaveRepository<SandboxLayoutDtoV1>(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                storage);

            var dto = new SandboxLayoutDtoV1 { layoutName = "Untampered_Stage" };
            Assert.IsTrue(repo.Save("slot_a", dto).Success);

            string raw = storage.GetRawPrimaryForTest("slot_a");
            string tampered = raw.Replace("Untampered_Stage", "Untampered_StagX");
            Assert.AreNotEqual(raw, tampered);

            SaveLoadResult<SandboxLayoutDtoV1> result = repo.LoadFromRawEnvelopeJson(tampered);
            Assert.AreEqual(SaveLoadStatus.Corrupted, result.Status);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(result.Diagnostics.ContainsCode("ChecksumMismatch"));
        }

        [Test]
        public void BrokenMagic_ReturnsIncompatibleVersion()
        {
            SaveRepository<SandboxLayoutDtoV1> repo = CreateInMemoryRepo();
            string validRaw = repo.ExportPortableJson(new SandboxLayoutDtoV1 { layoutName = "MagicTest" });
            string brokenMagic = validRaw.Replace("CHU2U_SAVE", "WRONG_MAGI");

            SaveLoadResult<SandboxLayoutDtoV1> result = repo.LoadFromRawEnvelopeJson(brokenMagic);
            Assert.AreEqual(SaveLoadStatus.IncompatibleVersion, result.Status);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(result.Diagnostics.ContainsCode("InvalidMagic"));
        }

        [Test]
        public void MismatchedFormatId_ReturnsIncompatibleVersion()
        {
            SaveRepository<SandboxLayoutDtoV1> repo = CreateInMemoryRepo();
            SaveEnvelope campaignEnvelope = SaveEnvelopeCodec.Wrap(
                "chu2u.campaign.slot",
                1,
                JsonUtility.ToJson(new SandboxLayoutDtoV1 { layoutName = "WrongFormat" }));

            SaveLoadResult<SandboxLayoutDtoV1> result =
                repo.LoadFromRawEnvelopeJson(SaveEnvelopeCodec.SerializeEnvelope(campaignEnvelope));

            Assert.AreEqual(SaveLoadStatus.IncompatibleVersion, result.Status);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(result.Diagnostics.ContainsCode("FormatIdMismatch"));
        }

        [Test]
        public void TruncatedOrMalformedJson_ReturnsCorrupted()
        {
            SaveRepository<SandboxLayoutDtoV1> repo = CreateInMemoryRepo();

            SaveLoadResult<SandboxLayoutDtoV1> emptyResult = repo.LoadFromRawEnvelopeJson("   ");
            Assert.AreEqual(SaveLoadStatus.Corrupted, emptyResult.Status);

            SaveLoadResult<SandboxLayoutDtoV1> garbageResult = repo.LoadFromRawEnvelopeJson("{ \"magic\": \"CHU2U_SAVE\"");
            Assert.AreEqual(SaveLoadStatus.Corrupted, garbageResult.Status);
        }
    }
}
