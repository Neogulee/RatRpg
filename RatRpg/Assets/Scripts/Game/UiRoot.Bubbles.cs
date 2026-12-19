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

        // ---- the first-play guide ----
        private RectTransform _guide, _guideArrow, _guideTail;
        private Text _guideText;
        private float _guideT;
        public const string GuideSeenKey = "guide_party_seen";

        /// <summary>Is the first-play guide bubble up (for the preview)?</summary>
        public bool GuideShowing { get { return _guide != null && _guide.gameObject.activeSelf; } }

        /// <summary>Show the "level up here" bubble over the dock's party tab until the menu is opened once (or 3 minutes).</summary>
        public void StartGuide()
        {
            if (PlayerPrefs.GetInt(GuideSeenKey, 0) == 1 || _root == null) return;
            if (_guide != null) Destroy(_guide.gameObject);
            var bubble = UiKit.Frame("Guide", _root, "ui_bubble", 2, UiKit.WithAlpha(UiKit.Bg, 0.9f));
            _guide = bubble.rectTransform;
            _guide.anchorMin = _guide.anchorMax = Vector2.zero;
            _guide.pivot = new Vector2(0.5f, 0);
            bool parchment = bubble.sprite != null;
            _guideText = UiKit.Text("T", _guide, Loc.Get("guide_party"), 11, TextAnchor.MiddleCenter, parchment ? UiKit.InkText : UiKit.Accent);
            UiKit.Place(_guideText.rectTransform, 0, 0, 1, 1, 8, 4, 8, 3);
            var tail = UiKit.Icon("Tail", _guide, "ui_bubble_tail", 2);
            _guideTail = tail.rectTransform;
            if (tail.sprite != null)
            {
                var tr = tail.rectTransform;
                tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0); tr.pivot = new Vector2(0.5f, 1);
                tr.anchoredPosition = new Vector2(0, 2); // overlaps the bubble's bottom edge by one art pixel
            }
            else tail.gameObject.SetActive(false);
            var arrow = UiKit.Icon("GuideArrow", _root, "cue_arrow_down", 2);
            _guideArrow = arrow.rectTransform;
            _guideArrow.anchorMin = _guideArrow.anchorMax = Vector2.zero;
            _guideArrow.pivot = new Vector2(0.5f, 0);
            _guideT = 0;
        }

        private void GuideDone()
        {
            if (_guide == null) return;
            PlayerPrefs.SetInt(GuideSeenKey, 1); PlayerPrefs.Save();
            Destroy(_guide.gameObject); _guide = null;
            if (_guideArrow != null) { Destroy(_guideArrow.gameObject); _guideArrow = null; }
        }

        private void UpdateGuide()
        {
            if (_guide == null) return;
            _guideT += Time.unscaledDeltaTime;
            var tab = _dock != null ? _dock.TabRect(0) : null;
            if (_guideT > 180f || tab == null) { GuideDone(); return; }
            // beside the board, level with the party tab, the tail pointing right at it (the board's top edge carries the
            // window buttons, so pointing down from above would land on those)
            var c = new Vector3[4];
            tab.GetWorldCorners(c);
            float k = Mathf.Max(0.01f, _scaler.scaleFactor);
            float left = c[0].x / k, midY = (c[0].y + c[2].y) / 2f / k;
            float nudge = Mathf.Round(Mathf.Abs(Mathf.Sin(_guideT * 5f)) * 2f) * 2f; // a little push toward the tab, whole art pixels
            float w = TipTextWidth(_guideText.text, _guideText.fontSize) + 22, h = _guideText.fontSize * 1.25f + 12;
            _guide.sizeDelta = new Vector2(w, h);
            _guide.pivot = new Vector2(1f, 0.5f);
            _guide.anchoredPosition = new Vector2(left - 10 - 6 + nudge, midY);
            if (_guideTail != null)
            {
                _guideTail.anchorMin = _guideTail.anchorMax = new Vector2(1f, 0.5f);
                _guideTail.pivot = new Vector2(0.5f, 1f);
                _guideTail.localEulerAngles = new Vector3(0, 0, 90); // the downward tail turned to point right
                _guideTail.anchoredPosition = new Vector2(-2, 0);
            }
            _guideArrow.gameObject.SetActive(false);
            _guide.SetAsLastSibling(); _guideArrow.SetAsLastSibling();
        }
    }
}
