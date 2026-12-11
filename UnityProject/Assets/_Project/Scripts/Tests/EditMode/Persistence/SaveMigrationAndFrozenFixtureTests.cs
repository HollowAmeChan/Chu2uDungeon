using System;
using System.IO;
using Chu2uDungeon.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace Chu2uDungeon.Tests.EditMode.Persistence
{
    public class SaveMigrationAndFrozenFixtureTests
    {
        private const string TestFormatId = "chu2u.test.evolution";

        [Serializable]
        private sealed class SampleDtoV1
        {
            public string heroName;
            public int coins;
        }

        [Serializable]
        private sealed class SampleDtoV2
        {
            public string unitId;
            public int coins;
            public int affinityLevel = 1;
        }

        [Serializable]
        private sealed class SampleDtoV3
        {
            public string unitId;
            public int coins;
            public int affinityLevel = 1;
            public string badgeTag = "starter";
        }

        private sealed class Step1To2 : ISaveMigrationStep
        {
            public string FormatId => TestFormatId;
            public int FromVersion => 1;
            public int ToVersion => 2;

            public string MigratePayloadJson(string fromPayloadJson, SaveDiagnosticLog log)
            {
                var v1 = JsonUtility.FromJson<SampleDtoV1>(fromPayloadJson);
                var v2 = new SampleDtoV2
                {
                    unitId = v1.heroName,
                    coins = v1.coins,
                    affinityLevel = 1
                };
                return JsonUtility.ToJson(v2);
            }
        }

        private sealed class Step2To3 : ISaveMigrationStep
        {
            public string FormatId => TestFormatId;
            public int FromVersion => 2;
            public int ToVersion => 3;

            public string MigratePayloadJson(string fromPayloadJson, SaveDiagnosticLog log)
            {
                var v2 = JsonUtility.FromJson<SampleDtoV2>(fromPayloadJson);
                var v3 = new SampleDtoV3
                {
                    unitId = v2.unitId,
                    coins = v2.coins,
                    affinityLevel = v2.affinityLevel,
                    badgeTag = "migrated_from_v2"
                };
                return JsonUtility.ToJson(v3);
            }
        }

        [Test]
        public void FrozenV1SandboxLayoutFixture_LoadsCleanlyWithAllSemanticFieldsIntact()
        {
            string fixturePath = Path.Combine(
                Application.dataPath,
                "_Project/Scripts/Tests/EditMode/Fixtures/Persistence/sandbox_layout_v1_frozen.json");

            Assert.IsTrue(File.Exists(fixturePath), $"Missing frozen fixture at {fixturePath}");
            string rawJson = File.ReadAllText(fixturePath);

            var pipeline = new SaveMigrationPipeline(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion);
            var validator = new SandboxLayoutValidator();
            var repo = new SaveRepository<SandboxLayoutDtoV1>(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                new InMemorySaveStorage(),
                pipeline,
                validator);

            SaveLoadResult<SandboxLayoutDtoV1> result = repo.LoadFromRawEnvelopeJson(rawJson);
            Assert.AreEqual(SaveLoadStatus.Success, result.Status, result.Diagnostics.BuildSummary(SaveDiagnosticSeverity.Info));
            Assert.AreEqual(1, result.SourceSchemaVersion);
            Assert.AreEqual(1, result.LoadedSchemaVersion);
            Assert.IsFalse(result.WasMigrated);

            SandboxLayoutDtoV1 dto = result.Value;
            Assert.AreEqual("Frozen_V1_Party_Showcase", dto.layoutName);
            Assert.AreEqual(1, dto.gridSnapMode);
            Assert.IsTrue(dto.showGridLines);
            Assert.IsTrue(dto.camera.hasValue);
            Assert.AreEqual(2, dto.actors.Count);
            Assert.AreEqual("Chu2u", dto.actors[0].actorId);
            Assert.AreEqual(20, dto.actors[0].animIndex);
            Assert.AreEqual(1, dto.actors[0].additiveOverlayId);
            Assert.AreEqual("CosmicCat_Blue", dto.actors[1].actorId);
            Assert.AreEqual(1.25f, dto.actors[1].scale);
            Assert.IsTrue(dto.actors[1].specialToggleA);
        }

        [Test]
        public void MigrationChain_V1ToV3_PreservesLegacyFieldsAndAppliesNewDefaults()
        {
            var pipeline = new SaveMigrationPipeline(
                TestFormatId,
                3,
                new ISaveMigrationStep[] { new Step1To2(), new Step2To3() });
            var repo = new SaveRepository<SampleDtoV3>(
                TestFormatId,
                3,
                new InMemorySaveStorage(),
                pipeline);

            var v1Payload = new SampleDtoV1 { heroName = "Chu2u", coins = 777 };
            SaveEnvelope v1Envelope = SaveEnvelopeCodec.Wrap(TestFormatId, 1, JsonUtility.ToJson(v1Payload));
            SaveLoadResult<SampleDtoV3> result =
                repo.LoadFromRawEnvelopeJson(SaveEnvelopeCodec.SerializeEnvelope(v1Envelope));

            Assert.AreEqual(SaveLoadStatus.Success, result.Status);
            Assert.IsTrue(result.WasMigrated);
            Assert.AreEqual(1, result.SourceSchemaVersion);
            Assert.AreEqual(3, result.LoadedSchemaVersion);
            Assert.AreEqual("Chu2u", result.Value.unitId);
            Assert.AreEqual(777, result.Value.coins);
            Assert.AreEqual(1, result.Value.affinityLevel);
            Assert.AreEqual("migrated_from_v2", result.Value.badgeTag);
        }

        [Test]
        public void MigrationPipeline_RejectsMissingOrDuplicateStepsAtConstruction()
        {
            Assert.Throws<InvalidOperationException>(() =>
                new SaveMigrationPipeline(TestFormatId, 3, new ISaveMigrationStep[] { new Step2To3() }));

            Assert.Throws<ArgumentException>(() =>
                new SaveMigrationPipeline(TestFormatId, 2, new ISaveMigrationStep[] { new Step1To2(), new Step1To2() }));
        }

        [Test]
        public void NewerSchemaVersion_IsExplicitlyRejectedAndDoesNotFallbackToBackup()
        {
            var storage = new InMemorySaveStorage();
            var pipeline = new SaveMigrationPipeline(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion);
            var repo = new SaveRepository<SandboxLayoutDtoV1>(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                storage,
                pipeline);

            // Save v1 first so .bak would exist if overwritten
            Assert.IsTrue(repo.Save("future_slot", new SandboxLayoutDtoV1 { layoutName = "OldValid" }).Success);

            // Overwrite primary with a valid v99 envelope
            SaveEnvelope futureEnv = SaveEnvelopeCodec.Wrap(
                SandboxSaveFormats.LayoutFormatId,
                99,
                JsonUtility.ToJson(new SandboxLayoutDtoV1 { layoutName = "FutureV99" }));
            storage.WriteSlotAtomic("future_slot", SaveEnvelopeCodec.SerializeEnvelope(futureEnv));

            SaveLoadResult<SandboxLayoutDtoV1> result = repo.Load("future_slot");
            Assert.AreEqual(SaveLoadStatus.IncompatibleVersion, result.Status);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(result.Diagnostics.ContainsCode("NewerSchemaUnsupported"));
            Assert.AreEqual(0, storage.QuarantinedEntries.Count);
        }
    }
}
