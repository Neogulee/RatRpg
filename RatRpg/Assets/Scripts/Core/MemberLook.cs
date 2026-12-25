using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>
    /// What makes one burrow rat look different from another of the same job (12-25: every slinger on the notice board
    /// had the same face). Member.Look picks a fur, hair and eye colour; the sprite itself is the class's, with those
    /// palette entries swapped (the art is a character grid + palette, so no new art is stored). The founding four
    /// (NameIndex &lt; 0) keep the looks they were drawn with.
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
        public const int FurKinds = 6, HairKinds = 7, EyeKinds = 4;

        public static bool IsPlain(Member m) { return m == null || m.NameIndex < 0; }

        public static int FurOf(Member m) { return Parts(m)[0]; }
        public static int HairOf(Member m) { return Parts(m)[1]; }
        public static int EyesOf(Member m) { return Parts(m)[2]; }

        /// <summary>fur, hair, eyes. Never the class's drawn combination (that face belongs to the founding hero).</summary>
        private static int[] Parts(Member m)
        {
            if (IsPlain(m)) return new[] { 0, (int)m.Class % 4, 0 };
            int look = m.Look < 0 ? -m.Look : m.Look;
            int fur = look % FurKinds, hair = (look / FurKinds) % HairKinds, eyes = (look / (FurKinds * HairKinds)) % EyeKinds;
            if (fur == 0 && hair == (int)m.Class % 4) fur = 1 + look / (FurKinds * HairKinds * EyeKinds) % (FurKinds - 1);
            return new[] { fur, hair, eyes };
        }

        /// <summary>"" for the founding four, else a short id of the combination ("~f2h4e1"): the sprite cache key and name.</summary>
        public static string Suffix(Member m)
        {
            if (IsPlain(m)) return "";
            var p = Parts(m);
            return "~f" + p[0] + "h" + p[1] + "e" + p[2];
        }

        /// <summary>The class sprite with this member's colours (the same object when nothing changes).</summary>
        public static PixelSprite Apply(PixelSprite src, Member m)
        {
            if (src == null || IsPlain(m)) return src;
            var p = Parts(m);
            int own = (int)m.Class % 4;
            var swap = new Dictionary<string, string>();
            swap[Fur[0][0]] = Fur[p[0]][0]; swap[Fur[0][1]] = Fur[p[0]][1];
            swap[Hair[own][0]] = Hair[p[1]][0]; swap[Hair[own][1]] = Hair[p[1]][1];
            swap[OwnEyes[own]] = Eyes[p[2]];
            var pal = new Dictionary<char, string>();
            foreach (var kv in src.Palette)
            {
                string to;
                pal[kv.Key] = kv.Value != null && swap.TryGetValue(kv.Value, out to) ? to : kv.Value;
            }
            return new PixelSprite { Name = src.Name + Suffix(m), Rows = src.Rows, Palette = pal };
        }
    }
}
