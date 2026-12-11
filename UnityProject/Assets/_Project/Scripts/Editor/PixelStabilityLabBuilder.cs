using System;
using System.IO;
using System.Linq;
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

namespace Chu2uDungeon.Editor
{
    public static class PixelStabilityLabBuilder
    {
        const string Root = "Assets/_Project/";
        const string ScenePath = Root + "Scenes/PixelStabilityLab.unity";
        const string StagePath = Root + "Prefabs/PixelLab/PixelStabilityStage.prefab";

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
                                if (!info.Success) throw new BuildFailedException(shader.name + " / " + pass.Name + " / " + stage + " " + string.Join("\n", info.Messages.Select(m => m.message)));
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
                    if (m.severity == ShaderCompilerMessageSeverity.Error) throw new BuildFailedException(shader.name + " " + m.message);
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

            var existing = SceneManager.GetSceneByPath(ScenePath);
            if (existing.isLoaded && existing.isDirty) throw new BuildFailedException("Save the open lab scene before rebuilding.");
            var previous = SceneManager.GetActiveScene();
            bool useSingle = Application.isBatchMode || (SceneManager.sceneCount == 1 && string.IsNullOrEmpty(previous.path));
            bool keepOpen = existing.isLoaded || useSingle;
            bool replaceActive = previous.path == ScenePath || useSingle;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, useSingle ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                RenderSettings.skybox = Load<Material>(Root + "Art/Palettes/M_Chu2u_HdrAtmosphereSky.mat");
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.733f, .867f, .961f);
                RenderSettings.ambientEquatorColor = new Color(.910f, .925f, .937f);
                RenderSettings.ambientGroundColor = new Color(.549f, .584f, .659f);

