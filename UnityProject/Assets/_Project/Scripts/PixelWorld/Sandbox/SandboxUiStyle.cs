using System;
using UnityEngine;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Minimal flat neutral gray-slate UI factory adhering strictly to UI_Architecture_And_DebugFallback_Spec v1.0.
    /// </summary>
    public static class SandboxUiStyle
    {
        public static readonly Color BackdropOverlay = new Color(0.039f, 0.043f, 0.051f, 0.72f); // #0A0B0D a=0.72
        public static readonly Color WindowBg        = new Color(0.118f, 0.125f, 0.141f, 0.96f); // #1E2024 a=0.96
        public static readonly Color CardBg          = new Color(0.153f, 0.165f, 0.188f, 0.96f); // #272A30 a=0.96
        public static readonly Color BorderColor     = new Color(0.294f, 0.314f, 0.353f, 1.00f); // #4B505A
        public static readonly Color ButtonNormal    = new Color(0.227f, 0.247f, 0.282f, 1.00f); // #3A3F48
        public static readonly Color ButtonText      = new Color(0.925f, 0.933f, 0.949f, 1.00f); // #ECEEF2
        public static readonly Color ActiveBg        = new Color(0.784f, 0.804f, 0.839f, 1.00f); // #C8CDD6
        public static readonly Color ActiveText      = new Color(0.082f, 0.090f, 0.102f, 1.00f); // #15171A
        public static readonly Color DisabledBg      = new Color(0.125f, 0.133f, 0.153f, 1.00f); // #202227
        public static readonly Color DisabledText    = new Color(0.447f, 0.471f, 0.510f, 1.00f); // #727882
        public static readonly Color MutedText       = new Color(0.678f, 0.706f, 0.749f, 1.00f);
        public static readonly Color SemanticGood    = new Color(0.353f, 0.659f, 0.431f, 1.00f); // #5AA86E
        public static readonly Color SemanticInfo    = new Color(0.357f, 0.608f, 0.835f, 1.00f); // #5B9BD5
        public static readonly Color SemanticDanger  = new Color(0.722f, 0.353f, 0.376f, 1.00f); // #B85A60

        private static Sprite _borderSprite;

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static UnityEngine.UI.Image AddPanelBackground(RectTransform target, Color fillColor, bool withBorder = true, bool raycastTarget = true)
        {
            var img = target.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = fillColor;
            img.raycastTarget = raycastTarget;
            if (withBorder)
                AddBorderFrame(target, BorderColor);
            return img;
        }

        public static void AddBorderFrame(RectTransform target, Color color)
        {
            var borderRt = CreateRect("Border1px", target);
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            var borderImg = borderRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = GetOrCreate1PxBorderSprite();
            borderImg.type = UnityEngine.UI.Image.Type.Sliced;
            borderImg.fillCenter = false;
            borderImg.color = color;
            borderImg.raycastTarget = false;
        }

        public static UnityEngine.UI.Text CreateLabel(
            RectTransform parent,
            Font font,
            string text,
            int fontSize = 11,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            Color? color = null)
        {
            var t = CreateRect("Label", parent);
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = new Vector2(4f, 0f);
            t.offsetMax = new Vector2(-4f, 0f);
            var lbl = t.gameObject.AddComponent<UnityEngine.UI.Text>();
            lbl.font = font;
            lbl.text = text ?? string.Empty;
            lbl.fontSize = fontSize;
            lbl.alignment = alignment;
            lbl.color = color ?? ButtonText;
            lbl.raycastTarget = false;
            lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
            lbl.verticalOverflow = VerticalWrapMode.Truncate;
            return lbl;
        }

        public static RectTransform CreateRow(Transform parent, string name = "Row", float height = 22f, float spacing = 3f)
        {
            var row = CreateRect(name, parent);
            row.sizeDelta = new Vector2(0f, height);
            var hlg = row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;
            var le = row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return row;
        }

        public static UnityEngine.UI.Text CreateSectionHeader(Transform parent, Font font, string title, float height = 16f)
        {
            var rt = CreateRect("Header_" + title, parent);
            rt.sizeDelta = new Vector2(0f, height);
            var le = rt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            var lbl = CreateLabel(rt, font, title, 10, TextAnchor.MiddleLeft, MutedText);
            return lbl;
        }

        public static UnityEngine.UI.Button CreateButton(
            Transform parent,
            Font font,
            string text,
            Action onClick,
            out UnityEngine.UI.Image bgImage,
            out UnityEngine.UI.Text label,
            int fontSize = 11,
            float fixedWidth = -1f,
            bool withBorder = true)
        {
            var rt = CreateRect("Btn_" + text, parent);
            bgImage = AddPanelBackground(rt, ButtonNormal, withBorder, raycastTarget: true);
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bgImage;
            btn.transition = Selectable.Transition.None;
            if (onClick != null)
                btn.onClick.AddListener(() => onClick());

            label = CreateLabel(rt, font, text, fontSize, TextAnchor.MiddleCenter, ButtonText);

            if (fixedWidth > 0f)
            {
                var le = rt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                le.minWidth = fixedWidth;
                le.preferredWidth = fixedWidth;
                le.flexibleWidth = 0f;
            }
            return btn;
        }

        public static void SetButtonVisualState(
            UnityEngine.UI.Image bg,
            UnityEngine.UI.Text label,
            bool active,
            bool danger = false,
            bool disabled = false)
        {
            if (bg == null || label == null)
                return;

            if (disabled)
            {
                bg.color = DisabledBg;
                label.color = DisabledText;
            }
            else if (active)
            {
                bg.color = ActiveBg;
                label.color = ActiveText;
            }
            else if (danger)
            {
                bg.color = SemanticDanger;
                label.color = ButtonText;
            }
            else
            {
                bg.color = ButtonNormal;
                label.color = ButtonText;
            }
        }

        public static UnityEngine.UI.InputField CreateInputField(
            Transform parent,
            Font font,
            string placeholderText,
            int fontSize = 11,
            bool multiline = false)
        {
            var rt = CreateRect("InputField", parent);
            AddPanelBackground(rt, CardBg, withBorder: true, raycastTarget: true);

            var textRt = CreateRect("Text", rt);
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(6f, 3f);
            textRt.offsetMax = new Vector2(-6f, -3f);
            var textComp = textRt.gameObject.AddComponent<UnityEngine.UI.Text>();
            textComp.font = font;
            textComp.fontSize = fontSize;
            textComp.color = ButtonText;
            textComp.supportRichText = false;
            textComp.alignment = multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;

            var phRt = CreateRect("Placeholder", rt);
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.offsetMin = new Vector2(6f, 3f);
            phRt.offsetMax = new Vector2(-6f, -3f);
            var phComp = phRt.gameObject.AddComponent<UnityEngine.UI.Text>();
            phComp.font = font;
            phComp.fontSize = fontSize;
            phComp.color = DisabledText;
            phComp.text = placeholderText ?? string.Empty;
            phComp.alignment = multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            phComp.raycastTarget = false;

            var input = rt.gameObject.AddComponent<UnityEngine.UI.InputField>();
            input.textComponent = textComp;
            input.placeholder = phComp;
            input.lineType = multiline
                ? UnityEngine.UI.InputField.LineType.MultiLineNewline
                : UnityEngine.UI.InputField.LineType.SingleLine;
            return input;
        }

        public static RectTransform CreateVerticalScrollView(
            Transform parent,
            out UnityEngine.UI.ScrollRect scrollRect,
            out RectTransform content,
            Color? bgColor = null)
        {
            var scrollGo = CreateRect("ScrollView", parent);
            AddPanelBackground(scrollGo, bgColor ?? CardBg, withBorder: true, raycastTarget: true);

            scrollRect = scrollGo.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 28f;

            var viewport = CreateRect("Viewport", scrollGo);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(3f, 3f);
            viewport.offsetMax = new Vector2(-3f, -3f);
            var vpImg = viewport.gameObject.AddComponent<UnityEngine.UI.Image>();
            vpImg.color = Color.white;
            var vpMask = viewport.gameObject.AddComponent<UnityEngine.UI.Mask>();
            vpMask.showMaskGraphic = false;

            content = CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var vlg = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.padding = new RectOffset(3, 3, 3, 3);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;

            var csf = content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            csf.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = content;
            return scrollGo;
        }

        private static Sprite GetOrCreate1PxBorderSprite()
        {
            if (_borderSprite != null)
                return _borderSprite;

            const int s = 8;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = "Tex_SandboxUi1PxBorder",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[s * s];
            var white = new Color32(255, 255, 255, 255);
            var clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool edge = x == 0 || y == 0 || x == s - 1 || y == s - 1;
                    pixels[y * s + x] = edge ? white : clear;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            _borderSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, s, s),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect,
                new Vector4(1f, 1f, 1f, 1f));
            return _borderSprite;
        }
    }
}
