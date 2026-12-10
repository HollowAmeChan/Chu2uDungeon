using System.IO;
using Chu2uDungeon.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Renders standardized borderless orthographic 4-view studio turnarounds (Front / 3/4 / Back / Left Profile)
    /// directly from final calibrated character prefabs using identical orthographic camera bounds (Y in [-0.10..+1.46]),
    /// guaranteeing 1:1 millimeter proportion alignment across all characters in Chu2uDungeon (SOP v2.1).
    /// </summary>
    public static class ChibiCanonicalTurnaroundRenderer
    {
        private static readonly Color StudioBg = new Color(58f / 255f, 53f / 255f, 58f / 255f, 1f); // #3A353A

        [MenuItem("Chu2u/Characters/Capture Komatsu Canonical 4-View")]
        public static void CaptureKomatsuCanonical()
        {
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Docs/Design/CharacterArchive/KomatsuMidori_FinalCanonical_4View.png"));
            CapturePrefab4View("Assets/_Project/Prefabs/Characters/PF_Unit_KomatsuMidori.prefab", outPath);
            Debug.Log("[ChibiCanonicalTurnaroundRenderer] Saved canonical 4-view: " + outPath);
        }

        [MenuItem("Chu2u/Characters/Capture Chu2u Canonical 4-View")]
        public static void CaptureChu2uCanonical()
        {
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Docs/Design/CharacterArchive/Chu2u_FinalCanonical_4View.png"));
            CapturePrefab4View("Assets/_Project/Prefabs/Characters/PF_Unit_Chu2u.prefab", outPath);
            Debug.Log("[ChibiCanonicalTurnaroundRenderer] Saved canonical 4-view: " + outPath);
        }

        [MenuItem("Chu2u/Characters/Capture Chu2uAlien Canonical 4-View")]
        public static void CaptureChu2uAlienCanonical()
        {
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Docs/Design/CharacterArchive/Chu2uAlien_FinalCanonical_4View.png"));
            CapturePrefab4View("Assets/_Project/Prefabs/Characters/PF_Unit_Chu2uAlien.prefab", outPath);
            Debug.Log("[ChibiCanonicalTurnaroundRenderer] Saved canonical 4-view: " + outPath);
        }

        public static void CapturePrefab4View(string prefabAssetPath, string outputPngPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabAssetPath);
            if (prefab == null)
                throw new System.InvalidOperationException("Missing character prefab: " + prefabAssetPath);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPngPath)));

            var stageOrigin = new Vector3(0f, 500f, 0f);
            var root = new GameObject("__CanonicalStudioStage");
            root.transform.position = stageOrigin;

            var sceneLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var prevLightEnabled = new bool[sceneLights.Length];
            for (int i = 0; i < sceneLights.Length; i++)
            {
                prevLightEnabled[i] = sceneLights[i].enabled;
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
            Texture2D panelTex = null;
            Texture2D stripTex = null;
            try
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.SetParent(root.transform, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;

                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.ToLowerInvariant().Contains("shadow") ||
                        (r.sharedMaterial != null && r.sharedMaterial.name.ToLowerInvariant().Contains("shadow")))
                        r.enabled = false;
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
                keyLight.intensity = 1.05f;
                keyLight.shadows = LightShadows.None;

                // Canonical orthographic framing: visible Y = [-0.10 .. +1.46] (1.56m tall), aspect 430:720 -> 0.932m wide!
                const int pw = 430;
                const int ph = 720;
                var camGo = new GameObject("StudioOrthoCam");
                camGo.transform.SetParent(root.transform, false);
                camGo.transform.localPosition = new Vector3(0f, 0.68f, 4.0f);
                camGo.transform.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 0.78f;
                cam.nearClipPlane = 0.5f;
                cam.farClipPlane = 10f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = StudioBg;
                cam.allowHDR = false;
                cam.allowMSAA = true;
                cam.aspect = (float)pw / ph;

                var uac = cam.GetUniversalAdditionalCameraData();
                uac.renderPostProcessing = false;
                uac.antialiasing = AntialiasingMode.None;

                rt = new RenderTexture(pw, ph, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    antiAliasing = 4
                };
                rt.Create();
                cam.targetTexture = rt;

                float[] yaws = { 0f, 22f, 180f, 90f };
                panelTex = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
                stripTex = new Texture2D(pw * yaws.Length, ph, TextureFormat.RGBA32, false);

                for (int i = 0; i < yaws.Length; i++)
                {
                    inst.transform.localRotation = Quaternion.Euler(0f, yaws[i], 0f);
                    if (rig != null) rig.SampleAtTime(0f);
                    cam.Render();
                    RenderTexture.active = rt;
                    panelTex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0);
                    panelTex.Apply();
                    RenderTexture.active = null;
                    stripTex.SetPixels(i * pw, 0, pw, ph, panelTex.GetPixels());
                }
                stripTex.Apply();
                File.WriteAllBytes(outputPngPath, stripTex.EncodeToPNG());
            }
            finally
            {
                if (cam != null) cam.targetTexture = null;
                if (stripTex != null) Object.DestroyImmediate(stripTex);
                if (panelTex != null) Object.DestroyImmediate(panelTex);
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                Object.DestroyImmediate(root);
                for (int i = 0; i < sceneLights.Length; i++)
                    if (sceneLights[i] != null) sceneLights[i].enabled = prevLightEnabled[i];
                Shader.SetGlobalFloat("_Chu2uPixelRampSteps", prevRamp);
                Shader.SetGlobalFloat("_Chu2uShadowSteps", prevShadow);
                Shader.SetGlobalFloat("_Chu2uPixelScreenOutlineActive", prevOutline);
                Shader.SetGlobalFloat("_Chu2uBattleLighting", prevBattle);
                Shader.SetGlobalFloat("_Chu2uEnablePixelDepthNormals", prevDN);
            }
        }
    }
}
