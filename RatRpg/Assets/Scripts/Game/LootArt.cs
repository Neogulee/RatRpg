using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Drawing helpers for the loot screens (B2): the "wood &amp; parchment" 9-slice pieces of the content stream
    /// (tools/ui_art.py: ui_frame b8, ui_title b6, ui_card / ui_button b4) put together from nine plain images, crops of
    /// pixel art (hero heads), and ink colours that read on parchment. Nine images instead of Image.type = Sliced: the
    /// corners stay whole art pixels, the edges and middle are one-pixel strips stretched (no grain smear), and it needs
    /// nothing from the sprite pipeline or the preview renderer.
    /// </summary>
    public static class LootArt
    {
        // ink on parchment (C's guide: dark brown on parchment, cream on wood)
        public static readonly Color Ink = UiKit.Hex("3a2420");
        public static readonly Color InkDim = UiKit.Hex("6e5240");
        public static readonly Color Cream = UiKit.Hex("faf0dc");
        public static readonly Color InkGood = UiKit.Hex("2c6e1e");
        public static readonly Color InkBad = UiKit.Hex("a8283a");
        public static readonly Color Highlight = UiKit.Hex("e6d2a6"); // a darker parchment band (the synergy preview)
        public static readonly Color Fresh = UiKit.Hex("d4e6b0");     // the same band when the pick lights a new tier
        /// <summary>Rarity colours that read on parchment (UiKit.RarityColors are made for dark panels).</summary>
        public static readonly Color[] RarityInk =
        {
            UiKit.Hex("5e5866"), UiKit.Hex("2f6e22"), UiKit.Hex("2458a0"), UiKit.Hex("7a3298"), UiKit.Hex("a65000"),
        };

        public static readonly string[] TagKeys = { "ember", "cheese", "stone", "swarm", "hunt", "treasure" };
        public static string TagIcon(KeywordTag t, bool big = false) { return "icon_tag_" + TagKeys[(int)t] + (big ? "_24" : ""); }
        public static string SlotIcon(ItemSlot s) { return "icon_slot_" + s.ToString().ToLowerInvariant(); }

        /// <summary>The picture of this item (one per name, C's icon_item_&lt;slot&gt;_&lt;n&gt;, 24 px); the slot's icon if that art is missing.</summary>
        public static string ItemIcon(Item it)
        {
            if (it == null) return null;
            int n = Loc.Get("wname_" + (int)it.Slot).Split('|').Length;
            string key = "icon_item_" + it.Slot.ToString().ToLowerInvariant() + "_" + (n > 0 ? it.NameSeed % n : 0);
            return PixelArt.Get(key) != null ? key : SlotIcon(it.Slot) + "_24";
        }

        /// <summary>A rectangle cut out of a pixel-art sprite, registered once under "key#x,y,w,h" (y from the top row).</summary>
        public static string Crop(string key, int x, int y, int w, int h)
        {
            string name = key + "#" + x + "," + y + "," + w + "," + h;
            if (PixelArt.All.ContainsKey(name)) return name;
            var src = PixelArt.Get(key);
            if (src == null) return key;
            x = Mathf.Clamp(x, 0, src.Width - 1); y = Mathf.Clamp(y, 0, src.Height - 1);
            w = Mathf.Clamp(w, 1, src.Width - x); h = Mathf.Clamp(h, 1, src.Height - y);
            var rows = new string[h];
            for (int i = 0; i < h; i++) rows[i] = src.Rows[y + i].Substring(x, w);
            PixelArt.All[name] = new PixelSprite { Name = name, Rows = rows, Palette = src.Palette };
            return name;
        }

        /// <summary>
        /// A 9-slice frame filling <paramref name="parent"/>: corners <paramref name="border"/> art px square drawn at
        /// <paramref name="px"/> canvas units per art pixel, edges and middle stretched from one-pixel strips.
        /// Falls back to a flat colour if the art is missing.
        /// </summary>
        public static void Nine(Transform parent, string key, int border, float px, Color? fallback = null)
        {
            var src = PixelArt.Get(key);
            if (src == null)
            {
                var flat = UiKit.Image("Flat", parent, fallback ?? UiKit.Panel);
                UiKit.Place(flat.rectTransform, 0, 0, 1, 1);
                return;
            }
            px = Snap(parent, px);
            int W = src.Width, H = src.Height, b = border, mx = W / 2, my = H / 2;
            float s = b * px;
            Piece(parent, Crop(key, 0, 0, b, b)).rectTransform.Do(r => UiKit.PlaceAt(r, 0, 1, 0, 0, s, s, 0, 1));
            Piece(parent, Crop(key, W - b, 0, b, b)).rectTransform.Do(r => UiKit.PlaceAt(r, 1, 1, 0, 0, s, s, 1, 1));
            Piece(parent, Crop(key, 0, H - b, b, b)).rectTransform.Do(r => UiKit.PlaceAt(r, 0, 0, 0, 0, s, s, 0, 0));
            Piece(parent, Crop(key, W - b, H - b, b, b)).rectTransform.Do(r => UiKit.PlaceAt(r, 1, 0, 0, 0, s, s, 1, 0));
            Piece(parent, Crop(key, mx, 0, 1, b)).rectTransform.Do(r => UiKit.Place(r, 0, 1, 1, 1, s, -s, s, 0));     // top
            Piece(parent, Crop(key, mx, H - b, 1, b)).rectTransform.Do(r => UiKit.Place(r, 0, 0, 1, 0, s, 0, s, -s)); // bottom
            Piece(parent, Crop(key, 0, my, b, 1)).rectTransform.Do(r => UiKit.Place(r, 0, 0, 0, 1, 0, s, -s, s));     // left
            Piece(parent, Crop(key, W - b, my, b, 1)).rectTransform.Do(r => UiKit.Place(r, 1, 0, 1, 1, -s, s, 0, s)); // right
            Piece(parent, Crop(key, mx, my, 1, 1)).rectTransform.Do(r => UiKit.Place(r, 0, 0, 1, 1, s, s, s, s));     // middle
        }

        /// <summary>
        /// Canvas units per art pixel nearest <paramref name="px"/> that land on whole screen pixels on this transform's canvas
        /// (the text-size canvas is 5/3x at "normal": 2 units would be 3.33 px, uneven; this gives 1.8 = 3 px).
        /// </summary>
        public static float Snap(Transform t, float px)
        {
            float k = UiKit.CanvasScaleOf != null && t != null ? UiKit.CanvasScaleOf(t) : 1f;
            if (k <= 0) k = 1;
            return Mathf.Max(1, Mathf.Round(px * k)) / k;
        }

        /// <summary>Canvas units per art pixel at which a <paramref name="w"/> x <paramref name="h"/> px picture fits a box, on whole screen
        /// pixels; only when even 1:1 is too big does it shrink unevenly.</summary>
        public static float FitScale(Transform t, float w, float h, float boxW, float boxH)
        {
            float k = UiKit.CanvasScaleOf != null && t != null ? UiKit.CanvasScaleOf(t) : 1f;
            if (k <= 0) k = 1;
            float fit = Mathf.Min(boxW / w, boxH / h);
            int px = (int)(fit * k + 0.01f);
            return px >= 1 ? px / k : fit;
        }

        /// <summary>A sprite image at <paramref name="unitsPerPx"/> (not kept in UiKit's icon refit list: the caller sizes it).</summary>
        public static Image Pic(string name, Transform parent, string key, float unitsPerPx)
        {
            var img = UiKit.Image(name, parent, Color.white);
            var sp = SpriteFactory.Get(key);
            img.sprite = sp;
            if (sp != null) img.rectTransform.sizeDelta = new Vector2(sp.rect.width * unitsPerPx, sp.rect.height * unitsPerPx);
            return img;
        }

        private static Image Piece(Transform parent, string key)
        {
            var img = UiKit.Image("Nine", parent, Color.white);
            img.sprite = SpriteFactory.Get(key);
            return img;
        }

        private static void Do(this RectTransform r, System.Action<RectTransform> a) { a(r); }

        /// <summary>A wooden button (ui_button) with cream text; the image tint still shows hover/press/disabled.</summary>
        public static Button WoodButton(string name, Transform parent, string label, System.Action onClick, int size = 13)
        {
            var b = UiKit.Button(name, parent, label, onClick, size, new Color(1, 1, 1, 0.001f));
            var face = UiKit.Rect("Face", b.transform);
            UiKit.Place(face, 0, 0, 1, 1);
            face.SetAsFirstSibling();
            Nine(face, "ui_button", 4, 2, UiKit.BtnColor);
            var t = UiKit.Label(b);
            t.color = Cream;
            return b;
        }

        /// <summary>
        /// Rough line count of wrapped text in a box (same glyph widths the preview renderer is close to: Hangul ~1 em,
        /// latin ~0.55 em), for laying out cards before Unity measures them.
        /// </summary>
        public static int Lines(string text, int size, float width)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            width = Mathf.Max(width * 0.96f, size * 2f); // a little slack (real metrics differ); a box narrower than two glyphs still ends
            text = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", "");
            int lines = 0;
            foreach (var para in text.Split('\n'))
            {
                lines++;
                float w = 0;
                foreach (var word in para.Split(' '))
                {
                    float ww = 0;
                    foreach (char c in word) ww += Glyph(c, size);
                    float sp = w > 0 ? size * 0.45f : 0;
                    if (w > 0 && w + sp + ww > width) { lines++; w = ww; }
                    else w += sp + ww;
                    if (ww > width) { int extra = (int)(ww / width); lines += extra; w = ww - extra * width; } // one long word breaks anywhere
                }
            }
            return lines;
        }

        private static float Glyph(char c, int size)
        {
            if (c >= 0xAC00 && c <= 0xD7A3 || c >= 0x3130 && c <= 0x318F || c > 0x2E80 || c >= 0x2500 && c <= 0x27BF) return size * 1.0f; // Hangul, CJK, shapes (● ★ ▲)
            if (c == '%' || c == 'W' || c == 'M' || c == 'm' || c == 'w') return size * 0.85f;
            return size * 0.62f; // Galmuri latin ~0.6 em (B#38 pixel font)
        }

        /// <summary>Rough single-line width (same glyph estimate as <see cref="Lines"/>).</summary>
        public static float Width(string text, int size)
        {
            float w = 0;
            foreach (char c in System.Text.RegularExpressions.Regex.Replace(text ?? "", "<[^>]+>", "")) w += c == ' ' ? size * 0.45f : Glyph(c, size);
            return w;
        }

        public static float LineH(int size) { return size * 1.25f; }
    }
}
