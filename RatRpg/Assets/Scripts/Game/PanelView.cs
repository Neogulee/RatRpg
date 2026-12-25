using System;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    public interface ITab
    {
        void Build(UiRoot ui, RectTransform area);
        void Refresh();
        void OnGameEvent(GameEvent e);
    }

    /// <summary>The menu window's inside: tab column (icons + names, resources under it) and the active tab's content.</summary>
    public sealed class PanelView : MonoBehaviour
    {
        private UiRoot _ui;
        private Text _gold, _ore, _acorns;
        private RectTransform _content;
        private Button[] _tabButtons;
        private Image[] _badges;
        private ITab _tab;
        private int _tabIndex = -1;
        private float _refresh;
        private static int _lastTab;

        private static readonly string[] TabKeys = { "tab_party", "tab_gear", "tab_village", "tab_migrate", "tab_records", "tab_settings" };

        public void Init(UiRoot ui)
        {
            _ui = ui;
            var rt = (RectTransform)transform;
            var bg = UiKit.Image("Bg", rt, UiKit.Panel);
            UiKit.Place(bg.rectTransform, 0, 0, 1, 1);

            // R4b: a tab column on the left (icon + name, like the references' menus), the resources under it,
            // and the tab's content filling the rest
            var col = UiKit.Image("TabColumn", rt, UiKit.WithAlpha(Color.black, 0.18f));
            UiKit.Place(col.rectTransform, 0, 0, 0, 1, 0, 0, -TabColumnW, 0);
            _tabCol = col.rectTransform;
            _tabButtons = new Button[TabKeys.Length];
            _badges = new Image[TabKeys.Length];
            for (int i = 0; i < TabKeys.Length; i++)
            {
                int idx = i;
                var b = UiKit.Button("Tab" + i, _tabCol, Loc.Get(TabKeys[i]), () => Select(idx), 13);
                var label = UiKit.Label(b);
                label.alignment = TextAnchor.MiddleLeft;
                UiKit.Place(label.rectTransform, 0, 0, 1, 1, 38, 0, 4, 0);
                var ic = UiKit.Icon("Icon", b.transform, "icon_" + TabKeys[i], 2);
                if (ic.sprite != null) UiKit.PlaceAt(ic.rectTransform, 0, 0.5f, 8, 0, 24, 24, 0, 0.5f);
                else ic.enabled = false;
                _tabButtons[i] = b;
                var dot = UiKit.Image("Badge", b.transform, UiKit.Accent);
                UiKit.PlaceAt(dot.rectTransform, 1, 1, -5, -5, 7, 7, 1, 1);
                dot.enabled = false;
                _badges[i] = dot;
            }
            var res = UiKit.Rect("Resources", _tabCol);
            UiKit.Place(res, 0, 0, 1, 0, 6, 4, 4, -ResH);
            _gold = Resource(res, "prop_coin", 2);
            _ore = Resource(res, "prop_ore", 1);
            _acorns = Resource(res, "prop_acorn", 0);

            _content = UiKit.Rect("Content", rt);
            UiKit.Place(_content, 0, 0, 1, 1, TabColumnW + 6, 4, 4, 4);
            LayoutTabs();
            Select(_lastTab);
        }

        private const float TabColumnW = 158f, ResH = 66f;
        private RectTransform _tabCol;
        private float _laidH = -1;

        /// <summary>Resource line <paramref name="slot"/> (0 = bottom) under the tabs: icon and amount.</summary>
        private Text Resource(RectTransform parent, string icon, int slot)
        {
            var ic = UiKit.Icon("Icon", parent, icon, 2);
            UiKit.PlaceAt(ic.rectTransform, 0, 0, 10, slot * 21 + 10, 16, 16, 0.5f, 0.5f);
            var t = UiKit.Text("Value", parent, "", 12, TextAnchor.MiddleLeft);
            UiKit.PlaceAt(t.rectTransform, 0, 0, 22, slot * 21, TabColumnW - 30, 20, 0, 0);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        /// <summary>Tabs share the column's height above the resources (44 high when there is room, the menu window can be short).</summary>
        private void LayoutTabs()
        {
            float H = ((RectTransform)transform).rect.height;
            _laidH = H;
            float th = Mathf.Clamp((H - ResH - 8) / TabKeys.Length, 24, 44);
            for (int i = 0; i < _tabButtons.Length; i++)
                UiKit.PlaceAt(_tabButtons[i].GetComponent<RectTransform>(), 0, 1, 4, -4 - i * th, TabColumnW - 8, th - 3, 0, 1);
        }

        public void Select(int idx)
        {
            if (idx == _tabIndex) return;
            _tabIndex = idx;
            _lastTab = idx;
            for (int i = 0; i < _tabButtons.Length; i++)
                _tabButtons[i].GetComponent<Image>().color = i == idx ? UiKit.PanelLight : UiKit.BtnOffColor;
            UiKit.Clear(_content);
            switch (idx)
            {
                case 0: _tab = new PartyTab(); break;
                case 1: _tab = new GearTab(); break;
                case 2: _tab = new VillageTab(); break;
                case 3: _tab = new MigrateTab(); break;
                case 4: _tab = new RecordsTab(); break;
                default: _tab = new SettingsTab(); break;
            }
            var area = UiKit.Rect("Tab", _content);
            UiKit.Place(area, 0, 0, 1, 1);
            _tab.Build(_ui, area);
            _tab.Refresh();
        }

        public void OnGameEvent(GameEvent e)
        {
            if (_tab != null) _tab.OnGameEvent(e);
            switch (e.Type)
            {
                // the upkeep on the gear page answers with a sound (the tile lights up in GearTab)
                case GameEventType.ItemRefit: Sfx.Play("slot", 0.8f); break;
                case GameEventType.ItemRerolled: Sfx.Play("card", 0.7f); break;
                // the heirloom came through the move: worth a line whatever is on screen
                case GameEventType.HeirloomReturned:
                    var it = FindItem(_ui.Game, e.S);
                    if (it == null) break;
                    string name = UiKit.Rich(GearTab.BaseName(it), UiKit.RarityColors[(int)it.Rarity]);
                    _ui.Toast(e.A >= 0 ? Loc.F("heirloom_back", name, Loc.HeroName((HeroClass)e.A)) : Loc.F("heirloom_back_bag", name), 5f);
                    Sfx.Play("merge", 0.6f);
                    break;
            }
        }

        private static Item FindItem(Game g, string id)
        {
            foreach (var it in g.S.Equipped) if (it != null && it.Id.ToString() == id) return it;
            foreach (var it in g.S.Inventory) if (it.Id.ToString() == id) return it;
            return null;
        }

        private void Update()
        {
            if (Mathf.Abs(((RectTransform)transform).rect.height - _laidH) > 0.5f) LayoutTabs();
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0) return;
            _refresh = 0.2f;
            var g = _ui.Game;
            UiKit.SetText(_gold, NumberFormat.Short(g.S.Gold) + UiKit.Rich(" +" + NumberFormat.Short(g.GoldPerSecEma) + Loc.Get("per_sec"), UiKit.TextDim));
            UiKit.SetText(_ore, NumberFormat.Short(g.S.Ore));
            UiKit.SetText(_acorns, NumberFormat.Short(g.S.Acorns));
            UpdateBadges(g);
            if (_tab != null) _tab.Refresh();
        }

        /// <summary>A small dot on a tab means there is something worth doing there.</summary>
        private void UpdateBadges(Game g)
        {
            var on = BadgeStates(g);
            for (int i = 0; i < _badges.Length; i++)
            {
                bool show = on[i] && i != _tabIndex;
                if (_badges[i].enabled != show) _badges[i].enabled = show;
            }
        }

        public static int TabCount { get { return TabKeys.Length; } }
        public static string TabKey(int i) { return TabKeys[i]; }
        public int CurrentTab { get { return _tabIndex; } }

        /// <summary>Which tabs have something worth doing (shared with the mini rail while the panel is folded).</summary>
        public static bool[] BadgeStates(Game g)
        {
            bool party = false;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (g.IsHeroUnlocked(h) && !g.S.IsHired(h) && g.S.Gold >= g.CostOf(h, 0)) party = true;
            }
            bool village = false;
            for (int b = 0; b < Enums.BuildingCount; b++) if (g.S.Ore >= Game.BuildingCost(g.S.Buildings[b])) village = true;
            bool migrate = g.PendingAcorns() >= g.S.Acorns + 1 || g.CanChooseTradition(0) || g.CanChooseTradition(1) || g.CanChooseTradition(2);
            for (int t = 0; t < Enums.TalentCount && !migrate; t++) if (g.CanBuyTalent((TalentType)t) && Game.TalentCost((TalentType)t, g.S.Talents[t]) <= g.S.Acorns * 0.3) migrate = true;
            return new[] { party, false, village, migrate, false, false };
        }
    }

    // ======================================================================== Party

    /// <summary>The village: one card per building with its burrow as it stands in the camp (same picture as on the ground).</summary>
    public sealed class VillageTab : ITab
    {
        private UiRoot _ui;
        private RectTransform _area;
        private Vector2 _laidFor = new Vector2(-1, -1);
        private readonly RectTransform[] _cards = new RectTransform[Enums.BuildingCount];
        private readonly Image[] _pics = new Image[Enums.BuildingCount];
        private readonly Image[] _ghosts = new Image[Enums.BuildingCount]; // behind an empty plot's sign: what will stand here, faint
        private readonly int[] _picStage = { -9, -9, -9, -9 };
        private readonly Text[] _names = new Text[Enums.BuildingCount];
        private readonly Text[] _texts = new Text[Enums.BuildingCount];
        private readonly Button[] _buttons = new Button[Enums.BuildingCount];
        // the growth path (12-19): the three looks this burrow grows through, reached ones lit, the rest ghosted
        private readonly Image[,] _path = new Image[Enums.BuildingCount, 3];
        private readonly Text[,] _pathLv = new Text[Enums.BuildingCount, 3];
        private readonly int[] _pathStage = { -9, -9, -9, -9 };

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _area = area;
            var ht = UiKit.Text("Hint", area, Loc.Get("village_hint"), 11, TextAnchor.MiddleLeft, UiKit.TextDim);
            UiKit.Place(ht.rectTransform, 0, 1, 1, 1, 6, -22, 6, 0);
            for (int i = 0; i < Enums.BuildingCount; i++)
            {
                int b = i;
                var card = UiKit.Image("Building", area, UiKit.PanelLight).rectTransform;
                _cards[i] = card;
                _ghosts[i] = UiKit.Image("Ghost", card, new Color(1, 1, 1, 0.6f));
                _ghosts[i].sprite = WorldArt.House((BuildingType)i, 2);
                _pics[i] = UiKit.Image("Pic", card, Color.white);
                _names[i] = UiKit.Text("Name", card, "", 14, TextAnchor.UpperLeft);
                _texts[i] = UiKit.Text("T", card, "", 12, TextAnchor.UpperLeft, UiKit.TextDim);
                _buttons[i] = UiKit.Button("Up", card, "", () => _ui.Runner.Act(() => _ui.Game.BuyBuilding((BuildingType)b)), 12);
                for (int st = 0; st < 3; st++)
                {
                    _path[i, st] = UiKit.Image("Stage" + st, card, Color.white);
                    _path[i, st].sprite = WorldArt.House((BuildingType)i, st);
                    _path[i, st].raycastTarget = false;
                    _pathLv[i, st] = UiKit.Text("StageLv" + st, card, Loc.F("level", Balance.CampStageLevels[st]), 11, TextAnchor.UpperCenter, UiKit.TextDim);
                }
                UiKit.Tooltip(_buttons[i], () => Tips.Building(_ui.Game, (BuildingType)b));
            }
        }

        private void Layout()
        {
            _laidFor = _area.rect.size;
            CardGrid.Place(_area, _cards, 24);
            for (int i = 0; i < _cards.Length; i++)
            {
                var size = _cards[i].sizeDelta; // what CardGrid just set (rect lags a layout pass behind)
                bool tall = size.y >= 150;
                float k = tall ? 3 : 2, pw = 34 * k, ph = 30 * k;
                UiKit.PlaceAt(_pics[i].rectTransform, 0, 1, 8, -8, pw, ph, 0, 1);
                UiKit.PlaceAt(_ghosts[i].rectTransform, 0, 1, 8, -8, pw, ph, 0, 1);
                UiKit.Place(_names[i].rectTransform, 0, 1, 1, 1, pw + 16, -29, 8, 7);
                UiKit.Place(_texts[i].rectTransform, 0, 0, 1, 1, pw + 16, 46, 8, 30);
                UiKit.Place(_buttons[i].GetComponent<RectTransform>(), 0, 0, 1, 0, pw + 16, 8, 8, -36);
                // growth path between the description and the button, only where the card has room for it
                float tw = 34 * 1.5f, th = 30 * 1.5f, gap = 12;
                bool room = size.y >= 52 + 16 + th + 62 && size.x >= pw + 16 + 3 * tw + 2 * gap + 8;
                if (room) UiKit.Place(_texts[i].rectTransform, 0, 0, 1, 1, pw + 16, 52 + 16 + th + 4, 8, 30);
                for (int st = 0; st < 3; st++)
                {
                    _path[i, st].gameObject.SetActive(room); _pathLv[i, st].gameObject.SetActive(room);
                    if (!room) continue;
                    float x = pw + 16 + st * (tw + gap);
                    UiKit.PlaceAt(_path[i, st].rectTransform, 0, 0, x, 52 + 16, tw, th, 0, 0);
                    UiKit.PlaceAt(_pathLv[i, st].rectTransform, 0, 0, x, 52, tw, 16, 0, 0);
                }
                _pathStage[i] = -9;
            }
        }

        /// <summary>"  · next level +12%": what one more level is worth compared to what you already have.</summary>
        public static string NextGain(double per, int lv)
        {
            return "  " + UiKit.Rich(Loc.F("next_gain", Game.NextLevelGainPct(per, lv).ToString(lv < 10 ? "0" : "0.0")), UiKit.Good);
        }

        public void Refresh()
        {
            var g = _ui.Game;
            if (_area.rect.width != _laidFor.x || _area.rect.height != _laidFor.y) Layout();
            for (int i = 0; i < Enums.BuildingCount; i++)
            {
                int lv = g.S.Buildings[i];
                string desc;
                switch ((BuildingType)i)
                {
                    case BuildingType.Forge: desc = Loc.F("blddesc_0", Math.Round(Balance.ForgePerLevel * lv * 100)) + NextGain(Balance.ForgePerLevel, lv); break;
                    case BuildingType.TrainingHall: desc = Loc.F("blddesc_1", Math.Round(Balance.TrainingPerLevel * lv * 100)) + NextGain(Balance.TrainingPerLevel, lv); break;
                    case BuildingType.Granary: desc = Loc.F("blddesc_2", (g.OfflineCapSeconds / 3600).ToString("0")); break;
                    default: desc = Loc.F("blddesc_3", Math.Round(Balance.TreasuryPerLevel * lv * 100)) + NextGain(Balance.TreasuryPerLevel, lv); break;
                }
                UiKit.SetText(_names[i], Loc.Get("bld_" + i) + "  " + UiKit.Rich(Loc.F("level", lv), UiKit.Accent));
                UiKit.SetText(_texts[i], desc);
                int stage = Goals.BuildingStage(g.S, (BuildingType)i);
                if (stage != _picStage[i]) { _picStage[i] = stage; _pics[i].sprite = WorldArt.House((BuildingType)i, stage); _ghosts[i].enabled = stage < 0; }
                if (stage != _pathStage[i])
                {
                    _pathStage[i] = stage;
                    for (int st = 0; st < 3; st++)
                    {
                        bool got = stage >= st, next = st == stage + 1;
                        // reached: as it stands; the next look a little dimmed; further ones in shadow (shape still readable)
                        _path[i, st].color = got ? Color.white : next ? new Color(0.72f, 0.72f, 0.76f, 1) : new Color(0.42f, 0.42f, 0.48f, 1);
                        _pathLv[i, st].color = got ? UiKit.Accent : UiKit.TextDim;
                    }
                }
                double cost = Game.BuildingCost(lv);
                bool can = g.S.Ore >= cost;
                UiKit.SetButton(_buttons[i], Loc.F("upgrade_cost", NumberFormat.Short(cost)), can);
                _buttons[i].GetComponent<Image>().color = can ? UiKit.Hex("5f8a43") : UiKit.BtnColor;
            }
        }

        public void OnGameEvent(GameEvent e) { }
    }
}
