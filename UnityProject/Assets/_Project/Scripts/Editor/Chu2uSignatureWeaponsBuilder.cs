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
    /// and CharacterWeaponCatalog_Default.asset:
    ///   - KomatsuMidori       -> WateringCan (white/sage garden watering can with daisy head)
    ///   - Sumire              -> WisteriaGrimoire (gothic black/violet magic grimoire with pink Axolotl charm)
    ///   - Diudiu              -> GiantRicePaddle (oversized bamboo-cream rice paddle)
    ///   - Buxianghuola        -> GreatGohei (ceremonial black/gold Great Gohei + dual 2-seg dynamic white zigzag shide!)
    ///   - BuxianghuolaSwimsuit-> KaguraSuzu (3-tier 12-bell golden Kagura Suzu + refined pastel-jewel 5-color silk ribbons!)
    ///   - Chu2u / Chu2uAlien / Unassigned -> PlaceholderWand (original generic stick Mesh_Prop_StarWand.asset!)
    /// </summary>
    public static class Chu2uSignatureWeaponsBuilder
    {
        private const string WeaponsArtDir = "Assets/_Project/Art/Models/Weapons";
        private const string PaletteMatDir = "Assets/_Project/Art/Palettes";
        private const string WeaponPrefabDir = "Assets/_Project/Prefabs/Weapons";
        private const string WeaponCatalogDir = "Assets/_Project/Data/Weapons";
        public const string DefaultCatalogPath = WeaponCatalogDir + "/CharacterWeaponCatalog_Default.asset";
        public const string SharedWeaponMatPath = PaletteMatDir + "/M_Weapons_Palette.mat";

        [MenuItem("Chu2u/Weapons/Rebuild All Signature Weapons & Catalog")]
        public static CharacterWeaponCatalog BuildAllSignatureWeapons()
        {
            Directory.CreateDirectory(Path.GetFullPath(WeaponPrefabDir));
            Directory.CreateDirectory(Path.GetFullPath(WeaponCatalogDir));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Material weaponMat = BuildOrLoadSharedWeaponMaterial();
            Material masterPropMat = AssetDatabase.LoadAssetAtPath<Material>($"{PaletteMatDir}/M_Chu2u_PaletteMaster.mat");
            Mesh legacyWandMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Models/Props/Mesh_Prop_StarWand.asset");

            GameObject pfWateringCan = BuildSimpleWeaponPrefab("WateringCan", "Weapon_WateringCan.obj", weaponMat);
            GameObject pfGrimoire = BuildSimpleWeaponPrefab("WisteriaGrimoire", "Weapon_WisteriaGrimoire.obj", weaponMat);
            GameObject pfSteelSpoon = BuildSimpleWeaponPrefab("GiantSteelSpoon", "Weapon_GiantSteelSpoon.obj", weaponMat);
            GameObject pfGreatGohei = BuildGreatGoheiPrefab(weaponMat);
            GameObject pfKaguraSuzu = BuildKaguraSuzuPrefab(weaponMat);
            GameObject pfMiniShield = BuildSimpleWeaponPrefab("MiniShield", "Weapon_MiniShield.obj", weaponMat);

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
                    weaponId = "MiniShield",
                    displayName = "通用微盾",
                    slot = WeaponEquipSlot.LeftHand,
                    weaponPrefab = pfMiniShield,
                    fallbackMesh = LoadPrimaryMesh("Weapon_MiniShield.obj"),
                    fallbackMaterial = weaponMat,
                    localPositionOffset = new Vector3(-0.02f, 0.01f, 0.03f),
                    localEulerOffset = Vector3.zero,
                    localScale = Vector3.one,
                    slashTintColor = Color.white,
                    castAccentColor = new Color(0.68f, 0.80f, 1.00f, 1f),
                    sfxTag = "sfx_shield_guard",
                    showDuringVictory = false
                },
            };

            // Not every character has a signature weapon yet: Chu2u & Chu2uAlien stay on PlaceholderWand!
            catalog.characterBindings = new[]
            {
                new CharacterWeaponBinding { characterId = "Chu2u",                defaultRightWeaponId = "PlaceholderWand", defaultLeftWeaponId = "MiniShield" },
                new CharacterWeaponBinding { characterId = "Chu2uAlien",           defaultRightWeaponId = "PlaceholderWand", defaultLeftWeaponId = "MiniShield" },
                new CharacterWeaponBinding { characterId = "KomatsuMidori",        defaultRightWeaponId = "WateringCan",     defaultLeftWeaponId = "MiniShield" },
                new CharacterWeaponBinding { characterId = "Sumire",               defaultRightWeaponId = "WisteriaGrimoire",defaultLeftWeaponId = "MiniShield" },
                new CharacterWeaponBinding { characterId = "Diudiu",               defaultRightWeaponId = "GiantSteelSpoon", defaultLeftWeaponId = "MiniShield" },
                new CharacterWeaponBinding { characterId = "Buxianghuola",         defaultRightWeaponId = "GreatGohei",      defaultLeftWeaponId = "MiniShield" },
                new CharacterWeaponBinding { characterId = "BuxianghuolaSwimsuit", defaultRightWeaponId = "KaguraSuzu",      defaultLeftWeaponId = "MiniShield" },
            };

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        public static CharacterWeaponCatalog LoadOrBuildCatalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<CharacterWeaponCatalog>(DefaultCatalogPath);
            if (cat != null && cat.weapons != null && cat.weapons.Length >= 7 &&
                cat.GetWeapon("GreatGohei")?.weaponPrefab != null &&
                cat.GetWeapon("KaguraSuzu")?.weaponPrefab != null &&
                cat.GetWeapon("GiantSteelSpoon")?.weaponPrefab != null &&
                cat.GetWeapon("WateringCan")?.weaponPrefab != null)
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

        private static void MountObjPart(Transform parent, string objFileName, string partName, Material mat)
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
