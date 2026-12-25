using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // The ending scene (G3): the great owl falls → the strip shakes and sparkles → the party cheers and hops → stars
    // twinkle and fireworks pop in the air over them while D's fanfare plays → then the old popup. ~6.5 s, a click on
    // the strip skips it. Six hours of play deserve more than a text box.
    public sealed partial class BattleView
    {
        public const float EndingLength = 6.5f;
        private float _endT = -1f;
        private System.Action _endThen;
        private Button _endSkip;
        private sealed class Star { public Image Img; public float Phase; public float Born; }
        private readonly List<Star> _stars = new List<Star>();
        private int _bursts;

        /// <summary>Is the ending scene on (the party cheers instead of idling)?</summary>
        public bool EndingPlaying { get { return _endT >= 0f; } }

        /// <summary>Play the scene, then call <paramref name="then"/> (the ending popup). Clicking the strip skips to it.</summary>
        public void PlayEnding(System.Action then)
        {
            if (EndingPlaying) { var prev = _endThen; _endThen = () => { if (prev != null) prev(); if (then != null) then(); }; return; }
            _endT = 0f;
            _endThen = then;
            _bursts = 0;
            _shake = Mathf.Max(_shake, 0.6f);
            // a see-through catcher over the whole strip: a click anywhere on it skips the scene
            _actionRow.gameObject.SetActive(false);
            _endSkip = UiKit.Button("EndingSkip", _rt, "", SkipEnding, 1, new Color(0, 0, 0, 0));
            UiKit.Place((RectTransform)_endSkip.transform, 0, 0, 1, 1, 0, 0, DockReserve != null ? DockReserve() : 0f, 0);
            UiKit.Tooltip(_endSkip, () => Loc.Get("ending_skip_hint"));
            // stars spread over the air above the party (fx units, like the fighters)
            var rng = new System.Random(7);
            for (int k = 0; k < 16; k++)
            {
                var img = UiKit.Icon("EndingStar", _fx, "cue_sparkle_0", k % 3 == 0 ? 3f : HeroScale); // some big, most small
                var r = img.rectTransform;
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.anchoredPosition = new Vector2(Mathf.Round((20f + (float)rng.NextDouble() * (DesignWidth - 40f)) / HeroScale) * HeroScale,
                                                 Mathf.Round((GroundY + 90f + (float)rng.NextDouble() * 80f) / HeroScale) * HeroScale); // inside the strip (it clips)
                img.gameObject.SetActive(false);
                _stars.Add(new Star { Img = img, Phase = (float)rng.NextDouble(), Born = 1.4f + k * 0.12f });
            }
        }

        private void SkipEnding() { if (EndingPlaying) FinishEnding(); }

        private void FinishEnding()
        {
            _endT = -1f;
            foreach (var s in _stars) if (s.Img) Destroy(s.Img.gameObject);
            _stars.Clear();
            if (_endSkip != null) { Destroy(_endSkip.gameObject); _endSkip = null; }
            _actionRow.gameObject.SetActive(true);
            var then = _endThen;
            _endThen = null;
            if (then != null) then();
        }

        private static readonly int[] TwinkleOrder = { 0, 1, 2, 1, 0 }; // C: 0→1→2→1→0, 0.08 s each

        private void AnimateEnding(float dt)
        {
            if (!EndingPlaying) return;
            _endT += dt;
            if (_endSkip != null)
            {
                if (_actionRow.gameObject.activeSelf) _actionRow.gameObject.SetActive(false); // nothing to press during the scene
                _endSkip.transform.SetAsLastSibling();
                _cart.transform.SetAsLastSibling(); _pup.transform.SetAsLastSibling(); // the cart and the pup stay clickable
                UiKit.Place((RectTransform)_endSkip.transform, 0, 0, 1, 1, 0, 0, DockReserve != null ? DockReserve() : 0f, 0); // the dock stays usable
            }
            PartyHappy(0.2f);
            // fireworks over the party: four bursts
            float[] at = { 0.9f, 1.7f, 2.5f, 3.4f };
            while (_bursts < at.Length && _endT >= at[_bursts])
            {
                var c = new Vector2(120f + _bursts * 110f, GroundY + 120f + (_bursts % 2) * 16f);
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * Mathf.PI / 4f;
                    Shoot("prop_sparkle", c, c + new Vector2(Mathf.Cos(ang) * 46f, Mathf.Sin(ang) * 36f), 0.55f, 3f, 6f, true);
                }
                _bursts++;
            }
            // stars come out one by one, twinkle, and fade with the end
            float fade = Mathf.Clamp01((EndingLength - _endT) / 0.6f);
            foreach (var s in _stars)
            {
                bool on = _endT >= s.Born;
                if (s.Img.gameObject.activeSelf != on) s.Img.gameObject.SetActive(on);
                if (!on) continue;
                float cyc = Mathf.Repeat((_endT - s.Born) / 0.6f + s.Phase, 1f); // a twinkle every 0.6 s; quiet in between
                int f = cyc < 0.66f ? TwinkleOrder[Mathf.Min(4, (int)(cyc / 0.66f * 5f))] : 0;
                var sp = SpriteFactory.Get("cue_sparkle_" + f);
                if (sp != null && s.Img.sprite != sp) s.Img.sprite = sp;
                s.Img.color = new Color(1f, 1f, 1f, fade * (cyc < 0.66f ? 1f : 0.55f));
            }
            if (_endT >= EndingLength) FinishEnding();
        }

        /// <summary>The cheering part of the scene. The fight goes on underneath (the next stage may already be marching), but the
        /// strip shows the cheer: no walk cycle, no lunges, no sliding ground (12-25: a march hid the cheer).</summary>
        private bool PartyCheering { get { return EndingPlaying && _endT >= 0.6f; } }

        /// <summary>Cheering lift for a hero during the scene: everyone jumps, out of step (whole art pixels).</summary>
        private float CheerLift(int i)
        {
            if (!PartyCheering) return -1f;
            return Mathf.Round(Mathf.Abs(Mathf.Sin(_endT * 6.5f + i * 0.8f)) * 7f) * HeroScale;
        }
    }
}
