using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld
{
    [DefaultExecutionOrder(110)]
    public sealed class PixelStabilityLabHud : MonoBehaviour
    {
        public PixelCameraDirector director;
        public DirectionalShadowSnapper shadow;
        public Font font;
        public CosmicCatPixelMotion[] cats;
        public PixelPolicyNode[] policies;
        public Vector3 characterZoneFocus = new Vector3(0.95f, 0.25f, 0.35f);
        public Vector3 characterCloseupFocus = new Vector3(-1.35f, 0.45f, 1.15f);
        public Vector3 fansZoneFocus = new Vector3(34.8f, 0.25f, 0.1f);
        public Vector3 envZoneFocus = new Vector3(70.8f, 0.25f, 0.0f);

        static readonly string[] Presets = { "原版高清", "实验A 无对齐", "实验B 相机补偿", "实验C 物体策略", "实验D 主体抽帧", "实验E 完全体" };
        static readonly string[] Descriptions = {
            "原版高清透视 (Baseline)", "实验A 无对齐 · 蠕动对照",
            "实验B 相机吸附与亚像素补偿", "实验C 物体吸附、旋转量化与离散缩放",
            "实验D 12 FPS 离散抽帧", "实验E 完全体 · 4邻内描边+4阶光影"
        };

        readonly List<Action> refresh = new List<Action>();
        readonly List<IPixelChibiRig> chibiRigs = new List<IPixelChibiRig>();
        readonly List<PixelCharacterTurntable> turntables = new List<PixelCharacterTurntable>();
        readonly List<PixelPolicyNode> allPolicies = new List<PixelPolicyNode>();
        readonly List<CosmicCatPixelMotion> allCats = new List<CosmicCatPixelMotion>();

        RectTransform panel, canvasRect;
        Text telemetry;
        int preset, fps, zoneIndex, densityIndex = 3, poseOverride = -1, exprOverride = -1, inkPreset, internalMode;
        bool objects, solid, outerOutline;
        static readonly int LabHullScaleId = Shader.PropertyToID("_Chu2uLabHullScale");
        readonly Dictionary<Mesh, Mesh> smoothNormalMeshCache = new Dictionary<Mesh, Mesh>();
        PixelRotationMode rotation;
        PixelScaleMode scale;
        float nextUpdate;

        static readonly Color Panel = new Color(.055f, .08f, .12f, .95f);
        static readonly Color Active = new Color(.09f, .44f, .39f);
        static readonly Color Inactive = new Color(.15f, .19f, .23f);

        void Awake()
        {
            var canvas = new GameObject("Native HD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvasRect = (RectTransform)canvas.transform;
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1;

            var screen = new GameObject("Presentation camera", typeof(Camera));
            screen.transform.SetParent(transform, false);
            var presentation = screen.GetComponent<Camera>();
            presentation.clearFlags = CameraClearFlags.SolidColor;
            presentation.backgroundColor = Color.black;
            presentation.cullingMask = 0;

            var view = Rect("World viewport", canvasRect);
            view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
            view.offsetMin = view.offsetMax = Vector2.zero;
            director.displayTarget = view.gameObject.AddComponent<RawImage>();
            director.displayTarget.raycastTarget = false;
            var aspect = view.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 16f / 9f;

            if (!EventSystem.current)
            {
                var events = new GameObject("Lab input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }

            var bar = Rect("Telemetry", canvasRect);
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = Vector2.one;
            bar.pivot = Vector2.up; bar.sizeDelta = new Vector2(0, 30);
            bar.gameObject.AddComponent<Image>().color = Panel;
            telemetry = Label(bar, "", 15);

            panel = Rect("Controls", canvasRect);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-8, -34);
            panel.sizeDelta = new Vector2(272, 0);
            panel.gameObject.AddComponent<Image>().color = Panel;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 4, 5);
            layout.spacing = 2; layout.childControlHeight = false; layout.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Group("分区导航 · [V]角色 [B]特写 [C]粉丝怪 [N]场景 [H]隐");
            var zoneRow = Row();
            Button(zoneRow, "角色区 [V]", () => FocusZone(0), () => zoneIndex == 0);
            Button(zoneRow, "特写 [B]", () => FocusZone(1), () => zoneIndex == 1);
            Button(zoneRow, "粉丝怪 [C]", () => FocusZone(2), () => zoneIndex == 2);
            Button(zoneRow, "场景区 [N]", () => FocusZone(3), () => zoneIndex == 3);

            Group("实验预设");
            for (int row = 0; row < 3; row++)
            {
                var line = Row();
                for (int col = 0; col < 2; col++)
                {
                    int i = row * 2 + col;
                    Button(line, (i + 1) + " " + Presets[i], () => ApplyPreset(i), () => preset == i);
                }
            }

            Group("画布像素密度 (px/m) 与视角");
            Choices(new[] { "32 (640)", "40 (800)", "48 (960)", "53 (定档)", "HD" }, ApplyDensity, () => densityIndex);
            var projAngle = Row();
            Button(projAngle, "正交", () => { preset = -1; director.projection = PixelProjectionMode.Orthographic; Apply(); }, () => director.projection == PixelProjectionMode.Orthographic);
            Button(projAngle, "透视", () => { preset = -1; director.projection = PixelProjectionMode.Perspective; Apply(); }, () => director.projection == PixelProjectionMode.Perspective);
            Button(projAngle, "Q 左转", () => director.Turn(-1));
            Button(projAngle, "E 右转", () => director.Turn(1));
            var angleRow = Row();
            string[] views = { "探索34°", "特写26°", "等距35°", "正斜45°" };
            for (int n = 0; n < views.Length; n++)
            {
                var viewAngle = (PixelCameraAnglePreset)n;
                Button(angleRow, views[n], () => { preset = -1; director.angle = viewAngle; Apply(); }, () => director.angle == viewAngle);
            }
            Choices(new[] { "Sharp 亚像素", "Point 亚像素", "纯 Point" }, i => director.upscale = (PixelUpscaleMode)i, () => (int)director.upscale);

            Group("像素对齐与离散动画（[F7] 切表情）");
            var align = Row();
            Toggle(align, "相机吸附", () => director.enableCameraSnap, v => director.enableCameraSnap = v);
            Toggle(align, "亚像素补偿", () => director.enableSubpixelCompensation, v => director.enableSubpixelCompensation = v);
            Toggle(align, "物体吸附", () => objects, v => objects = v);
            int[] rates = { 60, 15, 12, 10, 8 };
            Choices(new[] { "60", "15", "12", "10", "8 FPS" }, i => fps = rates[i], () => Array.IndexOf(rates, fps));
            var rotScale = Row();
            Button(rotScale, "16向量化", () => { preset = -1; rotation = rotation == PixelRotationMode.Quantized16Dir ? PixelRotationMode.Continuous : PixelRotationMode.Quantized16Dir; Apply(); }, () => rotation == PixelRotationMode.Quantized16Dir);
            Button(rotScale, "猫实心", () => { preset = -1; solid = !solid; Apply(); }, () => solid);
            Toggle(rotScale, "自动慢移 [P]", () => director.autoPan, v => director.autoPan = v);

            Choices(new[] { "各自", "站立", "走步", "欢呼", "战姿" }, i => { poseOverride = i - 1; ApplyCharacterOverrides(); }, () => poseOverride + 1);
            var expA = Row(); var expB = Row();
            string[] expLabels = { "原设", "眨眼", "开心", "战斗", "惊讶", "受伤", "困倦", "得意" };
            for (int n = 0; n < expLabels.Length; n++)
            {
                int idx = n;
                Button(n < 4 ? expA : expB, expLabels[n], () => { exprOverride = idx; ApplyCharacterOverrides(); }, () => exprOverride == idx);
            }

            Group("描边算法与内部描边实验");
            Choices(new[] { "内描边4邻 (无变胖)", "外扩8邻 (旧版对照)" }, i => { outerOutline = i == 1; ApplyOutlineTuning(); }, () => outerOutline ? 1 : 0);
            Choices(new[] { "内线关", "反法线·细", "反法线·中", "暗折线" }, i => { internalMode = i; ApplyOutlineTuning(); }, () => internalMode);
            Choices(new[] { "轮廓关", "仅深度", "深度+折角" }, i => director.outline = (PixelOutlineMode)i, () => (int)director.outline);
            Choices(new[] { "深墨(推荐)", "柔墨", "极深黑墨" }, i => { inkPreset = i; ApplyOutlineTuning(); }, () => inkPreset);
            var toonRow = Row();
            Button(toonRow, "Toon关", () => { preset = -1; director.shadowSteps = director.rampSteps = 0; Apply(); }, () => director.rampSteps == 0);
            Button(toonRow, "3阶", () => { preset = -1; director.shadowSteps = director.rampSteps = 3; Apply(); }, () => director.rampSteps == 3);
            Button(toonRow, "4阶", () => { preset = -1; director.shadowSteps = director.rampSteps = 4; Apply(); }, () => director.rampSteps == 4);
            Toggle(toonRow, "阴影吸附", () => shadow.snap, v => shadow.snap = v);

            DiscoverSceneActors();
            ApplyPreset(5);
            FocusZone(0);
        }

        void DiscoverSceneActors()
        {
            chibiRigs.Clear();
            turntables.Clear();
            allPolicies.Clear();
            allCats.Clear();
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb is IPixelChibiRig rig) chibiRigs.Add(rig);
                else if (mb is PixelCharacterTurntable tt) turntables.Add(tt);
                else if (mb is PixelPolicyNode pn) allPolicies.Add(pn);
                else if (mb is CosmicCatPixelMotion cat) allCats.Add(cat);
            }
            if (director != null)
            {
                var mgr = director.GetComponent<PixelTransformManager>();
                if (mgr != null) mgr.includeSceneNodes = true;
            }
            BakeSmoothHullNormalsForCharacters();
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat(LabHullScaleId, 0f);
            foreach (var kv in smoothNormalMeshCache)
                if (kv.Value != null) Destroy(kv.Value);
            smoothNormalMeshCache.Clear();
        }

        /// <summary>
        /// Computes position-welded smooth normals into TEXCOORD2 (uv3) on runtime copies of character meshes
        /// so the inverted-hull experiment extrudes crack-free even on hard-edged faceted low-poly parts!
        /// </summary>
        void BakeSmoothHullNormalsForCharacters()
        {
            var zoneChars = GameObject.Find("Zone1_Characters");
            if (zoneChars == null) return;
            foreach (var mf in zoneChars.GetComponentsInChildren<MeshFilter>(true))
            {
                var src = mf.sharedMesh;
                if (src == null || !src.isReadable) continue;
                if (mf.name.Contains("StudioFloor") || mf.name.Contains("RowDivider") || mf.name.Contains("ReservedTick") || mf.name.Contains("ContactShadow") || mf.name.Contains("FacePlate"))
                    continue;
                if (!smoothNormalMeshCache.TryGetValue(src, out var baked))
                {
                    baked = Instantiate(src);
                    baked.name = src.name + "_SmoothHull";
                    var verts = baked.vertices;
                    var norms = baked.normals;
                    if (norms == null || norms.Length != verts.Length)
                    {
                        baked.RecalculateNormals();
                        norms = baked.normals;
                    }
                    var acc = new Dictionary<Vector3Int, Vector3>(verts.Length);
                    for (int i = 0; i < verts.Length; i++)
                    {
                        var key = new Vector3Int(
                            Mathf.RoundToInt(verts[i].x * 2000f),
                            Mathf.RoundToInt(verts[i].y * 2000f),
                            Mathf.RoundToInt(verts[i].z * 2000f));
                        acc.TryGetValue(key, out var sum);
                        acc[key] = sum + norms[i];
                    }
                    var smooth = new List<Vector3>(verts.Length);
                    for (int i = 0; i < verts.Length; i++)
                    {
                        var key = new Vector3Int(
                            Mathf.RoundToInt(verts[i].x * 2000f),
                            Mathf.RoundToInt(verts[i].y * 2000f),
                            Mathf.RoundToInt(verts[i].z * 2000f));
                        var v = acc[key];
                        smooth.Add(v.sqrMagnitude > 1e-6f ? v.normalized : norms[i]);
                    }
                    baked.SetUVs(2, smooth);
                    smoothNormalMeshCache[src] = baked;
                }
                mf.sharedMesh = baked;
            }
        }

        void ApplyDensity(int idx)
        {
            densityIndex = idx;
            if (director == null) return;
            switch (idx)
            {
                case 0: // 32 px/m -> 640x360
                    director.resolutionPreset = PixelResolutionPreset.R640x360;
                    director.worldPixelsPerMeterOverride = 32f;
                    break;
                case 1: // 40 px/m -> 800x450
                    director.resolutionPreset = PixelResolutionPreset.R800x450;
                    director.worldPixelsPerMeterOverride = 40f;
                    break;
                case 2: // 48 px/m -> 960x540
                    director.resolutionPreset = PixelResolutionPreset.R1060x596;
                    director.worldPixelsPerMeterOverride = 48f;
                    break;
                case 3: // 53 px/m -> 1060x596 (Project Locked Default!)
                    director.resolutionPreset = PixelResolutionPreset.R1060x596;
                    director.worldPixelsPerMeterOverride = 0f;
                    break;
                default: // Native HD
                    director.resolutionPreset = PixelResolutionPreset.NativeHD;
                    director.worldPixelsPerMeterOverride = 0f;
                    break;
            }
        }

        void FocusZone(int idx)
        {
            zoneIndex = idx;
            if (director != null)
            {
                director.ResetOrbit();
                if (idx == 1)
                {
                    director.focus = characterCloseupFocus;
                    director.angle = PixelCameraAnglePreset.BattleCloseup;
                    director.SetZoom(PixelGrid.BattleZoom, instant: true);
                }
                else
                {
                    director.focus = idx == 0 ? characterZoneFocus : (idx == 2 ? fansZoneFocus : envZoneFocus);
                    director.angle = PixelCameraAnglePreset.ExploreOblique;
                    director.SetZoom(1f, instant: true);
                }
            }
            foreach (var update in refresh) update();
        }

        void ApplyCharacterOverrides()
        {
            for (int i = 0; i < chibiRigs.Count; i++)
            {
                chibiRigs[i].SetPoseOverride(poseOverride);
                chibiRigs[i].SetExpressionOverride(exprOverride);
            }
            foreach (var update in refresh) update();
        }

        void ApplyOutlineTuning()
        {
            if (director == null) return;
            director.settings.outerDilateOutline = outerOutline;
            director.settings.darkInternalCrease = internalMode == 3;
            director.settings.lineDarken = inkPreset == 0 ? 0.20f : (inkPreset == 1 ? 0.34f : 0.10f);
            director.settings.depthThreshold = outerOutline ? 0.18f : 0.14f;
            director.settings.angleZCutoff = outerOutline ? 0.30f : 0.62f;
            director.settings.angleZScale = outerOutline ? 4.0f : 1.6f;
            // At 53 px/m (1 px = 0.0189m): Fine = 0.0092m (~0.5px tight hull), Medium = 0.0172m (~0.9px crisp 1px hull)
            float hullScale = internalMode == 1 ? 1.15f : (internalMode == 2 ? 2.15f : 0f);
            Shader.SetGlobalFloat(LabHullScaleId, hullScale);
            foreach (var update in refresh) update();
        }

        void ApplyPreset(int i)
        {
            preset = i;
            ApplyDensity(i == 0 ? 4 : 3);
            director.projection = i == 0 ? PixelProjectionMode.Perspective : PixelProjectionMode.Orthographic;
            director.angle = zoneIndex == 1 ? PixelCameraAnglePreset.BattleCloseup : PixelCameraAnglePreset.ExploreOblique;
            director.orbit = PixelOrbitMode.Smooth;
            director.upscale = PixelUpscaleMode.SharpSubpixel;
            director.enableCameraSnap = director.enableSubpixelCompensation = i >= 2;
            objects = i >= 3; rotation = objects ? PixelRotationMode.Quantized16Dir : PixelRotationMode.Continuous;
            scale = objects ? PixelScaleMode.DiscreteLevels : PixelScaleMode.Continuous;
            fps = i >= 4 ? 12 : 60; solid = i != 0;
            shadow.snap = i == 5;
            director.rampSteps = director.shadowSteps = i == 5 ? 4 : 0;
            director.outline = i == 5 ? PixelOutlineMode.DepthAndCrease : PixelOutlineMode.Off;
            outerOutline = false;
            internalMode = 0;
            ApplyOutlineTuning();
            Apply();
        }

        void Apply()
        {
            foreach (var p in allPolicies)
            {
                if (!p) continue;
                p.positionMode = objects ? PixelPositionMode.SnapToCameraGrid : PixelPositionMode.Continuous;
                p.rotationMode = rotation;
                p.scaleMode = p.scaleMode == PixelScaleMode.Fixed ? PixelScaleMode.Fixed : scale;
            }
            foreach (var cat in allCats)
            {
                if (!cat) continue;
                cat.clock.fps = fps; cat.clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
                cat.SetSolid(solid);
            }
            foreach (var rig in chibiRigs) rig.SetClockFps(fps);
            foreach (var tt in turntables)
            {
                tt.clock.fps = fps;
                tt.clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            }
            foreach (var update in refresh) update();
            nextUpdate = 0;
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.hKey.wasPressedThisFrame) panel.gameObject.SetActive(!panel.gameObject.activeSelf);
                if (k.vKey.wasPressedThisFrame) FocusZone(0);
                if (k.bKey.wasPressedThisFrame) FocusZone(1);
                if (k.cKey.wasPressedThisFrame) FocusZone(2);
                if (k.nKey.wasPressedThisFrame) FocusZone(3);
                if (k.f7Key.wasPressedThisFrame)
                {
                    exprOverride = (exprOverride + 1) % 8;
                    ApplyCharacterOverrides();
                }
                for (int i = 0; i < 6; i++) if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) ApplyPreset(i);
            }
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + .12f;
            var v = director.VisibleSize;
            float ppm = director.WorldUnitsPerPixel > 0.0001f ? (1f / director.WorldUnitsPerPixel) : 40f;
            string styleTag = outerOutline ? "外扩8邻(旧)" : "内描边4邻";
            telemetry.text = $"{(preset < 0 ? "自定义" : Descriptions[preset])}   {v.x}×{v.y} ({ppm:F0} px/m)   {styleTag}   抽帧 {fps} FPS   {director.transform.eulerAngles.x:F0}°/{director.transform.eulerAngles.y:F0}°   [H]";
            foreach (var update in refresh) update();
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var t = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            t.SetParent(parent, false); return t;
        }

        Text Label(RectTransform parent, string value, int size)
        {
            var t = Rect("Label", parent);
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one; t.offsetMin = t.offsetMax = Vector2.zero;
            var label = t.gameObject.AddComponent<Text>();
            label.font = font; label.text = value; label.fontSize = size; label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false; return label;
        }

        void Group(string title)
        {
            var t = Rect(title, panel); t.sizeDelta = new Vector2(0, 15);
            var text = Label(t, title, 11); text.color = new Color(.57f, .91f, .82f); text.alignment = TextAnchor.MiddleLeft;
        }

        RectTransform Row()
        {
            var t = Rect("Options", panel); t.sizeDelta = new Vector2(0, 21);
            var group = t.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = 2; group.childControlWidth = true; group.childForceExpandWidth = true;
            return t;
        }

        void Button(RectTransform row, string title, Action action, Func<bool> active = null)
        {
            var t = Rect(title, row);
            var image = t.gameObject.AddComponent<Image>();
            var b = t.gameObject.AddComponent<UnityEngine.UI.Button>(); b.targetGraphic = image;
            b.onClick.AddListener(() => action()); Label(t, title, 11);
            refresh.Add(() => image.color = active != null && active() ? Active : Inactive);
        }

        void Choices(string[] labels, Action<int> choose, Func<int> selected)
        {
            var row = Row();
            for (int n = 0; n < labels.Length; n++)
            {
                int i = n;
                Button(row, labels[i], () => { preset = -1; choose(i); Apply(); }, () => selected() == i);
            }
        }

        void Toggle(RectTransform row, string title, Func<bool> read, Action<bool> set)
        {
            Button(row, title, () => { preset = -1; set(!read()); Apply(); }, read);
        }
    }
}
