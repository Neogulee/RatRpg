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

        // ---- day and night (C's B plan, user's choice; docs/art/daynight_in_game.png): no sky colour any more — the
        // far and middle bands swap to the phase's art, the world and the heroes are tinted, lamps and windows light up
        // (lit_ overlays), fireflies at night. A phase change eases over about a second.
        private DayNight.Look _look = DayNight.For("meadow", DayPhase.Day);
        private string _lookBiome;
        private DayPhase _lookPhase;
        private Color _tintNow = Color.white, _tintTarget = Color.white, _heroTintNow = Color.white, _heroTintTarget = Color.white;

        /// <summary>The far/middle band art for this phase (C), falling back to the plain band.</summary>
        private Sprite PhaseBand(Sprite plain, string layer)
        {
            if (string.IsNullOrEmpty(_look.BandSuffix)) return plain;
            string key = "hd_" + layer + "_" + _biomeKey + _look.BandSuffix;
            return PixelArt.Get(key) != null ? SpriteFactory.Get(key) : plain;
        }

        /// <summary>The lit_ overlay of a sprite (windows, lamps, lanterns) when it exists and the phase lights it.</summary>
        private Sprite LitOf(Sprite sp)
        {
            if (sp == null || _look.Lit <= 0) return null;
            string name = sp.name;
            int look = name.IndexOf('~'); // a burrow rat's own colours (MemberLook): the lamp is the class sprite's
            if (look >= 0) name = name.Substring(0, look);
            string key = "lit_" + name;
            return PixelArt.Get(key) != null ? SpriteFactory.Get(key) : null;
        }

        /// <summary>The world's day/night tint right now (the dock building uses it too).</summary>
        public Color WorldTint { get { return _tintNow; } }
        /// <summary>Light a building's windows at dusk and night (its lit_ overlay, kept in step with its sprite).</summary>
        public void LightUp(Image img) { if (img != null) SyncLit(img); }

        private readonly Dictionary<Image, Image> _litImgs = new Dictionary<Image, Image>();

        /// <summary>Keep a child overlay over <paramref name="img"/> showing its lit_ frame (or hide it).</summary>
        private void SyncLit(Image img)
        {
            var lit = LitOf(img.sprite);
            Image o;
            if (!_litImgs.TryGetValue(img, out o))
            {
                if (lit == null) return;
                o = UiKit.Image("Lit", img.transform, Color.white);
                UiKit.Place(o.rectTransform, 0, 0, 1, 1);
                _litImgs[img] = o;
            }
            bool on = lit != null;
            if (o.gameObject.activeSelf != on) o.gameObject.SetActive(on);
            if (!on) return;
            if (o.sprite != lit) o.sprite = lit;
            o.color = new Color(1f, 1f, 1f, _look.Lit);
        }

        private void UpdateDayNight(float dt)
        {
            float step = dt * 1.2f; // ~1 s
            _tintNow = MoveColor(_tintNow, _tintTarget, step);
            _heroTintNow = MoveColor(_heroTintNow, _heroTintTarget, step);
            Color t = _tintNow;
            foreach (var im in _tiles) if (im.color != t) im.color = t;
            foreach (var im in _ends) if (im != null && im.color != t) im.color = t;
            foreach (var im in _edgeImgs) if (im.color != t) im.color = t;
            for (int i = 0; i < _propsUsed && i < _propImgs.Count; i++) if (_propImgs[i].color != t) _propImgs[i].color = t;
            for (int i = 0; i < _sceneryUsed && i < _sceneryImgs.Count; i++) if (_sceneryImgs[i].color != t) _sceneryImgs[i].color = t;
            foreach (var c in _critters) if (c.Img.color != t && c.Kind != "firefly") c.Img.color = t;
            for (int i = 0; i < _heroes.Length; i++) if (_heroes[i] != null) SyncLit(_heroes[i].Sprite);
        }

        private static Color MoveColor(Color a, Color b, float d)
        {
            return new Color(Mathf.MoveTowards(a.r, b.r, d), Mathf.MoveTowards(a.g, b.g, d), Mathf.MoveTowards(a.b, b.b, d), Mathf.MoveTowards(a.a, b.a, d));
        }

        /// <summary>Within a biome the sky drifts from morning to dusk zone by zone, so long biomes still change.</summary>
        private void ApplyTimeOfDay()
        {
            var phase = DayNight.PhaseOf(_biomeKey, (G.S.Zone - 1) % BiomeDef.ZonesPerBiome, BiomeDef.ZonesPerBiome);
            if (_biomeKey != _lookBiome || phase != _lookPhase)
            {
                bool first = _lookBiome == null;
                _lookBiome = _biomeKey; _lookPhase = phase;
                _look = DayNight.For(_biomeKey, phase);
                _tintTarget = UiKit.Hex(_look.World); _heroTintTarget = UiKit.Hex(_look.Hero);
                if (first) { _tintNow = _tintTarget; _heroTintNow = _heroTintTarget; }
                _worldDirty = true; // new bands and lit windows
            }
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
            _worldDirty = true; // new silhouettes, trees and gate
        }
    }
}
