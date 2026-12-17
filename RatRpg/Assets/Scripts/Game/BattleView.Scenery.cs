using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // The opaque fallback's sky colour and the biome switch (the world itself: BattleView.World.cs).
    public sealed partial class BattleView
    {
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
            string sky;
            switch (b.Key)
            {
                case "mushroom": sky = "4b3b6b"; break;
                case "sewer": sky = "2a3436"; break;
                case "catcastle": sky = "6f5f8f"; break;
                case "owltower": sky = "1c2444"; break;
                default: sky = "8fcff0"; break;
            }
            _skyBase = UiKit.Hex(sky);
            ApplyTimeOfDay();
            _worldKey = ""; // new silhouettes, trees and gate
        }
    }
}
