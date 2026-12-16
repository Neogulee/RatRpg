using System;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Glance signals (B3): a soft pulse along the battle strip's edges when something is worth a look
    /// while the player is busy elsewhere — the cheese cart, a good moment to migrate, a wall worth a hint.
    /// </summary>
    public sealed class EdgeGlow : MonoBehaviour
    {
        public enum Reason { None, Migrate, Wall, Cart, Pup }

        private const float Thickness = 3f;
        public const float WallPulseTime = 6f;

        private UiRoot _ui;
        private Image[] _edges;
        private float _wallUntil = -1f, _phase, _check;
        private bool _migrateWas, _cartWas, _pupWas;

        /// <summary>What the strip is pulsing for right now (preview checks read it).</summary>
        public Reason Current { get; private set; }

        public void Init(UiRoot ui)
        {
            _ui = ui;
            var rt = (RectTransform)transform;
            _edges = new Image[4];
            for (int i = 0; i < 4; i++) _edges[i] = UiKit.Image("Edge" + i, rt, new Color(0, 0, 0, 0));
            UiKit.Place(_edges[0].rectTransform, 0, 1, 1, 1, 0, -Thickness, 0, 0);   // top
            UiKit.Place(_edges[1].rectTransform, 0, 0, 1, 0, 0, 0, 0, -Thickness);   // bottom
            UiKit.Place(_edges[2].rectTransform, 0, 0, 0, 1, 0, 0, -Thickness, 0);   // left
            UiKit.Place(_edges[3].rectTransform, 1, 0, 1, 1, -Thickness, 0, 0, 0);   // right
            // a twinkle in two corners at each pulse's peak (C's 3-frame sparkle, played 0-1-2-1-0)
            _sparkles = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                _sparkles[i] = UiKit.Icon("Sparkle", rt, "cue_sparkle_0", 3);
                _sparkles[i].gameObject.SetActive(false);
            }
            UiKit.PlaceAt(_sparkles[0].rectTransform, 1, 1, -20, -70, 27, 24);   // upper right, under the header
            UiKit.PlaceAt(_sparkles[1].rectTransform, 0, 0, 20, 30, 27, 24);     // lower left, on the ground
            for (int f = 0; f < 3; f++) _sparkleFrames[f] = SpriteFactory.Get("cue_sparkle_" + f);
        }

        private Image[] _sparkles;
        private readonly Sprite[] _sparkleFrames = new Sprite[3];
        private static readonly int[] SparkleOrder = { 0, 1, 2, 1, 0 };
        private const float SparkleFrame = 0.08f;

        /// <summary>Which sparkle frame shows at this point of the pulse (-1 = none): the 5-frame twinkle is centred on the peak.</summary>
        private int SparkleAt(float phase, float period)
        {
            float t = (phase - 0.5f) * period + SparkleOrder.Length * SparkleFrame / 2f; // seconds since the twinkle began
            int i = (int)Math.Floor(t / SparkleFrame);
            return i >= 0 && i < SparkleOrder.Length ? SparkleOrder[i] : -1;
        }

        /// <summary>The wall hint went out: pulse for a few seconds.</summary>
        public void PulseWall()
        {
            _wallUntil = Time.unscaledTime + WallPulseTime;
            UiRoot.RaiseAttention("wall");
        }

        private void Update()
        {
            var g = _ui.Game;
            if (g == null) return;
            if ((_check -= Time.unscaledDeltaTime) <= 0)
            {
                _check = 0.5f;
                bool quiet = UiRoot.QuietToasts;
                bool cart = g.CartVisible && !quiet; // frequent, so not in "important only"
                bool migrate = !g.S.AutoMigrate && g.PendingAcorns() >= g.S.Acorns + 1 && AutoPlayer.ShouldPrestige(g, g.SecondsSinceProgress);
                bool wall = Time.unscaledTime < _wallUntil;
                bool pup = g.PupVisible; // rare and worth more than the cart: shows even in "important only"
                if (pup && !_pupWas) UiRoot.RaiseAttention("pup");
                _pupWas = pup;
                if (cart && !_cartWas) UiRoot.RaiseAttention("cart");
                if (migrate && !_migrateWas) UiRoot.RaiseAttention("migrate");
                _cartWas = cart; _migrateWas = migrate;
                Current = pup ? Reason.Pup : cart ? Reason.Cart : wall ? Reason.Wall : migrate ? Reason.Migrate : Reason.None;
            }
            if (Current == Reason.None)
            {
                if (_edges[0].color.a > 0) foreach (var e in _edges) e.color = new Color(0, 0, 0, 0);
                foreach (var sp in _sparkles) if (sp.gameObject.activeSelf) sp.gameObject.SetActive(false);
                return;
            }
            // a slow breath, not a blink: 0 → 0.55 → 0 over ~2.4s (cart a little quicker)
            float period = Current == Reason.Cart || Current == Reason.Pup ? 1.6f : 2.4f;
            _phase = (_phase + Time.unscaledDeltaTime / period) % 1f;
            float a = 0.55f * (0.5f - 0.5f * (float)System.Math.Cos(_phase * 2.0 * System.Math.PI));
            Color c = Current == Reason.Pup ? UiKit.Hex("ff9ed2") : Current == Reason.Cart ? UiKit.Hex("ffd34d") : Current == Reason.Wall ? UiKit.Hex("ff9a3c") : UiKit.Hex("7fe07a");
            c.a = a;
            foreach (var e in _edges) e.color = c;
            int frame = SparkleAt(_phase, period);
            foreach (var sp in _sparkles)
            {
                bool show = frame >= 0 && _sparkleFrames[frame] != null;
                if (sp.gameObject.activeSelf != show) sp.gameObject.SetActive(show);
                if (show) sp.sprite = _sparkleFrames[frame];
            }
        }

        /// <summary>For checks: is a twinkle showing right now?</summary>
        public bool SparkleShowing { get { return _sparkles != null && _sparkles[0].gameObject.activeSelf; } }
    }
}
