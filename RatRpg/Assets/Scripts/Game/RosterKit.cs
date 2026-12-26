using System;
using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // Stream B3 (roster screens): small pieces shared by the party tab, the swap list and (F2) the notice board.
    public static class RosterKit
    {
        /// <summary>Loot tag colors (chips on member cards; B2 may reuse for keyword chips).</summary>
        public static readonly Color[] TagColors =
        {
            UiKit.Hex("ff8a4c"), // ember
            UiKit.Hex("f2d16b"), // cheese
            UiKit.Hex("b7b0a6"), // stone
            UiKit.Hex("9fd36a"), // swarm
            UiKit.Hex("e07a7a"), // hunt
            UiKit.Hex("7fd0e0"), // treasure
        };

        public static Color TagColor(KeywordTag t) { return TagColors[(int)t % TagColors.Length]; }

        /// <summary>"★★★☆☆": filled stars in gold, the rest dim.</summary>
        public static string Stars(int stars)
        {
            stars = Math.Max(1, Math.Min(MemberDef.MaxStars, stars));
            string s = UiKit.Rich(new string('★', stars), UiKit.Accent);
            if (stars < MemberDef.MaxStars) s += UiKit.Rich(new string('☆', MemberDef.MaxStars - stars), UiKit.WithAlpha(UiKit.TextDim, 1));
            return s;
        }

        public static string StarsTip(int stars)
        {
            return Loc.F("roster_stars_tip", stars, MemberDef.StarMult(stars).ToString("0.0#"));
        }

        public static string TraitName(Member m)
        {
            return m.Trait == MemberTrait.None ? Loc.Get("roster_no_quirk") : Loc.Get(MemberDef.TraitLocKey(m.Trait));
        }

        public static string TraitTip(Member m)
        {
            return UiKit.Rich(Loc.Get(MemberDef.TraitLocKey(m.Trait)), UiKit.Accent) + "\n" + Loc.Get(MemberDef.TraitDescLocKey(m.Trait));
        }

        public static string TagName(KeywordTag t) { return UiKit.Rich("◆ " + Loc.Get(KeywordDef.TagLocKey(t)), TagColor(t)); }

        /// <summary>The signature keyword a tagged rat is born with (A13b): "세 번째 불씨".</summary>
        public static string InnateName(KeywordTag t) { return Loc.Get(KeywordDef.LocKey(KeywordDef.Innate(t))); }

        /// <summary>"◆ 불씨 · 세 번째 불씨": the member's tag and the keyword it brings.</summary>
        public static string TagWithInnate(KeywordTag t) { return TagName(t) + UiKit.Rich(" · " + InnateName(t), UiKit.TextColor); }

        public static string TagTip(KeywordTag t)
        {
            var k = KeywordDef.Innate(t);
            return TagName(t) + "  " + UiKit.Rich(Loc.Get(KeywordDef.LocKey(k)), UiKit.Accent) + "\n" + Loc.Get(KeywordDef.DescLocKey(k)) + "\n" + UiKit.Rich(Loc.Get("member_tag_hint"), UiKit.TextDim);
        }

        /// <summary>
        /// "◆ 돌 2  ◆ 불씨 1" — the build's tag counts (members + gear), or a dim "none". The build's, not the fight's: right after a
        /// migration only the keeper is hired and the fight counts next to nothing, while the build is all still there. A tag some of
        /// which waits for its hero has its words dim (its ◆ keeps the colour); the header's tooltip says how much.
        /// </summary>
        public static string PartyTags(Game g, bool sayNone = true)
        {
            string s = "";
            for (int i = 0; i < KeywordDef.TagCount; i++)
            {
                var t = (KeywordTag)i;
                int n = g.BuildTagCount(t);
                if (n == 0) continue;
                if (s.Length > 0) s += "  ";
                s += g.TagCount(t) >= n ? TagName(t) + " " + n : UiKit.Rich("◆", TagColor(t)) + UiKit.Rich(" " + Loc.Get(KeywordDef.TagLocKey(t)) + " " + n, UiKit.TextDim);
            }
            return s.Length > 0 || !sayNone ? s : UiKit.Rich(Loc.Get("roster_tags_none"), UiKit.TextDim);
        }

        /// <summary>"◆2 ◆1" in tag colors: the same counts when there is little room (dim = waits, as above).</summary>
        public static string PartyTagsShort(Game g)
        {
            string s = "";
            for (int i = 0; i < KeywordDef.TagCount; i++)
            {
                var t = (KeywordTag)i;
                int n = g.BuildTagCount(t);
                if (n == 0) continue;
                s += (s.Length > 0 ? " " : "") + UiKit.Rich("◆", TagColor(t)) + (g.TagCount(t) >= n ? n.ToString() : UiKit.Rich(n.ToString(), UiKit.TextDim));
            }
            return s;
        }

        /// <summary>Tooltip lines for the tags that wait for heroes who are not back yet; "" when none does.</summary>
        public static string TagsWaiting(Game g)
        {
            string s = "";
            for (int i = 0; i < KeywordDef.TagCount; i++)
            {
                var t = (KeywordTag)i;
                int n = g.BuildTagCount(t), now = g.TagCount(t);
                if (now < n) s += "\n" + TagName(t) + " " + n + UiKit.Rich("  " + Loc.F("roster_tags_wait", now, n - now), UiKit.TextDim);
            }
            return s;
        }

        // ---- "did what the list shows change?" as one number (UI-29): the open lists ask five times a second, and used to
        // sort the burrow and glue a string together each time to find out that nothing had
        public const ulong SigStart = 14695981039346656037UL;
        public static ulong Sig(ulong h, long v)
        {
            unchecked { for (int i = 0; i < 8; i++) { h = (h ^ (byte)(v >> (i * 8))) * 1099511628211UL; } return h; }
        }

        /// <summary>Everything a list row says about a rat besides its level and job.</summary>
        public static ulong Sig(ulong h, Member m)
        {
            h = Sig(Sig(Sig(h, m.Id), m.Stars), (int)m.Trait);
            return Sig(Sig(Sig(h, m.Tag.HasValue ? (int)m.Tag.Value : -1), m.NameIndex), m.Look);
        }

        /// <summary>
        /// Canvas units per art pixel nearest to <paramref name="units"/> that make one art pixel a whole number of screen
        /// pixels at this text size (UI-22: the canvas runs at x1, x5/3, x2 or x2.5, so a plain 2 drew the faces at x3.33).
        /// Lay out around the size it gives, not around the asked one — and make the icon with track: false, or UiKit puts
        /// the size it was made with back every few hundred labels (portraits shrank under their hats).
        /// </summary>
        public static float ArtScale(Transform on, float units)
        {
            float k = CanvasScale(on);
            return Mathf.Max(1, Mathf.Round(units * k)) / k;
        }

        /// <summary>The biggest whole-pixel scale (canvas units per art pixel, like <see cref="ArtScale"/>) at which a hero fits a box.</summary>
        public static float FitScale(Transform on, float maxW, float maxH)
        {
            float k = CanvasScale(on);
            return Mathf.Max(1, Mathf.Floor(Mathf.Min(maxW / FaceW, maxH / FaceH) * k + 0.001f)) / k;
        }

        /// <summary>Screen pixels per canvas unit where this lives.</summary>
        public static float CanvasScale(Transform on)
        {
            float k = UiKit.CanvasScaleOf != null ? UiKit.CanvasScaleOf(on) : 1f;
            return k > 0 ? k : 1f;
        }

        /// <summary>Hero sprite size (art px): faces in the cards and lists.</summary>
        public const int FaceW = 42, FaceH = 49;

        /// <summary>A face in a list row: about 1x, rounded up when in doubt (x3 at the largest text, not x2).</summary>
        public static float FaceScale(Transform on) { return ArtScale(on, 1.1f); }

        /// <summary>A rat's face at the left of a list row (about 1x, whole screen pixels), centred in the row's height.</summary>
        public static void PlaceFace(Image face, float x, float rowH)
        {
            float k = FaceScale(face.transform);
            UiKit.PlaceAt(face.rectTransform, 0, 1, x, -(rowH - FaceH * k) / 2f, FaceW * k, FaceH * k, 0, 1);
        }

        /// <summary>
        /// A small chip: tinted rounded-less box with one line of text and a hover description. Returns the label to update.
        /// </summary>
        public static Text Chip(string name, Transform parent, out Image box, Func<string> tip)
        {
            box = UiKit.Image(name, parent, UiKit.WithAlpha(UiKit.Bg, 0.8f), true);
            var t = UiKit.Text("T", box.transform, "", 11, TextAnchor.MiddleCenter);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; // one line, always (the box is sized from the text)
            UiKit.Place(t.rectTransform, 0, 0, 1, 1, 4, 0, 4, 0);
            if (tip != null) UiKit.Tooltip(box, tip);
            return t;
        }

        /// <summary>
        /// A rat's name with stars (and a level) on one line of a list row, whatever the name: five stars at the asked size, else
        /// "★4", else a step smaller, else without the level. The longest names ("Persimmon the Ember Mage") wrapped into the next line.
        /// </summary>
        public static void NameLine(Text t, int size, float width, Member m, string level = null)
        {
            string name = MemberDef.NameOf(m), five = "  " + Stars(m.Stars), one = " " + UiKit.Rich("★" + m.Stars, UiKit.Accent);
            string lv = level == null ? "" : "  " + UiKit.Rich(level, UiKit.TextDim);
            foreach (int s in new[] { size, 12, 11 })
            {
                UiKit.SetFontSize(t, s);
                foreach (string text in new[] { name + five + lv, name + one + lv })
                    if (Fits(t, text, width)) { UiKit.SetText(t, text); return; }
            }
            UiKit.SetText(t, name + one);
        }

        // Advance widths of ' '..'~' in font pixels at each pixel face's design size (12 and 10), one hex digit each: the real ones, as
        // guesses per letter let "227aj" run into a second line (CI 8041). Everything else (Hangul, stars, arrows) is a full em.
        private const string Wide11 = "54488a84446846468688888888445656a889877984787a898988898a887464684787886874674a788867688a8875458";
        private const string Wide9 = "44486872446645446466766666444545866665566256566666656666665444463666665662453866665556666665458";

        /// <summary>Width of a line in a label's face at a font size (color tags left out).</summary>
        public static float TextWidth(string text, Font face, int size) { float w; Measure(text, face, size, float.MaxValue, out w); return w; }

        /// <summary>Lines a text takes in a label this wide: words kept whole, "\n" counted, color tags left out.</summary>
        public static int Lines(string text, Font face, int size, float width) { float w; return Measure(text, face, size, width, out w); }
        public static int Lines(Text t, string text, float width) { return Lines(text, t.font, t.fontSize, width); }

        private static int Measure(string text, Font face, int size, float width, out float widest)
        {
            bool nine = face != null && face.name == "Galmuri9";
            string table = nine ? Wide9 : Wide11;
            float em = nine ? size / 10f : size / 12f, line = 0, word = 0;
            int lines = 1;
            bool tag = false;
            widest = 0;
            foreach (char c in text)
            {
                if (c == '<') { tag = true; continue; }
                if (c == '>' && tag) { tag = false; continue; }
                if (tag) continue;
                if (c == '\n') { widest = Mathf.Max(widest, line); lines++; line = word = 0; continue; }
                int d = c >= ' ' && c <= '~' ? table[c - ' '] : 0;
                float w = d > 0 ? (d >= 'a' ? d - 'a' + 10 : d - '0') * em : c == '·' ? 4 * em : c == '×' ? 8 * em : size;
                line += w;
                word = c == ' ' ? 0 : word + w;
                if (line > width + 0.5f && word > 0 && word < line) { widest = Mathf.Max(widest, line - word); lines++; line = word; } // the word goes down whole
            }
            widest = Mathf.Max(widest, line);
            return lines;
        }

        /// <summary>Does this fit on one line of the label?</summary>
        public static bool Fits(Text t, string text, float width) { return TextWidth(text, t.font, t.fontSize) <= width; }

        // ---- quirk icons (C: icon_trait_1..8, 12x12)
        /// <summary>Width a quirk's icon takes here with the gap after it.</summary>
        public static float QuirkW(Transform on) { return 12 * FaceScale(on) + 3; }

        /// <summary>Show a rat's quirk in an icon made by <see cref="UiKit.Icon"/> with track: false (hidden for a rat without one).</summary>
        public static bool SetQuirk(Image icon, MemberTrait t)
        {
            var sp = t == MemberTrait.None ? null : SpriteFactory.Get("icon_trait_" + (int)t);
            icon.sprite = sp;
            icon.enabled = sp != null;
            return sp != null;
        }

        /// <summary>A quirk's icon before the words of a list row's line (<paramref name="mid"/>: the line's middle from the row's top); returns how far the words move right.</summary>
        public static float RowQuirk(Transform row, Member m, float x, float mid)
        {
            var icon = UiKit.Icon("Quirk", row, "icon_trait_1", 1, false);
            if (!SetQuirk(icon, m.Trait)) return 0;
            float s = 12 * FaceScale(row);
            UiKit.PlaceAt(icon.rectTransform, 0, 1, x, -mid, s, s, 0, 0.5f);
            return QuirkW(row);
        }

        /// <summary>A chip as wide as its words, with an icon before them (no words: the icon alone). Its left end at x; returns the width.</summary>
        public static float FitChip(Image box, Text label, Image icon, string text, bool withIcon)
        {
            float iw = withIcon ? QuirkW(box.transform) : 0, s = iw - 3;
            bool words = !string.IsNullOrEmpty(text);
            float w = words ? iw + ChipWidth(text, label.fontSize) : iw + 5;
            UiKit.SetText(label, words ? text : "");
            UiKit.Place(label.rectTransform, 0, 0, 1, 1, 4 + iw, 0, 4, 0);
            if (withIcon) UiKit.PlaceAt(icon.rectTransform, 0, 0.5f, 4, 0, s, s, 0, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(w, 20);
            return w;
        }

        /// <summary>A light top edge and a dark bottom edge: this one can be pressed (the chips beside it are flat and dark, only to read).</summary>
        public static Button Raised(Button b)
        {
            var lit = UiKit.Image("EdgeTop", b.transform, new Color(1, 1, 1, 0.16f));
            UiKit.Place(lit.rectTransform, 0, 1, 1, 1, 0, -2, 0, 0);
            var dark = UiKit.Image("EdgeBottom", b.transform, new Color(0, 0, 0, 0.34f));
            UiKit.Place(dark.rectTransform, 0, 0, 1, 0, 0, 0, 0, -2);
            return b;
        }

        /// <summary>Width a chip needs for its text (approximate, same metric everywhere: CJK ~1 em, Latin ~0.55 em).</summary>
        public static float ChipWidth(string text, int size)
        {
            float w = 0;
            bool tag = false;
            foreach (char c in text)
            {
                if (c == '<') { tag = true; continue; }
                if (c == '>') { tag = false; continue; }
                if (tag) continue;
                w += c >= 0x2000 ? size * 1.0f : c == ' ' ? size * 0.45f : size * 0.62f; // pixel font: wide Latin and spaces
            }
            return (float)Math.Ceiling(w + 12);
        }
    }
}
