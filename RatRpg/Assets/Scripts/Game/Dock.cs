using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// The dock building standing on the ground at the strip's right end (redesign R4, replaces the dark side rail):
    /// a notice board whose plank holds the menu buttons (one per tab, with the "something to do" badges), the burrow HQ
    /// whose round door opens the menu, a hanging sign with the gold, and — for the frameless window — tiny pin /
    /// minimize / close icons on the board's top edge. Drawn at the world's whole-pixel zoom like everything on the ground.
    /// </summary>
    public sealed class Dock : MonoBehaviour
    {
        private UiRoot _ui;
        private BattleView _battle;
        private RectTransform _rt;
        private Image _art;
        private Text _gold;
        private RectTransform _goldRt, _coinRt, _doorRt, _winRt, _goldTipRt;
        private RectTransform[] _tabRts, _tabIcons;
        private readonly RectTransform[] _winBtns = new RectTransform[3];
        private Image[] _badges;
        private RectTransform _migrateIcon;
        /// <summary>The migrate tab's spot on the board (the glance twinkle goes over it).</summary>
        public RectTransform MigrateRect { get { return _tabRts != null ? _tabRts[MigrateTab] : null; } }
        /// <summary>A menu tab's button on the board (0 = party): the first-play guide points at it.</summary>
        public RectTransform TabRect(int i) { return _tabRts != null && i >= 0 && i < _tabRts.Length ? _tabRts[i] : null; }
        private const int MigrateTab = 3;
        /// <summary>The pin / minimize / close row, or null where the window has its own frame.</summary>
        public RectTransform WindowButtonsRect { get { return _winRt != null && _winRt.gameObject.activeInHierarchy ? _winRt : null; } }
        private float _refresh, _laidK = -1;
        private bool _laidWin, _pinShown;
        private Image _pinImg;

        /// <summary>Canvas units between the dock and the strip's right edge.</summary>
        public const float Margin = 8f;
        /// <summary>The dock's width in canvas units right now (the world keeps its props left of it).</summary>
        public float Width { get { return WorldArt.DockW * K + Margin; } }
        private float K { get { return _battle.Zoom * 3f; } } // canvas units per art pixel, like the fighters

        public void Init(UiRoot ui, BattleView battle)
        {
            _ui = ui;
            _battle = battle;
            _rt = (RectTransform)transform;
            _art = UiKit.Image("DockArt", _rt, Color.white, true); // the building takes clicks (not the empty air around it)
            _art.sprite = WorldArt.Dock(null);
            _art.gameObject.AddComponent<WindowDragHandle>(); // frameless window: drag the strip by the building (the header is gone)
            UiKit.Place(_art.rectTransform, 0, 0, 1, 1);

            _coinRt = UiKit.Icon("Coin", _rt, "icon_gold", 1).rectTransform;
            _gold = UiKit.Text("Gold", _rt, "", 12, TextAnchor.MiddleLeft, new Color(0.24f, 0.16f, 0.1f));
            _gold.horizontalOverflow = HorizontalWrapMode.Overflow;
            _goldRt = _gold.rectTransform;
            var goldTip = UiKit.Image("GoldTip", _rt, new Color(0, 0, 0, 0), true);
            UiKit.Tooltip(goldTip, GoldTip);
            _goldTipRt = goldTip.rectTransform;

            var door = UiKit.Button("Door", _rt, "", () => _ui.SetPanelOpen(true, 0), 11, new Color(1, 1, 1, 0));
            _doorRt = door.GetComponent<RectTransform>();
            UiKit.Tooltip(door, () => Loc.Get("dock_door"));

            int n = PanelView.TabCount;
            _tabRts = new RectTransform[n];
            _badges = new Image[n];
            _tabIcons = new RectTransform[n];
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                string key = PanelView.TabKey(i);
                var b = UiKit.Button("DockTab" + i, _rt, "", () => _ui.SetPanelOpen(true, idx), 11, new Color(1, 1, 1, 0));
                _tabRts[i] = b.GetComponent<RectTransform>();
                var ic = UiKit.Icon("Icon", b.transform, "icon_" + key, 2);
                if (i == MigrateTab) _migrateIcon = ic.rectTransform;
                if (ic.sprite != null) _tabIcons[i] = ic.rectTransform;
                if (ic.sprite != null) UiKit.PlaceAt(ic.rectTransform, 0.5f, 0.5f, 0, 0, 24, 24);
                else UiKit.Label(b).text = Loc.Get(key).Substring(0, 1);
                UiKit.Tooltip(b, () => PanelView.TabTip(_ui.Game, idx)); // the name, and why the dot is there
                var dot = UiKit.Icon("Badge", b.transform, "cue_badge", 1);
                if (dot.sprite == null) dot.color = UiKit.Accent;
                UiKit.PlaceAt(dot.rectTransform, 1, 1, 1, 1, 9, 8, 1, 1);
                dot.enabled = false;
                _badges[i] = dot;
            }

            // frameless window: pin / minimize / close as tiny icons on the board's top edge (was the corner bar)
            _winRt = UiKit.Rect("WindowButtons", _rt);
            string[] icons = { "icon_pin", "icon_minimize", "icon_close" };
            System.Action[] acts = { () => _ui.Runner.AlwaysOnTop = !_ui.Runner.AlwaysOnTop, WindowTools.Minimize, _ui.AskClose };
            string[] tips = { "win_pin", "win_minimize", "win_close" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var b = UiKit.Button("Win" + i, _winRt, "", acts[i], 10, UiKit.WithAlpha(UiKit.Panel, 0.85f));
                _winBtns[i] = b.GetComponent<RectTransform>();
                if (i == 0) _pinImg = b.GetComponent<Image>();
                var ic = UiKit.Icon("Icon", b.transform, icons[i], 1);
                if (ic.sprite != null) UiKit.PlaceAt(ic.rectTransform, 0.5f, 0.5f, 0, 0, 12, 12);
                else UiKit.Label(b).text = i == 0 ? "^" : i == 1 ? "_" : "x";
                UiKit.Tooltip(b, () => Loc.Get(tips[k]));
            }
            Layout();
            Refresh();
        }

        /// <summary>Canvas point (in the battle rect) just over the money sign, where gold gains pop up.</summary>
        public Vector2 GoldAnchor()
        {
            var r = (RectTransform)_battle.transform;
            float k = K;
            var sign = WorldArt.DockSign;
            return new Vector2(r.rect.width - Margin - WorldArt.DockW * k + (sign.x + sign.width / 2f) * k, _battle.FeetY + (sign.y + sign.height) * k + 6);
        }

        private string GoldTip()
        {
            var g = _ui.Game;
            return Loc.Get("gold") + " " + NumberFormat.Short(g.S.Gold) + "  +" + NumberFormat.Short(g.GoldPerSecEma) + Loc.Get("per_sec")
                + "\n" + Loc.Get("ore") + " " + NumberFormat.Short(g.S.Ore) + " · " + Loc.Get("acorns") + " " + NumberFormat.Short(g.S.Acorns);
        }

        private RectTransform At(RectTransform rt, float x, float y, float w, float h)
        {
            return UiKit.PlaceAt(rt, 0, 0, x, y, w, h, 0, 0);
        }

        /// <summary>Puts the building on the ground line at the right end, everything inside at the world's zoom.</summary>
        private string _artBiome;

        private void Layout()
        {
            float k = K;
            bool win = _ui.Runner != null && _ui.Runner.Borderless;
            _laidK = k; _laidWin = win;
            UiKit.PlaceAt(_rt, 1, 0, -Margin, _battle.FeetY, WorldArt.DockW * k, WorldArt.DockH * k, 1, 0);
            var sign = WorldArt.DockSign;
            At(_coinRt, (sign.x + 2) * k, (sign.y + sign.height / 2f) * k - 6, 12, 12);
            At(_goldRt, (sign.x + 2) * k + 15, sign.y * k, (sign.width - 3) * k - 15, sign.height * k);
            At(_goldTipRt, sign.x * k, sign.y * k, sign.width * k, sign.height * k); // the gold tooltip area
            var door = WorldArt.DockDoor;
            At(_doorRt, door.x * k, door.y * k, door.width * k, door.height * k);
            var board = WorldArt.DockBoard;
            float cw = board.width * k / 3f, ch = board.height * k / 2f;
            // a tab's button fills its cell of the board, its picture grows in whole steps (28x28 and 24x24 at any zoom before)
            float cell = Mathf.Floor(Mathf.Min(cw, ch)) - 2f;
            int step = Mathf.Max(1, (int)((cell - 2f) / 12f)); // 12 px art
            for (int i = 0; i < _tabRts.Length; i++)
            {
                At(_tabRts[i], Mathf.Round(board.x * k + (i % 3) * cw + (cw - cell) / 2), Mathf.Round(board.y * k + (1 - i / 3) * ch + (ch - cell) / 2), cell, cell);
                if (_tabIcons[i] != null) _tabIcons[i].sizeDelta = new Vector2(12 * step, 12 * step);
                int dot = Mathf.Max(1, step / 2);
                _badges[i].rectTransform.sizeDelta = new Vector2(9 * dot, 8 * dot);
                float corner = Mathf.Floor(Mathf.Max(0f, (cell - 12 * step) / 2f - 3f)); // by the picture's corner, not the cell's
                _badges[i].rectTransform.anchoredPosition = new Vector2(-corner, -corner);
            }
            _winRt.gameObject.SetActive(win);
            // window buttons grow with the building (they were 18x16 px at any zoom: easy to hit "close" for "minimize")
            float gap = Mathf.Round(k), bw = Mathf.Min(Mathf.Max(22f, 6f * k), Mathf.Floor((board.width * k - 2 * gap) / 3f)), bh = Mathf.Max(20f, 5f * k);
            At(_winRt, board.x * k, (board.y + board.height + 1) * k + 2, 3 * bw + 2 * gap, bh);
            for (int i = 0; i < _winBtns.Length; i++) At(_winBtns[i], i * (bw + gap), 0, bw, bh);
        }

        private void Update()
        {
            if (_battle == null) return;
            if (Mathf.Abs(K - _laidK) > 0.001f || _laidWin != (_ui.Runner != null && _ui.Runner.Borderless)) Layout();
            if (_battle.BiomeKey != _artBiome) { _artBiome = _battle.BiomeKey; _art.sprite = WorldArt.Dock(_artBiome); } // the HQ's roof wears the biome
            var tint = Color.Lerp(Color.white, _battle.WorldTint, 0.35f); // day and night (C B plan), lightly: its money sign must stay readable
            if (_art.color != tint) _art.color = tint;
            _battle.LightUp(_art); // lamp and windows at dusk and night
            bool on = _ui.Runner != null && _ui.Runner.AlwaysOnTop; // the pin lights up while on top
            if (on != _pinShown) { _pinShown = on; _pinImg.color = on ? UiKit.Accent : UiKit.WithAlpha(UiKit.Panel, 0.85f); }
            // time to migrate: the migrate icon itself hops (a loose arrow over it sat under the party's icon and read as "level up")
            bool up = _ui.GlowReason == EdgeGlow.Reason.Migrate;
            if (_migrateIcon != null) _migrateIcon.anchoredPosition = new Vector2(0, up && Mathf.Repeat(Time.unscaledTime, 0.7f) < 0.35f ? 3f : 0f);
            if (_ui.Game != null) UiKit.SetText(_gold, _ui.GoldShown);
            if ((_refresh -= Time.unscaledDeltaTime) > 0) return;
            _refresh = 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            var g = _ui.Game;
            if (g == null) return;
            var on = PanelView.BadgeStates(g);
            for (int i = 0; i < _badges.Length; i++) if (_badges[i].enabled != on[i]) _badges[i].enabled = on[i];
        }
    }
}
