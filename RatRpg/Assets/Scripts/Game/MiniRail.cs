using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Mini mode's thin right-hand rail while the management panel is folded: the resources at a glance,
    /// one button per tab (with the same "something to do" badges) and an expand button.
    /// </summary>
    public sealed class MiniRail : MonoBehaviour
    {
        public const float Width = 120f;

        private UiRoot _ui;
        private Text _gold, _rate, _ore, _acorns;
        private Image[] _badges;
        private Image _migrateArrow;
        private RectTransform _migrateArrowRt;
        private const int MigrateTab = 3;
        private float _refresh;

        public void Init(UiRoot ui)
        {
            _ui = ui;
            var rt = (RectTransform)transform;
            UiKit.Image("Bg", rt, UiKit.Panel).rectTransform.SetAsFirstSibling();
            UiKit.Place((RectTransform)rt.GetChild(0), 0, 0, 1, 1);

            var coin = UiKit.Icon("Coin", rt, "icon_gold", 2); // whole pixels (Q4)
            UiKit.PlaceAt(coin.rectTransform, 0, 1, 6, -16, 24, 24);
            _gold = UiKit.Text("Gold", rt, "", 13, TextAnchor.MiddleLeft);
            UiKit.Place(_gold.rectTransform, 0, 1, 1, 1, 32, -24, 4, 4);
            _rate = UiKit.Text("Rate", rt, "", 10, TextAnchor.MiddleLeft, UiKit.TextDim);
            UiKit.Place(_rate.rectTransform, 0, 1, 1, 1, 32, -40, 4, 24);
            var ore = UiKit.Icon("Ore", rt, "icon_ore", 1);
            UiKit.PlaceAt(ore.rectTransform, 0, 1, 8, -52, 12, 12);
            _ore = UiKit.Text("OreV", rt, "", 11, TextAnchor.MiddleLeft);
            UiKit.Place(_ore.rectTransform, 0, 1, 0.5f, 1, 22, -60, 0, 44);
            var acorn = UiKit.Icon("Acorn", rt, "icon_acorn", 1);
            UiKit.PlaceAt(acorn.rectTransform, 0.5f, 1, 2, -52, 12, 12);
            _acorns = UiKit.Text("AcornV", rt, "", 11, TextAnchor.MiddleLeft);
            UiKit.Place(_acorns.rectTransform, 0.5f, 1, 1, 1, 16, -60, 2, 44);

            // tabs as a 2x3 grid: a press opens the panel on that tab
            int n = PanelView.TabCount;
            _badges = new Image[n];
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                int col = i % 2, row = i / 2;
                // icon buttons (C's 12x12 tab icons at 2x); the name shows on hover
                var b = UiKit.Button("RailTab" + i, rt, "", () => _ui.SetPanelOpen(true, idx), 11);
                UiKit.Place(b.GetComponent<RectTransform>(), col * 0.5f, 1, (col + 1) * 0.5f, 1, col == 0 ? 4 : 2, -(68 + 30 * (row + 1)) + 4, col == 0 ? 2 : 4, 68 + 30 * row);
                string key = PanelView.TabKey(i);
                var ic = UiKit.Icon("Icon", b.transform, "icon_" + key, 2);
                if (ic.sprite != null) UiKit.PlaceAt(ic.rectTransform, 0.5f, 0.5f, 0, 0, 24, 24);
                else UiKit.Label(b).text = Loc.Get(key); // no icon yet: the word
                UiKit.Tooltip(b, () => Loc.Get(key));
                var dot = UiKit.Icon("Badge", b.transform, "cue_badge", 1); // C's red "!" dot
                if (dot.sprite == null) dot.color = UiKit.Accent;
                UiKit.PlaceAt(dot.rectTransform, 1, 1, 1, 2, 9, 8, 1, 1);
                dot.enabled = false;
                _badges[i] = dot;
            }

            // a good moment to migrate: a green arrow bobs over the migrate tab (C's cue)
            _migrateArrow = UiKit.Icon("CueUp", rt, "cue_arrow_up", 2);
            _migrateArrowRt = _migrateArrow.rectTransform;
            _migrateArrow.gameObject.SetActive(false);

            var open = UiKit.Button("Expand", rt, Loc.Get("mini_expand"), () => _ui.SetPanelOpen(true, -1), 12);
            UiKit.Place(open.GetComponent<RectTransform>(), 0, 0, 1, 0, 4, 6, 4, -34);
            Refresh();
        }

        private void Update()
        {
            bool up = _ui.GlowReason == EdgeGlow.Reason.Migrate;
            if (_migrateArrow.gameObject.activeSelf != up) _migrateArrow.gameObject.SetActive(up);
            if (up)
            {
                // over the migrate tab's right column, bobbing
                int row = MigrateTab / 2;
                UiKit.PlaceAt(_migrateArrowRt, 0.75f, 1, 0, -(68 + 30 * row) + 8 + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4)) * 3, 18, 18, 0.5f, 0);
            }
            if ((_refresh -= Time.unscaledDeltaTime) > 0) return;
            _refresh = 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            var g = _ui.Game;
            if (g == null) return;
            UiKit.SetText(_gold, NumberFormat.Short(g.S.Gold));
            UiKit.SetText(_rate, "+" + NumberFormat.Short(g.GoldPerSecEma) + Loc.Get("per_sec"));
            UiKit.SetText(_ore, NumberFormat.Short(g.S.Ore));
            UiKit.SetText(_acorns, NumberFormat.Short(g.S.Acorns));
            var on = PanelView.BadgeStates(g);
            for (int i = 0; i < _badges.Length; i++) if (_badges[i].enabled != on[i]) _badges[i].enabled = on[i];
        }
    }
}
