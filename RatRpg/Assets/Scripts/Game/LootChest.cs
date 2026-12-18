using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// The boss chest in the world (loot L1): it stands on the ground under the dock's notice board while chests are
    /// waiting — plain, silver, then gold bands for 1, 2, 3 waiting, the lid open while cards are on the table — hops when
    /// a new one arrives, and a click opens the pick-one-of-three board (<see cref="LootPopup"/>). Also the loot events'
    /// words: the first chest, a full shelf, an overflowing chest that opened itself, a synergy tier lighting up.
    /// Lives inside the dock's rect, so the click-through test already lets clicks reach it.
    /// </summary>
    public sealed class LootChest : MonoBehaviour
    {
        private UiRoot _ui;
        private BattleView _battle;
        private Image _art;
        private Text _count;
        private RectTransform _rt, _countRt;
        private string _shown = "";
        private float _hop, _idle, _laidK = -1;

        public Game G { get { return _ui.Game; } }

        /// <summary>Called by UiRoot right after the dock is built (the dock's rect is the parent).</summary>
        public void Init(UiRoot ui, BattleView battle)
        {
            _ui = ui;
            _battle = battle;
            _rt = UiKit.Rect("LootChest", transform);
            var b = UiKit.Button("Chest", _rt, "", () => LootPopup.Open(_ui), 10, new Color(1, 1, 1, 0));
            UiKit.Place(b.GetComponent<RectTransform>(), 0, 0, 1, 1);
            _art = UiKit.Image("Art", b.transform, Color.white);
            UiKit.Place(_art.rectTransform, 0, 0, 1, 1);
            UiKit.Tooltip(b, ChestTip);
            var pill = UiKit.Image("Count", _rt, LootArt.Cream);
            _countRt = pill.rectTransform;
            _count = UiKit.Text("N", pill.transform, "", 11, TextAnchor.MiddleCenter, LootArt.Ink);
            UiKit.Place(_count.rectTransform, 0, 0, 1, 1);
            _ui.Runner.OnEvent += OnEvent;
            Layout();
            Refresh();
        }

        private void OnDestroy()
        {
            if (_ui != null && _ui.Runner != null) _ui.Runner.OnEvent -= OnEvent;
        }

        private float K { get { return _battle.Zoom * 3f; } } // canvas units per dock art pixel (Dock.K)

        /// <summary>Under the notice board, between its legs, at the fighters' art density (half the dock's).</summary>
        private void Layout()
        {
            float k = K;
            _laidK = k;
            float s = k / 2f;
            var board = WorldArt.DockBoard;
            float w = 30 * s, h = 26 * s;
            float x = (board.x + board.width / 2f) * k - w / 2f;
            UiKit.PlaceAt(_rt, 0, 0, Mathf.Round(x), 0, w, h, 0, 0);
            UiKit.PlaceAt(_countRt, 1, 1, 2, 2, 16, 14, 1, 1);
        }

        private string ChestTip()
        {
            if (G.ChestOffer.Count > 0) return Loc.Get("chest_ground_open_tip");
            return Loc.F("chest_ground_tip", G.ChestsWaiting, Balance.ChestMax);
        }

        private void Update()
        {
            if (_ui == null || _battle == null) return;
            if (Mathf.Abs(K - _laidK) > 0.001f) Layout();
            Refresh();
            // a hop when a chest arrives, then a small one every few seconds while it waits (come and open me)
            _idle += Time.unscaledDeltaTime;
            if (_idle > 6f) { _idle = 0; if (_hop <= 0) _hop = 0.35f; }
            float lift = 0;
            if (_hop > 0)
            {
                _hop -= Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_hop / 0.35f);
                lift = Mathf.Round(Mathf.Sin(t * Mathf.PI) * 3) * (K / 2f); // whole art pixels
            }
            var p = _art.rectTransform;
            if (Mathf.Abs(p.anchoredPosition.y - lift) > 0.01f) p.anchoredPosition = new Vector2(0, lift);
        }

        private void Refresh()
        {
            int waiting = G.ChestsWaiting;
            bool open = G.ChestOffer.Count > 0;
            bool on = waiting > 0 || open;
            string key = on ? "chest_" + Mathf.Clamp(Mathf.Max(waiting, 1) - 1, 0, 2) + (open ? "_open" : "_closed") : "";
            string shown = key + "|" + waiting;
            if (shown == _shown) return;
            _shown = shown;
            _rt.gameObject.SetActive(on);
            if (!on) return;
            _art.sprite = SpriteFactory.Get(key);
            _countRt.gameObject.SetActive(waiting > 1);
            UiKit.SetText(_count, waiting.ToString());
        }

        private void OnEvent(GameEvent e)
        {
            if (!this) { if (_ui != null && _ui.Runner != null) _ui.Runner.OnEvent -= OnEvent; return; } // left behind by a UI rebuild
            switch (e.Type)
            {
                case GameEventType.ChestReady:
                    _hop = 0.35f; _idle = 0;
                    UiRoot.RaiseAttention("chest"); // the platform blinks only for a full shelf (GameRunner, E)
                    if (G.S.ChestsOpened == 0 && e.A == 1) _ui.Toast(UiKit.Rich(Loc.Get("chest_toast_first"), UiKit.Accent), 8f);
                    else if (e.A >= Balance.ChestMax) _ui.Toast(UiKit.Rich(Loc.F("chest_toast_full", Balance.ChestMax), UiKit.Accent), 6f);
                    break;
                case GameEventType.ChestOffered:
                    if (LootPopup.Current != null) LootPopup.Current.Rebuild();
                    break;
                case GameEventType.ChestOpened:
                    if (e.V >= 1) _ui.Toast(Loc.Get("chest_toast_auto"), 5f);
                    break;
                case GameEventType.SynergyTierUp:
                    {
                        var tag = (KeywordTag)Mathf.Clamp(e.A, 0, KeywordDef.TagCount - 1);
                        int tier = Mathf.Clamp((int)e.V, 1, 3);
                        _ui.Toast(UiKit.Rich(Loc.F("synergy_toast", Loc.Get(KeywordDef.TagLocKey(tag)), tier, Loc.Get(KeywordDef.TierLocKey(tag, tier))), UiKit.Good), 6f);
                        break;
                    }
            }
        }
    }
}
