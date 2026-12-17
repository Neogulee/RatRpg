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

    /// <summary>Right-hand panel: resource bar, tab buttons, and the active tab's content.</summary>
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

            // resources
            var res = UiKit.Rect("Resources", rt);
            UiKit.Place(res, 0, 1, 1, 1, 6, -26, 6, 2);
            _gold = Resource(res, "prop_coin", 0f);
            _ore = Resource(res, "prop_ore", 0.4f);
            _acorns = Resource(res, "prop_acorn", 0.68f);

            // tabs
            var tabs = UiKit.Rect("Tabs", rt);
            UiKit.Place(tabs, 0, 1, 1, 1, 4, -54, 4, 28);
            _tabButtons = new Button[TabKeys.Length];
            _badges = new Image[TabKeys.Length];
            for (int i = 0; i < TabKeys.Length; i++)
            {
                int idx = i;
                var b = UiKit.Button("Tab" + i, tabs, Loc.Get(TabKeys[i]), () => Select(idx), 12);
                UiKit.Place(b.GetComponent<RectTransform>(), i / (float)TabKeys.Length, 0, (i + 1) / (float)TabKeys.Length, 1, 1, 0, 1, 0);
                _tabButtons[i] = b;
                var dot = UiKit.Image("Badge", b.transform, UiKit.Accent);
                UiKit.PlaceAt(dot.rectTransform, 1, 1, -4, -4, 7, 7, 1, 1);
                dot.enabled = false;
                _badges[i] = dot;
            }

            _content = UiKit.Rect("Content", rt);
            UiKit.Place(_content, 0, 0, 1, 1, 4, 4, 4, 58);
            Select(_lastTab);
        }

        private Text Resource(RectTransform parent, string icon, float x)
        {
            var ic = UiKit.Icon("Icon", parent, icon, 2);
            UiKit.PlaceAt(ic.rectTransform, x, 0.5f, 10, 0, 16, 16);
            var t = UiKit.Text("Value", parent, "", 14, TextAnchor.MiddleLeft);
            UiKit.Place(t.rectTransform, x, 0, x + 0.32f, 1, 22, 0, 0, 0);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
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
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0) return;
            _refresh = 0.2f;
            var g = _ui.Game;
            UiKit.SetText(_gold, NumberFormat.Short(g.S.Gold) + UiKit.Rich("  +" + NumberFormat.Short(g.GoldPerSecEma) + Loc.Get("per_sec"), UiKit.TextDim));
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
            public Button B1, B10, BMax, Auto;
            public Image Portrait;
            public Image Hat;
            public int HatShown = -2;
            public Sprite Face, Happy, Hurt;   // expression portraits
            public float HappyUntil = -1f;
            public int Mood;                   // 0 normal, 1 happy, 2 hurt
        }

        private UiRoot _ui;
        private readonly Row[] _rows = new Row[HeroDef.Count];

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            ScrollRect sr;
            var list = UiKit.ScrollList("List", area, out sr);
            UiKit.Place((RectTransform)sr.transform, 0, 0, 1, 1);
            foreach (var h in new[] { HeroClass.Digger, HeroClass.Slinger, HeroClass.Herbalist, HeroClass.EmberMage })
            {
                var r = new Row { H = h };
                var row = UiKit.Row("Hero", list, 54, UiKit.PanelLight);
                r.Portrait = UiKit.Icon("Portrait", row, "hero_" + HeroDef.Get(h).Key, 1); // 48px heroes: 1x keeps the old 2x footprint
                r.Face = r.Portrait.sprite;
                r.Happy = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key + "_happy") ?? r.Face;
                r.Hurt = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key + "_hurt") ?? r.Face;
                UiKit.PlaceAt(r.Portrait.rectTransform, 0, 0.5f, 26, -22, 42, 49, 0.5f, 0); // native size: pixels stay whole
                r.Portrait.raycastTarget = true;
                var hh0 = h;
                var pb = r.Portrait.gameObject.AddComponent<Button>();
                pb.targetGraphic = r.Portrait;
                pb.onClick.AddListener(() => CycleHat(hh0));
                r.Hat = HatOverlay(r.Portrait, 1);
                r.Name = UiKit.Text("Name", row, "", 13, TextAnchor.UpperLeft);
                UiKit.Place(r.Name.rectTransform, 0, 0, 1, 1, 50, 30, 172, 3);
                r.Stats = UiKit.Text("Stats", row, "", 10, TextAnchor.LowerLeft, UiKit.TextDim);
                UiKit.Place(r.Stats.rectTransform, 0, 0, 1, 1, 50, 2, 172, 20);
                var hh = h;
                r.B1 = UiKit.Button("B1", row, "", () => _ui.Runner.Act(() => _ui.Game.LevelUp(hh)), 11);
                UiKit.PlaceAt(r.B1.GetComponent<RectTransform>(), 1, 0.5f, -104, 0, 64, 44, 1, 0.5f);
                r.B10 = UiKit.Button("B10", row, Loc.Get("buy_x10"), () => _ui.Runner.Act(() => _ui.Game.LevelUpMany(hh, 10)), 11);
                UiKit.PlaceAt(r.B10.GetComponent<RectTransform>(), 1, 0.5f, -70, 11, 34, 21, 1, 0.5f);
                r.BMax = UiKit.Button("BMax", row, Loc.Get("buy_max"), () => _ui.Runner.Act(() => _ui.Game.LevelUpMany(hh, 10000)), 11);
                UiKit.PlaceAt(r.BMax.GetComponent<RectTransform>(), 1, 0.5f, -70, -11, 34, 21, 1, 0.5f);
                UiKit.Tooltip(r.B1, () => Tips.HeroLevel(_ui.Game, hh, 1));
                UiKit.Tooltip(r.B10, () => Tips.HeroLevel(_ui.Game, hh, 10));
                UiKit.Tooltip(r.BMax, () => Tips.HeroLevel(_ui.Game, hh, 0));
                r.Auto = UiKit.Button("Auto", row, Loc.Get("auto"), () => ToggleAuto(hh), 11);
                UiKit.PlaceAt(r.Auto.GetComponent<RectTransform>(), 1, 0.5f, -4, 0, 62, 44, 1, 0.5f);
                _rows[(int)h] = r;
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
            foreach (var r in _rows)
            {
                int L = g.S.HeroLevels[(int)r.H];
                bool unlocked = g.IsHeroUnlocked(r.H);
                string name = Loc.HeroName(r.H);
                if (L > 0) name += "  " + UiKit.Rich(Loc.F("level", L), UiKit.Accent);
                UiKit.SetText(r.Name, name);
                string stats;
                if (!unlocked) stats = Loc.F("locked_zone", HeroDef.Get(r.H).UnlockZone);
                else if (L == 0) stats = Loc.Get("herodesc_" + HeroDef.Get(r.H).Key);
                else
                {
                    int next = (L / Balance.MilestoneEvery + 1) * Balance.MilestoneEvery;
                    stats = Loc.F("dps", NumberFormat.Short(g.HeroDmg(r.H))) + "  " + Loc.F("hp", NumberFormat.Short(g.HeroMaxHp(r.H))) + "  " + Loc.F("next_milestone", next);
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
                    r.HatShown = hatNow; ShowHat(r.Hat, hatNow, 1);
                    r.Face = HeroFrame(r.H, "", hatNow); r.Happy = HeroFrame(r.H, "_happy", hatNow) ?? r.Face; r.Hurt = HeroFrame(r.H, "_hurt", hatNow) ?? r.Face; // [cross:C]
                    r.Portrait.sprite = r.Mood == 2 ? r.Hurt : r.Mood == 1 ? r.Happy : r.Face;
                }

                double cost = g.CostOf(r.H, L);
                string label = L == 0 ? Loc.F("hire", NumberFormat.Short(cost)) : Loc.F("levelup", 1, NumberFormat.Short(cost));
                UiKit.SetButton(r.B1, label, unlocked && g.S.Gold >= cost);
                bool canMany = unlocked && L > 0 && g.S.Gold >= cost;
                UiKit.SetButton(r.B10, Loc.Get("buy_x10"), canMany);
                UiKit.SetButton(r.BMax, Loc.Get("buy_max"), canMany);
                bool autoOn = g.S.HeroAutoWeights[(int)r.H] > 0;
                bool autoUnlocked = g.AutoLevelUnlocked;
                UiKit.SetButton(r.Auto, autoUnlocked ? Loc.Get("auto") + "\n" + Loc.Get(autoOn ? "on" : "off") : Loc.Get("auto") + "\n-", autoUnlocked);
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

    public sealed class VillageTab : ITab
    {
        private UiRoot _ui;
        private readonly Text[] _texts = new Text[Enums.BuildingCount];
        private readonly Button[] _buttons = new Button[Enums.BuildingCount];

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            ScrollRect sr;
            var list = UiKit.ScrollList("List", area, out sr);
            UiKit.Place((RectTransform)sr.transform, 0, 0, 1, 1);
            var hint = UiKit.Row("Hint", list, 30, UiKit.WithAlpha(UiKit.Bg, 0f));
            var ht = UiKit.Text("T", hint, Loc.Get("village_hint"), 11, TextAnchor.MiddleLeft, UiKit.TextDim);
            UiKit.Place(ht.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
            for (int i = 0; i < Enums.BuildingCount; i++)
            {
                int b = i;
                var row = UiKit.Row("Building", list, 44, UiKit.PanelLight);
                _texts[i] = UiKit.Text("T", row, "", 12, TextAnchor.MiddleLeft);
                UiKit.Place(_texts[i].rectTransform, 0, 0, 1, 1, 8, 0, 150, 0);
                _buttons[i] = UiKit.Button("Up", row, "", () => _ui.Runner.Act(() => _ui.Game.BuyBuilding((BuildingType)b)), 12);
                UiKit.PlaceAt(_buttons[i].GetComponent<RectTransform>(), 1, 0.5f, -6, 0, 140, 34, 1, 0.5f);
                UiKit.Tooltip(_buttons[i], () => Tips.Building(_ui.Game, (BuildingType)b));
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
                UiKit.SetText(_texts[i], Loc.Get("bld_" + i) + " " + UiKit.Rich(Loc.F("level", lv), UiKit.Accent) + "\n" + UiKit.Rich(desc, UiKit.TextDim));
                double cost = Game.BuildingCost(lv);
                UiKit.SetButton(_buttons[i], Loc.F("upgrade_cost", NumberFormat.Short(cost)), g.S.Ore >= cost);
            }
        }

        public void OnGameEvent(GameEvent e) { }
    }
}
