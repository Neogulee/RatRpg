using System;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Glance signals (B3), user 12-18: no glowing rectangle any more (the strip is screen-sized, its edges would draw the
    /// window's shape in the air). The signal is a twinkle over the thing itself — the cart, the lost pup, the dock's
    /// migrate board, the signpost when stuck at a wall — on top of the arrows already there. The reasons and
    /// <see cref="UiRoot.AttentionWanted"/> (taskbar flash) are unchanged.
    /// </summary>
    public sealed class EdgeGlow : MonoBehaviour
    {
        public enum Reason { None, Migrate, Wall, Cart, Pup }

        public const float WallPulseTime = 6f;

        private UiRoot _ui;
        private float _wallUntil = -1f, _phase, _check;
        private bool _migrateWas, _cartWas, _pupWas;

        /// <summary>What the strip is signalling right now (preview checks read it).</summary>
        public Reason Current { get; private set; }

        public void Init(UiRoot ui)
        {
            _ui = ui;
            var rt = (RectTransform)transform;
            _sparkle = UiKit.Icon("Sparkle", rt, "cue_sparkle_0", 3);
            _sparkle.gameObject.SetActive(false);
            for (int f = 0; f < 3; f++) _sparkleFrames[f] = SpriteFactory.Get("cue_sparkle_" + f);
        }

        private Image _sparkle;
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

        /// <summary>The wall hint went out: signal for a few seconds.</summary>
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
            Vector2? at = Current == Reason.None ? null : _ui.CueAnchor(Current);
            if (at == null)
            {
                if (_sparkle.gameObject.activeSelf) _sparkle.gameObject.SetActive(false);
                return;
            }
            float period = Current == Reason.Cart || Current == Reason.Pup ? 1.6f : 2.4f;
            _phase = (_phase + Time.unscaledDeltaTime / period) % 1f;
            int frame = SparkleAt(_phase, period);
            bool show = frame >= 0 && _sparkleFrames[frame] != null;
            if (_sparkle.gameObject.activeSelf != show) _sparkle.gameObject.SetActive(show);
            if (!show) return;
            _sparkle.sprite = _sparkleFrames[frame];
            var p = at.Value;
            UiKit.PlaceAt(_sparkle.rectTransform, 0, 0, p.x + 10, p.y + 2, 27, 24, 0.5f, 0); // just above the thing, a little to the right
        }

        /// <summary>For checks: is a twinkle showing right now?</summary>
        public bool SparkleShowing { get { return _sparkle != null && _sparkle.gameObject.activeSelf; } }
    }
}
