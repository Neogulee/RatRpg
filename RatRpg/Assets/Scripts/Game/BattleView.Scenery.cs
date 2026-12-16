using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // Sky, ground, props and the biome look.
    public sealed partial class BattleView
    {
        /// <summary>Places props from their fractions; sky props spread over whatever height the window has.</summary>
        private void LayoutDecor()
        {
            var size = _rt.rect.size;
            if (size.x == _laidOutFor.x && size.y == _laidOutFor.y) return;
            _laidOutFor = size;
            float skyLow = GroundY + 95, skyHigh = Mathf.Max(skyLow + 70, size.y - 70); // stay under the header
            for (int i = 0; i < _decor.Count; i++)
            {
                bool sky = i >= 10;
                float y = sky ? skyLow + _decorFy[i] * (skyHigh - skyLow) : 2 + _decorFy[i];
                _decor[i].anchoredPosition = new Vector2(_decorFx[i] * size.x, y);
            }
        }

        private Color _skyBase = Color.white;

        /// <summary>Within a biome the sky drifts from morning to dusk zone by zone, so long biomes still change.</summary>
        private void ApplyTimeOfDay()
        {
            if (_biomeKey == "sewer" || _biomeKey == "owltower") { _sky.color = _skyBase; return; } // underground / already night
            int k = (G.S.Zone - 1) % BiomeDef.ZonesPerBiome;
            float t = k / (float)Mathf.Max(1, BiomeDef.ZonesPerBiome - 1);
            Color c = _skyBase;
            if (t < 0.25f) c = Color.Lerp(new Color(1f, 0.86f, 0.7f), _skyBase, 0.72f + t / 0.25f * 0.28f);        // morning glow
            else if (t > 0.6f) c = Color.Lerp(_skyBase, new Color(0.98f, 0.62f, 0.5f), (t - 0.6f) / 0.4f * 0.55f); // toward dusk
            _sky.color = c;
        }

        private void ApplyBiome()
        {
            var b = BiomeDef.ForZone(G.S.Zone);
            if (b.Key == _biomeKey) { ApplyTimeOfDay(); return; }
            _biomeKey = b.Key;
            _tilesFor = -1; // new biome, new ground tile
            string sky, ground;
            string[] groundDeco, skyDeco;
            switch (b.Key)
            {
                case "mushroom": sky = "4b3b6b"; ground = "4f6a34"; groundDeco = new[] { "deco_mushroom", "deco_grass", "deco_mushroom", "deco_fern" }; skyDeco = new[] { "deco_star", "deco_firefly" }; break;
                case "sewer": sky = "2a3436"; ground = "46544a"; groundDeco = new[] { "deco_rock", "deco_pipe", "deco_puddle" }; skyDeco = new[] { "deco_drip", "deco_pipe", "deco_grate" }; break;
                case "catcastle": sky = "6f5f8f"; ground = "8a7a6a"; groundDeco = new[] { "deco_brick", "deco_rock", "deco_yarn" }; skyDeco = new[] { "deco_banner", "deco_brick", "deco_window" }; break;
                case "owltower": sky = "1c2444"; ground = "3a3a58"; groundDeco = new[] { "deco_brick", "deco_rock", "deco_books" }; skyDeco = new[] { "deco_star", "deco_star", "deco_feather", "deco_star", "deco_star", "deco_moon" }; break; // one moon
                default: sky = "8fcff0"; ground = "6aa84f"; groundDeco = new[] { "deco_grass", "deco_flower", "deco_rock", "deco_clover" }; skyDeco = new[] { "deco_cloud", "deco_butterfly" }; break;
            }
            Color hill;
            switch (b.Key)
            {
                case "mushroom": hill = new Color(0.55f, 0.5f, 0.75f); break;
                case "sewer": hill = Color.clear; break; // underground: no horizon
                case "catcastle": hill = new Color(0.85f, 0.78f, 0.95f); break;
                case "owltower": hill = new Color(0.3f, 0.36f, 0.6f); break;
                default: hill = Color.white; break;
            }
            for (int i = 0; i < _hills.Count; i++)
            {
                var img = _hills[i].GetComponent<Image>();
                img.sprite = SpriteFactory.Get("prop_deco_hill");
                img.color = hill;
                img.enabled = hill.a > 0 && img.sprite != null;
                if (img.sprite != null) _hills[i].sizeDelta = new Vector2(img.sprite.rect.width * (4 + i % 2), img.sprite.rect.height * (3 + i % 3));
            }
            _laidOutFor = Vector2.zero;
            _skyBase = UiKit.Hex(sky);
            ApplyTimeOfDay();
            _ground.color = UiKit.Hex(ground);
            for (int i = 0; i < _decor.Count; i++)
            {
                var img = _decor[i].GetComponent<Image>();
                bool skySlot = i >= 10;
                string key = skySlot ? (skyDeco == null ? null : skyDeco[i % skyDeco.Length]) : groundDeco[i % groundDeco.Length];
                img.enabled = key != null;
                if (key == null) continue;
                img.sprite = SpriteFactory.Get("prop_" + key);
                if (img.sprite != null) _decor[i].sizeDelta = new Vector2(img.sprite.rect.width * 3, img.sprite.rect.height * 3);
            }
        }
    }
}