                var stage = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(StagePath), scene);
                // Unpack outermost stage root so we can cleanly partition into 3 permanent zones while keeping all nested prefabs & HUD refs intact!
                PrefabUtility.UnpackPrefabInstance(stage, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);

                BuildThreeZoneLab(scene, stage);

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
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new BuildFailedException("Unable to save " + ScenePath);
            }
            finally
            {
                if (!replaceActive && previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (!keepOpen && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>
        /// Clean 3-Zone PixelStabilityLab Architecture:
        ///   Zone 1 (0, 0, 0)  : Character Calibration Zone (unified matte neutral floor, ZERO walls, 1 character per row!)
        ///   Zone 2 (34, 0, 0) : Fans & Monsters Zone (ALL Cosmic Cats moved here + GhostWave + motion strip)
        ///   Zone 3 (70, 0, 0) : Environment & Biome Zone (0F Bedroom, 1F Office, 2A Conservatory, 2B Lab, 10m stability platform)
        /// </summary>
        static void BuildThreeZoneLab(Scene scene, GameObject stage)
        {
            const float fansZoneX = 34f;
            const float envZoneX = 70f;

            Material studioFloorMat = BuildOrLoadStudioFloorMaterial("M_PixelLab_StudioFloor", new Color(0.45f, 0.50f, 0.46f, 1f));
            Material dividerLineMat = BuildOrLoadStudioFloorMaterial("M_PixelLab_StudioDivider", new Color(0.35f, 0.40f, 0.37f, 1f));
            Material checkerMat = Load<Material>(Root + "Art/Palettes/PixelLab/M_PixelLab_Checker.mat");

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
            // ZONE 1: CHARACTERS (0, 0, 0) — Unified neutral studio floor, ZERO walls, 1 character per row!
            // =========================================================================
            var zoneChars = MakeZoneRoot("Zone1_Characters", Vector3.zero);
            AddFloorBox(zoneChars.transform, "StudioFloor_Unified", new Vector3(0.75f, -0.14f, -22.0f), new Vector3(20.5f, 0.28f, 62.0f), studioFloorMat);
            // Subtle hairline lane dividers between character rows (7 slots: Raw / Idle / Walk / Happy / Back / 16D / WeaponShowcase!)
            AddFloorBox(zoneChars.transform, "RowDivider_0_1", new Vector3(0.75f, 0.002f,  0.90f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_1_2", new Vector3(0.75f, 0.002f, -1.70f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_2_3", new Vector3(0.75f, 0.002f, -4.30f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_3_4", new Vector3(0.75f, 0.002f, -6.90f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_4_5", new Vector3(0.75f, 0.002f, -9.50f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_5_6", new Vector3(0.75f, 0.002f, -12.10f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_6_7", new Vector3(0.75f, 0.002f, -14.70f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_7_8", new Vector3(0.75f, 0.002f, -17.30f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_8_9", new Vector3(0.75f, 0.002f, -19.90f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_9_10", new Vector3(0.75f, 0.002f, -22.50f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_10_11", new Vector3(0.75f, 0.002f, -25.10f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_11_12", new Vector3(0.75f, 0.002f, -27.70f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_12_13", new Vector3(0.75f, 0.002f, -30.30f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_13_14", new Vector3(0.75f, 0.002f, -32.90f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_14_15", new Vector3(0.75f, 0.002f, -35.50f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_15_16", new Vector3(0.75f, 0.002f, -38.10f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_16_17", new Vector3(0.75f, 0.002f, -40.70f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_17_18", new Vector3(0.75f, 0.002f, -43.30f), new Vector3(15.2f, 0.004f, 0.03f), dividerLineMat);

            // --- Row 0 (z = +2.2): Komatsu Midori (小松绿) ---
            var rowKomatsu = new GameObject("Row00_KomatsuMidori").transform;
            rowKomatsu.SetParent(zoneChars.transform, false);
            rowKomatsu.localPosition = new Vector3(0f, 0f, 2.2f);

            var rawKomatsu = BuildOrLoadRawTripoCharacterModel("KomatsuMidori");
            if (rawKomatsu != null)
            {
                var rawRoot = new GameObject("00_Komatsu_RawTripo_1.18m");
                rawRoot.transform.SetParent(rowKomatsu, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawKomatsu.model, rawRoot.transform);
                vis.name = "Visuals";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawKomatsu.material;
                    mr.sharedMaterials = arr;
                }
            }

            var komatsuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_KomatsuMidori.prefab");
            if (komatsuPrefab != null)
            {
                void SpawnKomatsu(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(komatsuPrefab, rowKomatsu);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnKomatsu("01_Komatsu_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnKomatsu("02_Komatsu_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnKomatsu("03_Komatsu_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnKomatsu("04_Komatsu_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnKomatsu("05_Komatsu_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnKomatsu("06_Komatsu_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 1 (z = -0.4): Chu2u (羽啾) ---
            var rowChu2u = new GameObject("Row01_Chu2u").transform;
            rowChu2u.SetParent(zoneChars.transform, false);
            rowChu2u.localPosition = new Vector3(0f, 0f, -0.4f);

            var rawChu2u = BuildOrLoadRawTripoCharacterModel("Chu2u");
            if (rawChu2u != null)
            {
                var rawRoot = new GameObject("00_Chu2u_RawTripo_1.28m");
                rawRoot.transform.SetParent(rowChu2u, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawChu2u.model, rawRoot.transform);
                vis.name = "Visuals";
                // Raw Tripo OBJ (+X forward, ~1.00m total height) imports to Unity as -X forward; rotate +90 Y to face +Z and scale to 1.268m (Hair Top ~ 1.18m)!
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                vis.transform.localScale = Vector3.one * 1.268f;
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * 1.268f;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawChu2u.material;
                    mr.sharedMaterials = arr;
                }
            }

            var chu2uPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Chu2u.prefab");
            if (chu2uPrefab != null)
            {
                void SpawnChu2u(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(chu2uPrefab, rowChu2u);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnChu2u("01_Chu2u_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnChu2u("02_Chu2u_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnChu2u("03_Chu2u_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnChu2u("04_Chu2u_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnChu2u("05_Chu2u_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnChu2u("06_Chu2u_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 2 (z = -3.0): Sumire (枝堇) ---
            var rowSumire = new GameObject("Row02_Sumire").transform;
            rowSumire.SetParent(zoneChars.transform, false);
            rowSumire.localPosition = new Vector3(0f, 0f, -3.0f);

            var rawSumire = BuildOrLoadRawTripoCharacterModel("Sumire");
            if (rawSumire != null)
            {
                var rawRoot = new GameObject("00_Sumire_RawTripo_1.18m");
                rawRoot.transform.SetParent(rowSumire, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawSumire.model, rawRoot.transform);
                vis.name = "Visuals";
                // Raw Tripo OBJ (+X forward, ~1.00m) imports to Unity as -X forward; rotate +90 Y to face +Z and scale to 1.18m!
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                vis.transform.localScale = Vector3.one * 1.18f;
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * 1.18f;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawSumire.material;
                    mr.sharedMaterials = arr;
                }
            }

            var sumirePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Sumire.prefab");
            if (sumirePrefab != null)
            {
                void SpawnSumire(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(sumirePrefab, rowSumire);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnSumire("01_Sumire_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnSumire("02_Sumire_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnSumire("03_Sumire_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnSumire("04_Sumire_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnSumire("05_Sumire_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnSumire("06_Sumire_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 3 (z = -5.6): Diudiu (丢丢不丢丢 · SP Hidden Character) ---
            var rowDiudiu = new GameObject("Row03_Diudiu").transform;
            rowDiudiu.SetParent(zoneChars.transform, false);
            rowDiudiu.localPosition = new Vector3(0f, 0f, -5.6f);

            var rawDiudiu = BuildOrLoadRawTripoCharacterModel("Diudiu");
            if (rawDiudiu != null)
            {
                var rawRoot = new GameObject("00_Diudiu_RawTripo_1.26m");
                rawRoot.transform.SetParent(rowDiudiu, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawDiudiu.model, rawRoot.transform);
                vis.name = "Visuals";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                vis.transform.localScale = Vector3.one * 1.26f;
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * 1.26f;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawDiudiu.material;
                    mr.sharedMaterials = arr;
                }
            }

            var diudiuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Diudiu.prefab");
            if (diudiuPrefab != null)
            {
                void SpawnDiudiu(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(diudiuPrefab, rowDiudiu);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnDiudiu("01_Diudiu_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnDiudiu("02_Diudiu_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnDiudiu("03_Diudiu_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnDiudiu("04_Diudiu_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnDiudiu("05_Diudiu_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnDiudiu("06_Diudiu_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 4 (z = -8.2): Buxianghuola (不响嚯啦 · SP Hidden Character) ---
            var rowBuxianghuola = new GameObject("Row04_Buxianghuola").transform;
            rowBuxianghuola.SetParent(zoneChars.transform, false);
            rowBuxianghuola.localPosition = new Vector3(0f, 0f, -8.2f);

            var rawBuxianghuola = BuildOrLoadRawTripoCharacterModel("Buxianghuola");
            if (rawBuxianghuola != null)
            {
                var rawRoot = new GameObject("00_Buxianghuola_RawTripo_1.43m");
                rawRoot.transform.SetParent(rowBuxianghuola, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawBuxianghuola.model, rawRoot.transform);
                vis.name = "Visuals";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                vis.transform.localScale = Vector3.one * 1.425f;
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * 1.425f;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawBuxianghuola.material;
                    mr.sharedMaterials = arr;
                }
            }

            var buxianghuolaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Buxianghuola.prefab");
            if (buxianghuolaPrefab != null)
            {
                void SpawnBuxianghuola(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(buxianghuolaPrefab, rowBuxianghuola);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnBuxianghuola("01_Buxianghuola_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnBuxianghuola("02_Buxianghuola_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnBuxianghuola("03_Buxianghuola_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnBuxianghuola("04_Buxianghuola_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnBuxianghuola("05_Buxianghuola_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnBuxianghuola("06_Buxianghuola_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 5 (z = -10.8): Chu2uAlien (羽啾·外星人机能外套形态) ---
            var rowChu2uAlien = new GameObject("Row05_Chu2uAlien").transform;
            rowChu2uAlien.SetParent(zoneChars.transform, false);
            rowChu2uAlien.localPosition = new Vector3(0f, 0f, -10.8f);

            var rawChu2uAlien = BuildOrLoadRawTripoCharacterModel("Chu2uAlien");
            if (rawChu2uAlien != null)
            {
                var rawRoot = new GameObject("00_Chu2uAlien_RawTripo_1.26m");
                rawRoot.transform.SetParent(rowChu2uAlien, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawChu2uAlien.model, rawRoot.transform);
                vis.name = "Visuals";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                vis.transform.localScale = Vector3.one * 1.265f;
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * 1.265f;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawChu2uAlien.material;
                    mr.sharedMaterials = arr;
                }
            }

            var chu2uAlienPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Chu2uAlien.prefab");
            if (chu2uAlienPrefab != null)
            {
                void SpawnChu2uAlien(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(chu2uAlienPrefab, rowChu2uAlien);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnChu2uAlien("01_Chu2uAlien_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnChu2uAlien("02_Chu2uAlien_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnChu2uAlien("03_Chu2uAlien_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnChu2uAlien("04_Chu2uAlien_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnChu2uAlien("05_Chu2uAlien_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnChu2uAlien("06_Chu2uAlien_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 6 (z = -13.4): BuxianghuolaSwimsuit (SP 隐藏角色 · 不响嚯啦夏日泳装) ---
            var rowBuxSwim = new GameObject("Row06_BuxianghuolaSwimsuit").transform;
            rowBuxSwim.SetParent(zoneChars.transform, false);
            rowBuxSwim.localPosition = new Vector3(0f, 0f, -13.4f);

            var rawBuxSwim = BuildOrLoadRawTripoCharacterModel("BuxianghuolaSwimsuit");
            if (rawBuxSwim != null)
            {
                var rawRoot = new GameObject("00_BuxianghuolaSwimsuit_RawTripo_1.42m");
                rawRoot.transform.SetParent(rowBuxSwim, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawBuxSwim.model, rawRoot.transform);
                vis.name = "Visuals";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                vis.transform.localScale = Vector3.one * 1.425f;
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * 1.425f;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawBuxSwim.material;
                    mr.sharedMaterials = arr;
                }
            }

            var buxSwimPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_BuxianghuolaSwimsuit.prefab");
            if (buxSwimPrefab != null)
            {
                void SpawnBuxSwim(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(buxSwimPrefab, rowBuxSwim);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnBuxSwim("01_BuxianghuolaSwimsuit_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnBuxSwim("02_BuxianghuolaSwimsuit_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnBuxSwim("03_BuxianghuolaSwimsuit_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnBuxSwim("04_BuxianghuolaSwimsuit_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnBuxSwim("05_BuxianghuolaSwimsuit_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnBuxSwim("06_BuxianghuolaSwimsuit_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 7 (z = -16.0): Hazel (灰泽满 · 风纪委员) ---
            var rowHazel = new GameObject("Row07_Hazel").transform;
            rowHazel.SetParent(zoneChars.transform, false);
            rowHazel.localPosition = new Vector3(0f, 0f, -16.0f);

            var rawHazel = BuildOrLoadRawTripoCharacterModel("Hazel");
            if (rawHazel != null)
            {
                var rawRoot = new GameObject("00_Hazel_RawTripo_1.28m");
                rawRoot.transform.SetParent(rowHazel, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawHazel.model, rawRoot.transform);
                vis.name = "Visuals";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                vis.transform.localScale = Vector3.one * 1.28f;
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * 1.28f;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawHazel.material;
                    mr.sharedMaterials = arr;
                }
            }

            var hazelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Hazel.prefab");
            if (hazelPrefab != null)
            {
                void SpawnHazel(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(hazelPrefab, rowHazel);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnHazel("01_Hazel_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnHazel("02_Hazel_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnHazel("03_Hazel_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnHazel("04_Hazel_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnHazel("05_Hazel_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnHazel("06_Hazel_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 8 (z = -18.6): Izayoi (十六萤 · 白化浣熊暖黄绿茶屋/武士女仆) ---
            var rowIzayoi = new GameObject("Row08_Izayoi").transform;
            rowIzayoi.SetParent(zoneChars.transform, false);
            rowIzayoi.localPosition = new Vector3(0f, 0f, -18.6f);

            var rawIzayoi = BuildOrLoadRawTripoCharacterModel("Izayoi");
            if (rawIzayoi != null)
            {
                var rawRoot = new GameObject("00_Izayoi_RawTripo_1.25m");
                rawRoot.transform.SetParent(rowIzayoi, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawIzayoi.model, rawRoot.transform);
                vis.name = "Visuals";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                vis.transform.localScale = Vector3.one * 1.25f;
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * 1.25f;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawIzayoi.material;
                    mr.sharedMaterials = arr;
                }
            }

            var izayoiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Izayoi.prefab");
            if (izayoiPrefab != null)
            {
                void SpawnIzayoi(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(izayoiPrefab, rowIzayoi);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnIzayoi("01_Izayoi_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnIzayoi("02_Izayoi_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnIzayoi("03_Izayoi_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnIzayoi("04_Izayoi_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnIzayoi("05_Izayoi_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnIzayoi("06_Izayoi_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 9 (z = -21.2): Mizuki (弥月 · 粉白科幻/机能实验室兔耳 + 悬浮软跟随机械兔耳) ---
            var rowMizuki = new GameObject("Row09_Mizuki").transform;
            rowMizuki.SetParent(zoneChars.transform, false);
            rowMizuki.localPosition = new Vector3(0f, 0f, -21.2f);

            var rawMizuki = BuildOrLoadRawTripoCharacterModel("Mizuki");
            if (rawMizuki != null)
            {
                var rawRoot = new GameObject("00_Mizuki_RawTripo_1.51m");
                rawRoot.transform.SetParent(rowMizuki, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawMizuki.model, rawRoot.transform);
                vis.name = "RawVisual";
                // Tripo Smart Mesh P2 raw OBJ (+X front) imports into Unity LH as -X front -> +90 Y faces +Z (matches PF_Unit_*).
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                var b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!hasB) { b = mr.bounds; hasB = true; }
                    else b.Encapsulate(mr.bounds);
                }
                float scale = (hasB && b.size.y > 0.001f) ? (1.48f / b.size.y) : 1f;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, hasB ? -b.min.y * scale : 0f, 0f);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * scale;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawMizuki.material;
                    mr.sharedMaterials = arr;
                }
            }

            var mizukiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Mizuki.prefab");
            if (mizukiPrefab != null)
            {
                void SpawnMizuki(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(mizukiPrefab, rowMizuki);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnMizuki("01_Mizuki_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnMizuki("02_Mizuki_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnMizuki("03_Mizuki_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnMizuki("04_Mizuki_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnMizuki("05_Mizuki_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnMizuki("06_Mizuki_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 10 (z = -23.8): HazelSchool (灰泽满 · 原设校服) ---
            var rowHazelSchool = new GameObject("Row10_HazelSchool").transform;
            rowHazelSchool.SetParent(zoneChars.transform, false);
            rowHazelSchool.localPosition = new Vector3(0f, 0f, -23.8f);

            var rawHazelSchool = BuildOrLoadRawTripoCharacterModel("HazelSchool");
            if (rawHazelSchool != null)
            {
                var rawRoot = new GameObject("00_HazelSchool_RawTripo_1.18m");
                rawRoot.transform.SetParent(rowHazelSchool, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawHazelSchool.model, rawRoot.transform);
                vis.name = "Visuals";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                vis.transform.localScale = Vector3.one * 1.18f;
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * 1.18f;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawHazelSchool.material;
                    mr.sharedMaterials = arr;
                }
            }

            var hazelSchoolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_HazelSchool.prefab");
            if (hazelSchoolPrefab != null)
            {
                void SpawnHazelSchool(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(hazelSchoolPrefab, rowHazelSchool);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnHazelSchool("01_HazelSchool_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnHazelSchool("02_HazelSchool_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnHazelSchool("03_HazelSchool_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnHazelSchool("04_HazelSchool_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnHazelSchool("05_HazelSchool_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnHazelSchool("06_HazelSchool_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 11 (z = -26.4): Liko (莉蔻 · 27期 · 不戴帽黑橙兔耳 + 外星胡萝卜汁手枪) ---
            var rowLiko = new GameObject("Row11_Liko").transform;
            rowLiko.SetParent(zoneChars.transform, false);
            rowLiko.localPosition = new Vector3(0f, 0f, -26.4f);

            var rawLiko = BuildOrLoadRawTripoCharacterModel("Liko");
            if (rawLiko != null)
            {
                var rawRoot = new GameObject("00_Liko_RawTripo_1.43m");
                rawRoot.transform.SetParent(rowLiko, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawLiko.model, rawRoot.transform);
                vis.name = "RawVisual";
                // Tripo Smart Mesh P2 raw OBJ (+X front) imports into Unity LH as -X front -> +90 Y faces +Z (matches PF_Unit_*).
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                var b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!hasB) { b = mr.bounds; hasB = true; }
                    else b.Encapsulate(mr.bounds);
                }
                float scale = (hasB && b.size.y > 0.001f) ? (1.43f / b.size.y) : 1f;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, hasB ? -b.min.y * scale : 0f, 0f);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * scale;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawLiko.material;
                    mr.sharedMaterials = arr;
                }
            }

            var likoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Liko.prefab");
            if (likoPrefab != null)
            {
                void SpawnLiko(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(likoPrefab, rowLiko);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnLiko("01_Liko_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnLiko("02_Liko_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnLiko("03_Liko_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnLiko("04_Liko_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnLiko("05_Liko_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnLiko("06_Liko_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 12 (z = -29.0): Kloa (克罗雅 · 27期 · 圣洁恶魔修女：双面长头巾 + 恶魔弯角 + 悬浮光环 + 12FPS小蝠翼 + 爱心尾) ---
            var rowKloa = new GameObject("Row12_Kloa").transform;
            rowKloa.SetParent(zoneChars.transform, false);
            rowKloa.localPosition = new Vector3(0f, 0f, -29.0f);

            var rawKloa = BuildOrLoadRawTripoCharacterModel("Kloa");
            if (rawKloa != null)
            {
                var rawRoot = new GameObject("00_Kloa_RawTripo_1.42m");
                rawRoot.transform.SetParent(rowKloa, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawKloa.model, rawRoot.transform);
                vis.name = "RawVisual";
                // Tripo Smart Mesh P2 raw OBJ (+X front) imports into Unity LH as -X front -> +90 Y faces +Z (matches PF_Unit_*).
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                var b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!hasB) { b = mr.bounds; hasB = true; }
                    else b.Encapsulate(mr.bounds);
                }
                float scale = (hasB && b.size.y > 0.001f) ? (1.42f / b.size.y) : 1f;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, hasB ? -b.min.y * scale : 0f, 0f);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * scale;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawKloa.material;
                    mr.sharedMaterials = arr;
                }
            }

            var kloaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Kloa.prefab");
            if (kloaPrefab != null)
            {
                void SpawnKloa(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(kloaPrefab, rowKloa);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnKloa("01_Kloa_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnKloa("02_Kloa_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnKloa("03_Kloa_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnKloa("04_Kloa_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnKloa("05_Kloa_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnKloa("06_Kloa_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 13 (z = -31.6): KuonRei (久远澪 · SP隐藏 · 数字生命.exe 萌袖针织开衫水手服 + 无鞋白过膝袜) ---
            var rowKuonRei = new GameObject("Row13_KuonRei").transform;
            rowKuonRei.SetParent(zoneChars.transform, false);
            rowKuonRei.localPosition = new Vector3(0f, 0f, -31.6f);

            var rawKuonRei = BuildOrLoadRawTripoCharacterModel("KuonRei");
            if (rawKuonRei != null)
            {
                var rawRoot = new GameObject("00_KuonRei_RawTripo_1.18m");
                rawRoot.transform.SetParent(rowKuonRei, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawKuonRei.model, rawRoot.transform);
                vis.name = "RawVisual";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                var b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!hasB) { b = mr.bounds; hasB = true; }
                    else b.Encapsulate(mr.bounds);
                }
                float scale = (hasB && b.size.y > 0.001f) ? (1.182f / b.size.y) : 1f;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, hasB ? -b.min.y * scale : 0f, 0f);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * scale;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawKuonRei.material;
                    mr.sharedMaterials = arr;
                }
            }

            var kuonReiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_KuonRei.prefab");
            if (kuonReiPrefab != null)
            {
                void SpawnKuonRei(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(kuonReiPrefab, rowKuonRei);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnKuonRei("01_KuonRei_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnKuonRei("02_KuonRei_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnKuonRei("03_KuonRei_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnKuonRei("04_KuonRei_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnKuonRei("05_KuonRei_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnKuonRei("06_KuonRei_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 14 (z = -34.2): XiaoRei (小澪 · SP隐藏独立角色 · 奶白贝雷帽 + 鹅黄小书包 + 幼态方案A) ---
            var rowXiaoRei = new GameObject("Row14_XiaoRei").transform;
            rowXiaoRei.SetParent(zoneChars.transform, false);
            rowXiaoRei.localPosition = new Vector3(0f, 0f, -34.2f);

            var rawXiaoRei = BuildOrLoadRawTripoCharacterModel("XiaoRei");
            if (rawXiaoRei != null)
            {
                var rawRoot = new GameObject("00_XiaoRei_RawTripo_1.25m");
                rawRoot.transform.SetParent(rowXiaoRei, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawXiaoRei.model, rawRoot.transform);
                vis.name = "RawVisual";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                var b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!hasB) { b = mr.bounds; hasB = true; }
                    else b.Encapsulate(mr.bounds);
                }
                float scale = (hasB && b.size.y > 0.001f) ? (1.249f / b.size.y) : 1f;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, hasB ? -b.min.y * scale : 0f, 0f);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * scale;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawXiaoRei.material;
                    mr.sharedMaterials = arr;
                }
            }

            var xiaoReiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_XiaoRei.prefab");
            if (xiaoReiPrefab != null)
            {
                void SpawnXiaoRei(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(xiaoReiPrefab, rowXiaoRei);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnXiaoRei("01_XiaoRei_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnXiaoRei("02_XiaoRei_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnXiaoRei("03_XiaoRei_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnXiaoRei("04_XiaoRei_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnXiaoRei("05_XiaoRei_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnXiaoRei("06_XiaoRei_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 15 (z = -36.8): MizukiWitch (弥月 · 魔女服) ---
            var rowMizukiWitch = new GameObject("Row15_MizukiWitch").transform;
            rowMizukiWitch.SetParent(zoneChars.transform, false);
            rowMizukiWitch.localPosition = new Vector3(0f, 0f, -36.8f);

            var rawMizukiWitch = BuildOrLoadRawTripoCharacterModel("MizukiWitch");
            if (rawMizukiWitch != null)
            {
                var rawRoot = new GameObject("00_MizukiWitch_RawTripo_1.39m");
                rawRoot.transform.SetParent(rowMizukiWitch, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawMizukiWitch.model, rawRoot.transform);
                vis.name = "RawVisual";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                var b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!hasB) { b = mr.bounds; hasB = true; }
                    else b.Encapsulate(mr.bounds);
                }
                float scale = (hasB && b.size.y > 0.001f) ? (1.393f / b.size.y) : 1f;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, hasB ? -b.min.y * scale : 0f, 0f);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * scale;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawMizukiWitch.material;
                    mr.sharedMaterials = arr;
                }
            }

            var mizukiWitchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_MizukiWitch.prefab");
            if (mizukiWitchPrefab != null)
            {
                void SpawnMizukiWitch(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(mizukiWitchPrefab, rowMizukiWitch);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnMizukiWitch("01_MizukiWitch_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnMizukiWitch("02_MizukiWitch_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnMizukiWitch("03_MizukiWitch_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnMizukiWitch("04_MizukiWitch_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnMizukiWitch("05_MizukiWitch_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnMizukiWitch("06_MizukiWitch_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 16 (z = -39.4): MizukiJirai (弥月 · 地雷服) ---
            var rowMizukiJirai = new GameObject("Row16_MizukiJirai").transform;
            rowMizukiJirai.SetParent(zoneChars.transform, false);
            rowMizukiJirai.localPosition = new Vector3(0f, 0f, -39.4f);

            var rawMizukiJirai = BuildOrLoadRawTripoCharacterModel("MizukiJirai");
            if (rawMizukiJirai != null)
            {
                var rawRoot = new GameObject("00_MizukiJirai_RawTripo_1.45m");
                rawRoot.transform.SetParent(rowMizukiJirai, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawMizukiJirai.model, rawRoot.transform);
                vis.name = "RawVisual";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                var b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!hasB) { b = mr.bounds; hasB = true; }
                    else b.Encapsulate(mr.bounds);
                }
                float scale = (hasB && b.size.y > 0.001f) ? (1.450f / b.size.y) : 1f;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, hasB ? -b.min.y * scale : 0f, 0f);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * scale;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawMizukiJirai.material;
                    mr.sharedMaterials = arr;
                }
            }

            var mizukiJiraiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_MizukiJirai.prefab");
            if (mizukiJiraiPrefab != null)
            {
                void SpawnMizukiJirai(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(mizukiJiraiPrefab, rowMizukiJirai);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnMizukiJirai("01_MizukiJirai_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnMizukiJirai("02_MizukiJirai_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnMizukiJirai("03_MizukiJirai_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnMizukiJirai("04_MizukiJirai_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnMizukiJirai("05_MizukiJirai_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnMizukiJirai("06_MizukiJirai_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 17 (z = -42.0): HazelChef (灰泽满 · 厨娘服) ---
            var rowHazelChef = new GameObject("Row17_HazelChef").transform;
            rowHazelChef.SetParent(zoneChars.transform, false);
            rowHazelChef.localPosition = new Vector3(0f, 0f, -42.0f);

            var rawHazelChef = BuildOrLoadRawTripoCharacterModel("HazelChef");
            if (rawHazelChef != null)
            {
                var rawRoot = new GameObject("00_HazelChef_RawTripo_1.24m");
                rawRoot.transform.SetParent(rowHazelChef, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawHazelChef.model, rawRoot.transform);
                vis.name = "RawVisual";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                var b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!hasB) { b = mr.bounds; hasB = true; }
                    else b.Encapsulate(mr.bounds);
                }
                float scale = (hasB && b.size.y > 0.001f) ? (1.24f / b.size.y) : 1f;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, hasB ? -b.min.y * scale : 0f, 0f);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * scale;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawHazelChef.material;
                    mr.sharedMaterials = arr;
                }
            }

            var hazelChefPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_HazelChef.prefab");
            if (hazelChefPrefab != null)
            {
                void SpawnHazelChef(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(hazelChefPrefab, rowHazelChef);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnHazelChef("01_HazelChef_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnHazelChef("02_HazelChef_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnHazelChef("03_HazelChef_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnHazelChef("04_HazelChef_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnHazelChef("05_HazelChef_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnHazelChef("06_HazelChef_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // --- Row 18 (z = -44.6): HazelWhiteDress (灰泽满 · 白连衣裙) ---
            var rowHazelWhiteDress = new GameObject("Row18_HazelWhiteDress").transform;
            rowHazelWhiteDress.SetParent(zoneChars.transform, false);
            rowHazelWhiteDress.localPosition = new Vector3(0f, 0f, -44.6f);

            var rawHazelWhiteDress = BuildOrLoadRawTripoCharacterModel("HazelWhiteDress");
            if (rawHazelWhiteDress != null)
            {
                var rawRoot = new GameObject("00_HazelWhiteDress_RawTripo_1.18m");
                rawRoot.transform.SetParent(rowHazelWhiteDress, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(rawHazelWhiteDress.model, rawRoot.transform);
                vis.name = "RawVisual";
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                var b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!hasB) { b = mr.bounds; hasB = true; }
                    else b.Encapsulate(mr.bounds);
                }
                float scale = (hasB && b.size.y > 0.001f) ? (1.182f / b.size.y) : 1f;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, hasB ? -b.min.y * scale : 0f, 0f);
                var policy = vis.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one * scale;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var arr = new Material[cnt];
                    for (int s = 0; s < cnt; s++) arr[s] = rawHazelWhiteDress.material;
                    mr.sharedMaterials = arr;
                }
            }

            var hazelWhiteDressPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_HazelWhiteDress.prefab");
            if (hazelWhiteDressPrefab != null)
            {
                void SpawnHazelWhiteDress(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(hazelWhiteDressPrefab, rowHazelWhiteDress);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnHazelWhiteDress("01_HazelWhiteDress_Articulated_Idle",        -2.25f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnHazelWhiteDress("02_HazelWhiteDress_Articulated_Walk",        -0.75f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnHazelWhiteDress("03_HazelWhiteDress_Articulated_Happy",        0.75f, 180f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnHazelWhiteDress("04_HazelWhiteDress_Articulated_Back",         2.25f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnHazelWhiteDress("05_HazelWhiteDress_Articulated_Turntable16D", 3.75f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
                SpawnHazelWhiteDress("06_HazelWhiteDress_WeaponShowcase",           5.25f, 180f, ChibiRigPose.WeaponShowcase, ChibiExpression.Idle);
            }

            // =========================================================================
            // ZONE 2: FANS & MONSTERS (34, 0, 0) — Cosmic Cats + Chlorophyll + PinkAxolotl (Adult / Baby / HatchEgg)!
            // =========================================================================
            var zoneFans = MakeZoneRoot("Zone2_FansAndMonsters", new Vector3(fansZoneX, 0f, 0f));
            AddFloorBox(zoneFans.transform, "FansFloor_Unified", new Vector3(0f, -0.14f, -23.5f), new Vector3(16f, 0.28f, 64f), studioFloorMat);
            AddFloorBox(zoneFans.transform, "FansMotionTrack_Checker", new Vector3(0f, 0.003f, 3.6f), new Vector3(12f, 0.006f, 2.0f), checkerMat);

            // Cleanly retire legacy pre-Tripo stage Cosmic Cats (now replaced by live Tripo Solid-Jelly MatCap prefabs!)
            foreach (var legacyName in new[] { "Green GameplayRoot", "Blue GameplayRoot", "Purple GameplayRoot", "Yellow GameplayRoot", "Red GameplayRoot" })
            {
                var legacy = stage.transform.Find(legacyName);
                if (legacy != null) UnityEngine.Object.DestroyImmediate(legacy.gameObject);
            }

            void SpawnShowcaseCat(
                string slotName, string variant, Vector3 localPos, float yaw, float scaleMul,
                CosmicCatPixelMotion.MotionType motionType, CosmicCatExpression expr, bool radioWave = false, float phase = 0f)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/Companions/PF_Mascot_CosmicCat_{variant}.prefab");
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zoneFans.transform);
                inst.name = slotName;
                inst.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale = Vector3.one * scaleMul;

                // Disable dungeon ProceduralBounceMotion in Lab so CosmicCatPixelMotion drives strict 12 FPS Lab showcase cleanly!
                var bounce = inst.GetComponent<Chu2uDungeon.Presentation.ProceduralBounceMotion>();
                if (bounce != null) bounce.enabled = false;

                var catMotion = inst.GetComponent<CosmicCatPixelMotion>();
                if (catMotion != null)
                {
                    catMotion.motion = motionType;
                    catMotion.defaultExpression = expr;
                    catMotion.enableRadioWave = radioWave;
                    catMotion.baseYaw = 0f;
                    catMotion.phaseOffset = phase;
                }
            }

            // Row 0 (z = +1.4): 5 Solid-Jelly Colors + 3 Core Mouths (^ / — / w) + 12 FPS Radio-Wave Broadcast + GhostWave!
            SpawnShowcaseCat("00_CosmicCat_Green_Idle_V",      "Green",     new Vector3(-4.0f, 0.01f, 1.4f), 180f, 1.0f, CosmicCatPixelMotion.MotionType.IdleSquashBreath,  CosmicCatExpression.InvertedV, false, 0.0f);
            SpawnShowcaseCat("01_CosmicCat_Blue_Flat_Wave",    "Blue",      new Vector3(-2.3f, 0.01f, 1.4f), 180f, 1.0f, CosmicCatPixelMotion.MotionType.RadioWaveBroadcast, CosmicCatExpression.FlatDash,  true,  0.2f);
            SpawnShowcaseCat("02_CosmicCat_Purple_W_Turn16D",  "Purple",    new Vector3(-0.6f, 0.01f, 1.4f), 180f, 1.0f, CosmicCatPixelMotion.MotionType.TurntableSpin,      CosmicCatExpression.CatSmileW, false, 0.4f);
            SpawnShowcaseCat("03_CosmicCat_Yellow_W_Hop",      "Yellow",    new Vector3( 1.2f, 0.01f, 1.4f), 180f, 1.0f, CosmicCatPixelMotion.MotionType.PatrolHop,          CosmicCatExpression.CatSmileW, false, 0.6f);
            SpawnShowcaseCat("04_CosmicCat_Green_RadioWave",   "Green",     new Vector3( 3.0f, 0.01f, 1.4f), 180f, 1.0f, CosmicCatPixelMotion.MotionType.RadioWaveBroadcast, CosmicCatExpression.RadioWaveO, true, 0.0f);
            SpawnShowcaseCat("05_CosmicCat_GhostWave_Compare", "GhostWave", new Vector3( 4.6f, 0.01f, 1.4f), 180f, 1.0f, CosmicCatPixelMotion.MotionType.IdleSquashBreath,   CosmicCatExpression.InvertedV, false, 0.8f);

            // Row 1 (z = -1.6): Giant Strawberry Red Boss Cosmic Cat (1.65x = ~1.06m!) + Static 3-Mouth Close Reference Trio!
            SpawnShowcaseCat("06_CosmicCat_Red_Boss",          "Red",       new Vector3(-2.2f, 0.01f, -1.6f), 180f, 1.65f, CosmicCatPixelMotion.MotionType.GiantFoeLunge,     CosmicCatExpression.InvertedV, false, 0.0f);
            SpawnShowcaseCat("07_CosmicCat_Ref_MouthV",        "Green",     new Vector3( 0.4f, 0.01f, -1.6f), 180f, 1.0f,  CosmicCatPixelMotion.MotionType.IdleSquashBreath,  CosmicCatExpression.InvertedV, false, 0.0f);
            SpawnShowcaseCat("08_CosmicCat_Ref_MouthFlat",     "Green",     new Vector3( 1.8f, 0.01f, -1.6f), 180f, 1.0f,  CosmicCatPixelMotion.MotionType.IdleSquashBreath,  CosmicCatExpression.FlatDash,  false, 0.0f);
            SpawnShowcaseCat("09_CosmicCat_Ref_MouthW",        "Green",     new Vector3( 3.2f, 0.01f, -1.6f), 180f, 1.0f,  CosmicCatPixelMotion.MotionType.IdleSquashBreath,  CosmicCatExpression.CatSmileW, false, 0.0f);

            // Chlorophyll (叶绿素 · 绿色忧郁肥鸡) Showcase Rows (Row 2 & Row 3 in Zone 2)
            var chloroOutline00Mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}Art/Palettes/M_Chlorophyll_Standard_Outline00.mat");
            void SpawnShowcaseChlorophyll(
                string slotName, string variant, Vector3 localPos, float yaw, float scaleMul,
                ChlorophyllPixelMotion.MotionType motionType, ChlorophyllExpression expr,
                bool gloomFx = false, bool autoBlink = true, float phase = 0f, Material bodyOverrideMat = null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/Companions/PF_Mascot_Chlorophyll_{variant}.prefab");
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zoneFans.transform);
                inst.name = slotName;
                inst.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale = Vector3.one * scaleMul;

                var bounce = inst.GetComponent<Chu2uDungeon.Presentation.ProceduralBounceMotion>();
                if (bounce != null) bounce.enabled = false;

                var cm = inst.GetComponent<ChlorophyllPixelMotion>();
                if (cm != null)
                {
                    cm.motion = motionType;
                    cm.defaultExpression = expr;
                    cm.enableGloomFx = gloomFx;
                    cm.autoBlink = autoBlink;
                    cm.baseYaw = 0f;
                    cm.phaseOffset = phase;
                }

                if (bodyOverrideMat != null)
                {
                    foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.gameObject.name == "ContactShadow") continue;
                        if (cm != null && (mr == cm.facePlateRenderer || mr == cm.emotionFxRenderer)) continue;
                        var slots = new Material[mr.sharedMaterials.Length];
                        for (int s = 0; s < slots.Length; s++) slots[s] = bodyOverrideMat;
                        mr.sharedMaterials = slots;
                    }
                }
            }

            // Row 2 (z = -4.6): Core Variants (Standard / EmoDark+EmoHair / GoldenSprout / 16-Dir Turntable / Back View / Outline 0.00 Compare)
            SpawnShowcaseChlorophyll("10_Chlorophyll_Standard_GloomSigh", "Standard",     new Vector3(-4.4f, 0.01f, -4.6f), 180f, 1.0f, ChlorophyllPixelMotion.MotionType.GloomSigh,        ChlorophyllExpression.GloomyShy,  true,  true,  0.0f);
            SpawnShowcaseChlorophyll("11_Chlorophyll_EmoDark_Sigh",       "EmoDark",      new Vector3(-2.6f, 0.01f, -4.6f), 180f, 1.0f, ChlorophyllPixelMotion.MotionType.GloomSigh,        ChlorophyllExpression.EmoDeadpan, true,  true,  0.35f);
            SpawnShowcaseChlorophyll("12_Chlorophyll_Golden_Waddle",      "GoldenSprout", new Vector3(-0.8f, 0.01f, -4.6f), 180f, 1.0f, ChlorophyllPixelMotion.MotionType.PatrolWaddle,     ChlorophyllExpression.Happy,      false, true,  0.6f);
            SpawnShowcaseChlorophyll("13_Chlorophyll_Standard_Turn16D",   "Standard",     new Vector3( 1.0f, 0.01f, -4.6f), 180f, 1.0f, ChlorophyllPixelMotion.MotionType.TurntableSpin,    ChlorophyllExpression.GloomyShy,  false, true,  0.2f);
            SpawnShowcaseChlorophyll("14_Chlorophyll_Standard_Back",      "Standard",     new Vector3( 2.8f, 0.01f, -4.6f),   0f, 1.0f, ChlorophyllPixelMotion.MotionType.IdleSquashBreath, ChlorophyllExpression.GloomyShy,  false, true,  0.0f);
            SpawnShowcaseChlorophyll("15_Chlorophyll_Outline00_Compare",  "Standard",     new Vector3( 4.6f, 0.01f, -4.6f), 180f, 1.0f, ChlorophyllPixelMotion.MotionType.IdleSquashBreath, ChlorophyllExpression.GloomyShy,  false, true,  0.5f, chloroOutline00Mat);

            // Row 3 (z = -7.6): Giant 1.60x MossBoss + Expression Reference Quartet (GloomyShy / Neutral / Hurt / Happy)
            SpawnShowcaseChlorophyll("16_Chlorophyll_MossBoss_160x",      "MossBoss",     new Vector3(-3.4f, 0.01f, -7.6f), 180f, 1.60f, ChlorophyllPixelMotion.MotionType.GiantBossStomp,  ChlorophyllExpression.Battle,     false, true,  0.0f);
            SpawnShowcaseChlorophyll("17_Chlorophyll_Ref_GloomyShy",      "Standard",     new Vector3(-0.8f, 0.01f, -7.6f), 180f, 1.0f,  ChlorophyllPixelMotion.MotionType.IdleSquashBreath, ChlorophyllExpression.GloomyShy,  false, true,  0.0f);
            SpawnShowcaseChlorophyll("18_Chlorophyll_Ref_Neutral",        "Standard",     new Vector3( 0.8f, 0.01f, -7.6f), 180f, 1.0f,  ChlorophyllPixelMotion.MotionType.IdleSquashBreath, ChlorophyllExpression.Neutral,    false, true,  0.25f);
            SpawnShowcaseChlorophyll("19_Chlorophyll_Ref_Hurt",           "Standard",     new Vector3( 2.4f, 0.01f, -7.6f), 180f, 1.0f,  ChlorophyllPixelMotion.MotionType.IdleSquashBreath, ChlorophyllExpression.Hurt,       false, false, 0.0f);
            SpawnShowcaseChlorophyll("20_Chlorophyll_Ref_Happy",          "Standard",     new Vector3( 4.0f, 0.01f, -7.6f), 180f, 1.0f,  ChlorophyllPixelMotion.MotionType.IdleSquashBreath, ChlorophyllExpression.Happy,      false, false, 0.0f);

            // PinkAxolotl (小粉螈 · 枝堇标志性粉丝/软萌美西螈) Showcase Rows (Row 4 & Row 5 in Zone 2)
            var axoOutline00Mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}Art/Palettes/M_PinkAxolotl_SakuraPink_Outline00.mat");
            void SpawnShowcasePinkAxolotl(
                string slotName, string prefabStem, Vector3 localPos, float yaw, float scaleMul,
                PinkAxolotlPixelMotion.MotionType motionType, PinkAxolotlExpression expr,
                bool emotionFx = false, bool autoBlink = true, float phase = 0f, Material bodyOverrideMat = null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/Companions/PF_Mascot_PinkAxolotl_{prefabStem}.prefab");
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zoneFans.transform);
                inst.name = slotName;
                inst.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale = Vector3.one * scaleMul;

                var bounce = inst.GetComponent<Chu2uDungeon.Presentation.ProceduralBounceMotion>();
                if (bounce != null) bounce.enabled = false;

                var pm = inst.GetComponent<PinkAxolotlPixelMotion>();
                if (pm != null)
                {
                    pm.motion = motionType;
                    pm.defaultExpression = expr;
                    pm.enableEmotionFx = emotionFx;
                    pm.autoBlink = autoBlink;
                    pm.baseYaw = 0f;
                    pm.phaseOffset = phase;
                }

                if (bodyOverrideMat != null)
                {
                    foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.gameObject.name == "ContactShadow") continue;
                        if (pm != null && (mr == pm.facePlateRenderer || mr == pm.emotionFxRenderer)) continue;
                        var slots = new Material[mr.sharedMaterials.Length];
                        for (int s = 0; s < slots.Length; s++) slots[s] = bodyOverrideMat;
                        mr.sharedMaterials = slots;
                    }
                }
            }

            // Row 4 (z = -10.8): PinkAxolotl Adult Variants (Sakura Wave + Hearts/Petals / Lavender Waddle / InkNight Battle / 16D Turntable / Back / Outline 0.00 Compare)
            SpawnShowcasePinkAxolotl("21_PinkAxolotl_Adult_Sakura_Wave",      "Adult_SakuraPink",   new Vector3(-4.5f, 0.01f, -10.8f), 180f, 1.0f, PinkAxolotlPixelMotion.MotionType.HappyWaveAndWag,  PinkAxolotlExpression.Idle,   true,  true,  0.0f);
            SpawnShowcasePinkAxolotl("22_PinkAxolotl_Adult_Lavender_Waddle",  "Adult_LavenderCave", new Vector3(-2.7f, 0.01f, -10.8f), 180f, 1.0f, PinkAxolotlPixelMotion.MotionType.PatrolWaddle,     PinkAxolotlExpression.Happy,  false, true,  0.35f);
            SpawnShowcasePinkAxolotl("23_PinkAxolotl_Adult_InkNight_Battle",  "Adult_InkNight",     new Vector3(-0.9f, 0.01f, -10.8f), 180f, 1.0f, PinkAxolotlPixelMotion.MotionType.IdleSquashBreath, PinkAxolotlExpression.Battle, false, true,  0.5f);
            SpawnShowcasePinkAxolotl("24_PinkAxolotl_Adult_Sakura_Turn16D",   "Adult_SakuraPink",   new Vector3( 0.9f, 0.01f, -10.8f), 180f, 1.0f, PinkAxolotlPixelMotion.MotionType.TurntableSpin,    PinkAxolotlExpression.Idle,   false, true,  0.2f);
            SpawnShowcasePinkAxolotl("25_PinkAxolotl_Adult_Sakura_Back",      "Adult_SakuraPink",   new Vector3( 2.7f, 0.01f, -10.8f),   0f, 1.0f, PinkAxolotlPixelMotion.MotionType.IdleSquashBreath, PinkAxolotlExpression.Idle,   false, true,  0.0f);
            SpawnShowcasePinkAxolotl("26_PinkAxolotl_Adult_Outline00_Cmp",    "Adult_SakuraPink",   new Vector3( 4.5f, 0.01f, -10.8f), 180f, 1.0f, PinkAxolotlPixelMotion.MotionType.IdleSquashBreath, PinkAxolotlExpression.Idle,   false, true,  0.4f, axoOutline00Mat);

            // Row 5 (z = -13.8): 1.60x CherryBoss + Live 12 FPS Hatching Egg + Baby Prone Sleep Zzz / Turntable + Iconic BigGrin & Shy Showcase!
            SpawnShowcasePinkAxolotl("27_PinkAxolotl_CherryBoss_160x",        "Adult_CherryBoss",   new Vector3(-4.2f, 0.01f, -13.8f), 180f, 1.60f, PinkAxolotlPixelMotion.MotionType.GiantBossBounce,  PinkAxolotlExpression.Battle,  false, true,  0.0f);
            SpawnShowcasePinkAxolotl("28_PinkAxolotl_HatchEgg_Live",          "HatchEgg_SakuraPink",new Vector3(-1.8f, 0.01f, -13.8f), 180f, 1.0f,  PinkAxolotlPixelMotion.MotionType.HatchingEgg,      PinkAxolotlExpression.Happy,   true,  false, 0.0f);
            SpawnShowcasePinkAxolotl("29_PinkAxolotl_Baby_Sakura_SleepZzz",   "Baby_SakuraPink",    new Vector3( 0.0f, 0.01f, -13.8f), 180f, 1.0f,  PinkAxolotlPixelMotion.MotionType.SleepySnooze,     PinkAxolotlExpression.Sleepy,  true,  false, 0.0f);
            SpawnShowcasePinkAxolotl("30_PinkAxolotl_Baby_Sakura_Turn16D",    "Baby_SakuraPink",    new Vector3( 1.8f, 0.01f, -13.8f), 180f, 1.0f,  PinkAxolotlPixelMotion.MotionType.TurntableSpin,    PinkAxolotlExpression.Idle,    false, true,  0.25f);
            SpawnShowcasePinkAxolotl("31_PinkAxolotl_Adult_Ref_BigGrin",      "Adult_SakuraPink",   new Vector3( 3.4f, 0.01f, -13.8f), 180f, 1.0f,  PinkAxolotlPixelMotion.MotionType.IdleSquashBreath, PinkAxolotlExpression.BigGrin, false, false, 0.0f);
            SpawnShowcasePinkAxolotl("32_PinkAxolotl_Adult_Ref_Shy",          "Adult_SakuraPink",   new Vector3( 4.8f, 0.01f, -13.8f), 180f, 1.0f,  PinkAxolotlPixelMotion.MotionType.IdleSquashBreath, PinkAxolotlExpression.Shy,     false, false, 0.0f);

            // Lvdong (绿冻 · 灰泽满标志性翡翠果冻兔子 + 头顶奶油樱桃小蛋糕) Showcase Rows (Row 6 & Row 7 in Zone 2)
            var lvdongOutline00Mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}Art/Palettes/M_Lvdong_EmeraldMint_Outline00.mat");
            void SpawnShowcaseLvdong(
                string slotName, string variant, Vector3 localPos, float yaw, float scaleMul,
                LvdongPixelMotion.MotionType motionType, LvdongExpression expr,
                bool emotionFx = false, bool autoBlink = true, float phase = 0f, Material jellyOverrideMat = null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/Companions/PF_Mascot_Lvdong_{variant}.prefab");
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zoneFans.transform);
                inst.name = slotName;
                inst.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale = Vector3.one * scaleMul;

                var bounce = inst.GetComponent<Chu2uDungeon.Presentation.ProceduralBounceMotion>();
                if (bounce != null) bounce.enabled = false;

                var lm = inst.GetComponent<LvdongPixelMotion>();
                if (lm != null)
                {
                    lm.motion = motionType;
                    lm.defaultExpression = expr;
                    lm.enableEmotionFx = emotionFx;
                    lm.autoBlink = autoBlink;
                    lm.baseYaw = 0f;
                    lm.phaseOffset = phase;
                }

                if (jellyOverrideMat != null)
                {
                    foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        string n = mr.gameObject.name;
                        if (n == "ContactShadow" || n == "Part_CrownCake" || n == "Part_FacePlate" || n == "Part_EmotionFX") continue;
                        if (lm != null && (mr == lm.facePlateRenderer || mr == lm.emotionFxRenderer)) continue;
                        if (lm != null && lm.crownCakePivot != null && mr.transform.IsChildOf(lm.crownCakePivot)) continue;
                        var slots = new Material[mr.sharedMaterials.Length];
                        for (int s = 0; s < slots.Length; s++) slots[s] = jellyOverrideMat;
                        mr.sharedMaterials = slots;
                    }
                }
            }

            // Row 6 (z = -16.8): Core Lvdong Showcase (JellyJiggle + FX / PatrolBounce / YuzuSoda Victory / 16D Turntable / Back View / Outline 0.00 Compare)
            SpawnShowcaseLvdong("33_Lvdong_Emerald_JellyJiggle",  "EmeraldMint",     new Vector3(-4.5f, 0.01f, -16.8f), 180f, 1.0f, LvdongPixelMotion.MotionType.JellyJiggle,      LvdongExpression.Idle,      true,  true,  0.0f);
            SpawnShowcaseLvdong("34_Lvdong_Emerald_Bounce",       "EmeraldMint",     new Vector3(-2.7f, 0.01f, -16.8f), 180f, 1.0f, LvdongPixelMotion.MotionType.PatrolBounce,     LvdongExpression.Happy,     false, true,  0.3f);
            SpawnShowcaseLvdong("35_Lvdong_YuzuSoda_Victory",     "YuzuSoda",        new Vector3(-0.9f, 0.01f, -16.8f), 180f, 1.0f, LvdongPixelMotion.MotionType.VictoryCheer,     LvdongExpression.Happy,     true,  true,  0.5f);
            SpawnShowcaseLvdong("36_Lvdong_Emerald_Turn16D",      "EmeraldMint",     new Vector3( 0.9f, 0.01f, -16.8f), 180f, 1.0f, LvdongPixelMotion.MotionType.TurntableSpin,    LvdongExpression.Idle,      false, true,  0.2f);
            SpawnShowcaseLvdong("37_Lvdong_Emerald_Back",         "EmeraldMint",     new Vector3( 2.7f, 0.01f, -16.8f),   0f, 1.0f, LvdongPixelMotion.MotionType.IdleSquashBreath, LvdongExpression.Idle,      false, true,  0.0f);
            SpawnShowcaseLvdong("38_Lvdong_Outline00_Cmp",        "EmeraldMint",     new Vector3( 4.5f, 0.01f, -16.8f), 180f, 1.0f, LvdongPixelMotion.MotionType.IdleSquashBreath, LvdongExpression.Idle,      false, true,  0.4f, lvdongOutline00Mat);

            // Row 7 (z = -19.8): 1.60x BerryGelatoBoss AttackLunge + Comedic HitSquashFlat (lvdong_05!) + Expression Reference Quartet!
            SpawnShowcaseLvdong("39_Lvdong_BerryBoss_160x",       "BerryGelatoBoss", new Vector3(-4.2f, 0.01f, -19.8f), 180f, 1.60f, LvdongPixelMotion.MotionType.AttackLunge,      LvdongExpression.Battle,    false, true,  0.0f);
            SpawnShowcaseLvdong("40_Lvdong_HitSquashFlat",        "EmeraldMint",     new Vector3(-1.8f, 0.01f, -19.8f), 180f, 1.0f,  LvdongPixelMotion.MotionType.HitSquashFlat,    LvdongExpression.Hurt,      false, false, 0.0f);
            SpawnShowcaseLvdong("41_Lvdong_Ref_Idle",             "EmeraldMint",     new Vector3( 0.0f, 0.01f, -19.8f), 180f, 1.0f,  LvdongPixelMotion.MotionType.IdleSquashBreath, LvdongExpression.Idle,      false, false, 0.0f);
            SpawnShowcaseLvdong("42_Lvdong_Ref_Happy",            "EmeraldMint",     new Vector3( 1.6f, 0.01f, -19.8f), 180f, 1.0f,  LvdongPixelMotion.MotionType.IdleSquashBreath, LvdongExpression.Happy,     false, false, 0.0f);
            SpawnShowcaseLvdong("43_Lvdong_Ref_Surprised",        "EmeraldMint",     new Vector3( 3.2f, 0.01f, -19.8f), 180f, 1.0f,  LvdongPixelMotion.MotionType.IdleSquashBreath, LvdongExpression.Surprised, false, false, 0.0f);
            SpawnShowcaseLvdong("44_Lvdong_Ref_Excited",          "EmeraldMint",     new Vector3( 4.8f, 0.01f, -19.8f), 180f, 1.0f,  LvdongPixelMotion.MotionType.IdleSquashBreath, LvdongExpression.Excited,   false, false, 0.0f);

            // Manqu (满区 · 灰泽满标志性奶油分节蛆 · 小号迷你 / 大号叠叠 / 巨满区 Boss) Showcase Rows (Row 8 & Row 9 in Zone 2)
            var manquOutline00Mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}Art/Palettes/M_Manqu_Standard_Outline00.mat");
            void SpawnShowcaseManqu(
                string slotName, string prefabStem, Vector3 localPos, float yaw, float scaleMul,
                ManquPixelMotion.MotionType motionType, ManquExpression expr,
                bool emotionFx = false, bool autoBlink = true, float phase = 0f, Material bodyOverrideMat = null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/Companions/PF_Mascot_Manqu_{prefabStem}.prefab");
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zoneFans.transform);
                inst.name = slotName;
                inst.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale = Vector3.one * scaleMul;

                var bounce = inst.GetComponent<Chu2uDungeon.Presentation.ProceduralBounceMotion>();
                if (bounce != null) bounce.enabled = false;

                var mm = inst.GetComponent<ManquPixelMotion>();
                if (mm != null)
                {
                    mm.motion = motionType;
                    mm.defaultExpression = expr;
                    mm.enableEmotionFx = emotionFx;
                    mm.autoBlink = autoBlink;
                    mm.baseYaw = 0f;
                    mm.phaseOffset = phase;
                }

                if (bodyOverrideMat != null)
                {
                    foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.gameObject.name == "ContactShadow") continue;
                        if (mm != null && (mr == mm.facePlateRenderer || mr == mm.emotionFxRenderer)) continue;
                        var slots = new Material[mr.sharedMaterials.Length];
                        for (int s = 0; s < slots.Length; s++) slots[s] = bodyOverrideMat;
                        mr.sharedMaterials = slots;
                    }
                }
            }

            // Row 8 (z = -22.8): Size Contrast Trio (Small / Large / Giant Boss side-by-side!) + MintCream Crawl + 16D Turntable + Back View
            SpawnShowcaseManqu("45_Manqu_Small_Standard_Happy",   "Small_Standard",   new Vector3(-4.5f, 0.01f, -22.8f), 180f, 1.0f, ManquPixelMotion.MotionType.HappyHopAndWiggle, ManquExpression.Idle,   true,  true,  0.0f);
            SpawnShowcaseManqu("46_Manqu_Large_Standard_Sway",    "Large_Standard",   new Vector3(-2.7f, 0.01f, -22.8f), 180f, 1.0f, ManquPixelMotion.MotionType.IdleWiggleBreath,  ManquExpression.Idle,   false, true,  0.25f);
            SpawnShowcaseManqu("47_Manqu_Giant_CherryBoss_Slam",  "Giant_CherryBoss", new Vector3(-0.7f, 0.01f, -22.8f), 180f, 1.0f, ManquPixelMotion.MotionType.HeadbuttSlam,      ManquExpression.Smug,   false, true,  0.0f);
            SpawnShowcaseManqu("48_Manqu_Small_MintCream_Crawl",  "Small_MintCream",  new Vector3( 1.3f, 0.01f, -22.8f), 180f, 1.0f, ManquPixelMotion.MotionType.PatrolCrawl,       ManquExpression.Idle,   false, true,  0.4f);
            SpawnShowcaseManqu("49_Manqu_Large_Standard_Turn16D", "Large_Standard",   new Vector3( 3.1f, 0.01f, -22.8f), 180f, 1.0f, ManquPixelMotion.MotionType.TurntableSpin,     ManquExpression.Idle,   false, true,  0.2f);
            SpawnShowcaseManqu("50_Manqu_Small_Standard_Back",    "Small_Standard",   new Vector3( 4.8f, 0.01f, -22.8f),   0f, 1.0f, ManquPixelMotion.MotionType.IdleWiggleBreath,  ManquExpression.Idle,   false, true,  0.0f);

            // Row 9 (z = -25.8): CrySquashBounce (manqu_08!) + ShadowInk Enemy + Expression Reference Quartet + Outline 0.00 Compare
            SpawnShowcaseManqu("51_Manqu_Large_CrySquash_Live",   "Large_Standard",   new Vector3(-4.5f, 0.01f, -25.8f), 180f, 1.0f, ManquPixelMotion.MotionType.CrySquashBounce,   ManquExpression.Cry,    true,  false, 0.0f);
            SpawnShowcaseManqu("52_Manqu_Small_ShadowInk_Smug",   "Small_ShadowInk",  new Vector3(-2.7f, 0.01f, -25.8f), 180f, 1.0f, ManquPixelMotion.MotionType.HeadbuttSlam,      ManquExpression.Smug,   false, true,  0.3f);
            SpawnShowcaseManqu("53_Manqu_Small_Ref_IdleClosed",   "Small_Standard",   new Vector3(-0.9f, 0.01f, -25.8f), 180f, 1.0f, ManquPixelMotion.MotionType.IdleWiggleBreath,  ManquExpression.Idle,   false, false, 0.0f);
            SpawnShowcaseManqu("54_Manqu_Small_Ref_HappyD",       "Small_Standard",   new Vector3( 0.9f, 0.01f, -25.8f), 180f, 1.0f, ManquPixelMotion.MotionType.IdleWiggleBreath,  ManquExpression.HappyD, false, false, 0.0f);
            SpawnShowcaseManqu("55_Manqu_Large_Ref_Cry",          "Large_Standard",   new Vector3( 2.7f, 0.01f, -25.8f), 180f, 1.0f, ManquPixelMotion.MotionType.IdleWiggleBreath,  ManquExpression.Cry,    true,  false, 0.0f);
            SpawnShowcaseManqu("56_Manqu_Small_Outline00_Cmp",    "Small_Standard",   new Vector3( 4.5f, 0.01f, -25.8f), 180f, 1.0f, ManquPixelMotion.MotionType.IdleWiggleBreath,  ManquExpression.HappyXD,false, false, 0.0f, manquOutline00Mat);

            // Xiaobotu (小博兔 · 弥月标志性迷你站立小白兔 · 默认博士帽 + 魔女帽变体并排展示!) Showcase Rows (Row 10 & Row 11 in Zone 2)
            var xiaobotuOutline00Mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}Art/Palettes/M_Xiaobotu_Standard_Outline00.mat");
            void SpawnShowcaseXiaobotu(
                string slotName, string prefabName, Vector3 localPos, float yaw, float scaleMul,
                XiaobotuPixelMotion.MotionType motionType, XiaobotuExpression expr,
                bool emotionFx = false, bool autoBlink = true, float phase = 0f, Material bodyOverrideMat = null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/Companions/{prefabName}.prefab");
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zoneFans.transform);
                inst.name = slotName;
                inst.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale = Vector3.one * scaleMul;

                var bounce = inst.GetComponent<Chu2uDungeon.Presentation.ProceduralBounceMotion>();
                if (bounce != null) bounce.enabled = false;

                var xm = inst.GetComponent<XiaobotuPixelMotion>();
                if (xm != null)
                {
                    xm.motion = motionType;
                    xm.defaultExpression = expr;
                    xm.enableEmotionFx = emotionFx;
                    xm.autoBlink = autoBlink;
                    xm.baseYaw = 0f;
                    xm.phaseOffset = phase;
                }

                if (bodyOverrideMat != null)
                {
                    foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.gameObject.name == "ContactShadow") continue;
                        if (xm != null && (mr == xm.facePlateRenderer || mr == xm.emotionFxRenderer)) continue;
                        var slots = new Material[mr.sharedMaterials.Length];
                        for (int s = 0; s < slots.Length; s++) slots[s] = bodyOverrideMat;
                        mr.sharedMaterials = slots;
                    }
                }
            }

            // Row 10 (z = -28.8): Xiaobotu (DocCap) & Xiaobotu_Witch Side-by-Side Core Showcase + PatrolHop / VictoryCheer / 16D Turntable / Dual Backs!
            SpawnShowcaseXiaobotu("57_Xiaobotu_DocCap_Idle",    "PF_Mascot_Xiaobotu",       new Vector3(-4.5f, 0.01f, -28.8f), 180f, 1.0f, XiaobotuPixelMotion.MotionType.IdleSquashBreath, XiaobotuExpression.Idle,   false, true,  0.0f);
            SpawnShowcaseXiaobotu("58_Xiaobotu_Witch_Idle",     "PF_Mascot_Xiaobotu_Witch", new Vector3(-3.0f, 0.01f, -28.8f), 180f, 1.0f, XiaobotuPixelMotion.MotionType.IdleSquashBreath, XiaobotuExpression.Idle,   false, true,  0.25f);
            SpawnShowcaseXiaobotu("59_Xiaobotu_DocCap_Hop",     "PF_Mascot_Xiaobotu",       new Vector3(-1.2f, 0.01f, -28.8f), 180f, 1.0f, XiaobotuPixelMotion.MotionType.PatrolHop,        XiaobotuExpression.Idle,   false, true,  0.4f);
            SpawnShowcaseXiaobotu("60_Xiaobotu_Witch_Victory",  "PF_Mascot_Xiaobotu_Witch", new Vector3( 0.6f, 0.01f, -28.8f), 180f, 1.0f, XiaobotuPixelMotion.MotionType.VictoryCheer,     XiaobotuExpression.Happy,  true,  false, 0.1f);
            SpawnShowcaseXiaobotu("61_Xiaobotu_Witch_Turn16D",  "PF_Mascot_Xiaobotu_Witch", new Vector3( 2.3f, 0.01f, -28.8f), 180f, 1.0f, XiaobotuPixelMotion.MotionType.TurntableSpin,    XiaobotuExpression.Idle,   false, true,  0.2f);
            SpawnShowcaseXiaobotu("62_Xiaobotu_DocCap_Back",    "PF_Mascot_Xiaobotu",       new Vector3( 3.7f, 0.01f, -28.8f),   0f, 1.0f, XiaobotuPixelMotion.MotionType.IdleSquashBreath, XiaobotuExpression.Idle,   false, true,  0.0f);
            SpawnShowcaseXiaobotu("63_Xiaobotu_Witch_Back",     "PF_Mascot_Xiaobotu_Witch", new Vector3( 5.0f, 0.01f, -28.8f),   0f, 1.0f, XiaobotuPixelMotion.MotionType.IdleSquashBreath, XiaobotuExpression.Idle,   false, true,  0.0f);

            // Row 11 (z = -31.8): 1.60x StarlightBoss + AttackHeadbutt + HitSquashBounce + Expression Quartet (Happy / Surprised / Pout / Dizzy + Outline 0.00 Compare)
            SpawnShowcaseXiaobotu("64_Xiaobotu_Witch_Boss160x", "PF_Mascot_Xiaobotu_Witch_StarlightBoss", new Vector3(-4.4f, 0.01f, -31.8f), 180f, 1.60f, XiaobotuPixelMotion.MotionType.AttackHeadbutt,  XiaobotuExpression.Battle,    false, true,  0.0f);
            SpawnShowcaseXiaobotu("65_Xiaobotu_DocCap_Headbutt","PF_Mascot_Xiaobotu",                     new Vector3(-2.4f, 0.01f, -31.8f), 180f, 1.0f,  XiaobotuPixelMotion.MotionType.AttackHeadbutt,  XiaobotuExpression.Battle,    false, true,  0.3f);
            SpawnShowcaseXiaobotu("66_Xiaobotu_Witch_HitSquash","PF_Mascot_Xiaobotu_Witch",               new Vector3(-0.8f, 0.01f, -31.8f), 180f, 1.0f,  XiaobotuPixelMotion.MotionType.HitSquashBounce, XiaobotuExpression.Dizzy,     true,  false, 0.0f);
            SpawnShowcaseXiaobotu("67_Xiaobotu_Ref_Happy",      "PF_Mascot_Xiaobotu",                     new Vector3( 0.8f, 0.01f, -31.8f), 180f, 1.0f,  XiaobotuPixelMotion.MotionType.IdleSquashBreath,XiaobotuExpression.Happy,     false, false, 0.0f);
            SpawnShowcaseXiaobotu("68_Xiaobotu_Ref_Surprised",  "PF_Mascot_Xiaobotu_Witch",               new Vector3( 2.0f, 0.01f, -31.8f), 180f, 1.0f,  XiaobotuPixelMotion.MotionType.IdleSquashBreath,XiaobotuExpression.Surprised, false, false, 0.0f);
            SpawnShowcaseXiaobotu("69_Xiaobotu_Ref_Pout",       "PF_Mascot_Xiaobotu",                     new Vector3( 3.2f, 0.01f, -31.8f), 180f, 1.0f,  XiaobotuPixelMotion.MotionType.IdleSquashBreath,XiaobotuExpression.Pout,      false, false, 0.0f);
            SpawnShowcaseXiaobotu("70_Xiaobotu_Ref_Dizzy_00",   "PF_Mascot_Xiaobotu_Witch",               new Vector3( 4.6f, 0.01f, -31.8f), 180f, 1.0f,  XiaobotuPixelMotion.MotionType.IdleSquashBreath,XiaobotuExpression.Dizzy,     true,  false, 0.0f, xiaobotuOutline00Mat);

            // Huluobo (胡萝卜 · 27期莉蔻 Liko 标志性蹲坐黑橙小兔 · 标准蹲坐 + 橙色大耳机彩蛋 + 双荧光棒打Call!) Showcase Rows (Row 12 & Row 13 in Zone 2)
            var huluoboOutline00Mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}Art/Palettes/M_Huluobo_Standard_Outline00.mat");
            void SpawnShowcaseHuluobo(
                string slotName, string prefabName, Vector3 localPos, float yaw, float scaleMul,
                HuluoboPixelMotion.MotionType motionType, HuluoboExpression expr,
                bool emotionFx = false, bool autoBlink = true, float phase = 0f, Material bodyOverrideMat = null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/Companions/{prefabName}.prefab");
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zoneFans.transform);
                inst.name = slotName;
                inst.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale = Vector3.one * scaleMul;

                var bounce = inst.GetComponent<Chu2uDungeon.Presentation.ProceduralBounceMotion>();
                if (bounce != null) bounce.enabled = false;

                var hm = inst.GetComponent<HuluoboPixelMotion>();
                if (hm != null)
                {
                    hm.motion = motionType;
                    hm.defaultExpression = expr;
                    hm.enableEmotionFx = emotionFx;
                    hm.autoBlink = autoBlink;
                    hm.baseYaw = 0f;
                    hm.phaseOffset = phase;
                }

                if (bodyOverrideMat != null)
                {
                    foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.gameObject.name == "ContactShadow") continue;
                        if (hm != null && (mr == hm.facePlateRenderer || mr == hm.emotionFxRenderer)) continue;
                        var slots = new Material[mr.sharedMaterials.Length];
                        for (int s = 0; s < slots.Length; s++) slots[s] = bodyOverrideMat;
                        mr.sharedMaterials = slots;
                    }
                }
            }

            // Row 12 (z = -34.8): Standard Idle + Headphones Groove + CheerGlowsticks + PatrolHop + 16D Turntable + Dual Backs!
            SpawnShowcaseHuluobo("71_Huluobo_Standard_Idle",     "PF_Mascot_Huluobo",            new Vector3(-4.5f, 0.01f, -34.8f), 180f, 1.0f, HuluoboPixelMotion.MotionType.IdleSquashBreath, HuluoboExpression.Idle,      false, true,  0.0f);
            SpawnShowcaseHuluobo("72_Huluobo_Headphones_Groove", "PF_Mascot_Huluobo_Headphones", new Vector3(-3.0f, 0.01f, -34.8f), 180f, 1.0f, HuluoboPixelMotion.MotionType.HeadphonesGroove, HuluoboExpression.CozySmile, true,  false, 0.2f);
            SpawnShowcaseHuluobo("73_Huluobo_CheerGlowsticks",   "PF_Mascot_Huluobo",            new Vector3(-1.3f, 0.01f, -34.8f), 180f, 1.0f, HuluoboPixelMotion.MotionType.CheerGlowsticks,  HuluoboExpression.Cheer,     true,  false, 0.1f);
            SpawnShowcaseHuluobo("74_Huluobo_PatrolHop",         "PF_Mascot_Huluobo",            new Vector3( 0.5f, 0.01f, -34.8f), 180f, 1.0f, HuluoboPixelMotion.MotionType.PatrolHop,        HuluoboExpression.Idle,      false, true,  0.35f);
            SpawnShowcaseHuluobo("75_Huluobo_Turn16D",           "PF_Mascot_Huluobo",            new Vector3( 2.2f, 0.01f, -34.8f), 180f, 1.0f, HuluoboPixelMotion.MotionType.TurntableSpin,    HuluoboExpression.Idle,      false, true,  0.15f);
            SpawnShowcaseHuluobo("76_Huluobo_Standard_Back",     "PF_Mascot_Huluobo",            new Vector3( 3.6f, 0.01f, -34.8f),   0f, 1.0f, HuluoboPixelMotion.MotionType.IdleSquashBreath, HuluoboExpression.Idle,      false, true,  0.0f);
            SpawnShowcaseHuluobo("77_Huluobo_Headphones_Back",   "PF_Mascot_Huluobo_Headphones", new Vector3( 5.0f, 0.01f, -34.8f),   0f, 1.0f, HuluoboPixelMotion.MotionType.IdleSquashBreath, HuluoboExpression.CozySmile, false, false, 0.0f);

            // Row 13 (z = -37.8): 1.60x CarrotBoss AngryHeadbutt + CryShiver (T_T) + HappyBounce (>▽<) + Expression Quartet (Cozy / Gaming / Omega / Outline 0.00 Compare)
            SpawnShowcaseHuluobo("78_Huluobo_CarrotBoss_160x",   "PF_Mascot_Huluobo_CarrotBoss", new Vector3(-4.4f, 0.01f, -37.8f), 180f, 1.60f, HuluoboPixelMotion.MotionType.AngryHeadbutt,    HuluoboExpression.Angry,     false, false, 0.0f);
            SpawnShowcaseHuluobo("79_Huluobo_CryShiver_Live",    "PF_Mascot_Huluobo",            new Vector3(-2.3f, 0.01f, -37.8f), 180f, 1.0f,  HuluoboPixelMotion.MotionType.CryShiver,        HuluoboExpression.Cry,       false, false, 0.2f);
            SpawnShowcaseHuluobo("80_Huluobo_HappyBounce_Live",  "PF_Mascot_Huluobo",            new Vector3(-0.7f, 0.01f, -37.8f), 180f, 1.0f,  HuluoboPixelMotion.MotionType.HappyBounce,      HuluoboExpression.HappyXD,   true,  false, 0.0f);
            SpawnShowcaseHuluobo("81_Huluobo_Ref_Angry",         "PF_Mascot_Huluobo",            new Vector3( 0.8f, 0.01f, -37.8f), 180f, 1.0f,  HuluoboPixelMotion.MotionType.IdleSquashBreath, HuluoboExpression.Angry,     false, false, 0.0f);
            SpawnShowcaseHuluobo("82_Huluobo_Ref_Gaming",        "PF_Mascot_Huluobo_Headphones", new Vector3( 2.1f, 0.01f, -37.8f), 180f, 1.0f,  HuluoboPixelMotion.MotionType.IdleSquashBreath, HuluoboExpression.Gaming,    false, true,  0.0f);
            SpawnShowcaseHuluobo("83_Huluobo_Ref_Omega",         "PF_Mascot_Huluobo",            new Vector3( 3.4f, 0.01f, -37.8f), 180f, 1.0f,  HuluoboPixelMotion.MotionType.IdleSquashBreath, HuluoboExpression.Omega,     false, false, 0.0f);
            SpawnShowcaseHuluobo("84_Huluobo_Outline00_Cmp",     "PF_Mascot_Huluobo",            new Vector3( 4.8f, 0.01f, -37.8f), 180f, 1.0f,  HuluoboPixelMotion.MotionType.IdleSquashBreath, HuluoboExpression.Idle,      false, false, 0.0f, huluoboOutline00Mat);

            // Yatuanzi (雅团子 · 27期克罗雅 Kloa 标志性浮空恶魔球 · 6色变体 + 1.55x GiantBoss + 12 FPS 扑扇悬空!) Showcase Rows (Row 14 & Row 15 in Zone 2)
            var yatuanziOutline00Mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}Art/Palettes/M_Yatuanzi_Black_Outline00.mat");
            void SpawnShowcaseYatuanzi(
                string slotName, string prefabName, Vector3 localPos, float yaw, float scaleMul,
                YatuanziPixelMotion.MotionType motionType, YatuanziExpression expr,
                bool emotionFx = false, bool turboFlap = false, float phase = 0f, Material bodyOverrideMat = null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/Companions/{prefabName}.prefab");
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zoneFans.transform);
                inst.name = slotName;
                inst.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale = Vector3.one * scaleMul;

                var bounce = inst.GetComponent<Chu2uDungeon.Presentation.ProceduralBounceMotion>();
                if (bounce != null) bounce.enabled = false;

                var ym = inst.GetComponent<YatuanziPixelMotion>();
                if (ym != null)
                {
                    ym.motion = motionType;
                    ym.defaultExpression = expr;
                    ym.enableEmotionFx = emotionFx;
                    ym.turboFlap = turboFlap;
                    ym.baseYaw = 0f;
                    ym.phaseOffset = phase;
                }

                if (bodyOverrideMat != null)
                {
                    foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.gameObject.name == "ContactShadow") continue;
                        if (ym != null && (mr == ym.facePlateRenderer || mr == ym.emotionFxRenderer)) continue;
                        var slots = new Material[mr.sharedMaterials.Length];
                        for (int s = 0; s < slots.Length; s++) slots[s] = bodyOverrideMat;
                        mr.sharedMaterials = slots;
                    }
                }
            }

            // Row 14 (z = -40.8): 6-Color Flock Lineup (Black / Pink / White / Mint FlyPatrol / Lavender Victory / 16D Turntable / Back View!)
            SpawnShowcaseYatuanzi("85_Yatuanzi_Black_HoverSmug",     "PF_Mascot_Yatuanzi_Black",     new Vector3(-4.5f, 0.01f, -40.8f), 180f, 1.0f, YatuanziPixelMotion.MotionType.HoverSmug,     YatuanziExpression.SmugDefault,    false, false, 0.0f);
            SpawnShowcaseYatuanzi("86_Yatuanzi_Pink_GloatSpin",      "PF_Mascot_Yatuanzi_Pink",      new Vector3(-3.0f, 0.01f, -40.8f), 180f, 1.0f, YatuanziPixelMotion.MotionType.GloatSpin,     YatuanziExpression.SmugDefault,    true,  false, 0.2f);
            SpawnShowcaseYatuanzi("87_Yatuanzi_White_FakeInnocent",  "PF_Mascot_Yatuanzi_White",     new Vector3(-1.5f, 0.01f, -40.8f), 180f, 1.0f, YatuanziPixelMotion.MotionType.HoverSmug,     YatuanziExpression.FakeInnocent,   false, false, 0.4f);
            SpawnShowcaseYatuanzi("88_Yatuanzi_Mint_FlyPatrol",      "PF_Mascot_Yatuanzi_Mint",      new Vector3( 0.2f, 0.01f, -40.8f), 180f, 1.0f, YatuanziPixelMotion.MotionType.FlyPatrol,     YatuanziExpression.SchemingSquint, false, false, 0.1f);
            SpawnShowcaseYatuanzi("89_Yatuanzi_Lavender_VictoryFlap","PF_Mascot_Yatuanzi_Lavender",  new Vector3( 1.9f, 0.01f, -40.8f), 180f, 1.0f, YatuanziPixelMotion.MotionType.VictoryFlap,   YatuanziExpression.EvilGrin,       true,  false, 0.3f);
            SpawnShowcaseYatuanzi("90_Yatuanzi_Black_Turn16D",       "PF_Mascot_Yatuanzi_Black",     new Vector3( 3.4f, 0.01f, -40.8f), 180f, 1.0f, YatuanziPixelMotion.MotionType.TurntableSpin, YatuanziExpression.SmugDefault,    false, false, 0.25f);
            SpawnShowcaseYatuanzi("91_Yatuanzi_Black_Back",          "PF_Mascot_Yatuanzi_Black",     new Vector3( 4.8f, 0.01f, -40.8f),   0f, 1.0f, YatuanziPixelMotion.MotionType.HoverSmug,     YatuanziExpression.SmugDefault,    false, false, 0.0f);

            // Row 15 (z = -43.8): 1.55x GiantBoss DiveHeadbutt + HitBounce + Lemon Gloat + Expression Reference Trio + Outline 0.00 Compare!
            SpawnShowcaseYatuanzi("92_Yatuanzi_GiantBoss_155x",      "PF_Mascot_Yatuanzi_GiantBoss", new Vector3(-4.4f, 0.01f, -43.8f), 180f, 1.55f, YatuanziPixelMotion.MotionType.DiveHeadbutt, YatuanziExpression.AngryHiss,      false, false, 0.0f);
            SpawnShowcaseYatuanzi("93_Yatuanzi_Pink_HitBounce",      "PF_Mascot_Yatuanzi_Pink",      new Vector3(-2.3f, 0.01f, -43.8f), 180f, 1.0f,  YatuanziPixelMotion.MotionType.HitBounce,    YatuanziExpression.HurtDizzy,      true,  false, 0.0f);
            SpawnShowcaseYatuanzi("94_Yatuanzi_Lemon_GloatLaugh",    "PF_Mascot_Yatuanzi_Lemon",     new Vector3(-0.7f, 0.01f, -43.8f), 180f, 1.0f,  YatuanziPixelMotion.MotionType.HoverSmug,    YatuanziExpression.GloatLaugh,     false, true,  0.15f);
            SpawnShowcaseYatuanzi("95_Yatuanzi_Ref_EvilGrin",        "PF_Mascot_Yatuanzi_Black",     new Vector3( 0.8f, 0.01f, -43.8f), 180f, 1.0f,  YatuanziPixelMotion.MotionType.HoverSmug,    YatuanziExpression.EvilGrin,       false, false, 0.0f);
            SpawnShowcaseYatuanzi("96_Yatuanzi_Ref_ShockedCaught",   "PF_Mascot_Yatuanzi_Pink",      new Vector3( 2.1f, 0.01f, -43.8f), 180f, 1.0f,  YatuanziPixelMotion.MotionType.HoverSmug,    YatuanziExpression.ShockedCaught,  false, false, 0.2f);
            SpawnShowcaseYatuanzi("97_Yatuanzi_Ref_AngryHiss",       "PF_Mascot_Yatuanzi_Black",     new Vector3( 3.4f, 0.01f, -43.8f), 180f, 1.0f,  YatuanziPixelMotion.MotionType.HoverSmug,    YatuanziExpression.AngryHiss,      false, false, 0.4f);
            SpawnShowcaseYatuanzi("98_Yatuanzi_Outline00_Cmp",       "PF_Mascot_Yatuanzi_Black",     new Vector3( 4.8f, 0.01f, -43.8f), 180f, 1.0f,  YatuanziPixelMotion.MotionType.HoverSmug,    YatuanziExpression.SmugDefault,    false, false, 0.0f, yatuanziOutline00Mat);

            // Lingjuli (澪拒离 · SP 久远澪 KuonRei 粉丝形象：棕耳蓝项圈小白猫 + 毛茸茸小白狗变种并排展示!) Showcase Rows (Row 16 & Row 17 in Zone 2)
            var lingjuliOutline00Mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}Art/Palettes/M_Lingjuli_Standard_Outline00.mat");
            void SpawnShowcaseLingjuli(
                string slotName, string prefabName, Vector3 localPos, float yaw, float scaleMul,
                LingjuliPixelMotion.MotionType motionType, LingjuliExpression expr,
                bool emotionFx = false, bool autoBlink = true, float phase = 0f, Material bodyOverrideMat = null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/Companions/{prefabName}.prefab");
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zoneFans.transform);
                inst.name = slotName;
                inst.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale = Vector3.one * scaleMul;

                var bounce = inst.GetComponent<Chu2uDungeon.Presentation.ProceduralBounceMotion>();
                if (bounce != null) bounce.enabled = false;

                var lm = inst.GetComponent<LingjuliPixelMotion>();
                if (lm != null)
                {
                    lm.motion = motionType;
                    lm.defaultExpression = expr;
                    lm.enableEmotionFx = emotionFx;
                    lm.autoBlink = autoBlink;
                    lm.baseYaw = 0f;
                    lm.phaseOffset = phase;
                }

                if (bodyOverrideMat != null)
                {
                    foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.gameObject.name == "ContactShadow") continue;
                        if (lm != null && (mr == lm.facePlateRenderer || mr == lm.emotionFxRenderer)) continue;
                        var slots = new Material[mr.sharedMaterials.Length];
                        for (int s = 0; s < slots.Length; s++) slots[s] = bodyOverrideMat;
                        mr.sharedMaterials = slots;
                    }
                }
            }

            // Row 16 (z = -46.8): Cat & Dog Side-by-Side Core Showcase + HappyNuzzle (Cyan Heart 0/1 FX) + PatrolScamper + SleepyCurl + 16D Turntable + Dual Backs!
            SpawnShowcaseLingjuli("99_Lingjuli_Cat_Idle",         "PF_Mascot_Lingjuli",     new Vector3(-4.5f, 0.01f, -46.8f), 180f, 1.0f, LingjuliPixelMotion.MotionType.IdleBreathWag,  LingjuliExpression.Idle,   false, true,  0.0f);
            SpawnShowcaseLingjuli("100_Lingjuli_Dog_Idle",        "PF_Mascot_Lingjuli_Dog", new Vector3(-3.0f, 0.01f, -46.8f), 180f, 1.0f, LingjuliPixelMotion.MotionType.IdleBreathWag,  LingjuliExpression.Idle,   false, true,  0.25f);
            SpawnShowcaseLingjuli("101_Lingjuli_Cat_HappyNuzzle", "PF_Mascot_Lingjuli",     new Vector3(-1.3f, 0.01f, -46.8f), 180f, 1.0f, LingjuliPixelMotion.MotionType.HappyNuzzle,    LingjuliExpression.Wink,   true,  false, 0.1f);
            SpawnShowcaseLingjuli("102_Lingjuli_Dog_Scamper",     "PF_Mascot_Lingjuli_Dog", new Vector3( 0.5f, 0.01f, -46.8f), 180f, 1.0f, LingjuliPixelMotion.MotionType.PatrolScamper,  LingjuliExpression.Idle,   false, true,  0.35f);
            SpawnShowcaseLingjuli("103_Lingjuli_Cat_Turn16D",     "PF_Mascot_Lingjuli",     new Vector3( 2.2f, 0.01f, -46.8f), 180f, 1.0f, LingjuliPixelMotion.MotionType.TurntableSpin,  LingjuliExpression.Wink,   false, true,  0.15f);
            SpawnShowcaseLingjuli("104_Lingjuli_Cat_Back",        "PF_Mascot_Lingjuli",     new Vector3( 3.6f, 0.01f, -46.8f),   0f, 1.0f, LingjuliPixelMotion.MotionType.IdleBreathWag,  LingjuliExpression.Idle,   false, true,  0.0f);
            SpawnShowcaseLingjuli("105_Lingjuli_Dog_Back",        "PF_Mascot_Lingjuli_Dog", new Vector3( 5.0f, 0.01f, -46.8f),   0f, 1.0f, LingjuliPixelMotion.MotionType.IdleBreathWag,  LingjuliExpression.Idle,   false, true,  0.0f);

            // Row 17 (z = -49.8): 1.60x DigitalBoss AttackPounce + HitPuffSquash + SleepyCurl + Expression Showcase (Wink / Cry / Angry / Outline 0.00 Compare)
            SpawnShowcaseLingjuli("106_Lingjuli_DigitalBoss_160x","PF_Mascot_Lingjuli_DigitalBoss", new Vector3(-4.4f, 0.01f, -49.8f), 180f, 1.60f, LingjuliPixelMotion.MotionType.AttackPounce,   LingjuliExpression.Angry,     false, false, 0.0f);
            SpawnShowcaseLingjuli("107_Lingjuli_Cat_HitSquash",   "PF_Mascot_Lingjuli",             new Vector3(-2.3f, 0.01f, -49.8f), 180f, 1.0f,  LingjuliPixelMotion.MotionType.HitPuffSquash,  LingjuliExpression.Dizzy,     true,  false, 0.1f);
            SpawnShowcaseLingjuli("108_Lingjuli_Dog_SleepyCurl",  "PF_Mascot_Lingjuli_Dog",         new Vector3(-0.7f, 0.01f, -49.8f), 180f, 1.0f,  LingjuliPixelMotion.MotionType.SleepyCurl,     LingjuliExpression.Sleepy,    true,  false, 0.0f);
            SpawnShowcaseLingjuli("109_Lingjuli_Cat_Ref_Wink",    "PF_Mascot_Lingjuli",             new Vector3( 0.8f, 0.01f, -49.8f), 180f, 1.0f,  LingjuliPixelMotion.MotionType.IdleBreathWag,  LingjuliExpression.Wink,      true,  false, 0.0f);
            SpawnShowcaseLingjuli("110_Lingjuli_Dog_Ref_Happy",   "PF_Mascot_Lingjuli_Dog",         new Vector3( 2.1f, 0.01f, -49.8f), 180f, 1.0f,  LingjuliPixelMotion.MotionType.IdleBreathWag,  LingjuliExpression.Happy,     false, false, 0.0f);
            SpawnShowcaseLingjuli("111_Lingjuli_Cat_Ref_Cry",     "PF_Mascot_Lingjuli",             new Vector3( 3.4f, 0.01f, -49.8f), 180f, 1.0f,  LingjuliPixelMotion.MotionType.IdleBreathWag,  LingjuliExpression.Cry,       false, false, 0.0f);
            SpawnShowcaseLingjuli("112_Lingjuli_Dog_Outline00",   "PF_Mascot_Lingjuli_Dog",         new Vector3( 4.8f, 0.01f, -49.8f), 180f, 1.0f,  LingjuliPixelMotion.MotionType.IdleBreathWag,  LingjuliExpression.Idle,      false, false, 0.0f, lingjuliOutline00Mat);

            // Remove legacy single Chu2u from old stage center (now cleanly hosted as Row 1 in Zone 1!)
            var oldChu2u = stage.transform.Find("PF_Unit_Chu2u");
            if (oldChu2u != null) UnityEngine.Object.DestroyImmediate(oldChu2u.gameObject);

            // =========================================================================
            // ZONE 3: ENVIRONMENTS (70, 0, 0) — Biomes + 10m Checker/Stairs Reference Platform!
            // =========================================================================
            var zoneEnv = MakeZoneRoot("Zone3_Environments", new Vector3(envZoneX, 0f, 0f));
            foreach (var envName in new[] { "10m reference platform", "0F Bedroom", "1F Office", "2A Conservatory", "2B Laboratory" })
            {
                var child = stage.transform.Find(envName);
                if (child == null) continue;
                Vector3 oldLocal = child.localPosition;
                child.SetParent(zoneEnv.transform, false);
                child.localPosition = oldLocal;
            }

            // =========================================================================
            // ZONE 4: ACTION & PHYSICS THEATER (-32, 0, 0) — 20 Clips, Dual Expressions, Sockets & Spring Track!
            // =========================================================================
            const float theaterZoneX = -32f;
            var zoneTheater = MakeZoneRoot("Zone4_ActionPhysicsTheater", new Vector3(theaterZoneX, 0f, 0f));
            AddFloorBox(zoneTheater.transform, "TheaterFloor_Unified", new Vector3(0f, -0.14f, 0f), new Vector3(14f, 0.28f, 12f), studioFloorMat);
            AddFloorBox(zoneTheater.transform, "TheaterTrack_Checker", new Vector3(0f, 0.003f, 0f), new Vector3(10f, 0.006f, 2.6f), checkerMat);

            var theaterCtrl = zoneTheater.AddComponent<PixelTheaterStageController>();
            var theaterSpecs = new (string Id, string DisplayName, TheaterCharacterCategory Category, GameObject Prefab, string ObjName, Vector3 Zone1Focus)[]
            {
                ("KomatsuMidori", "小松绿",     TheaterCharacterCategory.Streamer, komatsuPrefab, "Theater_00_KomatsuMidori", new Vector3(0.45f, 0.35f,  2.2f)),
                ("Chu2u",         "羽啾",       TheaterCharacterCategory.Streamer, chu2uPrefab,   "Theater_01_Chu2u",         new Vector3(0.45f, 0.35f, -0.4f)),
                ("Sumire",        "枝堇",       TheaterCharacterCategory.Streamer, sumirePrefab,  "Theater_02_Sumire",        new Vector3(0.45f, 0.35f, -3.0f)),
                ("Diudiu",        "丢丢不丢丢",     TheaterCharacterCategory.SpHidden, diudiuPrefab,       "Theater_03_Diudiu",       new Vector3(0.45f, 0.35f,  -5.6f)),
                ("Buxianghuola",         "不响嚯啦",       TheaterCharacterCategory.SpHidden, buxianghuolaPrefab, "Theater_04_Buxianghuola",         new Vector3(0.45f, 0.35f,  -8.2f)),
                ("Chu2uAlien",           "羽啾(外星人外套)", TheaterCharacterCategory.Streamer, chu2uAlienPrefab,   "Theater_05_Chu2uAlien",           new Vector3(0.45f, 0.35f, -10.8f)),
                ("BuxianghuolaSwimsuit", "不响嚯啦(夏日)",   TheaterCharacterCategory.SpHidden, buxSwimPrefab,      "Theater_06_BuxianghuolaSwimsuit", new Vector3(0.45f, 0.35f, -13.4f)),
                ("Hazel",                "灰泽满(海军风纪)", TheaterCharacterCategory.Streamer, hazelPrefab,        "Theater_07_Hazel",                new Vector3(0.45f, 0.35f, -16.0f)),
                ("Izayoi",               "十六萤",           TheaterCharacterCategory.Streamer, izayoiPrefab,       "Theater_08_Izayoi",               new Vector3(0.45f, 0.35f, -18.6f)),
                ("Mizuki",               "弥月",             TheaterCharacterCategory.Streamer, mizukiPrefab,       "Theater_09_Mizuki",               new Vector3(0.45f, 0.35f, -21.2f)),
                ("HazelSchool",          "灰泽满",           TheaterCharacterCategory.Streamer, hazelSchoolPrefab,  "Theater_10_HazelSchool",          new Vector3(0.45f, 0.35f, -23.8f)),
                ("Liko",                 "莉蔻",             TheaterCharacterCategory.Streamer, likoPrefab,         "Theater_11_Liko",                 new Vector3(0.45f, 0.35f, -26.4f)),
                ("Kloa",                 "克罗雅",           TheaterCharacterCategory.Streamer, kloaPrefab,         "Theater_12_Kloa",                 new Vector3(0.45f, 0.35f, -29.0f)),
                ("KuonRei",              "久远澪",           TheaterCharacterCategory.SpHidden, kuonReiPrefab,      "Theater_13_KuonRei",              new Vector3(0.45f, 0.35f, -31.6f)),
                ("XiaoRei",              "小澪",             TheaterCharacterCategory.SpHidden, xiaoReiPrefab,      "Theater_14_XiaoRei",              new Vector3(0.45f, 0.35f, -34.2f)),
                ("MizukiWitch",          "弥月(魔女服)",     TheaterCharacterCategory.Streamer, mizukiWitchPrefab,  "Theater_15_MizukiWitch",          new Vector3(0.45f, 0.35f, -36.8f)),
                ("MizukiJirai",          "弥月(地雷服)",     TheaterCharacterCategory.Streamer, mizukiJiraiPrefab,  "Theater_16_MizukiJirai",          new Vector3(0.45f, 0.35f, -39.4f)),
                ("HazelChef",            "灰泽满(厨娘服)",   TheaterCharacterCategory.Streamer, hazelChefPrefab,    "Theater_17_HazelChef",            new Vector3(0.45f, 0.35f, -42.0f)),
                ("HazelWhiteDress",      "灰泽满(白连衣裙)", TheaterCharacterCategory.Streamer, hazelWhiteDressPrefab, "Theater_18_HazelWhiteDress",   new Vector3(0.45f, 0.35f, -44.6f)),
            };
            var theaterActors = new GameObject[theaterSpecs.Length];
            var theaterEntries = new TheaterCharacterEntry[theaterSpecs.Length];
            for (int t = 0; t < theaterSpecs.Length; t++)
            {
                var spec = theaterSpecs[t];
                GameObject inst = null;
                if (spec.Prefab != null)
                {
                    inst = (GameObject)PrefabUtility.InstantiatePrefab(spec.Prefab, zoneTheater.transform);
                    inst.name = spec.ObjName;
                    inst.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(ChibiRigPose.Idle, ChibiExpression.Idle, detectWalk: false);
                    inst.SetActive(t == 1); // Default active: Chu2u (twin-tails + tail)
                }
                theaterActors[t] = inst;
                theaterEntries[t] = new TheaterCharacterEntry
                {
                    id = spec.Id,
                    displayName = spec.DisplayName,
                    category = spec.Category,
                    actor = inst,
                    zone1FocusPosition = spec.Zone1Focus,
                    hasZone1Focus = true
                };
            }
            theaterCtrl.characterEntries = theaterEntries;
            theaterCtrl.characterActors = theaterActors;
            theaterCtrl.activeCharacterIndex = 1;
            theaterCtrl.trackMode = TheaterPhysicsTrackMode.Stationary;

            // =========================================================================
            // ZONE 5: FREE SANDBOX (-76, 0, 0) — 20m x 20m Studio Plaza + Catalog + Persistence
            // =========================================================================
            const float sandboxZoneX = -76f;
            var zoneSandbox = MakeZoneRoot("Zone5_FreeSandbox", new Vector3(sandboxZoneX, 0f, 0f));
            AddFloorBox(zoneSandbox.transform, "SandboxFloor_Unified", new Vector3(0f, -0.14f, 0f), new Vector3(20f, 0.28f, 20f), studioFloorMat);
            // Hairline 20m x 20m perimeter border strips (no tall walls blocking overhead camera)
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

            var sandboxCatalog = SandboxCatalogBuilder.BuildOrUpdateCatalog();
            var showcasePresetAsset = SandboxCatalogBuilder.BuildOrUpdateShowcasePreset();
            var sandboxWorld = zoneSandbox.AddComponent<SandboxWorldController>();
            sandboxWorld.catalog = sandboxCatalog;
            sandboxWorld.gridOverlayObject = gridOverlayGo;
            sandboxWorld.gridOverlayRenderer = gridRenderer;
            sandboxWorld.builtInPresets = showcasePresetAsset != null ? new[] { showcasePresetAsset } : Array.Empty<TextAsset>();
            var sandboxInteraction = zoneSandbox.AddComponent<SandboxInteractionController>();
            sandboxInteraction.worldController = sandboxWorld;

            // =========================================================================
            // Wire HUD & Camera Director to the 5 Clean Zones!
            // =========================================================================
            var hud = stage.GetComponentInChildren<PixelStabilityLabHud>(true);
            var director = stage.GetComponentInChildren<PixelCameraDirector>(true);
            sandboxWorld.director = director;
            sandboxInteraction.director = director;

            if (hud != null)
            {
                hud.characterZoneFocus = new Vector3(0.95f, 0.25f, 0.35f);
                hud.characterCloseupFocus = new Vector3(-1.35f, 0.45f, 1.15f);
                hud.fansZoneFocus = new Vector3(fansZoneX + 0.4f, 0.25f, -3.2f);
                hud.envZoneFocus = new Vector3(envZoneX + 0.8f, 0.25f, 0.0f);
                hud.theaterZoneFocus = new Vector3(theaterZoneX, 0.35f, 0.0f);
                hud.freeSandboxFocus = new Vector3(sandboxZoneX, 0.35f, 0.0f);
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
                director.focus = new Vector3(0.95f, 0.25f, 0.35f);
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

        sealed class RawModelBundle { public GameObject model; public Material material; }
        static RawModelBundle BuildOrLoadRawTripoCharacterModel(string charName)
        {
            string rawDir = $"{Root}Art/Models/Characters/{charName}/RawBaseline";
            string objPath = $"{rawDir}/Mesh_{charName}_RawTripo.obj";
            string texPath = $"{rawDir}/Tex_{charName}_RawTripo.jpg";
            if (!File.Exists(Path.GetFullPath(objPath)) || !File.Exists(Path.GetFullPath(texPath))) return null;

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(objPath) is ModelImporter imp)
            {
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
            }
            var tex = Chu2uCoreAssetsBuilder.ImportPixelTexture(texPath, TextureWrapMode.Clamp, false);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
            if (model == null || tex == null) return null;

            string matPath = $"{Root}Art/Palettes/M_{charName}_RawTripo.mat";
            var shader = Shader.Find("Chu2u/PixelToonLit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            else { mat.shader = shader; }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowTint", new Color(0.64f, 0.68f, 0.82f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 1f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return new RawModelBundle { model = model, material = mat };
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
