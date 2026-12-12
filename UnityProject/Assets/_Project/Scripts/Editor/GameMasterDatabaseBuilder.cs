using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Chu2uDungeon.Core.Database;
using Chu2uDungeon.PixelWorld;
using UnityEditor;
using UnityEngine;

namespace Chu2uDungeon.Editor
{
    public static class GameMasterDatabaseBuilder
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string DatabaseFolder = DataFolder + "/Database";
        public const string DatabaseAssetPath = DatabaseFolder + "/GameMasterDatabase.asset";
        private const string Prefabs = "Assets/_Project/Prefabs";
        private const string Art = "Assets/_Project/Art";
        private const string Placeholder = "WPN_PLACEHOLDER_WAND";

        [MenuItem("Chu2u/Database/Rebuild Master Entity Database")]
        public static void RebuildMenu()
        {
            // The catalog rebuild also rebuilds the master exactly once.
            SandboxCatalogBuilder.BuildOrUpdateCatalog();
        }

        public static GameMasterDatabase BuildOrUpdateDatabase()
        {
            // Resolve and validate everything before replacing any previously saved table.
            var characters = BuildCharacters();
            var monsters = BuildMonsters(characters);
            var weapons = BuildWeapons(characters);
            var items = BuildItems();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            void Register(string id)
            {
                if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                    throw new InvalidOperationException($"Missing or duplicate master database ID '{id}'.");
            }

            foreach (var c in characters)
            {
                Register(c.entityId);
                foreach (var alias in c.legacyIds) Register(alias);
                if (!weapons.Exists(w => w.weaponId == c.defaultWeaponId) ||
                    (!string.IsNullOrEmpty(c.secondaryWeaponId) && !weapons.Exists(w => w.weaponId == c.secondaryWeaponId)))
                    throw new InvalidOperationException($"Unregistered equipment for {c.entityId}.");

                var tags = new List<string> { c.IsSpHidden ? "SP" : "STD", c.displayProjectLabel, c.costumeCode, c.costumeDisplayName };
                if (c.projectCode != "NONE") tags.Add(c.projectCode);
                if (c.projectCode == "VR") tags.Add("VirtuaReal");
                if (c.generation > 0) tags.Add($"{c.generation}期");
                if (c.isChibiMini) tags.Add("幼态");
                if (c.defaultWeaponId != Placeholder) tags.Add("有专武");
                if (monsters.Exists(m => m.IsFan && m.affiliatedPersonaId == c.personaId)) tags.Add("有粉丝");
                c.tags = tags.Concat(c.tags).Distinct(StringComparer.Ordinal).ToArray();
            }
            foreach (var m in monsters)
            {
                Register(m.monsterId);
                foreach (var alias in m.legacyIds) Register(alias);
            }
            foreach (var w in weapons)
            {
                Register(w.weaponId);
                Register(w.legacyWeaponId);
            }
            foreach (var item in items) Register(item.itemId);

            if (!AssetDatabase.IsValidFolder(DatabaseFolder))
                AssetDatabase.CreateFolder(DataFolder, "Database");

            var db = AssetDatabase.LoadAssetAtPath<GameMasterDatabase>(DatabaseAssetPath);
            bool create = db == null;
            if (create) db = ScriptableObject.CreateInstance<GameMasterDatabase>();
            db.characters = characters;
            db.monsters = monsters;
            db.weapons = weapons;
            db.items = items;
            db.InvalidateCache();
            if (create) AssetDatabase.CreateAsset(db, DatabaseAssetPath);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssetIfDirty(db);
            return db;
        }

