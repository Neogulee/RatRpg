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

        public static Sprite Get(string key)
        {
            Sprite s;
            if (Cache.TryGetValue(key, out s)) return s;
            var ps = PixelArt.Get(key);
            if (ps == null) { Debug.LogWarning("Missing sprite " + key); return null; }
            s = Build(ps);
            Cache[key] = s;
            return s;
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
                case "sparrow": case "bat": case "owl_sage": case "great_owl": case "sewer_croc": case "snake":
                    return true;
            }
            return false;
        }
    }
}
