using System;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>Helpers to build uGUI hierarchies from code (no prefabs or scene YAML needed).</summary>
    public static class UiKit
    {
        private static Font _font;

        public static readonly Color Bg = Hex("2b2430");
        public static readonly Color Panel = Hex("3a3140");
        public static readonly Color PanelLight = Hex("4a4052");
        public static readonly Color Accent = Hex("f2c14e");
        public static readonly Color TextColor = Hex("f4ece2");
        public static readonly Color TextDim = Hex("b9aebf");
        public static readonly Color Good = Hex("7fd06a");
        public static readonly Color Bad = Hex("e0566a");
        /// <summary>Red for text on dark panels (Bad itself is too dark to read there).</summary>
        public static readonly Color BadText = Hex("ff8f9c");
        public static readonly Color BtnColor = Hex("5b4e66");
        public static readonly Color BtnOffColor = Hex("443b4c");

        public static readonly Color[] RarityColors =
        {
            Hex("c8c2cc"), Hex("7fd06a"), Hex("6fb6ff"), Hex("d9a8ff"), Hex("ffb340"),
        };

        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                // OS fonts with Hangul coverage first; Unity's built-in font as last resort
                try
                {
                    _font = Font.CreateDynamicFontFromOSFont(new[]
                    {
                        "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "AppleGothic", "Noto Sans CJK KR",
                        "Noto Sans KR", "NanumGothic", "Segoe UI", "Arial",
                    }, 16);
                }
                catch (Exception) { _font = null; }
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static Color Hex(string hex)
        {
            int v = Convert.ToInt32(hex, 16);
            return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Anchor by fractions of the parent with pixel offsets.</summary>
        public static RectTransform Place(RectTransform rt, float minX, float minY, float maxX, float maxY,
            float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Fixed-size rect positioned relative to an anchor point.</summary>
        public static RectTransform PlaceAt(RectTransform rt, float ax, float ay, float x, float y, float w, float h, float pivotX = 0.5f, float pivotY = 0.5f)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(pivotX, pivotY);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        /// <summary>Hover help for a button: the text is rebuilt while shown, so costs and shortfalls stay current.</summary>
        public static void Tooltip(Component c, Func<string> text)
        {
            var t = c.gameObject.AddComponent<TooltipSource>();
            t.Text = text;
        }

        public static Image Image(string name, Transform parent, Color color, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static Text Text(string name, Transform parent, string text, int size = 14, TextAnchor align = TextAnchor.MiddleLeft, Color? color = null)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color ?? TextColor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            if (OutlineText) rt.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            return t;
        }

        /// <summary>Transparent mode: every label gets a dark outline so it reads on any desktop.</summary>
        public static bool OutlineText;

        public static Button Button(string name, Transform parent, string label, Action onClick, int size = 13, Color? color = null)
        {
            var img = Image(name, parent, color ?? BtnColor, true);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);
            b.colors = colors;
            var t = Text("Label", img.transform, label, size, TextAnchor.MiddleCenter);
            Place(t.rectTransform, 0, 0, 1, 1, 2, 0, 2, 0);
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        public static Text Label(Button b) { return b.GetComponentInChildren<Text>(); }

        public static void SetButton(Button b, string label, bool interactable)
        {
            var t = Label(b);
            if (t != null && t.text != label) t.text = label;
            if (b.interactable != interactable) b.interactable = interactable;
        }

        /// <summary>Vertical scroll list. Returns the content transform to add rows to.</summary>
        public static RectTransform ScrollList(string name, Transform parent, out ScrollRect scroll, float spacing = 3)
        {
            var root = Image(name, parent, WithAlpha(Bg, 0.35f), true);
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24;

            var viewport = Rect("Viewport", root.transform);
            Place(viewport, 0, 0, 1, 1, 1, 1, 1, 1);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = new Vector2(0, 0);
            content.offsetMax = new Vector2(0, 0);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.padding = new RectOffset(1, 1, 1, 1);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>A fixed-height row for use inside layout groups.</summary>
        public static RectTransform Row(string name, Transform parent, float height, Color? color = null)
        {
            var img = Image(name, parent, color ?? Panel, false);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return img.rectTransform;
        }

        public static Image Icon(string name, Transform parent, string spriteKey, float scale)
        {
            var img = Image(name, parent, Color.white);
            var sp = SpriteFactory.Get(spriteKey);
            img.sprite = sp;
            if (sp != null) img.rectTransform.sizeDelta = new Vector2(sp.rect.width * scale, sp.rect.height * scale);
            return img;
        }

        /// <summary>Horizontal bar: returns the fill image (resize with SetFill).</summary>
        public static Image Bar(string name, Transform parent, Color back, Color fill)
        {
            var bg = Image(name, parent, back);
            var f = Image("Fill", bg.transform, fill);
            Place(f.rectTransform, 0, 0, 1, 1);
            return f;
        }

        public static void SetFill(Image fill, float frac)
        {
            frac = Mathf.Clamp01(frac);
            var rt = fill.rectTransform;
            if (Mathf.Abs(rt.anchorMax.x - frac) > 0.001f) rt.anchorMax = new Vector2(frac, 1);
        }

        public static void SetText(Text t, string s)
        {
            if (t != null && t.text != s) t.text = s;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static string Rich(string s, Color c)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + s + "</color>";
        }

        public static string RarityName(Rarity r) { return Rich(Loc.Get("rarity_" + (int)r), RarityColors[(int)r]); }
    }
}
