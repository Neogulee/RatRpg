using System;
using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;

namespace RatRpg.Unity
{
    /// <summary>
    /// Placeholder art for the diorama strip (redesign R3), drawn in code until the content stream's sprites arrive:
    /// far/mid silhouettes that tile sideways (parallax), the bumpy ground edge, and the things standing on the ground
    /// (camp burrows, signpost, zone flags, the next zone's entrance, trees, bushes). Every sprite is pixel art at
    /// 1 texel = 1 art pixel, point-filtered, so it scales by whole numbers like the rest of the world.
    /// </summary>
    public static class WorldArt
    {
        /// <summary>Layer units per art pixel relative to the placeholders: the content stream's "hd_" sprites have twice the pixels, so half. [cross:C]</summary>
        public static float UnitScale(Sprite sp) { return sp != null && sp.name.StartsWith("hd_") ? 0.5f : 1f; }

        /// <summary>True when the far/mid layer is the content stream's coloured art (show it untinted, half see-through). [cross:C]</summary>
        public static bool Coloured(Sprite sp) { return sp != null && sp.name.StartsWith("hd_"); }

        /// <summary>Width in art pixels of one tile of a sideways-repeating layer.</summary>
        public const int Period = 160;
        public const int FarH = 40, MidH = 24, EdgeH = 12;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Ink = C("2b1d24");

        private static Color32 C(string hex)
        {
            int v = Convert.ToInt32(hex, 16);
            return new Color32((byte)((v >> 16) & 255), (byte)((v >> 8) & 255), (byte)(v & 255), 255);
        }

