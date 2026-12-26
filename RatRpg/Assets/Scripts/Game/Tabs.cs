using System;
using System.Collections.Generic;
using System.Text;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // ======================================================================== Migrate (prestige + talents)

    public sealed class MigrateTab : ITab
    {
        private UiRoot _ui;
        private MenuColumns _page;
        private Text _info;
        private Button _migrate, _heirloom;
        private RectTransform _heirloomTile;
        private string _heirloomShown;
        private Button _autoMigrate, _autoTalents;
        private readonly Text[] _tText = new Text[Enums.TalentCount];
        private readonly Text[] _tradText = new Text[3];
        private readonly Button[,] _tradBtn = new Button[3, 2];
        private readonly Button[] _tBtn = new Button[Enums.TalentCount];

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _page = new MenuColumns(area); // left: leaving and what comes along; right: the acorns' talents
            var top = _page.Row("Top", 144, 0, UiKit.PanelLight);
            _info = UiKit.Text("Info", top, "", 11, TextAnchor.UpperLeft);
            UiKit.Place(_info.rectTransform, 0, 0, 1, 1, 8, 62, 8, 4);
            _migrate = UiKit.Button("Migrate", top, "", AskMigrate, 13, UiKit.Hex("8a6a2e"));
            UiKit.Place(_migrate.GetComponent<RectTransform>(), 0, 0, 1, 0, 8, 31, 8, -59);
            _autoMigrate = UiKit.Button("AutoMigrate", top, "", () => _ui.Game.S.AutoMigrate = !_ui.Game.S.AutoMigrate, 10);
            UiKit.Place(_autoMigrate.GetComponent<RectTransform>(), 0, 0, 1, 0, 8, 5, 8, -28);

            // the heirloom (L3): which piece of gear comes along; a click goes to the gear page, where it is marked
            var hr = _page.Row("Heirloom", 40, 0, UiKit.WithAlpha(UiKit.Bg, 0f));
            _heirloom = UiKit.Button("HeirloomRow", hr, "", () => _ui.SetPanelOpen(true, 1), 11, UiKit.PanelLight);
            UiKit.Place((RectTransform)_heirloom.transform, 0, 0, 1, 1);
            UiKit.Label(_heirloom).alignment = TextAnchor.MiddleLeft;
            UiKit.Place(UiKit.Label(_heirloom).rectTransform, 0, 0, 1, 1, 46, 0, 6, 0);
            UiKit.Tooltip(_heirloom, () => Loc.Get("gear_heirloom_tip"));

            _page.Head(Loc.Get("trad_title"), 0);
            for (int tier = 0; tier < 3; tier++)
            {
                int tt = tier;
                var row = _page.Row("Tradition", 52, 0, UiKit.PanelLight);
                _tradText[tier] = UiKit.Text("Lock", row, "", 11, TextAnchor.MiddleCenter, UiKit.TextDim);
                UiKit.Place(_tradText[tier].rectTransform, 0, 0, 1, 1);
                for (int c = 0; c < 2; c++)
                {
                    int cc = c;
                    var b = UiKit.Button("Choice", row, "", () => AskTradition(tt, cc), 10);
                    UiKit.Place(b.GetComponent<RectTransform>(), c * 0.5f, 0, c * 0.5f + 0.5f, 1, 3, 3, 3, 3);
                    _tradBtn[tier, c] = b;
                    UiKit.Tooltip(b, () => Tips.Tradition(_ui.Game, tt, cc));
                }
            }

            // housekeeping (#194): the switch sits at the head of what it buys, as auto-build does over the village cards
            var auto = _page.Row("AutoTalentsRow", 28, 1, UiKit.WithAlpha(UiKit.Bg, 0f));
            _autoTalents = UiKit.Button("AutoTalents", auto, "", () => _ui.Game.S.AutoTalents = !_ui.Game.S.AutoTalents, 10); // same look as auto-migrate
            UiKit.Place(_autoTalents.GetComponent<RectTransform>(), 0, 0, 1, 1, 0, 2, 0, 2);
            var hint = _page.Row("Hint", 34, 1, UiKit.WithAlpha(UiKit.Bg, 0f));
            var ht = UiKit.Text("T", hint, Loc.Get("talent_hint"), 10, TextAnchor.MiddleLeft, UiKit.TextDim);
            UiKit.Place(ht.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);

            for (int i = 0; i < Enums.TalentCount; i++)
            {
                int t = i;
                var row = _page.Row("Talent", i == (int)TalentType.HeadStart ? 64 : 50, 1, UiKit.PanelLight);
                _tText[i] = UiKit.Text("T", row, "", 11, TextAnchor.MiddleLeft);
                UiKit.Place(_tText[i].rectTransform, 0, 0, 1, 1, 8, 0, 106, 0);
                _tBtn[i] = UiKit.Button("Buy", row, "", () => _ui.Runner.Act(() => _ui.Game.BuyTalent((TalentType)t)), 11);
                UiKit.Tooltip(_tBtn[i], () => Tips.Talent(_ui.Game, (TalentType)t));
                UiKit.PlaceAt(_tBtn[i].GetComponent<RectTransform>(), 1, 0.5f, -6, 0, 100, 28, 1, 0.5f);
            }
        }

        private void AskTradition(int tier, int choice)
        {
            var g = _ui.Game;
            if (!g.CanChooseTradition(tier)) return;
            string key = "trad_" + tier + "_" + choice;
            _ui.ShowPopup(Loc.Get("trad_title"), Loc.Get(key) + "\n" + Loc.Get("trad" + "d_" + tier + "_" + choice), Loc.Get("ok"), () => g.ChooseTradition(tier, choice), Loc.Get("cancel"), null);
        }

        private void AskMigrate()
        {
            var g = _ui.Game;
            if (!g.CanPrestige()) return;
            double before = Game.AcornDamageMult(g.S.Acorns), after = Game.AcornDamageMult(g.S.Acorns + g.PendingAcorns());
            _ui.ShowPopup(Loc.Get("migrate_title"), Loc.F("migrate_confirm", NumberFormat.Short(g.PendingAcorns()))
                + "\n" + UiKit.Rich(Loc.F("migrate_gain", NumberFormat.Short(before), NumberFormat.Short(after), NumberFormat.Short(after / before)), UiKit.Good)
                + "\n" + UiKit.Rich(HeirloomLine(g), UiKit.TextDim)
                + "\n" + Loc.Get("migrate_desc"),
                Loc.Get("ok"), () => g.Prestige(), Loc.Get("cancel"), null);
        }

        /// <summary>"Heirloom: Acorn Mallet (zone 12) comes along" or how to pick one.</summary>
        private static string HeirloomLine(Game g)
        {
            var it = g.Heirloom;
            return it == null ? Loc.Get("migrate_heirloom_none") : Loc.F("migrate_heirloom", GearTab.BaseName(it));
        }

        private void ShowHeirloom(Game g)
        {
            var it = g.Heirloom;
            string sig = HeirloomLine(g) + (it == null ? "" : ":" + it.Id);
            UiKit.SetButton(_heirloom, HeirloomLine(g), true);
            if (sig == _heirloomShown) return;
            _heirloomShown = sig;
            if (_heirloomTile != null) UnityEngine.Object.Destroy(_heirloomTile.gameObject);
            float px = LootArt.Snap(_heirloom.transform, 1.3f), size = 24 * px;
            var box = UiKit.Rect("HeirloomTile", _heirloom.transform);
            UiKit.PlaceAt(box, 0, 0.5f, 5, 0, size, size, 0, 0.5f);
            GearTab.Tile(box, it, ItemSlot.Charm, px);
            _heirloomTile = box;
        }

        public void Refresh()
        {
            var g = _ui.Game;
            _page.Layout();
            ShowHeirloom(g);
            double pending = g.PendingAcorns();
            var sb = new StringBuilder();
            sb.Append(UiKit.Rich(Loc.Get("migrate_title"), UiKit.Accent)).Append('\n');
            double mult = 1 + Balance.AcornDmgBonus * g.S.Acorns;
            sb.Append(Loc.F("acorn_bonus", Math.Round(Balance.AcornDmgBonus * 100), NumberFormat.Short(mult))).Append('\n');
            if (g.S.Relics > 0) sb.Append(UiKit.Rich(Loc.F("relic_line", g.S.Relics, NumberFormat.Short(g.RelicPower)), UiKit.RarityColors[4])).Append('\n');
            if (g.S.MaxZone < Balance.PrestigeMinZone) sb.Append(UiKit.Rich(Loc.F("migrate_need", Balance.PrestigeMinZone), UiKit.TextDim));
            else if (pending >= 1)
                // same rule the auto-migrate uses: past the run's peak acorn efficiency, or stalled
                if (AutoPlayer.ShouldPrestige(g, g.SecondsSinceProgress)) sb.Append(UiKit.Rich(Loc.Get("migrate_advice_good"), UiKit.Good));
                else if (pending >= g.S.Acorns + 1) sb.Append(UiKit.Rich(Loc.Get("migrate_advice_ok"), UiKit.Accent));
                else sb.Append(UiKit.Rich(Loc.Get("migrate_advice_wait"), UiKit.TextDim));
            UiKit.SetText(_info, sb.ToString());
            UiKit.SetButton(_migrate, Loc.F("migrate_btn", NumberFormat.Short(pending)), pending >= 1);
            bool amUnlocked = g.AutoMigrateUnlocked;
            UiKit.SetButton(_autoMigrate, amUnlocked ? Loc.F("auto_migrate", Loc.Get(g.S.AutoMigrate ? "on" : "off")) : Loc.F("auto_migrate_locked", Balance.AutoMigrateUnlockPrestiges), amUnlocked);
            bool asUnlocked = g.AutoSpendUnlocked;
            UiKit.SetButton(_autoTalents, asUnlocked ? Loc.F("auto_talents", Loc.Get(g.S.AutoTalents ? "on" : "off")) : Loc.F("auto_talents_locked", Balance.AutoSpendUnlockPrestiges), asUnlocked);
            _autoTalents.GetComponent<Image>().color = g.AutoTalentsOn ? UiKit.Hex("6a8f4e") : UiKit.BtnColor;
            _autoMigrate.GetComponent<Image>().color = amUnlocked && g.S.AutoMigrate ? UiKit.Hex("6a8f4e") : UiKit.BtnColor;

            for (int tier = 0; tier < 3; tier++)
            {
                bool unlocked = g.TraditionUnlocked(tier);
                int chosen = g.S.Traditions[tier];
                UiKit.SetText(_tradText[tier], unlocked ? "" : Loc.F("trad_locked", Balance.TraditionUnlockPrestiges[tier]));
                for (int c = 0; c < 2; c++)
                {
                    var b = _tradBtn[tier, c];
                    if (b.gameObject.activeSelf != unlocked) b.gameObject.SetActive(unlocked);
                    if (!unlocked) continue;
                    string label = Loc.Get("trad_" + tier + "_" + c) + "\n" + UiKit.Rich(Loc.Get("tradd_" + tier + "_" + c), UiKit.TextDim);
                    UiKit.SetButton(b, label, chosen < 0);
                    b.GetComponent<Image>().color = chosen == c ? UiKit.Hex("6a8f4e") : chosen >= 0 ? UiKit.BtnOffColor : UiKit.BtnColor;
                }
            }

            for (int i = 0; i < Enums.TalentCount; i++)
            {
                var t = (TalentType)i;
                int lv = g.S.Talents[i];
                string desc = t == TalentType.HeadStart
                    ? Loc.F("talentdesc_4", g.HeadStartStages(lv))
                    : Loc.Get("talentdesc_" + i);
                if (t == TalentType.SharpTeeth) desc += VillageTab.NextGain(Balance.TalentDmgPerLevel, lv);
                else if (t == TalentType.GoldenWhiskers) desc += VillageTab.NextGain(Balance.TalentGoldPerLevel, lv);
                else if (t == TalentType.ThickFur) desc += VillageTab.NextGain(Balance.TalentHpPerLevel, lv);
                UiKit.SetText(_tText[i], Loc.Get("talent_" + i) + " " + UiKit.Rich(Loc.F("level", lv), UiKit.Accent) + "\n" + UiKit.Rich(desc, UiKit.TextDim));
                bool maxed = lv >= Enums.TalentMaxLevel[i];
                UiKit.SetButton(_tBtn[i], maxed ? Loc.Get("talent_max") : Loc.F("talent_buy", NumberFormat.Short(Game.TalentCost(t, lv))), !maxed && g.CanBuyTalent(t));
            }
        }

        public void OnGameEvent(GameEvent e) { }
    }

    // ======================================================================== Records

    public sealed class RecordsTab : ITab
    {
        private UiRoot _ui;
        private Text _stats, _stats2;
        private Text _recTitle, _recLines;
        private MenuColumns _page;
        private int _achCount = -1;
        private const int FixedRows = 2; // stats + personal records survive the list rebuild

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _page = new MenuColumns(area); // left: numbers, keepsakes, creatures; right: the achievements
            var top = _page.Row("Stats", 100, 0, UiKit.PanelLight);
            _stats = UiKit.Text("T", top, "", 11, TextAnchor.UpperLeft);
            UiKit.Place(_stats.rectTransform, 0, 0, 0.5f, 1, 8, 4, 2, 5);
            _stats2 = UiKit.Text("T2", top, "", 11, TextAnchor.UpperLeft);
            UiKit.Place(_stats2.rectTransform, 0.5f, 0, 1, 1, 2, 4, 4, 5);
            // personal records: something to beat after a restart
            var rec = _page.Row("Records", 84, 0, UiKit.Panel);
            _recTitle = UiKit.Text("Title", rec, "", 11, TextAnchor.UpperLeft, UiKit.Accent);
            UiKit.Place(_recTitle.rectTransform, 0, 1, 1, 1, 8, -20, 8, 2);
            _recLines = UiKit.Text("L", rec, "", 11, TextAnchor.UpperLeft);
            UiKit.Place(_recLines.rectTransform, 0, 0, 1, 1, 8, 2, 4, 19);
        }

        /// <summary>"—" until there is something to show, so an empty record reads as a goal, not a zero.</summary>
        private static string RecordLine(string key, bool has, string value)
        {
            return Loc.Get(key) + ": " + (has ? value : UiKit.Rich(Loc.Get("rec_none"), UiKit.TextDim));
        }

        public void Refresh()
        {
            var g = _ui.Game;
            var s = g.S;
            var l = new List<string> { Stat("stat_playtime", NumberFormat.Duration(s.PlayTime)), Stat("stat_kills", NumberFormat.Short(s.TotalKills)), Stat("stat_bosses", NumberFormat.Short(s.BossKills)), Stat("stat_best", Game.ZoneOf(s.BestStageEver).ToString()), Stat("stat_prestiges", s.Prestiges.ToString()) };
            var m = new List<string> { Stat("stat_legends", s.LegendariesFound.ToString()), Loc.F("stat_legcodex", s.LegendaryCodexCount(), HeroDef.Count * GameState.LegendaryPowerKinds) };
            if (s.PupsRescued > 0) m.Add(Loc.F("stat_pups", s.PupsRescued));
            if (s.RaresCaught > 0) m.Add(Loc.F("stat_rares", s.RaresCaught));
            if (s.ElitesSeen != 0) m.Add(Loc.F("stat_elites", g.ElitesSeenCount, EliteDef.Count));
            UiKit.SetText(_stats, string.Join("\n", l));
            UiKit.SetText(_stats2, string.Join("\n", m));
            // records survive a data reset (A): the title says how many restarts they span
            UiKit.SetText(_recTitle, Loc.Get("rec_title") + (s.Restarts > 0 ? "  " + UiKit.Rich(Loc.F("rec_restarts", s.Restarts), UiKit.TextDim) : ""));
            UiKit.SetText(_recLines,
                RecordLine("rec_ending", s.FastestEnding > 0, NumberFormat.Duration(s.FastestEnding)) + "\n" +
                RecordLine("rec_fastest", s.FastestMigration > 0, NumberFormat.Duration(s.FastestMigration)) + "\n" +
                RecordLine("rec_gain", s.BestMigrationGain > 0, "x" + NumberFormat.Short(s.BestMigrationGain)) + "\n" +
                Loc.Get("rec_lap") + ": " + Loc.Get("rec_lap_" + Math.Max(0, Math.Min(4, s.BestLap))));

            int trophySum = 0; for (int i = 0; i < TrophyDef.Count; i++) trophySum += s.Trophies[i];
            int stamp = s.Achievements.Count + s.Bestiary.Count * 1000 + trophySum * 1000000 + Game.ZoneOf(s.BestStageEver) / BiomeDef.ZonesPerBiome * 100000000;
            if (_achCount == stamp) { _page.Layout(); return; }
            _achCount = stamp;
            _page.RemoveFrom(FixedRows);

            // boss trophies (12-25): five keepsakes, the tier under each; hover for what it does and where the next one waits
            {
                int nt, ntier, nzone;
                g.NextTrophy(out nt, out ntier, out nzone);
                string next = nzone > 0 ? Loc.F("trophy_next", nzone, TrophyBossName(nt, ntier)) : Loc.Get("trophy_all");
                var thead = _page.Row("TrophyHead", 34, 0, UiKit.WithAlpha(UiKit.Bg, 0f));
                var tt = UiKit.Text("T", thead, Loc.F("trophy_title", g.TrophyCount, TrophyDef.Count) + "\n" + UiKit.Rich(next, UiKit.TextDim), 11, TextAnchor.MiddleLeft, UiKit.Accent);
                UiKit.Place(tt.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
                var trow = _page.Row("Trophies", 44, 0, UiKit.Panel);
                for (int i = 0; i < TrophyDef.Count; i++)
                {
                    int tier = s.Trophies[i], idx = i;
                    var ic = UiKit.Icon("Trophy", trow, TrophyDef.IconKey(i), 2);
                    UiKit.PlaceAt(ic.rectTransform, 0, 0, 30 + i * 56, 14, 24, 24, 0.5f, 0);
                    ic.color = tier > 0 ? Color.white : new Color(0, 0, 0, 0.5f);
                    ic.raycastTarget = true;
                    UiKit.Tooltip(ic, () => TrophyTip(_ui.Game, idx));
                    var lbl = UiKit.Text("N", trow, tier > 0 ? TrophyDef.Roman(tier) : Loc.Get("bestiary_unknown"), 9, TextAnchor.LowerCenter, tier > 0 ? UiKit.Accent : UiKit.TextDim);
                    UiKit.PlaceAt(lbl.rectTransform, 0, 0, 30 + i * 56, 0, 56, 12, 0.5f, 0);
                }
            }
            // bestiary: a row of portraits, unknown ones as silhouettes
            var head = _page.Row("BestiaryHead", 20, 0, UiKit.WithAlpha(UiKit.Bg, 0f));
            var htxt = UiKit.Text("T", head, Loc.F("bestiary_title", s.Bestiary.Count, BiomeDef.EnemyKindCount, Math.Round(Balance.BestiaryGoldBonus * 100 * s.Bestiary.Count)), 11, TextAnchor.MiddleLeft, UiKit.Accent);
            UiKit.Place(htxt.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
            RectTransform strip = null;
            int n = 0, perRow = BiomeDef.KindsPerBiome; // a row per biome: its regulars, the boss, the golden runaway (12-25)
            foreach (var def in BiomeDef.AllEnemies())
            {
                if (n % perRow == 0) strip = _page.Row("Bestiary", 52, 0, UiKit.Panel); // 36px enemies need the room [cross:C]
                double kills;
                bool known = s.Bestiary.TryGetValue(def.Key, out kills);
                var ic = UiKit.Icon("E", strip, "enemy_" + def.SpriteKey, 1); // 36px enemies: 1x keeps the old 2x footprint [cross:C]
                UiKit.PlaceAt(ic.rectTransform, 0, 0, 24 + (n % perRow) * 46, 12, 42, 37, 0.5f, 0); // native size, above the count
                ic.color = known ? Color.white : new Color(0, 0, 0, 0.55f);
                if (known)
                {
                    // hover a known species: its name, kills and a line of lore (unknown ones keep their mystery)
                    ic.raycastTarget = true;
                    var d = def;
                    UiKit.Tooltip(ic, () => Tips.Species(_ui.Game, d));
                }
                var lbl = UiKit.Text("N", strip, known ? NumberFormat.Short(kills) : Loc.Get("bestiary_unknown"), 9, TextAnchor.LowerCenter, UiKit.TextDim);
                UiKit.PlaceAt(lbl.rectTransform, 0, 0, 24 + (n % perRow) * 46, 0, 46, 12, 0.5f, 0);
                n++;
            }
            _page.Head(Loc.F("stat_achievements", s.Achievements.Count, AchievementDef.All.Length, Math.Round(Balance.AchievementGoldBonus * 100 * s.Achievements.Count)), 1);
            foreach (var a in AchievementDef.All)
            {
                bool done = s.Achievements.Contains(a.Id);
                string words = (done ? "★ " : "☆ ") + Loc.AchievementFull(a);
                var row = _page.Row("Ach", LootArt.Lines(words, 12, 280) > 1 ? 34 : 19, 1, done ? UiKit.PanelLight : UiKit.Panel);
                var t = UiKit.Text("T", row, words, 11, TextAnchor.MiddleLeft, done ? UiKit.Accent : UiKit.TextDim);
                UiKit.Place(t.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
            }
            _page.Layout();
        }

        private static string Stat(string key, string value) { return Loc.Get(key) + ": " + value; }

        /// <summary>"Ancient Toad Chief": the boss that holds a trophy's tier (later laps wear their lap's name).</summary>
        public static string TrophyBossName(int trophy, int tier)
        {
            string name = Loc.EnemyName(BiomeDef.All[trophy].Boss.Key);
            return tier > 1 ? Loc.F("lap_" + Math.Min(4, tier - 1), name) : name;
        }

        /// <summary>Name and tier, what it does now, and where the next tier waits.</summary>
        public static string TrophyTip(Game g, int trophy)
        {
            int tier = g.TrophyTier(trophy);
            var sb = new StringBuilder(UiKit.Rich(Loc.Get(TrophyDef.LocKey(trophy)) + (tier > 0 ? " " + TrophyDef.Roman(tier) : ""), UiKit.Accent));
            if (tier > 0) sb.Append('\n').Append(Game.TrophyEffectText(trophy, tier));
            else sb.Append('\n').Append(UiKit.Rich(Loc.F("trophy_locked", TrophyDef.ZoneOf(trophy, 1), TrophyBossName(trophy, 1)), UiKit.TextDim));
            if (tier > 0 && tier < TrophyDef.MaxTier && TrophyDef.ZoneOf(trophy, tier + 1) <= Balance.WorldEndZone)
                sb.Append('\n').Append(UiKit.Rich(Loc.F("trophy_better", TrophyDef.ZoneOf(trophy, tier + 1), TrophyDef.Roman(tier + 1), Game.TrophyEffectText(trophy, tier + 1)), UiKit.TextDim));
            return sb.ToString();
        }

        public void OnGameEvent(GameEvent e) { }
    }

    // ======================================================================== Hover help

    /// <summary>Tooltip texts: what the row does not already say (before → after, the hidden cost, what is still missing).</summary>
    public static class Tips
    {
        private static string X(double m) { return "x" + m.ToString(m >= 100 ? "0" : "0.00", System.Globalization.CultureInfo.InvariantCulture); }

        private static string Missing(double have, double cost, string currencyKey)
        {
            string line = Loc.F("tip_cost", NumberFormat.Short(cost), Loc.Get(currencyKey), NumberFormat.Short(have));
            if (have < cost) line += "  " + UiKit.Rich(Loc.F("tip_short", NumberFormat.Short(cost - have)), UiKit.BadText);
            return line;
        }

        public static string Talent(Game g, TalentType t)
        {
            int lv = g.S.Talents[(int)t];
            var sb = new StringBuilder();
            sb.Append(UiKit.Rich(Loc.Get("talent_" + (int)t) + "  " + Loc.F("level", lv) + " → " + Loc.F("level", lv + 1), UiKit.Accent));
            if (lv >= Enums.TalentMaxLevel[(int)t]) return UiKit.Rich(Loc.Get("talent_" + (int)t), UiKit.Accent) + "\n" + Loc.Get("talent_max");
            double cost = Game.TalentCost(t, lv);
            // spent acorns stop counting toward the held-acorn damage bonus: show the net effect, not just the gain
            double acornLoss = Game.AcornDamageMult(Math.Max(0, g.S.Acorns - cost)) / Game.AcornDamageMult(g.S.Acorns);
            double gain = 1;
            string stat = null;
            if (t == TalentType.SharpTeeth) { gain = (1 + Balance.TalentDmgPerLevel * (lv + 1)) / (1 + Balance.TalentDmgPerLevel * lv); stat = "dmg"; }
            else if (t == TalentType.GoldenWhiskers) { gain = (1 + Balance.TalentGoldPerLevel * (lv + 1)) / (1 + Balance.TalentGoldPerLevel * lv); stat = "gold"; }
            else if (t == TalentType.ThickFur) { gain = (1 + Balance.TalentHpPerLevel * (lv + 1)) / (1 + Balance.TalentHpPerLevel * lv); stat = "hp"; }
            if (stat == "dmg")
            {
                double net = gain * acornLoss;
                sb.Append('\n').Append(Loc.F("tip_talent_net", X(gain), X(acornLoss), UiKit.Rich(X(net), net >= 1 ? UiKit.Good : UiKit.BadText)));
            }
            else
            {
                if (stat != null) sb.Append('\n').Append(UiKit.Rich(Loc.F("tip_gain_" + stat, X(gain)), UiKit.Good));
                if (acornLoss < 0.9995) sb.Append('\n').Append(UiKit.Rich(Loc.F("tip_talent_cost", X(acornLoss)), UiKit.BadText));
            }
            sb.Append('\n').Append(Missing(g.S.Acorns, cost, "cur_acorn"));
            return sb.ToString();
        }

        public static string Building(Game g, BuildingType b)
        {
            int lv = g.S.Buildings[(int)b];
            var sb = new StringBuilder();
            sb.Append(UiKit.Rich(Loc.Get("bld_" + (int)b) + "  " + Loc.F("level", lv) + " → " + Loc.F("level", lv + 1), UiKit.Accent)).Append('\n');
            string now, next;
            switch (b)
            {
                case BuildingType.Forge: now = Loc.F("blddesc_0", Math.Round(Balance.ForgePerLevel * lv * 100)); next = Loc.F("blddesc_0", Math.Round(Balance.ForgePerLevel * (lv + 1) * 100)); break;
                case BuildingType.TrainingHall: now = Loc.F("blddesc_1", Math.Round(Balance.TrainingPerLevel * lv * 100)); next = Loc.F("blddesc_1", Math.Round(Balance.TrainingPerLevel * (lv + 1) * 100)); break;
                case BuildingType.Granary:
                    now = Loc.F("blddesc_2", (Balance.BaseOfflineCapHours + Balance.GranaryHoursPerLevel * lv).ToString("0"));
                    next = Loc.F("blddesc_2", (Balance.BaseOfflineCapHours + Balance.GranaryHoursPerLevel * (lv + 1)).ToString("0")); break;
                default: now = Loc.F("blddesc_3", Math.Round(Balance.TreasuryPerLevel * lv * 100)); next = Loc.F("blddesc_3", Math.Round(Balance.TreasuryPerLevel * (lv + 1) * 100)); break;
            }
            sb.Append(now).Append("  →  ").Append(UiKit.Rich(next, UiKit.Good)).Append('\n');
            sb.Append(Missing(g.S.Ore, Game.BuildingCost(lv), "cur_ore"));
            return sb.ToString();
        }

        /// <summary>Levels of this hero that the current gold buys (geometric costs), capped.</summary>
        public static int Affordable(Game g, HeroClass h, int cap) { return AffordableSlot(g, (int)h, cap); }
        public static int AffordableSlot(Game g, int slot, int cap)
        {
            double c0 = g.SlotCost(slot, g.S.HeroLevels[slot]), r = Balance.HeroCostGrowth;
            if (c0 <= 0 || g.S.Gold < c0) return 0;
            int n = (int)Math.Floor(Math.Log(1 + g.S.Gold * (r - 1) / c0) / Math.Log(r));
            while (n > 0 && g.SlotLevelCostN(slot, n) > g.S.Gold) n--; // float safety
            return Math.Min(n, cap);
        }

        private static string Eta(Game g, double missing)
        {
            if (missing <= 0 || g.GoldPerSecEma <= 0) return "";
            double sec = missing / g.GoldPerSecEma;
            return sec > 24 * 3600 ? "" : "  " + UiKit.Rich(Loc.F("tip_eta", NumberFormat.Duration(sec)), UiKit.TextDim);
        }

        /// <summary>Hire / level-up buttons. n = 1, 10, or 0 for "max".</summary>
        public static string HeroLevel(Game g, HeroClass h, int n) { return SlotLevel(g, (int)h, n); }
        /// <summary>The same for a party slot (F3b): a free slot has its own training cost.</summary>
        public static string SlotLevel(Game g, int slot, int n)
        {
            var h = g.SlotClass(slot);
            int L = g.S.HeroLevels[slot];
            var sb = new StringBuilder();
            if (L == 0)
            {
                if (n != 1) return null;
                double hire = g.SlotCost(slot, 0);
                sb.Append(UiKit.Rich(Loc.HeroName(h), UiKit.Accent)).Append('\n').Append(Loc.Get("herodesc_" + HeroDef.Get(h).Key)).Append('\n');
                sb.Append(Missing(g.S.Gold, hire, "cur_gold")).Append(Eta(g, hire - g.S.Gold));
                return sb.ToString();
            }
            int buy = n > 0 ? n : Math.Max(1, AffordableSlot(g, slot, 10000));
            double cost = g.SlotLevelCostN(slot, buy);
            double gain = Game.BaseHeroDmg(h, L + buy) / Game.BaseHeroDmg(h, L);
            sb.Append(UiKit.Rich(Loc.HeroName(h) + "  " + Loc.F("level", L) + " → " + Loc.F("level", L + buy), UiKit.Accent));
            sb.Append('\n').Append(Loc.F("tip_hero_gain", X(gain)));
            int next = (L / Balance.MilestoneEvery + 1) * Balance.MilestoneEvery;
            if (L + buy < next)
            {
                // the awakening is where the big jump is: say how far it is
                double toNext = g.SlotLevelCostN(slot, next - L);
                sb.Append('\n').Append(UiKit.Rich(Loc.F("tip_hero_awaken", next, next - L, NumberFormat.Short(toNext), X(Balance.MilestoneDmgMult)), UiKit.Good)).Append(Eta(g, toNext - g.S.Gold));
            }
            else sb.Append("  ").Append(UiKit.Rich(Loc.F("tip_hero_awakens", X(Balance.MilestoneDmgMult)), UiKit.Good));
            sb.Append('\n').Append(Missing(g.S.Gold, cost, "cur_gold")).Append(Eta(g, cost - g.S.Gold));
            return sb.ToString();
        }

        public static string Species(Game g, EnemyDef def)
        {
            double kills;
            g.S.Bestiary.TryGetValue(def.Key, out kills);
            string head = UiKit.Rich(Loc.EnemyName(def.Key), UiKit.Accent) + "  " + UiKit.Rich(Loc.F("tip_kills", NumberFormat.Short(kills)), UiKit.TextDim);
            return Loc.Has("enemylore_" + def.Key) ? head + "\n" + Loc.Get("enemylore_" + def.Key) : head;
        }

        public static string Tradition(Game g, int tier, int choice)
        {
            string head = UiKit.Rich(Loc.Get("trad_" + tier + "_" + choice), UiKit.Accent) + "\n" + Loc.Get("tradd_" + tier + "_" + choice);
            int chosen = g.S.Traditions[tier];
            if (chosen == choice) return head + "\n" + UiKit.Rich(Loc.Get("tip_trad_chosen"), UiKit.Good);
            if (chosen >= 0) return head + "\n" + UiKit.Rich(Loc.Get("tip_trad_other"), UiKit.TextDim);
            return head + "\n" + UiKit.Rich(Loc.Get("tip_trad_permanent"), UiKit.BadText);
        }
    }
}
