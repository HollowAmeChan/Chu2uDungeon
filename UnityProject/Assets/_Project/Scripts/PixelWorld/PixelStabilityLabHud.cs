using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld
{
    public sealed class PixelStabilityLabHud : MonoBehaviour
    {
        public PixelCameraDirector director;
        public DirectionalShadowSnapper shadow;
        public Font font;
        public CosmicCatPixelMotion[] cats;
        public PixelPolicyNode[] policies;
        public Vector3 characterBayFocus = new Vector3(1.1f, 0.2f, 24f);
        public Vector3 characterCloseupFocus = new Vector3(-2.15f, 0.48f, 24f);
        public Vector3 catBayFocus = Vector3.zero;
        public bool startAtCharacterBay = true;
        static readonly string[] Presets = { "原版高清透视", "实验A 无对齐", "实验B 相机补偿", "实验C 物体策略", "实验D 主体抽帧", "实验E 完全体" };
        static readonly string[] Descriptions = {
            "原版高清透视 (Baseline)", "实验A 800×450 无对齐 · 蠕动对照",
            "实验B 相机吸附与亚像素补偿", "实验C 物体吸附、旋转量化与离散缩放",
            "实验D 12 FPS 同步抽帧", "实验E 完全体 · 800×450 1px轮廓+4阶光影"
        };
        readonly List<Action> refresh = new List<Action>();
        readonly List<IPixelChibiRig> chibiRigs = new List<IPixelChibiRig>();
        readonly List<PixelCharacterTurntable> turntables = new List<PixelCharacterTurntable>();
        RectTransform panel, canvasRect;
        Text telemetry;
        int preset, fps, bayIndex, poseOverride = -1, exprOverride = -1, inkPreset, depthPreset;
        bool objects, solid;
        PixelRotationMode rotation;
        PixelScaleMode scale;
        float nextUpdate;
        static readonly Color Panel = new Color(.055f,.08f,.12f,.95f);
        static readonly Color Active = new Color(.09f,.44f,.39f);
        static readonly Color Inactive = new Color(.15f,.19f,.23f);

        void Awake()
        {
            var canvas = new GameObject("Native HD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform,false);
            canvasRect = (RectTransform)canvas.transform;
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            scaler.matchWidthOrHeight = 1;
            var screen = new GameObject("Presentation camera",typeof(Camera));
            screen.transform.SetParent(transform,false);
            var presentation = screen.GetComponent<Camera>();
            presentation.clearFlags = CameraClearFlags.SolidColor;
            presentation.backgroundColor = Color.black;
            presentation.cullingMask = 0;
            var view = Rect("World viewport",canvasRect);
            view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
            view.offsetMin = view.offsetMax = Vector2.zero;
            director.displayTarget = view.gameObject.AddComponent<RawImage>();
            director.displayTarget.raycastTarget = false;
            var aspect = view.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 16f/9;
            if (!EventSystem.current)
            {
                var events = new GameObject("Lab input",typeof(EventSystem),typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform,false);
            }
            var bar = Rect("Telemetry",canvasRect);
            bar.anchorMin = new Vector2(0,1); bar.anchorMax = Vector2.one;
            bar.pivot = Vector2.up; bar.sizeDelta = new Vector2(0,32);
            bar.gameObject.AddComponent<Image>().color = Panel;
            telemetry = Label(bar,"",16);
            panel = Rect("Controls",canvasRect);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-8,-36);
            panel.sizeDelta = new Vector2(268,0);
            panel.gameObject.AddComponent<Image>().color = Panel;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6,6,4,6);
            layout.spacing = 2; layout.childControlHeight = false; layout.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Group("展区切换  ·  [V] 全景  [B] 特写  [C] 猫区  [H] 隐");
            var bayRow = Row();
            Button(bayRow, "角色全景 [V]", () => FocusBay(1), () => bayIndex == 1);
            Button(bayRow, "特写对比 [B]", () => FocusBay(2), () => bayIndex == 2);
            Button(bayRow, "宇宙猫 [C]", () => FocusBay(0), () => bayIndex == 0);
            Group("实验预设");
            for (int row=0; row<3; row++)
            {
                var line = Row();
                for (int col=0; col<2; col++)
                {
                    int i=row*2+col;
                    Button(line,(i+1)+" "+Presets[i],()=>ApplyPreset(i),()=>preset==i);
                }
            }
            Group("相机与显示");
            Choices(new[]{"480","640","800","854","HD"},i=>director.resolutionPreset=(PixelResolutionPreset)i,()=> (int)director.resolutionPreset);
            Choices(new[]{"正交","透视"},i=>director.projection=(PixelProjectionMode)i,()=> (int)director.projection);
            var angleA=Row(); var angleB=Row();
            string[] views={"探索 34°/14°","战斗特写","等距 35°/45°","正斜 45°/0°"};
            for (int n=0;n<views.Length;n++)
            {
                var viewAngle=(PixelCameraAnglePreset)n;
                Button(n<2?angleA:angleB,views[n],()=>{preset=-1; director.angle=viewAngle; Apply();},()=>director.angle==viewAngle);
            }
            Choices(new[]{"平滑","8向 45°","16向 22.5°"},i=>director.orbit=(PixelOrbitMode)i,()=> (int)director.orbit);
            var turn=Row(); Button(turn,"Q 左转",()=>director.Turn(-1)); Button(turn,"E 右转",()=>director.Turn(1));
            Choices(new[]{"Sharp 亚像素","Point 亚像素","纯 Point"},i=>director.upscale=(PixelUpscaleMode)i,()=> (int)director.upscale);
            Group("像素策略");
            var align=Row();
            Toggle(align,"相机吸附",()=>director.enableCameraSnap,v=>director.enableCameraSnap=v);
            Toggle(align,"亚像素补偿",()=>director.enableSubpixelCompensation,v=>director.enableSubpixelCompensation=v);
            var move=Row(); Toggle(move,"物体吸附",()=>objects,v=>objects=v);
            Toggle(move,"自动慢移 [P]",()=>director.autoPan,v=>director.autoPan=v);
            Choices(new[]{"连续旋转","8向","16向"},i=>rotation=(PixelRotationMode)i,()=>(int)rotation);
            var scaleRow=Row(); Toggle(scaleRow,"离散缩放",()=>scale==PixelScaleMode.DiscreteLevels,v=>scale=v?PixelScaleMode.DiscreteLevels:PixelScaleMode.Continuous);
            Group("动画与角色调试（[F7] 切表情）");
            int[] rates={60,15,12,10,8};
            Choices(new[]{"60","15","12","10","8 FPS"},i=>fps=rates[i],()=>Array.IndexOf(rates,fps));
            Choices(new[]{"实心1px轮廓","原版半透果冻"},i=>solid=i==0,()=>solid?0:1);
            Choices(new[]{"各自","站立","走步","欢呼","战姿"},i=>{poseOverride=i-1; ApplyCharacterOverrides();},()=>poseOverride+1);
            var expA=Row(); var expB=Row();
            string[] expLabels={"原设","眨眼","开心","战斗","惊讶","受伤","困倦","得意"};
            for(int n=0;n<expLabels.Length;n++)
            {
                int idx=n;
                Button(n<4?expA:expB,expLabels[n],()=>{exprOverride=idx; ApplyCharacterOverrides();},()=>exprOverride==idx);
            }
            Group("轮廓与光影（可实时对比参数）");
            Choices(new[]{"轮廓关","仅深度","深度+折角"},i=>director.outline=(PixelOutlineMode)i,()=>(int)director.outline);
            Choices(new[]{"墨原0.52","深墨0.30","极深0.16"},i=>{inkPreset=i; ApplyOutlineTuning();},()=>inkPreset);
            Choices(new[]{"阈0.18","敏0.10","极敏0.05"},i=>{depthPreset=i; ApplyOutlineTuning();},()=>depthPreset);
            Choices(new[]{"Toon 关","3阶","4阶"},i=>director.shadowSteps=director.rampSteps=i==0?0:i+2,()=>Mathf.Max(0,director.rampSteps-2));
            Toggle(Row(),"阴影吸附",()=>shadow.snap,v=>shadow.snap=v);
            DiscoverSceneCharacterRigs();
            ApplyPreset(5);
            FocusBay(startAtCharacterBay ? 1 : 0);
        }
        void DiscoverSceneCharacterRigs()
        {
            chibiRigs.Clear();
            turntables.Clear();
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb is IPixelChibiRig rig) chibiRigs.Add(rig);
                else if (mb is PixelCharacterTurntable tt) turntables.Add(tt);
            }
            if (director != null)
            {
                var mgr = director.GetComponent<PixelTransformManager>();
                if (mgr != null) mgr.includeSceneNodes = true;
            }
        }
        void FocusBay(int idx)
        {
            bayIndex = idx;
            if (director != null)
            {
                director.ResetOrbit();
                if (idx == 2)
                {
                    director.focus = characterCloseupFocus;
                    director.angle = PixelCameraAnglePreset.BattleCloseup;
                    director.SetZoom(PixelGrid.BattleZoom);
                }
                else
                {
                    director.focus = idx == 1 ? characterBayFocus : catBayFocus;
                    director.angle = PixelCameraAnglePreset.ExploreOblique;
                    director.SetZoom(1f);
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
            director.settings.lineDarken = inkPreset == 0 ? 0.52f : (inkPreset == 1 ? 0.30f : 0.16f);
            director.settings.depthThreshold = depthPreset == 0 ? 0.18f : (depthPreset == 1 ? 0.10f : 0.05f);
            director.settings.angleZScale = depthPreset == 0 ? 4.0f : (depthPreset == 1 ? 1.5f : 0.5f);
            foreach (var update in refresh) update();
        }
        void ApplyPreset(int i)
        {
            preset=i;
            director.resolutionPreset=i==0?PixelResolutionPreset.NativeHD:PixelResolutionPreset.R800x450;
            director.projection=i==0?PixelProjectionMode.Perspective:PixelProjectionMode.Orthographic;
            director.angle=PixelCameraAnglePreset.ExploreOblique;
            director.orbit=PixelOrbitMode.Smooth;
            director.upscale=PixelUpscaleMode.SharpSubpixel;
            director.enableCameraSnap=director.enableSubpixelCompensation=i>=2;
            objects=i>=3; rotation=objects?PixelRotationMode.Quantized16Dir:PixelRotationMode.Continuous;
            scale=objects?PixelScaleMode.DiscreteLevels:PixelScaleMode.Continuous;
            fps=i>=4?12:60; solid=i!=0;
            shadow.snap=i==5;
            director.rampSteps=director.shadowSteps=i==5?4:0;
            director.outline=i==5?PixelOutlineMode.DepthAndCrease:PixelOutlineMode.Off;
            Apply();
        }
        void Apply()
        {
            foreach (var p in policies)
            {
                if (!p) continue;
                p.positionMode=objects?PixelPositionMode.SnapToCameraGrid:PixelPositionMode.Continuous;
                p.rotationMode=rotation; p.scaleMode=scale;
            }
            foreach (var cat in cats)
            {
                if (!cat) continue;
                cat.clock.fps=fps; cat.clock.timeMode=fps==60?PixelTimeMode.Continuous:PixelTimeMode.SampleHold;
                cat.SetSolid(solid);
            }
            foreach (var rig in chibiRigs) rig.SetClockFps(fps);
            foreach (var tt in turntables)
            {
                tt.clock.fps = fps;
                tt.clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            }
            foreach (var update in refresh) update();
            nextUpdate=0;
        }
        void Update()
        {
            var k=Keyboard.current;
            if (k!=null)
            {
                if (k.hKey.wasPressedThisFrame) panel.gameObject.SetActive(!panel.gameObject.activeSelf);
                if (k.vKey.wasPressedThisFrame) FocusBay(1);
                if (k.bKey.wasPressedThisFrame) FocusBay(2);
                if (k.cKey.wasPressedThisFrame) FocusBay(0);
                if (k.f7Key.wasPressedThisFrame)
                {
                    exprOverride = (exprOverride + 1) % 8;
                    ApplyCharacterOverrides();
                }
                for(int i=0;i<6;i++) if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) ApplyPreset(i);
            }
        }
        void LateUpdate()
        {
            if(Time.unscaledTime<nextUpdate) return;
            nextUpdate=Time.unscaledTime+.12f;
            var v=director.VisibleSize;
            float magnification=Mathf.Min(Screen.width/(float)Mathf.Max(1,v.x),Screen.height/(float)Mathf.Max(1,v.y));
            telemetry.text=$"{(preset<0?"自定义":Descriptions[preset])}    {v.x}×{v.y}   {magnification:F2}×    t {director.WorldUnitsPerPixel:F4} m/px    抽帧 {fps} FPS    {director.projection}    {director.transform.eulerAngles.x:F0}° / {director.transform.eulerAngles.y:F1}°    [H]";
            foreach (var update in refresh) update();
        }
        static RectTransform Rect(string name,Transform parent)
        {
            var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            t.SetParent(parent,false); return t;
        }
        Text Label(RectTransform parent,string value,int size)
        {
            var t=Rect("Label",parent);
            t.anchorMin=Vector2.zero; t.anchorMax=Vector2.one; t.offsetMin=t.offsetMax=Vector2.zero;
            var label=t.gameObject.AddComponent<Text>();
            label.font=font; label.text=value; label.fontSize=size; label.alignment=TextAnchor.MiddleCenter;
            label.raycastTarget=false; return label;
        }
        void Group(string title)
        {
            var t=Rect(title,panel); t.sizeDelta=new Vector2(0,16);
            var text=Label(t,title,12); text.color=new Color(.57f,.91f,.82f); text.alignment=TextAnchor.MiddleLeft;
        }
        RectTransform Row()
        {
            var t=Rect("Options",panel); t.sizeDelta=new Vector2(0,21);
            var group=t.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing=2; group.childControlWidth=true; group.childForceExpandWidth=true;
            return t;
        }
        void Button(RectTransform row,string title,Action action,Func<bool> active=null)
        {
            var t=Rect(title,row);
            var image=t.gameObject.AddComponent<Image>();
            var b=t.gameObject.AddComponent<UnityEngine.UI.Button>(); b.targetGraphic=image;
            b.onClick.AddListener(()=>action()); Label(t,title,12);
            refresh.Add(()=>image.color=active!=null && active()?Active:Inactive);
        }
        void Choices(string[] labels,Action<int> choose,Func<int> selected)
        {
            var row=Row();
            for(int n=0;n<labels.Length;n++)
            {
                int i=n;
                Button(row,labels[i],()=>{preset=-1; choose(i); Apply();},()=>selected()==i);
            }
        }
        void Toggle(RectTransform row,string title,Func<bool> read,Action<bool> set)
        {
            Button(row,title,()=>{preset=-1; set(!read()); Apply();},read);
        }
    }
}
