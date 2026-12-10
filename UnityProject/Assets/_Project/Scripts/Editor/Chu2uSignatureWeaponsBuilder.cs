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

        [MenuItem("Chu2u/Weapons/Rebuild All Signature Weapons & Catalog")]
        public static CharacterWeaponCatalog BuildAllSignatureWeapons()
        {
            Directory.CreateDirectory(Path.GetFullPath(WeaponPrefabDir));
            Directory.CreateDirectory(Path.GetFullPath(WeaponCatalogDir));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Material weaponMat = BuildOrLoadSharedWeaponMaterial();
            Material pillowMat = BuildOrLoadCosmicPillowMaterial();
            Material masterPropMat = AssetDatabase.LoadAssetAtPath<Material>($"{PaletteMatDir}/M_Chu2u_PaletteMaster.mat");
            Mesh legacyWandMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Models/Props/Mesh_Prop_StarWand.asset");

            GameObject pfCosmicPillow = BuildCosmicCatPillowPrefab(pillowMat);
            GameObject pfWateringCan = BuildSimpleWeaponPrefab("WateringCan", "Weapon_WateringCan.obj", weaponMat);
            GameObject pfGrimoire = BuildSimpleWeaponPrefab("WisteriaGrimoire", "Weapon_WisteriaGrimoire.obj", weaponMat);
            GameObject pfSteelSpoon = BuildSimpleWeaponPrefab("GiantSteelSpoon", "Weapon_GiantSteelSpoon.obj", weaponMat);
            GameObject pfGreatGohei = BuildGreatGoheiPrefab(weaponMat);
            GameObject pfKaguraSuzu = BuildKaguraSuzuPrefab(weaponMat);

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
            };

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        public static CharacterWeaponCatalog LoadOrBuildCatalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<CharacterWeaponCatalog>(DefaultCatalogPath);
            if (cat != null && cat.weapons != null && cat.weapons.Length >= 7 &&
                cat.GetWeapon("CosmicCatPillow")?.weaponPrefab != null &&
                cat.GetWeapon("GreatGohei")?.weaponPrefab != null &&
                cat.GetWeapon("KaguraSuzu")?.weaponPrefab != null &&
                cat.GetWeapon("GiantSteelSpoon")?.weaponPrefab != null &&
                cat.GetWeapon("WateringCan")?.weaponPrefab != null &&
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
    }
}
