using System.IO;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Renders crisp transparent studio bust/character portraits directly from finalized 3D prefabs
    /// for Streamers (Komatsu Midori, Sumire) and all Fan variants (Chlorophyll, Pink Axolotl, GhostWave CosmicCat).
    /// Preserves existing hand-drawn Chu2u and 5-color CosmicCat portraits untouched.
    /// </summary>
    public static class Chu2uPortraitStudioGenerator
    {
        public const string PortraitDir = "Assets/_Project/Art/UI/Portraits";

        private struct VariantCaptureSpec
        {
            public FanMorphVariant Variant;
            public string FileSuffix;
            public bool IsHumanoid;
        }

        private static readonly VariantCaptureSpec[] StudioSpecs =
        {
            new VariantCaptureSpec { Variant = FanMorphVariant.StreamerKomatsuMidori,      FileSuffix = "KomatsuMidori",                  IsHumanoid = true },
            new VariantCaptureSpec { Variant = FanMorphVariant.StreamerSumire,             FileSuffix = "Sumire",                         IsHumanoid = true },
            new VariantCaptureSpec { Variant = FanMorphVariant.CosmicCatGhostWave,         FileSuffix = "CosmicCat_GhostWave",            IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.ChlorophyllStandard,        FileSuffix = "Chlorophyll_Standard",           IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.ChlorophyllEmoDark,         FileSuffix = "Chlorophyll_EmoDark",            IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.ChlorophyllGoldenSprout,    FileSuffix = "Chlorophyll_GoldenSprout",       IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.ChlorophyllMossBoss,        FileSuffix = "Chlorophyll_MossBoss",           IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.PinkAxolotlHatchEggSakura,  FileSuffix = "PinkAxolotl_HatchEgg_Sakura",    IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.PinkAxolotlBabySakura,      FileSuffix = "PinkAxolotl_Baby_Sakura",        IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.PinkAxolotlBabyLavender,    FileSuffix = "PinkAxolotl_Baby_Lavender",      IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.PinkAxolotlAdultSakura,     FileSuffix = "PinkAxolotl_Adult_Sakura",       IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.PinkAxolotlAdultLavender,   FileSuffix = "PinkAxolotl_Adult_Lavender",     IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.PinkAxolotlAdultInkNight,   FileSuffix = "PinkAxolotl_Adult_InkNight",     IsHumanoid = false },
            new VariantCaptureSpec { Variant = FanMorphVariant.PinkAxolotlAdultCherryBoss, FileSuffix = "PinkAxolotl_Adult_CherryBoss",   IsHumanoid = false }
        };

        [MenuItem("Chu2uDungeon/UI/Generate Missing Studio Portraits")]
        public static void EnsureAllGenerated() => GenerateAll(forceOverwrite: false);

        [MenuItem("Chu2uDungeon/UI/Regenerate All Studio Portraits")]
        public static void RegenerateAll() => GenerateAll(forceOverwrite: true);

        public static void GenerateAll(bool forceOverwrite)
        {
            Directory.CreateDirectory(Path.GetFullPath(PortraitDir));
            bool generatedAny = false;

            for (int i = 0; i < StudioSpecs.Length; i++)
            {
                var spec = StudioSpecs[i];
                string fullName     = $"Portrait_{spec.FileSuffix}.png";
                string breakoutName = $"Portrait_Breakout_{spec.FileSuffix}.png";
                string smallName    = $"Portrait_Small_{spec.FileSuffix}.png";

                bool missing = !File.Exists(Path.GetFullPath($"{PortraitDir}/{fullName}"))
                    || !File.Exists(Path.GetFullPath($"{PortraitDir}/{breakoutName}"))
                    || !File.Exists(Path.GetFullPath($"{PortraitDir}/{smallName}"));

                if (!forceOverwrite && !missing) continue;

                string prefabPath = FanMorphHelper.VariantToPrefabPath(spec.Variant);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning($"[Chu2uPortraitStudioGenerator] Missing prefab at {prefabPath}");
                    continue;
                }

                CapturePortraitSet(prefab, spec.IsHumanoid, fullName, breakoutName, smallName);
                generatedAny = true;
            }

            if (generatedAny)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            // Ensure Sprite import settings for all generated portrait files
            for (int i = 0; i < StudioSpecs.Length; i++)
            {
                var spec = StudioSpecs[i];
                EnsureSpriteImporter($"{PortraitDir}/Portrait_{spec.FileSuffix}.png");
                EnsureSpriteImporter($"{PortraitDir}/Portrait_Breakout_{spec.FileSuffix}.png");
                EnsureSpriteImporter($"{PortraitDir}/Portrait_Small_{spec.FileSuffix}.png");
            }
        }

        public static string GetVariantSuffix(FanMorphVariant variant)
        {
            for (int i = 0; i < StudioSpecs.Length; i++)
            {
                if (StudioSpecs[i].Variant == variant) return StudioSpecs[i].FileSuffix;
            }
            return string.Empty;
        }

        private static void CapturePortraitSet(GameObject prefab, bool isHumanoid, string fullFile, string breakoutFile, string smallFile)
        {
            RenderSquarePortrait(prefab, isHumanoid, 256, bustZoom: false, fullFile);
            RenderSquarePortrait(prefab, isHumanoid, 128, bustZoom: true, breakoutFile);
            RenderSquarePortrait(prefab, isHumanoid, 48, bustZoom: true, smallFile);
        }

        private static void RenderSquarePortrait(GameObject prefab, bool isHumanoid, int size, bool bustZoom, string fileName)
        {
            var root = new GameObject("__PortraitCaptureStage");
            root.transform.position = new Vector3(0f, 650f, 0f);

            var sceneLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var prevEnabled = new bool[sceneLights.Length];
            for (int i = 0; i < sceneLights.Length; i++)
            {
                prevEnabled[i] = sceneLights[i].enabled;
                sceneLights[i].enabled = false;
            }

            float prevRamp = Shader.GetGlobalFloat("_Chu2uPixelRampSteps");
            float prevShadow = Shader.GetGlobalFloat("_Chu2uShadowSteps");
            float prevOutline = Shader.GetGlobalFloat("_Chu2uPixelScreenOutlineActive");
            float prevBattle = Shader.GetGlobalFloat("_Chu2uBattleLighting");
            float prevDN = Shader.GetGlobalFloat("_Chu2uEnablePixelDepthNormals");

            Shader.SetGlobalFloat("_Chu2uPixelRampSteps", 0f);
            Shader.SetGlobalFloat("_Chu2uShadowSteps", 0f);
            Shader.SetGlobalFloat("_Chu2uPixelScreenOutlineActive", 1f);
            Shader.SetGlobalFloat("_Chu2uBattleLighting", 0.35f);
            Shader.SetGlobalFloat("_Chu2uEnablePixelDepthNormals", 0f);

            Camera cam = null;
            RenderTexture rt = null;
            Texture2D tex = null;
            try
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.SetParent(root.transform, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);

                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.ToLowerInvariant().Contains("shadow") ||
                        (r.sharedMaterial != null && r.sharedMaterial.name.ToLowerInvariant().Contains("shadow")))
                    {
                        r.enabled = false;
                    }
                }

                var rig = inst.GetComponent<ChibiArticulatedRig>();
                if (rig != null)
                {
                    rig.SetShowcaseDefaults(ChibiRigPose.Idle, ChibiExpression.Idle, detectWalk: false);
                    rig.SampleAtTime(0f);
                }

                var keyGo = new GameObject("StudioKeyLight");
                keyGo.transform.SetParent(root.transform, false);
                keyGo.transform.rotation = Quaternion.Euler(34f, 152f, 0f);
                var keyLight = keyGo.AddComponent<Light>();
                keyLight.type = LightType.Directional;
                keyLight.color = new Color(1.0f, 0.985f, 0.965f, 1f);
                keyLight.intensity = 1.15f;
                keyLight.shadows = LightShadows.None;

                var camGo = new GameObject("PortraitOrthoCam");
                camGo.transform.SetParent(root.transform, false);
                float camY = isHumanoid ? (bustZoom ? 0.88f : 0.72f) : 0.34f;
                float orthoSize = isHumanoid ? (bustZoom ? 0.48f : 0.72f) : (bustZoom ? 0.38f : 0.46f);
                camGo.transform.localPosition = new Vector3(0f, camY, 4.0f);
                camGo.transform.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);

                cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = orthoSize;
                cam.nearClipPlane = 0.5f;
                cam.farClipPlane = 10f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.allowHDR = false;
                cam.allowMSAA = true;
                cam.aspect = 1f;

                var uac = cam.GetUniversalAdditionalCameraData();
                uac.renderPostProcessing = false;
                uac.antialiasing = AntialiasingMode.None;

                rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    antiAliasing = 4
                };
                rt.Create();
                cam.targetTexture = rt;
                cam.Render();

                tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                RenderTexture.active = null;

                string fullPath = Path.GetFullPath($"{PortraitDir}/{fileName}");
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            }
            finally
            {
                if (cam != null) cam.targetTexture = null;
                if (tex != null) Object.DestroyImmediate(tex);
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                Object.DestroyImmediate(root);
                for (int i = 0; i < sceneLights.Length; i++)
                    if (sceneLights[i] != null) sceneLights[i].enabled = prevEnabled[i];
                Shader.SetGlobalFloat("_Chu2uPixelRampSteps", prevRamp);
                Shader.SetGlobalFloat("_Chu2uShadowSteps", prevShadow);
                Shader.SetGlobalFloat("_Chu2uPixelScreenOutlineActive", prevOutline);
                Shader.SetGlobalFloat("_Chu2uBattleLighting", prevBattle);
                Shader.SetGlobalFloat("_Chu2uEnablePixelDepthNormals", prevDN);
            }
        }

        private static void EnsureSpriteImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            bool dirty = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || importer.mipmapEnabled
                || !importer.alphaIsTransparency
                || importer.textureCompression != TextureImporterCompression.Uncompressed;
            if (!dirty) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
