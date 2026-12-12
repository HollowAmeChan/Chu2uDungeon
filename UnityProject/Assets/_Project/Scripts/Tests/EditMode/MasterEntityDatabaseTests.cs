using System;
using System.Collections.Generic;
using Chu2uDungeon.Core.Database;
using Chu2uDungeon.Editor;
using Chu2uDungeon.PixelWorld;
using Chu2uDungeon.PixelWorld.Sandbox;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Chu2uDungeon.Tests.EditMode
{
    public class MasterEntityDatabaseTests
    {
        [Test]
        public void EntityIdContract_BuildsAndParsesSixSegmentCharacterAndFiveSegmentPersonaIds()
        {
            string personaId = EntityIdContract.BuildPersonaId(EntityTier.Standard, "VR", "MAIN", 27, "HAZEL");
            Assert.AreEqual("STD_VR_MAIN_27_HAZEL", personaId);
            Assert.IsTrue(EntityIdContract.TryParsePersonaId(personaId, out var parsedPersona));
            Assert.AreEqual(EntityTier.Standard, parsedPersona.Tier);
            Assert.AreEqual("VR", parsedPersona.ProjectCode);
            Assert.AreEqual("MAIN", parsedPersona.SubProjectCode);
            Assert.AreEqual(27, parsedPersona.Generation);
            Assert.AreEqual("HAZEL", parsedPersona.PersonaCode);

            string entityId = EntityIdContract.BuildCharacterEntityId(personaId, "NAVY");
            Assert.AreEqual("STD_VR_MAIN_27_HAZEL_NAVY", entityId);
            Assert.IsTrue(EntityIdContract.TryParseCharacterEntityId(entityId, out var parsedChar));
            Assert.AreEqual("STD_VR_MAIN_27_HAZEL", parsedChar.PersonaId);
            Assert.AreEqual("NAVY", parsedChar.CostumeCode);

            string spPersona = EntityIdContract.BuildPersonaId(EntityTier.SpHidden, "NONE", "NONE", 0, "KUONREI");
            Assert.AreEqual("SP_NONE_NONE_00_KUONREI", spPersona);
            string spMini = EntityIdContract.BuildCharacterEntityId(spPersona, "MINI");
            Assert.AreEqual("SP_NONE_NONE_00_KUONREI_MINI", spMini);
            Assert.IsTrue(EntityIdContract.TryParseCharacterEntityId(spMini, out var parsedSp));
            Assert.AreEqual(EntityTier.SpHidden, parsedSp.Tier);
            Assert.AreEqual("NONE", parsedSp.ProjectCode);
            Assert.AreEqual(0, parsedSp.Generation);

            Assert.AreEqual("MON_COSMICCAT_GREEN", EntityIdContract.BuildMonsterId("CosmicCat", "Green"));
            Assert.AreEqual("WPN_KAGURASUZU", EntityIdContract.BuildWeaponId("KaguraSuzu"));
            Assert.AreEqual("ITM_SPEC_ADOPTION_CERT", EntityIdContract.BuildItemId("SPEC", "ADOPTION_CERT"));

            Assert.IsFalse(EntityIdContract.TryParseCharacterEntityId("Chu2u", out _));
            Assert.IsFalse(EntityIdContract.TryParsePersonaId("BAD_ID", out _));
        }

        [Test]
        public void GameMasterDatabase_ContainsAllEntitiesWithValidPrefabsZeroDuplicatesAndCanonicalHazelSwap()
        {
            var db = GameMasterDatabaseBuilder.BuildOrUpdateDatabase();
            Assert.IsNotNull(db);
            Assert.GreaterOrEqual(db.characters.Count, 24);
            Assert.GreaterOrEqual(db.monsters.Count, 55);
            Assert.GreaterOrEqual(db.weapons.Count, 16);
            Assert.GreaterOrEqual(db.items.Count, 8);

            // Zero duplicate IDs & valid prefabs across all 4 tables
            var seenChars = new HashSet<string>(StringComparer.Ordinal);
            foreach (var c in db.characters)
            {
                Assert.IsTrue(EntityIdContract.TryParseCharacterEntityId(c.entityId, out _), $"Invalid entityId: {c.entityId}");
                Assert.IsTrue(seenChars.Add(c.entityId), $"Duplicate character entityId: {c.entityId}");
                Assert.IsNotNull(c.prefab, $"Missing prefab for {c.entityId}");
                Assert.IsNotNull(c.rawTripoMesh, $"Missing RawTripo mesh for {c.entityId}");
                Assert.IsNotNull(c.rawTripoMaterial, $"Missing RawTripo material for {c.entityId}");
            }

            var seenMonsters = new HashSet<string>(StringComparer.Ordinal);
            foreach (var m in db.monsters)
            {
                Assert.IsTrue(m.monsterId.StartsWith("MON_", StringComparison.Ordinal), $"Invalid monsterId: {m.monsterId}");
                Assert.IsTrue(seenMonsters.Add(m.monsterId), $"Duplicate monsterId: {m.monsterId}");
                Assert.IsNotNull(m.prefab, $"Missing monster prefab for {m.monsterId}");
            }

            // Canonical Hazel base/navy correction: HazelSchool = BASE ("灰泽满"), Hazel = NAVY ("灰泽满 · 海军服")
            Assert.IsTrue(db.TryGetCharacter("STD_VR_MAIN_27_HAZEL_BASE", out var hazelBase));
            Assert.AreEqual("灰泽满", hazelBase.displayName);
            Assert.AreEqual("PF_Unit_HazelSchool", hazelBase.prefab.name);
            Assert.IsTrue(db.TryGetCharacter("HazelSchool", out var hazelByLegacySchool));
            Assert.AreSame(hazelBase, hazelByLegacySchool);

            Assert.IsTrue(db.TryGetCharacter("STD_VR_MAIN_27_HAZEL_NAVY", out var hazelNavy));
            Assert.AreEqual("灰泽满 · 海军服", hazelNavy.displayName);
            Assert.AreEqual("PF_Unit_Hazel", hazelNavy.prefab.name);
            Assert.IsTrue(db.TryGetCharacter("Hazel", out var hazelByLegacyNavy));
            Assert.AreSame(hazelNavy, hazelByLegacyNavy);

            // SP stable NONE_NONE_00 IDs + mutable displayProjectLabel ("纸片人计划" / "个人势")
            Assert.IsTrue(db.TryGetCharacter("SP_NONE_NONE_00_KUONREI_BASE", out var rei));
            Assert.IsTrue(rei.IsSpHidden);
            Assert.IsTrue(rei.displayProjectLabel.Contains("纸片人计划"));
            Assert.IsTrue(db.TryGetCharacter("SP_NONE_NONE_00_KUONREI_MINI", out var xiaoRei));
            Assert.AreEqual(rei.personaId, xiaoRei.personaId);

            Assert.IsTrue(db.TryGetCharacter("SP_NONE_NONE_00_DIUDIU_BASE", out var diudiu));
            Assert.IsTrue(diudiu.displayProjectLabel.Contains("个人势"));

            // Adoption certificate placeholder item exists
            Assert.IsTrue(db.TryGetItem("ITM_SPEC_ADOPTION_CERT", out var adoptCert));
            Assert.IsNotNull(adoptCert);
        }

        [Test]
        public void GameMasterDatabase_SharedPersonaCostumesAndMonsterFallbackLookupsWorkAcrossLegacyAndCanonicalIds()
        {
            var db = GameMasterDatabaseBuilder.BuildOrUpdateDatabase();
            var costumes = new List<CharacterDatabaseEntry>();
            var fans = new List<MonsterDatabaseEntry>();

            // Hazel has 4 independent costumes sharing STD_VR_MAIN_27_HAZEL
            db.GetCharactersByPersona("STD_VR_MAIN_27_HAZEL", costumes);
            Assert.AreEqual(4, costumes.Count);

            // Mizuki has 3 costumes; Chu2u has 2; Kioi + XiaoKioi share 2; Buxianghuola has 2; KuonRei + XiaoRei share 2
            db.GetCharactersByPersona("Mizuki", costumes);
            Assert.AreEqual(3, costumes.Count);
            db.GetCharactersByPersona("XiaoKioi", costumes);
            Assert.AreEqual(2, costumes.Count);
            db.GetCharactersByPersona("BuxianghuolaSwimsuit", costumes);
            Assert.AreEqual(2, costumes.Count);

            // Monster affiliatedPersonaId fallback lookup via personaId, costume entityId, or legacyId
            db.GetMonstersByPersona("HazelSchool", fans);
            Assert.AreEqual(10, fans.Count, "Hazel owns 3 Lvdong + 7 Manqu = 10 fans");

            db.GetMonstersByPersona("XiaoRei", fans);
            Assert.AreEqual(3, fans.Count, "KuonRei / XiaoRei persona owns 3 Lingjuli fans");

            db.GetMonstersByPersona("STD_VR_MAIN_28_CHU2U_ALIEN", fans);
            Assert.AreEqual(6, fans.Count, "Chu2u persona owns 6 CosmicCat variants");
        }

        [Test]
        public void PixelLabDirectory_ResolvesBaysByPermanentAndLegacyIdsAndTogglesPlaques()
        {
            var root = new GameObject("LabDirTest");
            var plaqueA = new GameObject("FloorPlaque_A");
            plaqueA.transform.SetParent(root.transform);
            try
            {
                var dir = root.AddComponent<PixelLabDirectory>();
                dir.bays.Add(new LabBayRecord
                {
                    entityId = "STD_VR_MAIN_27_HAZEL_BASE",
                    personaId = "STD_VR_MAIN_27_HAZEL",
                    legacyIds = new[] { "HazelSchool" },
                    displayName = "灰泽满",
                    zoneKind = LabZoneKind.Characters,
                    columnIndex = 1,
                    rowIndex = 0,
                    focusPosition = new Vector3(18.95f, 0.35f, 0f)
                });
                dir.bays.Add(new LabBayRecord
                {
                    entityId = "MON_LVDONG_EMERALDMINT",
                    personaId = "STD_VR_MAIN_27_HAZEL",
                    legacyIds = new[] { "Lvdong_EmeraldMint", "Lvdong" },
                    displayName = "绿冻·翡翠薄荷",
                    zoneKind = LabZoneKind.FansAndMonsters,
                    columnIndex = 1,
                    rowIndex = 0,
                    focusPosition = new Vector3(19.5f, 0.30f, 28f)
                });
                dir.plaqueObjects.Add(plaqueA);
                dir.InvalidateCache();

                Assert.IsTrue(dir.TryGetBay("STD_VR_MAIN_27_HAZEL_BASE", out var b1));
                Assert.IsTrue(dir.TryGetBay("HazelSchool", out var b2));
                Assert.AreSame(b1, b2);
                Assert.IsTrue(dir.TryGetBay("Lvdong_EmeraldMint", out var bFan));
                Assert.AreEqual(LabZoneKind.FansAndMonsters, bFan.zoneKind);

                var personaBays = new List<LabBayRecord>();
                dir.GetBaysByPersona("HazelSchool", personaBays);
                Assert.AreEqual(2, personaBays.Count);

                dir.SetPlaquesVisible(false);
                Assert.IsFalse(dir.PlaquesVisible);
                Assert.IsFalse(plaqueA.activeSelf);
                dir.SetPlaquesVisible(true);
                Assert.IsTrue(dir.PlaquesVisible);
                Assert.IsTrue(plaqueA.activeSelf);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void PixelTheaterStageController_FiltersByGroupSearchAndSelectsByPermanentOrLegacyId()
        {
            var root = new GameObject("TheaterDbTest");
            try
            {
                var ctrl = root.AddComponent<PixelTheaterStageController>();
                ctrl.characterEntries = new[]
                {
                    new TheaterCharacterEntry
                    {
                        id = "STD_VR_MAIN_27_HAZEL_BASE",
                        entityId = "STD_VR_MAIN_27_HAZEL_BASE",
                        personaId = "STD_VR_MAIN_27_HAZEL",
                        displayName = "灰泽满",
                        projectGroupKey = "VR_MAIN_27",
                        projectGroupLabel = "VR 27期",
                        legacyIds = new[] { "HazelSchool" },
                        tags = new[] { "风纪", "校服" },
                        category = TheaterCharacterCategory.Streamer
                    },
                    new TheaterCharacterEntry
                    {
                        id = "STD_VR_MAIN_27_HAZEL_NAVY",
                        entityId = "STD_VR_MAIN_27_HAZEL_NAVY",
                        personaId = "STD_VR_MAIN_27_HAZEL",
                        displayName = "灰泽满 · 海军服",
                        projectGroupKey = "VR_MAIN_27",
                        projectGroupLabel = "VR 27期",
                        legacyIds = new[] { "Hazel" },
                        tags = new[] { "海军" },
                        category = TheaterCharacterCategory.Streamer
                    },
                    new TheaterCharacterEntry
                    {
                        id = "SP_NONE_NONE_00_KUONREI_BASE",
                        entityId = "SP_NONE_NONE_00_KUONREI_BASE",
                        personaId = "SP_NONE_NONE_00_KUONREI",
                        displayName = "久远澪",
                        projectGroupKey = "SP_NONE",
                        projectGroupLabel = "SP 隐藏",
                        displayProjectLabel = "纸片人计划",
                        legacyIds = new[] { "KuonRei" },
                        tags = new[] { "纸片人计划" },
                        category = TheaterCharacterCategory.SpHidden
                    }
                };

                Assert.IsTrue(ctrl.SelectByEntityId("Hazel"));
                Assert.AreEqual("STD_VR_MAIN_27_HAZEL_NAVY", ctrl.ActiveEntityId);
                Assert.AreEqual("STD_VR_MAIN_27_HAZEL", ctrl.ActivePersonaId);

                var siblings = new List<int>();
                ctrl.GetSiblingCostumeIndices(ctrl.ActiveCharacterIndex, siblings);
                CollectionAssert.AreEqual(new[] { 0, 1 }, siblings);

                var filtered = new List<int>();
                ctrl.FilterIndices(-1, "VR_MAIN_27", "风纪", filtered);
                CollectionAssert.AreEqual(new[] { 0 }, filtered);

                ctrl.FilterIndices(-1, null, "纸片人计划", filtered);
                CollectionAssert.AreEqual(new[] { 2 }, filtered);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SandboxActorCatalog_SyncedFromMasterDbResolvesBothCanonicalAndLegacyIdsAndPersonaSiblings()
        {
            var catalog = SandboxCatalogBuilder.BuildOrUpdateCatalog();
            Assert.IsNotNull(catalog);
            Assert.GreaterOrEqual(catalog.Definitions.Count, 79);

            Assert.IsTrue(catalog.TryGetDefinition("STD_VR_MAIN_28_CHU2U_BASE", out var chuCanonical));
            Assert.IsTrue(catalog.TryGetDefinition("Chu2u", out var chuLegacy));
            Assert.AreSame(chuCanonical, chuLegacy);

            Assert.IsTrue(catalog.TryGetDefinition("MON_COSMICCAT_BLUE", out var catCanonical));
            Assert.IsTrue(catalog.TryGetDefinition("CosmicCat_Blue", out var catLegacy));
            Assert.AreSame(catCanonical, catLegacy);

            var hazelSiblings = new List<SandboxActorDefinition>();
            catalog.GetVariantSiblings("STD_VR_MAIN_27_HAZEL", hazelSiblings);
            Assert.AreEqual(4, hazelSiblings.Count);

            var groupKeys = new List<string>();
            var groupLabels = new List<string>();
            catalog.GetDistinctProjectGroups(groupKeys, groupLabels);
            Assert.GreaterOrEqual(groupKeys.Count, 6);
        }

        [Test]
        public void PixelLabMascotCarousel_StaticLocksExpressionOnlyAndCarouselStepsThroughMotions()
        {
            var db = GameMasterDatabaseBuilder.BuildOrUpdateDatabase();
            Assert.IsTrue(db.TryGetMonster("MON_COSMICCAT_GREEN", out var catEntry));
            Assert.IsNotNull(catEntry.prefab);
            var catPrefab = catEntry.prefab;

            var staticRoot = UnityEngine.Object.Instantiate(catPrefab);
            var carouselRoot = UnityEngine.Object.Instantiate(catPrefab);
            try
            {
                var staticComp = staticRoot.AddComponent<PixelLabMascotCarousel>();
                staticComp.displayMode = MascotLabDisplayMode.StaticPose;
                staticComp.ApplyCurrentState();

                var staticRig = staticRoot.GetComponent<ISandboxMascotRig>();
                Assert.IsNotNull(staticRig);
                Assert.AreEqual((int)CosmicCatPixelMotion.MotionType.ExpressionOnly, staticRig.ActiveMotionIndex);
                Assert.AreEqual("静置对照", staticComp.CurrentMotionLabel);

                var carouselComp = carouselRoot.AddComponent<PixelLabMascotCarousel>();
                carouselComp.displayMode = MascotLabDisplayMode.AutoCarousel;
                carouselComp.phaseOffset = 0f;
                carouselComp.ApplyCurrentState();

                var carouselRig = carouselRoot.GetComponent<ISandboxMascotRig>();
                Assert.IsNotNull(carouselRig);
                Assert.GreaterOrEqual(carouselComp.AnimatedMotionCount, 4);
                int firstMotion = carouselRig.ActiveMotionIndex;
                Assert.AreNotEqual((int)CosmicCatPixelMotion.MotionType.ExpressionOnly, firstMotion);

                carouselComp.StepCarousel(1);
                int secondMotion = carouselRig.ActiveMotionIndex;
                Assert.AreNotEqual(firstMotion, secondMotion);
                Assert.AreNotEqual((int)CosmicCatPixelMotion.MotionType.ExpressionOnly, secondMotion);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(staticRoot);
                UnityEngine.Object.DestroyImmediate(carouselRoot);
            }
        }

        [Test]
        public void PixelLabDirectory_ClickableEntityRayPickingSelectsClosestHitByZone()
        {
            var root = new GameObject("ClickPickTest");
            var charA = new GameObject("CharA");
            var fanB = new GameObject("FanB");
            charA.transform.SetParent(root.transform);
            fanB.transform.SetParent(root.transform);
            charA.transform.position = new Vector3(0f, 0f, 0f);
            fanB.transform.position = new Vector3(0f, 0f, 2f);
            try
            {
                var dir = root.AddComponent<PixelLabDirectory>();
                var cA = charA.AddComponent<PixelLabClickableEntity>();
                cA.entityId = "STD_VR_MAIN_28_CHU2U_BASE";
                cA.zoneKind = LabZoneKind.Characters;
                var cB = fanB.AddComponent<PixelLabClickableEntity>();
                cB.entityId = "MON_COSMICCAT_GREEN";
                cB.zoneKind = LabZoneKind.FansAndMonsters;
                dir.clickableEntities.Add(cA);
                dir.clickableEntities.Add(cB);

                var ray = new Ray(new Vector3(0f, 0.6f, -4f), Vector3.forward);
                Assert.IsTrue(dir.TryPickClickableEntity(ray, filterByZone: false, LabZoneKind.Characters, out var closest, out _));
                Assert.AreSame(cA, closest);

                Assert.IsTrue(dir.TryPickClickableEntity(ray, filterByZone: true, LabZoneKind.FansAndMonsters, out var fanOnly, out _));
                Assert.AreSame(cB, fanOnly);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void PixelStabilityLabScene_HasNoStrayOriginChu2uFramelessBillboardsAndDualFanShowcase()
        {
            const string scenePath = "Assets/_Project/Scenes/PixelStabilityLab.unity";
            var existing = SceneManager.GetSceneByPath(scenePath);
            bool openedAdditive = false;
            Scene scene = existing;
            if (!existing.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                openedAdditive = true;
            }

            try
            {
                GameObject stage = null;
                GameObject zoneFans = null;
                foreach (var r in scene.GetRootGameObjects())
                {
                    if (r.name == "PixelStabilityStage") stage = r;
                    else if (r.name == "Zone2_FansAndMonsters") zoneFans = r;
                }

                Assert.IsNotNull(stage, "PixelStabilityStage root missing");
                Assert.IsNull(stage.transform.Find("PF_Unit_Chu2u"), "Stray origin PF_Unit_Chu2u must not exist under PixelStabilityStage");
                for (int i = 0; i < stage.transform.childCount; i++)
                {
                    var child = stage.transform.GetChild(i);
                    Assert.IsNull(child.GetComponent<IPixelChibiRig>(), $"Unexpected stray IPixelChibiRig under stage: {child.name}");
                }

                var dir = stage.GetComponent<PixelLabDirectory>();
                Assert.IsNotNull(dir);
                Assert.IsNotNull(dir.masterDatabase);
                Assert.Greater(dir.plaqueObjects.Count, 0);
                foreach (var plaque in dir.plaqueObjects)
                {
                    Assert.IsNotNull(plaque);
                    Assert.IsNotNull(plaque.GetComponent<PixelLabBillboardLabel>(), $"Plaque {plaque.name} must be a PixelLabBillboardLabel");
                    Assert.IsNull(plaque.GetComponent<Image>(), $"Billboard {plaque.name} must be frameless (no opaque background Image)");
                }

                Assert.IsNotNull(zoneFans, "Zone2_FansAndMonsters root missing");
                var carousels = zoneFans.GetComponentsInChildren<PixelLabMascotCarousel>(true);
                int staticCount = 0;
                int carouselCount = 0;
                foreach (var c in carousels)
                {
                    if (c.displayMode == MascotLabDisplayMode.StaticPose) staticCount++;
                    else if (c.displayMode == MascotLabDisplayMode.AutoCarousel) carouselCount++;
                }

                int expectedMonsters = dir.masterDatabase.monsters.Count;
                Assert.AreEqual(expectedMonsters, staticCount, "Every fan variant in Zone 2 must have 1 StaticPose copy");
                Assert.AreEqual(expectedMonsters, carouselCount, "Every fan variant in Zone 2 must have 1 AutoCarousel copy");
                Assert.GreaterOrEqual(dir.clickableEntities.Count, dir.masterDatabase.characters.Count * 6 + expectedMonsters * 2);
            }
            finally
            {
                if (openedAdditive && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
