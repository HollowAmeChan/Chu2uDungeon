using System.IO;
using Chu2uDungeon.PixelWorld;
using Chu2uDungeon.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Builds Phase 1 + Phase 2 Canonical Signature Weapon Prefabs, shared double-sided 16-color Weapon Palette Material,
    /// dedicated CosmicCatPillow pastel fabric cover material, and CharacterWeaponCatalog_Default.asset:
    ///   - Chu2u / Chu2uAlien  -> CosmicCatPillow (giant soft zero-gravity Cosmic Cat bolster pillow with 4 zero-G PixelSpringBone chains + 12 FPS marshmallow squish!)
    ///   - KomatsuMidori       -> WateringCan (white/sage garden watering can with daisy head)
    ///   - Sumire              -> WisteriaGrimoire (brightened gothic plum/violet magic grimoire)
    ///   - Diudiu              -> GiantSteelSpoon (Ratatouille-meme giant stainless-steel spoon)
    ///   - Buxianghuola        -> GreatGohei (tall 0.98m ceremonial black/gold Great Gohei + 3 PixelSpringBone chains)
    ///   - BuxianghuolaSwimsuit-> KaguraSuzu (3-tier 12-bell golden Kagura Suzu + refined pastel-jewel 5-color silk ribbons!)
    ///   - Unassigned future chars -> PlaceholderWand (original generic stick Mesh_Prop_StarWand.asset!)
    /// </summary>
    public static class Chu2uSignatureWeaponsBuilder
    {
        private const string WeaponsArtDir = "Assets/_Project/Art/Models/Weapons";
        private const string PaletteMatDir = "Assets/_Project/Art/Palettes";
        private const string WeaponPrefabDir = "Assets/_Project/Prefabs/Weapons";
        private const string WeaponCatalogDir = "Assets/_Project/Data/Weapons";
        public const string DefaultCatalogPath = WeaponCatalogDir + "/CharacterWeaponCatalog_Default.asset";
        public const string SharedWeaponMatPath = PaletteMatDir + "/M_Weapons_Palette.mat";
        public const string CosmicPillowMatPath = PaletteMatDir + "/M_Weapon_CosmicCatPillow.mat";
        public const string MegaphoneMatPath = PaletteMatDir + "/M_Weapon_Megaphone.mat";
        public const string IzayoiGearMatPath = PaletteMatDir + "/M_Weapon_IzayoiGear.mat";
        public const string LikoAlienPistolMatPath = PaletteMatDir + "/M_Weapon_LikoAlienPistol.mat";
        public const string PrimogemCrystalMatPath = PaletteMatDir + "/M_Weapon_PrimogemCrystal.mat";
        public const string KioiLanternMatPath = PaletteMatDir + "/M_Weapon_KioiLantern.mat";
        public const string KioiLanternGlassMatPath = PaletteMatDir + "/M_Weapon_KioiLantern_Glass.mat";
        public const string KioiLanternFlameMatPath = PaletteMatDir + "/M_Weapon_KioiLantern_Flame.mat";
        public const string XiaoKioiGuitarMatPath = PaletteMatDir + "/M_Weapon_XiaoKioiGuitar.mat";
        public const string MeiScytheMatPath = PaletteMatDir + "/M_Weapon_MeiScythe.mat";
        public const string MeiScytheWingMatPath = PaletteMatDir + "/M_Weapon_MeiScythe_Wing.mat";

        [MenuItem("Chu2u/Weapons/Rebuild All Signature Weapons & Catalog")]
        public static CharacterWeaponCatalog BuildAllSignatureWeapons()
        {
            Directory.CreateDirectory(Path.GetFullPath(WeaponPrefabDir));
            Directory.CreateDirectory(Path.GetFullPath(WeaponCatalogDir));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Material weaponMat = BuildOrLoadSharedWeaponMaterial();
            Material pillowMat = BuildOrLoadCosmicPillowMaterial();
            Material megaphoneMat = BuildOrLoadMegaphoneMaterial();
            Material izayoiGearMat = BuildOrLoadIzayoiGearMaterial();
            Material likoPistolMat = BuildOrLoadLikoAlienPistolMaterial();
            Material primogemMat = BuildOrLoadPrimogemCrystalMaterial();
            Material kioiLanternMat = BuildOrLoadKioiLanternMaterial();
            Material kioiLanternGlassMat = BuildOrLoadKioiLanternGlassMaterial();
            Material kioiLanternFlameMat = BuildOrLoadKioiLanternFlameMaterial();
            Material xiaoKioiGuitarMat = BuildOrLoadXiaoKioiGuitarMaterial();
            Material meiScytheMat = BuildOrLoadMeiScytheMaterial();
            Material meiScytheWingMat = BuildOrLoadMeiScytheWingMaterial();
            Material masterPropMat = AssetDatabase.LoadAssetAtPath<Material>($"{PaletteMatDir}/M_Chu2u_PaletteMaster.mat");
            Mesh legacyWandMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Models/Props/Mesh_Prop_StarWand.asset");

            GameObject pfCosmicPillow = BuildCosmicCatPillowPrefab(pillowMat);
            GameObject pfWateringCan = BuildSimpleWeaponPrefab("WateringCan", "Weapon_WateringCan.obj", weaponMat);
            GameObject pfGrimoire = BuildSimpleWeaponPrefab("WisteriaGrimoire", "Weapon_WisteriaGrimoire.obj", weaponMat);
            GameObject pfSteelSpoon = BuildSimpleWeaponPrefab("GiantSteelSpoon", "Weapon_GiantSteelSpoon.obj", weaponMat);
            GameObject pfGreatGohei = BuildGreatGoheiPrefab(weaponMat);
            GameObject pfKaguraSuzu = BuildKaguraSuzuPrefab(weaponMat);
            GameObject pfMegaphone = BuildSimpleWeaponPrefab("Megaphone", "Weapon_Megaphone.obj", megaphoneMat);
            GameObject pfIzayoiKatana = BuildSimpleWeaponPrefab("IzayoiKatana", "Weapon_IzayoiKatana.obj", izayoiGearMat);
            BuildIzayoiBackSayaPrefab(izayoiGearMat);
            BuildSimpleWeaponPrefab("IzayoiBackWagasa", "Weapon_IzayoiBackWagasa.obj", izayoiGearMat);
            GameObject pfLikoAlienPistol = BuildSimpleWeaponPrefab("LikoAlienPistol", "Weapon_LikoAlienPistol.obj", likoPistolMat);
            GameObject pfPrimogemCrystal = BuildPrimogemCrystalPrefab(primogemMat);
            GameObject pfKioiLantern = BuildKioiLanternPrefab(kioiLanternMat, kioiLanternGlassMat, kioiLanternFlameMat);
            GameObject pfXiaoKioiGuitar = BuildXiaoKioiGuitarPrefab(xiaoKioiGuitarMat);
            GameObject pfMeiScythe = BuildMeiScythePrefab(meiScytheMat, meiScytheWingMat);

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterWeaponCatalog>(DefaultCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CharacterWeaponCatalog>();
                AssetDatabase.CreateAsset(catalog, DefaultCatalogPath);
            }

            catalog.weapons = new[]
            {
                new WeaponDefinition
                {
                    weaponId = "PlaceholderWand",
                    displayName = "通用占位手杖",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = null,
                    fallbackMesh = legacyWandMesh,
                    fallbackMaterial = masterPropMat != null ? masterPropMat : weaponMat,
                    localPositionOffset = Vector3.zero,
                    localEulerOffset = Vector3.zero,
                    localScale = Vector3.one,
                    slashTintColor = new Color(0.66f, 0.96f, 0.88f, 1f),
                    castAccentColor = new Color(0.55f, 0.88f, 1.00f, 1f),
                    sfxTag = "sfx_weapon_swing",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "CosmicCatPillow",
                    displayName = "大宇宙猫无重力抱枕",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfCosmicPillow,
                    fallbackMesh = LoadPrimaryMesh("Weapon_CosmicCatPillow_Core.obj"),
                    fallbackMaterial = pillowMat,
                    // Positioned cleanly beside Chu2u's right shoulder/side (never covering her glasses/face!) with floor clearance!
                    localPositionOffset = new Vector3(0.145f, 0.135f, 0.035f),
                    localEulerOffset = new Vector3(-24f, 16f, -20f),
                    localScale = Vector3.one,
                    slashTintColor = new Color(0.76f, 0.96f, 0.62f, 1f),
                    castAccentColor = new Color(0.74f, 0.95f, 0.66f, 1f),
                    sfxTag = "sfx_pillow_poof",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "WateringCan",
                    displayName = "白绿雏菊园艺花洒",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfWateringCan,
                    fallbackMesh = LoadPrimaryMesh("Weapon_WateringCan.obj"),
                    fallbackMaterial = weaponMat,
                    localPositionOffset = new Vector3(0.02f, -0.02f, 0.04f),
                    localEulerOffset = new Vector3(-56f, 8f, -10f),
                    localScale = Vector3.one * 1.04f,
                    slashTintColor = new Color(0.62f, 0.96f, 0.56f, 1f),
                    castAccentColor = new Color(0.56f, 0.92f, 0.62f, 1f),
                    sfxTag = "sfx_watering_splash",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "WisteriaGrimoire",
                    displayName = "紫藤魔法书",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfGrimoire,
                    fallbackMesh = LoadPrimaryMesh("Weapon_WisteriaGrimoire.obj"),
                    fallbackMaterial = weaponMat,
                    localPositionOffset = new Vector3(0.02f, 0.01f, 0.03f),
                    localEulerOffset = new Vector3(-42f, -18f, -12f),
                    localScale = Vector3.one * 1.06f,
                    slashTintColor = new Color(0.78f, 0.54f, 1.00f, 1f),
                    castAccentColor = new Color(0.76f, 0.52f, 0.98f, 1f),
                    sfxTag = "sfx_grimoire_cast",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "GiantSteelSpoon",
                    displayName = "巨大铁饭勺",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfSteelSpoon,
                    fallbackMesh = LoadPrimaryMesh("Weapon_GiantSteelSpoon.obj"),
                    fallbackMaterial = weaponMat,
                    localPositionOffset = new Vector3(0.01f, 0.03f, 0.02f),
                    localEulerOffset = new Vector3(-24f, 12f, -8f),
                    localScale = Vector3.one * 1.08f,
                    slashTintColor = new Color(0.84f, 0.92f, 1.00f, 1f),
                    castAccentColor = new Color(0.78f, 0.88f, 1.00f, 1f),
                    sfxTag = "sfx_spoon_bonk",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "GreatGohei",
                    displayName = "巫女大御币",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfGreatGohei,
                    fallbackMesh = LoadPrimaryMesh("Weapon_GreatGohei_Body.obj"),
                    fallbackMaterial = weaponMat,
                    localPositionOffset = new Vector3(0.02f, 0.02f, 0.02f),
                    localEulerOffset = new Vector3(-16f, 0f, -6f),
                    localScale = Vector3.one,
                    slashTintColor = new Color(1.00f, 0.94f, 0.82f, 1f),
                    castAccentColor = new Color(1.00f, 0.88f, 0.64f, 1f),
                    sfxTag = "sfx_gohei_sweep",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "KaguraSuzu",
                    displayName = "三层金铃神乐铃",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfKaguraSuzu,
                    fallbackMesh = LoadPrimaryMesh("Weapon_KaguraSuzu_Body.obj"),
                    fallbackMaterial = weaponMat,
                    localPositionOffset = new Vector3(0.01f, 0.04f, 0.02f),
                    localEulerOffset = new Vector3(-18f, 0f, -4f),
                    localScale = Vector3.one,
                    slashTintColor = new Color(1.00f, 0.86f, 0.44f, 1f),
                    castAccentColor = new Color(0.92f, 0.78f, 1.00f, 1f),
                    sfxTag = "sfx_kagura_bell",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "Megaphone",
                    displayName = "风纪大喇叭",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfMegaphone,
                    fallbackMesh = LoadPrimaryMesh("Weapon_Megaphone.obj"),
                    fallbackMaterial = megaphoneMat,
                    // Held slightly outward & level-forward so the flared bell clears Hazel's cheek & wide white cuff cleanly!
                    localPositionOffset = new Vector3(0.068f, -0.025f, 0.075f),
                    localEulerOffset = new Vector3(-36f, 18f, -12f),
                    localScale = Vector3.one * 1.02f,
                    slashTintColor = new Color(0.54f, 0.94f, 0.78f, 1f),
                    castAccentColor = new Color(0.96f, 0.80f, 0.38f, 1f),
                    sfxTag = "sfx_megaphone_blast",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "IzayoiKatana",
                    displayName = "十六萤黑金太刀",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfIzayoiKatana,
                    fallbackMesh = LoadPrimaryMesh("Weapon_IzayoiKatana.obj"),
                    fallbackMaterial = izayoiGearMat,
                    // Held clearly outside Izayoi's wide white sleeve: >=80% full curved silver blade visible from Front, 3/4, AND Back!
                    localPositionOffset = new Vector3(0.068f, 0.042f, 0.032f),
                    localEulerOffset = new Vector3(-25f, -42f, 29f),
                    localScale = Vector3.one * 1.04f,
                    slashTintColor = new Color(0.92f, 0.96f, 0.66f, 1f),
                    castAccentColor = new Color(0.96f, 0.84f, 0.42f, 1f),
                    sfxTag = "sfx_katana_slash",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "LikoAlienPistol",
                    displayName = "外星胡萝卜汁手枪",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfLikoAlienPistol,
                    fallbackMesh = LoadPrimaryMesh("Weapon_LikoAlienPistol.obj"),
                    fallbackMaterial = likoPistolMat,
                    // Held clearly outside Liko's puffy white lantern sleeve & cheek, aimed level-forward so barrel + glowing carrot juice canister read cleanly at 53 px/m!
                    localPositionOffset = new Vector3(0.068f, -0.012f, 0.072f),
                    localEulerOffset = new Vector3(34f, -14f, 8f),
                    localScale = Vector3.one * 1.12f,
                    slashTintColor = new Color(1.00f, 0.56f, 0.24f, 1f),
                    castAccentColor = new Color(1.00f, 0.48f, 0.26f, 1f),
                    sfxTag = "sfx_alien_pistol",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "PrimogemCrystal",
                    displayName = "原石星晶",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfPrimogemCrystal,
                    fallbackMesh = LoadPrimaryMesh("Weapon_PrimogemCrystal.obj"),
                    fallbackMaterial = primogemMat,
                    // Snappy floating follow anchored cleanly beside Mizuki's right hand (decoupled from wild ArmR twists, angled for 34-deg top-down!)
                    localPositionOffset = Vector3.zero,
                    localEulerOffset = Vector3.zero,
                    localScale = Vector3.one * 1.14f,
                    slashTintColor = new Color(0.76f, 0.90f, 1.00f, 1f),
                    castAccentColor = new Color(0.96f, 0.72f, 0.94f, 1f),
                    sfxTag = "sfx_primogem_chime",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "KioiLantern",
                    displayName = "悬浮幽焰提灯",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfKioiLantern,
                    fallbackMesh = LoadPrimaryMesh("Weapon_KioiLantern_Body.obj"),
                    fallbackMaterial = kioiLanternMat,
                    // Large upright mystical floating lantern via PixelFloatingGemMotion (clear front-right open air, NO chain, ZERO floor drag, bold orbiting sparks!)
                    localPositionOffset = Vector3.zero,
                    localEulerOffset = Vector3.zero,
                    localScale = Vector3.one * 1.58f,
                    slashTintColor = new Color(0.58f, 0.94f, 0.96f, 1f),
                    castAccentColor = new Color(0.68f, 0.78f, 1.00f, 1f),
                    sfxTag = "sfx_lantern_wisp",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "XiaoKioiGuitar",
                    displayName = "蔚蓝幽灵电吉他",
                    slot = WeaponEquipSlot.LeftHand,
                    weaponPrefab = pfXiaoKioiGuitar,
                    fallbackMesh = LoadPrimaryMesh("Weapon_XiaoKioiGuitar.obj"),
                    fallbackMaterial = xiaoKioiGuitarMat,
                    // Mounted natively on HandLSocket (decoupled from right-hand tool animations!), slung low across cloak matching reference photo (ZERO face occlusion!)
                    localPositionOffset = Vector3.zero,
                    localEulerOffset = Vector3.zero,
                    localScale = Vector3.one * 0.88f,
                    slashTintColor = new Color(0.24f, 0.62f, 1.00f, 1f),
                    castAccentColor = new Color(0.46f, 0.94f, 0.88f, 1f),
                    sfxTag = "sfx_guitar_chord",
                    showDuringVictory = false
                },
                new WeaponDefinition
                {
                    weaponId = "MeiScythe",
                    displayName = "圣白蝶翼大镰刀",
                    slot = WeaponEquipSlot.RightHand,
                    weaponPrefab = pfMeiScythe,
                    fallbackMesh = LoadPrimaryMesh("Weapon_MeiScythe_Body.obj"),
                    fallbackMaterial = meiScytheMat,
                    // Heroic diagonal scythe hold fanned cleanly outward to Mei's right side (zero face overlap, broadside crescent blade + glowing butterfly wings visible in Front/3-4/Back!)
                    localPositionOffset = new Vector3(0.148f, 0.105f, 0.032f),
                    localEulerOffset = new Vector3(-16f, 52f, -20f),
                    localScale = Vector3.one * 1.04f,
                    slashTintColor = new Color(0.95f, 0.56f, 0.98f, 1f),
                    castAccentColor = new Color(0.86f, 0.62f, 1.00f, 1f),
                    sfxTag = "sfx_scythe_crescent",
                    showDuringVictory = false
                },
            };

            // Canonical character bindings: left hand stays cleanly empty by default (Guard projects a forward Force-Field Barrier VFX!)
            catalog.characterBindings = new[]
            {
                new CharacterWeaponBinding { characterId = "Chu2u",                defaultRightWeaponId = "CosmicCatPillow", defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "Chu2uAlien",           defaultRightWeaponId = "CosmicCatPillow", defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "KomatsuMidori",        defaultRightWeaponId = "WateringCan",     defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "Sumire",               defaultRightWeaponId = "WisteriaGrimoire",defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "Diudiu",               defaultRightWeaponId = "GiantSteelSpoon", defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "Buxianghuola",         defaultRightWeaponId = "GreatGohei",      defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "BuxianghuolaSwimsuit", defaultRightWeaponId = "KaguraSuzu",      defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "Hazel",                defaultRightWeaponId = "Megaphone",       defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "HazelSchool",          defaultRightWeaponId = "Megaphone",       defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "HazelChef",            defaultRightWeaponId = "Megaphone",       defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "HazelWhiteDress",      defaultRightWeaponId = "Megaphone",       defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "Izayoi",               defaultRightWeaponId = "IzayoiKatana",    defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "Liko",                 defaultRightWeaponId = "LikoAlienPistol", defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "Mizuki",               defaultRightWeaponId = "PrimogemCrystal", defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "MizukiWitch",          defaultRightWeaponId = "PrimogemCrystal", defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "MizukiJirai",          defaultRightWeaponId = "PrimogemCrystal", defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "Kioi",                 defaultRightWeaponId = "KioiLantern",     defaultLeftWeaponId = "" },
                new CharacterWeaponBinding { characterId = "XiaoKioi",             defaultRightWeaponId = "",                defaultLeftWeaponId = "XiaoKioiGuitar" },
                new CharacterWeaponBinding { characterId = "Mei",                  defaultRightWeaponId = "MeiScythe",       defaultLeftWeaponId = "" },
            };

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        public static CharacterWeaponCatalog LoadOrBuildCatalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<CharacterWeaponCatalog>(DefaultCatalogPath);
            if (cat != null && cat.weapons != null && cat.weapons.Length >= 14 &&
                cat.characterBindings != null && cat.characterBindings.Length >= 19 &&
                cat.GetWeapon("CosmicCatPillow")?.weaponPrefab != null &&
                cat.GetWeapon("GreatGohei")?.weaponPrefab != null &&
                cat.GetWeapon("KaguraSuzu")?.weaponPrefab != null &&
                cat.GetWeapon("GiantSteelSpoon")?.weaponPrefab != null &&
                cat.GetWeapon("WateringCan")?.weaponPrefab != null &&
                cat.GetWeapon("Megaphone")?.weaponPrefab != null &&
                cat.GetWeapon("IzayoiKatana")?.weaponPrefab != null &&
                cat.GetWeapon("LikoAlienPistol")?.weaponPrefab != null &&
                cat.GetWeapon("PrimogemCrystal")?.weaponPrefab != null &&
                cat.GetWeapon("KioiLantern")?.weaponPrefab != null &&
                cat.GetWeapon("XiaoKioiGuitar")?.weaponPrefab != null &&
                cat.GetWeapon("MeiScythe")?.weaponPrefab != null &&
                cat.GetWeapon("MiniShield") == null)
            {
                return cat;
            }
            return BuildAllSignatureWeapons();
        }

        private static Material BuildOrLoadSharedWeaponMaterial()
        {
            Texture2D palTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapons_Palette.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for signature weapons.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(SharedWeaponMatPath);
            if (mat == null)
            {
                mat = new Material(toonShader);
                AssetDatabase.CreateAsset(mat, SharedWeaponMatPath);
            }
            else
            {
                mat.shader = toonShader;
            }

            mat.SetTexture("_BaseMap", palTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowTint", new Color(0.64f, 0.68f, 0.82f, 1f));
            mat.SetColor("_OutlineColor", new Color(0.22f, 0.20f, 0.31f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildOrLoadCosmicPillowMaterial()
        {
            Texture2D coverTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_CosmicCatPillow.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for CosmicCatPillow.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(CosmicPillowMatPath);
            if (mat == null)
            {
                mat = new Material(toonShader);
                AssetDatabase.CreateAsset(mat, CosmicPillowMatPath);
            }
            else
            {
                mat.shader = toonShader;
            }

            mat.SetTexture("_BaseMap", coverTex);
            mat.SetColor("_BaseColor", Color.white);
            // Soft bright warm creamy-sage cushion shading so the plush pillow stays milky-ivory & huggable!
            mat.SetColor("_ShadowTint", new Color(0.82f, 0.87f, 0.80f, 1f));
            mat.SetColor("_OutlineColor", new Color(0.24f, 0.28f, 0.25f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildOrLoadMegaphoneMaterial()
        {
            Texture2D palTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_Megaphone_Palette.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for Megaphone.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MegaphoneMatPath);
            if (mat == null)
            {
                mat = new Material(toonShader);
                AssetDatabase.CreateAsset(mat, MegaphoneMatPath);
            }
            else
            {
                mat.shader = toonShader;
            }

            mat.SetTexture("_BaseMap", palTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowTint", new Color(0.64f, 0.68f, 0.82f, 1f));
            mat.SetColor("_OutlineColor", new Color(0.22f, 0.20f, 0.31f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material BuildOrLoadIzayoiGearMaterial()
        {
            Texture2D palTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_IzayoiGear_Palette.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for IzayoiGear.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(IzayoiGearMatPath);
            if (mat == null)
            {
                mat = new Material(toonShader);
                AssetDatabase.CreateAsset(mat, IzayoiGearMatPath);
            }
            else
            {
                mat.shader = toonShader;
            }

            mat.SetTexture("_BaseMap", palTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowTint", new Color(0.64f, 0.68f, 0.82f, 1f));
            mat.SetColor("_OutlineColor", new Color(0.22f, 0.20f, 0.31f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildOrLoadLikoAlienPistolMaterial()
        {
            Texture2D palTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_LikoAlienPistol_Palette.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for LikoAlienPistol.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(LikoAlienPistolMatPath);
            if (mat == null)
            {
                mat = new Material(toonShader);
                AssetDatabase.CreateAsset(mat, LikoAlienPistolMatPath);
            }
            else
            {
                mat.shader = toonShader;
            }

            mat.SetTexture("_BaseMap", palTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowTint", new Color(0.64f, 0.68f, 0.82f, 1f));
            mat.SetColor("_OutlineColor", new Color(0.22f, 0.20f, 0.31f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildOrLoadPrimogemCrystalMaterial()
        {
            Texture2D palTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_PrimogemCrystal_Palette.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for PrimogemCrystal.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(PrimogemCrystalMatPath);
            if (mat == null)
            {
                mat = new Material(toonShader);
                AssetDatabase.CreateAsset(mat, PrimogemCrystalMatPath);
            }
            else
            {
                mat.shader = toonShader;
            }

            mat.SetTexture("_BaseMap", palTex);
            mat.SetColor("_BaseColor", Color.white);
            // Bright cool pearl-lavender shadow tint so faceted iridescent gemstone surfaces stay jewel-luminous!
            mat.SetColor("_ShadowTint", new Color(0.80f, 0.84f, 0.96f, 1f));
            mat.SetColor("_OutlineColor", new Color(0.46f, 0.56f, 0.78f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            // SoftChromaticActor (0.25): soft color-tinted crystalline outer outline with zero harsh black internal facet lines!
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 0.25f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Builds Mizuki's floating faceted Genshin-Primogem style iridescent gemstone (`原石星晶`):
        ///   - Main 4-pointed concave cut-crystal bipyramid with raised silver-pearl bezel & 4-quadrant pastel iridescence
        ///   - Twin orbiting miniature diamond crystal sparkles (sakura-pink & crystal-cyan)
        ///   - Zero-GC 12 FPS levitation & shimmer (`PixelFloatingGemMotion`) matching Mizuki's floating bunny ears!
        /// </summary>
        private static GameObject BuildPrimogemCrystalPrefab(Material gemMat)
        {
            string prefabPath = $"{WeaponPrefabDir}/PF_Weapon_PrimogemCrystal.prefab";
            var root = new GameObject("PF_Weapon_PrimogemCrystal");
            try
            {
                var gemPivot = new GameObject("GemFloatRoot").transform;
                gemPivot.SetParent(root.transform, false);
                gemPivot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                MountObjPart(gemPivot, "Weapon_PrimogemCrystal.obj", "Mesh_PrimogemCrystal", gemMat);

                var shardPink = new GameObject("OrbitShard_Pink").transform;
                shardPink.SetParent(root.transform, false);
                shardPink.SetLocalPositionAndRotation(new Vector3(0.245f, 0.045f, 0.02f), Quaternion.identity);
                MountObjPart(shardPink, "Weapon_PrimogemCrystal_ShardPink.obj", "Mesh_ShardPink", gemMat);

                var shardCyan = new GameObject("OrbitShard_Cyan").transform;
                shardCyan.SetParent(root.transform, false);
                shardCyan.SetLocalPositionAndRotation(new Vector3(-0.245f, -0.045f, -0.02f), Quaternion.identity);
                MountObjPart(shardCyan, "Weapon_PrimogemCrystal_ShardCyan.obj", "Mesh_ShardCyan", gemMat);

                var gemMotion = root.AddComponent<PixelFloatingGemMotion>();
                gemMotion.Configure(
                    gemPivot,
                    new[] { shardPink, shardCyan },
                    charOffset: new Vector3(0.30f, 0.27f, 0.08f),
                    stiffness: 24f,
                    damping: 0.78f,
                    driftRadius: 0.25f,
                    topDownPitch: -26f,
                    billboardTopDown: true,
                    hoverAmpY: 0.020f,
                    hoverAmpX: 0.007f,
                    yawRock: 10f,
                    rollRock: 5f,
                    pitchRock: 4f,
                    speed: 1.75f,
                    radius: 0.280f,
                    vertAmp: 0.072f,
                    orbSpeed: 1.55f,
                    phase: 0.25f);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new System.InvalidOperationException($"Failed to save PrimogemCrystal prefab: {prefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildIzayoiBackSayaPrefab(Material mat)
        {
            string prefabPath = $"{WeaponPrefabDir}/PF_Weapon_IzayoiBackSaya.prefab";
            var root = new GameObject("PF_Weapon_IzayoiBackSaya");
            try
            {
                MountObjPart(root.transform, "Weapon_IzayoiBackSaya.obj", "Part_IzayoiBackSaya_Scabbard", mat);
                MountObjPart(root.transform, "Weapon_IzayoiBackSaya_Hilt.obj", "Part_IzayoiBackSaya_Hilt", mat);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new System.InvalidOperationException($"Failed to save IzayoiBackSaya prefab: {prefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject ImportWeaponObj(string fileName)
        {
            string path = $"{WeaponsArtDir}/{fileName}";
            if (!(AssetImporter.GetAtPath(path) is ModelImporter imp))
                throw new System.InvalidOperationException($"Missing signature weapon OBJ: {path}");

            imp.importAnimation = false;
            imp.importBlendShapes = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.generateSecondaryUV = false;
            imp.isReadable = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.globalScale = 1f;
            imp.useFileScale = false;
            imp.importNormals = ModelImporterNormals.Import;
            imp.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<GameObject>(path)
                ?? throw new System.InvalidOperationException($"Failed to load weapon OBJ: {path}");
        }

        public static Mesh LoadPrimaryMesh(string objFileName)
        {
            string path = $"{WeaponsArtDir}/{objFileName}";
            if (!File.Exists(Path.GetFullPath(path))) return null;
            var go = ImportWeaponObj(objFileName);
            var mf = go != null ? go.GetComponentInChildren<MeshFilter>(true) : null;
            return mf != null ? mf.sharedMesh : null;
        }

        private static Transform MountObjPart(Transform parent, string objFileName, string partName, Material mat)
        {
            var asset = ImportWeaponObj(objFileName);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            inst.name = partName;
            inst.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            inst.transform.localScale = Vector3.one;
            foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>();
                int sub = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                var slots = new Material[sub];
                for (int i = 0; i < sub; i++) slots[i] = mat;
                mr.sharedMaterials = slots;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
            return inst.transform;
        }

        /// <summary>
        /// Builds Chu2u's Giant Soft Zero-Gravity Cosmic Cat Bolster Pillow (`大宇宙猫无重力抱枕`):
        ///   - Dreamy 12 FPS weightless float + velocity-driven marshmallow squash-and-stretch (`PixelZeroGPlushMotion`)
        ///   - 4 independent ZERO-GRAVITY (`gravity = 0f`, `enableZeroGFloat = true`) `PixelSpringBone` chains:
        ///       1. `PillowTop` (2-seg upward plush torso -> Cosmic Cat head & ears)
        ///       2. `PillowBot` (2-seg downward plush belly -> Saturn bolster foot)
        ///       3 & 4. `PillowAntL` & `PillowAntR` (bouncy pastel-green alien antennae on top of head!)
        /// </summary>
        private static GameObject BuildCosmicCatPillowPrefab(Material pillowMat)
        {
            string prefabPath = $"{WeaponPrefabDir}/PF_Weapon_CosmicCatPillow.prefab";
            var root = new GameObject("PF_Weapon_CosmicCatPillow");
            try
            {
                var floatRoot = new GameObject("PlushFloatRoot").transform;
                floatRoot.SetParent(root.transform, false);
                floatRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

                Transform leafCore = MountObjPart(floatRoot, "Weapon_CosmicCatPillow_Core.obj", "Mesh_PillowCore", pillowMat);

                // 1. Upper 2-segment zero-gravity plush bolster chain (`PillowTop_0` -> `PillowTop_1` head + cat ears)
                var top0 = new GameObject("PillowTop_Pivot_0").transform;
                top0.SetParent(floatRoot, false);
                top0.SetLocalPositionAndRotation(new Vector3(0f, 0.075f, 0f), Quaternion.identity);
                Transform leafTop0 = MountObjPart(top0, "Weapon_CosmicCatPillow_Top_0.obj", "Part_PillowTop_0", pillowMat);

                var top1 = new GameObject("PillowTop_Pivot_1").transform;
                top1.SetParent(top0, false);
                top1.SetLocalPositionAndRotation(new Vector3(0f, 0.170f, 0f), Quaternion.identity);
                Transform leafTop1 = MountObjPart(top1, "Weapon_CosmicCatPillow_Top_1.obj", "Part_PillowTop_1", pillowMat);

                var sbTop = top0.gameObject.AddComponent<PixelSpringBone>();
                sbTop.ConfigureChain(
                    new[] { top0, top1 },
                    new Vector3(0f, 0.245f, 0f),
                    springStiffness: 0.52f,
                    dampingRatio: 0.34f,
                    gravity: 0f,
                    maxConeDeg: 11f,
                    tipScale: 0.72f,
                    excludeRoot: false,
                    colliders: null,
                    colliderTipRadius: 0.055f,
                    floorCollision: true,
                    floorRef: root.transform,
                    floorOffsetY: 0.02f,
                    breezeAmplitude: 0.28f,
                    breezePhase: 0.20f,
                    breezeSpeed: 1.25f,
                    enableZeroGFloat: true);

                // 2 & 3. Twin bouncy zero-gravity alien antennae mounted on top of the Cosmic Cat head (`top1`)
                var antL = new GameObject("PillowAntL_Pivot").transform;
                antL.SetParent(top1, false);
                antL.SetLocalPositionAndRotation(new Vector3(-0.034f, 0.224f, 0.008f), Quaternion.identity);
                MountObjPart(antL, "Weapon_CosmicCatPillow_AntL.obj", "Part_PillowAntL", pillowMat);
                var sbAntL = antL.gameObject.AddComponent<PixelSpringBone>();
                sbAntL.ConfigureSingleBone(
                    antL,
                    new Vector3(-0.032f, 0.115f, 0f),
                    springStiffness: 0.42f,
                    dampingRatio: 0.24f,
                    gravity: 0f,
                    maxConeDeg: 18f,
                    colliders: null,
                    colliderTipRadius: 0.035f,
                    breezeAmplitude: 0.45f,
                    breezePhase: 0.55f,
                    floorCollision: true,
                    floorRef: root.transform,
                    floorOffsetY: 0.02f,
                    breezeSpeed: 1.85f,
                    enableZeroGFloat: true);

                var antR = new GameObject("PillowAntR_Pivot").transform;
                antR.SetParent(top1, false);
                antR.SetLocalPositionAndRotation(new Vector3(0.036f, 0.220f, 0.008f), Quaternion.identity);
                MountObjPart(antR, "Weapon_CosmicCatPillow_AntR.obj", "Part_PillowAntR", pillowMat);
                var sbAntR = antR.gameObject.AddComponent<PixelSpringBone>();
                sbAntR.ConfigureSingleBone(
                    antR,
                    new Vector3(0.044f, 0.105f, 0f),
                    springStiffness: 0.40f,
                    dampingRatio: 0.24f,
                    gravity: 0f,
                    maxConeDeg: 18f,
                    colliders: null,
                    colliderTipRadius: 0.035f,
                    breezeAmplitude: 0.48f,
                    breezePhase: 1.85f,
                    floorCollision: true,
                    floorRef: root.transform,
                    floorOffsetY: 0.02f,
                    breezeSpeed: 1.75f,
                    enableZeroGFloat: true);

                // 4. Lower 2-segment zero-gravity plush bolster chain (`PillowBot_0` -> `PillowBot_1` Saturn foot)
                var bot0 = new GameObject("PillowBot_Pivot_0").transform;
                bot0.SetParent(floatRoot, false);
                bot0.SetLocalPositionAndRotation(new Vector3(0f, -0.075f, 0f), Quaternion.identity);
                Transform leafBot0 = MountObjPart(bot0, "Weapon_CosmicCatPillow_Bot_0.obj", "Part_PillowBot_0", pillowMat);

                var bot1 = new GameObject("PillowBot_Pivot_1").transform;
                bot1.SetParent(bot0, false);
                bot1.SetLocalPositionAndRotation(new Vector3(0f, -0.145f, 0f), Quaternion.identity);
                Transform leafBot1 = MountObjPart(bot1, "Weapon_CosmicCatPillow_Bot_1.obj", "Part_PillowBot_1", pillowMat);

                var sbBot = bot0.gameObject.AddComponent<PixelSpringBone>();
                sbBot.ConfigureChain(
                    new[] { bot0, bot1 },
                    new Vector3(0f, -0.170f, 0f),
                    springStiffness: 0.50f,
                    dampingRatio: 0.34f,
                    gravity: 0f,
                    maxConeDeg: 12f,
                    tipScale: 0.70f,
                    excludeRoot: false,
                    colliders: null,
                    colliderTipRadius: 0.052f,
                    floorCollision: true,
                    floorRef: root.transform,
                    floorOffsetY: 0.02f,
                    breezeAmplitude: 0.30f,
                    breezePhase: 2.35f,
                    breezeSpeed: 1.18f,
                    enableZeroGFloat: true);

                // Zero-gravity weightless hover + subtle firm-stuffed cushion squish ONLY on visual leaf meshes!
                var plush = root.AddComponent<PixelZeroGPlushMotion>();
                plush.Configure(
                    floatRoot,
                    new[] { leafCore, leafTop0, leafTop1, leafBot0, leafBot1 },
                    hoverAmpY: 0.024f,
                    hoverAmpXZ: 0.012f,
                    tiltDeg: 4.0f,
                    speed: 1.25f,
                    idleSquish: 0.018f,
                    accelGain: 0.014f,
                    stiffness: 18f,
                    damping: 0.38f,
                    maxSquish: 0.07f,
                    phase: 0.35f);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new System.InvalidOperationException($"Failed to save CosmicCatPillow prefab: {prefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildSimpleWeaponPrefab(string weaponId, string objFileName, Material mat)
        {
            string prefabPath = $"{WeaponPrefabDir}/PF_Weapon_{weaponId}.prefab";
            var root = new GameObject($"PF_Weapon_{weaponId}");
            try
            {
                MountObjPart(root.transform, objFileName, $"Mesh_{weaponId}", mat);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new System.InvalidOperationException($"Failed to save weapon prefab: {prefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Builds Buxianghuola (Original Shrine-Maid)'s Great Gohei (`大御币`) with
        /// TWIN 2-segment dynamic white stepped zigzag shide paper streamers (`PixelSpringBone`).
        /// </summary>
        private static GameObject BuildGreatGoheiPrefab(Material mat)
        {
            string prefabPath = $"{WeaponPrefabDir}/PF_Weapon_GreatGohei.prefab";
            var root = new GameObject("PF_Weapon_GreatGohei");
            try
            {
                MountObjPart(root.transform, "Weapon_GreatGohei_Body.obj", "GreatGohei_Body", mat);

                // 1 & 2. Left & Right giant white zigzag paper shide hanging from elevated 0.76m crossbar!
                BuildSpringChain(
                    root.transform, "GoheiShideL",
                    new[] { new Vector3(-0.135f, 0.760f, 0f), new Vector3(0f, -0.250f, 0f) },
                    new Vector3(-0.02f, -0.25f, 0f),
                    stiffness: 0.30f, damping: 0.22f, gravity: 0.90f, maxConeDeg: 32f, tipScale: 0.50f,
                    breezeAmp: 0.62f, breezePhase: 0.0f, mat: mat);

                BuildSpringChain(
                    root.transform, "GoheiShideR",
                    new[] { new Vector3(0.135f, 0.760f, 0f), new Vector3(0f, -0.250f, 0f) },
                    new Vector3(0.02f, -0.25f, 0f),
                    stiffness: 0.30f, damping: 0.22f, gravity: 0.90f, maxConeDeg: 32f, tipScale: 0.50f,
                    breezeAmp: 0.62f, breezePhase: 0.95f, mat: mat);

                // 3. Top crimson ceremonial silk ribbon tails fluttering freely from the T-junction mizuhiki bow!
                BuildSpringChain(
                    root.transform, "GoheiRibbon",
                    new[] { new Vector3(0f, 0.730f, 0.032f), new Vector3(0f, -0.220f, 0f) },
                    new Vector3(0f, -0.22f, 0.02f),
                    stiffness: 0.22f, damping: 0.18f, gravity: 0.85f, maxConeDeg: 40f, tipScale: 0.44f,
                    breezeAmp: 0.82f, breezePhase: 1.55f, mat: mat);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new System.InvalidOperationException($"Failed to save GreatGohei prefab: {prefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Builds Buxianghuola (Swimsuit)'s Three-Tier Golden Kagura Suzu +
        /// Refined Pastel-Jewel 5-Color Silk Ribbons (Amethyst Purple, Silk White, Coral-Vermilion, Soft Lemon Gold, Jade-Mint)!
        /// </summary>
        private static GameObject BuildKaguraSuzuPrefab(Material mat)
        {
            string prefabPath = $"{WeaponPrefabDir}/PF_Weapon_KaguraSuzu.prefab";
            var root = new GameObject("PF_Weapon_KaguraSuzu");
            try
            {
                MountObjPart(root.transform, "Weapon_KaguraSuzu_Body.obj", "KaguraSuzu_Body", mat);

                BuildSpringChain(
                    root.transform, "SuzuRibbonA",
                    new[] { new Vector3(0f, -0.172f, 0.007f), new Vector3(0f, -0.220f, 0f), new Vector3(0f, -0.220f, 0f) },
                    new Vector3(0f, -0.24f, 0f),
                    stiffness: 0.24f, damping: 0.20f, gravity: 0.85f, maxConeDeg: 38f, tipScale: 0.45f,
                    breezeAmp: 0.72f, breezePhase: 0.0f, mat: mat);

                BuildSpringChain(
                    root.transform, "SuzuRibbonB",
                    new[] { new Vector3(0f, -0.175f, -0.018f), new Vector3(0f, -0.215f, 0f), new Vector3(0f, -0.215f, 0f) },
                    new Vector3(0f, -0.22f, 0f),
                    stiffness: 0.21f, damping: 0.18f, gravity: 0.80f, maxConeDeg: 42f, tipScale: 0.42f,
                    breezeAmp: 0.82f, breezePhase: 1.35f, mat: mat);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new System.InvalidOperationException($"Failed to save KaguraSuzu prefab: {prefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildSpringChain(
            Transform weaponRoot,
            string chainPrefix,
            Vector3[] localOffsets,
            Vector3 tipLocal,
            float stiffness,
            float damping,
            float gravity,
            float maxConeDeg,
            float tipScale,
            float breezeAmp,
            float breezePhase,
            Material mat)
        {
            int segCount = localOffsets.Length;
            var chainBones = new Transform[segCount];
            Transform parent = weaponRoot;
            for (int i = 0; i < segCount; i++)
            {
                var pivot = new GameObject($"{chainPrefix}_Pivot_{i}").transform;
                pivot.SetParent(parent, false);
                pivot.localPosition = localOffsets[i];
                pivot.localRotation = Quaternion.identity;
                MountObjPart(pivot, $"Weapon_{chainPrefix}_{i}.obj", $"Part_{chainPrefix}_{i}", mat);
                chainBones[i] = pivot;
                parent = pivot;
            }

            var sb = chainBones[0].gameObject.AddComponent<PixelSpringBone>();
            sb.ConfigureChain(
                chainBones, tipLocal,
                springStiffness: stiffness,
                dampingRatio: damping,
                gravity: gravity,
                maxConeDeg: maxConeDeg,
                tipScale: tipScale,
                excludeRoot: false,
                colliders: null,
                colliderTipRadius: 0.030f,
                floorCollision: true,
                floorRef: weaponRoot,
                floorOffsetY: 0.02f,
                breezeAmplitude: breezeAmp,
                breezePhase: breezePhase);
        }

        private static Material BuildOrLoadKioiLanternMaterial()
        {
            Texture2D palTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_KioiLantern_Palette.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for KioiLantern.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(KioiLanternMatPath);
            if (mat == null) { mat = new Material(toonShader); AssetDatabase.CreateAsset(mat, KioiLanternMatPath); }
            else { mat.shader = toonShader; }
            mat.SetTexture("_BaseMap", palTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowTint", new Color(0.76f, 0.80f, 0.92f, 1f));
            mat.SetColor("_OutlineColor", new Color(0.22f, 0.24f, 0.34f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildOrLoadKioiLanternGlassMaterial()
        {
            Shader veilShader = Shader.Find("Chu2u/PixelTranslucentVeil");
            if (veilShader == null) veilShader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(KioiLanternGlassMatPath);
            if (mat == null) { mat = new Material(veilShader); AssetDatabase.CreateAsset(mat, KioiLanternGlassMatPath); }
            else { mat.shader = veilShader; }
            mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            mat.SetColor("_BaseColor", new Color(0.56f, 0.62f, 0.92f, 0.44f));
            if (mat.HasProperty("_AlphaScale")) mat.SetFloat("_AlphaScale", 1.0f);
            if (mat.HasProperty("_FresnelColor")) mat.SetColor("_FresnelColor", new Color(0.84f, 0.94f, 1.0f, 1.0f));
            if (mat.HasProperty("_FresnelPower")) mat.SetFloat("_FresnelPower", 2.2f);
            if (mat.HasProperty("_FresnelStrength")) mat.SetFloat("_FresnelStrength", 0.38f);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", new Color(0.56f, 0.58f, 0.82f, 1.0f));
            if (mat.HasProperty("_AmbientLift")) mat.SetFloat("_AmbientLift", 0.30f);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.08f, 0.12f, 0.24f, 0f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildOrLoadKioiLanternFlameMaterial()
        {
            Texture2D palTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_KioiLantern_Palette.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for KioiLantern flame.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(KioiLanternFlameMatPath);
            if (mat == null) { mat = new Material(toonShader); AssetDatabase.CreateAsset(mat, KioiLanternFlameMatPath); }
            else { mat.shader = toonShader; }
            mat.SetTexture("_BaseMap", palTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowTint", new Color(0.66f, 0.94f, 0.98f, 1f));
            mat.SetFloat("_AmbientStrength", 0.65f);
            mat.SetColor("_RimColor", new Color(0.86f, 1.0f, 0.98f, 0.85f));
            mat.SetFloat("_RimPower", 1.8f);
            mat.SetColor("_EmissionColor", new Color(0.38f, 0.74f, 0.80f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            // Profile 0.50 (Luminous Glow Contour): glowing cyan-white contour inside translucent glass!
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 0.50f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Builds Kioi's Large Floating Ghost-Flame Lantern (`悬浮幽焰提灯`) via PixelFloatingGemMotion:
        ///   - Chainless upright mystical levitation cleanly beside Kioi's right sleeve (ZERO floor collision or wild swinging!)
        ///   - Scaled up boldly (1.38x) so silver crown ring, dark-indigo frame, smoky glass & glowing spiral ghost-flame read super crisply at 53 px/m!
        ///   - 4 large luminous cyan-white ghost-flame motes orbiting dynamically in 3D at 12 FPS!
        /// </summary>
        private static GameObject BuildKioiLanternPrefab(Material bodyMat, Material glassMat, Material flameMat)
        {
            string prefabPath = $"{WeaponPrefabDir}/PF_Weapon_KioiLantern.prefab";
            var root = new GameObject("PF_Weapon_KioiLantern");
            try
            {
                var floatPivot = new GameObject("KioiLantern_FloatRoot").transform;
                floatPivot.SetParent(root.transform, false);
                floatPivot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

                // Center the lantern body visually around floatPivot (0, 0, 0) so hover & 3D orbit motes encircle the glowing flame core!
                var lanternBodyRoot = new GameObject("KioiLantern_Center").transform;
                lanternBodyRoot.SetParent(floatPivot, false);
                lanternBodyRoot.SetLocalPositionAndRotation(new Vector3(0f, 0.145f, 0f), Quaternion.identity);

                // Decorative floating silver top ring crown (no dangling chain!)
                var crownRing = new GameObject("KioiLantern_TopRing").transform;
                crownRing.SetParent(lanternBodyRoot, false);
                crownRing.SetLocalPositionAndRotation(new Vector3(0f, 0.032f, 0f), Quaternion.identity);
                MountObjPart(crownRing, "Weapon_KioiLantern_Handle.obj", "KioiLantern_Handle", bodyMat);

                MountObjPart(lanternBodyRoot, "Weapon_KioiLantern_Body.obj", "KioiLantern_Body", bodyMat);

                Transform glassT = MountObjPart(lanternBodyRoot, "Weapon_KioiLantern_Glass.obj", "KioiLantern_Glass", glassMat);
                foreach (var mr in glassT.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }

                // Bold glowing spiral ghost-flame core inside lantern (Profile 0.50 luminous white-cyan rim!)
                var flamePivot = new GameObject("KioiLantern_FlamePivot").transform;
                flamePivot.SetParent(lanternBodyRoot, false);
                flamePivot.SetLocalPositionAndRotation(new Vector3(0f, -0.148f, 0f), Quaternion.identity);
                flamePivot.localScale = Vector3.one * 1.18f;
                Transform flameT = MountObjPart(flamePivot, "Weapon_KioiLantern_Flame.obj", "KioiLantern_Flame", flameMat);
                foreach (var mr in flameT.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }

                // 4 bold glowing cyan-white ghost-flame motes orbiting magically around the floating lantern in 12 FPS!
                var orbitMotes = new Transform[4];
                float[] moteScales = { 2.25f, 1.90f, 2.10f, 1.75f };
                for (int mi = 0; mi < orbitMotes.Length; mi++)
                {
                    var mp = new GameObject($"KioiLantern_OrbitMote_{mi}").transform;
                    mp.SetParent(root.transform, false);
                    mp.localScale = Vector3.one * moteScales[mi];
                    Transform mt = MountObjPart(mp, "Weapon_KioiLantern_Mote.obj", $"Mote_{mi}", flameMat);
                    foreach (var mr in mt.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                    }
                    orbitMotes[mi] = mp;
                }

                // Upright mystical levitation in clear front-right open air beside Kioi (outside veil & sleeve, y >= 0.48m -> ZERO floor contact ever!)
                var gemMotion = root.AddComponent<PixelFloatingGemMotion>();
                gemMotion.Configure(
                    floatPivot,
                    orbitMotes,
                    charOffset: new Vector3(0.32f, 0.22f, 0.44f),
                    stiffness: 20f,
                    damping: 0.76f,
                    driftRadius: 0.18f,
                    topDownPitch: -10f,
                    billboardTopDown: false,
                    hoverAmpY: 0.028f,
                    hoverAmpX: 0.008f,
                    yawRock: 8f,
                    rollRock: 4.5f,
                    pitchRock: 3.5f,
                    speed: 2.05f,
                    radius: 0.28f,
                    vertAmp: 0.10f,
                    orbSpeed: 2.05f,
                    phase: 0.35f,
                    minFloorH: 0.48f);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new System.InvalidOperationException($"Failed to save KioiLantern prefab: {prefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Material BuildOrLoadXiaoKioiGuitarMaterial()
        {
            Texture2D palTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_XiaoKioiGuitar_Palette.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for XiaoKioiGuitar.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(XiaoKioiGuitarMatPath);
            if (mat == null) { mat = new Material(toonShader); AssetDatabase.CreateAsset(mat, XiaoKioiGuitarMatPath); }
            else { mat.shader = toonShader; }
            mat.SetTexture("_BaseMap", palTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowTint", new Color(0.76f, 0.80f, 0.92f, 1f));
            mat.SetColor("_OutlineColor", new Color(0.16f, 0.20f, 0.34f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Builds XiaoKioi's Cobalt Royal-Blue Electric Bass Guitar (`蔚蓝幽灵电吉他`):
        ///   - Pure upright floating hold via PixelFloatingGemMotion (100% decoupled from ArmR swing for armless XiaoKioi!)
        ///   - Slung cleanly diagonally across her snowy ghost cloak: cobalt body viewer-left, maple headstock slanting up-right!
        /// </summary>
        private static GameObject BuildXiaoKioiGuitarPrefab(Material guitarMat)
        {
            string prefabPath = $"{WeaponPrefabDir}/PF_Weapon_XiaoKioiGuitar.prefab";
            var root = new GameObject("PF_Weapon_XiaoKioiGuitar");
            try
            {
                var floatPivot = new GameObject("XiaoKioiGuitar_FloatRoot").transform;
                floatPivot.SetParent(root.transform, false);
                floatPivot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

                var tiltPivot = new GameObject("XiaoKioiGuitar_Tilt").transform;
                tiltPivot.SetParent(floatPivot, false);
                // Matches reference photo: cobalt body rests at viewer lower-left cloak hem, neck slants cleanly up-right past lower collar (ZERO face occlusion!)
                tiltPivot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 0f, -26f));
                MountObjPart(tiltPivot, "Weapon_XiaoKioiGuitar.obj", "XiaoKioiGuitar_Body", guitarMat);

                var gemMotion = root.AddComponent<PixelFloatingGemMotion>();
                gemMotion.Configure(
                    floatPivot,
                    System.Array.Empty<Transform>(),
                    charOffset: new Vector3(0.395f, -0.040f, 0.155f),
                    stiffness: 24f,
                    damping: 0.78f,
                    driftRadius: 0.14f,
                    topDownPitch: -12f,
                    billboardTopDown: false,
                    hoverAmpY: 0.012f,
                    hoverAmpX: 0.004f,
                    yawRock: 4.5f,
                    rollRock: 3.0f,
                    pitchRock: 2.0f,
                    speed: 2.25f,
                    radius: 0.12f,
                    vertAmp: 0.02f,
                    orbSpeed: 1.0f,
                    phase: 0.2f,
                    minFloorH: 0.22f);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new System.InvalidOperationException($"Failed to save XiaoKioiGuitar prefab: {prefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Material BuildOrLoadMeiScytheMaterial()
        {
            Texture2D palTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_MeiScythe_Palette.png", TextureWrapMode.Clamp, false);
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            if (toonShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelToonLit shader for MeiScythe.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MeiScytheMatPath);
            if (mat == null) { mat = new Material(toonShader); AssetDatabase.CreateAsset(mat, MeiScytheMatPath); }
            else { mat.shader = toonShader; }
            mat.SetTexture("_BaseMap", palTex);
            mat.SetColor("_BaseColor", Color.white);
            // Cool pale-lavender shadow tint so the holy-white engraved crescent blade stays crisp & sculpted at 53 px/m!
            mat.SetColor("_ShadowTint", new Color(0.74f, 0.72f, 0.88f, 1f));
            mat.SetColor("_OutlineColor", new Color(0.24f, 0.18f, 0.34f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildOrLoadMeiScytheWingMaterial()
        {
            Texture2D wingTex = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{WeaponsArtDir}/Tex_Weapon_MeiScythe_Wing.png", TextureWrapMode.Clamp, true);
            Shader wingShader = Shader.Find("Chu2u/PixelLuminousWing");
            if (wingShader == null)
                wingShader = Shader.Find("Chu2u/PixelToonLit");
            if (wingShader == null)
                throw new System.InvalidOperationException("Missing Chu2u/PixelLuminousWing shader for MeiScythe.");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MeiScytheWingMatPath);
            if (mat == null) { mat = new Material(wingShader); AssetDatabase.CreateAsset(mat, MeiScytheWingMatPath); }
            else { mat.shader = wingShader; }
            mat.SetTexture("_BaseMap", wingTex);
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_GlowColor")) mat.SetColor("_GlowColor", new Color(0.98f, 0.68f, 1.00f, 1f));
            if (mat.HasProperty("_GlowStrength")) mat.SetFloat("_GlowStrength", 0.42f);
            if (mat.HasProperty("_PulseSpeed")) mat.SetFloat("_PulseSpeed", 2.4f);
            if (mat.HasProperty("_PulseAmount")) mat.SetFloat("_PulseAmount", 0.20f);
            if (mat.HasProperty("_AlphaCutoff")) mat.SetFloat("_AlphaCutoff", 0.25f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 0.50f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Builds Mei's Holy-White Butterfly-Wing Crescent Scythe (`圣白蝶翼大镰刀`):
        ///   - ~1.51m silver-white shaft + massive carved crescent blade + purple rose pommel + crystal spike
        ///   - 3 floating holy-white diamond crystals (12 FPS hover & shimmer)
        ///   - Luminous pink-lavender butterfly wings (3-part 12 FPS flutter breathing, _InternalOutlineMask = 0.50 bright white edge)
        ///   - Dual 2-segment PixelSpringBone ribbon streamers (blade wrap streamer + pommel purple ribbon) with floor collision!
        /// </summary>
        private static GameObject BuildMeiScythePrefab(Material bodyMat, Material wingMat)
        {
            string prefabPath = $"{WeaponPrefabDir}/PF_Weapon_MeiScythe.prefab";
            var root = new GameObject("PF_Weapon_MeiScythe");
            try
            {
                MountObjPart(root.transform, "Weapon_MeiScythe_Body.obj", "MeiScythe_Body", bodyMat);

                var crystalsPivot = new GameObject("MeiScythe_CrystalsPivot").transform;
                crystalsPivot.SetParent(root.transform, false);
                crystalsPivot.SetLocalPositionAndRotation(new Vector3(0.060f, 0.960f, 0.000f), Quaternion.identity);
                MountObjPart(crystalsPivot, "Weapon_MeiScythe_Crystals.obj", "MeiScythe_Crystals", bodyMat);

                var wingBase = new GameObject("MeiScythe_WingBase").transform;
                wingBase.SetParent(root.transform, false);
                wingBase.SetLocalPositionAndRotation(new Vector3(0.064f, 0.768f, 0.000f), Quaternion.identity);

                var wingUpperPivot = new GameObject("MeiScythe_WingUpperPivot").transform;
                wingUpperPivot.SetParent(wingBase, false);
                wingUpperPivot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                Transform wu = MountObjPart(wingUpperPivot, "Weapon_MeiScythe_WingUpper.obj", "MeiScythe_WingUpper", wingMat);
                foreach (var mr in wu.GetComponentsInChildren<MeshRenderer>(true)) { mr.shadowCastingMode = ShadowCastingMode.Off; }

                var wingLowerPivot = new GameObject("MeiScythe_WingLowerPivot").transform;
                wingLowerPivot.SetParent(wingBase, false);
                wingLowerPivot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                Transform wl = MountObjPart(wingLowerPivot, "Weapon_MeiScythe_WingLower.obj", "MeiScythe_WingLower", wingMat);
                foreach (var mr in wl.GetComponentsInChildren<MeshRenderer>(true)) { mr.shadowCastingMode = ShadowCastingMode.Off; }

                var wingPetalPivot = new GameObject("MeiScythe_WingPetalPivot").transform;
                wingPetalPivot.SetParent(wingBase, false);
                wingPetalPivot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                Transform wp = MountObjPart(wingPetalPivot, "Weapon_MeiScythe_WingPetal.obj", "MeiScythe_WingPetal", wingMat);
                foreach (var mr in wp.GetComponentsInChildren<MeshRenderer>(true)) { mr.shadowCastingMode = ShadowCastingMode.Off; }

                var scytheMotion = root.AddComponent<PixelScytheWingAndCrystalMotion>();
                scytheMotion.Configure(
                    crystalsPivot,
                    wingUpperPivot,
                    wingLowerPivot,
                    wingPetalPivot,
                    hoverAmpY: 0.018f,
                    rollDeg: 4.5f,
                    flapYaw: 12.5f,
                    flapRoll: 5.0f,
                    flapSpeed: 2.55f,
                    phase: 0.30f);

                // Blade-collar white bandage streamer (2-segment PixelSpringBone)
                var br0 = new GameObject("MeiScythe_BladeRibbon_0").transform;
                br0.SetParent(root.transform, false);
                br0.SetLocalPositionAndRotation(new Vector3(-0.025f, 0.725f, 0.036f), Quaternion.identity);
                MountObjPart(br0, "Weapon_MeiScythe_BladeRibbon_0.obj", "BladeRibbon_0", bodyMat);

                var br1 = new GameObject("MeiScythe_BladeRibbon_1").transform;
                br1.SetParent(br0, false);
                br1.SetLocalPositionAndRotation(new Vector3(0.000f, -0.160f, 0.000f), Quaternion.identity);
                MountObjPart(br1, "Weapon_MeiScythe_BladeRibbon_1.obj", "BladeRibbon_1", bodyMat);

                var sbBladeRib = br0.gameObject.AddComponent<PixelSpringBone>();
                sbBladeRib.ConfigureChain(
                    new[] { br0, br1 },
                    new Vector3(-0.020f, -0.150f, 0.000f),
                    springStiffness: 0.36f, dampingRatio: 0.42f, gravity: 1.05f, maxConeDeg: 38f,
                    tipScale: 1.0f, excludeRoot: false, colliders: null, colliderTipRadius: 0.020f,
                    floorCollision: true, floorRef: root.transform, floorOffsetY: -0.60f,
                    breezeAmplitude: 0.24f, breezePhase: 0.45f);

                // Pommel purple rose ribbon streamer (2-segment PixelSpringBone)
                var pr0 = new GameObject("MeiScythe_PommelRibbon_0").transform;
                pr0.SetParent(root.transform, false);
                pr0.SetLocalPositionAndRotation(new Vector3(0.000f, -0.305f, -0.020f), Quaternion.identity);
                MountObjPart(pr0, "Weapon_MeiScythe_PommelRibbon_0.obj", "PommelRibbon_0", bodyMat);

                var pr1 = new GameObject("MeiScythe_PommelRibbon_1").transform;
                pr1.SetParent(pr0, false);
                pr1.SetLocalPositionAndRotation(new Vector3(0.000f, -0.140f, 0.000f), Quaternion.identity);
                MountObjPart(pr1, "Weapon_MeiScythe_PommelRibbon_1.obj", "PommelRibbon_1", bodyMat);

                var sbPommelRib = pr0.gameObject.AddComponent<PixelSpringBone>();
                sbPommelRib.ConfigureChain(
                    new[] { pr0, pr1 },
                    new Vector3(0.000f, -0.150f, 0.000f),
                    springStiffness: 0.34f, dampingRatio: 0.44f, gravity: 1.10f, maxConeDeg: 34f,
                    tipScale: 1.0f, excludeRoot: false, colliders: null, colliderTipRadius: 0.018f,
                    floorCollision: true, floorRef: root.transform, floorOffsetY: -0.25f,
                    breezeAmplitude: 0.22f, breezePhase: 1.85f);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new System.InvalidOperationException($"Failed to save MeiScythe prefab: {prefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
