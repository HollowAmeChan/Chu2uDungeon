using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Chu2uDungeon.Core.Database;
using Chu2uDungeon.Persistence;
using Chu2uDungeon.PixelWorld.Sandbox;
using UnityEditor;
using UnityEngine;

namespace Chu2uDungeon.Editor
{
    public static class SandboxCatalogBuilder
    {
        public const string CatalogAssetPath = "Assets/_Project/Data/PixelLab/SandboxActorCatalog.asset";
        public const string BuiltInPresetsDir = "Assets/_Project/Data/SandboxPresets";
        public const string ShowcasePresetPath = BuiltInPresetsDir + "/preset_showcase_party.json";
        private const string EmotionBubbleMatPath = "Assets/_Project/Art/Palettes/M_Chu2u_EmotionBubbles.mat";

        private const SandboxCapabilityFlags CommonCapabilities =
            SandboxCapabilityFlags.EmotionBubbles | SandboxCapabilityFlags.AdditiveOverlay |
            SandboxCapabilityFlags.SpecialToggle;
        private const SandboxCapabilityFlags CharacterCapabilities =
            CommonCapabilities | SandboxCapabilityFlags.UniversalAnim21 | SandboxCapabilityFlags.DualExpression24 |
            SandboxCapabilityFlags.SignatureWeapon | SandboxCapabilityFlags.CastSideColor;
        private const SandboxCapabilityFlags MascotCapabilities =
            CommonCapabilities | SandboxCapabilityFlags.MascotMotionSet | SandboxCapabilityFlags.MascotExpressions;

        [MenuItem("Chu2u/Pixel World/Rebuild Sandbox Catalog & Presets")]
        public static void RebuildAllMenu()
        {
            BuildOrUpdateCatalog();
            BuildOrUpdateShowcasePreset();
        }

        public static SandboxActorCatalog BuildOrUpdateCatalog()
        {
            var database = GameMasterDatabaseBuilder.BuildOrUpdateDatabase();
            var definitions = BuildDefinitions(database);
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/PixelLab"))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "PixelLab");

            var catalog = AssetDatabase.LoadAssetAtPath<SandboxActorCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SandboxActorCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            catalog.emotionBubbleMaterial = AssetDatabase.LoadAssetAtPath<Material>(EmotionBubbleMatPath);
            catalog.definitions = definitions;
            catalog.InvalidateCache();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
            return catalog;
        }

        internal static List<SandboxActorDefinition> BuildDefinitions(GameMasterDatabase database)
        {
            var definitions = new List<SandboxActorDefinition>(database.characters.Count + database.monsters.Count);
            var streamers = new Dictionary<string, SandboxActorDefinition>(StringComparer.Ordinal);

            foreach (var costumes in database.characters.GroupBy(c => c.personaId, StringComparer.Ordinal))
            {
                // Preserve the old group name (e.g. Hazel) even when it belongs to a non-base costume.
                string personaCode = costumes.First().personaCode;
                string groupId = costumes.SelectMany(c => c.legacyIds ?? Array.Empty<string>())
                    .FirstOrDefault(id => string.Equals(id, personaCode, StringComparison.OrdinalIgnoreCase))
                    ?? costumes.Key;
                var flags = CharacterCapabilities;
                if (costumes.Count() > 1)
                    flags |= SandboxCapabilityFlags.VariantGroup;

                foreach (var entry in costumes)
                {
                    var definition = new SandboxActorDefinition
                    {
                        actorId = entry.entityId,
                        personaId = entry.personaId,
                        projectCode = entry.projectCode,
                        generation = entry.generation,
                        projectGroupKey = entry.ProjectGroupKey,
                        projectGroupLabel = entry.ProjectGroupLabel,
                        displayProjectLabel = entry.displayProjectLabel,
                        displayName = entry.displayName,
                        costumeDisplayName = entry.costumeDisplayName,
                        legacyIds = entry.legacyIds?.ToArray() ?? Array.Empty<string>(),
                        tags = entry.tags?.ToArray() ?? Array.Empty<string>(),
                        defaultWeaponId = entry.defaultWeaponId,
                        sortOrder = entry.sortOrder,
                        category = entry.IsSpHidden ? SandboxActorCategory.SpHidden : SandboxActorCategory.Streamer,
                        speciesGroupId = groupId,
                        prefab = entry.prefab,
                        footprintRadius = entry.footprintRadius,
                        pickHeight = entry.pickHeight,
                        defaultScale = entry.defaultScale,
                        capabilities = flags
                    };
                    definitions.Add(definition);
                    if (entry.costumeCode == "BASE" || !streamers.ContainsKey(entry.personaId))
                        streamers[entry.personaId] = definition;
                }
            }

            foreach (var variants in database.monsters.GroupBy(m => m.speciesGroupId, StringComparer.Ordinal))
            {
                var flags = MascotCapabilities;
                if (variants.Count() > 1)
                    flags |= SandboxCapabilityFlags.VariantGroup;

                foreach (var entry in variants)
                {
                    SandboxActorDefinition streamer = null;
                    if (entry.IsFan)
                        streamers.TryGetValue(entry.affiliatedPersonaId, out streamer);

                    definitions.Add(new SandboxActorDefinition
                    {
                        actorId = entry.monsterId,
                        personaId = entry.affiliatedPersonaId,
                        projectCode = streamer?.projectCode,
                        generation = streamer?.generation ?? 0,
                        projectGroupKey = streamer?.projectGroupKey,
                        projectGroupLabel = streamer?.projectGroupLabel,
                        displayProjectLabel = streamer?.displayProjectLabel,
                        displayName = entry.displayName,
                        legacyIds = entry.legacyIds?.ToArray() ?? Array.Empty<string>(),
                        tags = entry.tags?.ToArray() ?? Array.Empty<string>(),
                        sortOrder = entry.sortOrder,
                        category = SandboxActorCategory.Fan,
                        speciesGroupId = entry.speciesGroupId,
                        affiliatedStreamerId = streamer?.speciesGroupId,
                        prefab = entry.prefab,
                        footprintRadius = entry.footprintRadius,
                        pickHeight = entry.pickHeight,
                        defaultScale = entry.defaultScale,
                        capabilities = flags
                    });
                }
            }

            definitions.Sort((a, b) =>
            {
                int order = a.category.CompareTo(b.category);
                if (order == 0) order = a.sortOrder.CompareTo(b.sortOrder);
                return order != 0 ? order : string.CompareOrdinal(a.actorId, b.actorId);
            });
            return definitions;
        }