        /// <summary>A small pixel canvas, origin bottom-left (like the texture).</summary>
        private sealed class Px
        {
            public readonly int W, H;
            public readonly Color32[] P;
            public Px(int w, int h) { W = w; H = h; P = new Color32[w * h]; }
            public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) P[y * W + x] = c; }
            public bool On(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && P[y * W + x].a > 0; }
            public void Box(int x, int y, int w, int h, Color32 c) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, c); }
            public void Oval(float cx, float cy, float rx, float ry, Color32 c)
            {
                for (int j = (int)(cy - ry) - 1; j <= cy + ry + 1; j++)
                    for (int i = (int)(cx - rx) - 1; i <= cx + rx + 1; i++)
                    {
                        float dx = (i + 0.5f - cx) / rx, dy = (j + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f) Set(i, j, c);
                    }
            }
            public void Tri(int cx, int y, int halfW, int h, Color32 c) // a peak: base at y, apex at y+h
            {
                for (int j = 0; j < h; j++)
                {
                    int hw = (int)Math.Round(halfW * (1f - j / (float)h));
                    for (int i = cx - hw; i <= cx + hw; i++) Set(i, y + j, c);
                }
            }
            /// <summary>A one-pixel dark outline around everything drawn so far (reads on any desktop).</summary>
            public void Outline()
            {
                var o = new List<int>();
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (!On(x, y) && (On(x - 1, y) || On(x + 1, y) || On(x, y - 1) || On(x, y + 1))) o.Add(y * W + x);
                foreach (int k in o) P[k] = Ink;
            }
            public Sprite Done(string name)
            {
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels32(P);
                tex.Apply(false, true);
                var sp = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 1f);
                sp.name = name;
                return sp;
            }
        }

        private static Sprite Cached(string key, Func<Px> draw)
        {
            Sprite s;
            if (Cache.TryGetValue(key, out s)) return s;
            s = PixelArt.Get("hd_" + key) != null ? SpriteFactory.Get("hd_" + key) : null; // the content stream's art (tools/world_hd.py) when there is any [cross:C]; drawn here otherwise (not a "missing sprite")
            if (s != null) { Cache[key] = s; return s; }
            s = draw().Done("world_" + key);
            Cache[key] = s;
            return s;
        }

        // 12-25: the camp and the burrow HQ wear the biome (the meadow's green domes sat in the sewer and the owl tower).
        // The art's two turf colours (tools/world_hd.py house/dock: 8fd06a, a8dc80) swapped per biome; meadow = as drawn.
        private static readonly Dictionary<string, string[]> Turf = new Dictionary<string, string[]>
        {
            { "mushroom", new[] { "cf6f7f", "e79aa4" } },   // a red mushroom cap
            { "sewer", new[] { "7f9c92", "a0bcb0" } },      // mossy stone
            { "catcastle", new[] { "c4a880", "dcc6a2" } },  // thatch
            { "owltower", new[] { "5e6c9c", "7e8ebc" } },   // night slate
        };

        /// <summary>The content art "hd_&lt;key&gt;" with its turf in this biome's colours; null if there is nothing to change.</summary>
        private static Sprite Biomed(string key, string biome)
        {
            string[] turf;
            if (biome == null || !Turf.TryGetValue(biome, out turf)) return null;
            string name = "hd_" + key + "~" + biome; // "~": BattleView.LitOf reads the lit_ overlay of the plain sprite
            if (!PixelArt.All.ContainsKey(name))
            {
                var src = PixelArt.Get("hd_" + key);
                if (src == null) return null;
                var pal = new Dictionary<char, string>();
                foreach (var kv in src.Palette) pal[kv.Key] = kv.Value == "8fd06a" ? turf[0] : kv.Value == "a8dc80" ? turf[1] : kv.Value;
                PixelArt.All[name] = new PixelSprite { Name = name, Rows = src.Rows, Palette = pal };
            }
            return SpriteFactory.Get(name);
        }

        private static float Wave(int x, int cycles, float phase) { return (float)Math.Sin(2 * Math.PI * cycles * x / Period + phase); }

        /// <summary>Distance from x to p on the repeating strip (so shapes cross the seam cleanly).</summary>
        private static int Wrap(int x, int p) { int d = Math.Abs(x - p) % Period; return Math.Min(d, Period - d); }

        /// <summary>Far silhouette (white; tinted and faded by the view): mountains, giant mushrooms, pipes, towers, pines.</summary>
        public static Sprite Far(string biome)
        {
            return Cached("far_" + biome, () =>
            {
                var c = new Px(Period, FarH);
                var w = new Color32(255, 255, 255, 255);
                switch (biome)
                {
                    case "mushroom":
                        c.Box(0, 0, Period, 5, w);
                        int[] mx = { 14, 50, 88, 128 }, mh = { 24, 32, 20, 28 }, mr = { 12, 15, 10, 13 };
                        for (int i = 0; i < mx.Length; i++) { c.Box(mx[i] - 2, 0, 5, mh[i], w); c.Oval(mx[i] + 0.5f, mh[i], mr[i], mr[i] * 0.45f, w); }
                        break;
                    case "sewer":
                        for (int x = 0; x < Period; x++) c.Box(x, 0, 1, 8 + (int)Math.Round(2 * Wave(x, 3, 0.5f)), w);
                        for (int x = 0, k = 0; x < Period; x += 20, k++)
                        {
                            int h = 14 + (x * 7) % 21;
                            c.Box(x + 4, 0, 6, h, w); c.Box(x + 3, h - 2, 8, 2, w);       // a pipe with its rim
                            if (k % 2 == 0) c.Box(x + 10, h - 7, 10, 3, w);               // an elbow to the next one, not a band
                        }
                        break;
                    case "catcastle":
                        c.Box(0, 0, Period, 8, w);
                        int[] tx = { 8, 40, 70, 112, 140 }, th = { 26, 34, 22, 38, 28 };
                        for (int i = 0; i < tx.Length; i++)
                        {
                            c.Box(tx[i], 0, 12, th[i], w);
                            for (int k = 0; k < 12; k += 4) c.Box(tx[i] + k, th[i], 2, 2, w); // crenellations
                            if (i % 2 == 1) c.Tri(tx[i] + 6, th[i] + 2, 4, 8, w);
                        }
                        c.Box(0, 8, Period, 8, w); // the wall between towers
                        for (int x = 0; x < Period; x += 4) c.Box(x, 16, 2, 2, w);
                        break;
                    case "owltower":
                        c.Box(0, 0, Period, 6, w);
                        for (int x = 0, k = 0; x < Period; x += 14, k++) { c.Box(x + 6, 0, 2, 8, w); c.Tri(x + 7, 4, 6, 14 + (k * 11) % 20, w); }
                        c.Box(96, 0, 14, 36, w); c.Tri(103, 36, 8, 4, w); // the owl's tower
                        break;
                    default: // meadow: mountains
                        int[] px = { 12, 50, 92, 132 }, ph = { 28, 22, 36, 26 };
                        for (int x = 0; x < Period; x++)
                        {
                            int h = 8;
                            for (int i = 0; i < px.Length; i++) h = Math.Max(h, ph[i] - Wrap(x, px[i]));
                            c.Box(x, 0, 1, Math.Min(FarH, h), w);
                        }
                        break;
                }
                return c;
            });
        }

        /// <summary>Middle layer (white; tinted by the view): rolling hills with tree tops, rubble, hedges.</summary>
        public static Sprite Mid(string biome)
        {
            return Cached("mid_" + biome, () =>
            {
                var c = new Px(Period, MidH);
                var w = new Color32(255, 255, 255, 255);
                for (int x = 0; x < Period; x++)
                {
                    float h = biome == "sewer" ? 5 + (x * 37 % 7) / 2f : 7 + 3 * Wave(x, 2, 0) + 2 * Wave(x, 5, 1.3f);
                    c.Box(x, 0, 1, (int)Math.Round(h), w);
                }
                if (biome != "sewer")
                {
                    int[] bx = { 20, 34, 76, 118, 146 }, br = { 6, 4, 7, 5, 4 };
                    for (int i = 0; i < bx.Length; i++)
                    {
                        float baseY = 7 + 3 * Wave(bx[i], 2, 0) + 2 * Wave(bx[i], 5, 1.3f);
                        if (biome == "owltower") c.Tri(bx[i], (int)baseY, br[i], br[i] * 2 + 4, w);
                        else c.Oval(bx[i] + 0.5f, baseY + br[i] * 0.8f, br[i], br[i] * (biome == "catcastle" ? 0.7f : 1f), w);
                    }
                }
                return c;
            });
        }

        /// <summary>
        /// The ground's bumpy top in the biome's own tile colours: grass over soil, one-pixel ink on top.
        /// Row 0 sits 3 px under the feet line; the tile row is drawn over it, the bumps rise behind the fighters.
        /// </summary>
        public static Sprite Edge(string biome)
        {
            return Cached("edge_" + biome, () =>
            {
                var tile = PixelArt.Get("ground_" + biome) ?? PixelArt.Get("ground_meadow");
                Color32 grass = Pal(tile, 'T', "8fd06a"), grassDark = Pal(tile, 't', "6aa84f"), soil = Pal(tile, 'D', "8a6440");
                var c = new Px(Period, EdgeH);
                for (int x = 0; x < Period; x++)
                {
                    int b = (int)Math.Round(2.6 + 2.2 * Wave(x, 3, 0.4f) + 1.4 * Wave(x, 7, 2.1f));
                    b = Math.Max(0, Math.Min(EdgeH - 4, b));
                    int top = 3 + b; // first empty row
                    for (int y = 0; y < top; y++) c.Set(x, y, y >= top - 2 ? grass : y >= top - 4 ? grassDark : soil);
                    if (b > 0) c.Set(x, top, Ink);
                }
                return c;
            });
        }

        private static Color32 Pal(PixelSprite ps, char k, string fallback)
        {
            string hex;
            if (ps != null && ps.Palette.TryGetValue(k, out hex) && hex != null) return C(hex);
            return C(fallback);
        }

        /// <summary>A tree for the biome (round leafy tree, giant mushroom, pipe stub, topiary, pine).</summary>
        public static Sprite Tree(string biome, int variant)
        {
            variant = Math.Abs(variant) % 2;
            return Cached("tree_" + biome + variant, () =>
            {
                var c = new Px(26, 34);
                switch (biome)
                {
                    case "mushroom":
                        c.Box(11, 0, 4, 16 + variant * 4, C("e8d8b8"));
                        c.Oval(13, 17 + variant * 4, 11, 6, variant == 0 ? C("d9475a") : C("9a6ad0"));
                        c.Box(7, 19 + variant * 4, 2, 2, C("fff4e0")); c.Box(16, 20 + variant * 4, 3, 2, C("fff4e0"));
                        break;
                    case "sewer":
                        c.Box(9, 0, 8, 18 + variant * 6, C("5a8a8a")); c.Box(7, 16 + variant * 6, 12, 3, C("6aa0a0"));
                        c.Box(11, 4, 4, 2, C("3e6464"));
                        break;
                    case "catcastle":
                        c.Box(12, 0, 2, 8, C("6e4e32"));
                        c.Oval(13, 13, 7, 6, C("6a9a50")); if (variant == 1) c.Oval(13, 22, 5, 4, C("6a9a50"));
                        break;
                    case "owltower":
                        c.Box(12, 0, 2, 5, C("4a3428")); c.Tri(13, 4, 9, 14 + variant * 6, C("2e4a48")); c.Tri(13, 12 + variant * 3, 6, 12, C("3a5a56"));
                        break;
                    default:
                        c.Box(11, 0, 4, 12, C("7a5434"));
                        c.Oval(13, 18 + variant * 2, 11 - variant * 2, 9, C("6aa84f"));
                        c.Oval(10, 21 + variant * 2, 5, 4, C("8fd06a"));
                        if (variant == 1) { c.Box(7, 16, 2, 2, C("f2a0b0")); c.Box(17, 19, 2, 2, C("f2a0b0")); }
                        break;
                }
                c.Outline();
                return c;
            });
        }

        public static Sprite Bush(string biome)
        {
            return Cached("bush_" + biome, () =>
            {
                var c = new Px(18, 10);
                Color32 leaf = biome == "sewer" ? C("4a6450") : biome == "owltower" ? C("3a5a56") : biome == "mushroom" ? C("5a7a3a") : C("5e9a44");
                c.Oval(6, 3, 5, 4, leaf); c.Oval(11, 4, 6, 5, leaf);
                c.Box(9, 6, 2, 1, C("ffffff"));
                c.Outline();
                return c;
            });
        }

        /// <summary>A camp burrow for a village building: stage -1 = a staked-out plot, 0..2 = bigger and fancier.</summary>
        public static Sprite House(BuildingType b, int stage, string biome = null)
        {
            var worn = stage >= 0 ? Biomed("house_" + (int)b + "_" + stage, biome) : null;
            if (worn != null) return worn;
            return Cached("house_" + (int)b + "_" + stage, () =>
            {
                var c = new Px(34, 30);
                if (stage < 0)
                {
                    c.Box(8, 0, 2, 7, C("8a6440")); c.Box(24, 0, 2, 7, C("8a6440")); c.Box(10, 5, 14, 1, C("e8dcc0"));
                    c.Outline();
                    return c;
                }
                Color32 roof;
                switch (b)
                {
                    case BuildingType.Forge: roof = C("b05a3a"); break;
                    case BuildingType.TrainingHall: roof = C("4a78b8"); break;
                    case BuildingType.Granary: roof = C("d8b040"); break;
                    default: roof = C("8a5ab0"); break;
                }
                int rw = 9 + stage * 3, rh = 9 + stage * 3;
                c.Oval(17, 0, rw + 2, rh + 1, C("a07a50"));             // the burrow mound
                c.Oval(17, rh - 2, rw, 4 + stage, roof);                // its roof cap
                c.Box(15, 0, 5, 7, Ink); c.Box(16, 0, 3, 6, C("4a2e20"));  // door
                if (stage >= 1) { c.Box(9, 4, 3, 3, C("ffe08a")); c.Box(23, 4, 3, 3, C("ffe08a")); } // lit windows
                switch (b)
                {
                    case BuildingType.Forge: c.Box(23, rh + 1, 3, 6 + stage, C("6a5a5a")); c.Box(23, rh + 7 + stage, 3, 1, C("ff9a40")); break; // chimney
                    case BuildingType.TrainingHall: c.Box(17, rh + 2, 1, 7 + stage, Ink); c.Box(18, rh + 5 + stage, 5, 3, C("e8f0ff")); break; // pennant
                    case BuildingType.Granary: c.Box(6, 0, 4, 4 + stage, C("e8c860")); break; // sacks
                    default: c.Oval(17, rh + 4 + stage, 2.5f, 2.5f, C("ffd24a")); break; // coin sign
                }
                if (stage >= 2) { c.Box(3, 0, 1, 6, Ink); c.Oval(3.5f, 7, 2, 2, C("ffe08a")); } // lamp post
                c.Outline();
                return c;
            });
        }

        /// <summary>How wide (art px) a camp burrow really is, outline included (its canvas has air at the sides).</summary>
        public static int HouseWidth(int stage) { return stage < 0 ? 20 : Math.Min(34, 2 * (11 + stage * 3) + 2); }

        public static Sprite Sign()
        {
            return Cached("sign", () =>
            {
                var c = new Px(16, 16);
                c.Box(7, 0, 2, 12, C("7a5434"));
                c.Box(1, 8, 14, 6, C("b08858")); c.Box(2, 12, 12, 1, C("c8a070"));
                c.Box(13, 9, 2, 4, C("b08858")); // arrow tip pointing on
                c.Box(4, 10, 6, 1, C("6e4e32"));
                c.Outline();
                return c;
            });
        }

        // 5x7 digits for the signpost's zone number, top row first
        private static readonly string[] Digits5x7 =
        {
            "01110100011001110101110011000101110", "00100011000010000100001000010001110", "01110100010000100010001000100011111",
            "11111000100010000010000011000101110", "00010001100101010010111110001000010", "11111100001111000001000011000101110",
            "00110010001000011110100011000101110", "11111000010001000100010000100001000", "01110100011000101110100011000101110",
            "01110100011000101111000010001001100",
        };

        /// <summary>
        /// The zone number painted on C's signpost (hd_sign, 34x32): a plank-coloured patch over its pretend writing and
        /// the digits in dark wood — a stage counter you read at a glance (12-19: the sign looked blank). Null without hd art.
        /// </summary>
        public static Sprite SignNumber(int zone)
        {
            var baseSp = SpriteFactory.Get("hd_sign");
            if (baseSp == null || baseSp.rect.width != 34 || baseSp.rect.height != 32) return null;
            zone = Mathf.Clamp(zone, 0, 999);
            return Cached("signnum_" + zone, () =>
            {
                var c = new Px(34, 32);
                Color32 plank = C("c89a6a"), ink = C("3e2414"); // 6:1 (the lighter ink was 3:1, and dusk tints both)
                c.Box(5, 18, 22, 9, plank);                    // over the pretend writing (plank rows 15..27, highlight at 26)
                string n = zone.ToString();
                int w = n.Length * 5 + (n.Length - 1);
                int x0 = 16 - w / 2;                           // centred on the plank (its arrow tip is on the right)
                for (int d = 0; d < n.Length; d++)
                {
                    string g = Digits5x7[n[d] - '0'];
                    for (int row = 0; row < 7; row++)
                        for (int col = 0; col < 5; col++)
                            if (g[row * 5 + col] == '1') c.Set(x0 + d * 6 + col, 25 - row, ink);
                }
                return c;
            });
        }

        /// <summary>A zone flag: planted (cloth up), the one being fought for (half up) or still ahead (bare pole).</summary>
        public static Sprite Flag(int state, bool boss)
        {
            return Cached("flag_" + state + (boss ? "b" : ""), () =>
            {
                var c = new Px(12, 20);
                c.Box(2, 0, 1, boss ? 19 : 16, C("5a4a3a"));
                Color32 cloth = boss ? C("ffd24a") : C("d9475a");
                if (state == 2) { c.Box(3, boss ? 12 : 10, boss ? 8 : 6, boss ? 6 : 5, cloth); if (boss) c.Box(6, 14, 2, 2, Ink); }
                else if (state == 1) c.Box(3, 4, 5, 4, cloth);
                c.Box(1, 0, 3, 1, C("5a4a3a"));
                c.Outline();
                return c;
            });
        }

        /// <summary>Warm light pooled under a hero's feet while the cheese cart's frenzy lasts (G2): a flat oval, tinted by the view.</summary>
        public static Sprite Glow()
        {
            return Cached("glow", () =>
            {
                var c = new Px(44, 8);
                c.Oval(22, 4, 22, 4, C("ffc94a"));
                c.Oval(22, 4, 16, 3, C("ffe58a"));
                c.Oval(22, 4, 9, 2, C("fff6d0"));
                return c;
            });
        }

        /// <summary>The next goal's progress ring over the signpost (G6): 12 notches, <paramref name="filled"/> of them lit.</summary>
        public static Sprite GoalRing(int filled, bool hire)
        {
            filled = Math.Max(0, Math.Min(12, filled));
            return Cached("goalring_" + filled + (hire ? "h" : "a"), () =>
            {
                var c = new Px(22, 22);
                Color32 on = hire ? C("6fb6ff") : C("ffd24a"), off = C("5a4a3a"), face = C("f3e3c3");
                c.Oval(11, 11, 10.5f, 10.5f, Ink);
                for (int y = 0; y < 22; y++)
                    for (int x = 0; x < 22; x++)
                    {
                        float dx = x + 0.5f - 11, dy = y + 0.5f - 11, d = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (d > 9.6f || d < 6.6f) continue;
                        // clockwise from the top
                        double ang = Math.Atan2(dx, dy); if (ang < 0) ang += 2 * Math.PI;
                        int seg = (int)(ang / (2 * Math.PI) * 12);
                        c.Set(x, y, seg < filled ? on : off);
                    }
                c.Oval(11, 11, 6.6f, 6.6f, face);
                return c;
            });
        }

        /// <summary>A small flame over a burning enemy (G2, keyword burn), two flicker frames.</summary>
        public static Sprite Flame(int frame)
        {
            return Cached("flame_" + frame, () =>
            {
                var c = new Px(9, 12);
                bool a = frame == 0;
                c.Oval(4.5f, 3.5f, 3.5f, 3.5f, C("e8552f"));
                c.Tri(a ? 4 : 5, 3, 3, 8, C("e8552f"));
                c.Oval(4.5f, 3f, 2f, 2.2f, C("ffb340"));
                c.Tri(a ? 4 : 5, 3, 1, a ? 5 : 4, C("ffb340"));
                c.Box(4, 1, 1, 2, C("fff1a8"));
                c.Outline();
                return c;
            });
        }

        /// <summary>
        /// The dock building at the strip's right end (R4): a notice board on posts (the menu buttons sit on its plank)
        /// and the party's burrow HQ with a round door and a hanging money sign. Layout in art px, origin bottom-left:
        /// plank <see cref="DockBoard"/>, door <see cref="DockDoor"/>, money sign <see cref="DockSign"/>.
        /// A content-stream "hd_dock" must keep this layout at 2x (156x88; an older 156x80 one is lifted, see <see cref="LiftSign"/>).
        /// </summary>
        public const int DockW = 78, DockH = 44;
        public struct Area { public int x, y, width, height; public Area(int x, int y, int w, int h) { this.x = x; this.y = y; width = w; height = h; } }
        public static readonly Area DockBoard = new Area(1, 13, 28, 21), DockDoor = new Area(49, 0, 12, 14), DockSign = new Area(38, 31, 34, 9);

        // the teapot's lid knob, hidden behind the money sign in the 156x80 art (tools/world_src/teapot.png rows 6-13, hd_dock's colours)
        private const int KnobX = 103;
        private static readonly string[] Knob =
        {
            ".....kkkk......",
            "....kyyyyAk....",
            "...kyEyyyyk....",
            "..kyByyyyAAk...",
            "..kyyyyyyAAk...",
            "...kyyyAAAkk...",
            "...ksAAAAAk....",
            "kkkhijjjjjkkkkk"
        };

        /// <summary>
        /// 12-25: the money sign hung over the teapot's lid and hid its knob. Until the art itself is drawn 8 px taller
        /// (asked of C), an 80-row dock gets 8 more rows here: the sign stays at the top, all else moves down from it, and
        /// the strip of lid that shows again gets its knob. An 88-row sprite is left alone.
        /// </summary>
        private static void LiftSign(string key, bool knob)
        {
            var src = PixelArt.Get(key);
            if (src == null || src.Height != 80 || src.Width != 156) return;
            const int up = 8, x0 = 75, x1 = 144, signRows = 27; // the sign with its ropes and outline: columns x0..x1, the top 27 rows
            string none = new string('.', src.Width);
            var rows = new string[src.Height + up];
            for (int y = 0; y < rows.Length; y++)
            {
                string body = y < up ? none : src.Rows[y - up];
                string mid = y < signRows ? src.Rows[y].Substring(x0, x1 - x0 + 1) : y < signRows + up ? none.Substring(0, x1 - x0 + 1) : body.Substring(x0, x1 - x0 + 1);
                var row = (body.Substring(0, x0) + mid + body.Substring(x1 + 1)).ToCharArray();
                if (knob && y == signRows - 1) for (int i = x0; i <= x1; i++) if (row[i] != '.') row[i] = 'k'; // the sign's lower outline ran through the lid: all outline now
                int k = y - signRows;
                if (knob && k >= 0 && k < Knob.Length)
                    for (int i = 0; i < Knob[k].Length; i++) if (Knob[k][i] != '.') row[KnobX + i] = Knob[k][i];
                rows[y] = new string(row);
            }
            PixelArt.All[key] = new PixelSprite { Name = src.Name, Rows = rows, Palette = src.Palette };
        }

        public static Sprite Dock(string biome)
        {
            LiftSign("hd_dock", true); LiftSign("lit_hd_dock", false); // once: 88 rows after the first call
            var worn = Biomed("dock", biome);
            if (worn != null) return worn;
            return Cached("dock", () =>
            {
                var c = new Px(DockW, DockH);
                Color32 wood = C("b08858"), woodDark = C("7a5434"), woodLight = C("c8a070");
                // notice board
                c.Box(4, 0, 2, 14, woodDark); c.Box(24, 0, 2, 14, woodDark);
                c.Box(DockBoard.x - 1, DockBoard.y - 1, DockBoard.width + 2, DockBoard.height + 2, woodDark);
                c.Box(DockBoard.x, DockBoard.y, DockBoard.width, DockBoard.height, wood);
                for (int y = DockBoard.y + 3; y < DockBoard.y + DockBoard.height; y += 7) c.Box(DockBoard.x, y, DockBoard.width, 1, woodLight); // plank seams
                c.Box(DockBoard.x + 3, DockBoard.y + DockBoard.height, 3, 2, C("d9475a")); c.Box(DockBoard.x + 21, DockBoard.y + DockBoard.height, 3, 2, C("4a78b8")); // pins
                // burrow HQ
                c.Oval(55, 0, 23, 27, C("a07a50"));
                c.Oval(55, 18, 20, 9, C("6aa84f")); c.Oval(50, 22, 8, 4, C("8fd06a")); // turf roof
                c.Box(66, 26, 4, 9, C("6a5a5a")); c.Box(66, 35, 4, 1, C("ff9a40"));      // chimney
                c.Oval(55, 0, 6, 14, Ink); c.Oval(55, 0, 5, 13, C("4a2e20"));           // round door
                c.Box(58, 5, 1, 2, C("ffd24a"));                                         // knob
                c.Box(40, 8, 5, 5, Ink); c.Box(41, 9, 3, 3, C("ffe08a"));               // window
                c.Box(66, 8, 5, 5, Ink); c.Box(67, 9, 3, 3, C("ffe08a"));
                // hanging money sign
                c.Box(DockSign.x + 4, DockSign.y + DockSign.height, 1, 2, Ink); c.Box(DockSign.x + DockSign.width - 5, DockSign.y + DockSign.height, 1, 2, Ink);
                c.Box(DockSign.x, DockSign.y, DockSign.width, DockSign.height, woodDark);
                c.Box(DockSign.x + 1, DockSign.y + 1, DockSign.width - 2, DockSign.height - 2, C("e8d8b8"));
                c.Outline();
                return c;
            });
        }

        /// <summary>12x12 action icons for the row over the party: skill0 = rally horn, skill1 = cheese, push_on / push_off.</summary>
        public static Sprite ActionIcon(string key)
        {
            return Cached("act_" + key, () =>
            {
                var c = new Px(12, 12);
                switch (key)
                {
                    case "skill0": // a horn
                        c.Box(1, 5, 3, 3, C("e8c860"));
                        for (int x = 3; x < 10; x++) { int h = 1 + (x - 3) / 2; c.Box(x, 6 - h / 2 - (x > 7 ? 1 : 0), 1, h + (x > 7 ? 2 : 0), C("ffd24a")); }
                        c.Box(10, 2, 1, 8, C("fff0a0"));
                        break;
                    case "skill1": // a wedge of cheese
                        for (int y = 2; y < 9; y++) c.Box(1, y, 2 + (y - 2) * 9 / 7, 1, C("ffd24a"));
                        c.Box(1, 1, 10, 1, C("e8b830"));
                        c.Box(3, 4, 2, 1, C("e8b830")); c.Box(6, 3, 1, 1, C("e8b830")); c.Box(4, 7, 1, 1, C("e8b830"));
                        break;
                    case "push_off": // two pause bars
                        c.Box(3, 2, 2, 8, C("f0f0f0")); c.Box(7, 2, 2, 8, C("f0f0f0"));
                        break;
                    default: // advance: an arrow pointing on
                        c.Box(1, 5, 6, 2, C("f0f0f0"));
                        for (int i = 0; i < 4; i++) c.Box(7 + i, 2 + i, 1, 8 - 2 * i, C("f0f0f0"));
                        break;
                }
                c.Outline();
                return c;
            });
        }

        /// <summary>The way into the next zone at the far right: a burrow mouth in the biome's stone.</summary>
        public static Sprite Gate(string biome)
        {
            return Cached("gate_" + biome, () =>
            {
                var c = new Px(36, 30);
                Color32 stone = biome == "sewer" ? C("5a6a66") : biome == "catcastle" ? C("a8988a") : biome == "owltower" ? C("4a4a6a") : biome == "mushroom" ? C("6a5a6a") : C("8a8a80");
                c.Oval(18, 0, 16, 26, stone);
                c.Oval(18, 0, 8, 16, Ink);
                for (int k = 0; k < 6; k++) c.Box(5 + k * 5, 6 + (k * 7) % 14, 2, 1, C("ffffff")); // chips in the rock
                c.Box(10, 0, 16, 1, C("4a3a2a"));
                c.Outline();
                return c;
            });
        }
    }
}
