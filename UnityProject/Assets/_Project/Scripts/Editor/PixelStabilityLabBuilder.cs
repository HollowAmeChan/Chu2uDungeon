using System;
using System.IO;
using System.Linq;
using Chu2uDungeon.PixelWorld;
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

        internal static void CheckShaders()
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
            Chu2uCoreAssetsBuilder.RebuildCosmicCatPrefabs();
            Chu2uCoreAssetsBuilder.RebuildKomatsuMidoriPrefab();
            Chu2uCoreAssetsBuilder.RebuildSumirePrefab();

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
            AddFloorBox(zoneChars.transform, "StudioFloor_Unified", new Vector3(0f, -0.14f, -0.4f), new Vector3(18f, 0.28f, 14f), studioFloorMat);
            // Subtle hairline lane dividers between character rows (zero bright foot boxes!)
            AddFloorBox(zoneChars.transform, "RowDivider_0_1", new Vector3(0f, 0.002f,  0.90f), new Vector3(13.5f, 0.004f, 0.03f), dividerLineMat);
            AddFloorBox(zoneChars.transform, "RowDivider_1_2", new Vector3(0f, 0.002f, -1.70f), new Vector3(13.5f, 0.004f, 0.03f), dividerLineMat);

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
            }

            // --- Row 1 (z = -0.4): Chu2u (羽啾) ---
            var rowChu2u = new GameObject("Row01_Chu2u").transform;
            rowChu2u.SetParent(zoneChars.transform, false);
            rowChu2u.localPosition = new Vector3(0f, 0f, -0.4f);

            var chu2uPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Chu2u.prefab");
            if (chu2uPrefab != null)
            {
                void SpawnChu2u(string slotName, float x, float yaw, bool turntable = false)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(chu2uPrefab, rowChu2u);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    // Ensure crisp pixel policy snapping on Chu2u visuals!
                    var vis = inst.transform.Find("Visuals") ?? inst.transform;
                    var policy = vis.GetComponent<PixelPolicyNode>() ?? vis.gameObject.AddComponent<PixelPolicyNode>();
                    policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                    policy.rotationMode = PixelRotationMode.Quantized16Dir;
                    policy.scaleMode = PixelScaleMode.Fixed;
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.snapStepDegrees = 22.5f;
                        tt.holdTicksPerStep = 6;
                    }
                }

                SpawnChu2u("00_Chu2u_Front",       -3.75f, 180f);
                SpawnChu2u("01_Chu2u_3Q",          -2.25f, 150f);
                SpawnChu2u("02_Chu2u_Side",        -0.75f,  90f);
                SpawnChu2u("03_Chu2u_Back",         0.75f,   0f);
                SpawnChu2u("04_Chu2u_Turntable16D", 2.25f, 180f, turntable: true);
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
            }

            // =========================================================================
            // ZONE 2: FANS & MONSTERS (34, 0, 0) — Tripo Solid-Jelly MatCap Cosmic Cats + Expressions + 12 FPS Radio-Wave!
            // =========================================================================
            var zoneFans = MakeZoneRoot("Zone2_FansAndMonsters", new Vector3(fansZoneX, 0f, 0f));
            AddFloorBox(zoneFans.transform, "FansFloor_Unified", new Vector3(0f, -0.14f, 0f), new Vector3(16f, 0.28f, 12f), studioFloorMat);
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
            // Wire HUD & Camera Director to the 3 Clean Zones!
            // =========================================================================
            var hud = stage.GetComponentInChildren<PixelStabilityLabHud>(true);
            if (hud != null)
            {
                hud.characterZoneFocus = new Vector3(0.95f, 0.25f, 0.35f);
                hud.characterCloseupFocus = new Vector3(-1.35f, 0.45f, 1.15f);
                hud.fansZoneFocus = new Vector3(fansZoneX + 0.8f, 0.25f, 0.1f);
                hud.envZoneFocus = new Vector3(envZoneX + 0.8f, 0.25f, 0.0f);
                hud.cats = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<CosmicCatPixelMotion>(true))
                    .ToArray();
                hud.policies = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<PixelPolicyNode>(true))
                    .ToArray();
            }

            var director = stage.GetComponentInChildren<PixelCameraDirector>(true);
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