        public static TextAsset BuildOrUpdateShowcasePreset()
        {
            string fullDir = Path.GetFullPath(BuiltInPresetsDir);
            Directory.CreateDirectory(fullDir);

            var dto = new SandboxLayoutDtoV1
            {
                layoutName = "全员自由舞台示例 (Showcase Party)",
                gridSnapMode = 1,
                showGridLines = true,
                camera = new SandboxCameraBookmarkDto
                {
                    hasValue = true,
                    focusLocalX = 0f,
                    focusLocalZ = 0f,
                    yawDegrees = 0f,
                    tiltPresetIndex = 0,
                    zoom = 1.0f
                },
                actors = new List<SandboxActorRecordDto>
                {
                    new SandboxActorRecordDto { instanceId = "preset_chu2u", actorId = "Chu2u", localX = -2.5f, localZ = 1.0f, facingStep16 = 8, scale = 1.0f, animIndex = 18, emotionBubbleId = 5, additiveOverlayId = 1 },
                    new SandboxActorRecordDto { instanceId = "preset_midori", actorId = "KomatsuMidori", localX = -1.5f, localZ = 1.0f, facingStep16 = 8, scale = 1.0f, animIndex = 3, emotionBubbleId = 8, additiveOverlayId = 1 },
                    new SandboxActorRecordDto { instanceId = "preset_sumire", actorId = "Sumire", localX = -0.5f, localZ = 1.0f, facingStep16 = 8, scale = 1.0f, animIndex = 0, emotionBubbleId = 6, additiveOverlayId = 0 },
                    new SandboxActorRecordDto { instanceId = "preset_hazel", actorId = "Hazel", localX = 0.5f, localZ = 1.0f, facingStep16 = 8, scale = 1.0f, animIndex = 20, emotionBubbleId = 4, additiveOverlayId = 1 },
                    new SandboxActorRecordDto { instanceId = "preset_izayoi", actorId = "Izayoi", localX = 1.5f, localZ = 1.0f, facingStep16 = 8, scale = 1.0f, animIndex = 20, emotionBubbleId = 0, additiveOverlayId = 0 },
                    new SandboxActorRecordDto { instanceId = "preset_mizuki", actorId = "Mizuki", localX = 2.5f, localZ = 1.0f, facingStep16 = 8, scale = 1.0f, animIndex = 18, emotionBubbleId = 5, additiveOverlayId = 1 },
                    new SandboxActorRecordDto { instanceId = "preset_cat", actorId = "CosmicCat_Blue", localX = -2.5f, localZ = -0.5f, facingStep16 = 8, scale = 1.0f, animIndex = 4, emotionBubbleId = 8, additiveOverlayId = 1, specialToggleA = true, specialToggleB = true },
                    new SandboxActorRecordDto { instanceId = "preset_leaf", actorId = "Chlorophyll_Standard", localX = -1.5f, localZ = -0.5f, facingStep16 = 8, scale = 1.0f, animIndex = 1, emotionBubbleId = 3, additiveOverlayId = 0, specialToggleA = true },
                    new SandboxActorRecordDto { instanceId = "preset_axo", actorId = "PinkAxolotl_Adult_SakuraPink", localX = -0.5f, localZ = -0.5f, facingStep16 = 8, scale = 1.0f, animIndex = 1, emotionBubbleId = 5, additiveOverlayId = 1, specialToggleA = true },
                    new SandboxActorRecordDto { instanceId = "preset_lvdong", actorId = "Lvdong_EmeraldMint", localX = 0.5f, localZ = -0.5f, facingStep16 = 8, scale = 1.0f, animIndex = 2, emotionBubbleId = 6, additiveOverlayId = 1, specialToggleA = true },
                    new SandboxActorRecordDto { instanceId = "preset_manqu", actorId = "Manqu_Large_Standard", localX = 1.5f, localZ = -0.5f, facingStep16 = 8, scale = 1.0f, animIndex = 1, emotionBubbleId = 5, additiveOverlayId = 1 },
                    new SandboxActorRecordDto { instanceId = "preset_xiaobotu", actorId = "Xiaobotu_Witch", localX = 2.5f, localZ = -0.5f, facingStep16 = 8, scale = 1.0f, animIndex = 4, emotionBubbleId = 8, additiveOverlayId = 1, specialToggleA = true }
                }
            };

            string payloadJson = JsonUtility.ToJson(dto, true);
            SaveEnvelope envelope = SaveEnvelopeCodec.Wrap(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                payloadJson,
                Application.version);
            string fullJson = SaveEnvelopeCodec.SerializeEnvelope(envelope, true);

            File.WriteAllText(Path.GetFullPath(ShowcasePresetPath), fullJson, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(ShowcasePresetPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TextAsset>(ShowcasePresetPath);
        }
    }
}
