using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // G5 first steps and notifications: same-kind toasts of one moment are bundled ("3 new hats!"), and the first-play tip
    // is a speech bubble with a bouncing arrow over the dock's party tab instead of a toast that names an old tab.
    public sealed partial class UiRoot
    {
        // ---- bundling: hats and achievements that arrive together (one unlock can trip several) ----
        private sealed class Pending { public string First; public List<string> Names = new List<string>(); public float Due; }
        private readonly Dictionary<GameEventType, Pending> _batches = new Dictionary<GameEventType, Pending>();
        private const float BatchWindow = 0.4f;

        /// <summary>Hold this toast if it is of a kind that comes in bursts; true = held (shown by <see cref="FlushBatches"/>).</summary>
        private bool Batch(GameEvent e, string msg)
        {
            if (e.Type != GameEventType.HatUnlocked && e.Type != GameEventType.Achievement) return false;
            Pending p;
            if (!_batches.TryGetValue(e.Type, out p)) { p = new Pending { First = msg, Due = Time.unscaledTime + BatchWindow }; _batches[e.Type] = p; }
            p.Names.Add(e.Type == GameEventType.HatUnlocked ? Loc.Get("hat_" + e.S) : Loc.AchievementName(e.S));
            return true;
        }

        private void FlushBatches()
        {
            if (_batches.Count == 0) return;
            List<GameEventType> done = null;
            foreach (var kv in _batches)
            {
                if (Time.unscaledTime < kv.Value.Due) continue;
                var p = kv.Value;
                string text = p.Names.Count <= 1 ? p.First
                    : kv.Key == GameEventType.HatUnlocked ? UiKit.Rich(Loc.F("hats_unlocked_many", p.Names.Count, FirstNames(p.Names)), UiKit.Accent)
                    : p.First + "  " + Loc.F("toast_and_more", p.Names.Count - 1);
                Toast(text, kv.Key == GameEventType.HatUnlocked ? 5f : 3.2f);
                if (done == null) done = new List<GameEventType>();
                done.Add(kv.Key);
            }
            if (done != null) foreach (var k in done) _batches.Remove(k);
        }

        /// <summary>Two names and "+N more": a toast is one line inside its pill (12-19: five hat names ran out of it).</summary>
        private static string FirstNames(List<string> names)
        {
            if (names.Count <= 2) return string.Join(", ", names.ToArray());
            return names[0] + ", " + names[1] + " " + Loc.F("toast_and_more", names.Count - 2);
        }

        // ---- the first-play guide: three short bubbles, one at a time, each pointing at the thing it is about (UI-26) ----
        // 1 the dock's party tab ("level up here"), 2 after the first level-up the signpost (its hover tells the next goal),
        // 3 from zone 2 the window buttons (the strip can be moved, put away, closed). Each goes for good once its thing was
        // done, or after a while. They only point: nothing to choose, nothing is held up.
        private RectTransform _guide, _guideTail;
        private Text _guideText;
        private float _guideT;
        private bool _guideFirst;           // the first one is on (a new game)
        private int _guideStep = -1;        // the one on screen
        private Vector2 _guideStripAt;
        public const string GuideSeenKey = "guide_party_seen";
        private static readonly string[] GuideKeys = { GuideSeenKey, "guide_sign_seen", "guide_move_seen" };
        private static readonly string[] GuideTexts = { "guide_party", "guide_sign", "guide_move" };
        private static readonly float[] GuideTime = { 180f, 40f, 40f };

        /// <summary>Which first-play bubble is up: 0 party tab, 1 signpost, 2 window buttons, -1 none (for the preview).</summary>
        public int GuideStep { get { return GuideShowing ? _guideStep : -1; } }
        /// <summary>Is a first-play guide bubble up (for the preview)?</summary>
        public bool GuideShowing { get { return _guide != null && _guide.gameObject.activeSelf; } }

        /// <summary>A new game: show the "level up here" bubble over the dock's party tab until the menu is opened once (or 3 minutes).</summary>
        public void StartGuide() { _guideFirst = !GuideSeen(0); }

        private static bool GuideSeen(int step) { return PlayerPrefs.GetInt(GuideKeys[step], 0) == 1; }

        /// <summary>The bubble that fits this moment, or -1. The later two are for beginners only: an old save has long found out.</summary>
        private int GuideDue()
        {
            if (_guideFirst && !GuideSeen(0)) return 0;
            var s = Game.S;
            int zone = RatRpg.Core.Game.ZoneOf(s.BestStageEver);
            if (s.Prestiges > 0 || zone > 3 || !GuideSeen(0)) return -1;
            if (!GuideSeen(1))
            {
                bool trained = false;
                for (int i = 0; i < s.HeroLevels.Length; i++) trained |= s.HeroLevels[i] > 1;
                if (trained) return 1;
            }
            return zone >= 2 && !GuideSeen(2) && _dock != null && _dock.WindowButtonsRect != null ? 2 : -1;
        }

        private void MakeGuide(int step)
        {
            RemoveGuide();
            var bubble = UiKit.Frame("Guide", _root, "ui_bubble", 2, UiKit.WithAlpha(UiKit.Bg, 0.9f));
            _guide = bubble.rectTransform;
            _guide.anchorMin = _guide.anchorMax = Vector2.zero;
            _guideText = UiKit.Text("T", _guide, Loc.Get(GuideTexts[step]), 11, TextAnchor.MiddleCenter, bubble.sprite != null ? UiKit.InkText : UiKit.Accent);
            UiKit.Place(_guideText.rectTransform, 0, 0, 1, 1, 8, 4, 8, 3);
            var tail = UiKit.Icon("Tail", _guide, "ui_bubble_tail", 2);
            _guideTail = tail.rectTransform;
            _guideTail.pivot = new Vector2(0.5f, 1f);
            if (tail.sprite == null) tail.gameObject.SetActive(false);
            _guide.sizeDelta = new Vector2(TipTextWidth(_guideText.text, _guideText.fontSize) + 22, _guideText.fontSize * 1.25f + 12);
            if (_guideStep != step) { _guideStep = step; _guideT = 0; _guideStripAt = _battleRt.offsetMin; } // a rebuilt screen (language, text size) goes on where it was
        }

        private void RemoveGuide()
        {
            if (_guide != null) Destroy(_guide.gameObject);
            _guide = null;
        }

        /// <summary>This one has done its work: never again.</summary>
        private void GuideDone(int step)
        {
            if (GuideSeen(step)) return;
            PlayerPrefs.SetInt(GuideKeys[step], 1); PlayerPrefs.Save();
            if (_guideStep == step) { RemoveGuide(); _guideStep = -1; }
        }

        private void UpdateGuide()
        {
            int due = GuideDue();
            if (due < 0) { if (_guide != null) { RemoveGuide(); _guideStep = -1; } return; }
            // out of the way of the menu, a question and the ending scene; its time stands still meanwhile
            bool quiet = PanelOpen || (_popupLayer != null && _popupLayer.childCount > 0) || (_battle != null && _battle.EndingPlaying);
            if (quiet) { if (_guide != null && _guide.gameObject.activeSelf) _guide.gameObject.SetActive(false); return; }
            if (_guide == null || _guideStep != due) MakeGuide(due);
            if (!_guide.gameObject.activeSelf) _guide.gameObject.SetActive(true);
            _guideT += Time.unscaledDeltaTime;
            var target = due == 0 ? _dock.TabRect(0) : due == 1 ? _battle.GoalRingRect ?? _battle.SignRect : _dock.WindowButtonsRect;
            bool done = _guideT > GuideTime[due] || target == null
                || (due == 1 && _tipSource != null && (_tipSource.transform == _battle.SignRect || _tipSource.transform == _battle.GoalRingRect))
                || (due == 2 && Mathf.Abs(_battleRt.offsetMin.x - _guideStripAt.x) + Mathf.Abs(_battleRt.offsetMin.y - _guideStripAt.y) > 4f);
            if (done) { GuideDone(due); return; }
            target.GetWorldCorners(_corners);
            float k = Mathf.Max(0.01f, _scaler.scaleFactor);
            float left = _corners[0].x / k, right = _corners[2].x / k, top = _corners[2].y / k, midY = (_corners[0].y + _corners[2].y) / 2f / k;
            float nudge = Mathf.Round(Mathf.Abs(Mathf.Sin(_guideT * 5f)) * 2f) * 2f; // a little push toward the thing, whole art pixels
            if (due == 1)
            {
                // over the signpost, the tail pointing down at it; near the strip's end the bubble slides in, the tail stays
                float w = _guide.sizeDelta.x, mid = (left + right) / 2f, x = Mathf.Max(w / 2f + 4f, mid);
                _guide.pivot = new Vector2(0.5f, 0f);
                _guide.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(top) + 14f - nudge);
                PointTail(new Vector2(0.5f, 0f), 0f, new Vector2(Mathf.Clamp(mid - x, 14f - w / 2f, w / 2f - 14f), 2f));
            }
            else
            {
                // beside the board, level with the button, the tail pointing right at it (the board's top edge carries the
                // window buttons, so pointing at a tab down from above would land on those)
                _guide.pivot = new Vector2(1f, 0.5f);
                _guide.anchoredPosition = new Vector2(left - 10 - 6 + nudge, midY);
                PointTail(new Vector2(1f, 0.5f), 90f, new Vector2(-2, 0)); // the downward tail turned to point right
            }
            _guide.SetAsLastSibling();
        }

        private void PointTail(Vector2 anchor, float turn, Vector2 at)
        {
            _guideTail.anchorMin = _guideTail.anchorMax = anchor;
            _guideTail.localEulerAngles = new Vector3(0, 0, turn);
            _guideTail.anchoredPosition = at;
        }
    }
}
