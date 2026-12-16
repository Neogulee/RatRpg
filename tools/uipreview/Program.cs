using System;
using System.IO;
using System.Linq;
using System.Reflection;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

/// <summary>Scripted UI session: boots the game, plays, clicks through every tab, and saves draw lists.</summary>
public static class PreviewProgram
{
    private static string _out;
    private static int _shots;

    public static int Main(string[] args)
    {
        _out = args.Length > 0 ? args[0] : "preview_out";
        Directory.CreateDirectory(_out);
        if (Directory.Exists(FakeRuntime.DataPath)) Directory.Delete(FakeRuntime.DataPath, true);
        Directory.CreateDirectory(FakeRuntime.DataPath);
        Screen.width = 1600; Screen.height = 300;

        // reproducible runs: PREVIEW_SEED=<n> replays a CI failure exactly
        var env = Environment.GetEnvironmentVariable("PREVIEW_SEED");
        ulong seed = string.IsNullOrEmpty(env) ? (ulong)DateTime.UtcNow.Ticks : ulong.Parse(env);
        Console.WriteLine("[preview] seed " + seed + " (set PREVIEW_SEED to replay)");
        var fresh = new GameState { RngState = seed };
        File.WriteAllText(Path.Combine(FakeRuntime.DataPath, "save.json"), SaveCodec.Serialize(fresh));

        // what Unity does at startup
        typeof(Bootstrap).GetMethod("Init", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        FakeRuntime.Run(3);
        Shot("01_first_seconds");

        // self-test of the blocked-button checker: cover a tab button and expect a report
        var tab = FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Tab2");
        var cover = UiKit.Image("TestCover", tab.transform.parent, new Color(0, 0, 0, 0), true);
        UiKit.Place(cover.rectTransform, 0, 0, 1, 1);
        FakeRuntime.Run(0.1f);
        if (!FakeRuntime.BlockedButtons().Any(s => s.Contains("Tab2"))) throw new Exception("blocked-button checker failed its self-test");
        UnityEngine.Object.Destroy(cover.gameObject);
        FakeRuntime.Run(0.1f);

        var runner = UnityEngine.Object.FindAnyObjectByType<GameRunner>();
        var g = runner.Game;
        // play ~25 minutes quickly (the UI keeps running every few seconds of game time)
        for (int minute = 0; minute < 25; minute++)
        {
            for (int i = 0; i < 1200; i++) { g.Tick(0.05); }
            g.Events.Clear();
            AutoPlayer.SpendGold(g);
            FakeRuntime.Run(0.5f);
        }
        // dress up: unlock some hats and click portraits to cycle them
        for (int i = 0; i < 26; i++) if (!g.S.Achievements.Contains("x" + i)) g.S.Achievements.Add("x" + i);
        var portraits = FakeRuntime.All<UnityEngine.UI.Button>().Where(b => b.gameObject.name == "Portrait").ToList();
        for (int p = 0; p < portraits.Count; p++) for (int k = 0; k <= p * 2 + 1; k++) portraits[p].onClick.Invoke();
        FakeRuntime.Run(2);
        Shot("02_party_after_25min");
        // hover help on the party buttons: next level, the distance to the awakening, what "max" buys
        {
            var digger = (HeroClass)0;
            if (!FakeRuntime.Hover(Prefix("levelup"))) throw new Exception("no level-up button to hover");
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.HeroName(digger) + "  " + Loc.F("level", g.S.HeroLevels[0]) + " → ", "level-up tooltip header");
            Shot("02e_tooltip_levelup");
            FakeRuntime.Unhover();
            if (RatRpg.Unity.Tips.Affordable(g, digger, 10000) > 1)
            {
                if (!FakeRuntime.Hover(Loc.Get("buy_max"))) throw new Exception("no max button to hover");
                FakeRuntime.Run(0.3f);
                ExpectText(" → " + Loc.F("level", g.S.HeroLevels[0] + RatRpg.Unity.Tips.Affordable(g, digger, 10000)), "max tooltip target level");
                FakeRuntime.Unhover();
            }
            var unhired = Enumerable.Range(0, HeroDef.Count).Select(i => (HeroClass)i).FirstOrDefault(h => g.S.HeroLevels[(int)h] == 0 && g.IsHeroUnlocked(h));
            if (g.S.HeroLevels[(int)unhired] == 0 && FakeRuntime.Hover(Prefix("hire")))
            {
                FakeRuntime.Run(0.3f);
                ExpectText(Prefix("tip_cost"), "hire tooltip cost line");
                Shot("02f_tooltip_hire");
                FakeRuntime.Unhover();
            }
            FakeRuntime.Run(0.3f);
        }
        // the Rally skill unlocks at zone 5: click it like a player would
        if (!g.SkillReady(0)) throw new Exception("Rally should be ready by zone " + g.S.Zone);
        FakeRuntime.Click(Loc.Get("skill_0") + "!");
        FakeRuntime.Run(1f);
        if (g.S.SkillActive[0] <= 0) throw new Exception("Rally click did nothing");
        Shot("02b_skill_rally");

        string[] tabs = { "tab_gear", "tab_village", "tab_migrate", "tab_records", "tab_settings" };
        for (int i = 0; i < tabs.Length; i++)
        {
            FakeRuntime.Click(Loc.Get(tabs[i]));
            FakeRuntime.Run(0.5f);
            Shot("0" + (3 + i) + "_" + tabs[i]);
        }

        // personal records: empty ones read "—", filled ones in both languages (English is the longer line)
        {
            FakeRuntime.Click(Loc.Get("tab_records"));
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.Get("rec_title"), "personal records title");
            ExpectText(Loc.Get("rec_fastest") + ": ", "fastest migration line");
            var s0 = g.S;
            runner.enabled = false; // fake records must not reach the simulation (achievements, laps)
            bool endingWas = s0.EndingReached; double endT = s0.EndingPlayTime, fast = s0.FastestMigration, gain = s0.BestMigrationGain, fastEnd = s0.FastestEnding; int best = s0.BestStageEver, restarts = s0.Restarts;
            s0.EndingReached = true; s0.EndingPlayTime = s0.FastestEnding = 8 * 3600 + 12 * 60; s0.Restarts = 2; s0.FastestMigration = 21 * 60 + 3; s0.BestMigrationGain = 3.2;
            s0.BestStageEver = (4 * Balance.FinalZone + 5) * Balance.StagesPerZone; // deep into the last lap: the longest lap name
            FakeRuntime.Click(Loc.Get("tab_records"));
            FakeRuntime.Run(0.5f);
            ExpectText(Loc.Get("rec_ending") + ": " + NumberFormat.Duration(s0.FastestEnding), "fastest ending");
            ExpectText(Loc.F("rec_restarts", 2), "restart count");
            ExpectText("x" + NumberFormat.Short(3.2), "best migration gain");
            ExpectText(Loc.Get("rec_lap") + ": " + Loc.Get("rec_lap_4"), "best lap name");
            Shot("06b_records_personal");
            // bestiary lore on hover (known species only)
            {
                if (!FakeRuntime.HoverNamed("E")) throw new Exception("no known species to hover in the bestiary");
                FakeRuntime.Run(0.3f);
                var known = BiomeDef.AllEnemies().First(d => s0.Bestiary.ContainsKey(d.Key));
                ExpectText(Loc.Get("enemylore_" + known.Key).Substring(0, 12), "bestiary lore tooltip");
                Shot("06e_bestiary_lore");
                FakeRuntime.Unhover();
                FakeRuntime.Run(0.2f);
            }
            FakeRuntime.Click(Loc.Get("tab_settings"));
            FakeRuntime.Run(0.3f);
            FakeRuntime.Click(Loc.Get("set_language"));
            FakeRuntime.Run(0.3f);
            FakeRuntime.Click(Loc.Get("tab_records"));
            FakeRuntime.Run(0.5f);
            ExpectText(Loc.Get("rec_lap") + ": " + Loc.Get("rec_lap_4"), "best lap name (en)");
            Shot("06c_records_personal_en");
            Screen.width = 1000; Screen.height = 280; // the compact window: two columns must still fit
            FakeRuntime.Run(0.5f);
            Shot("06d_records_personal_compact_en");
            Screen.width = 1600; Screen.height = 300;
            FakeRuntime.Click(Loc.Get("tab_settings"));
            FakeRuntime.Run(0.3f);
            FakeRuntime.Click(Loc.Get("set_language"));
            FakeRuntime.Run(0.3f);
            if (Loc.Lang != "ko") throw new Exception("language toggle did not return to Korean (records)");
            s0.EndingReached = endingWas; s0.EndingPlayTime = endT; s0.FastestMigration = fast; s0.BestMigrationGain = gain; s0.BestStageEver = best; s0.FastestEnding = fastEnd; s0.Restarts = restarts;
            runner.enabled = true;
        }

