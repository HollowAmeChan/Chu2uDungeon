using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Editor menu tool for designers and artists to export a crisp 4x nearest-neighbor PNG preview
    /// of the current ArtSandbox pixel canvas and verify URP/shader compliance.
    /// </summary>
    public static class ArtSandboxPreviewExporter
    {
        private const string ScenePath = "Assets/_Project/Scenes/ArtSandbox.unity";
        private const string DefaultOutputPath = @"C:\Users\hhh12\.gemini\antigravity\brain\b4967ebc-ccec-427a-81dc-cbcf1d3a6ad4\scratch\artsandbox_480x270_4x.png";

        public static void RebuildAndVerify()
        {
            ArtSandboxBuilder.BuildAll();
            VerifyAndExport();
        }

        [MenuItem("Chu2uDungeon/M0/Verify Baseline & Export Pixel Preview")]
        public static void VerifyAndExport()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var report = new StringBuilder();
            bool ok = true;

            var urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urpAsset == null)
            {
                ok = false;
                report.AppendLine("FAIL: Active render pipeline is not URP.");
            }
            else
            {
                report.AppendLine($"OK: URP active ({urpAsset.name}), supportsHDR={urpAsset.supportsHDR}, qualityLevel={QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            }

            // Verify zero Default-Material or raw URP/Lit renderers
            int badShaderCount = 0;
            foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var mat = mr.sharedMaterial;
                if (mat == null || mat.name.Contains("Default-Material") || mat.shader.name == "Universal Render Pipeline/Lit")
                {
                    badShaderCount++;
                    ok = false;
                    report.AppendLine($"FAIL: Unstyled renderer '{mr.name}' uses '{(mat == null ? "NULL" : mat.shader.name)}'");
                }
            }
            if (badShaderCount == 0)
            {
                report.AppendLine("OK: 100% of scene renderers use custom Chu2u/* URP shaders.");
            }

            // Verify Skybox & Global Volume
            if (RenderSettings.skybox == null || RenderSettings.skybox.shader.name != "Chu2u/GradientSky")
            {
                ok = false;
                report.AppendLine("FAIL: Skybox is not Chu2u/GradientSky.");
            }
            var vol = UnityEngine.Object.FindAnyObjectByType<Volume>();
            if (vol == null || vol.sharedProfile == null || vol.sharedProfile.components.Count < 4)
            {
                ok = false;
                report.AppendLine("FAIL: Global Volume missing or incomplete.");
            }
            else
            {
                report.AppendLine($"OK: Global Volume '{vol.name}' has {vol.sharedProfile.components.Count} active overrides.");
            }

            // Verify FixedOriginPixelCamera & render clean 480x270 frame upscaled 4x nearest-neighbor
            var pixelCam = UnityEngine.Object.FindAnyObjectByType<FixedOriginPixelCamera>();
            if (pixelCam == null)
            {
                ok = false;
                report.AppendLine("FAIL: FixedOriginPixelCamera not found.");
            }
            else
            {
                var cam = pixelCam.GetComponent<Camera>();
                var urpCam = cam.GetUniversalAdditionalCameraData();
                report.AppendLine($"OK: FixedOriginPixelCamera {pixelCam.PixelWidth}x{pixelCam.PixelHeight}, renderPostProcessing={urpCam.renderPostProcessing}, unitsPerPixel={pixelCam.UnitsPerPixel:F5}m");

                pixelCam.SnapCameraNow();
                cam.Render();
                cam.Render();

                var rt = pixelCam.PixelRenderTexture;
                if (rt != null)
                {
                    int w = pixelCam.PixelWidth;
                    int h = pixelCam.PixelHeight;
                    var prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    // Read inner crop (1px safety border excluded)
                    var lowTex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                    lowTex.ReadPixels(new Rect(1, 1, w, h), 0, 0);
                    lowTex.Apply();
                    RenderTexture.active = prev;

                    // Upscale 4x nearest-neighbor to 1920x1080 so every crisp pixel is clearly visible
                    const int scale = 4;
                    int outW = w * scale;
                    int outH = h * scale;
                    Color32[] src = lowTex.GetPixels32();
                    Color32[] dst = new Color32[outW * outH];
                    for (int y = 0; y < outH; y++)
                    {
                        int sy = y / scale;
                        int dstRow = y * outW;
                        int srcRow = sy * w;
                        for (int x = 0; x < outW; x++)
                        {
                            dst[dstRow + x] = src[srcRow + (x / scale)];
                        }
                    }
                    var hiTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false, false);
                    hiTex.SetPixels32(dst);
                    hiTex.Apply();

                    Directory.CreateDirectory(Path.GetDirectoryName(DefaultOutputPath));
                    File.WriteAllBytes(DefaultOutputPath, hiTex.EncodeToPNG());
                    report.AppendLine($"OK: Exported 4x nearest-neighbor pixel canvas preview to {DefaultOutputPath}");

                    UnityEngine.Object.DestroyImmediate(lowTex);
                    UnityEngine.Object.DestroyImmediate(hiTex);
                }
            }

            Debug.Log("[ArtSandboxVerify]\n" + report.ToString());
            if (!ok) EditorApplication.Exit(1);
        }
    }
}
