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
        private readonly Image[] _bands = new Image[TabKeys.Length];
        private ITab _tab;
        private int _tabIndex = -1;
        private float _refresh;
        private string _goldSaid; // the shared snapshot the gold line was written from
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
                Art(b.transform, "icon_" + TabKeys[i], 0.5f, 21, 0);
                var band = UiKit.Image("Band", b.transform, UiKit.Accent); // brass edge on the open page's tab
                UiKit.Place(band.rectTransform, 0, 0, 0, 1, 0, 0, -4, 0);
                _bands[i] = band;
                UiKit.Tooltip(b, () => TabTip(_ui.Game, idx));
                _tabButtons[i] = b;
                var dot = UiKit.Image("Badge", b.transform, UiKit.Accent);
                UiKit.PlaceAt(dot.rectTransform, 1, 1, -5, -5, 7, 7, 1, 1);
                dot.enabled = false;
                _badges[i] = dot;
            }
            var res = UiKit.Rect("Resources", _tabCol);
            UiKit.Place(res, 0, 0, 1, 0, 6, 4, 4, -ResH);
            _gold = Resource(res, "prop_coin", 2, "res_gold_tip");
            _ore = Resource(res, "prop_ore", 1, "res_ore_tip");
            _acorns = Resource(res, "prop_acorn", 0, "res_acorn_tip");

            _content = UiKit.Rect("Content", rt);
            UiKit.Place(_content, 0, 0, 1, 1, TabColumnW + 6, 4, 4, 4);
            LayoutTabs();
            FitArt();
            Select(_lastTab);
        }

        private static readonly Color TabOnText = UiKit.Hex("3a2420"), TabOffText = UiKit.Hex("faf0dc"); // ink on light wood, cream on dark
        private const float TabColumnW = 158f, ResH = 66f;
        private RectTransform _tabCol;
        private float _laidH = -1;

        /// <summary>Resource line <paramref name="slot"/> (0 = bottom) under the tabs: icon and amount.</summary>
        private Text Resource(RectTransform parent, string icon, int slot, string tipKey)
        {
            var ic = Art(parent, icon, 0, 10, slot * 21 + 10);
            ic.raycastTarget = true;
            UiKit.Tooltip(ic, () => Loc.Get(tipKey));
            var t = UiKit.Text("Value", parent, "", 12, TextAnchor.MiddleLeft);
            UiKit.PlaceAt(t.rectTransform, 0, 0, 22, slot * 21, TabColumnW - 30, 20, 0, 0);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = true; // what it is, where it comes from, what it buys
            UiKit.Tooltip(t, () => Loc.Get(tipKey));
            return t;
        }

        private readonly System.Collections.Generic.List<Image> _art = new System.Collections.Generic.List<Image>();
        private float _artFor; // the canvas scale the column's pictures were sized for

        /// <summary>A picture of the tab column at about 2 units per art pixel, on whole screen pixels at every text size (UI-22).</summary>
        private Image Art(Transform parent, string key, float anchorY, float x, float y)
        {
            var img = LootArt.Pic("Icon", parent, key, 1);
            img.enabled = img.sprite != null;
            UiKit.PlaceAt(img.rectTransform, 0, anchorY, x, y, 0, 0);
            _art.Add(img);
            return img;
        }

        /// <summary>
        /// The text size changed while the menu is open: pictures sized for the old canvas scale would sit between pixels
        /// (x3.33) until the menu is built again. The column's are sized again, the open page is built again; the settings
        /// page, where the change was made, looks after itself (it must not jump back to its top).
        /// </summary>
        private void FitArt()
        {
            float k = UiKit.CanvasScaleOf(transform);
            if (Mathf.Abs(k - _artFor) < 0.001f) return;
            bool first = _artFor == 0;
            _artFor = k;
            foreach (var img in _art)
            {
                if (img.sprite == null) continue;
                float u = LootArt.Snap(img.transform, 2);
                img.rectTransform.sizeDelta = new Vector2(img.sprite.rect.width * u, img.sprite.rect.height * u);
            }
            if (first) return;
            for (int i = 0; i < _tabButtons.Length; i++) Dress(i);
            if (_tab is SettingsTab) return;
            int open = _tabIndex;
            _tabIndex = -1;
            Select(open);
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
            for (int i = 0; i < _tabButtons.Length; i++) Dress(i);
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

        /// <summary>12-25 (UI-11): the open tab was 6 shades from the others; now wood with a brass edge against dark ones.</summary>
        private void Dress(int i)
        {
            var face = _tabButtons[i].GetComponent<Image>();
            bool on = i == _tabIndex;
            UiKit.SetFrame(face, on ? "ui_tab_on" : "ui_tab_off", LootArt.Snap(face.transform, 1), on ? UiKit.Hex("b08858") : UiKit.BtnOffColor);
            UiKit.Label(_tabButtons[i]).color = on ? TabOnText : TabOffText;
            _bands[i].enabled = on;
        }

        public void OnGameEvent(GameEvent e)
        {
            if (_tab != null) _tab.OnGameEvent(e);
            switch (e.Type)
            {
                // the upkeep on the gear page answers with a sound (the tile lights up in GearTab)
                case GameEventType.ItemRerolled: Sfx.Play("card", 0.7f); break;
            }
        }

        private void Update()
        {
            if (Mathf.Abs(((RectTransform)transform).rect.height - _laidH) > 0.5f) LayoutTabs();
            FitArt();
            var g = _ui.Game;
            // the same snapshot in the same frame as the dock's sign (user 12-26: 23.2ab here, 144ab there)
            string gold = _ui.GoldShown;
            if (!ReferenceEquals(gold, _goldSaid))
            {
                _goldSaid = gold;
                GearTab.OneLine(_gold, TabColumnW - 30, 12, gold + UiKit.Rich(" +" + NumberFormat.Short(g.GoldPerSecEma) + Loc.Get("per_sec"), UiKit.TextDim)); // 1.25e38 +3.68e23/s is long
            }
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0) return;
            _refresh = 0.2f;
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

        private static readonly bool[] _on = new bool[TabKeys.Length];
        /// <summary>
        /// Which tabs have something worth doing (shared with the dock's board). One array, filled again by every call: asked
        /// nine times a second all day (PLAT-09), so it makes no garbage — read it, don't keep it.
        /// </summary>
        public static bool[] BadgeStates(Game g)
        {
            Array.Clear(_on, 0, _on.Length);
            Badges(g, _on, null);
            return _on;
        }

        /// <summary>
        /// Why a tab has its dot, a line per reason (null = no dot). A dot that never says why, or never goes out, is a dot
        /// nobody looks at (12-25, UI-21): with auto-migrate on, waiting acorns are not the player's business.
        /// </summary>
        public static string[] BadgeReasons(Game g)
        {
            var why = new string[TabKeys.Length];
            Badges(g, new bool[TabKeys.Length], why);
            return why;
        }

        /// <summary>The one list of reasons: lights the dots, and puts them in words when <paramref name="why"/> is given.</summary>
        private static void Badges(Game g, bool[] on, string[] why)
        {
            const int Party = 0, Village = 2, Migrate = 3;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!g.IsHeroUnlocked(h) || g.S.IsHired(h) || g.S.Gold < g.CostOf(h, 0)) continue;
                on[Party] = true;
                if (why != null) Because(ref why[Party], Loc.F("badge_hire", Loc.HeroName(h)));
            }
            if (g.BoardUnlocked && RosterNotices.BoardNews) { on[Party] = true; if (why != null) Because(ref why[Party], Loc.Get("badge_board")); }
            // F3b: ore for the next seat at the table (auto-build never buys it), or a seat standing empty while somebody rests
            if (g.CanUpgradeTable()) { on[Party] = true; if (why != null) Because(ref why[Party], Loc.F("badge_table", NumberFormat.Short(g.TableUpgradeCost))); }
            for (int i = HeroDef.Count; i < g.PartySlots; i++)
                if (g.SlotEmpty(i) && RosterPicker.AnyResting(g, i)) { on[Party] = true; if (why != null) Because(ref why[Party], Loc.Get("badge_seat")); break; }
            string builds = null, talents = null;
            for (int b = 0; b < Enums.BuildingCount && !g.AutoBuildOn; b++) // housekeeping on: the teahouse buys these itself
            {
                double cost = Game.BuildingCost(g.S.Buildings[b]);
                if (g.S.Ore < cost) continue;
                on[Village] = true;
                if (why != null) builds = (builds == null ? "" : builds + ", ") + Loc.Get("bld_" + b) + " " + NumberFormat.Short(cost);
            }
            if (builds != null) Because(ref why[Village], Loc.F("badge_building", builds));
            if (!g.S.AutoMigrate && g.PendingAcorns() >= g.S.Acorns + 1) { on[Migrate] = true; if (why != null) Because(ref why[Migrate], Loc.F("badge_acorns", NumberFormat.Short(g.PendingAcorns()))); }
            if (g.CanChooseTradition(0) || g.CanChooseTradition(1) || g.CanChooseTradition(2)) { on[Migrate] = true; if (why != null) Because(ref why[Migrate], Loc.Get("badge_tradition")); }
            for (int t = 0; t < Enums.TalentCount && !g.AutoTalentsOn; t++)
            {
                if (!g.CanBuyTalent((TalentType)t) || Game.TalentCost((TalentType)t, g.S.Talents[t]) > g.S.Acorns * 0.3) continue;
                on[Migrate] = true;
                if (why != null) talents = (talents == null ? "" : talents + ", ") + Loc.Get("talent_" + t);
            }
            if (talents != null) Because(ref why[Migrate], Loc.F("badge_talent", talents));
        }

        private static void Because(ref string all, string line) { all = all == null ? line : all + "\n" + line; }

        /// <summary>A tab's hover text: its name and, when it has a dot, why.</summary>
        public static string TabTip(Game g, int i)
        {
            string why = BadgeReasons(g)[i];
            return UiKit.Rich(Loc.Get(TabKeys[i]), UiKit.Accent) + (why == null ? "" : "\n" + why);
        }
    }

    // ======================================================================== Party

    /// <summary>The village: one card per building with its burrow as it stands in the camp (same picture as on the ground).</summary>
    public sealed class VillageTab : ITab
    {
        private UiRoot _ui;
        private RectTransform _area;
        private Vector2 _laidFor = new Vector2(-1, -1);
        private RectTransform _hint;
        private Button _autoBuild;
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
        private readonly OrderCard _orders = new OrderCard(); // the regulars' board on top (12-25)

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _area = area;
            var ht = UiKit.Text("Hint", area, Loc.Get("village_hint"), 11, TextAnchor.MiddleLeft, UiKit.TextDim);
            _hint = ht.rectTransform;
            _autoBuild = UiKit.Button("AutoBuild", area, "", () => _ui.Game.S.AutoBuild = !_ui.Game.S.AutoBuild, 10); // same look as auto-migrate
            UiKit.Tooltip(_autoBuild, () => Loc.Get("auto_build_tip"));
            _orders.Build(ui, area);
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
            // the hint and the auto-build switch share the top line; a narrow window gives the switch a line of its own
            const float AutoW = 200;
            bool oneLine = _area.rect.width >= 640;
            float head = oneLine ? 28 : 52;
            UiKit.Place(_hint, 0, 1, 1, 1, 6, -24, oneLine ? AutoW + 12 : 6, 0);
            UiKit.PlaceAt(_autoBuild.GetComponent<RectTransform>(), 1, 1, 0, oneLine ? 0 : -24, AutoW, 24, 1, 1);
            _orders.Layout(_laidFor, head); // the regulars' board under the head line, the buildings under the board
            CardGrid.Place(_area, _cards, head + _orders.Height);
            for (int i = 0; i < _cards.Length; i++)
            {
                var size = _cards[i].sizeDelta; // what CardGrid just set (rect lags a layout pass behind)
                bool tall = size.y >= 150;
                float k = tall ? 3 : 2, pw = 34 * k, ph = 30 * k;
                // the picture is never drawn below 1:1 (squeezed pixels): a low card gives it its margins too
                float cs = Mathf.Max(0.01f, UiKit.CanvasScaleOf(_area));
                var art = WorldArt.House((BuildingType)i, 2).rect;
                float needW = art.width / cs, needH = art.height / cs;
                ph = Mathf.Max(ph, Mathf.Min(needH, size.y - 4)); pw = Mathf.Max(pw, needW);
                _slot = new Vector2(pw, ph);
                _floor = -Mathf.Min(8, (size.y - ph) / 2) - ph;
                Stand(_pics[i], i, 8, _floor, 1);
                Stand(_ghosts[i], i, 8, _floor, 1);
                bool low = size.y < 96; // a short window under the order board: a flatter button, so the description keeps its line
                UiKit.Place(_names[i].rectTransform, 0, 1, 1, 1, pw + 16, low ? -27 : -29, 8, low ? 6 : 7);
                UiKit.Place(_texts[i].rectTransform, 0, 0, 1, 1, pw + 16, low ? 29 : 46, 8, low ? 27 : 30);
                UiKit.Place(_buttons[i].GetComponent<RectTransform>(), 0, 0, 1, 0, pw + 16, low ? 4 : 8, 8, low ? -27 : -36);
                // growth path between the description and the button, only where the card has room for it:
                // roomy cards get the big looks, cards lowered by the order board the small ones
                bool big = size.y >= 134 + 44;
                float tw = big ? 56 : 34, th = big ? Mathf.Clamp(size.y - 134, 44, 58) : 30, gap = big ? 6 : 12, by = big ? 52 : 36, lvH = big ? 16 : 14;
                tw = Mathf.Max(tw, needW); th = Mathf.Max(th, needH); // no room at 1:1: no path
                bool room = size.y >= by + lvH + th + (big ? 66 : 56) && size.x >= pw + 16 + 3 * tw + 2 * gap + 8;
                if (room) UiKit.Place(_texts[i].rectTransform, 0, 0, 1, 1, pw + 16, by + lvH + th + (big ? 4 : 0), 8, big ? 30 : 27);
                for (int st = 0; st < 3; st++)
                {
                    _path[i, st].gameObject.SetActive(room); _pathLv[i, st].gameObject.SetActive(room);
                    if (!room) continue;
                    float x = pw + 16 + st * (tw + gap);
                    _pathSlot = new Vector2(tw, th);
                    Stand(_path[i, st], i, x, by + lvH, 0, true);
                    UiKit.PlaceAt(_pathLv[i, st].rectTransform, 0, 0, x, by, tw, lvH, 0, 0);
                }
                _pathStage[i] = -9;
            }
        }

        private Vector2 _slot, _pathSlot;
        private float _floor;

        /// <summary>A burrow on the floor of its slot in its own proportions: every stage at the scale the biggest one fits at,
        /// so it really grows (12-25, UI-22: they were all squeezed into 34:30 at uneven pixels).</summary>
        private void Stand(Image img, int building, float x, float floor, float anchorY, bool path = false)
        {
            var box = path ? _pathSlot : _slot;
            var big = WorldArt.House((BuildingType)building, 2).rect;
            float u = LootArt.FitScale(img.transform, big.width, big.height, box.x, box.y);
            var r = img.sprite != null ? img.sprite.rect : big;
            UiKit.PlaceAt(img.rectTransform, 0, anchorY, x + box.x / 2, floor, r.width * u, r.height * u, 0.5f, 0);
        }

        /// <summary>"  · next level +12%": what one more level is worth compared to what you already have.</summary>
        public static string NextGain(double per, int lv)
        {
            return "  " + UiKit.Rich(Loc.F("next_gain", Game.NextLevelGainPct(per, lv).ToString(lv < 10 ? "0" : "0.0")), UiKit.Good);
        }

        public void Refresh()
        {
            var g = _ui.Game;
            if (_area.rect.width != _laidFor.x || _area.rect.height != _laidFor.y || _orders.NeedsLayout) Layout();
            bool auto = g.AutoSpendUnlocked;
            UiKit.SetButton(_autoBuild, auto ? Loc.F("auto_build", Loc.Get(g.S.AutoBuild ? "on" : "off")) : Loc.F("auto_build_locked", Balance.AutoSpendUnlockPrestiges), auto);
            _autoBuild.GetComponent<Image>().color = g.AutoBuildOn ? UiKit.Hex("6a8f4e") : UiKit.BtnColor;
            _orders.Refresh();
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
                if (stage != _picStage[i]) { _picStage[i] = stage; _pics[i].sprite = WorldArt.House((BuildingType)i, stage); _ghosts[i].enabled = stage < 0; Stand(_pics[i], i, 8, _floor, 1); }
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
