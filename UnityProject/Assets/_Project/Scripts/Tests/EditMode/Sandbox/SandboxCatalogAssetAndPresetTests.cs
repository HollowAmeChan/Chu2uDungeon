using System;
using System.Collections.Generic;
using System.IO;
using Chu2uDungeon.Persistence;
using Chu2uDungeon.PixelWorld.Sandbox;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Chu2uDungeon.Tests.EditMode.Sandbox
{
    public class SandboxCatalogAssetAndPresetTests
    {
        private const string CatalogPath = "Assets/_Project/Data/PixelLab/SandboxActorCatalog.asset";
        private const string ShowcasePresetRelPath = "_Project/Data/SandboxPresets/preset_showcase_party.json";

        [Test]
        public void SandboxActorCatalogAsset_ContainsAllCharactersAndMascotsWithValidPrefabsAndUniqueIds()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SandboxActorCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, $"Missing catalog asset at {CatalogPath}");
            Assert.IsNotNull(catalog.emotionBubbleMaterial, "Catalog emotionBubbleMaterial should be wired.");
            Assert.GreaterOrEqual(catalog.Definitions.Count, 40);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool hasStreamer = false;
            bool hasSp = false;
            bool hasFan = false;

            foreach (SandboxActorDefinition def in catalog.Definitions)
            {
                Assert.IsNotNull(def);
                Assert.IsFalse(string.IsNullOrWhiteSpace(def.actorId));
                Assert.IsFalse(string.IsNullOrWhiteSpace(def.displayName), $"Missing displayName for {def.actorId}");
                Assert.IsNotNull(def.prefab, $"Missing prefab reference for {def.actorId}");
                Assert.IsTrue(ids.Add(def.actorId), $"Duplicate actorId '{def.actorId}' in catalog.");

                if (def.category == SandboxActorCategory.Streamer) hasStreamer = true;
                else if (def.category == SandboxActorCategory.SpHidden) hasSp = true;
                else if (def.category == SandboxActorCategory.Fan) hasFan = true;
            }

            Assert.IsTrue(hasStreamer && hasSp && hasFan);
            Assert.IsTrue(catalog.ContainsActorId("Chu2u"));
            Assert.IsTrue(catalog.ContainsActorId("Hazel"));
            Assert.IsTrue(catalog.ContainsActorId("Izayoi"));
            Assert.IsTrue(catalog.ContainsActorId("Mizuki"));
            Assert.IsTrue(catalog.ContainsActorId("CosmicCat_Blue"));
            Assert.IsTrue(catalog.ContainsActorId("Lvdong_EmeraldMint"));
            Assert.IsTrue(catalog.ContainsActorId("Manqu_Large_Standard"));
            Assert.IsTrue(catalog.ContainsActorId("Xiaobotu_Witch"));
        }

        [Test]
        public void BuiltInShowcasePreset_LoadsCleanlyAgainstCatalogWithZeroWarnings()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SandboxActorCatalog>(CatalogPath);
            Assert.IsNotNull(catalog);

            string fullPath = Path.Combine(Application.dataPath, ShowcasePresetRelPath);
            Assert.IsTrue(File.Exists(fullPath), $"Missing built-in preset at {fullPath}");

            var pipeline = new SaveMigrationPipeline(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion);
            var validator = new SandboxLayoutValidator(catalog.ContainsActorId);
            var repo = new SaveRepository<SandboxLayoutDtoV1>(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                new InMemorySaveStorage(),
                pipeline,
                validator);

            SaveLoadResult<SandboxLayoutDtoV1> res = repo.LoadFromRawEnvelopeJson(File.ReadAllText(fullPath));
            Assert.AreEqual(SaveLoadStatus.Success, res.Status, res.Diagnostics.BuildSummary(SaveDiagnosticSeverity.Info));
            Assert.IsFalse(res.HasWarnings);
            Assert.GreaterOrEqual(res.Value.actors.Count, 12);
        }

        [Test]
        public void FreshSpawn_CosmicCatColorsDefaultToSolidJelly_AndGhostWaveStaysGhost()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SandboxActorCatalog>(CatalogPath);
            Assert.IsNotNull(catalog);

            var root = new GameObject("TestSandboxWorld");
            try
            {
                var world = root.AddComponent<SandboxWorldController>();
                world.catalog = catalog;

                var greenCat = world.SpawnActor("CosmicCat_Green", Vector2.zero, findNearestFreeSlot: false, selectAfterSpawn: false);
                Assert.IsNotNull(greenCat);
                Assert.IsTrue(greenCat.State.specialToggleA, "Color CosmicCat must default to solid jelly (not ghost).");
                var greenMotion = greenCat.GetComponentInChildren<Chu2uDungeon.PixelWorld.CosmicCatPixelMotion>(true);
                Assert.IsNotNull(greenMotion);
                Assert.AreEqual(Chu2uDungeon.PixelWorld.CosmicCatPixelMotion.MotionType.IdleSquashBreath, greenMotion.motion, "Motion index 0 in Sandbox must map to IdleSquashBreath, not PatrolHop.");
                Assert.IsTrue(greenMotion.SpecialToggleA);
                var bodyMr = greenMotion.visualRoot.Find("Part_Body").GetComponentInChildren<MeshRenderer>(true);
                Assert.AreSame(greenMotion.solid, bodyMr.sharedMaterial, "Color CosmicCat body material should be solid.");

                var ghostCat = world.SpawnActor("CosmicCat_GhostWave", new Vector2(2f, 0f), findNearestFreeSlot: false, selectAfterSpawn: false);
                Assert.IsNotNull(ghostCat);
                Assert.IsFalse(ghostCat.State.specialToggleA, "GhostWave CosmicCat should stay ghost.");

                // Hot-swapping GhostWave -> CosmicCat_Blue should restore solid state cleanly
                Assert.IsTrue(world.ReplaceAgentVariant(ghostCat, "CosmicCat_Blue"));
                Assert.IsTrue(ghostCat.State.specialToggleA);
                var blueMotion = ghostCat.GetComponentInChildren<Chu2uDungeon.PixelWorld.CosmicCatPixelMotion>(true);
                var blueBodyMr = blueMotion.visualRoot.Find("Part_Body").GetComponentInChildren<MeshRenderer>(true);
                Assert.AreSame(blueMotion.solid, blueBodyMr.sharedMaterial);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
