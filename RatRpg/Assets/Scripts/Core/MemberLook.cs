using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>
    /// What makes one teahouse rat look different from another of the same job (12-25: every slinger on the notice board
    /// had the same face). Member.Look picks a fur, hair and eye colour: the class's sprite with those palette entries
    /// swapped (the art is a character grid + palette, so colours need no new art). Since 12-26 it also picks a hair
    /// style (the same girl with her hair redrawn, tools/hero_styles.py: "hero_&lt;key&gt;...~s1", "~s2") and the colour
    /// of her dress or capelet. Nothing is saved for this: all of it is read off the Look number a member already has.
    /// The founding four (NameIndex &lt; 0) keep the looks they were drawn with.
    /// </summary>
    public static class MemberLook
    {
        // light, shade. Index 0 = as drawn (tools/heroes_tea.py EAR / EAR_S).
        private static readonly string[][] Fur =
        {
            new[] { "c4bcc8", "9e94a6" }, // grey (drawn)
            new[] { "b89478", "8e6c54" }, // brown
            new[] { "ead8b8", "c4ac8a" }, // cream
            new[] { "f0eef4", "c6c0d0" }, // white
            new[] { "767082", "545060" }, // charcoal
            new[] { "e0a468", "b47c48" }, // ginger
        };
        private static readonly string[][] Hair =
        {
            new[] { "9a6240", "6e4028" }, // chestnut (the keeper's) — the first four are tools/heroes_tea.py HAIR, as drawn
            new[] { "a8443a", "7a2c26" }, // auburn (the slinger's)
            new[] { "f6e6ac", "d0b078" }, // cream (the herbalist's)
            new[] { "3a3440", "262230" }, // black (the embermage's)
            new[] { "d8d4e0", "aaa4b8" }, // silver
            new[] { "9a96a0", "6e6a76" }, // ash
            new[] { "e69ab0", "bc7490" }, // rose
        };
        // the iris colour each class is drawn with (tools/heroes_tea.py IRIS): what Apply swaps away
        private static readonly string[] OwnEyes = { "9a6a3a", "a83c48", "4a7a5a", "c2662a" }; // amber, cherry, green, ember
        private static readonly string[] Eyes = { "6a4a5a", "4a6a9a", "4a7a5a", "9a6a3a" }; // plum, blue, green, amber
        // the main garment's tones as drawn (index 0; tools/heroes_tea.py) and its other colours, one row per class
        private static readonly string[][][] Outfit =
        {
            new[] { new[] { "34406a" }, new[] { "7a3448" }, new[] { "3a6650" }, new[] { "5a3c78" } },                                      // the keeper's dress: navy, wine, forest, plum
            new[] { new[] { "7a9450", "566e3c" }, new[] { "6a8cb8", "486890" }, new[] { "d0a040", "a07828" }, new[] { "c8708c", "9c4c68" } }, // the slinger's capelet: moss, dusty blue, mustard, rose
            new[] { new[] { "86ac78", "6a9060", "547848", "3e5a32" }, new[] { "a898cc", "8c7cb4", "6c5c94", "50447a" },                       // the herbalist's dress: sage, lavender,
                    new[] { "e8a4a0", "d08884", "b06866", "8c4a4a" }, new[] { "88b8d8", "6c9cc0", "4c7ca0", "385c80" } },                     //   peach, sky
            new[] { new[] { "5c5866", "46424c", "34303a" }, new[] { "6c5088", "503a6c", "3a2a52" }, new[] { "4a5a88", "36446c", "283250" },   // the hearth keeper's capelet and dress: charcoal,
                    new[] { "884858", "6c3444", "502430" } },                                                                                //   violet, midnight, wine
        };
        public const int FurKinds = 6, HairKinds = 7, EyeKinds = 4, OutfitKinds = 4;
        private static readonly int[] StyleCount = new int[4]; // per class, 0 = not counted yet

        /// <summary>How many hair styles the class has drawn: 1 (the founder's) + the "~s1", "~s2" ... sets in PixelArt.</summary>
        public static int StylesOf(HeroClass c)
        {
            int k = (int)c % 4;
            if (StyleCount[k] == 0)
            {
                int n = 1;
                while (PixelArt.Get("hero_" + HeroDef.Get((HeroClass)k).Key + "~s" + n) != null) n++;
                StyleCount[k] = n;
            }
            return StyleCount[k];
        }

        public static bool IsPlain(Member m) { return m == null || m.NameIndex < 0; }

        public static int FurOf(Member m) { return Parts(m)[0]; }
        public static int HairOf(Member m) { return Parts(m)[1]; }
        public static int EyesOf(Member m) { return Parts(m)[2]; }
        /// <summary>0 = the hair the class was drawn with, 1.. = a redrawn style (below StylesOf).</summary>
        public static int StyleOf(Member m) { return Parts(m)[3]; }
        /// <summary>0 = the garment colour the class was drawn with, 1.. = another (below OutfitKinds).</summary>
        public static int OutfitOf(Member m) { return Parts(m)[4]; }

        /// <summary>fur, hair, eyes, hair style, outfit. Never the class's drawn colours (that face belongs to the founding hero).</summary>
        private static int[] Parts(Member m)
        {
            if (IsPlain(m)) return new[] { 0, (int)m.Class % 4, 0, 0, 0 };
            int look = m.Look < 0 ? -m.Look : m.Look;
            int fur = look % FurKinds, hair = (look / FurKinds) % HairKinds, eyes = (look / (FurKinds * HairKinds)) % EyeKinds;
            if (fur == 0 && hair == (int)m.Class % 4) fur = 1 + look / (FurKinds * HairKinds * EyeKinds) % (FurKinds - 1);
            // style and outfit come from the same number, stirred, so they do not march in step with the colours above
            // (and the colours a rat already had stay as they were)
            uint mix = unchecked((uint)look * 2654435761u);
            int style = (int)((mix >> 9) % (uint)StylesOf(m.Class)), outfit = (int)((mix >> 17) % OutfitKinds);
            return new[] { fur, hair, eyes, style, outfit };
        }

        /// <summary>"" for the founding four, else a short id of the combination ("~f2h4e1s1o3"): the sprite cache key and name
        /// (what follows "~" is dropped when a lit_ overlay is looked up).</summary>
        public static string Suffix(Member m)
        {
            if (IsPlain(m)) return "";
            var p = Parts(m);
            return "~f" + p[0] + "h" + p[1] + "e" + p[2] + "s" + p[3] + "o" + p[4];
        }

        /// <summary>The class sprite as this member wears it: her hair style's frame, in her colours (the same object when
        /// nothing changes). <paramref name="src"/> is the founder's frame ("hero_digger_walk0"); the style's frame of the
        /// same name + "~s1" is used when it is drawn, so a frame without one falls back to the founder's hair.</summary>
        public static PixelSprite Apply(PixelSprite src, Member m)
        {
            if (src == null || IsPlain(m)) return src;
            var p = Parts(m);
            int own = (int)m.Class % 4;
            var art = (p[3] > 0 ? PixelArt.Get(src.Name + "~s" + p[3]) : null) ?? src;
            var swap = new Dictionary<string, string>();
            swap[Fur[0][0]] = Fur[p[0]][0]; swap[Fur[0][1]] = Fur[p[0]][1];
            swap[Hair[own][0]] = Hair[p[1]][0]; swap[Hair[own][1]] = Hair[p[1]][1];
            swap[OwnEyes[own]] = Eyes[p[2]];
            var drawn = Outfit[own][0]; var worn = Outfit[own][p[4]];
            for (int i = 0; i < drawn.Length; i++) swap[drawn[i]] = worn[i];
            var pal = new Dictionary<char, string>();
            foreach (var kv in art.Palette)
            {
                string to;
                pal[kv.Key] = kv.Value != null && swap.TryGetValue(kv.Value, out to) ? to : kv.Value;
            }
            return new PixelSprite { Name = src.Name + Suffix(m), Rows = art.Rows, Palette = pal };
        }
    }
}
