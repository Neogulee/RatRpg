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

    public sealed class PartyTab : ITab
    {
        private sealed class Row
        {
            public HeroClass H;
            public Text Name, Stats;
            public Button B1, Auto;
            public RectTransform Card;
            public float HatScale = 1;
            public bool Tall;
            public Image Portrait;
            public Image Hat;
            public int HatShown = -2;
            public Sprite Face, Happy, Hurt;   // expression portraits
            public float HappyUntil = -1f;
            public int Mood;                   // 0 normal, 1 happy, 2 hurt
        }

        private UiRoot _ui;
        private readonly Row[] _rows = new Row[HeroDef.Count];

        private RectTransform _area;
        private Vector2 _laidFor = new Vector2(-1, -1);

        /// <summary>
        /// R4b: one card per hero in a 2x2 grid (a single column when the menu is narrow): portrait, name and level,
        /// stats, the "auto" toggle in the card's corner and one level-up button — hold it to keep levelling, right-click
        /// for as many as the gold allows (was x1 / x10 / max / auto, four buttons per row).
        /// </summary>
        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _area = area;
            foreach (var h in new[] { HeroClass.Digger, HeroClass.Slinger, HeroClass.Herbalist, HeroClass.EmberMage })
            {
                var r = new Row { H = h };
                var card = UiKit.Image("Hero", area, UiKit.PanelLight).rectTransform;
                r.Card = card;
                r.Portrait = UiKit.Icon("Portrait", card, "hero_" + HeroDef.Get(h).Key, 1);
                r.Face = r.Portrait.sprite;
                r.Happy = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key + "_happy") ?? r.Face;
                r.Hurt = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key + "_hurt") ?? r.Face;
                r.Portrait.raycastTarget = true;
                var hh0 = h;
                var pb = r.Portrait.gameObject.AddComponent<Button>();
                pb.targetGraphic = r.Portrait;
                pb.onClick.AddListener(() => CycleHat(hh0));
                UiKit.Tooltip(pb, () => Loc.Get("hat_click_hint"));
                r.Hat = HatOverlay(r.Portrait, 1);
                r.Name = UiKit.Text("Name", card, "", 14, TextAnchor.UpperLeft);
                r.Stats = UiKit.Text("Stats", card, "", 12, TextAnchor.UpperLeft, UiKit.TextDim);
                var hh = h;
                r.B1 = UiKit.Button("B1", card, "", () => _ui.Runner.Act(() => _ui.Game.LevelUp(hh)), 12);
                var hold = r.B1.gameObject.AddComponent<HoldRepeat>();
                hold.Repeat = () => _ui.Runner.Act(() => _ui.Game.LevelUp(hh));
                hold.Right = () => _ui.Runner.Act(() => _ui.Game.LevelUpMany(hh, 10000));
                UiKit.Tooltip(r.B1, () => LevelTip(hh));
                r.Auto = UiKit.Button("Auto", card, Loc.Get("auto"), () => ToggleAuto(hh), 10);
                UiKit.Tooltip(r.Auto, () => Loc.Get(_ui.Game.AutoLevelUnlocked ? "auto_hint" : "auto_locked_hint"));
                _rows[(int)h] = r;
            }
            Layout();
        }

        private string LevelTip(HeroClass h)
        {
            var g = _ui.Game;
            string t = Tips.HeroLevel(g, h, 1);
            int more = Tips.Affordable(g, h, 10000);
            int L = g.S.HeroLevels[(int)h];
            if (L > 0) t += "\n" + UiKit.Rich(Loc.F("levelup_more_hint", Loc.F("level", L + System.Math.Max(1, more))), UiKit.TextDim);
            return t;
        }

        /// <summary>Cards fill the tab: 2x2 when wide enough, else one column; the portrait doubles when the card is tall.</summary>
        private void Layout()
        {
            var size = _area.rect.size;
            _laidFor = size;
            int cols = size.x >= 520 ? 2 : 1, rows = (_rows.Length + cols - 1) / cols;
            float gap = 6, cw = (size.x - gap * (cols - 1)) / cols, ch = Mathf.Max(96, (size.y - gap * (rows - 1)) / rows);
            int order = 0;
            foreach (var h in new[] { HeroClass.Digger, HeroClass.Slinger, HeroClass.Herbalist, HeroClass.EmberMage })
            {
                var r = _rows[(int)h];
                int c = order % cols, row = order / cols;
                order++;
                UiKit.PlaceAt(r.Card, 0, 1, c * (cw + gap), -row * (ch + gap), cw, ch, 0, 1);
                float k = ch >= 170 ? 2 : 1; // whole-pixel portrait: 2x in a tall card
                UiKit.PlaceAt(r.Portrait.rectTransform, 0, 1, 8, -8, 42 * k, 49 * k, 0, 1);
                ShowHat(r.Hat, r.HatShown, k);
                r.HatScale = k;
                r.Tall = k > 1;
                r.Stats.fontSize = r.Tall ? 12 : 11;
                float left = 16 + 42 * k;
                float nameH = r.Tall ? 40 : 20;
                UiKit.Place(r.Name.rectTransform, 0, 1, 1, 1, left, -(nameH + 6), 8, 6);
                UiKit.Place(r.Stats.rectTransform, 0, 0, 1, 1, left, 46, 8, nameH + 8);
                // bottom row: the level-up button and, beside it, the auto toggle (the name gets the card's full width)
                UiKit.PlaceAt(r.Auto.GetComponent<RectTransform>(), 1, 0, -8, 8, 60, 32, 1, 0);
                UiKit.Place(r.B1.GetComponent<RectTransform>(), 0, 0, 1, 0, left, 8, 74, -40); // two lines at 12px
            }
        }

        private static string PartyBuff(Game g, HeroClass h)
        {
            switch (h)
            {
                case HeroClass.Slinger: return Loc.F("buff_slinger", g.SlingerMark.ToString("0.00"));
                case HeroClass.EmberMage: return Loc.F("buff_mage", g.EmberAura.ToString("0.00"));
                case HeroClass.Herbalist: return Loc.F("buff_herb", g.HerbAura.ToString("0.00"), g.HerbHaste.ToString("0.00"));
            }
            return null;
        }

        private void CycleHat(HeroClass h)
        {
            var s = _ui.Game.S;
            s.HeroHats[(int)h] = Hats.Next(s, s.HeroHats[(int)h]);
            Sfx.Play("coin", 0.5f);
        }

        /// <summary>A hat image positioned on a hero sprite's head (scale = sprite pixel size).</summary>
        public static Image HatOverlay(Image heroSprite, float scale)
        {
            var hat = UiKit.Image("Hat", heroSprite.transform, Color.white);
            hat.enabled = false;
            return hat;
        }

        /// <summary>A hero frame ("", "_atk", "_happy", "_hurt"); with a cosmetic hat on, the bare-head version (job headwear off). [cross:C]</summary>
        public static Sprite HeroFrame(HeroClass h, string frame, int hatIndex)
        {
            string name = "hero_" + HeroDef.Get(h).Key + frame;
            return (hatIndex >= 0 ? SpriteFactory.Get(name + "_bare") : null) ?? SpriteFactory.Get(name);
        }

        public static void ShowHat(Image hat, int hatIndex, float scale)
        {
            if (hatIndex < 0) { hat.enabled = false; return; }
            var sp = SpriteFactory.Get("prop_hat_" + Hats.Keys[hatIndex]);
            hat.sprite = sp;
            hat.enabled = sp != null;
            if (sp == null) return;
            var rt = hat.rectTransform;
            int hw = (int)sp.rect.width, hh = (int)sp.rect.height;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(hw * scale, hh * scale);
            // hat's bottom row sits on sprite row SpriteHeadRow (from the top) of the hero sprite
            rt.anchoredPosition = new Vector2((Hats.SpriteHeadCol - hw / 2) * scale, (Hats.SpriteHeight - Hats.SpriteHeadRow - 1) * scale);
        }

        private void ToggleAuto(HeroClass h)
        {
            var w = _ui.Game.S.HeroAutoWeights;
            w[(int)h] = w[(int)h] > 0 ? 0 : AutoPlayer.HeroWeights[(int)h];
        }

        public void Refresh()
        {
            var g = _ui.Game;
            if (_area.rect.width != _laidFor.x || _area.rect.height != _laidFor.y) Layout();
            foreach (var r in _rows)
            {
                int L = g.S.HeroLevels[(int)r.H];
                bool unlocked = g.IsHeroUnlocked(r.H);
                string name = Loc.HeroName(r.H);
                if (L > 0) name += (r.Tall ? "\n" : "  ") + UiKit.Rich(Loc.F("level", L), UiKit.Accent); // a tall card: level on its own line (long English names)
                UiKit.SetText(r.Name, name);
                string stats;
                if (!unlocked) stats = Loc.F("locked_zone", HeroDef.Get(r.H).UnlockZone);
                else if (L == 0) stats = Loc.Get("herodesc_" + HeroDef.Get(r.H).Key);
                else
                {
                    int next = (L / Balance.MilestoneEvery + 1) * Balance.MilestoneEvery;
                    stats = Loc.F("dps", NumberFormat.Short(g.HeroDmg(r.H))) + (r.Tall ? "\n" : "  ") + Loc.F("hp", NumberFormat.Short(g.HeroMaxHp(r.H))) + "\n" + Loc.F("next_milestone", next); // a line each in a tall card
                    string buff = PartyBuff(g, r.H);
                    if (buff != null) stats += "\n" + UiKit.Rich(buff, UiKit.Good);
                }
                UiKit.SetText(r.Stats, stats);
                r.Portrait.color = unlocked ? Color.white : new Color(0.2f, 0.2f, 0.25f, 1);
                // a glance at the row says how each hero is doing: hurt below 30% or down, happy after a big moment
                var unit = g.Heroes[(int)r.H];
                int mood = L <= 0 || unit == null ? 0 : (!unit.Alive || unit.HpFrac < 0.3) ? 2 : Time.unscaledTime < r.HappyUntil ? 1 : 0;
                if (mood != r.Mood) { r.Mood = mood; r.Portrait.sprite = mood == 2 ? r.Hurt : mood == 1 ? r.Happy : r.Face; }
                int hatNow = g.S.HeroHats[(int)r.H];
                if (hatNow != r.HatShown)
                {
                    r.HatShown = hatNow; ShowHat(r.Hat, hatNow, r.HatScale);
                    r.Face = HeroFrame(r.H, "", hatNow); r.Happy = HeroFrame(r.H, "_happy", hatNow) ?? r.Face; r.Hurt = HeroFrame(r.H, "_hurt", hatNow) ?? r.Face; // [cross:C]
                    r.Portrait.sprite = r.Mood == 2 ? r.Hurt : r.Mood == 1 ? r.Happy : r.Face;
                }

                double cost = g.CostOf(r.H, L);
                string label = L == 0 ? Loc.F("hire", NumberFormat.Short(cost)) : Loc.F("levelup", 1, NumberFormat.Short(cost));
                bool can = unlocked && g.S.Gold >= cost;
                UiKit.SetButton(r.B1, label, can);
                r.B1.GetComponent<Image>().color = can ? UiKit.Hex("5f8a43") : UiKit.BtnColor; // affordable: the one green thing on the card
                bool autoOn = g.S.HeroAutoWeights[(int)r.H] > 0;
                bool autoUnlocked = g.AutoLevelUnlocked;
                UiKit.SetButton(r.Auto, Loc.Get("auto") + "\n" + (autoUnlocked ? Loc.Get(autoOn ? "on" : "off") : "-"), autoUnlocked);
                r.Auto.GetComponent<Image>().color = autoUnlocked && autoOn ? UiKit.Hex("6a8f4e") : UiKit.BtnColor;
            }
        }

        public void OnGameEvent(GameEvent e)
        {
            const float happyFor = 1.5f;
            switch (e.Type)
            {
                case GameEventType.HeroMilestone:
                case GameEventType.HeroHired:
                    if (e.A >= 0 && e.A < _rows.Length && _rows[e.A] != null) _rows[e.A].HappyUntil = Time.unscaledTime + happyFor;
                    break;
                case GameEventType.BossKilled:
                    foreach (var r in _rows) if (r != null) r.HappyUntil = Time.unscaledTime + happyFor;
                    break;
            }
        }
    }

    // ======================================================================== Village

    /// <summary>Lays cards out in a grid that fills an area (2 columns when wide enough) — the menu's card look (R4b).</summary>
    public static class CardGrid
    {
        public static void Place(RectTransform area, RectTransform[] cards, float top, int maxCols = 2, float minH = 80)
        {
            var size = area.rect.size;
            int cols = size.x >= 520 ? maxCols : 1, rows = (cards.Length + cols - 1) / cols;
            float gap = 6, cw = (size.x - gap * (cols - 1)) / cols, ch = Mathf.Max(minH, (size.y - top - gap * (rows - 1)) / rows);
            for (int i = 0; i < cards.Length; i++)
                UiKit.PlaceAt(cards[i], 0, 1, (i % cols) * (cw + gap), -top - (i / cols) * (ch + gap), cw, ch, 0, 1);
        }
    }

    /// <summary>The village: one card per building with its burrow as it stands in the camp (same picture as on the ground).</summary>
    public sealed class VillageTab : ITab
    {
        private UiRoot _ui;
        private RectTransform _area;
        private Vector2 _laidFor = new Vector2(-1, -1);
        private readonly RectTransform[] _cards = new RectTransform[Enums.BuildingCount];
        private readonly Image[] _pics = new Image[Enums.BuildingCount];
        private readonly int[] _picStage = { -9, -9, -9, -9 };
        private readonly Text[] _names = new Text[Enums.BuildingCount];
        private readonly Text[] _texts = new Text[Enums.BuildingCount];
        private readonly Button[] _buttons = new Button[Enums.BuildingCount];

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
                _pics[i] = UiKit.Image("Pic", card, Color.white);
                _names[i] = UiKit.Text("Name", card, "", 14, TextAnchor.UpperLeft);
                _texts[i] = UiKit.Text("T", card, "", 12, TextAnchor.UpperLeft, UiKit.TextDim);
                _buttons[i] = UiKit.Button("Up", card, "", () => _ui.Runner.Act(() => _ui.Game.BuyBuilding((BuildingType)b)), 12);
                UiKit.Tooltip(_buttons[i], () => Tips.Building(_ui.Game, (BuildingType)b));
            }
        }

        private void Layout()
        {
            _laidFor = _area.rect.size;
            CardGrid.Place(_area, _cards, 24);
            for (int i = 0; i < _cards.Length; i++)
            {
                bool tall = _cards[i].rect.height >= 150;
                float k = tall ? 3 : 2, pw = 34 * k, ph = 30 * k;
                UiKit.PlaceAt(_pics[i].rectTransform, 0, 1, 8, -8, pw, ph, 0, 1);
                UiKit.Place(_names[i].rectTransform, 0, 1, 1, 1, pw + 16, -26, 8, 8);
                UiKit.Place(_texts[i].rectTransform, 0, 0, 1, 1, pw + 16, 46, 8, 30);
                UiKit.Place(_buttons[i].GetComponent<RectTransform>(), 0, 0, 1, 0, pw + 16, 8, 8, -36);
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
                if (stage != _picStage[i]) { _picStage[i] = stage; _pics[i].sprite = WorldArt.House((BuildingType)i, stage); }
                double cost = Game.BuildingCost(lv);
                bool can = g.S.Ore >= cost;
                UiKit.SetButton(_buttons[i], Loc.F("upgrade_cost", NumberFormat.Short(cost)), can);
                _buttons[i].GetComponent<Image>().color = can ? UiKit.Hex("5f8a43") : UiKit.BtnColor;
            }
        }

        public void OnGameEvent(GameEvent e) { }
    }

    /// <summary>Hold a button to keep repeating it (after a short wait, faster and faster); right-click for the big step.</summary>
    public sealed class HoldRepeat : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public System.Action Repeat, Right;
        private bool _held;
        private float _t, _next;
        private int _n;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e)
        {
            if (e != null && e.button == UnityEngine.EventSystems.PointerEventData.InputButton.Right) { if (Right != null) Right(); return; }
            _held = true; _t = 0; _next = 0.45f; _n = 0;
        }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { _held = false; }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { _held = false; }

        private void Update()
        {
            if (!_held || Repeat == null) return;
            _t += Time.unscaledDeltaTime;
            while (_t >= _next) { Repeat(); _n++; _next += Mathf.Max(0.03f, 0.14f - _n * 0.01f); }
        }
    }
}
