using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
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
        private const string CharactersPrefabDir = "Assets/_Project/Prefabs/Characters";
        private const string CompanionsPrefabDir = "Assets/_Project/Prefabs/Companions";
        private const string EmotionBubbleMatPath = "Assets/_Project/Art/Palettes/M_Chu2u_EmotionBubbles.mat";

        private sealed class ActorMetaPreset
        {
            public string displayName;
            public SandboxActorCategory category;
            public string speciesGroupId;
            public string affiliatedStreamerId;
            public float footprintRadius = 0.35f;
            public float pickHeight = 1.25f;
            public float defaultScale = 1.0f;
            public SandboxCapabilityFlags extraCaps = SandboxCapabilityFlags.None;
        }

        private static readonly Dictionary<string, ActorMetaPreset> KnownPresets =
            new Dictionary<string, ActorMetaPreset>(StringComparer.Ordinal)
        {
            // Streamers & SP Hidden Characters
            ["KomatsuMidori"] = new ActorMetaPreset
            {
                displayName = "小松绿", category = SandboxActorCategory.Streamer,
                speciesGroupId = "KomatsuMidori", footprintRadius = 0.36f, pickHeight = 1.28f
            },
            ["Chu2u"] = new ActorMetaPreset
            {
                displayName = "羽啾", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Chu2u", footprintRadius = 0.36f, pickHeight = 1.32f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["Chu2uAlien"] = new ActorMetaPreset
            {
                displayName = "羽啾(外星人外套)", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Chu2u", footprintRadius = 0.36f, pickHeight = 1.34f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["Sumire"] = new ActorMetaPreset
            {
                displayName = "枝堇", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Sumire", footprintRadius = 0.36f, pickHeight = 1.30f
            },
            ["Hazel"] = new ActorMetaPreset
            {
                displayName = "灰泽满", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Hazel", footprintRadius = 0.36f, pickHeight = 1.30f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["HazelSchool"] = new ActorMetaPreset
            {
                displayName = "灰泽满(校服)", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Hazel", footprintRadius = 0.36f, pickHeight = 1.30f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["HazelChef"] = new ActorMetaPreset
            {
                displayName = "灰泽满(厨娘服)", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Hazel", footprintRadius = 0.36f, pickHeight = 1.30f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["HazelWhiteDress"] = new ActorMetaPreset
            {
                displayName = "灰泽满(白连衣裙)", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Hazel", footprintRadius = 0.36f, pickHeight = 1.30f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["Izayoi"] = new ActorMetaPreset
            {
                displayName = "十六萤", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Izayoi", footprintRadius = 0.36f, pickHeight = 1.32f
            },
            ["Mizuki"] = new ActorMetaPreset
            {
                displayName = "弥月", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Mizuki", footprintRadius = 0.36f, pickHeight = 1.32f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["MizukiWitch"] = new ActorMetaPreset
            {
                displayName = "弥月(魔女服)", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Mizuki", footprintRadius = 0.36f, pickHeight = 1.44f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["MizukiJirai"] = new ActorMetaPreset
            {
                displayName = "弥月(地雷服)", category = SandboxActorCategory.Streamer,
                speciesGroupId = "Mizuki", footprintRadius = 0.36f, pickHeight = 1.45f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["Diudiu"] = new ActorMetaPreset
            {
                displayName = "丢丢不丢丢", category = SandboxActorCategory.SpHidden,
                speciesGroupId = "Diudiu", footprintRadius = 0.36f, pickHeight = 1.30f
            },
            ["Buxianghuola"] = new ActorMetaPreset
            {
                displayName = "不响嚯啦", category = SandboxActorCategory.SpHidden,
                speciesGroupId = "Buxianghuola", footprintRadius = 0.36f, pickHeight = 1.28f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["BuxianghuolaSwimsuit"] = new ActorMetaPreset
            {
                displayName = "不响嚯啦(夏日)", category = SandboxActorCategory.SpHidden,
                speciesGroupId = "Buxianghuola", footprintRadius = 0.36f, pickHeight = 1.28f,
                extraCaps = SandboxCapabilityFlags.VariantGroup
            },
            ["KuonRei"] = new ActorMetaPreset
            {
                displayName = "久远澪", category = SandboxActorCategory.SpHidden,
                speciesGroupId = "KuonRei", footprintRadius = 0.36f, pickHeight = 1.24f
            },
            ["XiaoRei"] = new ActorMetaPreset
            {
                displayName = "小澪", category = SandboxActorCategory.SpHidden,
                speciesGroupId = "XiaoRei", footprintRadius = 0.34f, pickHeight = 1.25f
            },

            // CosmicCat (Chu2u)
            ["CosmicCat_Blue"] = new ActorMetaPreset { displayName = "宇宙猫·蓝", category = SandboxActorCategory.Fan, speciesGroupId = "CosmicCat", affiliatedStreamerId = "Chu2u", footprintRadius = 0.32f, pickHeight = 0.90f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["CosmicCat_Green"] = new ActorMetaPreset { displayName = "宇宙猫·绿", category = SandboxActorCategory.Fan, speciesGroupId = "CosmicCat", affiliatedStreamerId = "Chu2u", footprintRadius = 0.32f, pickHeight = 0.90f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["CosmicCat_Purple"] = new ActorMetaPreset { displayName = "宇宙猫·紫", category = SandboxActorCategory.Fan, speciesGroupId = "CosmicCat", affiliatedStreamerId = "Chu2u", footprintRadius = 0.32f, pickHeight = 0.90f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["CosmicCat_Red"] = new ActorMetaPreset { displayName = "宇宙猫·红", category = SandboxActorCategory.Fan, speciesGroupId = "CosmicCat", affiliatedStreamerId = "Chu2u", footprintRadius = 0.32f, pickHeight = 0.90f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["CosmicCat_Yellow"] = new ActorMetaPreset { displayName = "宇宙猫·黄", category = SandboxActorCategory.Fan, speciesGroupId = "CosmicCat", affiliatedStreamerId = "Chu2u", footprintRadius = 0.32f, pickHeight = 0.90f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["CosmicCat_GhostWave"] = new ActorMetaPreset { displayName = "宇宙猫·电波幽灵", category = SandboxActorCategory.Fan, speciesGroupId = "CosmicCat", affiliatedStreamerId = "Chu2u", footprintRadius = 0.34f, pickHeight = 0.96f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },

            // Chlorophyll (KomatsuMidori)
            ["Chlorophyll_Standard"] = new ActorMetaPreset { displayName = "叶绿素·标准", category = SandboxActorCategory.Fan, speciesGroupId = "Chlorophyll", affiliatedStreamerId = "KomatsuMidori", footprintRadius = 0.34f, pickHeight = 0.95f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Chlorophyll_EmoDark"] = new ActorMetaPreset { displayName = "叶绿素·Emo暗", category = SandboxActorCategory.Fan, speciesGroupId = "Chlorophyll", affiliatedStreamerId = "KomatsuMidori", footprintRadius = 0.34f, pickHeight = 0.95f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Chlorophyll_GoldenSprout"] = new ActorMetaPreset { displayName = "叶绿素·金芽", category = SandboxActorCategory.Fan, speciesGroupId = "Chlorophyll", affiliatedStreamerId = "KomatsuMidori", footprintRadius = 0.34f, pickHeight = 0.95f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Chlorophyll_MossBoss"] = new ActorMetaPreset { displayName = "叶绿素·苔藓Boss", category = SandboxActorCategory.Fan, speciesGroupId = "Chlorophyll", affiliatedStreamerId = "KomatsuMidori", footprintRadius = 0.52f, pickHeight = 1.45f, defaultScale = 1.6f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },

            // PinkAxolotl (Sumire)
            ["PinkAxolotl_Adult_SakuraPink"] = new ActorMetaPreset { displayName = "小粉螈·成体樱粉", category = SandboxActorCategory.Fan, speciesGroupId = "PinkAxolotl", affiliatedStreamerId = "Sumire", footprintRadius = 0.36f, pickHeight = 1.05f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["PinkAxolotl_Adult_LavenderCave"] = new ActorMetaPreset { displayName = "小粉螈·成体薰衣草", category = SandboxActorCategory.Fan, speciesGroupId = "PinkAxolotl", affiliatedStreamerId = "Sumire", footprintRadius = 0.36f, pickHeight = 1.05f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["PinkAxolotl_Adult_InkNight"] = new ActorMetaPreset { displayName = "小粉螈·成体墨夜", category = SandboxActorCategory.Fan, speciesGroupId = "PinkAxolotl", affiliatedStreamerId = "Sumire", footprintRadius = 0.36f, pickHeight = 1.05f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["PinkAxolotl_Adult_CherryBoss"] = new ActorMetaPreset { displayName = "小粉螈·樱桃Boss", category = SandboxActorCategory.Fan, speciesGroupId = "PinkAxolotl", affiliatedStreamerId = "Sumire", footprintRadius = 0.55f, pickHeight = 1.55f, defaultScale = 1.6f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["PinkAxolotl_Baby_SakuraPink"] = new ActorMetaPreset { displayName = "小粉螈·幼崽樱粉", category = SandboxActorCategory.Fan, speciesGroupId = "PinkAxolotl", affiliatedStreamerId = "Sumire", footprintRadius = 0.30f, pickHeight = 0.78f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["PinkAxolotl_Baby_LavenderCave"] = new ActorMetaPreset { displayName = "小粉螈·幼崽薰衣草", category = SandboxActorCategory.Fan, speciesGroupId = "PinkAxolotl", affiliatedStreamerId = "Sumire", footprintRadius = 0.30f, pickHeight = 0.78f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["PinkAxolotl_HatchEgg_SakuraPink"] = new ActorMetaPreset { displayName = "小粉螈·破壳彩蛋", category = SandboxActorCategory.Fan, speciesGroupId = "PinkAxolotl", affiliatedStreamerId = "Sumire", footprintRadius = 0.34f, pickHeight = 0.92f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },

            // Lvdong (Hazel)
            ["Lvdong_EmeraldMint"] = new ActorMetaPreset { displayName = "绿冻·翡翠薄荷", category = SandboxActorCategory.Fan, speciesGroupId = "Lvdong", affiliatedStreamerId = "Hazel", footprintRadius = 0.35f, pickHeight = 1.05f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Lvdong_YuzuSoda"] = new ActorMetaPreset { displayName = "绿冻·柚子汽水", category = SandboxActorCategory.Fan, speciesGroupId = "Lvdong", affiliatedStreamerId = "Hazel", footprintRadius = 0.35f, pickHeight = 1.05f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Lvdong_BerryGelatoBoss"] = new ActorMetaPreset { displayName = "绿冻·莓果Boss", category = SandboxActorCategory.Fan, speciesGroupId = "Lvdong", affiliatedStreamerId = "Hazel", footprintRadius = 0.52f, pickHeight = 1.55f, defaultScale = 1.6f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },

            // Manqu (Hazel)
            ["Manqu_Small_Standard"] = new ActorMetaPreset { displayName = "满区·小号标准", category = SandboxActorCategory.Fan, speciesGroupId = "Manqu", affiliatedStreamerId = "Hazel", footprintRadius = 0.32f, pickHeight = 0.80f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Manqu_Small_MintCream"] = new ActorMetaPreset { displayName = "满区·小号薄荷奶油", category = SandboxActorCategory.Fan, speciesGroupId = "Manqu", affiliatedStreamerId = "Hazel", footprintRadius = 0.32f, pickHeight = 0.80f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Manqu_Small_ShadowInk"] = new ActorMetaPreset { displayName = "满区·小号暗影墨", category = SandboxActorCategory.Fan, speciesGroupId = "Manqu", affiliatedStreamerId = "Hazel", footprintRadius = 0.32f, pickHeight = 0.80f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Manqu_Large_Standard"] = new ActorMetaPreset { displayName = "满区·大号叠叠", category = SandboxActorCategory.Fan, speciesGroupId = "Manqu", affiliatedStreamerId = "Hazel", footprintRadius = 0.38f, pickHeight = 1.25f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Manqu_Large_MintCream"] = new ActorMetaPreset { displayName = "满区·大号薄荷奶油", category = SandboxActorCategory.Fan, speciesGroupId = "Manqu", affiliatedStreamerId = "Hazel", footprintRadius = 0.38f, pickHeight = 1.25f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Manqu_Giant_Standard"] = new ActorMetaPreset { displayName = "满区·巨型标准", category = SandboxActorCategory.Fan, speciesGroupId = "Manqu", affiliatedStreamerId = "Hazel", footprintRadius = 0.48f, pickHeight = 1.85f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Manqu_Giant_CherryBoss"] = new ActorMetaPreset { displayName = "满区·巨型樱桃Boss", category = SandboxActorCategory.Fan, speciesGroupId = "Manqu", affiliatedStreamerId = "Hazel", footprintRadius = 0.48f, pickHeight = 1.85f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },

            // Xiaobotu (Mizuki)
            ["Xiaobotu"] = new ActorMetaPreset { displayName = "小博兔(博士帽)", category = SandboxActorCategory.Fan, speciesGroupId = "Xiaobotu", affiliatedStreamerId = "Mizuki", footprintRadius = 0.32f, pickHeight = 0.92f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Xiaobotu_Witch"] = new ActorMetaPreset { displayName = "小博兔(魔女帽)", category = SandboxActorCategory.Fan, speciesGroupId = "Xiaobotu", affiliatedStreamerId = "Mizuki", footprintRadius = 0.32f, pickHeight = 0.98f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Xiaobotu_Witch_StarlightBoss"] = new ActorMetaPreset { displayName = "小博兔(星光Boss)", category = SandboxActorCategory.Fan, speciesGroupId = "Xiaobotu", affiliatedStreamerId = "Mizuki", footprintRadius = 0.50f, pickHeight = 1.50f, defaultScale = 1.6f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },

            // Huluobo (Liko)
            ["Huluobo"] = new ActorMetaPreset { displayName = "胡萝卜(蹲坐小兔)", category = SandboxActorCategory.Fan, speciesGroupId = "Huluobo", affiliatedStreamerId = "Liko", footprintRadius = 0.34f, pickHeight = 0.96f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Huluobo_Headphones"] = new ActorMetaPreset { displayName = "胡萝卜(橙色耳机)", category = SandboxActorCategory.Fan, speciesGroupId = "Huluobo", affiliatedStreamerId = "Liko", footprintRadius = 0.34f, pickHeight = 1.04f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Huluobo_CarrotBoss"] = new ActorMetaPreset { displayName = "胡萝卜(狂热Boss)", category = SandboxActorCategory.Fan, speciesGroupId = "Huluobo", affiliatedStreamerId = "Liko", footprintRadius = 0.54f, pickHeight = 1.60f, defaultScale = 1.6f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },

            // Yatuanzi (Kloa)
            ["Yatuanzi_Black"] = new ActorMetaPreset { displayName = "雅团子·黑煤球", category = SandboxActorCategory.Fan, speciesGroupId = "Yatuanzi", affiliatedStreamerId = "Kloa", footprintRadius = 0.34f, pickHeight = 0.98f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Yatuanzi_Pink"] = new ActorMetaPreset { displayName = "雅团子·樱花粉", category = SandboxActorCategory.Fan, speciesGroupId = "Yatuanzi", affiliatedStreamerId = "Kloa", footprintRadius = 0.34f, pickHeight = 0.98f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Yatuanzi_White"] = new ActorMetaPreset { displayName = "雅团子·圣洁白", category = SandboxActorCategory.Fan, speciesGroupId = "Yatuanzi", affiliatedStreamerId = "Kloa", footprintRadius = 0.34f, pickHeight = 0.98f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Yatuanzi_Mint"] = new ActorMetaPreset { displayName = "雅团子·薄荷青", category = SandboxActorCategory.Fan, speciesGroupId = "Yatuanzi", affiliatedStreamerId = "Kloa", footprintRadius = 0.34f, pickHeight = 0.98f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Yatuanzi_Lavender"] = new ActorMetaPreset { displayName = "雅团子·香芋紫", category = SandboxActorCategory.Fan, speciesGroupId = "Yatuanzi", affiliatedStreamerId = "Kloa", footprintRadius = 0.34f, pickHeight = 0.98f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Yatuanzi_Lemon"] = new ActorMetaPreset { displayName = "雅团子·柠檬黄", category = SandboxActorCategory.Fan, speciesGroupId = "Yatuanzi", affiliatedStreamerId = "Kloa", footprintRadius = 0.34f, pickHeight = 0.98f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Yatuanzi_GiantBoss"] = new ActorMetaPreset { displayName = "雅团子·柠檬大魔王Boss", category = SandboxActorCategory.Fan, speciesGroupId = "Yatuanzi", affiliatedStreamerId = "Kloa", footprintRadius = 0.52f, pickHeight = 1.52f, defaultScale = 1.55f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },

            // Lingjuli (KuonRei)
            ["Lingjuli"] = new ActorMetaPreset { displayName = "澪拒离(棕耳小白猫)", category = SandboxActorCategory.Fan, speciesGroupId = "Lingjuli", affiliatedStreamerId = "KuonRei", footprintRadius = 0.34f, pickHeight = 0.92f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Lingjuli_Dog"] = new ActorMetaPreset { displayName = "澪拒离·变种(小白狗)", category = SandboxActorCategory.Fan, speciesGroupId = "Lingjuli", affiliatedStreamerId = "KuonRei", footprintRadius = 0.35f, pickHeight = 0.88f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
            ["Lingjuli_DigitalBoss"] = new ActorMetaPreset { displayName = "澪拒离(数字生命Boss)", category = SandboxActorCategory.Fan, speciesGroupId = "Lingjuli", affiliatedStreamerId = "KuonRei", footprintRadius = 0.54f, pickHeight = 1.50f, defaultScale = 1.6f, extraCaps = SandboxCapabilityFlags.VariantGroup | SandboxCapabilityFlags.SpecialToggle },
        };

        [MenuItem("Chu2u/Pixel World/Rebuild Sandbox Catalog & Presets")]
        public static void RebuildAllMenu()
        {
            BuildOrUpdateCatalog();
            BuildOrUpdateShowcasePreset();
        }

        public static SandboxActorCatalog BuildOrUpdateCatalog()
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(CatalogAssetPath));
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var catalog = AssetDatabase.LoadAssetAtPath<SandboxActorCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SandboxActorCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            catalog.emotionBubbleMaterial = AssetDatabase.LoadAssetAtPath<Material>(EmotionBubbleMatPath);
            var defs = new List<SandboxActorDefinition>();

            // 1. Auto-scan all character prefabs (PF_Unit_*.prefab)
            CollectPrefabs(CharactersPrefabDir, "PF_Unit_", isCharacterFolder: true, defs);

            // 2. Auto-scan all companion/fan prefabs (PF_Mascot_*.prefab)
            CollectPrefabs(CompanionsPrefabDir, "PF_Mascot_", isCharacterFolder: false, defs);

            // Stable deterministic ordering: Category -> known order / actorId
            defs.Sort((a, b) =>
            {
                int catCmp = a.category.CompareTo(b.category);
                if (catCmp != 0) return catCmp;
                return string.Compare(a.actorId, b.actorId, StringComparison.Ordinal);
            });

            catalog.definitions = defs;
            catalog.InvalidateCache();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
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

        private static void CollectPrefabs(
            string folderAssetPath,
            string stripPrefix,
            bool isCharacterFolder,
            List<SandboxActorDefinition> output)
        {
            if (!AssetDatabase.IsValidFolder(folderAssetPath))
                return;

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderAssetPath });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                string fileName = Path.GetFileNameWithoutExtension(path);
                string actorId = fileName.StartsWith(stripPrefix, StringComparison.Ordinal)
                    ? fileName.Substring(stripPrefix.Length)
                    : fileName;

                bool isChibi = prefab.GetComponent<PixelWorld.IPixelTheaterRig>() != null;
                SandboxCapabilityFlags baseCaps = isChibi
                    ? SandboxCapabilityFlags.UniversalAnim21 | SandboxCapabilityFlags.DualExpression24 |
                      SandboxCapabilityFlags.EmotionBubbles | SandboxCapabilityFlags.AdditiveOverlay |
                      SandboxCapabilityFlags.SignatureWeapon | SandboxCapabilityFlags.CastSideColor |
                      SandboxCapabilityFlags.SpecialToggle
                    : SandboxCapabilityFlags.MascotMotionSet | SandboxCapabilityFlags.MascotExpressions |
                      SandboxCapabilityFlags.EmotionBubbles | SandboxCapabilityFlags.AdditiveOverlay;

                if (KnownPresets.TryGetValue(actorId, out ActorMetaPreset meta))
                {
                    output.Add(new SandboxActorDefinition
                    {
                        actorId = actorId,
                        displayName = meta.displayName,
                        category = meta.category,
                        speciesGroupId = meta.speciesGroupId,
                        affiliatedStreamerId = meta.affiliatedStreamerId,
                        prefab = prefab,
                        footprintRadius = meta.footprintRadius,
                        pickHeight = meta.pickHeight,
                        defaultScale = meta.defaultScale,
                        capabilities = baseCaps | meta.extraCaps
                    });
                }
                else
                {
                    // Auto-discover any newly added character/companion prefab safely
                    string species = InferSpeciesGroup(actorId);
                    output.Add(new SandboxActorDefinition
                    {
                        actorId = actorId,
                        displayName = actorId,
                        category = isCharacterFolder ? SandboxActorCategory.Streamer : SandboxActorCategory.Fan,
                        speciesGroupId = species,
                        affiliatedStreamerId = InferAffiliatedStreamer(species),
                        prefab = prefab,
                        footprintRadius = isChibi ? 0.36f : 0.34f,
                        pickHeight = isChibi ? 1.30f : 1.00f,
                        defaultScale = 1.0f,
                        capabilities = baseCaps | SandboxCapabilityFlags.VariantGroup
                    });
                }
            }
        }

        private static string InferSpeciesGroup(string actorId)
        {
            if (string.IsNullOrEmpty(actorId)) return string.Empty;
            int idx = actorId.IndexOf('_');
            return idx > 0 ? actorId.Substring(0, idx) : actorId;
        }

        private static string InferAffiliatedStreamer(string speciesGroup)
        {
            switch (speciesGroup)
            {
                case "CosmicCat":   return "Chu2u";
                case "Chlorophyll": return "KomatsuMidori";
                case "PinkAxolotl": return "Sumire";
                case "Lvdong":
                case "Manqu":       return "Hazel";
                case "Xiaobotu":    return "Mizuki";
                case "Huluobo":     return "Liko";
                case "Yatuanzi":    return "Kloa";
                case "Lingjuli":    return "KuonRei";
                default:            return string.Empty;
            }
        }
    }
}