        // gear tab with the longest possible item description selected (legendary charm)
        var legend = ItemGen.Generate(g.Rng, g.S.NextItemId++, 12, 0, false, Rarity.Legendary);
        legend.Slot = ItemSlot.Charm;
        g.S.Inventory.Insert(0, legend);
        FakeRuntime.Click(Loc.Get("tab_gear"));
        FakeRuntime.Run(0.3f);
        var stashItem = FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.name == "Item");
        if (stashItem != null) { stashItem.onClick.Invoke(); FakeRuntime.Run(0.3f); Shot("08_gear_selected"); }
        {
            // hover an equipped slot: its full description
            var worn = FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.name == "Slot" && b.gameObject.Components.OfType<RatRpg.Unity.TooltipSource>().Any());
            if (worn != null)
            {
                worn.gameObject.Components.OfType<RatRpg.Unity.TooltipSource>().First().OnPointerEnter(null);
                FakeRuntime.Run(0.3f);
                ExpectText("  (" + Prefix("item_zone"), "equipped slot tooltip");
                Shot("08d_tooltip_slot");
                FakeRuntime.Unhover();
                FakeRuntime.Run(0.2f);
            }
        }

        // gear comparison: a stash weapon vs what the best-fit hero wears, stat by stat
        {
            var w = ItemGen.Generate(g.Rng, g.S.NextItemId++, 12, 0, false, Rarity.Rare);
            w.Slot = ItemSlot.Weapon; w.MainPct = 30; w.Legendary = LegendaryEffect.None;
            w.Affixes.Clear(); w.Affixes.Add(new Affix(AffixType.CritChance, 4)); w.Affixes.Add(new Affix(AffixType.GoldPct, 10));
            var old = w.Clone(); old.MainPct = 18; old.Affixes.Clear(); old.Affixes.Add(new Affix(AffixType.CritChance, 6));
            // helper: forge-scaled main folds into damage; crit is not forged
            var d = GearTab.Stats(w, 2.0); var o = GearTab.Stats(old, 2.0);
            if (d[(int)AffixType.DmgPct] - o[(int)AffixType.DmgPct] != 24 || d[(int)AffixType.CritChance] - o[(int)AffixType.CritChance] != -2 || d[(int)AffixType.GoldPct] != 20)
                throw new Exception("GearTab.Stats deltas wrong");
            runner.enabled = false; // keep auto-equip away from the test items
            // every hired hero holds the reference weapon, so whoever is "best fit" compares against it
            var was = new Item[HeroDef.Count];
            for (int i = 0; i < HeroDef.Count; i++)
                if (g.S.IsHired((HeroClass)i)) { was[i] = g.S.GetEquipped((HeroClass)i, ItemSlot.Weapon); g.S.SetEquipped((HeroClass)i, ItemSlot.Weapon, old.Clone()); }
            if (GearTab.BestFor(g, w) < 0) throw new Exception("no hero to compare with");
            g.S.Inventory.Insert(0, w);
            FakeRuntime.Click(Loc.Get("tab_party"));
            FakeRuntime.Run(0.2f);
            FakeRuntime.Click(Loc.Get("tab_gear"));
            FakeRuntime.Run(0.3f);
            FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Item").onClick.Invoke();
            FakeRuntime.Run(0.3f);
            string line = GearTab.CompareLine(g, w);
            if (!line.Contains("▲") || !line.Contains("▼")) throw new Exception("compare line should show both a gain and a loss: " + line);
            ExpectText(Loc.Get("cmp_stat_3") + " ▼", "crit loss in comparison");
            ExpectText(Loc.Get("cmp_stat_2") + " ▲", "gold gain in comparison");
            Shot("08b_gear_compare");
            Screen.width = 1000; Screen.height = 280;
            FakeRuntime.Run(0.3f);
            Shot("08c_gear_compare_compact");
            Screen.width = 1600; Screen.height = 300;
            for (int i = 0; i < HeroDef.Count; i++)
                if (g.S.IsHired((HeroClass)i)) g.S.SetEquipped((HeroClass)i, ItemSlot.Weapon, was[i]);
            g.S.Inventory.Remove(w);
            runner.enabled = true;
            FakeRuntime.Run(0.3f);
        }

        // migrate, then show the confirmation popup
        while (!g.CanPrestige()) { for (int i = 0; i < 1200; i++) g.Tick(0.05); g.Events.Clear(); AutoPlayer.SpendGold(g); if (g.S.PlayTime > 4 * 3600) break; }
        FakeRuntime.Click(Loc.Get("tab_migrate"));
        FakeRuntime.Run(0.5f);
        // the advice line follows the same rule as auto-migrate: check both "still moving" and "past the peak"
        if (g.PendingAcorns() >= g.S.Acorns + 1)
        {
            g.AcornRatePeak = 0;
            FakeRuntime.Run(0.3f);
            if (g.SecondsSinceProgress < AutoPlayer.PrestigeStallSeconds)
                ExpectOnScreen(Loc.Get("migrate_advice_ok"), "advice while still progressing");
            g.AcornRatePeak = g.AcornRate * 10; // efficiency has clearly fallen off
            FakeRuntime.Run(0.3f);
            ExpectOnScreen(Loc.Get("migrate_advice_good"), "advice past the peak");
            Shot("05b_migrate_advice");
        }
        FakeRuntime.Click(Loc.F("migrate_btn", NumberFormat.Short(g.PendingAcorns())).Split('(')[0].Trim());
        FakeRuntime.Run(0.3f);
        Shot("09_migrate_popup");
        FakeRuntime.Click(Loc.Get("ok"));
        FakeRuntime.Run(2);
        Shot("10_after_migration");

        // hover help: talent (net effect after the held-acorn bonus), building (before → after), tradition (permanent)
        {
            FakeRuntime.Click(Loc.Get("tab_migrate"));
            FakeRuntime.Run(0.3f);
            if (!FakeRuntime.Hover(Prefix("talent_buy"))) throw new Exception("no talent button to hover");
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.Get("talent_0") + "  " + Loc.F("level", g.S.Talents[0]) + " → ", "talent tooltip header");
            string netProbe = Loc.F("tip_talent_net", "\u0001", "\u0002", "").Split('\u0001')[1].Split('\u0002')[0]; // " × acorn bonus "
            ExpectText(netProbe, "talent net-effect line");
            Shot("22_tooltip_talent");
            FakeRuntime.Unhover();
            FakeRuntime.Run(0.3f);
            ExpectNoText(netProbe, "talent tooltip after pointer left");
            ExpectNoText(Loc.Get("talent_0") + "  " + Loc.F("level", g.S.Talents[0]) + " → ", "talent tooltip header after pointer left");

            // tradition tier 0 needs two migrations: pretend, with the fight frozen
            runner.enabled = false;
            int prest = g.S.Prestiges;
            g.S.Prestiges = Math.Max(prest, Balance.TraditionUnlockPrestiges[0]);
            FakeRuntime.Run(0.3f);
            if (!FakeRuntime.Hover(Loc.Get("trad_0_0"))) throw new Exception("no tradition button to hover");
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.Get("tip_trad_permanent"), "tradition permanence warning");
            Shot("22b_tooltip_tradition");
            // switching tabs under the pointer destroys the button: the tip must go with it
            FakeRuntime.Click(Loc.Get("tab_village"));
            FakeRuntime.Run(0.3f);
            ExpectNoText(Loc.Get("tip_trad_permanent"), "tradition tooltip after its tab closed");
            g.S.Prestiges = prest;
            runner.enabled = true;

            if (!FakeRuntime.Hover(Prefix("upgrade_cost"))) throw new Exception("no building button to hover");
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.Get("bld_0") + "  " + Loc.F("level", g.S.Buildings[0]) + " → ", "building tooltip header");
            ExpectText("  →  ", "building before/after line");
            Shot("22c_tooltip_building");
            Screen.width = 1000; Screen.height = 280;
            FakeRuntime.Run(0.3f);
            Shot("22d_tooltip_building_compact");
            Screen.width = 1600; Screen.height = 300;
            FakeRuntime.Unhover();
            FakeRuntime.Run(0.3f);
        }

        // English + large window
        FakeRuntime.Click(Loc.Get("tab_settings"));
        FakeRuntime.Run(0.3f);
        FakeRuntime.Click(Loc.Get("set_help"));
        FakeRuntime.Run(0.2f);
        Shot("07b_help_1");
        for (int pg = 0; pg < 3; pg++) { FakeRuntime.Click(Loc.Get("help_next")); FakeRuntime.Run(0.1f); }
        Shot("07c_help_4");
        FakeRuntime.Click(Loc.Get("help_next")); FakeRuntime.Run(0.1f);
        Shot("07c_help_5");
        FakeRuntime.Click(Loc.Get("ok"));
        FakeRuntime.Run(0.2f);
        FakeRuntime.Click(Loc.Get("set_language"));
        FakeRuntime.Run(0.5f);
        FakeRuntime.Click("Party");
        FakeRuntime.Run(0.5f);
        Shot("11_english_party");
        Screen.width = 1280; Screen.height = 640;
        FakeRuntime.Run(1);
        Shot("12_large_window");
        Screen.width = 1000; Screen.height = 280;
        FakeRuntime.Run(1);
        Shot("13_compact_window");
        Screen.width = 1600; Screen.height = 300;
        FakeRuntime.Click("Settings");
        FakeRuntime.Run(0.3f);
        FakeRuntime.Click("Text & UI size");
        FakeRuntime.Click("Text & UI size");
        FakeRuntime.Click("Party");
        FakeRuntime.Run(0.5f);
        Shot("13b_ui_scale_130");
        FakeRuntime.Click("Settings");
        FakeRuntime.Run(0.3f);
        FakeRuntime.Click("Text & UI size");
        FakeRuntime.Click(Loc.Get("set_language")); // back to Korean: later screens get checked in both languages overall
        FakeRuntime.Run(0.3f);
        if (Loc.Lang != "ko") throw new Exception("language toggle did not return to Korean");
        FakeRuntime.Click(Loc.Get("tab_party"));
        FakeRuntime.Run(0.3f);

        // enemy attack frame: a hit on a hero flashes the attacker's _atk sprite and leans it toward the party
        {
            runner.enabled = false;
            var enemy = g.Enemies.FirstOrDefault(u => u.Alive);
            if (enemy != null)
            {
                var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
                var dict = (System.Collections.IDictionary)typeof(RatRpg.Unity.BattleView).GetField("_enemies", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(battle);
                var view = dict[enemy.SpawnId];
                var img = (UnityEngine.UI.Image)view.GetType().GetField("Sprite").GetValue(view);
                var atk = SpriteFactory.Get("enemy_" + enemy.SpriteKey + "_atk");
                if (atk == null) throw new Exception("missing attack frame for " + enemy.SpriteKey);
                float x0 = (float)view.GetType().GetField("X").GetValue(view); // resting x (it may already be mid-attack)
                var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
                typeof(RatRpg.Unity.UiRoot).GetMethod("HandleEvent", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(ui, new object[] { new GameEvent { Type = GameEventType.HeroHurt, A = 0, V = 1, S = enemy.SpawnId.ToString() } });
                FakeRuntime.Run(0.07f);
                if (img.sprite != atk) throw new Exception("enemy did not show its attack frame");
                float x1 = ((RectTransform)img.rectTransform.parent).anchoredPosition.x;
                if (!(x1 < x0)) throw new Exception("enemy did not lean toward the party (" + x0 + " -> " + x1 + ")");
                Shot("18d_enemy_attack_frame");
                FakeRuntime.Run(0.3f);
                if (img.sprite == atk) throw new Exception("enemy attack frame did not end");
                if (((RectTransform)img.rectTransform.parent).anchoredPosition.x != x0) throw new Exception("enemy did not return to its spot");
            }
            else Console.WriteLine("[preview] no live enemy for the attack-frame check");
            runner.enabled = true;
        }

        // hero expression portraits on the party tab: happy after a boss kill, hurt when low (hurt wins)
        {
            runner.enabled = false;
            FakeRuntime.Click(Loc.Get("tab_party"));
            FakeRuntime.Run(0.3f);
            var hero0 = g.Heroes[0];
            double hp = hero0.Hp;
            hero0.Hp = hero0.MaxHp;
            var face0 = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "Portrait");
            var key0 = HeroDef.Get((HeroClass)0).Key;
            var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            typeof(RatRpg.Unity.UiRoot).GetMethod("HandleEvent", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(ui, new object[] { new GameEvent { Type = GameEventType.BossKilled, A = g.S.Stage, V = 0, S = "beetle" } });
            FakeRuntime.Run(0.3f);
            if (face0.sprite != SpriteFactory.Get("hero_" + key0 + "_happy")) throw new Exception("happy portrait not shown after a boss kill");
            Shot("02c_party_happy");
            hero0.Hp = hero0.MaxHp * 0.2;
            FakeRuntime.Run(0.3f);
            if (face0.sprite != SpriteFactory.Get("hero_" + key0 + "_hurt")) throw new Exception("hurt portrait not shown at 20% hp");
            Shot("02d_party_hurt");
            hero0.Hp = hp > 0 ? hp : hero0.MaxHp;
            FakeRuntime.Run(2f);
            if (hero0.HpFrac >= 0.3 && face0.sprite != SpriteFactory.Get("hero_" + key0)) throw new Exception("portrait did not return to normal");
            runner.enabled = true;
        }

        // final lap: entering a biome names the trick it echoes (shown once, in place of the first-lap biome tip)
        {
            int zone = Enumerable.Range(1, 300).First(z => BiomeDef.LapEchoTrait(z) != EnemyTrait.None && Loc.Has("lap_echo_" + (int)BiomeDef.LapEchoTrait(z)));
            var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            FakeRuntime.Run(4f);
            typeof(RatRpg.Unity.UiRoot).GetMethod("HandleEvent", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(ui, new object[] { new GameEvent { Type = GameEventType.BiomeEntered, A = zone, V = 1, S = BiomeDef.ForZone(zone).Key } });
            FakeRuntime.Run(1f);
            string echo = Loc.F("lap_echo_" + (int)BiomeDef.LapEchoTrait(zone), Loc.Get("biome_" + BiomeDef.ForZone(zone).Key));
            ExpectText(echo, "final-lap echo toast");
            if (Loc.Has("biome_tip_" + BiomeDef.ForZone(zone).Key)) ExpectNoText(Loc.Get("biome_tip_" + BiomeDef.ForZone(zone).Key), "first-lap biome tip on the final lap");
            Shot("20e_lap_echo_toast");
        }

        // achievement toast with a title (C): the longest one must fit the toast strip, in both languages
        foreach (var lang in new[] { "ko", "en" })
        {
            Loc.Lang = lang;
            var longest = AchievementDef.All.OrderByDescending(a => Loc.AchievementFull(a).Length).First();
            var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            FakeRuntime.Run(4f);
            typeof(RatRpg.Unity.UiRoot).GetMethod("HandleEvent", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(ui, new object[] { new GameEvent { Type = GameEventType.Achievement, S = longest.Id } });
            FakeRuntime.Run(1f);
            ExpectText(Loc.AchievementFull(longest), "achievement toast with title (" + lang + ")");
            Shot("20f_achievement_title_" + lang);
            if (lang == "en")
            {
                Screen.width = 1000; Screen.height = 280; // narrowest toast strip
                FakeRuntime.Run(0.3f);
                Shot("20g_achievement_title_compact_en");
                Screen.width = 1600; Screen.height = 300;
            }
        }
        Loc.Lang = g.S.Language;

        // cheese cart: appears, gets clicked, gives a reward toast
        g.CartTimer = Balance.CartIntervalMax; // keep the natural spawn away, or a new cart can pop up right after the click
        g.CartVisibleTimer = Balance.CartVisibleTime * 0.6;
        FakeRuntime.Run(0.5f);
        Shot("19_cart_visible");
        var cartBtn = FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.name == "Cart");
        if (cartBtn == null) throw new Exception("cart button not shown");
        cartBtn.onClick.Invoke();
        FakeRuntime.Run(1f);
        if (g.CartVisible) throw new Exception("cart still visible after click");
        Shot("20_cart_clicked");
        // stuck at a wall: the failure toast carries a concrete hint (two lines must fit)
        {
            int streak = g.S.FailStreak;
            FakeRuntime.Run(46f); // past the failure-toast throttle
            g.S.FailStreak = 5;   // (after running: progress resets the streak)
            var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            typeof(RatRpg.Unity.UiRoot).GetMethod("HandleEvent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(ui, new object[] { new GameEvent { Type = GameEventType.BossFailed } });
            FakeRuntime.Run(1.5f); // toasts come out of a queue one by one
            ExpectOnScreen(Loc.Get("boss_failed"), "failure toast");
            ExpectOnScreen(Loc.Get("hint_wait").Substring(0, 3), "wall hint toast");
            Shot("20b_wall_hint");
            g.S.FailStreak = streak;
        }
        // version line at the bottom of Settings (E): scroll there and read it
        {
            FakeRuntime.Click(Loc.Get("tab_settings"));
            FakeRuntime.Run(0.3f);
            var sr = FakeRuntime.All<UnityEngine.UI.ScrollRect>().First();
            var c0 = sr.content.anchoredPosition;
            float over = sr.content.WorldRect.height - sr.viewport.WorldRect.height; // scroll to the bottom
            sr.content.anchoredPosition = new Vector2(c0.x, c0.y + Math.Max(0, over));
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.F("set_version", Application.version), "version line");
            Shot("07d_settings_version");
            sr.content.anchoredPosition = c0;
            FakeRuntime.Click(Loc.Get("tab_party"));
            FakeRuntime.Run(0.3f);
        }
        // save recovered from a backup (E): popup text in both languages
        foreach (var lang in new[] { "ko", "en" })
        {
            Loc.Lang = lang;
            var ui0 = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            ui0.ShowPopup(Loc.Get("save_recovered_title"), Loc.F("save_recovered_body", NumberFormat.Duration(26 * 3600 + 15 * 60)), Loc.Get("ok"), null, null, null);
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.Get("save_recovered_title"), "save recovered popup (" + lang + ")");
            Shot("21d_save_recovered_" + lang);
            FakeRuntime.Click(Loc.Get("ok"));
            FakeRuntime.Run(0.2f);
        }
        Loc.Lang = g.S.Language;
        // "notifications: important only": routine toasts vanish, wall hints and discoveries stay
        {
            FakeRuntime.Click(Loc.Get("tab_settings"));
            FakeRuntime.Run(0.3f);
            FakeRuntime.Click(Loc.Get("set_toasts_all"));
            FakeRuntime.Run(0.3f);
            if (!RatRpg.Unity.UiRoot.QuietToasts) throw new Exception("quiet toggle did not switch on");
            ExpectOnScreen(Loc.Get("set_toasts_quiet"), "quiet toggle label");
            Shot("13c_settings_quiet_toasts");
            FakeRuntime.Click(Loc.Get("tab_party"));
            FakeRuntime.Run(46f); // old toasts fade, failure throttle passes
            int streak = g.S.FailStreak;
            g.S.FailStreak = 5;
            var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            var handle = typeof(RatRpg.Unity.UiRoot).GetMethod("HandleEvent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            // one round at a time: only 3 toasts fit, so a 4th would push the evidence out
            handle.Invoke(ui, new object[] { new GameEvent { Type = GameEventType.BossFailed } });
            FakeRuntime.Run(1.5f);
            ExpectOnScreen(Loc.Get("hint_wait").Substring(0, 3), "wall hint in quiet mode");
            ExpectNotOnScreen(Loc.Get("boss_failed"), "failure toast in quiet mode");
            handle.Invoke(ui, new object[] { new GameEvent { Type = GameEventType.HeroMilestone, A = 0, V = 50 } });
            handle.Invoke(ui, new object[] { new GameEvent { Type = GameEventType.NewSpecies, S = "beetle" } });
            FakeRuntime.Run(1.5f);
            ExpectOnScreen(Loc.F("new_species", Loc.EnemyName("beetle")), "discovery in quiet mode");
            ExpectNotOnScreen(Loc.F("milestone", Loc.HeroName((HeroClass)0), 50), "milestone toast in quiet mode");
            Shot("20c_quiet_toasts");
            g.S.FailStreak = streak;
            RatRpg.Unity.UiRoot.QuietToasts = false;
            FakeRuntime.Run(4f);
        }

        // "so close!" bundling: three better tries in a row show one toast now and only the best one after the window
        {
            var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            var handle = typeof(RatRpg.Unity.UiRoot).GetMethod("HandleEvent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            runner.enabled = false; // freeze the fight: a real new best or a cleared wall would change the outcome
            FakeRuntime.Run(RatRpg.Unity.UiRoot.CloserWindow + 1); // clear any earlier window
            handle.Invoke(ui, new object[] { new GameEvent { Type = GameEventType.WallCloser, V = 0.42 } });
            handle.Invoke(ui, new object[] { new GameEvent { Type = GameEventType.WallCloser, V = 0.31 } });
            handle.Invoke(ui, new object[] { new GameEvent { Type = GameEventType.WallCloser, V = 0.17 } });
            FakeRuntime.Run(1.5f);
            ExpectText(CloserTail(0.42), "first so-close toast");
            ExpectNoText(CloserTail(0.31), "held so-close (31%)");
            ExpectNoText(CloserTail(0.17), "held so-close (17%) before the window ends");
            FakeRuntime.Run(RatRpg.Unity.UiRoot.CloserWindow - 1);
            ExpectText(CloserTail(0.17), "best so-close after the window");
            ExpectNoText(CloserTail(0.31), "worse so-close never shown");
            Shot("20d_wall_closer_bundled");
            // a wall that falls drops the held toast
            handle.Invoke(ui, new object[] { new GameEvent { Type = GameEventType.WallCloser, V = 0.09 } });
            handle.Invoke(ui, new object[] { new GameEvent { Type = GameEventType.NewMaxStage } });
            FakeRuntime.Run(RatRpg.Unity.UiRoot.CloserWindow + 1);
            ExpectNoText(CloserTail(0.09), "stale so-close after the wall fell");
            runner.enabled = true;
        }

        // coming back after 3 hours away
        runner.RunOffline(3 * 3600);
        FakeRuntime.Run(0.5f);
        Shot("21_offline_popup");
        // every optional line at once (migrations, new zones, finds, cap), in both languages: must fit the popup
        {
            var rep = new OfflineReport { Requested = 30 * 3600, Seconds = 12 * 3600, CapSeconds = 12 * 3600, Gold = 4.2e12, Ore = 1234, Kills = 98765,
                Acorns = 340, Relics = 3, Migrations = 2, MigrationGain = 4.1, LevelsGained = 1520, Legendaries = 2, ZoneBefore = 40, ZoneAfter = 12, BestZoneBefore = 41, BestZoneAfter = 48 };
            string body = RatRpg.Unity.UiRoot.OfflineSummary(g, rep);
            if (body.Split('\n').Length > 6) throw new Exception("offline summary longer than six lines");
            ExpectInString(body, Loc.F("offline_newzones", 7), "new zones line");
            ExpectInString(body, Loc.F("offline_migrated", 2, NumberFormat.Short(4.1), NumberFormat.Short(340), 12), "migration line");
            FakeRuntime.Click(Loc.Get("ok"));
            FakeRuntime.Run(0.3f);
            var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            ui.ShowPopup(Loc.Get("offline_title"), body, Loc.Get("ok"), null, null, null);
            FakeRuntime.Run(0.3f);
            Shot("21b_offline_full");
            FakeRuntime.Click(Loc.Get("ok"));
            runner.SetLanguage("en");
            FakeRuntime.Run(0.3f);
            ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            ui.ShowPopup(Loc.Get("offline_title"), RatRpg.Unity.UiRoot.OfflineSummary(g, rep), Loc.Get("ok"), null, null, null);
            FakeRuntime.Run(0.3f);
            Shot("21c_offline_full_en");
            FakeRuntime.Click(Loc.Get("ok"));
            runner.SetLanguage("ko");
            FakeRuntime.Run(0.3f);
        }

        // visit every biome (and a named boss) to check decor, trait icons, shields, crowns
        Screen.width = 1600; Screen.height = 300;
        FakeRuntime.Click(Loc.Get("tab_party"));
        int zpb = BiomeDef.ZonesPerBiome;
        var visits = new[] { (zpb + 3, "14_mushroom"), (2 * zpb + 3, "15_sewer"), (3 * zpb + 3, "16_catcastle"), (4 * zpb + 3, "17_owltower"), (5 * zpb, "18_final_boss") };
        foreach (var (zone, shot) in visits)
        {
            var st = g.S;
            st.Stage = zone * Balance.StagesPerZone - (shot.Contains("boss") ? 0 : 5);
            st.MaxStage = st.BestStageEver = Math.Max(st.BestStageEver, st.Stage);
            for (int i = 0; i < HeroDef.Count; i++) st.HeroLevels[i] = (shot.Contains("boss") ? 60 : 40) * zone;
            g.RefreshHeroStats(true);
            g.ResetCombat();
            FakeRuntime.Run(shot.Contains("boss") ? 6 : 1.5f);
            Shot(shot);
        }
        // the named boss rearing up for its slam (telegraph must be visible)
        FakeRuntime.Click(Loc.Get("ok")); // the ending popup from the shot above
        g.S.Stage = 5 * zpb * Balance.StagesPerZone;
        for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 25 * 5 * zpb; // weak enough that the boss stands
        g.RefreshHeroStats(true);
        g.ResetCombat();
        for (int i = 0; i < 10 && g.Enemies.Count == 0; i++) g.Tick(0.05);
        foreach (var u in g.Enemies) if (u.Named) u.SlamTimer = 0.01;
        bool caught = false;
        for (int i = 0; i < 40 && !caught; i++)
        {
            foreach (var u in g.Enemies) if (u.Named) u.Hp = u.MaxHp * 0.8; // keep it standing for the shot
            FakeRuntime.Run(0.1f);
            foreach (var u in g.Enemies) if (u.Named && u.SlamWindupFrac > 0.7) caught = true;
        }
        if (!caught) throw new Exception("named boss never wound up a slam: " + string.Join(", ", g.Enemies.Select(u => u.Key + (u.Named ? "*" : ""))));
        Shot("18b_boss_slam_windup");
        FakeRuntime.Run(1f);
        // keyboard shortcut: "2" fires Sniff when it is ready
        g.S.SkillCooldown[1] = 0; g.S.SkillActive[1] = 0;
        UnityEngine.InputSystem.Keyboard.Pressed.Add("digit2");
        FakeRuntime.Run(0.05f);
        UnityEngine.InputSystem.Keyboard.Pressed.Clear();
        if (g.S.SkillActive[1] <= 0) throw new Exception("key 2 did not fire Sniff");
        // a late lap after the ending, in English (longest zone title)
        var langBefore = g.S.Language;
        g.S.Language = "en"; Loc.Lang = "en";
        g.S.Stage = g.S.MaxStage = 245 * Balance.StagesPerZone + 9;
        g.ResetCombat();
        FakeRuntime.Run(2f);
        Shot("18c_late_lap_en");
        {
            // lap-colored enemies (C): the "@lap<n>" sprite, without the old whole-sprite tint on top
            int lapNow = BiomeDef.Lap(g.S.Zone);
            var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
            var dict = (System.Collections.IDictionary)typeof(RatRpg.Unity.BattleView).GetField("_enemies", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(battle);
            if (lapNow < 1) throw new Exception("late-lap scene is not on a post-ending lap");
            runner.enabled = false;
            // step the fight by hand until a wave is up (the scene above may have ended in a wipe), then freeze
            for (int t = 0; t < 2400 && !g.Enemies.Any(u => u.Alive && !u.Enraged); t++) { g.Tick(0.05); g.Events.Clear(); }
            FakeRuntime.Run(0.5f);
            var live = g.Enemies.FirstOrDefault(u => u.Alive && dict.Contains(u.SpawnId) && !u.Enraged && u.SlamWindupFrac <= 0);
            if (live == null) throw new Exception("no enemy on screen for the lap-color check");
            {
                var view = dict[live.SpawnId];
                var img = (UnityEngine.UI.Image)view.GetType().GetField("Sprite").GetValue(view);
                var want = SpriteFactory.Get("enemy_" + live.SpriteKey + "@lap" + lapNow);
                var atk = SpriteFactory.Get("enemy_" + live.SpriteKey + "_atk@lap" + lapNow);
                if (img.sprite != want && img.sprite != atk) throw new Exception("enemy on lap " + lapNow + " is not using its lap-colored sprite");
                if (img.color.r < 0.99f && img.color.g < 0.99f) throw new Exception("lap-colored enemy is still tinted");
            }
            Shot("18e_lap_colors_en");
            runner.enabled = true;
        }
        g.S.Language = langBefore; Loc.Lang = langBefore;
        // a named boss introduces itself in its own bubble (content stream) [cross:C]
        g.S.Stage = 2 * zpb * Balance.StagesPerZone;
        for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 25 * 2 * zpb; // weak enough that the boss stands
        g.RefreshHeroStats(true);
        g.ResetCombat();
        for (int i = 0; i < 8; i++) { g.Tick(0.05); foreach (var u in g.Enemies) if (u.Named) u.Hp = u.MaxHp = 1e30; FakeRuntime.Run(0.1f); }
        var named = g.Enemies.First(u => u.Named);
        if (!Loc.Get("bossline_" + named.SpriteKey).Split('|').Any(l => FakeRuntime.DrawList().Contains(l))) throw new Exception("boss greeting not shown: " + named.Key);
        Shot("18d_boss_greeting");

        // offline popup on next launch
        // soak: 20 minutes of real-time frames; live UI objects must stay bounded
        FakeRuntime.Click(Loc.Get("tab_party"));
        var counts = new System.Collections.Generic.List<int>();
        for (int minute = 0; minute < 20; minute++)
        {
            FakeRuntime.Run(60, 20);
            counts.Add(UnityEngine.Object.AllObjects.Count);
        }
        Console.WriteLine("[preview] live objects per minute: " + string.Join(",", counts));
        int early = counts.Take(5).Max(), late = counts.Skip(15).Max();
        if (late > early * 1.3 + 50) throw new Exception($"UI object leak: {early} -> {late}");

        // [audio] boss music layer: fades in on a boss stage, out again after
        {
            int bossStage = (g.S.Stage / Balance.StagesPerZone + 1) * Balance.StagesPerZone;
            float inBoss = 0f;
            for (int k = 0; k < 40; k++)   // hold the party on a boss stage
            {
                if (g.S.Stage != bossStage) { g.S.Stage = bossStage; g.ResetCombat(); }
                foreach (var h in g.Heroes) h.Hp = h.MaxHp;   // a wiped party would retreat at once
                foreach (var u in g.Enemies) if (u.IsBoss) { u.Hp = u.MaxHp = 1e300; u.Atk = 0; }   // an endless, harmless boss: the check is about music, not the fight
                FakeRuntime.Run(0.1f);
                inBoss = Math.Max(inBoss, Music.BossLayerLevel);
            }
            g.S.Stage = bossStage + 1;
            g.ResetCombat();
            FakeRuntime.Run(4f);
            Console.WriteLine($"[audio] boss layer level: in boss {inBoss:0.00}, after {Music.BossLayerLevel:0.00}");
            if (inBoss < 0.9f || Music.BossLayerLevel > 0.01f) throw new Exception("boss music layer did not fade in/out");
        }

        // [audio] biome change crossfade: old loop dips out, new one comes back up
        {
            var from = Music.CurrentBiome;
            var to = BiomeDef.All.First(b => b.Key != from).Key;
            Music.PlayBiome(to);
            FakeRuntime.Run(0.4f);
            float mid = Music.SwitchLevel;
            FakeRuntime.Run(2.5f);
            Console.WriteLine($"[audio] music switch {from}->{to}: level mid-fade {mid:0.00}, settled {Music.SwitchLevel:0.00}");
            if (mid > 0.8f || Music.SwitchLevel < 0.99f) throw new Exception("music switch did not fade");
            Music.PlayBiome(from);
            FakeRuntime.Run(3f);
        }

        // [audio] burst: six different sounds in one frame -> only a few get through
        {
            FakeRuntime.Run(1f);
            int before = Sfx.Dropped, plays = AudioSource.Plays;
            foreach (var k in new[] { "coin", "level", "milestone", "cart", "fail", "legend" }) Sfx.Play(k);
            Sfx.Play(Sfx.HitKey());
            Console.WriteLine($"[audio] burst of 7: played {AudioSource.Plays - plays}, dropped {Sfx.Dropped - before}");
            if (AudioSource.Plays - plays > 4) throw new Exception("too many sounds at once");
        }

        // render every music loop and sound effect to WAV; check levels
        for (int lap = 1; lap <= 4; lap++) Music.PlayBiome("catcastle", lap);   // [audio] every post-ending lap's boss layer gets level-checked too
        foreach (var b in BiomeDef.All)
        {
            Music.PlayBiome(b.Key);
            string hk = Sfx.HitKey();   // [audio] each biome has its own hit sound
            if (hk != "hit:" + b.Key && !(b.Key == "meadow" && hk == "hit")) throw new Exception("biome " + b.Key + " plays hit sound " + hk);
        }
        foreach (var clip in AudioClip.Created)
        {
            if (clip.Data == null) continue;
            float peak = clip.Data.Max(v => Math.Abs(v));
            double rms = Math.Sqrt(clip.Data.Average(v => (double)v * v));
            Console.WriteLine($"[audio] {clip.name,-18} {clip.Data.Length / (double)clip.Frequency,5:0.0}s peak {peak:0.00} rms {rms:0.000}");
            if (peak > 1.0f) throw new Exception("clipping in " + clip.name);
            // [audio] level rules: every clip at most 0.35 peak (this is a quiet desktop game), none silent or broken
            if (clip.Data.Any(v => float.IsNaN(v) || float.IsInfinity(v))) throw new Exception("NaN/inf samples in " + clip.name);
            if (peak > 0.355f) throw new Exception($"{clip.name} too loud: peak {peak:0.00} > 0.35");
            if (rms < 0.01) throw new Exception($"{clip.name} is (nearly) silent: rms {rms:0.0000}");
            if (clip.Data.Count(v => Math.Abs(v) >= peak * 0.999f) > clip.Data.Length / 50) throw new Exception(clip.name + " is flat-topped (hard clipped) for more than 2% of samples");
            if (clip.name.StartsWith("music_") || clip.name.StartsWith("sfx_")) WriteWav(Path.Combine(_out, clip.name + ".wav"), clip.Data, clip.Frequency);
        }
        // boss mixes (loop + boss layer, as heard in game) so the overlay can be judged in context
        foreach (var layer in AudioClip.Created.Where(c => c.Data != null && c.name.EndsWith("_boss")))
        {
            var main = AudioClip.Created.LastOrDefault(c => c.Data != null && c.name == layer.name.Substring(0, layer.name.Length - 5) && c.Data.Length == layer.Data.Length);
            if (main == null) continue;
            var mix = main.Data.Zip(layer.Data, (a, b) => a + b).ToArray();
            float mpeak = mix.Max(v => Math.Abs(v));
            Console.WriteLine($"[audio] {main.name + "+boss",-18} {mix.Length / (double)main.Frequency,5:0.0}s peak {mpeak:0.00} rms {Math.Sqrt(mix.Average(v => (double)v * v)):0.000}");
            if (mpeak > 1.0f) throw new Exception("clipping in boss mix " + main.name);
            WriteWav(Path.Combine(_out, main.name + "_bossmix.wav"), mix, main.Frequency);
        }

        Console.WriteLine($"[preview] {_shots} shots, {FakeRuntime.Exceptions.Count} exceptions, {Debug.Errors.Count} logged errors, sfx plays {AudioSource.Plays}, dropped as too busy {Sfx.Dropped}");
        return FakeRuntime.Exceptions.Count + Debug.Errors.Count == 0 ? 0 : 1;
    }

    private static void WriteWav(string path, float[] data, int rate)
    {
        using (var bw = new BinaryWriter(File.Create(path)))
        {
            int bytes = data.Length * 2 * 2;   // two loops, 16-bit
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + bytes); bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write(bytes);
            // two loops so the seam can be heard
            for (int rep = 0; rep < 2; rep++) foreach (var v in data) bw.Write((short)Math.Round(Math.Max(-1, Math.Min(1, v)) * 32000));
        }
    }

    private static void ExpectOnScreen(string text, string what)
    {
        string probe = text.Length > 10 ? text.Substring(0, 10) : text;
        if (!FakeRuntime.DrawList().Contains(probe)) throw new Exception(what + ": expected to see \"" + probe + "\"");
    }

    /// <summary>The part of the "so close" line from the number on: unique per value (the start is the same for all).</summary>
    private static string CloserTail(double v)
    {
        string full = Loc.F("wall_closer", NumberFormat.Pct(v));
        return full.Substring(full.IndexOf(NumberFormat.Pct(v), StringComparison.Ordinal));
    }

    /// <summary>A format string's fixed text before its first placeholder ("배우기 (" from "배우기 ({0})").</summary>
    private static string Prefix(string key) { return Loc.F(key, "\u0001", "\u0001", "\u0001").Split('\u0001')[0]; }

    private static void ExpectInString(string hay, string needle, string what)
    {
        if (!hay.Contains(needle)) throw new Exception(what + ": expected \"" + needle + "\" in \"" + hay + "\"");
    }

    private static void ExpectText(string text, string what)
    {
        if (!FakeRuntime.DrawList().Contains(text)) throw new Exception(what + ": expected to see \"" + text + "\"");
    }

    private static void ExpectNoText(string text, string what)
    {
        if (FakeRuntime.DrawList().Contains(text)) throw new Exception(what + ": did not expect \"" + text + "\"");
    }

    private static void ExpectNotOnScreen(string text, string what)
    {
        string probe = text.Length > 10 ? text.Substring(0, 10) : text;
        if (FakeRuntime.DrawList().Contains(probe)) throw new Exception(what + ": did not expect \"" + probe + "\"");
    }

    private static void Shot(string name)
    {
        bool popupOpen = FakeRuntime.All<UnityEngine.UI.Image>().Any(i => i.gameObject.name == "Popup");
        if (!popupOpen)
            foreach (var b in FakeRuntime.BlockedButtons())
            {
                Console.WriteLine("[preview] BLOCKED BUTTON in " + name + ": " + b);
                FakeRuntime.Exceptions.Add("blocked button " + b);
            }
        File.WriteAllText(Path.Combine(_out, name + ".json"), FakeRuntime.DrawList());
        _shots++;
    }
}
