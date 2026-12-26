using System;
using System.Collections.Generic;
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
        /// <summary>Text on C's parchment (cards, bubbles): dark brown.</summary>
        public static readonly Color InkText = Hex("3a2420");

        /// <summary>Rich text written for dark panels, recoloured for parchment: the light accent colours become dark ones.</summary>
        public static string OnParchment(string rich)
        {
            if (string.IsNullOrEmpty(rich)) return rich;
            rich = rich.Replace("#F2C14E", "#9A5B12").Replace("#7FD06A", "#3F7A2A").Replace("#FF8F9C", "#A8323F").Replace("#B9AEBF", "#6B5A55")
                .Replace("#F4ECE2", "#3A2420").Replace("#6FB6FF", "#2F6FA8").Replace("#C8C2CC", "#6B6570").Replace("#D9A8FF", "#7A3FB0").Replace("#FFB340", "#A35A00");
            // any other light colour (tags, keywords from the other screens): darkened until it reads on parchment
            return System.Text.RegularExpressions.Regex.Replace(rich, "#([0-9A-Fa-f]{6})", m =>
            {
                int v = Convert.ToInt32(m.Groups[1].Value, 16);
                float r = ((v >> 16) & 255) / 255f, g = ((v >> 8) & 255) / 255f, b = (v & 255) / 255f;
                float lum = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                if (lum <= 0.3f) return m.Value;
                float k = 0.3f / lum;
                return "#" + ColorUtility.ToHtmlStringRGB(new Color(r * k, g * k, b * k));
            });
        }

        public static readonly Color[] RarityColors =
        {
            Hex("c8c2cc"), Hex("7fd06a"), Hex("6fb6ff"), Hex("d9a8ff"), Hex("ffb340"),
        };

        /// <summary>Body font: Galmuri11 (C, OFL) — a pixel font; OS fonts only if it is missing.</summary>
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                LoadFaces();
                for (int i = 0; i < _faces.Length; i++) if (_faces[i].Px == 12 && _faces[i].Font != null) return _font = _faces[i].Font;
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

        // ---- pixel font sizing (user 12-17 #7, 12-18 #1): a pixel font is only sharp at whole multiples of its design
        // size, and what counts is the size on screen = font size x the canvas scale (UI zoom x text size). So each label
        // remembers the size it asked for, and gets the face (Galmuri9 = 10 px, Galmuri11 = 12 px, any other Galmuri that
        // is added) and font size whose on-screen size is a sharp one closest to it (within 25%; else the asked size).
        private struct Face { public string Res; public int Px; public Font Font; }
        private static Face[] _faces;
        private static readonly Dictionary<Text, int> _asked = new Dictionary<Text, int>();
        /// <summary>Screen px per canvas unit for the canvas a transform lives on (UiRoot sets it: the strip vs the text-size canvas).</summary>
        public static Func<Transform, float> CanvasScaleOf = t => 1f;

        private static void LoadFaces()
        {
            if (_faces != null) return;
            _faces = new[]
            {
                new Face { Res = "Fonts/Galmuri11", Px = 12 }, new Face { Res = "Fonts/Galmuri9", Px = 10 },
                new Face { Res = "Fonts/Galmuri7", Px = 8 }, new Face { Res = "Fonts/Galmuri14", Px = 15 },
            };
            for (int i = 0; i < _faces.Length; i++)
            {
                try { _faces[i].Font = Resources.Load<Font>(_faces[i].Res); } catch (Exception) { _faces[i].Font = null; }
            }
            Font.textureRebuilt += PointFilter;
        }

        /// <summary>Glyph atlases of the pixel faces are sampled without smoothing (the atlas is rebuilt as new glyphs appear).</summary>
        private static void PointFilter(Font f)
        {
            if (f == null || f.material == null || f.material.mainTexture == null) return;
            for (int i = 0; i < _faces.Length; i++)
                if (_faces[i].Font == f) { f.material.mainTexture.filterMode = FilterMode.Point; return; }
        }

        /// <summary>Change a label's size the pixel-font way (use this instead of setting fontSize).</summary>
        public static void SetFontSize(Text t, int size)
        {
            if (t == null) return;
            Remember(t, size);
            FitFont(t, size);
        }

        /// <summary>Pick the face and font size for a label so its on-screen size is sharp (see above).</summary>
        public static void FitFont(Text t, int asked)
        {
            LoadFaces();
            float k = CanvasScaleOf != null ? CanvasScaleOf(t.transform) : 1f;
            if (k <= 0) k = 1;
            float target = asked * k, bestErr = float.MaxValue;
            Font best = null;
            int bestSize = asked, bestPx = 0;
            for (int i = 0; i < _faces.Length; i++)
            {
                if (_faces[i].Font == null) continue;
                for (int m = 1; m <= 8; m++)
                {
                    int c = _faces[i].Px * m;
                    float fs = c / k;
                    int ifs = Mathf.RoundToInt(fs);
                    if (ifs < 4 || Mathf.Abs(fs - ifs) > 0.02f) continue;
                    float err = Mathf.Abs(c - target) / target;
                    if (err < bestErr - 0.0001f || (Mathf.Abs(err - bestErr) <= 0.0001f && c > bestPx))
                    {
                        bestErr = err; best = _faces[i].Font; bestSize = ifs; bestPx = c;
                    }
                }
            }
            if (best != null && bestErr <= 0.25f) { t.font = best; t.fontSize = bestSize; }
            else { t.font = Font; t.fontSize = asked; }
        }

        private static int _sincePrune;
        private static void Remember(Text t, int size)
        {
            _asked[t] = size;
            if (++_sincePrune < 128) return; // floating numbers come and go: forget destroyed labels now and then
            _sincePrune = 0;
            var dead = new List<Text>();
            foreach (var kv in _asked) if (!kv.Key) dead.Add(kv.Key);
            for (int i = 0; i < dead.Count; i++) _asked.Remove(dead[i]);
            PruneIcons();
            foreach (var kv in _iconAsked) FitIcon(kv.Key, kv.Value);
        }

        /// <summary>After a canvas scale changed (UI zoom, text size): every label picks its face again.</summary>
        public static void RefitFonts()
        {
            var dead = new List<Text>();
            foreach (var kv in _asked)
            {
                if (!kv.Key) { dead.Add(kv.Key); continue; }
                FitFont(kv.Key, kv.Value);
            }
            for (int i = 0; i < dead.Count; i++) _asked.Remove(dead[i]);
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
            t.text = text;
            Remember(t, size);
            FitFont(t, size);
            t.alignment = align;
            t.color = color ?? TextColor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            if (OutlineText) rt.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            return t;
        }

        /// <summary>One outline of this colour: the one see-through mode already gave the label, or a new one (two on top of
        /// each other drew every letter 25 times and thickened small words).</summary>
        public static void SetOutline(Text t, Color c)
        {
            var o = t.gameObject.GetComponent<Outline>();
            if (o == null) o = t.gameObject.AddComponent<Outline>();
            o.effectColor = c;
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

        /// <summary>Pixel-art icon at the given art scale; on a canvas with a fractional scale (the text-size canvas at x5/3,
        /// x2.5) it is nudged so one art pixel is a whole number of screen pixels.</summary>
        /// <param name="track">False for things that live a second or two on the strip (projectiles, enemies): only the
        /// text-size canvas ever needs an icon re-fitted, and remembering 700 of them a minute was the heap growth of
        /// playtest P8 (destroyed Images stayed in the registry until 400 new labels came along: hours).</param>
        public static Image Icon(string name, Transform parent, string spriteKey, float scale, bool track = true)
        {
            var img = Image(name, parent, Color.white);
            var sp = SpriteFactory.Get(spriteKey);
            img.sprite = sp;
            FitIcon(img, scale);
            if (!track) return img;
            _iconAsked[img] = scale;
            if (++_sinceIconPrune >= 256) PruneIcons();
            return img;
        }

        private static int _sinceIconPrune;
        /// <summary>Icons remembered for re-fitting, destroyed ones included until the next prune (for checks).</summary>
        public static int TrackedIcons { get { return _iconAsked.Count; } }

        private static void PruneIcons()
        {
            _sinceIconPrune = 0;
            var dead = new List<Image>();
            foreach (var kv in _iconAsked) if (!kv.Key) dead.Add(kv.Key);
            for (int i = 0; i < dead.Count; i++) _iconAsked.Remove(dead[i]);
        }

        private static readonly Dictionary<Image, float> _iconAsked = new Dictionary<Image, float>();
        private static void FitIcon(Image img, float scale)
        {
            var sp = img.sprite;
            if (sp == null) return;
            float k = CanvasScaleOf != null ? CanvasScaleOf(img.transform) : 1f;
            if (k <= 0) k = 1;
            // whole-number canvases (the strip, where parents add the world zoom) keep the asked scale as it is
            float s = Mathf.Abs(k - Mathf.Round(k)) < 0.01f ? scale : Mathf.Max(1, Mathf.Round(scale * k)) / k;
            img.rectTransform.sizeDelta = new Vector2(sp.rect.width * s, sp.rect.height * s);
        }

        // ---- 9-slice frames (C's wood-and-parchment kit: ui_frame 8, ui_title 6, ui_tab_on/off 4, ui_card 4, ui_button 4,
        // ui_bubble 4 + ui_bubble_tail). The same pixel art with a border, at 100 px per unit, so an Image's
        // pixelsPerUnitMultiplier = 1/scale draws the border at `scale` canvas units per art pixel (whole pixels).
        private static readonly Dictionary<string, Sprite> _sliced = new Dictionary<string, Sprite>();

        /// <summary>The border width (art px) of C's 9-slice pieces, the same on all four sides.</summary>
        public static int FrameBorder(string key)
        {
            switch (key)
            {
                case "ui_frame": return 8;
                case "ui_title": return 6;
                default: return 4;
            }
        }

        /// <summary>A copy of a pixel-art sprite with a 9-slice border (null if the art is missing).</summary>
        public static Sprite Sliced(string key)
        {
            Sprite s;
            if (_sliced.TryGetValue(key, out s)) return s;
            var src = SpriteFactory.Get(key);
            if (src != null && src.texture != null)
            {
                float b = FrameBorder(key);
                s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
                s.name = key;
            }
            _sliced[key] = s;
            return s;
        }

        /// <summary>
        /// A box drawn with one of C's 9-slice pieces at <paramref name="scale"/> canvas units per art pixel; the middle is
        /// tiled (wood grain does not smear). Falls back to a flat colour when the art is missing.
        /// </summary>
        public static Image Frame(string name, Transform parent, string key, float scale, Color fallback, bool raycast = false)
        {
            var img = Image(name, parent, Color.white, raycast);
            SetFrame(img, key, scale, fallback);
            return img;
        }

        public static void SetFrame(Image img, string key, float scale, Color fallback)
        {
            var sp = Sliced(key);
            if (sp == null) { img.sprite = null; img.color = fallback; return; }
            img.sprite = sp;
            img.type = UnityEngine.UI.Image.Type.Tiled;
            img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.01f, scale);
            img.color = Color.white;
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

    /// <summary>Lays cards out in a grid that fills an area (2 columns when wide enough) — the menu's card look (R4b).</summary>
    public static class CardGrid
    {
        public static void Place(RectTransform area, RectTransform[] cards, float top, int maxCols = 2, float minH = 80)
        {
            var size = area.rect.size;
            int cols = size.x >= 520 ? maxCols : 1, rows = (cards.Length + cols - 1) / cols;
            float gap = 6, cw = (size.x - gap * (cols - 1)) / cols, ch = Mathf.Max(minH, (size.y - top - gap * (rows - 1)) / rows);
            for (int i = 0; i < cards.Length; i++)
                UiKit.PlaceAt(cards[i], 0, 1, (i % cols) * (cw + gap), -top - (i / cols) * (ch + gap), cw, ch, 0, 1);
        }
    }

    /// <summary>Hold a button to keep repeating it (after a short wait, faster and faster); right-click for the big step.</summary>
    public sealed class HoldRepeat : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public System.Action Repeat, Right;
        private bool _held;
        private float _t, _next;
        private int _n;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e)
        {
            if (e != null && e.button == UnityEngine.EventSystems.PointerEventData.InputButton.Right) { if (Right != null) Right(); return; }
            _held = true; _t = 0; _next = 0.45f; _n = 0;
        }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { _held = false; }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { _held = false; }

        private void Update()
        {
            if (!_held || Repeat == null) return;
            _t += Time.unscaledDeltaTime;
            while (_t >= _next) { Repeat(); _n++; _next += Mathf.Max(0.03f, 0.14f - _n * 0.01f); }
        }
    }
}
