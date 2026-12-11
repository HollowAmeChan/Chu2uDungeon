using System;
using System.Collections.Generic;
using System.IO;
using Chu2uDungeon.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace Chu2uDungeon.Tests.EditMode.Persistence
{
    public class SandboxLayoutRoundTripAndDegradationTests
    {
        private static readonly HashSet<string> KnownTestActors = new HashSet<string>(StringComparer.Ordinal)
        {
            "Chu2u",
            "KomatsuMidori",
            "Sumire",
            "Hazel",
            "Izayoi",
            "Mizuki",
            "CosmicCat_Blue",
            "Chlorophyll_Standard",
            "PinkAxolotl_Adult_SakuraPink",
            "Lvdong_EmeraldMint",
            "Manqu_Large_Standard",
            "Xiaobotu_Witch"
        };

        private static SaveRepository<SandboxLayoutDtoV1> CreateRepo(ISaveStorageBackend storage)
        {
            var pipeline = new SaveMigrationPipeline(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion);
            var validator = new SandboxLayoutValidator(KnownTestActors.Contains);
            return new SaveRepository<SandboxLayoutDtoV1>(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                storage,
                pipeline,
                validator,
                "1.0.0-test");
        }

        [Test]
        public void RoundTrip_EmptyLayout_IsIdempotentAcrossAllBackends()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "chu2u_persist_empty_" + Guid.NewGuid().ToString("N"));
            try
            {
                var backends = new ISaveStorageBackend[]
                {
                    new InMemorySaveStorage(),
                    new FileAtomicSaveStorage(tempDir),
                    new WebGlSaveStorage("TestEmpty", new InMemoryKvStore())
                };

                foreach (ISaveStorageBackend backend in backends)
                {
                    SaveRepository<SandboxLayoutDtoV1> repo = CreateRepo(backend);
                    var empty = new SandboxLayoutDtoV1
                    {
                        layoutName = "Empty_Stage",
                        gridSnapMode = 2,
                        showGridLines = false
                    };

                    SaveWriteResult w1 = repo.Save("empty_slot", empty);
                    Assert.IsTrue(w1.Success, w1.ErrorMessage);

                    SaveLoadResult<SandboxLayoutDtoV1> l1 = repo.Load("empty_slot");
                    Assert.AreEqual(SaveLoadStatus.Success, l1.Status);
                    Assert.IsNotNull(l1.Value);
                    Assert.AreEqual("Empty_Stage", l1.Value.layoutName);
                    Assert.AreEqual(2, l1.Value.gridSnapMode);
                    Assert.IsFalse(l1.Value.showGridLines);
                    Assert.AreEqual(0, l1.Value.actors.Count);
                    Assert.AreEqual(0, l1.Value.props.Count);

                    SaveWriteResult w2 = repo.Save("empty_slot_copy", l1.Value);
                    Assert.IsTrue(w2.Success);
                    SaveLoadResult<SandboxLayoutDtoV1> l2 = repo.Load("empty_slot_copy");
                    Assert.AreEqual(SaveLoadStatus.Success, l2.Status);
                    Assert.AreEqual(JsonUtility.ToJson(l1.Value), JsonUtility.ToJson(l2.Value));
                }
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void RoundTrip_FullMixedCastWithOverlayAndBookmark_PreservesAllFieldsIdempotently()
        {
            var repo = CreateRepo(new InMemorySaveStorage());
            var dto = new SandboxLayoutDtoV1
            {
                layoutName = "Full_Party_120BPM",
                gridSnapMode = 1,
                showGridLines = true,
                camera = new SandboxCameraBookmarkDto
                {
                    hasValue = true,
                    focusLocalX = -2.5f,
                    focusLocalZ = 3.25f,
                    yawDegrees = 36.5f,
                    tiltPresetIndex = 2,
                    zoom = 1.25f
                },
                actors = new List<SandboxActorRecordDto>
                {
                    new SandboxActorRecordDto
                    {
                        instanceId = "inst_chu2u",
                        actorId = "Chu2u",
                        customLabel = "羽啾",
                        localX = -1.5f,
                        localZ = 0.5f,
                        facingStep16 = 0,
                        scale = 1.0f,
                        animIndex = 20,
                        loopAnim = false,
                        paused = true,
                        playbackSpeed = 1.5f,
                        expressionIndex = 19,
                        emotionBubbleId = 6,
                        additiveOverlayId = 1,
                        showRightHandProp = true,
                        showOverheadItem = true,
                        castTargetSide = 1,
                        specialToggleA = true,
                        specialToggleB = false,
                        brainModeId = "manual"
                    },
                    new SandboxActorRecordDto
                    {
                        instanceId = "inst_lvdong",
                        actorId = "Lvdong_EmeraldMint",
                        customLabel = "小绿冻",
                        localX = 2.0f,
                        localZ = -1.0f,
                        facingStep16 = 13,
                        scale = 1.25f,
                        animIndex = 2,
                        loopAnim = true,
                        paused = false,
                        playbackSpeed = 0.75f,
                        expressionIndex = 1,
                        emotionBubbleId = 3,
                        additiveOverlayId = 1,
                        showRightHandProp = false,
                        showOverheadItem = false,
                        castTargetSide = 0,
                        specialToggleA = true,
                        specialToggleB = true,
                        brainModeId = "manual"
                    },
                    new SandboxActorRecordDto
                    {
                        instanceId = "inst_xiaobotu",
                        actorId = "Xiaobotu_Witch",
                        localX = 4.0f,
                        localZ = 2.5f,
                        facingStep16 = 8,
                        scale = 0.8f,
                        animIndex = 0,
                        loopAnim = true,
                        paused = false,
                        playbackSpeed = 1.0f,
                        expressionIndex = -1,
                        emotionBubbleId = 0,
                        additiveOverlayId = 0,
                        showRightHandProp = true,
                        showOverheadItem = false,
                        castTargetSide = 0,
                        specialToggleA = false,
                        specialToggleB = false,
                        brainModeId = "manual"
                    }
                }
            };

            Assert.IsTrue(repo.Save("full_party", dto).Success);
            SaveLoadResult<SandboxLayoutDtoV1> firstLoad = repo.Load("full_party");
            Assert.AreEqual(SaveLoadStatus.Success, firstLoad.Status);
            Assert.IsFalse(firstLoad.HasWarnings);

            // Portable JSON export -> import idempotency
            string portableJson = repo.ExportPortableJson(firstLoad.Value);
            SaveLoadResult<SandboxLayoutDtoV1> portableLoad = repo.LoadFromRawEnvelopeJson(portableJson);
            Assert.AreEqual(SaveLoadStatus.Success, portableLoad.Status);

            Assert.AreEqual(JsonUtility.ToJson(dto), JsonUtility.ToJson(firstLoad.Value));
            Assert.AreEqual(JsonUtility.ToJson(dto), JsonUtility.ToJson(portableLoad.Value));
        }

        [Test]
        public void Degradation_SkipsUnknownActorAndClampsOutOfRangeAndNaN_WithoutThrowing()
        {
            var repo = CreateRepo(new InMemorySaveStorage());

            // 1) Directly test validator with NaN / Infinity / unknown / duplicate / out-of-range fields
            var rawDto = new SandboxLayoutDtoV1
            {
                layoutName = "   ",
                gridSnapMode = 99,
                camera = new SandboxCameraBookmarkDto
                {
                    hasValue = true,
                    focusLocalX = float.NaN,
                    focusLocalZ = 1.0f,
                    yawDegrees = 0f,
                    zoom = 1.0f
                },
                actors = new List<SandboxActorRecordDto>
                {
                    null,
                    new SandboxActorRecordDto
                    {
                        instanceId = "dup_id",
                        actorId = "Chu2u",
                        localX = float.NaN,
                        localZ = 150.0f,
                        facingStep16 = -3,
                        scale = -5.0f,
                        animIndex = 999,
                        playbackSpeed = float.PositiveInfinity,
                        expressionIndex = 123,
                        emotionBubbleId = 42,
                        additiveOverlayId = 9,
                        brainModeId = ""
                    },
                    new SandboxActorRecordDto
                    {
                        instanceId = "bad_unknown_id",
                        actorId = "NonExistent_Deleted_Boss",
                        localX = 0f,
                        localZ = 0f
                    },
                    new SandboxActorRecordDto
                    {
                        instanceId = "dup_id",
                        actorId = "CosmicCat_Blue",
                        localX = float.NegativeInfinity,
                        localZ = -42.0f,
                        facingStep16 = 20,
                        scale = 8.5f,
                        animIndex = -4,
                        playbackSpeed = 10.0f,
                        expressionIndex = -9,
                        emotionBubbleId = -5,
                        additiveOverlayId = -1,
                        brainModeId = "manual"
                    }
                }
            };

            var directLog = new SaveDiagnosticLog();
            var validator = new SandboxLayoutValidator(KnownTestActors.Contains);
            bool valid = validator.ValidateAndSanitize(rawDto, directLog);

            Assert.IsTrue(valid);
            Assert.IsTrue(directLog.HasWarnings);
            Assert.IsTrue(directLog.ContainsCode("NullActorSkipped"));
            Assert.IsTrue(directLog.ContainsCode("UnknownActorIdSkipped"));
            Assert.IsTrue(directLog.ContainsCode("DuplicateInstanceIdRegenerated"));
            Assert.IsTrue(directLog.ContainsCode("InvalidCoordinateClamped"));
            Assert.IsTrue(directLog.ContainsCode("OutOfBoundsCoordinateClamped"));
            Assert.IsTrue(directLog.ContainsCode("ScaleClamped"));
            Assert.IsTrue(directLog.ContainsCode("AnimIndexClamped"));
            Assert.IsTrue(directLog.ContainsCode("ExpressionIndexClamped"));
            Assert.IsTrue(directLog.ContainsCode("CameraBookmarkSanitized"));

            Assert.AreEqual(2, rawDto.actors.Count);
            Assert.AreNotEqual(rawDto.actors[0].instanceId, rawDto.actors[1].instanceId);
            Assert.AreEqual(0f, rawDto.actors[0].localX);
            Assert.AreEqual(10f, rawDto.actors[0].localZ);
            Assert.AreEqual(13, rawDto.actors[0].facingStep16);
            Assert.AreEqual(1.0f, rawDto.actors[0].scale);
            Assert.AreEqual(0f, rawDto.actors[1].localX);
            Assert.AreEqual(-10f, rawDto.actors[1].localZ);
            Assert.AreEqual(4, rawDto.actors[1].facingStep16);
            Assert.AreEqual(2.0f, rawDto.actors[1].scale);
            Assert.AreEqual("manual", rawDto.actors[0].brainModeId);

            // 2) Also test full envelope Load path for unknown actor + duplicate instanceId + out-of-range finite values
            var envelopePayload = new SandboxLayoutDtoV1
            {
                layoutName = "Partial_Valid",
                gridSnapMode = 1,
                actors = new List<SandboxActorRecordDto>
                {
                    new SandboxActorRecordDto
                    {
                        instanceId = "id_1",
                        actorId = "Hazel",
                        localX = 55f,
                        localZ = -2f,
                        animIndex = 300,
                        expressionIndex = 77,
                        scale = 0.1f
                    },
                    new SandboxActorRecordDto
                    {
                        instanceId = "id_ghost",
                        actorId = "RetiredExperimentalUnit",
                        localX = 1f,
                        localZ = 1f
                    },
                    new SandboxActorRecordDto
                    {
                        instanceId = "id_1",
                        actorId = "Izayoi",
                        localX = 2f,
                        localZ = 3f,
                        scale = 1.0f
                    }
                }
            };
            SaveEnvelope env = SaveEnvelopeCodec.Wrap(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                JsonUtility.ToJson(envelopePayload));
            SaveLoadResult<SandboxLayoutDtoV1> loadRes =
                repo.LoadFromRawEnvelopeJson(SaveEnvelopeCodec.SerializeEnvelope(env));

            Assert.AreEqual(SaveLoadStatus.LoadedWithWarnings, loadRes.Status);
            Assert.IsTrue(loadRes.IsSuccess);
            Assert.IsTrue(loadRes.HasWarnings);
            Assert.AreEqual(2, loadRes.Value.actors.Count);
            Assert.AreEqual("Hazel", loadRes.Value.actors[0].actorId);
            Assert.AreEqual(10f, loadRes.Value.actors[0].localX);
            Assert.AreEqual(0.5f, loadRes.Value.actors[0].scale);
            Assert.AreEqual("Izayoi", loadRes.Value.actors[1].actorId);
            Assert.AreNotEqual(loadRes.Value.actors[0].instanceId, loadRes.Value.actors[1].instanceId);
            Assert.IsTrue(loadRes.Diagnostics.ContainsCode("UnknownActorIdSkipped"));
        }
    }
}
