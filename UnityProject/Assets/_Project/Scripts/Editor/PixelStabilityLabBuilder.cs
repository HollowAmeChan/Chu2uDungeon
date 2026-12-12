using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chu2uDungeon.Core.Database;
using Chu2uDungeon.PixelWorld;
using Chu2uDungeon.PixelWorld.Sandbox;
using Chu2uDungeon.Presentation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Chu2uDungeon.Editor
{
    public static class PixelStabilityLabBuilder
    {
        const string Root = "Assets/_Project/";
        const string ScenePath = Root + "Scenes/PixelStabilityLab.unity";
        const string StagePath = Root + "Prefabs/PixelLab/PixelStabilityStage.prefab";
        const string PixelFontPath = Root + "Art/Fonts/Zpix.ttf";

        // Horizontal-expandable Grid Constants (per Master_Entity_Database_And_LabGrid_Spec.md)
        public const int MaxRowsPerColumn = 16;
        const float CharColPitchX = 18.5f;
        const float CharRowPitchZ = 3.1f;
        const float CharBillboardLocalX = -5.25f; // right-aligned pivot grows leftward, >= 1.05m clear of 00_RawTripo (-4.2m)!

        const float FansZoneOriginZ = 28.0f;
        const float FansColPitchX = 20.5f;
        const float FansRowPitchZ = 5.0f;      // Dual rows per species: back=+0.90m (Static), front=-0.90m (AutoCarousel)
        const float FansStaticRowZ = 0.90f;
        const float FansCarouselRowZ = -0.90f;
        const float FansBillboardLocalX = -6.35f;

        static readonly Vector3 EnvZoneOrigin = new Vector3(-36f, 0f, 46f);
        static readonly Vector3 TheaterZoneOrigin = new Vector3(-36f, 0f, 0f);
        static readonly Vector3 SandboxZoneOrigin = new Vector3(-84f, 0f, 0f);

        static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new BuildFailedException("Missing lab asset " + path);

        internal static void InstallFeatures()
        {
            var shader = Load<Shader>(Root + "Art/Shaders/Chu2u_PixelOutlineComposite.shader");
            foreach (var name in new[] { "PC", "Mobile" })
            {
                string path = "Assets/Settings/" + name + "_Renderer.asset";
                var renderer = Load<UniversalRendererData>(path);
                var feature = renderer.rendererFeatures.OfType<PixelOutlineRendererFeature>().SingleOrDefault();
                if (!feature)
                {
                    feature = ScriptableObject.CreateInstance<PixelOutlineRendererFeature>();
                    feature.name = "Pixel world outline";
                    AssetDatabase.AddObjectToAsset(feature, renderer);
                    renderer.rendererFeatures.Add(feature);
                }
                feature.outlineCompositeShader = shader;
                feature.SetActive(true);
                feature.Create();
                var serialized = new SerializedObject(renderer);
                var map = serialized.FindProperty("m_RendererFeatureMap");
                map.arraySize = renderer.rendererFeatures.Count;
                for (int i = 0; i < map.arraySize; i++)
                {
                    var entry = renderer.rendererFeatures[i];
                    if (entry && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(entry, out string _, out long id))
                        map.GetArrayElementAtIndex(i).longValue = id;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(feature);
                EditorUtility.SetDirty(renderer);
                AssetDatabase.SaveAssetIfDirty(renderer);
            }
        }

        public static void CheckShaders()
        {
            foreach (string id in AssetDatabase.FindAssets("t:Shader", new[] { Root + "Art/Shaders" }))
            {
                var shader = Load<Shader>(AssetDatabase.GUIDToAssetPath(id));
                var data = ShaderUtil.GetShaderData(shader);
                for (int s = 0; s < data.SubshaderCount; s++)
                {
                    var sub = data.GetSubshader(s);
                    for (int p = 0; p < sub.PassCount; p++)
                    {
                        var pass = sub.GetPass(p);
                        foreach (var stage in new[] { ShaderType.Vertex, ShaderType.Fragment })
                        {
                            if (!pass.HasShaderStage(stage)) continue;
                            void Compile(string[] keywords)
                            {
                                var info = pass.CompileVariant(stage, keywords, ShaderCompilerPlatform.GLES3x, BuildTarget.WebGL);
                                if (!info.Success)
                                    throw new BuildFailedException(shader.name + " / " + pass.Name + " / " + stage + " " +
                                        string.Join("\n", info.Messages.Select(m => m.message)));
                            }
                            Compile(Array.Empty<string>());
                            if (pass.Name.StartsWith("Forward") || pass.Name == "Jelly")
                                Compile(new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT" });
                            if (pass.Name == "DepthNormals" || shader.name.EndsWith("PixelOutlineComposite"))
                                Compile(new[] { "_GBUFFER_NORMALS_OCT" });
                            if (shader.name == "UI/Chu2u_PixelViewportDisplay")
                                Compile(new[] { "UNITY_UI_CLIP_RECT" });
                        }
                    }
                }
                foreach (var m in ShaderUtil.GetShaderMessages(shader))
                    if (m.severity == ShaderCompilerMessageSeverity.Error)
                        throw new BuildFailedException(shader.name + " " + m.message);
            }
        }

        static bool InvalidMaterial(Material material)
        {
            if (!material || !material.shader || material.shader.name == "Hidden/InternalErrorShader") return true;
            return ShaderUtil.ShaderHasError(material.shader) ||
                (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !material.shader.isSupported);
        }

        [MenuItem("Chu2u/Pixel World/Rebuild lab")]
        public static void RebuildLab()
        {
            InstallFeatures();
            Chu2uSignatureWeaponsBuilder.BuildAllSignatureWeapons();
            Chu2uCoreAssetsBuilder.RebuildCosmicCatPrefabs();
            Chu2uCoreAssetsBuilder.RebuildChlorophyllPrefabs();
            Chu2uCoreAssetsBuilder.RebuildPinkAxolotlPrefabs();
            Chu2uCoreAssetsBuilder.RebuildLvdongPrefabs();
            Chu2uCoreAssetsBuilder.RebuildXiaobotuPrefabs();
            Chu2uCoreAssetsBuilder.RebuildHuluoboPrefabs();
            Chu2uCoreAssetsBuilder.RebuildYatuanziPrefabs();
            Chu2uCoreAssetsBuilder.RebuildLingjuliPrefabs();
            Chu2uCoreAssetsBuilder.RebuildRongrongminPrefabs();
            Chu2uCoreAssetsBuilder.RebuildYuzhulingPrefabs();
            Chu2uCoreAssetsBuilder.RebuildNengliangqiuPrefabs();
            Chu2uCoreAssetsBuilder.RebuildQimingzhePrefabs();
            Chu2uCoreAssetsBuilder.RebuildChu2uPrefab();
            Chu2uCoreAssetsBuilder.RebuildKomatsuMidoriPrefab();
            Chu2uCoreAssetsBuilder.RebuildSumirePrefab();
            Chu2uCoreAssetsBuilder.RebuildDiudiuPrefab();
            Chu2uCoreAssetsBuilder.RebuildBuxianghuolaPrefab();
            Chu2uCoreAssetsBuilder.RebuildChu2uAlienPrefab();
            Chu2uCoreAssetsBuilder.RebuildBuxianghuolaSwimsuitPrefab();
            Chu2uCoreAssetsBuilder.RebuildIzayoiPrefab();
            Chu2uCoreAssetsBuilder.RebuildMizukiPrefab();
            Chu2uCoreAssetsBuilder.RebuildMizukiWitchPrefab();
            Chu2uCoreAssetsBuilder.RebuildMizukiJiraiPrefab();
            Chu2uCoreAssetsBuilder.RebuildLikoPrefab();
            Chu2uCoreAssetsBuilder.RebuildMofuPrefab();
            Chu2uCoreAssetsBuilder.RebuildKioiPrefab();
            Chu2uCoreAssetsBuilder.RebuildXiaoKioiPrefab();
            Chu2uCoreAssetsBuilder.RebuildNoriAndMeiPrefabs();

            // Build Single-Source-of-Truth Master Database + synced Sandbox Catalog BEFORE laying out the Lab!
            var masterDb = GameMasterDatabaseBuilder.BuildOrUpdateDatabase();
            var sandboxCatalog = SandboxCatalogBuilder.BuildOrUpdateCatalog();
            var showcasePresetAsset = SandboxCatalogBuilder.BuildOrUpdateShowcasePreset();

            RebuildLabSceneOnly(masterDb, sandboxCatalog, showcasePresetAsset);
        }

        /// <summary>
        /// Fast scene-only rebuild driven strictly by GameMasterDatabase (reuses existing prefabs without re-importing OBJ meshes).
        /// </summary>
        [MenuItem("Chu2u/Pixel World/Rebuild lab scene (Fast, DB-driven)")]
        public static void RebuildLabSceneFast()
        {
            InstallFeatures();
            var masterDb = GameMasterDatabaseBuilder.BuildOrUpdateDatabase();
            var sandboxCatalog = SandboxCatalogBuilder.BuildOrUpdateCatalog();
            var showcasePresetAsset = SandboxCatalogBuilder.BuildOrUpdateShowcasePreset();
            RebuildLabSceneOnly(masterDb, sandboxCatalog, showcasePresetAsset);
        }

        static void RebuildLabSceneOnly(
            GameMasterDatabase masterDb,
            SandboxActorCatalog sandboxCatalog,
            TextAsset showcasePresetAsset)
        {
            var existing = SceneManager.GetSceneByPath(ScenePath);
            if (existing.isLoaded && existing.isDirty)
                throw new BuildFailedException("Save the open lab scene before rebuilding.");
            var previous = SceneManager.GetActiveScene();
            bool useSingle = Application.isBatchMode || (SceneManager.sceneCount == 1 && string.IsNullOrEmpty(previous.path));
            bool keepOpen = existing.isLoaded || useSingle;
            bool replaceActive = previous.path == ScenePath || useSingle;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, useSingle ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                RenderSettings.skybox = Load<Material>(Root + "Art/Palettes/M_Chu2u_HdrAtmosphereSky.mat");
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.733f, .867f, .961f);
                RenderSettings.ambientEquatorColor = new Color(.910f, .925f, .937f);
                RenderSettings.ambientGroundColor = new Color(.549f, .584f, .659f);

                var stage = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(StagePath), scene);
                PrefabUtility.UnpackPrefabInstance(stage, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);

                BuildDatabaseDrivenFiveZoneLab(scene, stage, masterDb, sandboxCatalog, showcasePresetAsset);

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        var materials = r.sharedMaterials;
                        if (materials.Length == 0 || materials.Any(InvalidMaterial))
                            throw new BuildFailedException("Invalid renderer material on " + r.name);
                    }
                    foreach (var cat in root.GetComponentsInChildren<CosmicCatPixelMotion>(true))
                        if (InvalidMaterial(cat.solid) || InvalidMaterial(cat.jelly))
                            throw new BuildFailedException("Invalid comparison material on " + cat.name);
                }

                if (existing.isLoaded) EditorSceneManager.CloseScene(existing, true);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new BuildFailedException("Unable to save " + ScenePath);
            }
            finally
            {
                if (!replaceActive && previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (!keepOpen && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>
        /// Non-colliding 5-Zone Horizontal-Grid Lab Architecture (100% driven by GameMasterDatabase):
        ///   Zone 1 (0, 0, 0)     : Characters — columns grouped by Project/Gen/SP growing +X (max 16 rows/col, -Z)
        ///   Zone 2 (0, 0, +28)   : Fans & Monsters — grouped by affiliated persona group growing +X (max 16/col, +Z)
        ///   Zone 3 (-36, 0, +46) : Environments & Biomes (out of Zone 1 & Zone 2 +X expansion corridor!)
        ///   Zone 4 (-36, 0, 0)   : Action & Physics Theater (100% DB-driven, synced to PixelLabDirectory)
        ///   Zone 5 (-84, 0, 0)   : Free Sandbox 20m x 20m Plaza (synced SandboxActorCatalog)
        /// </summary>
        static void BuildDatabaseDrivenFiveZoneLab(
            Scene scene,
            GameObject stage,
            GameMasterDatabase masterDb,
            SandboxActorCatalog sandboxCatalog,
            TextAsset showcasePresetAsset)
        {
            Material studioFloorMat = BuildOrLoadStudioFloorMaterial("M_PixelLab_StudioFloor", new Color(0.45f, 0.50f, 0.46f, 1f));
            Material dividerLineMat = BuildOrLoadStudioFloorMaterial("M_PixelLab_StudioDivider", new Color(0.36f, 0.41f, 0.38f, 1f));
            Material aisleLineMat = BuildOrLoadStudioFloorMaterial("M_PixelLab_ColumnAisle", new Color(0.39f, 0.44f, 0.41f, 1f));
            Material checkerMat = Load<Material>(Root + "Art/Palettes/PixelLab/M_PixelLab_Checker.mat");
            Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(PixelFontPath) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Retire legacy pre-Tripo stage Cosmic Cats & stray origin PF_Unit_Chu2u cleanly
            foreach (var legacyName in new[]
            {
                "Green GameplayRoot", "Blue GameplayRoot", "Purple GameplayRoot", "Yellow GameplayRoot", "Red GameplayRoot",
                "PF_Unit_Chu2u"
            })
            {
                var legacy = stage.transform.Find(legacyName);
                if (legacy != null) UnityEngine.Object.DestroyImmediate(legacy.gameObject);
            }
            for (int i = stage.transform.childCount - 1; i >= 0; i--)
            {
                var child = stage.transform.GetChild(i);
                if (child.GetComponent<ChibiArticulatedRig>() != null || child.GetComponent<CosmicCatPixelMotion>() != null)
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            var directory = stage.GetComponent<PixelLabDirectory>() ?? stage.AddComponent<PixelLabDirectory>();
            directory.masterDatabase = masterDb;
            directory.bays.Clear();
            directory.zoneAnchors.Clear();
            directory.plaqueObjects.Clear();
            directory.clickableEntities.Clear();

            GameObject MakeZoneRoot(string name, Vector3 pos)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.position = pos;
                return go;
            }

            GameObject AddFloorBox(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;
                go.transform.localScale = localScale;
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                return go;
            }

            // =========================================================================
            // ZONE 1: CHARACTERS (0, 0, 0) — Horizontal Columns (+X), Max 16 Rows/Col (-Z)
            // =========================================================================
            var zoneChars = MakeZoneRoot("Zone1_Characters", Vector3.zero);
            var charColumns = BuildCharacterColumns(masterDb.characters);
            int charColCount = Mathf.Max(1, charColumns.Count);
            int charMaxRows = charColumns.Count > 0 ? charColumns.Max(c => c.Items.Count) : 1;

            float charFloorMinX = -10.5f;
            float charFloorMaxX = (charColCount - 1) * CharColPitchX + 7.5f;
            float charFloorMaxZ = 4.8f;
            float charFloorMinZ = -((charMaxRows - 1) * CharRowPitchZ + 3.2f);
            AddFloorBox(
                zoneChars.transform,
                "StudioFloor_Unified",
                new Vector3((charFloorMinX + charFloorMaxX) * 0.5f, -0.14f, (charFloorMinZ + charFloorMaxZ) * 0.5f),
                new Vector3(charFloorMaxX - charFloorMinX, 0.28f, charFloorMaxZ - charFloorMinZ),
                studioFloorMat);

            var charBayFocusById = new Dictionary<string, Vector3>(StringComparer.Ordinal);
            var charBayCloseupById = new Dictionary<string, Vector3>(StringComparer.Ordinal);

            float[] charSlotX = { -4.2f, -2.4f, -0.9f, 0.6f, 2.1f, 3.6f, 5.1f };

            for (int colIdx = 0; colIdx < charColumns.Count; colIdx++)
            {
                var col = charColumns[colIdx];
                float colOriginX = colIdx * CharColPitchX;
                var colRoot = new GameObject($"Col{colIdx:00}_{col.GroupKey}").transform;
                colRoot.SetParent(zoneChars.transform, false);
                colRoot.localPosition = new Vector3(colOriginX, 0f, 0f);

                // Subtle vertical aisle separator between columns
                if (colIdx > 0)
                {
                    float colHeight = Mathf.Max(1, charMaxRows) * CharRowPitchZ + 4.5f;
                    AddFloorBox(
                        zoneChars.transform,
                        $"ColDivider_{colIdx - 1}_{colIdx}",
                        new Vector3(colOriginX - 9.4f, 0.002f, -colHeight * 0.5f + 3.6f),
                        new Vector3(0.08f, 0.004f, colHeight),
                        aisleLineMat);
                }

                // North Frameless Upright Column Header Billboard + Per-Slot Short Tags (zero dark box, zero overlap!)
                var headerBillboard = CreateFramelessBillboard(
                    colRoot,
                    $"ColumnHeaderBillboard_Char_{colIdx:00}",
                    new Vector3(0.45f, 0.90f, 3.05f),
                    pixelFont,
                    $"COL {colIdx:00} · {col.GroupLabel} ({col.Items.Count})",
                    null,
                    primaryFontSize: 42,
                    secondaryFontSize: 0,
                    primaryColor: new Color(0.76f, 0.99f, 0.88f),
                    secondaryColor: Color.white,
                    alignment: TextAnchor.MiddleCenter);
                directory.plaqueObjects.Add(headerBillboard);

                string[] charSlotShortTags = { "RAW", "IDLE", "WALK", "HAPPY", "BACK", "TURN", "WPN" };
                for (int s = 0; s < charSlotX.Length; s++)
                {
                    var slotTag = CreateFramelessBillboard(
                        colRoot,
                        $"SlotTag_Char_{colIdx:00}_{s}",
                        new Vector3(charSlotX[s], 0.52f, 1.90f),
                        pixelFont,
                        charSlotShortTags[s],
                        null,
                        primaryFontSize: 24,
                        secondaryFontSize: 0,
                        primaryColor: new Color(0.92f, 0.97f, 0.96f),
                        secondaryColor: Color.white,
                        alignment: TextAnchor.MiddleCenter);
                    directory.plaqueObjects.Add(slotTag);
                }

                for (int rowIdx = 0; rowIdx < col.Items.Count; rowIdx++)
                {
                    var entry = col.Items[rowIdx];
                    float rowZ = -rowIdx * CharRowPitchZ;
                    var bayRoot = new GameObject($"Bay_{colIdx:00}_{rowIdx:00}_{entry.entityId}").transform;
                    bayRoot.SetParent(colRoot, false);
                    bayRoot.localPosition = new Vector3(0f, 0f, rowZ);

                    // Clean 1m floor divider & subtle slot cross ticks (ZERO outline interference, ZERO text under feet!)
                    AddFloorBox(bayRoot, "RowDivider", new Vector3(0.45f, 0.002f, -CharRowPitchZ * 0.5f), new Vector3(11.6f, 0.004f, 0.03f), dividerLineMat);
                    for (int s = 0; s < charSlotX.Length; s++)
                        AddFloorBox(bayRoot, $"SlotTick_{s}", new Vector3(charSlotX[s], 0.002f, -0.58f), new Vector3(0.14f, 0.004f, 0.04f), dividerLineMat);

                    // Slot 0: RawTripo Baseline (with canonical +90 deg Y / 0 deg Komatsu orientation contract!)
                    var rawSlot = SpawnRawTripoSlot(bayRoot, entry, charSlotX[0]);
                    if (rawSlot != null)
                        directory.clickableEntities.Add(AttachClickableEntity(rawSlot, entry.entityId, entry.personaId, LabZoneKind.Characters, "00 RAW 原始基线", isRaw: true, radius: 0.45f, height: 1.05f, centerY: 0.48f));

                    // Slots 1..6: Articulated Chibi Poses (all clickable for Entity Inspector Popup!)
                    if (entry.prefab != null)
                    {
                        var s1 = SpawnChibiSlot(bayRoot, entry.prefab, "01_Idle",           charSlotX[1], 180f, ChibiRigPose.Idle,           ChibiExpression.Idle);
                        var s2 = SpawnChibiSlot(bayRoot, entry.prefab, "02_Walk",           charSlotX[2], 150f, ChibiRigPose.Walk,           ChibiExpression.Battle);
                        var s3 = SpawnChibiSlot(bayRoot, entry.prefab, "03_Happy",          charSlotX[3], 180f, ChibiRigPose.Happy,          ChibiExpression.Happy);
                        var s4 = SpawnChibiSlot(bayRoot, entry.prefab, "04_Back",           charSlotX[4],   0f, ChibiRigPose.Idle,           ChibiExpression.Idle);
                        var s5 = SpawnChibiSlot(bayRoot, entry.prefab, "05_Turntable16D",   charSlotX[5], 180f, ChibiRigPose.Idle,           ChibiExpression.Idle, turntable: true);
                        var s6 = SpawnChibiSlot(bayRoot, entry.prefab, "06_WeaponShowcase", charSlotX[6], 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);

                        directory.clickableEntities.Add(AttachClickableEntity(s1, entry.entityId, entry.personaId, LabZoneKind.Characters, "01 IDLE 待机"));
                        directory.clickableEntities.Add(AttachClickableEntity(s2, entry.entityId, entry.personaId, LabZoneKind.Characters, "02 WALK 走步"));
                        directory.clickableEntities.Add(AttachClickableEntity(s3, entry.entityId, entry.personaId, LabZoneKind.Characters, "03 HAPPY 欢呼"));
                        directory.clickableEntities.Add(AttachClickableEntity(s4, entry.entityId, entry.personaId, LabZoneKind.Characters, "04 BACK 背面"));
                        directory.clickableEntities.Add(AttachClickableEntity(s5, entry.entityId, entry.personaId, LabZoneKind.Characters, "05 TURN16 转台"));
                        directory.clickableEntities.Add(AttachClickableEntity(s6, entry.entityId, entry.personaId, LabZoneKind.Characters, "06 WEAPON 专武"));
                    }

                    // Minimal Frameless Upright Left-Margin Billboard (full metadata is 1 click away in Entity Popup!)
                    var rowBillboard = CreateFramelessBillboard(
                        bayRoot,
                        $"Billboard_{entry.entityId}",
                        new Vector3(CharBillboardLocalX, 0.46f, 0f),
                        pixelFont,
                        $"[{colIdx:00}-{rowIdx:00}] {entry.displayName}",
                        null,
                        primaryFontSize: 34,
                        secondaryFontSize: 0,
                        primaryColor: entry.IsSpHidden ? new Color(0.92f, 0.80f, 1.00f) : new Color(0.97f, 0.99f, 0.98f),
                        secondaryColor: Color.white,
                        alignment: TextAnchor.MiddleRight);
                    directory.plaqueObjects.Add(rowBillboard);

                    Vector3 worldCenter = bayRoot.position;
                    Vector3 focusPos = worldCenter + new Vector3(0.45f, 0.35f, 0f);
                    Vector3 closeupPos = worldCenter + new Vector3(charSlotX[1], 0.45f, 0f);
                    charBayFocusById[entry.entityId] = focusPos;
                    charBayCloseupById[entry.entityId] = closeupPos;

                    directory.bays.Add(new LabBayRecord
                    {
                        entityId = entry.entityId,
                        personaId = entry.personaId,
                        legacyIds = entry.legacyIds ?? Array.Empty<string>(),
                        displayName = entry.displayName,
                        costumeDisplayName = entry.costumeDisplayName,
                        zoneKind = LabZoneKind.Characters,
                        columnIndex = colIdx,
                        rowIndex = rowIdx,
                        columnGroupKey = col.GroupKey,
                        columnGroupLabel = col.GroupLabel,
                        bayRoot = bayRoot,
                        bayCenterPosition = worldCenter,
                        focusPosition = focusPos,
                        closeupPosition = closeupPos
                    });
                }
            }

            Vector3 charZoneOverview = charBayFocusById.TryGetValue("STD_VR_MAIN_28_CHU2U_BASE", out var chuFocus)
                ? chuFocus + new Vector3(0.4f, -0.10f, -1.2f)
                : new Vector3(0.45f, 0.25f, -1.5f);
            Vector3 charZoneCloseup = charBayCloseupById.TryGetValue("STD_VR_MAIN_28_CHU2U_BASE", out var chuClose)
                ? chuClose
                : new Vector3(-2.4f, 0.45f, 0f);

            directory.zoneAnchors.Add(new LabZoneAnchor
            {
                zoneKind = LabZoneKind.Characters,
                origin = zoneChars.transform.position,
                overviewFocus = charZoneOverview,
                closeupFocus = charZoneCloseup,
                columnCount = charColumns.Count,
                bayCount = masterDb.characters.Count
            });

            // =========================================================================
            // ZONE 2: FANS & MONSTERS (0, 0, +28) — Dual Static + Carousel Per Variant!
            // =========================================================================
            var zoneFans = MakeZoneRoot("Zone2_FansAndMonsters", new Vector3(0f, 0f, FansZoneOriginZ));
            var fanColumns = BuildFanSpeciesColumns(masterDb);
            int fanColCount = Mathf.Max(1, fanColumns.Count);
            int fanMaxRows = fanColumns.Count > 0 ? fanColumns.Max(c => c.Items.Count) : 1;

            float fanFloorMinX = -11.2f;
            float fanFloorMaxX = (fanColCount - 1) * FansColPitchX + 9.0f;
            float fanFloorMinZ = -6.8f;
            float fanFloorMaxZ = (fanMaxRows - 1) * FansRowPitchZ + 4.8f;
            AddFloorBox(
                zoneFans.transform,
                "FansFloor_Unified",
                new Vector3((fanFloorMinX + fanFloorMaxX) * 0.5f, -0.14f, (fanFloorMinZ + fanFloorMaxZ) * 0.5f),
                new Vector3(fanFloorMaxX - fanFloorMinX, 0.28f, fanFloorMaxZ - fanFloorMinZ),
                studioFloorMat);

            // Motion reference checker strip along south edge of Col 0 for 12 FPS wobble inspection
            AddFloorBox(zoneFans.transform, "FansMotionTrack_Checker", new Vector3(0.55f, 0.003f, -5.2f), new Vector3(11.6f, 0.006f, 1.6f), checkerMat);

            int totalFanBays = 0;
            Vector3 firstFanBayFocus = new Vector3(0.55f, 0.25f, FansZoneOriginZ);
            bool hasFirstFanFocus = false;

            for (int colIdx = 0; colIdx < fanColumns.Count; colIdx++)
            {
                var col = fanColumns[colIdx];
                float colOriginX = colIdx * FansColPitchX;
                var colRoot = new GameObject($"FansCol{colIdx:00}_{col.GroupKey}").transform;
                colRoot.SetParent(zoneFans.transform, false);
                colRoot.localPosition = new Vector3(colOriginX, 0f, 0f);

                if (colIdx > 0)
                {
                    float colHeight = Mathf.Max(1, fanMaxRows) * FansRowPitchZ + 4.5f;
                    AddFloorBox(
                        zoneFans.transform,
                        $"FansColDivider_{colIdx - 1}_{colIdx}",
                        new Vector3(colOriginX - 10.2f, 0.002f, colHeight * 0.5f - 2.8f),
                        new Vector3(0.08f, 0.004f, colHeight),
                        aisleLineMat);
                }

                var headerBillboard = CreateFramelessBillboard(
                    colRoot,
                    $"ColumnHeaderBillboard_Fans_{colIdx:00}",
                    new Vector3(0.55f, 0.24f, -3.45f),
                    pixelFont,
                    $"FANS {colIdx:00} · {col.GroupLabel} ({col.Items.Count}物种)",
                    null,
                    primaryFontSize: 38,
                    secondaryFontSize: 0,
                    primaryColor: new Color(0.72f, 0.94f, 1.00f),
                    secondaryColor: Color.white,
                    alignment: TextAnchor.MiddleCenter);
                directory.plaqueObjects.Add(headerBillboard);

                for (int rowIdx = 0; rowIdx < col.Items.Count; rowIdx++)
                {
                    var species = col.Items[rowIdx];
                    float rowZ = rowIdx * FansRowPitchZ;
                    var bayRoot = new GameObject($"FanBay_{colIdx:00}_{rowIdx:00}_{species.SpeciesGroupId}").transform;
                    bayRoot.SetParent(colRoot, false);
                    bayRoot.localPosition = new Vector3(0f, 0f, rowZ);

                    AddFloorBox(bayRoot, "FanRowDivider", new Vector3(0.55f, 0.002f, FansRowPitchZ * 0.5f), new Vector3(12.6f, 0.004f, 0.03f), dividerLineMat);

                    // Lay out EVERY variant in TWO aligned sub-rows:
                    //   Back  (z = +0.90m): Static / Idle reference copy (静置)
                    //   Front (z = -0.90m): Auto-Cycling Animation Carousel copy (轮播)
                    float cursorX = -4.4f;
                    int variantCount = species.Variants.Count;
                    float spacing = variantCount <= 1 ? 1.9f : Mathf.Clamp(11.2f / Mathf.Max(1, variantCount - 1), 1.65f, 2.25f);
                    var variantWorldPositions = new List<Vector3>(variantCount);

                    for (int v = 0; v < variantCount; v++)
                    {
                        var mon = species.Variants[v];
                        float scale = mon.defaultScale > 0.01f ? mon.defaultScale : 1.0f;
                        float slotX = cursorX;
                        if (v > 0)
                        {
                            float extraBossPad = mon.isBoss ? 0.34f : 0f;
                            slotX += extraBossPad;
                            cursorX = slotX;
                        }

                        if (mon.prefab != null)
                        {
                            var staticClickable = SpawnFanDualSlot(
                                bayRoot,
                                mon,
                                v,
                                slotX,
                                FansStaticRowZ,
                                scale,
                                MascotLabDisplayMode.StaticPose);
                            if (staticClickable != null)
                                directory.clickableEntities.Add(staticClickable);

                            var carouselClickable = SpawnFanDualSlot(
                                bayRoot,
                                mon,
                                v,
                                slotX,
                                FansCarouselRowZ,
                                scale,
                                MascotLabDisplayMode.AutoCarousel);
                            if (carouselClickable != null)
                                directory.clickableEntities.Add(carouselClickable);
                        }

                        AddFloorBox(bayRoot, $"FanTickStatic_{v}", new Vector3(slotX, 0.002f, FansStaticRowZ - 0.52f), new Vector3(0.12f, 0.004f, 0.04f), dividerLineMat);
                        AddFloorBox(bayRoot, $"FanTickCarousel_{v}", new Vector3(slotX, 0.002f, FansCarouselRowZ - 0.52f), new Vector3(0.12f, 0.004f, 0.04f), dividerLineMat);
                        variantWorldPositions.Add(bayRoot.TransformPoint(new Vector3(slotX, 0.32f * scale, 0f)));
                        cursorX += spacing + (mon.isBoss ? 0.36f : 0f);
                    }

                    // Minimal Frameless Left-Margin Species Billboard + Static/Carousel Row Sub-Tags
                    string ownerLabel = ResolvePersonaDisplayLabel(masterDb, species.AffiliatedPersonaId);
                    var fanBillboard = CreateFramelessBillboard(
                        bayRoot,
                        $"Billboard_Fan_{species.SpeciesGroupId}",
                        new Vector3(FansBillboardLocalX, 0.50f, 0f),
                        pixelFont,
                        $"[{colIdx:00}-{rowIdx:00}] {species.SpeciesDisplayName} ×{variantCount}",
                        ownerLabel,
                        primaryFontSize: 34,
                        secondaryFontSize: 24,
                        primaryColor: new Color(0.95f, 0.99f, 1.00f),
                        secondaryColor: new Color(0.68f, 0.92f, 1.00f),
                        alignment: TextAnchor.MiddleRight);
                    directory.plaqueObjects.Add(fanBillboard);

                    var staticRowTag = CreateFramelessBillboard(
                        bayRoot,
                        $"RowTag_Static_{species.SpeciesGroupId}",
                        new Vector3(-5.20f, 0.30f, FansStaticRowZ),
                        pixelFont,
                        "静置",
                        null,
                        primaryFontSize: 24,
                        secondaryFontSize: 0,
                        primaryColor: new Color(0.86f, 0.93f, 0.97f),
                        secondaryColor: Color.white,
                        alignment: TextAnchor.MiddleRight);
                    directory.plaqueObjects.Add(staticRowTag);

                    var carouselRowTag = CreateFramelessBillboard(
                        bayRoot,
                        $"RowTag_Carousel_{species.SpeciesGroupId}",
                        new Vector3(-5.20f, 0.30f, FansCarouselRowZ),
                        pixelFont,
                        "轮播",
                        null,
                        primaryFontSize: 24,
                        secondaryFontSize: 0,
                        primaryColor: new Color(1.00f, 0.92f, 0.62f),
                        secondaryColor: Color.white,
                        alignment: TextAnchor.MiddleRight);
                    directory.plaqueObjects.Add(carouselRowTag);

                    Vector3 bayFocus = bayRoot.position + new Vector3(0.20f, 0.30f, 0f);
                    if (!hasFirstFanFocus)
                    {
                        firstFanBayFocus = bayRoot.position + new Vector3(-0.35f, 0.25f, 1.85f);
                        hasFirstFanFocus = true;
                    }

                    // Register every individual monster variant into PixelLabDirectory for O(1) lookup by monsterId or legacyId
                    for (int v = 0; v < variantCount; v++)
                    {
                        var mon = species.Variants[v];
                        var aliasList = new List<string>();
                        if (mon.legacyIds != null) aliasList.AddRange(mon.legacyIds);
                        if (v == 0 && !aliasList.Contains(species.SpeciesGroupId))
                            aliasList.Add(species.SpeciesGroupId);

                        directory.bays.Add(new LabBayRecord
                        {
                            entityId = mon.monsterId,
                            personaId = mon.affiliatedPersonaId ?? string.Empty,
                            legacyIds = aliasList.ToArray(),
                            displayName = mon.displayName,
                            costumeDisplayName = mon.speciesDisplayName,
                            zoneKind = LabZoneKind.FansAndMonsters,
                            columnIndex = colIdx,
                            rowIndex = rowIdx,
                            columnGroupKey = col.GroupKey,
                            columnGroupLabel = col.GroupLabel,
                            bayRoot = bayRoot,
                            bayCenterPosition = bayRoot.position,
                            focusPosition = bayFocus,
                            closeupPosition = variantWorldPositions[v]
                        });
                    }
                    totalFanBays++;
                }
            }

            directory.zoneAnchors.Add(new LabZoneAnchor
            {
                zoneKind = LabZoneKind.FansAndMonsters,
                origin = zoneFans.transform.position,
                overviewFocus = firstFanBayFocus,
                closeupFocus = firstFanBayFocus,
                columnCount = fanColumns.Count,
                bayCount = totalFanBays
            });

            // =========================================================================
            // ZONE 3: ENVIRONMENTS (-36, 0, +46) — Completely Clear of Zone 1/2 +X Growth
            // =========================================================================
            var zoneEnv = MakeZoneRoot("Zone3_Environments", EnvZoneOrigin);
            foreach (var envName in new[] { "10m reference platform", "0F Bedroom", "1F Office", "2A Conservatory", "2B Laboratory" })
            {
                var child = stage.transform.Find(envName);
                if (child == null) continue;
                Vector3 oldLocal = child.localPosition;
                child.SetParent(zoneEnv.transform, false);
                child.localPosition = oldLocal;
            }
            directory.zoneAnchors.Add(new LabZoneAnchor
            {
                zoneKind = LabZoneKind.Environments,
                origin = EnvZoneOrigin,
                overviewFocus = EnvZoneOrigin + new Vector3(0.8f, 0.25f, 0f),
                closeupFocus = EnvZoneOrigin + new Vector3(0.8f, 0.25f, 0f),
                columnCount = 1,
                bayCount = 5
            });

            // =========================================================================
            // ZONE 4: ACTION & PHYSICS THEATER (-36, 0, 0) — 100% Driven by GameMasterDatabase!
            // =========================================================================
            var zoneTheater = MakeZoneRoot("Zone4_ActionPhysicsTheater", TheaterZoneOrigin);
            AddFloorBox(zoneTheater.transform, "TheaterFloor_Unified", new Vector3(0f, -0.14f, 0f), new Vector3(14f, 0.28f, 12f), studioFloorMat);
            AddFloorBox(zoneTheater.transform, "TheaterTrack_Checker", new Vector3(0f, 0.003f, 0f), new Vector3(10f, 0.006f, 2.6f), checkerMat);

            var theaterCtrl = zoneTheater.AddComponent<PixelTheaterStageController>();
            theaterCtrl.masterDatabase = masterDb;
            int charCount = masterDb.characters.Count;
            var theaterActors = new GameObject[charCount];
            var theaterEntries = new TheaterCharacterEntry[charCount];
            int defaultActiveIdx = 0;

            for (int t = 0; t < charCount; t++)
            {
                var c = masterDb.characters[t];
                if (string.Equals(c.entityId, "STD_VR_MAIN_28_CHU2U_BASE", StringComparison.Ordinal))
                    defaultActiveIdx = t;

                GameObject inst = null;
                if (c.prefab != null)
                {
                    inst = (GameObject)PrefabUtility.InstantiatePrefab(c.prefab, zoneTheater.transform);
                    inst.name = $"Theater_{t:00}_{c.entityId}";
                    inst.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(ChibiRigPose.Idle, ChibiExpression.Idle, detectWalk: false);
                }

                bool hasBay = charBayFocusById.TryGetValue(c.entityId, out Vector3 bayFocus);
                theaterActors[t] = inst;
                theaterEntries[t] = new TheaterCharacterEntry
                {
                    id = c.entityId,
                    entityId = c.entityId,
                    personaId = c.personaId,
                    displayName = c.displayName,
                    costumeDisplayName = c.costumeDisplayName,
                    projectGroupKey = c.ProjectGroupKey,
                    projectGroupLabel = c.ProjectGroupLabel,
                    displayProjectLabel = c.displayProjectLabel,
                    defaultWeaponId = c.defaultWeaponId,
                    legacyIds = c.legacyIds ?? Array.Empty<string>(),
                    tags = c.tags ?? Array.Empty<string>(),
                    category = c.IsSpHidden ? TheaterCharacterCategory.SpHidden : TheaterCharacterCategory.Streamer,
                    actor = inst,
                    zone1FocusPosition = hasBay ? bayFocus : charZoneOverview,
                    hasZone1Focus = hasBay
                };
            }
            for (int t = 0; t < theaterActors.Length; t++)
                if (theaterActors[t] != null) theaterActors[t].SetActive(t == defaultActiveIdx);

            theaterCtrl.characterEntries = theaterEntries;
            theaterCtrl.characterActors = theaterActors;
            theaterCtrl.activeCharacterIndex = defaultActiveIdx;
            theaterCtrl.trackMode = TheaterPhysicsTrackMode.Stationary;

            directory.zoneAnchors.Add(new LabZoneAnchor
            {
                zoneKind = LabZoneKind.Theater,
                origin = TheaterZoneOrigin,
                overviewFocus = TheaterZoneOrigin + new Vector3(0f, 0.35f, 0f),
                closeupFocus = TheaterZoneOrigin + new Vector3(0f, 0.35f, 0f),
                columnCount = 1,
                bayCount = charCount
            });

            // =========================================================================
            // ZONE 5: FREE SANDBOX (-84, 0, 0) — 20m x 20m Plaza + Synced Catalog
            // =========================================================================
            var zoneSandbox = MakeZoneRoot("Zone5_FreeSandbox", SandboxZoneOrigin);
            AddFloorBox(zoneSandbox.transform, "SandboxFloor_Unified", new Vector3(0f, -0.14f, 0f), new Vector3(20f, 0.28f, 20f), studioFloorMat);
            AddFloorBox(zoneSandbox.transform, "Border_North", new Vector3(0f, 0.003f,  10f), new Vector3(20.06f, 0.004f, 0.06f), dividerLineMat);
            AddFloorBox(zoneSandbox.transform, "Border_South", new Vector3(0f, 0.003f, -10f), new Vector3(20.06f, 0.004f, 0.06f), dividerLineMat);
            AddFloorBox(zoneSandbox.transform, "Border_East",  new Vector3( 10f, 0.003f, 0f), new Vector3(0.06f, 0.004f, 20.06f), dividerLineMat);
            AddFloorBox(zoneSandbox.transform, "Border_West",  new Vector3(-10f, 0.003f, 0f), new Vector3(0.06f, 0.004f, 20.06f), dividerLineMat);

            var gridOverlayGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            gridOverlayGo.name = "SandboxGridOverlay";
            gridOverlayGo.transform.SetParent(zoneSandbox.transform, false);
            gridOverlayGo.transform.localPosition = new Vector3(0f, 0.006f, 0f);
            gridOverlayGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            gridOverlayGo.transform.localScale = new Vector3(20f, 20f, 1f);
            UnityEngine.Object.DestroyImmediate(gridOverlayGo.GetComponent<Collider>());
            var gridRenderer = gridOverlayGo.GetComponent<MeshRenderer>();
            gridRenderer.sharedMaterial = BuildOrLoadSandboxGridMaterial();
            gridRenderer.shadowCastingMode = ShadowCastingMode.Off;
            gridRenderer.receiveShadows = false;

            var sandboxWorld = zoneSandbox.AddComponent<SandboxWorldController>();
            sandboxWorld.catalog = sandboxCatalog;
            sandboxWorld.gridOverlayObject = gridOverlayGo;
            sandboxWorld.gridOverlayRenderer = gridRenderer;
            sandboxWorld.builtInPresets = showcasePresetAsset != null ? new[] { showcasePresetAsset } : Array.Empty<TextAsset>();
            var sandboxInteraction = zoneSandbox.AddComponent<SandboxInteractionController>();
            sandboxInteraction.worldController = sandboxWorld;

            directory.zoneAnchors.Add(new LabZoneAnchor
            {
                zoneKind = LabZoneKind.FreeSandbox,
                origin = SandboxZoneOrigin,
                overviewFocus = SandboxZoneOrigin + new Vector3(0f, 0.35f, 0f),
                closeupFocus = SandboxZoneOrigin + new Vector3(0f, 0.35f, 0f),
                columnCount = 1,
                bayCount = sandboxCatalog != null ? sandboxCatalog.Definitions.Count : 0
            });
            directory.InvalidateCache();

            // =========================================================================
            // Wire HUD & Camera Director to Dynamic Directory & 5 Zones
            // =========================================================================
            var hud = stage.GetComponentInChildren<PixelStabilityLabHud>(true);
            var director = stage.GetComponentInChildren<PixelCameraDirector>(true);
            var clickInspector = stage.GetComponent<PixelLabClickInspector>() ?? stage.AddComponent<PixelLabClickInspector>();
            clickInspector.director = director;
            clickInspector.labDirectory = directory;
            sandboxWorld.director = director;
            sandboxInteraction.director = director;

            if (hud != null)
            {
                hud.labDirectory = directory;
                hud.clickInspector = clickInspector;
                hud.characterZoneFocus = charZoneOverview;
                hud.characterCloseupFocus = charZoneCloseup;
                hud.fansZoneFocus = firstFanBayFocus;
                hud.envZoneFocus = EnvZoneOrigin + new Vector3(0.8f, 0.25f, 0f);
                hud.theaterZoneFocus = TheaterZoneOrigin + new Vector3(0f, 0.35f, 0f);
                hud.freeSandboxFocus = SandboxZoneOrigin + new Vector3(0f, 0.35f, 0f);
                hud.theaterController = theaterCtrl;
                hud.sandboxWorld = sandboxWorld;
                hud.sandboxInteraction = sandboxInteraction;
                hud.cats = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<CosmicCatPixelMotion>(true))
                    .ToArray();
                hud.policies = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<PixelPolicyNode>(true))
                    .ToArray();
            }

            if (director != null)
            {
                director.focus = charZoneOverview;
                director.resolutionPreset = PixelResolutionPreset.R1060x596;
                director.worldPixelsPerMeterOverride = 0f;
                director.settings.outerDilateOutline = false;
                director.settings.internalLineStrength = 0.65f;
                director.settings.depthThreshold = 0.14f;
                director.settings.angleZCutoff = 0.62f;
                director.settings.angleZScale = 1.6f;
                director.settings.lineDarken = 0.20f;
                director.settings.creaseBrighten = 0.16f;
                var mgr = director.GetComponent<PixelTransformManager>();
                if (mgr != null) mgr.includeSceneNodes = true;
            }
        }

        // =========================================================================
        // Column Grouping Helpers (Max 16 Rows/Column, Auto-Spill +X!)
        // =========================================================================
        sealed class ColumnGroup<T>
        {
            public string GroupKey;
            public string GroupLabel;
            public readonly List<T> Items = new List<T>();
        }

        sealed class FanSpeciesBaySpec
        {
            public string SpeciesGroupId;
            public string SpeciesDisplayName;
            public string AffiliatedPersonaId;
            public readonly List<MonsterDatabaseEntry> Variants = new List<MonsterDatabaseEntry>();
        }

        static List<ColumnGroup<CharacterDatabaseEntry>> BuildCharacterColumns(List<CharacterDatabaseEntry> characters)
        {
            var grouped = new List<ColumnGroup<CharacterDatabaseEntry>>();
            var byKey = new Dictionary<string, ColumnGroup<CharacterDatabaseEntry>>(StringComparer.Ordinal);
            foreach (var c in characters)
            {
                if (c == null) continue;
                string key = c.ProjectGroupKey;
                if (!byKey.TryGetValue(key, out var g))
                {
                    g = new ColumnGroup<CharacterDatabaseEntry> { GroupKey = key, GroupLabel = c.ProjectGroupLabel };
                    byKey[key] = g;
                    grouped.Add(g);
                }
                g.Items.Add(c);
            }

            // Split any column exceeding MaxRowsPerColumn (16) into clean overflow columns eastward
            var result = new List<ColumnGroup<CharacterDatabaseEntry>>();
            foreach (var g in grouped)
            {
                int page = 0;
                for (int offset = 0; offset < g.Items.Count; offset += MaxRowsPerColumn)
                {
                    page++;
                    var slice = new ColumnGroup<CharacterDatabaseEntry>
                    {
                        GroupKey = page == 1 ? g.GroupKey : $"{g.GroupKey}_P{page}",
                        GroupLabel = page == 1 ? g.GroupLabel : $"{g.GroupLabel} (续{page})"
                    };
                    int count = Mathf.Min(MaxRowsPerColumn, g.Items.Count - offset);
                    for (int i = 0; i < count; i++)
                        slice.Items.Add(g.Items[offset + i]);
                    result.Add(slice);
                }
            }
            return result;
        }

        static List<ColumnGroup<FanSpeciesBaySpec>> BuildFanSpeciesColumns(GameMasterDatabase db)
        {
            var personaGroupKey = new Dictionary<string, (string key, string label, int order)>(StringComparer.Ordinal);
            int groupOrder = 0;
            var groupOrderMap = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var c in db.characters)
            {
                if (c == null || string.IsNullOrWhiteSpace(c.personaId)) continue;
                string gk = c.ProjectGroupKey;
                if (!groupOrderMap.TryGetValue(gk, out int ord))
                {
                    ord = groupOrder++;
                    groupOrderMap[gk] = ord;
                }
                if (!personaGroupKey.ContainsKey(c.personaId))
                    personaGroupKey[c.personaId] = (gk, c.ProjectGroupLabel, ord);
            }

            var speciesOrder = new List<FanSpeciesBaySpec>();
            var bySpecies = new Dictionary<string, FanSpeciesBaySpec>(StringComparer.Ordinal);
            foreach (var m in db.monsters)
            {
                if (m == null) continue;
                string sp = !string.IsNullOrWhiteSpace(m.speciesGroupId) ? m.speciesGroupId : m.monsterId;
                if (!bySpecies.TryGetValue(sp, out var spec))
                {
                    spec = new FanSpeciesBaySpec
                    {
                        SpeciesGroupId = sp,
                        SpeciesDisplayName = !string.IsNullOrWhiteSpace(m.speciesDisplayName) ? m.speciesDisplayName : sp,
                        AffiliatedPersonaId = m.affiliatedPersonaId ?? string.Empty
                    };
                    bySpecies[sp] = spec;
                    speciesOrder.Add(spec);
                }
                spec.Variants.Add(m);
            }

            var grouped = new List<(int order, ColumnGroup<FanSpeciesBaySpec> col)>();
            var colByKey = new Dictionary<string, ColumnGroup<FanSpeciesBaySpec>>(StringComparer.Ordinal);
            foreach (var sp in speciesOrder)
            {
                string gk = "WILD";
                string gl = "野生怪物";
                int ord = 999;
                if (!string.IsNullOrWhiteSpace(sp.AffiliatedPersonaId) &&
                    personaGroupKey.TryGetValue(sp.AffiliatedPersonaId, out var info))
                {
                    gk = info.key;
                    gl = info.label + " 粉丝";
                    ord = info.order;
                }
                if (!colByKey.TryGetValue(gk, out var col))
                {
                    col = new ColumnGroup<FanSpeciesBaySpec> { GroupKey = gk, GroupLabel = gl };
                    colByKey[gk] = col;
                    grouped.Add((ord, col));
                }
                col.Items.Add(sp);
            }

            grouped.Sort((a, b) => a.order.CompareTo(b.order));

            var result = new List<ColumnGroup<FanSpeciesBaySpec>>();
            foreach (var (_, g) in grouped)
            {
                int page = 0;
                for (int offset = 0; offset < g.Items.Count; offset += MaxRowsPerColumn)
                {
                    page++;
                    var slice = new ColumnGroup<FanSpeciesBaySpec>
                    {
                        GroupKey = page == 1 ? g.GroupKey : $"{g.GroupKey}_P{page}",
                        GroupLabel = page == 1 ? g.GroupLabel : $"{g.GroupLabel} (续{page})"
                    };
                    int count = Mathf.Min(MaxRowsPerColumn, g.Items.Count - offset);
                    for (int i = 0; i < count; i++)
                        slice.Items.Add(g.Items[offset + i]);
                    result.Add(slice);
                }
            }
            return result;
        }

        // =========================================================================
        // Bay Slot, Dual Fan Showcase, Clickable Entity & Frameless Billboard Helpers
        // =========================================================================
        static GameObject SpawnRawTripoSlot(Transform bayRoot, CharacterDatabaseEntry entry, float localX)
        {
            if (entry.rawTripoMesh == null || entry.rawTripoMaterial == null)
                return null;

            var rawRoot = new GameObject($"00_RawTripo_{entry.entityId}");
            rawRoot.transform.SetParent(bayRoot, false);
            rawRoot.transform.SetLocalPositionAndRotation(new Vector3(localX, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));

            var vis = new GameObject("Visuals");
            vis.transform.SetParent(rawRoot.transform, false);
            vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, entry.rawTripoRotationY, 0f));

            var mf = vis.AddComponent<MeshFilter>();
            mf.sharedMesh = entry.rawTripoMesh;
            var mr = vis.AddComponent<MeshRenderer>();
            int subCount = Mathf.Max(1, entry.rawTripoMesh.subMeshCount);
            var mats = new Material[subCount];
            for (int i = 0; i < subCount; i++) mats[i] = entry.rawTripoMaterial;
            mr.sharedMaterials = mats;

            var policy = vis.AddComponent<PixelPolicyNode>();
            policy.positionMode = PixelPositionMode.SnapToCameraGrid;
            policy.rotationMode = PixelRotationMode.Quantized16Dir;
            policy.scaleMode = PixelScaleMode.Fixed;
            return rawRoot;
        }

        static GameObject SpawnChibiSlot(
            Transform bayRoot,
            GameObject prefab,
            string slotName,
            float localX,
            float yaw,
            ChibiRigPose pose,
            ChibiExpression expr,
            bool turntable = false)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, bayRoot);
            inst.name = slotName;
            inst.transform.SetLocalPositionAndRotation(new Vector3(localX, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
            var rig = inst.GetComponent<ChibiArticulatedRig>();
            if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
            if (turntable)
            {
                var tt = inst.AddComponent<PixelCharacterTurntable>();
                tt.snapStepDegrees = 22.5f;
                tt.holdTicksPerStep = 6;
            }
            return inst;
        }

        static PixelLabClickableEntity AttachClickableEntity(
            GameObject target,
            string entityId,
            string personaId,
            LabZoneKind zoneKind,
            string slotLabel,
            bool isRaw = false,
            float radius = 0.52f,
            float height = 1.25f,
            float centerY = 0.58f,
            PixelLabMascotCarousel carousel = null)
        {
            var click = target.GetComponent<PixelLabClickableEntity>() ?? target.AddComponent<PixelLabClickableEntity>();
            click.entityId = entityId;
            click.personaId = personaId ?? string.Empty;
            click.zoneKind = zoneKind;
            click.slotLabel = slotLabel;
            click.isRawBaseline = isRaw;
            click.pickRadius = radius;
            click.pickHeight = height;
            click.pickCenterOffsetY = centerY;
            click.mascotCarousel = carousel;
            return click;
        }

        static PixelLabClickableEntity SpawnFanDualSlot(
            Transform bayRoot,
            MonsterDatabaseEntry mon,
            int variantIndex,
            float localX,
            float localZ,
            float scale,
            MascotLabDisplayMode mode)
        {
            bool isCarousel = mode == MascotLabDisplayMode.AutoCarousel;
            string prefix = isCarousel ? "Carousel" : "Static";
            var slotAnchor = new GameObject($"{prefix}_{variantIndex:00}_{mon.monsterId}");
            slotAnchor.transform.SetParent(bayRoot, false);
            slotAnchor.transform.SetLocalPositionAndRotation(new Vector3(localX, 0.01f, localZ), Quaternion.Euler(0f, 180f, 0f));

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(mon.prefab, slotAnchor.transform);
            inst.name = mon.monsterId;
            inst.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            inst.transform.localScale = Vector3.one * scale;

            var bounce = inst.GetComponent<ProceduralBounceMotion>();
            if (bounce != null) bounce.enabled = false;

            var cat = inst.GetComponent<CosmicCatPixelMotion>();
            if (cat != null)
            {
                cat.baseYaw = 0f;
                cat.phaseOffset = variantIndex * 0.25f;
                cat.enableRadioWave = false;
            }
            var chloro = inst.GetComponent<ChlorophyllPixelMotion>();
            if (chloro != null)
            {
                chloro.baseYaw = 0f;
                chloro.phaseOffset = variantIndex * 0.25f;
            }

            var carousel = inst.AddComponent<PixelLabMascotCarousel>();
            carousel.displayMode = mode;
            carousel.motionCycleSeconds = 2.6f;
            carousel.phaseOffset = isCarousel ? variantIndex * 0.65f : 0f;
            carousel.maxLocalDriftRadius = 0.36f;
            carousel.cycleExpressionsWithMotion = isCarousel;

            return AttachClickableEntity(
                inst,
                mon.monsterId,
                mon.affiliatedPersonaId,
                LabZoneKind.FansAndMonsters,
                isCarousel ? "动画轮播" : "静置对照",
                isRaw: false,
                radius: 0.48f,
                height: 0.92f,
                centerY: 0.42f,
                carousel: carousel);
        }

        static GameObject CreateFramelessBillboard(
            Transform parent,
            string name,
            Vector3 localPos,
            Font pixelFont,
            string primaryLine,
            string secondaryLine,
            int primaryFontSize,
            int secondaryFontSize,
            Color primaryColor,
            Color secondaryColor,
            TextAnchor alignment)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(34f, 14f, 0f));
            root.transform.localScale = Vector3.one * 0.01f;

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;

            bool hasSecondary = !string.IsNullOrWhiteSpace(secondaryLine) && secondaryFontSize > 0;
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(460f, hasSecondary ? 96f : 56f);
            rt.pivot = alignment == TextAnchor.MiddleRight
                ? new Vector2(1f, 0.5f)
                : alignment == TextAnchor.MiddleLeft
                    ? new Vector2(0f, 0.5f)
                    : new Vector2(0.5f, 0.5f);

            var billboard = root.AddComponent<PixelLabBillboardLabel>();
            billboard.fullCameraFacing = true;
            billboard.fallbackEuler = new Vector3(34f, 14f, 0f);

            // Completely FRAMELESS (no background Image, no GraphicRaycaster) + crisp 1px dark-ink outline!
            AddOutlinedBillboardText(
                root.transform,
                "Primary",
                pixelFont,
                primaryLine,
                primaryFontSize,
                hasSecondary ? new Vector2(0f, 16f) : Vector2.zero,
                new Vector2(460f, 52f),
                primaryColor,
                alignment);

            if (hasSecondary)
            {
                AddOutlinedBillboardText(
                    root.transform,
                    "Secondary",
                    pixelFont,
                    secondaryLine,
                    secondaryFontSize,
                    new Vector2(0f, -20f),
                    new Vector2(460f, 40f),
                    secondaryColor,
                    alignment);
            }

            return root;
        }

        static void AddOutlinedBillboardText(
            Transform parent,
            string name,
            Font font,
            string content,
            int fontSize,
            Vector2 anchoredOffset,
            Vector2 size,
            Color color,
            TextAnchor alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredOffset;
            rt.sizeDelta = size;

            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.06f, 0.09f, 0.96f);
            outline.effectDistance = new Vector2(2.0f, -2.0f);
            outline.useGraphicAlpha = true;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.02f, 0.03f, 0.05f, 0.80f);
            shadow.effectDistance = new Vector2(0f, -3.0f);
            shadow.useGraphicAlpha = true;
        }

        static string ResolvePersonaDisplayLabel(GameMasterDatabase db, string personaId)
        {
            if (db == null || string.IsNullOrWhiteSpace(personaId))
                return "野生怪物";
            var list = new List<CharacterDatabaseEntry>();
            db.GetCharactersByPersona(personaId, list);
            return list.Count > 0 ? list[0].displayName : personaId;
        }

        static Material BuildOrLoadSandboxGridMaterial()
        {
            string matPath = Root + "Art/Palettes/PixelLab/M_SandboxGridOverlay.mat";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(matPath)));
            var shader = Shader.Find("Chu2u/PixelDecalTransparent");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            else { mat.shader = shader; }
            mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            mat.SetColor("_BaseColor", new Color(0.55f, 0.60f, 0.68f, 0.25f));
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            mat.SetFloat("_DitherFade", 1f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        static Material BuildOrLoadStudioFloorMaterial(string matName, Color tint)
        {
            string matPath = Root + "Art/Palettes/PixelLab/" + matName + ".mat";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(matPath)));
            var shader = Shader.Find("Chu2u/PixelToonLit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            else { mat.shader = shader; }
            mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            mat.SetColor("_BaseColor", tint);
            mat.SetColor("_ShadowTint", new Color(0.68f, 0.72f, 0.82f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 0f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        [MenuItem("Chu2u/Pixel World/Build lab WebGL")]
        public static void BatchBuildLabWebGL()
        {
            RebuildLab();
            CheckShaders();
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/PixelLabWebGL"));
            const BuildTarget target = BuildTarget.WebGL;
            var previousApis = PlayerSettings.GetGraphicsAPIs(target);
            bool automatic = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            bool pinWebGL2 = automatic || !previousApis.SequenceEqual(new[] { GraphicsDeviceType.OpenGLES3 });
            try
            {
                if (pinWebGL2)
                {
                    PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                    PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.OpenGLES3 });
                }
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath }, locationPathName = output, target = target, options = BuildOptions.StrictMode
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Pixel lab WebGL build failed.");
            }
            finally
            {
                if (pinWebGL2)
                {
                    PlayerSettings.SetGraphicsAPIs(target, previousApis);
                    PlayerSettings.SetUseDefaultGraphicsAPIs(target, automatic);
                }
            }
        }
    }
}