        private static GameObject RequirePrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException($"Missing database prefab: {path}");
            return prefab;
        }

        private static List<CharacterDatabaseEntry> BuildCharacters()
        {
            var result = new List<CharacterDatabaseEntry>();
            const string folder = Prefabs + "/Characters";
            const string prefix = "PF_Unit_";
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => Path.GetFileNameWithoutExtension(path).StartsWith(prefix, StringComparison.Ordinal))
                .ToDictionary(path => Path.GetFileNameWithoutExtension(path).Substring(prefix.Length), StringComparer.Ordinal);

            void Add(string id, string legacy, string name, string costume, string weapon, float height, params string[] tags)
            {
                if (!EntityIdContract.TryParseCharacterEntityId(id, out var key))
                    throw new InvalidOperationException($"Invalid character ID: {id}");
                if (!paths.TryGetValue(legacy, out var path))
                    throw new InvalidOperationException($"Missing character prefab: {prefix}{legacy}");
                paths.Remove(legacy);
                string raw = $"{Art}/Models/Characters/{legacy}/RawBaseline";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{raw}/Mesh_{legacy}_RawTripo.obj");
                if (mesh == null && AssetDatabase.IsValidFolder(raw))
                {
                    mesh = AssetDatabase.FindAssets("t:Model", new[] { raw })
                        .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal)
                        .Select(p => AssetDatabase.LoadAssetAtPath<Mesh>(p)).FirstOrDefault(m => m != null);
                }
                bool mini = key.CostumeCode == "MINI";
                string project = key.ProjectCode == "VR" ? $"VirtuaReal {key.Generation}期" : key.ProjectCode;
                if (key.Tier == EntityTier.SpHidden)
                    project = key.PersonaCode == "KUONREI" ? "纸片人计划" : "个人势";

                result.Add(new CharacterDatabaseEntry
                {
                    entityId = id, personaId = key.PersonaId, tier = key.Tier, projectCode = key.ProjectCode,
                    subProjectCode = key.SubProjectCode, generation = key.Generation, personaCode = key.PersonaCode,
                    costumeCode = key.CostumeCode, displayName = name, costumeDisplayName = costume,
                    displayProjectLabel = project, legacyIds = new[] { legacy }, tags = tags,
                    prefab = RequirePrefab(path), rawTripoMesh = mesh,
                    rawTripoMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Art}/Palettes/M_{legacy}_RawTripo.mat"),
                    rawTripoRotationY = legacy == "KomatsuMidori" ? 0f : 90f, defaultWeaponId = weapon,
                    secondaryWeaponId = legacy == "Izayoi" ? "WPN_IZAYOI_BACK_SAYA" : string.Empty,
                    footprintRadius = mini ? 0.34f : 0.36f, pickHeight = height, defaultScale = 1f,
                    isChibiMini = mini, sortOrder = result.Count
                });
            }

            Add("STD_VR_MAIN_28_CHU2U_BASE", "Chu2u", "羽啾", "原版居家", "WPN_COSMICCAT_PILLOW", 1.32f, "居家");
            Add("STD_VR_MAIN_28_CHU2U_ALIEN", "Chu2uAlien", "羽啾 · 外星外套", "外星外套", "WPN_COSMICCAT_PILLOW", 1.34f, "外星");
            Add("STD_VR_MAIN_28_KOMATSUMIDORI_BASE", "KomatsuMidori", "小松绿", "原版", "WPN_WATERING_CAN", 1.28f, "园艺");
            Add("STD_VR_MAIN_28_SUMIRE_BASE", "Sumire", "枝堇", "原版", "WPN_WISTERIA_GRIMOIRE", 1.30f, "紫藤");
            Add("STD_VR_MAIN_27_HAZEL_BASE", "HazelSchool", "灰泽满", "原版校服", "WPN_MEGAPHONE", 1.30f, "风纪", "校服");
            Add("STD_VR_MAIN_27_HAZEL_NAVY", "Hazel", "灰泽满 · 海军服", "海军服", "WPN_MEGAPHONE", 1.30f, "风纪", "海军");
            Add("STD_VR_MAIN_27_HAZEL_CHEF", "HazelChef", "灰泽满 · 厨娘服", "厨娘服", "WPN_MEGAPHONE", 1.30f, "风纪", "厨娘");
            Add("STD_VR_MAIN_27_HAZEL_WHITEDRESS", "HazelWhiteDress", "灰泽满 · 白连衣裙", "白连衣裙", "WPN_MEGAPHONE", 1.30f, "风纪", "白裙");
            Add("STD_VR_MAIN_27_IZAYOI_BASE", "Izayoi", "十六萤", "原版", "WPN_IZAYOI_KATANA", 1.32f, "和风");
            Add("STD_VR_MAIN_27_LIKO_BASE", "Liko", "莉蔻", "原版", "WPN_LIKO_ALIEN_PISTOL", 1.30f, "外星");
            Add("STD_VR_MAIN_27_KLOA_BASE", "Kloa", "克罗雅", "原版", Placeholder, 1.30f, "浮空");
            Add("STD_VR_MAIN_26_MOFU_BASE", "Mofu", "犬绒", "原版", Placeholder, 1.26f, "梦境");
            Add("STD_VR_MAIN_26_KIOI_BASE", "Kioi", "柚雨", "原版", "WPN_KIOI_LANTERN", 1.28f, "幽焰");
            Add("STD_VR_MAIN_26_KIOI_MINI", "XiaoKioi", "小柚雨", "幼态薄纱", "WPN_XIAOKIOI_GUITAR", 1.10f, "薄纱", "吉他");
            Add("STD_VR_MAIN_26_NORI_BASE", "Nori", "能能", "原版", Placeholder, 1.24f, "灯泡");
            Add("STD_VR_MAIN_25_MEI_BASE", "Mei", "命依", "原版", "WPN_MEI_SCYTHE", 1.28f, "蝴蝶");
            Add("STD_VR_MAIN_20_MIZUKI_BASE", "Mizuki", "弥月", "原版", "WPN_PRIMOGEM_CRYSTAL", 1.32f, "星晶");
            Add("STD_VR_MAIN_20_MIZUKI_WITCH", "MizukiWitch", "弥月 · 魔女服", "魔女服", "WPN_PRIMOGEM_CRYSTAL", 1.44f, "魔女");
            Add("STD_VR_MAIN_20_MIZUKI_JIRAI", "MizukiJirai", "弥月 · 地雷服", "地雷服", "WPN_PRIMOGEM_CRYSTAL", 1.45f, "地雷");
            Add("SP_NONE_NONE_00_DIUDIU_BASE", "Diudiu", "丢丢不丢丢", "原版", "WPN_GIANT_STEEL_SPOON", 1.30f, "料理");
            Add("SP_NONE_NONE_00_BUXIANGHUOLA_BASE", "Buxianghuola", "不响嚯啦", "巫女女仆", "WPN_GREAT_GOHEI", 1.28f, "巫女", "女仆");
            Add("SP_NONE_NONE_00_BUXIANGHUOLA_SWIMSUIT", "BuxianghuolaSwimsuit", "不响嚯啦 · 夏日", "夏日泳装", "WPN_KAGURASUZU", 1.28f, "夏日", "泳装");
            Add("SP_NONE_NONE_00_KUONREI_BASE", "KuonRei", "久远澪", "原版", Placeholder, 1.24f, "纸片人计划");
            Add("SP_NONE_NONE_00_KUONREI_MINI", "XiaoRei", "小澪", "幼态", Placeholder, 1.25f, "纸片人计划");

            // No project or generation is inferred from file order. An explicitly named permanent ID wins.
            foreach (string legacy in paths.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray())
            {
                string id = legacy;
                if (!EntityIdContract.TryParseCharacterEntityId(id, out _))
                {
                    string code = legacy.ToUpperInvariant();
                    if (code.Any(c => !(c >= 'A' && c <= 'Z' || c >= '0' && c <= '9')))
                        code = "HEX" + BitConverter.ToString(Encoding.UTF8.GetBytes(legacy)).Replace("-", "");
                    var persona = EntityIdContract.BuildPersonaId(EntityTier.Standard, "NONE", "NONE", 0, code);
                    id = EntityIdContract.BuildCharacterEntityId(persona, "BASE");
                }
                Add(id, legacy, legacy, "原版", Placeholder, 1.30f, "自动发现");
                if (id == legacy) result[result.Count - 1].legacyIds = Array.Empty<string>();
            }
            return result;
        }

        private static List<MonsterDatabaseEntry> BuildMonsters(List<CharacterDatabaseEntry> characters)
        {
            var result = new List<MonsterDatabaseEntry>();
            void Species(string species, string label, string persona, string[] traits,
                params (string suffix, string name, float radius, float height, float scale)[] variants)
            {
                var owner = characters.Find(c => c.personaId == persona);
                if (owner == null) throw new InvalidOperationException($"Unknown fan affiliation: {persona}");
                foreach (var v in variants)
                {
                    string legacy = v.suffix.Length == 0 ? species : species + "_" + v.suffix;
                    string variant = v.suffix.Length == 0 ? "STANDARD" : v.suffix.ToUpperInvariant();
                    bool boss = variant.EndsWith("BOSS", StringComparison.Ordinal);
                    var tags = new List<string> { "粉丝", label, species, variant, owner.displayName,
                        owner.IsSpHidden ? "SP" : "STD", owner.displayProjectLabel };
                    if (owner.generation > 0) tags.Add($"{owner.generation}期");
                    if (owner.projectCode != "NONE") tags.Add(owner.projectCode);
                    if (boss) tags.Add("Boss");
                    if (variant.StartsWith("BABY_", StringComparison.Ordinal)) tags.Add("幼态");
                    if (variant == "GHOSTWAVE") tags.Add("幽灵");
                    tags.AddRange(traits);

                    var prefab = RequirePrefab($"{Prefabs}/Companions/PF_Mascot_{legacy}.prefab");
                    var rig = prefab.GetComponent<ISandboxMascotRig>();
                    // CosmicCat's solid state is normally initialized only in PrepareForSandbox.
                    var cat = rig as CosmicCatPixelMotion;
                    result.Add(new MonsterDatabaseEntry
                    {
                        monsterId = EntityIdContract.BuildMonsterId(species.ToUpperInvariant(), variant),
                        speciesGroupId = species, speciesDisplayName = label, displayName = v.name,
                        variantCode = variant, affiliatedPersonaId = persona, isBoss = boss, isWildMonster = false,
                        legacyIds = new[] { legacy }, tags = tags.ToArray(), prefab = prefab,
                        footprintRadius = v.radius, pickHeight = v.height, defaultScale = v.scale,
                        defaultSpecialToggleA = cat != null ? !cat.comparison : rig?.SpecialToggleA ?? false,
                        defaultSpecialToggleB = cat != null ? cat.enableRadioWave : rig?.SpecialToggleB ?? false,
                        sortOrder = result.Count
                    });
                }
            }

            Species("CosmicCat", "宇宙猫", "STD_VR_MAIN_28_CHU2U", new[] { "果冻" },
                ("Blue", "宇宙猫·蓝", 0.32f, 0.90f, 1f),
                ("GhostWave", "宇宙猫·电波幽灵", 0.34f, 0.96f, 1f),
                ("Green", "宇宙猫·绿", 0.32f, 0.90f, 1f),
                ("Purple", "宇宙猫·紫", 0.32f, 0.90f, 1f),
                ("Red", "宇宙猫·红", 0.32f, 0.90f, 1f),
                ("Yellow", "宇宙猫·黄", 0.32f, 0.90f, 1f));
            Species("Chlorophyll", "叶绿素", "STD_VR_MAIN_28_KOMATSUMIDORI", new[] { "植物" },
                ("EmoDark", "叶绿素·Emo暗", 0.34f, 0.95f, 1f),
                ("GoldenSprout", "叶绿素·金芽", 0.34f, 0.95f, 1f),
                ("MossBoss", "叶绿素·苔藓Boss", 0.52f, 1.45f, 1.6f),
                ("Standard", "叶绿素·标准", 0.34f, 0.95f, 1f));
            Species("PinkAxolotl", "小粉螈", "STD_VR_MAIN_28_SUMIRE", new[] { "水生" },
                ("Adult_CherryBoss", "小粉螈·樱桃Boss", 0.55f, 1.55f, 1.6f),
                ("Adult_InkNight", "小粉螈·成体墨夜", 0.36f, 1.05f, 1f),
                ("Adult_LavenderCave", "小粉螈·成体薰衣草", 0.36f, 1.05f, 1f),
                ("Adult_SakuraPink", "小粉螈·成体樱粉", 0.36f, 1.05f, 1f),
                ("Baby_LavenderCave", "小粉螈·幼崽薰衣草", 0.30f, 0.78f, 1f),
                ("Baby_SakuraPink", "小粉螈·幼崽樱粉", 0.30f, 0.78f, 1f),
                ("HatchEgg_SakuraPink", "小粉螈·破壳彩蛋", 0.34f, 0.92f, 1f));
            Species("Lvdong", "绿冻", "STD_VR_MAIN_27_HAZEL", new[] { "果冻" },
                ("BerryGelatoBoss", "绿冻·莓果Boss", 0.52f, 1.55f, 1.6f),
                ("EmeraldMint", "绿冻·翡翠薄荷", 0.35f, 1.05f, 1f),
                ("YuzuSoda", "绿冻·柚子汽水", 0.35f, 1.05f, 1f));
            Species("Manqu", "满区", "STD_VR_MAIN_27_HAZEL", new[] { "果冻" },
                ("Giant_CherryBoss", "满区·巨型樱桃Boss", 0.48f, 1.85f, 1f),
                ("Giant_Standard", "满区·巨型标准", 0.48f, 1.85f, 1f),
                ("Large_MintCream", "满区·大号薄荷奶油", 0.38f, 1.25f, 1f),
                ("Large_Standard", "满区·大号叠叠", 0.38f, 1.25f, 1f),
                ("Small_MintCream", "满区·小号薄荷奶油", 0.32f, 0.80f, 1f),
                ("Small_ShadowInk", "满区·小号暗影墨", 0.32f, 0.80f, 1f),
                ("Small_Standard", "满区·小号标准", 0.32f, 0.80f, 1f));
            Species("Huluobo", "胡萝卜", "STD_VR_MAIN_27_LIKO", new[] { "小兔" },
                ("", "胡萝卜(蹲坐小兔)", 0.34f, 0.96f, 1f),
                ("CarrotBoss", "胡萝卜(狂热Boss)", 0.54f, 1.60f, 1.6f),
                ("Headphones", "胡萝卜(橙色耳机)", 0.34f, 1.04f, 1f));
            Species("Yatuanzi", "雅团子", "STD_VR_MAIN_27_KLOA", new[] { "浮空" },
                ("Black", "雅团子·黑煤球", 0.34f, 0.98f, 1f),
                ("GiantBoss", "雅团子·柠檬大魔王Boss", 0.52f, 1.52f, 1.55f),
                ("Lavender", "雅团子·香芋紫", 0.34f, 0.98f, 1f),
                ("Lemon", "雅团子·柠檬黄", 0.34f, 0.98f, 1f),
                ("Mint", "雅团子·薄荷青", 0.34f, 0.98f, 1f),
                ("Pink", "雅团子·樱花粉", 0.34f, 0.98f, 1f),
                ("White", "雅团子·圣洁白", 0.34f, 0.98f, 1f));
            Species("Rongrongmin", "绒绒民", "STD_VR_MAIN_26_MOFU", new[] { "浮空", "梦境" },
                ("", "绒绒民·梦境飞狗", 0.36f, 0.96f, 1f),
                ("AngelBoss", "绒绒民·梦境天使Boss", 0.54f, 1.52f, 1.55f),
                ("Midnight", "绒绒民·暗夜小黑狗", 0.36f, 0.96f, 1f));
            Species("Yuzhuling", "雨烛灵", "STD_VR_MAIN_26_KIOI", new[] { "浮空", "幽焰" },
                ("", "雨烛灵·花环完全体", 0.35f, 0.98f, 1f),
                ("Classic", "雨烛灵·经典小十字", 0.35f, 0.96f, 1f),
                ("FlameBoss", "雨烛灵·幽焰羊王Boss", 0.54f, 1.54f, 1.55f));
            Species("Nengliangqiu", "能亮球", "STD_VR_MAIN_26_NORI", new[] { "浮空", "灯泡" },
                ("", "能亮球·暖黄灯泡", 0.34f, 0.98f, 1f),
                ("HyperCyan", "能亮球·冰蓝过载", 0.34f, 0.98f, 1f),
                ("MegaBulbBoss", "能亮球·探照灯王Boss", 0.52f, 1.54f, 1.55f));
            Species("Qimingzhe", "契命者", "STD_VR_MAIN_25_MEI", new[] { "黑猫" },
                ("", "契命者·呆萌黑猫球", 0.38f, 0.86f, 1f),
                ("MegaBoss", "契命者·万圣巫帽王Boss", 0.58f, 1.48f, 1.55f),
                ("Shades", "契命者·像素墨镜大佬", 0.38f, 0.86f, 1f));
            Species("Xiaobotu", "小博兔", "STD_VR_MAIN_20_MIZUKI", new[] { "小兔" },
                ("", "小博兔(博士帽)", 0.32f, 0.92f, 1f),
                ("Witch", "小博兔(魔女帽)", 0.32f, 0.98f, 1f),
                ("Witch_StarlightBoss", "小博兔(星光Boss)", 0.50f, 1.50f, 1.6f));
            Species("Lingjuli", "澪拒离", "SP_NONE_NONE_00_KUONREI", new[] { "数字生命" },
                ("", "澪拒离(棕耳小白猫)", 0.34f, 0.92f, 1f),
                ("DigitalBoss", "澪拒离(数字生命Boss)", 0.54f, 1.50f, 1.6f),
                ("Dog", "澪拒离·变种(小白狗)", 0.35f, 0.88f, 1f));
            return result;
        }

        private static List<WeaponDatabaseEntry> BuildWeapons(List<CharacterDatabaseEntry> characters)
        {
            var result = new List<WeaponDatabaseEntry>();
            void Add(string code, string legacy, string name, string slot = "RightHand")
            {
                string id = EntityIdContract.BuildWeaponId(code);
                bool placeholder = id == Placeholder;
                var owners = characters.Where(c => c.defaultWeaponId == id || c.secondaryWeaponId == id ||
                    (legacy == "IzayoiBackWagasa" && c.personaCode == "IZAYOI")).ToArray();
                result.Add(new WeaponDatabaseEntry
                {
                    weaponId = id, legacyWeaponId = legacy, displayName = name, slotName = slot,
                    ownerPersonaIds = owners.Select(c => c.personaId).Distinct(StringComparer.Ordinal).ToArray(),
                    ownerEntityIds = owners.Select(c => c.entityId).ToArray(),
                    weaponPrefab = placeholder ? null : RequirePrefab($"{Prefabs}/Weapons/PF_Weapon_{legacy}.prefab"),
                    tags = new[] { placeholder ? "占位" : "专武", slot }, isPlaceholder = placeholder, sortOrder = result.Count
                });
            }

            Add("COSMICCAT_PILLOW", "CosmicCatPillow", "大宇宙猫无重力抱枕");
            Add("WATERING_CAN", "WateringCan", "白绿雏菊园艺花洒");
            Add("WISTERIA_GRIMOIRE", "WisteriaGrimoire", "紫藤魔法书");
            Add("MEGAPHONE", "Megaphone", "风纪大喇叭");
            Add("IZAYOI_KATANA", "IzayoiKatana", "十六萤黑金太刀");
            Add("IZAYOI_BACK_SAYA", "IzayoiBackSaya", "十六萤背饰刀鞘", "BackGear");
            Add("IZAYOI_BACK_WAGASA", "IzayoiBackWagasa", "十六萤背饰和伞", "BackGear");
            Add("LIKO_ALIEN_PISTOL", "LikoAlienPistol", "外星胡萝卜汁手枪");
            Add("KIOI_LANTERN", "KioiLantern", "幽焰提灯");
            Add("XIAOKIOI_GUITAR", "XiaoKioiGuitar", "蔚蓝幽灵电吉他", "LeftHand");
            Add("MEI_SCYTHE", "MeiScythe", "圣白蝶翼大镰刀");
            Add("PRIMOGEM_CRYSTAL", "PrimogemCrystal", "原石星晶");
            Add("GIANT_STEEL_SPOON", "GiantSteelSpoon", "巨大铁饭勺");
            Add("GREAT_GOHEI", "GreatGohei", "巫女大御币");
            Add("KAGURASUZU", "KaguraSuzu", "三层金铃神乐铃");
            Add("PLACEHOLDER_WAND", "PlaceholderWand", "通用占位手杖");
            return result;
        }

        private static List<ItemDatabaseEntry> BuildItems()
        {
            var result = new List<ItemDatabaseEntry>();
            void Add(ItemCategory category, string code, string name, string description, int limit, int price, string tag)
            {
                string prefix = category switch
                {
                    ItemCategory.Consumable => "CONS", ItemCategory.Material => "MAT",
                    ItemCategory.KeyItem => "KEY", ItemCategory.Accessory => "ACC",
                    ItemCategory.Special => "SPEC", _ => throw new ArgumentOutOfRangeException(nameof(category))
                };
                result.Add(new ItemDatabaseEntry
                {
                    itemId = EntityIdContract.BuildItemId(prefix, code), category = category, displayName = name,
                    description = description, stackLimit = limit, baseCoinPrice = price,
                    tags = new[] { prefix, tag }, sortOrder = result.Count
                });
            }

            Add(ItemCategory.Consumable, "SIGNAL_SODA", "回复汽水", "恢复少量生命值。", 99, 30, "回复");
            Add(ItemCategory.Consumable, "CHEER_BATTERY", "应援电池", "补充应援能量。", 99, 50, "应援");
            Add(ItemCategory.Material, "FAN_CORE", "粉丝核心素材", "用于粉丝养成。", 999, 20, "养成");
            Add(ItemCategory.Material, "SIGNAL_SHARD", "信号碎片", "合成用的基础材料。", 999, 5, "合成");
            Add(ItemCategory.KeyItem, "SAFE_ZONE_PASS", "安全区通行证", "用于进入安全区。", 1, 0, "通行");
            Add(ItemCategory.Accessory, "CHEER_BADGE", "应援徽章", "记录应援活动的纪念饰品。", 1, 100, "应援");
            Add(ItemCategory.Special, "SHOP_COUPON", "商店兑换券", "可在商店兑换商品。", 99, 0, "商店");
            Add(ItemCategory.Special, "ADOPTION_CERT", "过继凭证", "用于同一人物不同衣装间的养成状态过继。", 99, 0, "过继");
            return result;
        }
    }
}
