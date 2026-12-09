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
        static readonly string[] Presets = { "原版高清透视", "实验A 无对齐", "实验B 相机补偿", "实验C 物体策略", "实验D 主体抽帧", "实验E 完全体" };
        static readonly string[] Descriptions = {
            "原版高清透视 (Baseline)", "实验A 640×360 无对齐 · 蠕动对照",
            "实验B 相机吸附与亚像素补偿", "实验C 物体吸附、旋转量化与离散缩放",
            "实验D 宇宙猫 12 FPS 抽帧", "实验E 完全体 · 1px 轮廓与4阶光影"
        };
        readonly List<Action> refresh = new List<Action>();
        RectTransform panel, canvasRect;
        Camera presentation;
        Text telemetry;
        int preset, fps;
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
            presentation = screen.GetComponent<Camera>();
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
            panel.anchoredPosition = new Vector2(-8,-40);
            panel.sizeDelta = new Vector2(252,0);
            panel.gameObject.AddComponent<Image>().color = Panel;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8,8,6,8);
            layout.spacing = 3; layout.childControlHeight = false; layout.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Group("实验预设   ·   H 收起");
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
            Choices(new[]{"480×270","640×360","854×480","原生HD"},i=>director.resolutionPreset=(PixelResolutionPreset)i,()=> (int)director.resolutionPreset);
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
            Choices(new[]{"连续旋转","猫8向","猫16向"},i=>rotation=(PixelRotationMode)i,()=>(int)rotation);
            var scaleRow=Row(); Toggle(scaleRow,"猫离散缩放",()=>scale==PixelScaleMode.DiscreteLevels,v=>scale=v?PixelScaleMode.DiscreteLevels:PixelScaleMode.Continuous);
            Group("宇宙猫动画");
            int[] rates={60,15,12,10,8};
            Choices(new[]{"60","15","12","10","8 FPS"},i=>fps=rates[i],()=>Array.IndexOf(rates,fps));
            Choices(new[]{"实心1px轮廓","原版半透果冻"},i=>solid=i==0,()=>solid?0:1);
            Group("轮廓与光影");
            Choices(new[]{"轮廓关","仅深度","深度+折角"},i=>director.outline=(PixelOutlineMode)i,()=>(int)director.outline);
            Choices(new[]{"Toon 关","3阶","4阶"},i=>director.shadowSteps=director.rampSteps=i==0?0:i+2,()=>Mathf.Max(0,director.rampSteps-2));
            Toggle(Row(),"阴影吸附",()=>shadow.snap,v=>shadow.snap=v);
            ApplyPreset(5);
        }
        void ApplyPreset(int i)
        {
            preset=i;
            director.resolutionPreset=i==0?PixelResolutionPreset.NativeHD:PixelResolutionPreset.R640x360;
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
                p.positionMode=objects?PixelPositionMode.SnapToCameraGrid:PixelPositionMode.Continuous;
                p.rotationMode=rotation; p.scaleMode=scale;
            }
            foreach (var cat in cats)
            {
                cat.clock.fps=fps; cat.clock.timeMode=fps==60?PixelTimeMode.Continuous:PixelTimeMode.SampleHold;
                cat.SetSolid(solid);
            }
            presentation.enabled=director.LowResolution;
            foreach (var update in refresh) update();
            nextUpdate=0;
        }
        void Update()
        {
            var k=Keyboard.current;
            if (k!=null)
            {
                if (k.hKey.wasPressedThisFrame) panel.gameObject.SetActive(!panel.gameObject.activeSelf);
                for(int i=0;i<6;i++) if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) ApplyPreset(i);
            }
        }
        void LateUpdate()
        {
            if(Time.unscaledTime<nextUpdate) return;
            nextUpdate=Time.unscaledTime+.12f;
            var v=director.VisibleSize;
            float magnification=Mathf.Min(Screen.width/(float)Mathf.Max(1,v.x),Screen.height/(float)Mathf.Max(1,v.y));
            telemetry.text=$"{(preset<0?"自定义":Descriptions[preset])}    {v.x}×{v.y}   {magnification:F2}×    t {director.WorldUnitsPerPixel:F4} m/px    猫 {fps} FPS    {director.projection}    {director.transform.eulerAngles.x:F0}° / {director.transform.eulerAngles.y:F1}°    [H]";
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
            var t=Rect(title,panel); t.sizeDelta=new Vector2(0,20);
            var text=Label(t,title,14); text.color=new Color(.57f,.91f,.82f); text.alignment=TextAnchor.MiddleLeft;
        }
        RectTransform Row()
        {
            var t=Rect("Options",panel); t.sizeDelta=new Vector2(0,24);
            var group=t.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing=2; group.childControlWidth=true; group.childForceExpandWidth=true;
            return t;
        }
        void Button(RectTransform row,string title,Action action,Func<bool> active=null)
        {
            var t=Rect(title,row);
            var image=t.gameObject.AddComponent<Image>();
            var b=t.gameObject.AddComponent<UnityEngine.UI.Button>(); b.targetGraphic=image;
            b.onClick.AddListener(()=>action()); Label(t,title,13);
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
