using System;
using System.IO;
using System.Linq;
using Chu2uDungeon.PixelWorld;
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
                foreach(var r in stage.GetComponentsInChildren<Renderer>(true))
                {
                    var materials=r.sharedMaterials;
                    if (materials.Length==0 || materials.Any(InvalidMaterial))
                        throw new BuildFailedException("Invalid renderer material on "+r.name);
                }
                foreach (var cat in stage.GetComponentsInChildren<CosmicCatPixelMotion>(true))
                    if (InvalidMaterial(cat.solid) || InvalidMaterial(cat.jelly))
                        throw new BuildFailedException("Invalid comparison material on "+cat.name);
                if(existing.isLoaded) EditorSceneManager.CloseScene(existing,true);
                if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new BuildFailedException("Unable to save "+ScenePath);
            }
            finally
            {
                if(!replaceActive && previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if(!keepOpen && SceneManager.sceneCount>1) EditorSceneManager.CloseScene(scene,true);
            }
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
