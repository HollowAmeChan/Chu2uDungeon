using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Applies Unity 6 recommended WebGL release optimizations (per optimize-web skill) and provides
    /// one-click Windows 64-bit & WebGL player build entry points for local & CI build verification.
    /// </summary>
    public static class WebOptimizer
    {
        private static readonly string[] BuildScenes =
        {
            "Assets/_Project/Scenes/DungeonFloor01.unity"
        };

        [MenuItem("Chu2uDungeon/M4/Apply Web Release Settings")]
        public static string ApplyWebReleaseSettings()
        {
            return ApplyWebSettings(forReleaseLto: true);
        }

        public static string ApplyWebSettings(bool forReleaseLto)
        {
            var target = NamedBuildTarget.WebGL;
            PlayerSettings.companyName = "Chu2uFanProject";
            PlayerSettings.productName = "Chu2uDungeon";
            PlayerSettings.bundleVersion = "0.4.0-vs";

            PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.stripUnusedMeshComponents = true;

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            // GitHub Pages serves static files without custom Content-Encoding: br headers, so Decompression Fallback ensures instant play!
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.wasm2023 = true;
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.template = "PROJECT:Chu2uPlay";

            string codeOptValue = SetWebGlCodeOptimization(forReleaseLto ? "DiskSizeLTO" : "BuildTimes");
            string urpSummary = EnforceCrispPixelArtUrpAssets();

            // Persist settings to ProjectSettings/ProjectSettings.asset & URP assets!
            AssetDatabase.SaveAssets();

            string summary =
                "Web settings applied & saved:\n"
                + $"  compressionFormat = {PlayerSettings.WebGL.compressionFormat}\n"
                + $"  decompressionFallback = {PlayerSettings.WebGL.decompressionFallback}\n"
                + $"  stripEngineCode = {PlayerSettings.stripEngineCode}\n"
                + $"  managedStrippingLevel = {PlayerSettings.GetManagedStrippingLevel(target)}\n"
                + $"  il2cppCodeGeneration = {PlayerSettings.GetIl2CppCodeGeneration(target)}\n"
                + $"  stripUnusedMeshComponents = {PlayerSettings.stripUnusedMeshComponents}\n"
                + $"  exceptionSupport = {PlayerSettings.WebGL.exceptionSupport}\n"
                + $"  debugSymbolMode = {PlayerSettings.WebGL.debugSymbolMode}\n"
                + $"  dataCaching = {PlayerSettings.WebGL.dataCaching}\n"
                + $"  wasm2023 = {PlayerSettings.WebGL.wasm2023}\n"
                + $"  initialMemorySize = {PlayerSettings.WebGL.initialMemorySize}\n"
                + $"  codeOptimization = {codeOptValue}\n"
                + $"  urpCrispPixel = {urpSummary}";

            Debug.Log("[WebOptimizer] " + summary);
            return summary;
        }

        /// <summary>
        /// Ensures WebGL (Mobile_RPAsset) and PC (PC_RPAsset) never apply sub-1.0 renderScale or bilinear upscaling
        /// to our low-res FixedOriginPixelCamera RenderTexture, keeping 3D pixel edges razor-sharp in browsers.
        /// </summary>
        public static string EnforceCrispPixelArtUrpAssets()
        {
            var mob = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mob != null)
            {
                mob.renderScale = 1f;
                mob.msaaSampleCount = 1;
                mob.upscalingFilter = UpscalingFilterSelection.Point;
                mob.shadowDistance = 40f;
                mob.shadowCascadeCount = 2;
                mob.shadowDepthBias = 0.1f;
                mob.shadowNormalBias = 0.5f;

                var so = new SerializedObject(mob);
                var shadowResProp = so.FindProperty("m_MainLightShadowmapResolution");
                if (shadowResProp != null) shadowResProp.intValue = 2048;
                var softShadowsProp = so.FindProperty("m_SoftShadowsSupported");
                if (softShadowsProp != null) softShadowsProp.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mob);
            }

            var pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pc != null)
            {
                pc.renderScale = 1f;
                pc.msaaSampleCount = 1;
                pc.upscalingFilter = UpscalingFilterSelection.Point;
                EditorUtility.SetDirty(pc);
            }

            return mob != null
                ? $"Mobile(scale={mob.renderScale}, filter={mob.upscalingFilter}, msaa={mob.msaaSampleCount}, shadowRes={mob.mainLightShadowmapResolution}, cascades={mob.shadowCascadeCount})"
                : "Mobile_RPAsset not found";
        }

        private static string SetWebGlCodeOptimization(string enumName)
        {
            // UnityEditor.WebGL.UserBuildSettings lives in UnityEditor.WebGL.Extensions (module DLL outside custom asmdef refs).
            var type = System.Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions");
            if (type == null) return "Unavailable (WebGL module type not loaded)";
            var prop = type.GetProperty("codeOptimization", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (prop == null) return "Unavailable (property not found)";
            try
            {
                object enumVal = System.Enum.Parse(prop.PropertyType, enumName, ignoreCase: true);
                prop.SetValue(null, enumVal);
                return prop.GetValue(null)?.ToString() ?? enumName;
            }
            catch (System.Exception ex)
            {
                return $"Error({ex.Message})";
            }
        }

        [MenuItem("Chu2uDungeon/M4/Build Windows 64-bit Player")]
        public static string BuildWindows64()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Windows"));
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "Chu2uDungeon.exe");

            var opts = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary s = report.summary;
            long exeBytes = File.Exists(exePath) ? new FileInfo(exePath).Length : 0;
            string result = $"WindowsBuild result={s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, totalBytes={s.totalSize}, exeBytes={exeBytes}, timeSec={s.totalTime.TotalSeconds:F1}, path={exePath}";
            Debug.Log("[WebOptimizer] " + result);
            return result;
        }

        [MenuItem("Chu2uDungeon/M4/Build WebGL Player")]
        public static string BuildWebGL()
        {
            return BuildWebGLInternal(forReleaseLto: false);
        }

        public static string BuildWebGLInternal(bool forReleaseLto)
        {
            ApplyWebSettings(forReleaseLto);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "WebGL"));
            Directory.CreateDirectory(outDir);

            var opts = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary s = report.summary;
            string indexHtml = Path.Combine(outDir, "index.html");
            long indexBytes = File.Exists(indexHtml) ? new FileInfo(indexHtml).Length : 0;
            string result = $"WebGLBuild result={s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, totalBytes={s.totalSize}, indexBytes={indexBytes}, timeSec={s.totalTime.TotalSeconds:F1}, path={outDir}";
            Debug.Log("[WebOptimizer] " + result);
            if (s.result != BuildResult.Succeeded || s.totalErrors > 0 || indexBytes <= 0)
                throw new System.InvalidOperationException(result);
            return result;
        }
    }
}
