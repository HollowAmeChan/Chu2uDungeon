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
            var shader = Load<Shader>(Root+"Art/Shaders/Chu2u_PixelOutlineComposite.shader");
            foreach (var name in new[]{"PC","Mobile"})
            {
                string path="Assets/Settings/"+name+"_Renderer.asset";
                var renderer=Load<UniversalRendererData>(path);
                var feature=renderer.rendererFeatures.OfType<PixelOutlineRendererFeature>().SingleOrDefault();
                if (!feature)
                {
                    feature=ScriptableObject.CreateInstance<PixelOutlineRendererFeature>();
                    feature.name="Pixel world outline";
                    AssetDatabase.AddObjectToAsset(feature,renderer);
                    renderer.rendererFeatures.Add(feature);
                }
                feature.outlineCompositeShader=shader;
                feature.SetActive(true);
                feature.Create();
                // Keep the local-ID recovery map used by URP after script reloads in sync with the feature list.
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
            foreach (string id in AssetDatabase.FindAssets("t:Shader",new[]{Root+"Art/Shaders"}))
            {
                var shader=Load<Shader>(AssetDatabase.GUIDToAssetPath(id));
                var data=ShaderUtil.GetShaderData(shader);
                for(int s=0;s<data.SubshaderCount;s++)
                {
                    var sub=data.GetSubshader(s);
                    for(int p=0;p<sub.PassCount;p++)
                    {
                        var pass=sub.GetPass(p);
                        foreach(var stage in new[]{ShaderType.Vertex,ShaderType.Fragment})
                        {
                            if (!pass.HasShaderStage(stage)) continue;
                            void Compile(string[] keywords)
                            {
                                var info=pass.CompileVariant(stage,keywords,ShaderCompilerPlatform.GLES3x,BuildTarget.WebGL);
                                if (!info.Success) throw new BuildFailedException(shader.name+" / "+pass.Name+" / "+stage+" "+string.Join("\n",info.Messages.Select(m=>m.message)));
                            }
                            Compile(Array.Empty<string>());
                            if (pass.Name.StartsWith("Forward") || pass.Name == "Jelly")
                                Compile(new[]{"_MAIN_LIGHT_SHADOWS_CASCADE","_SHADOWS_SOFT"});
                            if (pass.Name == "DepthNormals" || shader.name.EndsWith("PixelOutlineComposite"))
                                Compile(new[]{"_GBUFFER_NORMALS_OCT"});
                            if (shader.name == "UI/Chu2u_PixelViewportDisplay")
                                Compile(new[]{"UNITY_UI_CLIP_RECT"});
                        }
                    }
                }
                foreach(var m in ShaderUtil.GetShaderMessages(shader))
                    if(m.severity==ShaderCompilerMessageSeverity.Error) throw new BuildFailedException(shader.name+" "+m.message);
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
            var existing=SceneManager.GetSceneByPath(ScenePath);
            if (existing.isLoaded && existing.isDirty) throw new BuildFailedException("Save the open lab scene before rebuilding.");
            var previous=SceneManager.GetActiveScene();
            bool useSingle = Application.isBatchMode || (SceneManager.sceneCount == 1 && string.IsNullOrEmpty(previous.path));
            bool keepOpen = existing.isLoaded || useSingle;
            bool replaceActive = previous.path == ScenePath || useSingle;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, useSingle ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                RenderSettings.skybox = Load<Material>(Root+"Art/Palettes/M_Chu2u_HdrAtmosphereSky.mat");
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.733f,.867f,.961f);
                RenderSettings.ambientEquatorColor = new Color(.910f,.925f,.937f);
                RenderSettings.ambientGroundColor = new Color(.549f,.584f,.659f);
                var stage=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(StagePath),scene);
                BuildCharacterCalibrationBay(scene, stage);
                foreach(var r in stage.GetComponentsInChildren<Renderer>(true))
                {
                    var materials=r.sharedMaterials;
                    if (materials.Length==0 || materials.Any(InvalidMaterial))
                        throw new BuildFailedException("Invalid renderer material on "+r.name);
                }
                foreach (var cat in stage.GetComponentsInChildren<CosmicCatPixelMotion>(true))
                    if (InvalidMaterial(cat.solid) || InvalidMaterial(cat.jelly))
                        throw new BuildFailedException("Invalid comparison material on "+cat.name);
                var bayRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Character Calibration Bay");
                if (bayRoot != null)
                {
                    foreach (var r in bayRoot.GetComponentsInChildren<Renderer>(true))
                    {
                        var materials = r.sharedMaterials;
                        if (materials.Length == 0 || materials.Any(InvalidMaterial))
                            throw new BuildFailedException("Invalid character bay material on " + r.name);
                    }
                }
                if(existing.isLoaded) EditorSceneManager.CloseScene(existing,true);
                if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new BuildFailedException("Unable to save "+ScenePath);
            }
            finally
            {
                if(!replaceActive && previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if(!keepOpen && SceneManager.sceneCount>1) EditorSceneManager.CloseScene(scene,true);
            }
        }

        /// <summary>
        /// Dedicated permanent Character Calibration Bay at (0, 0, +24) inside PixelStabilityLab.unity.
        /// Hosts every character model in a clean side-by-side lineup (height ruler, raw Tripo baseline,
        /// articulated Idle/Walk/Happy/Back/16-Dir Turntable, and reserved expansion slots for future characters!).
        /// </summary>
        static void BuildCharacterCalibrationBay(Scene scene, GameObject stage)
        {
            const float bayZ = 24f;
            var bay = new GameObject("Character Calibration Bay");
            SceneManager.MoveGameObjectToScene(bay, scene);
            bay.transform.position = new Vector3(0f, 0f, bayZ);

            Material checkerMat = Load<Material>(Root + "Art/Palettes/PixelLab/M_PixelLab_Checker.mat");
            Material epoxyMat   = Load<Material>(Root + "Art/Palettes/F2_Viridis/M_Env_F2B_LabEpoxy.mat");
            Material wallMat    = Load<Material>(Root + "Art/Palettes/M_Env_WallLight.mat");
            Material trimMat    = Load<Material>(Root + "Art/Palettes/M_Env_WallTrimBlue.mat");
            Material darkCapMat = Load<Material>(Root + "Art/Palettes/M_Env_WallCapDark.mat");
            Material greenMat   = Load<Material>(Root + "Art/Palettes/M_Env_SignalGreen.mat");

            GameObject AddBox(string name, Vector3 localPos, Vector3 localScale, Material mat, bool castShadows = true)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(bay.transform, false);
                go.transform.localPosition = localPos;
                go.transform.localScale = localScale;
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                return go;
            }

            // 1. Clean 16m x 7.5m calibration deck (left half checker grid, right half neutral bright studio epoxy)
            AddBox("Deck_CheckerLeft",  new Vector3(-4f, -0.14f, 0f), new Vector3(8f, 0.28f, 7.5f), checkerMat, false);
            AddBox("Deck_NeutralRight", new Vector3( 4f, -0.14f, 0f), new Vector3(8f, 0.28f, 7.5f), epoxyMat,   false);

            // 2. Height-Calibration Backdrop Wall with 0.5m / 1.0m / 1.14m (Komatsu) / 1.18m (Chu2u) / 1.5m ruler bars!
            AddBox("HeightRuler_BackdropWall", new Vector3(0.4f, 1.10f, 2.55f), new Vector3(15.6f, 2.20f, 0.24f), wallMat, true);
            AddBox("HeightRuler_TopCap",       new Vector3(0.4f, 2.24f, 2.55f), new Vector3(15.7f, 0.08f, 0.30f), darkCapMat, true);
            AddBox("RulerLine_0.50m",          new Vector3(0.4f, 0.50f, 2.41f), new Vector3(15.4f, 0.025f, 0.03f), trimMat, false);
            AddBox("RulerLine_1.00m",          new Vector3(0.4f, 1.00f, 2.41f), new Vector3(15.4f, 0.030f, 0.03f), darkCapMat, false);
            AddBox("RulerLine_1.14m_Komatsu",  new Vector3(0.4f, 1.14f, 2.405f), new Vector3(15.4f, 0.020f, 0.03f), greenMat, false);
            AddBox("RulerLine_1.18m_Chu2u",    new Vector3(0.4f, 1.18f, 2.41f), new Vector3(15.4f, 0.020f, 0.03f), trimMat, false);
            AddBox("RulerLine_1.50m",          new Vector3(0.4f, 1.50f, 2.41f), new Vector3(15.4f, 0.025f, 0.03f), darkCapMat, false);

            // 3. Permanent Extensible Character Lineup Row (facing -Z toward lab camera!)
            var lineup = new GameObject("Character Lineup Row").transform;
            lineup.SetParent(bay.transform, false);
            lineup.localPosition = Vector3.zero;

            void AddPedestalMarker(string name, float x, Material mat)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = "Marker_" + name;
                p.transform.SetParent(lineup, false);
                p.transform.localPosition = new Vector3(x, 0.004f, 0f);
                p.transform.localScale = new Vector3(1.10f, 0.008f, 1.10f);
                UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
                var r = p.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Slot 0: Reference Chu2u (1.18m baseline)
            var chu2uPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_Chu2u.prefab");
            if (chu2uPrefab != null)
            {
                AddPedestalMarker("00_Ref_Chu2u", -4.65f, trimMat);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(chu2uPrefab, lineup);
                inst.name = "00_Ref_Chu2u_1.18m";
                inst.transform.SetLocalPositionAndRotation(new Vector3(-4.65f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
            }

            // Slot 1: Raw untouched Tripo Smart Mesh P2 Komatsu Midori baseline (direct 1:1 visual A/B!)
            var rawKomatsu = BuildOrLoadRawTripoKomatsuModel();
            if (rawKomatsu != null)
            {
                AddPedestalMarker("01_Komatsu_RawTripo", -3.10f, trimMat);
                var rawRoot = new GameObject("01_Komatsu_RawTripo_Baseline");
                rawRoot.transform.SetParent(lineup, false);
                rawRoot.transform.SetLocalPositionAndRotation(new Vector3(-3.10f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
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

            // Slots 2..6: Articulated Palette-UV + FacePlate Komatsu Midori lineup across poses, angles & 16-dir turntable!
            var komatsuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/PF_Unit_KomatsuMidori.prefab");
            if (komatsuPrefab != null)
            {
                void SpawnKomatsu(string slotName, float x, float yaw, ChibiRigPose pose, ChibiExpression expr, bool turntable = false)
                {
                    AddPedestalMarker(slotName, x, greenMat);
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(komatsuPrefab, lineup);
                    inst.name = slotName;
                    inst.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    var rig = inst.GetComponent<ChibiArticulatedRig>();
                    if (rig != null) rig.SetShowcaseDefaults(pose, expr, detectWalk: false);
                    if (turntable)
                    {
                        var tt = inst.AddComponent<PixelCharacterTurntable>();
                        tt.degreesPerSecond = 45f;
                        tt.snapStepDegrees = 22.5f;
                    }
                }

                SpawnKomatsu("02_Komatsu_Articulated_Idle_Front",  -1.55f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnKomatsu("03_Komatsu_Articulated_Walk_3Q",      0.00f, 150f, ChibiRigPose.Walk,  ChibiExpression.Battle);
                SpawnKomatsu("04_Komatsu_Articulated_Happy_Front",  1.55f, 195f, ChibiRigPose.Happy, ChibiExpression.Happy);
                SpawnKomatsu("05_Komatsu_Articulated_Back",         3.10f,   0f, ChibiRigPose.Idle,  ChibiExpression.Idle);
                SpawnKomatsu("06_Komatsu_Articulated_Turntable16D", 4.65f, 180f, ChibiRigPose.Idle,  ChibiExpression.Idle, turntable: true);
            }

            // Slot 7..8: Clean empty reserved expansion pads for future characters (new Chu2u, Zhijin, NPCs!)
            AddPedestalMarker("07_ReservedSlot_FutureCharA", 6.20f, darkCapMat);
            AddPedestalMarker("08_ReservedSlot_FutureCharB", 7.75f, darkCapMat);

            // Configure HUD & camera director to focus cleanly on the Character Calibration Bay while keeping Cat Bay 1 click away!
            var hud = stage.GetComponentInChildren<PixelStabilityLabHud>(true);
            if (hud != null)
            {
                hud.characterBayFocus = new Vector3(1.1f, 0.2f, bayZ);
                hud.characterCloseupFocus = new Vector3(-2.15f, 0.48f, bayZ);
                hud.catBayFocus = Vector3.zero;
                hud.startAtCharacterBay = true;
            }
            var director = stage.GetComponentInChildren<PixelCameraDirector>(true);
            if (director != null)
            {
                director.focus = new Vector3(1.1f, 0.2f, bayZ);
                director.resolutionPreset = PixelResolutionPreset.R800x450;
                var mgr = director.GetComponent<PixelTransformManager>();
                if (mgr != null) mgr.includeSceneNodes = true;
            }
        }

        sealed class RawModelBundle { public GameObject model; public Material material; }
        static RawModelBundle BuildOrLoadRawTripoKomatsuModel()
        {
            const string rawDir = Root + "Art/Models/Characters/KomatsuMidori/RawBaseline";
            const string objPath = rawDir + "/Mesh_KomatsuMidori_RawTripo.obj";
            const string texPath = rawDir + "/Tex_KomatsuMidori_RawTripo.jpg";
            if (!File.Exists(Path.GetFullPath(objPath)) || !File.Exists(Path.GetFullPath(texPath))) return null;

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(objPath) is ModelImporter imp)
            {
                imp.importAnimation = false;
                imp.importBlendShapes = false;
                imp.importCameras = false;
                imp.importLights = false;
                imp.generateSecondaryUV = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.globalScale = 1f;
                imp.useFileScale = false;
                imp.importNormals = ModelImporterNormals.Import;
                imp.SaveAndReimport();
            }
            var tex = Chu2uCoreAssetsBuilder.ImportPixelTexture(texPath, TextureWrapMode.Clamp, false);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
            if (model == null || tex == null) return null;

            const string matPath = Root + "Art/Palettes/M_KomatsuMidori_RawTripo.mat";
            var shader = Shader.Find("Chu2u/PixelToonLit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            else { mat.shader = shader; }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowTint", new Color(0.76f, 0.78f, 0.90f, 1f));
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_DitherFade", 1f);
            mat.SetFloat("_EnableSphereDither", 0f);
            if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", 0f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return new RawModelBundle { model = model, material = mat };
        }

        [MenuItem("Chu2u/Pixel World/Build lab WebGL")]
        public static void BatchBuildLabWebGL()
        {
            RebuildLab();
            CheckShaders();
            var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Builds/PixelLabWebGL"));
            const BuildTarget target = BuildTarget.WebGL;
            var previousApis = PlayerSettings.GetGraphicsAPIs(target);
            bool automatic = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            bool pinWebGL2 = automatic || !previousApis.SequenceEqual(new[]{GraphicsDeviceType.OpenGLES3});
            try
            {
                if (pinWebGL2)
                {
                    PlayerSettings.SetUseDefaultGraphicsAPIs(target,false);
                    PlayerSettings.SetGraphicsAPIs(target,new[]{GraphicsDeviceType.OpenGLES3});
                }
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = new[]{ScenePath}, locationPathName = output, target = target, options = BuildOptions.StrictMode
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Pixel lab WebGL build failed.");
            }
            finally
            {
                if (pinWebGL2)
                {
                    PlayerSettings.SetGraphicsAPIs(target,previousApis);
                    PlayerSettings.SetUseDefaultGraphicsAPIs(target,automatic);
                }
            }
        }
    }
}
