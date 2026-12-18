using System;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // Stream B3 (roster screens) owns this file: the party tab of the menu window.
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
                UiKit.SetFontSize(r.Stats, r.Tall ? 12 : 11);
                float left = 16 + 42 * k;
                float nameH = r.Tall ? 40 : 20;
                UiKit.Place(r.Name.rectTransform, 0, 1, 1, 1, left, -(nameH + 6), 8, 6);
                UiKit.Place(r.Stats.rectTransform, 0, 0, 1, 1, left, 44, 8, nameH + 4); // two lines of the pixel font [cross:B1]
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
}
