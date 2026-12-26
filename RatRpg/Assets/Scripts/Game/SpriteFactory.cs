using System;
using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;

namespace RatRpg.Unity
{
    /// <summary>Turns the text-grid pixel art in Core/PixelArt.cs into crisp point-filtered sprites.</summary>
    public static class SpriteFactory
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> Missing = new HashSet<string>();
        /// <summary>Sprites built so far, one small texture each (for the [perf] line).</summary>
        public static int Count { get { return Cache.Count; } }

        public static Sprite Get(string key)
        {
            Sprite s;
            if (Cache.TryGetValue(key, out s)) return s;
            var ps = PixelArt.Get(key);
            if (ps == null)
            {
                // once per key: an optional frame asked for every frame filled the log (12-23 playtest: 765 lines of rock_b/puddle_b/grate_b)
                if (Missing.Add(key)) Debug.LogWarning("Missing sprite " + key);
                return null;
            }
            s = Build(ps);
            Cache[key] = s;
            return s;
        }

        /// <summary>A hero frame in one burrow rat's own colours (fur, hair, eyes from Member.Look); the founding four as drawn.</summary>
        public static Sprite Get(string key, Member m)
        {
            if (MemberLook.IsPlain(m)) return Get(key);
            string look = MemberLook.Suffix(m);
            Dictionary<string, Sprite> frames;
            if (!Looks.TryGetValue(look, out frames)) Looks[look] = frames = new Dictionary<string, Sprite>();
            Sprite s;
            if (frames.TryGetValue(key, out s)) return s;
            var ps = PixelArt.Get(key);
            if (ps == null) return null; // optional frames (_cheer, _blink) are asked for with a fallback
            s = Build(MemberLook.Apply(ps, m));
            frames[key] = s;
            return s;
        }

        // One set of frames per look (UI-35). The notice board brings three new looks at every refresh, and the looks of rats who
        // never came or left stayed here for good: PruneLooks drops them.
        private static readonly Dictionary<string, Dictionary<string, Sprite>> Looks = new Dictionary<string, Dictionary<string, Sprite>>();
        private static readonly HashSet<string> Idle = new HashSet<string>();

        /// <summary>Looks with frames in memory.</summary>
        public static int LookCount { get { return Looks.Count; } }

        /// <summary>
        /// Destroy the frames of looks nobody wears. A look goes at the second call in a row that finds it unused, so a picture
        /// on its way out (a list about to be rebuilt, a rat leaving the strip) never loses its sprite while still shown.
        /// </summary>
        public static void PruneLooks(HashSet<string> worn)
        {
            var drop = new List<string>();
            foreach (var look in Looks.Keys)
            {
                if (worn.Contains(look)) Idle.Remove(look);
                else if (!Idle.Add(look)) drop.Add(look);
            }
            foreach (var look in drop)
            {
                foreach (var s in Looks[look].Values)
                {
                    if (s == null) continue;
                    UnityEngine.Object.Destroy(s.texture);
                    UnityEngine.Object.Destroy(s);
                }
                Looks.Remove(look);
                Idle.Remove(look);
            }
        }

        private static Sprite Build(PixelSprite ps)
        {
            int w = ps.Width, h = ps.Height;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            var colors = new Dictionary<char, Color32>();
            foreach (var kv in ps.Palette)
            {
                if (kv.Value == null) { colors[kv.Key] = new Color32(0, 0, 0, 0); continue; }
                int v = Convert.ToInt32(kv.Value, 16);
                colors[kv.Key] = new Color32((byte)((v >> 16) & 255), (byte)((v >> 8) & 255), (byte)(v & 255), 255);
            }
            for (int y = 0; y < h; y++)
            {
                string row = ps.Rows[h - 1 - y]; // texture origin is bottom-left
                for (int x = 0; x < w; x++) px[y * w + x] = colors[row[x]];
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 1f);
            sp.name = ps.Name;
            return sp;
        }

        /// <summary>Should this enemy sprite be mirrored so it faces the party (left)?</summary>
        public static bool FacesRight(string enemyKey)
        {
            switch (enemyKey)
            {
                case "sparrow": case "sewer_croc": case "snake":
                    return true;
            }
            return false;
        }
    }
}
