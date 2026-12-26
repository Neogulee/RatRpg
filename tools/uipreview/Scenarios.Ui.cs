using System;
using System.IO;
using System.Linq;
using System.Reflection;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

/// <summary>Screens & UX checks (stream B): toasts, records, gear, tooltips, battle visuals, popups. Called from Main in order.</summary>
public static partial class PreviewProgram
{
    // hover help on the party buttons: next level, the distance to the awakening, what "max" buys
    private static void PartyTooltips()
    {
        var g = G; var runner = Runner;
            {
                var digger = (HeroClass)0;
                double auto0 = g.S.HeroAutoWeights[0];
                g.S.HeroAutoWeights[0] = 0; // the level-up buttons show while this hero does not train by itself (UI-28) [cross:B1]
                FakeRuntime.Run(0.3f);
                if (!FakeRuntime.Hover(Prefix("levelup"))) throw new Exception("no level-up button to hover");
                FakeRuntime.Run(0.3f);
                ExpectText(Loc.HeroName(digger) + "  " + Loc.F("level", g.S.HeroLevels[0]) + " → ", "level-up tooltip header");
                Shot("02e_tooltip_levelup");
                FakeRuntime.Unhover();
                if (RatRpg.Unity.Tips.Affordable(g, digger, 10000) > 1)
                {
                    if (!FakeRuntime.Hover(Prefix("levelup"))) throw new Exception("no level-up button to hover");
                    FakeRuntime.Run(0.3f);
                    ExpectText(Loc.F("level", g.S.HeroLevels[0] + RatRpg.Unity.Tips.Affordable(g, digger, 10000)), "max target level in the level-up hint (right-click)");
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
                g.S.HeroAutoWeights[0] = auto0;
                FakeRuntime.Run(0.3f);
            }
    }

    // personal records: empty ones read "—", filled ones in both languages (English is the longer line)
    private static void PersonalRecords()
    {
        var g = G; var runner = Runner;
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
                // boss trophies (12-25): the row of five, tiers under them, where the next one waits, what one does on hover
                {
                    var keep = (int[])s0.Trophies.Clone();
                    s0.Trophies[0] = 3; s0.Trophies[1] = 2; s0.Trophies[2] = 2; s0.Trophies[3] = 1; s0.Trophies[4] = 0;
                    FakeRuntime.Click(Loc.Get("tab_records"));
                    FakeRuntime.Run(0.5f);
                    ExpectText(Loc.F("trophy_title", 4, TrophyDef.Count), "trophy count");
                    ExpectText(Loc.F("trophy_next", TrophyDef.ZoneOf(4, 1), Loc.EnemyName("great_owl")), "where the next trophy waits");
                    int icons = FakeRuntime.All<UnityEngine.UI.Image>().Count(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Trophy" && im.sprite != null);
                    if (icons != TrophyDef.Count) throw new Exception("trophy icons drawn: " + icons);
                    if (!FakeRuntime.HoverNamed("Trophy")) throw new Exception("no trophy to hover");
                    FakeRuntime.Run(0.3f);
                    ExpectText(Game.TrophyEffectText(0, 3), "trophy tooltip: what it does now");
                    ExpectText(Loc.F("trophy_better", TrophyDef.ZoneOf(0, 4), TrophyDef.Roman(4), Game.TrophyEffectText(0, 4)).Substring(0, 10), "trophy tooltip: the next tier");
                    Shot("06f_trophies");
                    FakeRuntime.Unhover();
                    if (!FakeRuntime.HoverNamed("Trophy", 4)) throw new Exception("no fifth trophy to hover");
                    FakeRuntime.Run(0.3f);
                    ExpectText(Loc.F("trophy_locked", TrophyDef.ZoneOf(4, 1), Loc.EnemyName("great_owl")).Substring(0, 8), "a missing trophy says where it is");
                    FakeRuntime.Unhover();
                    Array.Copy(keep, s0.Trophies, keep.Length);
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
    }

    // gear comparison: a stash weapon vs what the best-fit hero wears, stat by stat
    private static void GearCompare()
    {
        var g = G; var runner = Runner;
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
    }

    // hover help: talent (net effect after the held-acorn bonus), building (before → after), tradition (permanent)
    private static void MigrateTooltips()
    {
        var g = G; var runner = Runner;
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
    }

    // enemy attack frame: a hit on a hero flashes the attacker's _atk sprite and leans it toward the party
    private static void EnemyAttackFrame()
    {
        var g = G; var runner = Runner;
            {
                runner.enabled = false;
                var enemy = g.Enemies.FirstOrDefault(u => u.Alive);
                if (enemy != null)
                {
                    var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
                    var dict = (System.Collections.IDictionary)typeof(RatRpg.Unity.BattleView).GetField("_enemies", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(battle);
                    var view = dict[enemy.SpawnId];
                    var img = (UnityEngine.UI.Image)view.GetType().GetField("Sprite").GetValue(view);
                    var atk = SpriteFactory.Get((img.sprite != null && img.sprite.name.StartsWith("hd_") ? "hd_enemy_" : "enemy_") + enemy.SpriteKey + "_atk"); // a boss wears C's double-density picture [cross:C]
                    if (atk == null) throw new Exception("missing attack frame for " + enemy.SpriteKey);
                    float x0 = (float)view.GetType().GetField("X").GetValue(view); // resting x (it may already be mid-attack)
                            Fire(new GameEvent { Type = GameEventType.HeroHurt, A = 0, V = 1, S = enemy.SpawnId.ToString() });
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
    }

    // hero expression portraits on the party tab: happy after a boss kill, hurt when low (hurt wins)
    private static void HeroPortraits()
    {
        var g = G; var runner = Runner;
            {
                runner.enabled = false;
                FakeRuntime.Click(Loc.Get("tab_party"));
                FakeRuntime.Run(0.3f);
                var hero0 = g.Heroes[0];
                double hp = hero0.Hp;
                hero0.Hp = hero0.MaxHp;
                var face0 = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "Portrait");
                var key0 = HeroDef.Get((HeroClass)0).Key;
                    Fire(new GameEvent { Type = GameEventType.BossKilled, A = g.S.Stage, V = 0, S = "beetle" });
                FakeRuntime.Run(0.3f);
                if (face0.sprite != SpriteFactory.Get("hero_" + key0 + "_happy") && face0.sprite != SpriteFactory.Get("hero_" + key0 + "_happy_bare")) throw new Exception("happy portrait not shown after a boss kill"); // _bare = wearing a cosmetic hat [cross:C]
                Shot("02c_party_happy");
                hero0.Hp = hero0.MaxHp * 0.2;
                FakeRuntime.Run(0.3f);
                if (face0.sprite != SpriteFactory.Get("hero_" + key0 + "_hurt") && face0.sprite != SpriteFactory.Get("hero_" + key0 + "_hurt_bare")) throw new Exception("hurt portrait not shown at 20% hp");
                Shot("02d_party_hurt");
                hero0.Hp = hp > 0 ? hp : hero0.MaxHp;
                FakeRuntime.Run(2f);
                if (hero0.HpFrac >= 0.3 && face0.sprite != SpriteFactory.Get("hero_" + key0) && face0.sprite != SpriteFactory.Get("hero_" + key0 + "_bare")) throw new Exception("portrait did not return to normal");
                runner.enabled = true;
            }
    }

    // final lap: entering a biome names the trick it echoes (shown once, in place of the first-lap biome tip)
    private static void LapEchoToast()
    {
        var g = G; var runner = Runner;
            {
                int zone = Enumerable.Range(1, 300).First(z => BiomeDef.LapEchoTrait(z) != EnemyTrait.None && Loc.Has("lap_echo_" + (int)BiomeDef.LapEchoTrait(z)));
                    FakeRuntime.Run(4f);
                Fire(new GameEvent { Type = GameEventType.BiomeEntered, A = zone, V = 1, S = BiomeDef.ForZone(zone).Key });
                FakeRuntime.Run(1f);
                string echo = Loc.F("lap_echo_" + (int)BiomeDef.LapEchoTrait(zone), Loc.Get("biome_" + BiomeDef.ForZone(zone).Key));
                ExpectText(echo, "final-lap echo toast");
                if (Loc.Has("biome_tip_" + BiomeDef.ForZone(zone).Key)) ExpectNoText(Loc.Get("biome_tip_" + BiomeDef.ForZone(zone).Key), "first-lap biome tip on the final lap");
                Shot("20e_lap_echo_toast");
            }
    }

    // achievement toast with a title (C): the longest one must fit the toast strip, in both languages
    private static void AchievementTitles()
    {
        var g = G; var runner = Runner;
            foreach (var lang in new[] { "ko", "en" })
            {
                Loc.Lang = lang;
                var longest = AchievementDef.All.OrderByDescending(a => Loc.AchievementFull(a).Length).First();
                    FakeRuntime.Run(4f);
                Fire(new GameEvent { Type = GameEventType.Achievement, S = longest.Id });
                FakeRuntime.Run(1f);
                ExpectText(UiRoot.AchievementToast(longest.Id), "achievement toast with title (" + lang + ")");
                Shot("20f_achievement_title_" + lang);
                if (lang == "en")
                {
                    Screen.width = 1000; Screen.height = 280; // narrowest toast strip
                    FakeRuntime.Run(0.3f);
                    Shot("20g_achievement_title_compact_en");
                    Screen.width = 1600; Screen.height = 300;
                }
            }
    }

    // stuck at a wall: the failure toast carries a concrete hint (two lines must fit)
    private static void WallHint()
    {
        var g = G; var runner = Runner;
            {
                int streak = g.S.FailStreak;
                FakeRuntime.Run(46f); // past the failure-toast throttle
                g.S.FailStreak = 5;   // (after running: progress resets the streak)
                    Fire(new GameEvent { Type = GameEventType.BossFailed });
                FakeRuntime.Run(1.5f); // toasts come out of a queue one by one
                ExpectOnScreen(Loc.Get("boss_failed"), "failure toast");
                ExpectOnScreen(Loc.Get("hint_wait").Substring(0, 3), "wall hint toast");
                // with the boss's remaining health known, the line says how close it was
                FakeRuntime.Run(46f);
                Fire(new GameEvent { Type = GameEventType.BossFailed, V = 0.32, S = "elite:beetle" });
                FakeRuntime.Run(1.5f);
                ExpectOnScreen(Loc.F("boss_failed_left", NumberFormat.Pct(0.32)), "failure toast with the health left");
                Shot("20b_wall_hint");
                g.S.FailStreak = streak;
            }
    }

    // version line at the bottom of Settings (E): scroll there and read it
    private static void VersionLine()
    {
        var g = G; var runner = Runner;
            {
                FakeRuntime.Click(Loc.Get("tab_settings"));
                FakeRuntime.Run(0.3f);
                var sr = FakeRuntime.All<UnityEngine.UI.ScrollRect>().First();
                var c0 = sr.content.anchoredPosition;
                float over = sr.content.WorldRect.height - sr.viewport.WorldRect.height; // scroll to the bottom
                sr.content.anchoredPosition = new Vector2(c0.x, c0.y + Math.Max(0, over));
                FakeRuntime.Run(0.3f);
                ExpectText(Loc.F("set_version", Application.version), "version line");
            ExpectText(Loc.Get("set_sec_data"), "settings section heading (data)");
                Shot("07d_settings_version");
                sr.content.anchoredPosition = c0;
                FakeRuntime.Click(Loc.Get("tab_party"));
                FakeRuntime.Run(0.3f);
            }
    }

    // save recovered from a backup (E): popup text in both languages
    private static void SaveRecovered()
    {
        var g = G; var runner = Runner;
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
    }

    // "notifications: important only": routine toasts vanish, wall hints and discoveries stay
    private static void QuietToasts()
    {
        var g = G; var runner = Runner;
            {
                FakeRuntime.Click(Loc.Get("tab_settings"));
                FakeRuntime.Run(0.3f);
                FakeRuntime.Click(Loc.Get("set_toasts_all"));
                FakeRuntime.Run(0.3f);
                if (!RatRpg.Unity.UiRoot.QuietToasts) throw new Exception("quiet toggle did not switch on");
                ExpectButton(Loc.Get("set_toasts_quiet"), "quiet toggle label");
                ExpectText(Loc.Get("set_sec_window"), "settings section heading (window)");
            ExpectText(Loc.Get("set_sec_sound"), "settings section heading (sound)");
            // background sound (D): one press steps quieter → off → same
            int bgWas = Music.BackgroundMode;
            FakeRuntime.Click(Prefix("set_bg_music"));
            FakeRuntime.Run(0.3f);
            if (Music.BackgroundMode != (bgWas + 1) % 3) throw new Exception("background music button did not step the mode");
            ExpectButton(Loc.F("set_bg_music", Loc.Get("bgmode_" + Music.BackgroundMode)), "background music label");
            Music.BackgroundMode = bgWas;
            FakeRuntime.Run(0.3f);
            Shot("13c_settings_quiet_toasts");
                FakeRuntime.Click(Loc.Get("tab_party"));
                FakeRuntime.Run(46f); // old toasts fade, failure throttle passes
                int streak = g.S.FailStreak;
                g.S.FailStreak = 5;
                    // one round at a time: only 3 toasts fit, so a 4th would push the evidence out
                Fire(new GameEvent { Type = GameEventType.BossFailed });
                FakeRuntime.Run(1.5f);
                ExpectOnScreen(Loc.Get("hint_wait").Substring(0, 3), "wall hint in quiet mode");
                ExpectNotOnScreen(Loc.Get("boss_failed"), "failure toast in quiet mode");
                Fire(new GameEvent { Type = GameEventType.HeroMilestone, A = 0, V = 50, S = "first" });
                Fire(new GameEvent { Type = GameEventType.NewSpecies, S = "beetle" });
                FakeRuntime.Run(1.5f);
                ExpectOnScreen(Loc.F("new_species", Loc.EnemyName("beetle")), "discovery in quiet mode");
                ExpectNotOnScreen(Loc.F("milestone", Loc.HeroName((HeroClass)0), 50), "milestone toast in quiet mode");
                Shot("20c_quiet_toasts");
                g.S.FailStreak = streak;
                RatRpg.Unity.UiRoot.QuietToasts = false;
                FakeRuntime.Run(4f);
            }
    }

    // "so close!" bundling: three better tries in a row show one toast now and only the best one after the window
    private static void SoCloseBundling()
    {
        var g = G; var runner = Runner;
            {
                    runner.enabled = false; // freeze the fight: a real new best or a cleared wall would change the outcome
                FakeRuntime.Run(RatRpg.Unity.UiRoot.CloserWindow + 1); // clear any earlier window
                Fire(new GameEvent { Type = GameEventType.WallCloser, V = 0.42 });
                Fire(new GameEvent { Type = GameEventType.WallCloser, V = 0.31 });
                Fire(new GameEvent { Type = GameEventType.WallCloser, V = 0.17 });
                FakeRuntime.Run(1.5f);
                ExpectText(CloserTail(0.42), "first so-close toast");
                ExpectNoText(CloserTail(0.31), "held so-close (31%)");
                ExpectNoText(CloserTail(0.17), "held so-close (17%) before the window ends");
                FakeRuntime.Run(RatRpg.Unity.UiRoot.CloserWindow - 1);
                ExpectText(CloserTail(0.17), "best so-close after the window");
                ExpectNoText(CloserTail(0.31), "worse so-close never shown");
                Shot("20d_wall_closer_bundled");
                // a wall that falls drops the held toast
                Fire(new GameEvent { Type = GameEventType.WallCloser, V = 0.09 });
                Fire(new GameEvent { Type = GameEventType.NewMaxStage });
                FakeRuntime.Run(RatRpg.Unity.UiRoot.CloserWindow + 1);
                ExpectNoText(CloserTail(0.09), "stale so-close after the wall fell");
                runner.enabled = true;
            }
    }

    // every optional line at once (migrations, new zones, finds, cap), in both languages: must fit the popup
    private static void OfflineFull()
    {
        var g = G; var runner = Runner;
            {
                var rep = new OfflineReport { Requested = 30 * 3600, Seconds = 12 * 3600, CapSeconds = 12 * 3600, Gold = 4.2e12, Ore = 1234, Kills = 98765,
                    Acorns = 340, Relics = 3, Migrations = 2, MigrationGain = 4.1, LevelsGained = 1520, AutoBuildings = 63, AutoTalents = 31, Legendaries = 2, ZoneBefore = 40, ZoneAfter = 12, BestZoneBefore = 41, BestZoneAfter = 48 };
                string body = RatRpg.Unity.UiRoot.OfflineSummary(g, rep);
                if (body.Split('\n').Length > 7) throw new Exception("offline summary longer than seven lines");
                ExpectInString(body, Loc.F("auto_spent", 63, 31), "housekeeping line");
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
    }

    private static void MiniMode()
    {
        var g = G;
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
        FakeRuntime.Click(Loc.Get("mini_fold"));
        FakeRuntime.Run(0.5f);
        if (RatRpg.Unity.UiRoot.PanelOpen) throw new Exception("fold button did not fold the panel");
        if (FakeRuntime.All<RatRpg.Unity.PanelView>().Any(p => p.gameObject.activeInHierarchy)) throw new Exception("panel still visible in mini mode");
        // the fighters stand in the middle of the wider field
        float w = ((RectTransform)battle.transform).rect.width;
        if (Math.Abs(battle.SceneOffset - (w - RatRpg.Unity.BattleView.DesignWidth * battle.Zoom) / 2) > 0.5f) throw new Exception("scene not centred in mini mode: offset " + battle.SceneOffset + " width " + w);
        ExpectText(NumberFormat.Short(g.S.Gold).Substring(0, 2), "gold on the rail");
        // world zoom (R2): whole-pixel characters; ↑ zooms in, the field's width caps it
        int zIn = battle.ZoomInUse;
        var heroImg = FakeRuntime.All<UnityEngine.UI.Image>().First(im => im.sprite != null && im.gameObject.name == "Sprite" && im.transform.parent != null && im.transform.parent.gameObject.name.StartsWith("Hero_")); // idle or attack frame (same size)
        float px = ((RectTransform)heroImg.transform).WorldRect.width * FakeRuntime.CanvasScale / heroImg.sprite.rect.width;
        if (px < 1 || Math.Abs(px - Math.Round(px)) > 0.01f) throw new Exception("hero not drawn at whole pixels: " + px + " screen px per art px, zoom " + zIn); // 48px heroes: zoom/2 px per art px [cross:C]
        // a bare arrow key belongs to whatever the user was typing (UI-24)
        UnityEngine.InputSystem.Keyboard.Pressed.Add("up");
        FakeRuntime.Run(0.05f);
        if (RatRpg.Unity.BattleView.WorldZoom != RatRpg.Unity.BattleView.DefaultZoom) throw new Exception("↑ without Ctrl changes the zoom");
        UnityEngine.InputSystem.Keyboard.Pressed.Add("ctrl");
        FakeRuntime.Run(0.05f);
        UnityEngine.InputSystem.Keyboard.Pressed.Clear();
        FakeRuntime.Run(0.3f);
        if (RatRpg.Unity.BattleView.WorldZoom != Math.Min(RatRpg.Unity.BattleView.MaxZoom, RatRpg.Unity.BattleView.DefaultZoom + 1)) throw new Exception("↑ did not step the zoom: " + RatRpg.Unity.BattleView.WorldZoom);
        Shot("00g_mini_zoom_in");
        RatRpg.Unity.BattleView.WorldZoom = RatRpg.Unity.BattleView.DefaultZoom;
        FakeRuntime.Run(0.3f);
        if (!FakeRuntime.All<UnityEngine.UI.Button>().Any(b => b.gameObject.name == "Door" && b.gameObject.activeInHierarchy)) throw new Exception("no dock door");
        if (FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.name == "Bg" && im.transform.parent != null && im.transform.parent.gameObject.name == "MiniRail")) throw new Exception("the old side rail is back");
        Shot("00a_mini");
        // R5: no always-on zone line; it lives on the signpost's hover
        string zoneLine = Loc.F("zone_stage", g.S.Zone, (g.S.Stage - 1) % Balance.StagesPerZone + 1);
        if (FakeRuntime.All<UnityEngine.UI.Text>().Any(t => t.gameObject.activeInHierarchy && t.text.Contains(zoneLine))) throw new Exception("the zone line is still always on screen");
        var sign = FakeRuntime.All<UnityEngine.UI.Image>().First(im => im.gameObject.activeInHierarchy && im.sprite != null && im.sprite.name.EndsWith("sign"));
        sign.gameObject.Components.OfType<RatRpg.Unity.TooltipSource>().First().OnPointerEnter(null);
        FakeRuntime.Run(0.3f);
        zoneLine = Loc.F("zone_stage", g.S.Zone, (g.S.Stage - 1) % Balance.StagesPerZone + 1); // the fight may have moved on a stage meanwhile
        ExpectText(zoneLine, "zone line on the signpost hover");
        Shot("00h_sign_hover");
        FakeRuntime.Unhover();
        if (!FakeRuntime.All<UnityEngine.UI.Button>().Any(b => b.gameObject.name == "Push" && b.gameObject.activeInHierarchy)) throw new Exception("no advance icon over the party");
        Screen.width = 1000; Screen.height = 280;
        FakeRuntime.Run(0.3f);
        Shot("00b_mini_compact");
        Screen.width = 1600; Screen.height = 300;
        FakeRuntime.Run(0.3f);
        // the dock's board holds the tab icons (C) with the name on hover; one opens the menu right on that tab
        var railVillage = FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "DockTab2");
        if (railVillage.transform.Children.OfType<RectTransform>().All(c => c.gameObject.name != "Icon")) throw new Exception("dock tab without an icon");
        var battleRt = (RectTransform)battle.transform;
        var before = battleRt.WorldRect;
        float offBefore = battle.SceneOffset;
        railVillage.gameObject.Components.OfType<RatRpg.Unity.TooltipSource>().First().OnPointerEnter(null);
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.Get("tab_village"), "rail tab name on hover");
        Shot("00d_mini_tab_hover");
        FakeRuntime.Unhover();
        railVillage.onClick.Invoke();
        FakeRuntime.Run(0.3f);
        var panel = FakeRuntime.All<RatRpg.Unity.PanelView>().First();
        if (!RatRpg.Unity.UiRoot.PanelOpen || panel.CurrentTab != 2) throw new Exception("dock tab did not open the village tab (open " + RatRpg.Unity.UiRoot.PanelOpen + ", tab " + panel.CurrentTab + ")");
        // R4 (user): the menu is a window of its own — opening it never moves, narrows or rezooms the battle
        var after = battleRt.WorldRect;
        if (after.x != before.x || after.width != before.width || after.height != before.height || battle.SceneOffset != offBefore) throw new Exception("opening the menu pushed the battle: " + before + " -> " + after);
        MenuWindow(battle);
        TextSizes();
        battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
        // English, then back to the open party tab for the rest of the tour
        FakeRuntime.Click(Loc.Get("mini_fold"));
        Runner.SetLanguage("en");
        FakeRuntime.Run(0.3f);
        Shot("00c_mini_en");
        Runner.SetLanguage("ko");
        FakeRuntime.Run(0.3f);
        FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Door").onClick.Invoke();
        FakeRuntime.Run(0.3f);
        FakeRuntime.All<RatRpg.Unity.PanelView>().First().Select(0);
        FakeRuntime.Run(0.3f);
        if (!RatRpg.Unity.UiRoot.PanelOpen) throw new Exception("the dock door did not open the menu");
    }

    // R4: the menu floats in the air above the strip in a tall window, the title bar drags it (remembered), Esc closes it
    private static void MenuWindow(RatRpg.Unity.BattleView battle)
    {
        int w0 = Screen.width, h0 = Screen.height;
        bool clear0 = RatRpg.Unity.UiRoot.Transparent, bg0 = FakeRuntime.ClearBackground;
        FakeRuntime.All<RatRpg.Unity.UiRoot>().First().SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1080 - 48; // the window is the whole work area (user): 1080 minus the taskbar
        FakeRuntime.Run(0.4f);
        battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First(); // rebuilt
        var menu = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Menu");
        var brt = (RectTransform)battle.transform;
        if (menu.WorldRect.y < brt.WorldRect.y + brt.WorldRect.height - 0.5f) throw new Exception("menu overlaps the battle in a tall window: menu bottom " + menu.WorldRect.y + ", battle top " + (brt.WorldRect.y + brt.WorldRect.height));
        if (brt.WorldRect.height != RatRpg.Unity.UiRoot.BattleH) throw new Exception("battle strip height " + brt.WorldRect.height);
        ExpectText(Loc.Get("menu_title"), "menu title bar");
        Shot("desk_clear_1920_menu");
        var drag = FakeRuntime.All<RatRpg.Unity.MenuDrag>().First();
        drag.OnPointerDown(null);
        float x0 = menu.WorldRect.x, dx = Math.Min(300, x0 - 20); // the bigger "normal" text size leaves less room at the sides
        drag.OnDrag(new UnityEngine.EventSystems.PointerEventData(null) { delta = new Vector2(-dx * FakeRuntime.CanvasScale, 400 * FakeRuntime.CanvasScale) });
        FakeRuntime.Run(0.1f);
        if (Math.Abs(menu.WorldRect.x - (x0 - dx)) > 1) throw new Exception("title bar drag did not move the menu: " + x0 + " -> " + menu.WorldRect.x);
        if (menu.WorldRect.y + menu.WorldRect.height < 900) throw new Exception("the menu cannot go up into the top half of the screen: top " + (menu.WorldRect.y + menu.WorldRect.height));
        Shot("desk_clear_1920_menu_moved");
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(false, -1); ui.SetPanelOpen(true, -1);
        FakeRuntime.Run(0.1f);
        if (Math.Abs(menu.WorldRect.x - (x0 - dx)) > 1) throw new Exception("menu position not remembered");
        drag.OnDrag(new UnityEngine.EventSystems.PointerEventData(null) { delta = new Vector2(99999, 99999) });
        FakeRuntime.Run(0.1f);
        if (menu.WorldRect.x + menu.WorldRect.width > Screen.width / FakeRuntime.CanvasScale + 0.5f || menu.WorldRect.y + menu.WorldRect.height > Screen.height / FakeRuntime.CanvasScale + 0.5f) throw new Exception("menu dragged off the window");
        foreach (var key in new[] { "menu_dropped", "menu_left", "menu_top" }) PlayerPrefs.DeleteKey(key);
        UnityEngine.InputSystem.Keyboard.Pressed.Add("escape");
        FakeRuntime.Run(0.05f);
        UnityEngine.InputSystem.Keyboard.Pressed.Clear();
        if (RatRpg.Unity.UiRoot.PanelOpen) throw new Exception("Esc did not close the menu");
        ui.SetTransparent(clear0);
        FakeRuntime.ClearBackground = bg0;
        FakeRuntime.All<RatRpg.Unity.UiRoot>().First().SetPanelOpen(true, 2);
        Screen.width = w0; Screen.height = h0;
        FakeRuntime.Run(0.3f);
    }

    // user 12-18: text size (small/normal/large/extra large) for the menu window, tooltips and pop-ups; the window grows
    // with it but never leaves the screen; large and extra large, Korean and English, must not overflow (render --strict)
    private static void TextSizes()
    {
        int w0 = Screen.width, h0 = Screen.height;
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        bool clear0 = RatRpg.Unity.UiRoot.Transparent, bg0 = FakeRuntime.ClearBackground;
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        Screen.width = 1920; Screen.height = 1080 - 48;
        ui.SetPanelOpen(true, 0);
        foreach (var lang in new[] { "ko", "en" })
        {
            Runner.SetLanguage(lang);
            for (int i = 2; i < RatRpg.Unity.UiRoot.TextScales.Length; i++)
            {
                ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
                ui.TextSizeIndex = i;
                FakeRuntime.Run(0.4f);
                var menu = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Menu");
                var m = menu.WorldRect;
                float sw = Screen.width / FakeRuntime.CanvasScale, sh = Screen.height / FakeRuntime.CanvasScale;
                if (m.x < -0.5f || m.y < -0.5f || m.x + m.width > sw + 0.5f || m.y + m.height > sh + 0.5f) throw new Exception("menu off the screen at text size " + i + ": " + m);
                if (m.width < RatRpg.Unity.UiRoot.MenuW * RatRpg.Unity.UiRoot.TextScales[i] * 0.8f && m.width < sw - 40) throw new Exception("menu did not grow with the text: " + m.width);
                if (!FakeRuntime.Hover(Prefix("levelup")) && !FakeRuntime.Hover(Prefix("hire")) && !FakeRuntime.Hover(Loc.Get("roster_training"))) throw new Exception("nothing to hover at text size " + i);
                FakeRuntime.Run(0.3f);
                Shot("desk_clear_1920_text" + i + "_" + lang);
                FakeRuntime.Unhover();
            }
        }
        Runner.SetLanguage("ko");
        ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.TextSizeIndex = 1;
        ui.SetTransparent(clear0);
        FakeRuntime.ClearBackground = bg0;
        FakeRuntime.All<RatRpg.Unity.UiRoot>().First().SetPanelOpen(true, 2);
        Screen.width = w0; Screen.height = h0;
        FakeRuntime.Run(0.3f);
    }

    private static Vector2 ScreenCenter(RectTransform rt)
    {
        var r = rt.WorldRect;
        float k = FakeRuntime.CanvasScale;
        return new Vector2((r.x + r.width / 2) * k, (r.y + r.height / 2) * k);
    }

    private static void TransparentMode()
    {
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Runner.enabled = false; // a still scene: the hit test must not race the fighters
        FakeRuntime.Run(0.5f);
        ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First(); // rebuilt
        if (FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.name == "Sky" && im.gameObject.activeInHierarchy)) throw new Exception("sky still drawn in transparent mode");
        if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.name == "Tile" && im.gameObject.activeInHierarchy && im.sprite != null)) throw new Exception("no ground tiles in transparent mode");
        if (FakeRuntime.All<UnityEngine.UI.Image>().Count(im => im.gameObject.name == "Halo" && im.gameObject.activeInHierarchy) < 4 * (1 + G.Enemies.Count(u => u.Alive))) throw new Exception("fighters without a rim in transparent mode");
        var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
        var heroes = (System.Collections.IList)typeof(RatRpg.Unity.BattleView).GetField("_heroes", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(battle);
        var hv = heroes.Cast<object>().First(h => h != null && ((RectTransform)h.GetType().GetField("Root").GetValue(h)).gameObject.activeInHierarchy);
        var heroRoot = (RectTransform)hv.GetType().GetField("Root").GetValue(hv);
        var rail = FakeRuntime.All<RatRpg.Unity.Dock>().First();
        var band = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Actions"); // the icon row over the party
        var brt = (RectTransform)battle.transform;
        float k = FakeRuntime.CanvasScale;
        var emptySky = new Vector2((brt.WorldRect.x + 30) * k, (brt.WorldRect.y + brt.WorldRect.height * 0.62f) * k);  // left edge, under the header
        var emptyGround = new Vector2((brt.WorldRect.x + 12) * k, (brt.WorldRect.y + 8) * k);
        if (!ui.IsInteractiveAt(ScreenCenter(heroRoot))) throw new Exception("a fighter should take clicks");
        if (!ui.IsInteractiveAt(ScreenCenter((RectTransform)rail.transform))) throw new Exception("the dock building should take clicks");
        if (!ui.IsInteractiveAt(ScreenCenter(band))) throw new Exception("the skill/advance icons should take clicks");
        if (ui.IsInteractiveAt(emptySky)) throw new Exception("empty sky should let clicks through");
        if (ui.IsInteractiveAt(emptyGround)) throw new Exception("empty ground should let clicks through");
        Shot("30a_transparent_mini");
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.3f);
        if (!ui.IsInteractiveAt(ScreenCenter((RectTransform)FakeRuntime.All<RatRpg.Unity.PanelView>().First().transform))) throw new Exception("the open panel should take clicks");
        Shot("30b_transparent_open");
        ui.SetTransparent(false);
        FakeRuntime.ClearBackground = false;
        Runner.enabled = true;
        FakeRuntime.Run(0.3f);
        ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.3f);
        if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.name == "Sky" && im.gameObject.activeInHierarchy)) throw new Exception("sky did not come back after transparent mode");
    }

    private static void GlanceSignals()
    {
        var g = G;
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        var heard = new System.Collections.Generic.List<string>();
        Action<string> listen = w => heard.Add(w);
        RatRpg.Unity.UiRoot.AttentionWanted += listen;
        Runner.enabled = false;
        ui.SetPanelOpen(false, -1);
        g.CartVisibleTimer = 0; g.PupVisibleTimer = 0; // a natural cart may already be up: start from "off" so the signal has an edge
        FakeRuntime.Run(0.7f);
        g.CartVisibleTimer = 10;
        FakeRuntime.Run(1.0f);
        if (ui.GlowReason != RatRpg.Unity.EdgeGlow.Reason.Cart) throw new Exception("no edge pulse for the cart: " + ui.GlowReason);
        if (!heard.Contains("cart")) throw new Exception("cart did not raise AttentionWanted");
        // user 12-18: no glowing window-shaped rectangle; the signal lives in the world
        if (FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.name.StartsWith("Edge") && im.gameObject.activeInHierarchy)) throw new Exception("the edge rectangle is back");
        var arrow = FakeRuntime.All<UnityEngine.UI.Image>().First(im => im.gameObject.name == "CueArrow");
        if (!arrow.gameObject.activeInHierarchy || arrow.sprite == null) throw new Exception("no arrow over the cart");
        // the twinkle: shows near each pulse's peak, not all the time
        var glow = FakeRuntime.All<RatRpg.Unity.EdgeGlow>().First();
        int on = 0, steps = 0;
        bool shot = false;
        for (float t = 0; t < 1.7f; t += 0.04f, steps++)
        {
            FakeRuntime.Run(0.04f);
            if (glow.SparkleShowing)
            {
                on++;
                var sp = FakeRuntime.All<UnityEngine.UI.Image>().First(im => im.gameObject.name == "Sparkle" && im.gameObject.activeInHierarchy).rectTransform.WorldRect;
                var cartR = ((RectTransform)FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Cart").transform).WorldRect;
                if (sp.x > cartR.x + cartR.width + 20 || sp.x + sp.width < cartR.x - 20 || sp.y < cartR.y + cartR.height - 4 || sp.y > cartR.y + cartR.height + 30) throw new Exception("the twinkle is not over the cart: " + sp + " vs " + cartR);
                if (!shot) { Shot("31a_glow_cart"); shot = true; }
            }
        }
        if (on == 0 || on > steps / 2) throw new Exception("sparkle should twinkle briefly each pulse (" + on + "/" + steps + " frames)");
        RatRpg.Unity.UiRoot.QuietToasts = true;
        FakeRuntime.Run(0.6f);
        if (ui.GlowReason == RatRpg.Unity.EdgeGlow.Reason.Cart) throw new Exception("cart pulse should stay off in important-only mode");
        RatRpg.Unity.UiRoot.QuietToasts = false;
        g.CartVisibleTimer = 0;
        // stuck at a wall: the hint toast comes with a few seconds of pulse
        FakeRuntime.Run(46f);
        int streak = g.S.FailStreak;
        g.S.FailStreak = 5;
        Fire(new GameEvent { Type = GameEventType.BossFailed });
        FakeRuntime.Run(1.2f);
        if (ui.GlowReason != RatRpg.Unity.EdgeGlow.Reason.Wall) throw new Exception("no edge pulse with the wall hint: " + ui.GlowReason);
        if (!heard.Contains("wall")) throw new Exception("wall hint did not raise AttentionWanted");
        Shot("31b_glow_wall");
        FakeRuntime.Run(RatRpg.Unity.EdgeGlow.WallPulseTime + 1);
        if (ui.GlowReason == RatRpg.Unity.EdgeGlow.Reason.Wall) throw new Exception("wall pulse did not end");
        g.S.FailStreak = streak;
        RatRpg.Unity.UiRoot.AttentionWanted -= listen;
        Runner.enabled = true;
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.3f);
    }

    private static void LostPup()
    {
        var g = G;
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        var heard = new System.Collections.Generic.List<string>();
        Action<string> listen = w => heard.Add(w);
        RatRpg.Unity.UiRoot.AttentionWanted += listen;
        Runner.enabled = false;
        g.CartVisibleTimer = 0; g.PupVisibleTimer = 0;
        FakeRuntime.Run(4f); // let older toasts fade (and the signal see "off")
        g.PupVisibleTimer = Balance.PupVisibleTime;
        Fire(new GameEvent { Type = GameEventType.PupAppeared });
        FakeRuntime.Run(1.0f);
        var pup = FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Pup");
        if (!pup.gameObject.activeInHierarchy) throw new Exception("pup not shown while visible");
        ExpectText(Loc.Get("pup_appeared").Substring(0, 10), "pup toast");
        if (ui.GlowReason != RatRpg.Unity.EdgeGlow.Reason.Pup) throw new Exception("no pink pulse for the pup: " + ui.GlowReason);
        if (!heard.Contains("pup")) throw new Exception("pup did not raise AttentionWanted");
        if (!ui.IsInteractiveAt(ScreenCenter((RectTransform)pup.transform))) throw new Exception("the pup should take clicks (click-through)");
        Shot("32a_lost_pup");
        int before = g.S.PupsRescued;
        Runner.enabled = true; // the click's events reach the UI through the runner
        pup.onClick.Invoke();
        FakeRuntime.Run(1.0f);
        if (g.S.PupsRescued != before + 1) throw new Exception("clicking the pup did not rescue it");
        ExpectText(Prefix("pup_rescued"), "pup rescued toast");
        if (pup.gameObject.activeInHierarchy) throw new Exception("pup still shown after the rescue");
        Shot("32b_pup_rescued");
        FakeRuntime.Click(Loc.Get("tab_records"));
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.F("stat_pups", g.S.PupsRescued), "pups rescued on the Records tab");
        FakeRuntime.Click(Loc.Get("tab_party"));
        FakeRuntime.Run(0.3f);
        RatRpg.Unity.UiRoot.AttentionWanted -= listen;
    }

    private static void WindowChrome()
    {
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        if (!Runner.Borderless) throw new Exception("the window should start frameless");
        var bar = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "WindowButtons");
        if (!bar.gameObject.activeInHierarchy) throw new Exception("no window buttons on a frameless window");
        var dockArt = FakeRuntime.All<UnityEngine.UI.Image>().First(im => im.gameObject.name == "DockArt");
        if (!dockArt.raycastTarget || dockArt.gameObject.Components.OfType<RatRpg.Unity.WindowDragHandle>().FirstOrDefault() == null) throw new Exception("the dock building is not a drag handle");
        if (!ui.IsInteractiveAt(ScreenCenter(bar))) throw new Exception("window buttons should take clicks");
        ui.SetPanelOpen(false, -1);
        FakeRuntime.Run(0.3f);
        // pin lights up with always-on-top
        bool top = Runner.AlwaysOnTop;
        var pin = FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Win0");
        pin.onClick.Invoke();
        FakeRuntime.Run(0.3f);
        if (Runner.AlwaysOnTop == top) throw new Exception("pin did not toggle always-on-top");
        if ((pin.GetComponent<UnityEngine.UI.Image>().color.r == RatRpg.Unity.UiKit.Accent.r) != Runner.AlwaysOnTop) throw new Exception("pin colour does not follow always-on-top");
        Shot("00e_frameless_buttons");
        pin.onClick.Invoke();
        FakeRuntime.Run(0.3f);
        // close asks first
        FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Win2").onClick.Invoke();
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.Get("win_close_title"), "close confirmation");
        Shot("00f_close_confirm");
        FakeRuntime.Click(Loc.Get("cancel"));
        FakeRuntime.Run(0.3f);
        // Settings, window group: frame on hides the corner buttons; see-through falls back to off here (no DWM)
        ui.SetPanelOpen(true, 5);
        FakeRuntime.Run(0.3f);
        ExpectButton(Loc.Get("settings_window_frame") + ": " + Loc.Get("off"), "frame switch");
        ExpectButton(Loc.Get("settings_flash") + ": ", "taskbar flash switch");
        Shot("07e_settings_window");
        FakeRuntime.Click(Loc.Get("settings_window_frame"));
        FakeRuntime.Run(0.3f);
        if (Runner.Borderless || bar.gameObject.activeInHierarchy) throw new Exception("showing the frame should hide the corner buttons");
        FakeRuntime.Click(Loc.Get("settings_window_frame"));
        FakeRuntime.Run(0.3f);
        if (!Runner.Borderless || !bar.gameObject.activeInHierarchy) throw new Exception("frameless again should bring the corner buttons back");
        // a PC that cannot do it (E: WindowTools reports failure): see-through must fall back to off
        WindowTools.SimulatedTransparencySupport = false;
        if (RatRpg.Unity.UiRoot.Transparent) { FakeRuntime.Click(Prefix("set_transparent")); FakeRuntime.Run(0.3f); } // v3 default is on
        FakeRuntime.Click(Prefix("set_transparent"));
        FakeRuntime.Run(0.5f);
        WindowTools.SimulatedTransparencySupport = true;
        if (RatRpg.Unity.UiRoot.Transparent) throw new Exception("see-through should fall back to off where the window cannot do it");
        ExpectButton(Loc.F("set_transparent", Loc.Get("off")), "see-through label reread after fallback");
        var preset = Runner.WindowPreset;
        Runner.WindowPreset = WindowTools.SizePreset.FullWidth;
        FakeRuntime.Run(0.3f);
        ExpectButton(Loc.F("set_size", Loc.Get("size_fullwidth")), "full-width preset label");
        Runner.WindowPreset = preset;
        FakeRuntime.Run(0.3f);
        ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.3f);
    }

    /// <summary>
    /// desk_*: what someone sees on their screen. Transparent (the target) and today's opaque default, at three widths,
    /// in mini mode with a quiet moment (no popup). render.py composites them and prints the Q1~Q6 gates.
    /// </summary>
    private static void DeskShots()
    {
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(false, -1);
        FakeRuntime.Run(6f); // toasts fade
        foreach (bool clear in new[] { true, false })
        {
            ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
            ui.SetTransparent(clear);
            FakeRuntime.ClearBackground = clear;
            foreach (int w in new[] { 1920, 2560, 3440 })
            {
                Screen.width = w; Screen.height = 300; // the full-width preset: work-area width x 300
                FakeRuntime.Run(0.6f);
                Shot("desk_" + (clear ? "clear_" : "opaque_") + w);
            }
        }
        DioramaWorld();
        Liveliness();
        GoldenRunaway();
        EliteTemperaments();
        StripMoments();
        FieldOnShortStrips(); EndsOfTheStrip();
        ShellScenarios();
        EndingScene();
        GuideAndBubbles();
        DayAndNight();
        HitMaskCheck();
        Screen.width = 1600; Screen.height = 300;
        FakeRuntime.ClearBackground = false;
        ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetTransparent(false);
        FakeRuntime.Run(0.3f);
        FakeRuntime.All<RatRpg.Unity.UiRoot>().First().SetPanelOpen(true, 0);
        FakeRuntime.Run(0.3f);
    }

    // R3 diorama: the world spreads over the whole width (camp, signpost, flags, entrance), slides while marching,
    // every biome has its own silhouettes; shot per biome on the transparent 1920 strip
    private static void DioramaWorld()
    {
        var g = G;
        var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
        int stageBefore = g.S.Stage;
        var bldBefore = (int[])g.S.Buildings.Clone();
        g.S.Buildings[0] = 15; g.S.Buildings[1] = 5; g.S.Buildings[2] = 1; g.S.Buildings[3] = 0; // camp at every art stage, one plot still empty
        FakeRuntime.All<RatRpg.Unity.UiRoot>().First().SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 2560; Screen.height = 300; // the whole camp needs a wide strip at the default 5x
        FakeRuntime.Run(0.4f);
        Func<string, int> count = n => FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.activeInHierarchy && i.gameObject.name == n && i.sprite != null);
        string[] want = { "world_sign", "world_house_0_2", "world_house_1_1", "world_house_2_0", "world_house_3_-1" };
        foreach (var w in want)
            if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(i => i.gameObject.activeInHierarchy && i.sprite != null && (i.sprite.name == w || i.sprite.name == "hd_" + w.Substring(6)))) throw new Exception("diorama: " + w + " not drawn at 2560"); // hd_ = content art [cross:C]
        if (count("Far") < 2 || count("Mid") < 2 || count("GroundEdge") < 2) throw new Exception("diorama: a parallax layer does not cover the width");
        Screen.width = 1920;
        FakeRuntime.Run(0.4f);
        int big = FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.activeInHierarchy && i.gameObject.name == "Prop" && i.sprite != null && (i.sprite.name.StartsWith("world_") || (i.sprite.name.StartsWith("hd_") && !i.sprite.name.StartsWith("hd_prop_"))));
        if (big < 5) throw new Exception("diorama: only " + big + " things standing at 1920 besides the fighters (want ~15 with them)");
        if (count("Prop") < big + 12) throw new Exception("diorama: too few small things in the grass");
        // marching slides the far layer slower than the near one (time-based)
        var far = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Far");
        var edge = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "GroundEdgeLayer");
        var scenery = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Scenery");
        float f0 = far.anchoredPosition.x, e0 = edge.anchoredPosition.x, s0 = scenery.anchoredPosition.x;
        g.TransitionTimer = Balance.StageTransitionTime;
        FakeRuntime.Run(0.5f);
        float df = f0 - far.anchoredPosition.x, de = e0 - edge.anchoredPosition.x, ds = s0 - scenery.anchoredPosition.x;
        if (!(de > 0 && df >= 0 && df < de)) throw new Exception("diorama: marching does not slide the layers (far " + df + ", near " + de + ")");
        // dragging the full-canvas world (12-20): it follows the cursor up and down, sticks to the bottom/top near them
        {
            int y;
            var e1 = RatRpg.Unity.WindowPlacement.DragEdge(0, -300, 1032, 300, out y);
            if (e1 != RatRpg.Unity.WindowPlacement.DockEdge.None || y != 300) throw new Exception("drag: 300 px up should float at 300, got " + e1 + " " + y);
            var e2 = RatRpg.Unity.WindowPlacement.DragEdge(0, -720, 1032, 300, out y);
            if (e2 != RatRpg.Unity.WindowPlacement.DockEdge.Top || y != 732) throw new Exception("drag: near the top should stick to it, got " + e2 + " " + y);
            var e3 = RatRpg.Unity.WindowPlacement.DragEdge(400, 390, 1032, 300, out y);
            if (e3 != RatRpg.Unity.WindowPlacement.DockEdge.Bottom || y != 0) throw new Exception("drag: near the bottom should stick to it, got " + e3 + " " + y);
            var w = RatRpg.Unity.WindowPlacement.WorldInClient(1920, 1032, 0, 0, 300, RatRpg.Unity.WindowPlacement.DockEdge.None, 400, 300);
            if (w.Y != 300) throw new Exception("drag: a floating world should sit where it was dropped, got y " + w.Y);
        }
        // trees and grass bits ride with the ground (12-20: they stood still while everything else slid)
        if (Math.Abs(ds - de) > 0.01f) throw new Exception("diorama: the scenery (trees, bushes, grass) does not move with the ground (" + ds + " vs " + de + ")");
        if (Game.IsBossStage(g.S.Stage))
        {
            // a quiet strip shot (render.py's gates are strict on it): not in the middle of a boss fight, as the tour happened to be with seed 24576
            g.TransitionTimer = 0; g.S.Stage -= 2; g.ResetCombat(); g.RareTimer = 600;
            FakeRuntime.Run(0.6f);
        }
        Shot("desk_clear_1920_camp");
        g.TransitionTimer = 0;
        foreach (var b in BiomeDef.All)
        {
            int zone = Enumerable.Range(1, Balance.FinalZone).First(z => BiomeDef.ForZone(z).Key == b.Key);
            g.S.Stage = (zone - 1) * Balance.StagesPerZone + 4;
            g.ResetCombat();
            g.RareTimer = 600; // no golden runaway by chance in a picture of an ordinary moment
            FakeRuntime.Run(0.6f);
            Shot("desk_clear_1920_" + b.Key);
        }
        g.S.Stage = stageBefore; g.ResetCombat();
        FakeRuntime.All<RatRpg.Unity.UiRoot>().First().SetTransparent(false);
        FakeRuntime.ClearBackground = false;
        FakeRuntime.Run(0.4f);
        Shot("desk_opaque_1920_camp"); // the fallback: the same world in front of a sky
        Array.Copy(bldBefore, g.S.Buildings, bldBefore.Length);
        FakeRuntime.Run(0.3f);
    }

    // 12-25: zone bosses with a temperament — the badge on the hp bar, the word on the signpost, the first-meeting toast,
    // a giant drawn a zoom step bigger, a mending boss's green numbers
    private static void EliteTemperaments()
    {
        var g = G;
        int stageBefore = g.S.Stage, seenBefore = g.S.ElitesSeen;
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1032;
        FakeRuntime.Run(46f); // earlier toasts fade
        g.S.ElitesSeen = 0;
        float plainBossW = 0;
        foreach (EliteAffix a in Enum.GetValues(typeof(EliteAffix)))
        {
            if (a == EliteAffix.None) continue;
            int zone = 0;
            for (int z = 1; z < Balance.FinalZone * 2 && zone == 0; z++) if (EliteDef.ForZone(z) == a) zone = z;
            if (zone == 0) throw new Exception("no zone deals " + a);
            g.S.Stage = zone * Balance.StagesPerZone; g.ResetCombat();
            foreach (var h in g.Heroes) if (g.S.IsHired(h.Class)) h.Hp = h.MaxHp; // whoever fell to the last boss's helpers is back
            for (int k = 0; k < 60 && !g.Enemies.Any(u => u.IsBoss); k++) FakeRuntime.Run(0.1f);
            var boss = g.Enemies.FirstOrDefault(u => u.IsBoss);
            if (boss == null || boss.Affix != a) throw new Exception("zone " + zone + " should bring a " + a + " boss (stage " + g.S.Stage + ", boss " + (boss == null ? "none" : boss.Affix.ToString()) + ", respawn " + g.RespawnTimer + ", enemies " + g.Enemies.Count + ")");
            boss.MaxHp = 1e300; boss.Hp = 0.6e300; boss.Atk = 0; // stays for the picture, hurts nobody, has wounds to close
            FakeRuntime.Run(a == EliteAffix.Mending ? 1.4f : 0.5f);
            string badge = EliteDef.IconKey(a);
            var badgeImg = FakeRuntime.All<UnityEngine.UI.Image>().FirstOrDefault(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Elite" && im.sprite != null && im.sprite.name == badge);
            if (badgeImg == null) throw new Exception("no " + a + " badge on the boss's hp bar");
            string word = Loc.Get(EliteDef.LocKey(a));
            if (!battle.SignText().Contains(word)) throw new Exception("the signpost does not say " + word);
            ExpectOnScreen(Loc.F("elite_new", word, Loc.Get(EliteDef.DescLocKey(a))), "first-meeting toast for " + a);
            var body = FakeRuntime.All<UnityEngine.UI.Image>().First(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Sprite" && im.sprite != null && (im.sprite.name.StartsWith("enemy_" + boss.SpriteKey) || im.sprite.name.StartsWith("hd_enemy_" + boss.SpriteKey))); // a boss wears C's double-density picture [cross:C]
            if (a == EliteAffix.Swift) plainBossW = body.rectTransform.rect.width;
            if (a == EliteAffix.Giant && plainBossW > 0 && body.rectTransform.rect.width <= plainBossW * 1.05f && boss.SpriteKey != null)
                throw new Exception("a giant is drawn no bigger than another boss (" + body.rectTransform.rect.width + " vs " + plainBossW + ")");
            if (a == EliteAffix.Mending && !FakeRuntime.All<UnityEngine.UI.Text>().Any(t => t.gameObject.activeInHierarchy && t.gameObject.name == "Float" && t.text.StartsWith("+")))
                throw new Exception("a mending boss shows no green numbers");
            if (a == EliteAffix.Warded) { for (int k = 0; k < 60 && boss.Shield <= 0; k++) FakeRuntime.Run(0.1f); if (boss.Shield <= 0) throw new Exception("a warded boss never raised its shield"); FakeRuntime.Run(0.2f); }
            if (a == EliteAffix.Splitting)
            {
                boss.Hp = boss.MaxHp * 0.4; // under half: the next hit brings the twin
                for (int k = 0; k < 60 && g.Enemies.Count(u => u.Alive) < 2; k++) FakeRuntime.Run(0.1f);
                if (g.Enemies.Count(u => u.Alive) < 2) throw new Exception("a splitting boss under half health did not split");
                foreach (var m in g.Enemies) m.Atk = 0;
                FakeRuntime.Run(0.2f);
                ExpectOnScreen(Loc.Get("elite_split"), "the split is announced");
            }
            if (a == EliteAffix.Stubborn)
            {
                boss.MaxHp = 1e12; boss.Hp = 1;
                for (int k = 0; k < 40 && boss.Hp <= 1; k++) FakeRuntime.Run(0.1f);
                if (!boss.Alive || boss.Hp <= 1) throw new Exception("a stubborn boss did not get up");
                boss.MaxHp = 1e300; boss.Hp = 0.6e300;
                FakeRuntime.Run(0.2f);
                ExpectOnScreen(Loc.Get("elite_stood"), "getting up is announced");
            }
            if (a == EliteAffix.Caller) { for (int k = 0; k < 80 && !g.Enemies.Any(u => u.IsMinion); k++) FakeRuntime.Run(0.1f); if (!g.Enemies.Any(u => u.IsMinion)) throw new Exception("a calling boss called nobody"); foreach (var m in g.Enemies) m.Atk = 0; FakeRuntime.Run(0.3f); }
            Shot("desk_clear_1920_elite_" + a.ToString().ToLowerInvariant());
            FakeRuntime.Run(8f); // the toast column empties before the next one explains itself
        }
        // met before: the badge and the sign still say it, the toast does not come again
        g.S.Stage = 4; g.ResetCombat();
        foreach (var h in g.Heroes) if (g.S.IsHired(h.Class)) h.Hp = h.MaxHp;
        FakeRuntime.Run(46f);
        g.S.Stage = EliteDef_FirstZone(EliteAffix.Swift) * Balance.StagesPerZone; g.ResetCombat();
        for (int k = 0; k < 60 && !g.Enemies.Any(u => u.IsBoss); k++) FakeRuntime.Run(0.1f);
        FakeRuntime.Run(0.6f);
        string again = Loc.F("elite_new", Loc.Get(EliteDef.LocKey(EliteAffix.Swift)), Loc.Get(EliteDef.DescLocKey(EliteAffix.Swift)));
        if (FakeRuntime.DrawList().Contains(again.Substring(0, 10))) throw new Exception("a temperament met before is explained again");
        g.S.ElitesSeen |= seenBefore;
        g.S.Stage = stageBefore; g.ResetCombat();
        FakeRuntime.Run(46f);
        // a boss trophy: the keepsake pops out, one line says what it is and does
        Fire(new GameEvent { Type = GameEventType.TrophyGained, A = 0, V = 2, S = "toad_chief" });
        FakeRuntime.Run(0.5f);
        ExpectOnScreen(Loc.F("trophy_gained", Loc.Get(TrophyDef.LocKey(0)), TrophyDef.Roman(2), Game.TrophyEffectText(0, 2)), "trophy toast");
        if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.sprite != null && im.sprite.name == TrophyDef.IconKey(0))) throw new Exception("the trophy is not shown over the field");
        Shot("desk_clear_1920_trophy");
        FakeRuntime.Run(8f);
    }

    private static int EliteDef_FirstZone(EliteAffix a)
    {
        for (int z = 1; z < Balance.FinalZone * 2; z++) if (EliteDef.ForZone(z) == a) return z;
        return 1;
    }

    // G2 game feel + R6 liveliness on the transparent strip in a work-area window (1920x1032): breathing and walking
    // 12-25: a golden runaway steps out (sparkles, a toast), is caught (gold, chest keys, the bestiary) or gets away
    private static void GoldenRunaway()
    {
        var g = G;
        int stageBefore = g.S.Stage;
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1032;
        FakeRuntime.Run(46f); // earlier toasts fade
        g.S.Stage = 4; g.ResetCombat();
        g.RareTimer = 0;
        for (int k = 0; k < 100 && !g.RareOnField; k++) FakeRuntime.Run(0.1f);
        if (!g.RareOnField) throw new Exception("no golden runaway stepped out");
        var rare = g.Enemies.First(u => u.Rare);
        rare.Hp = rare.MaxHp = 1e300; // stays for the picture
        FakeRuntime.Run(0.6f);
        if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.sprite != null && im.sprite.name.StartsWith("enemy_gold_beetle"))) throw new Exception("the runaway is not drawn with its own sprite");
        ExpectOnScreen(Loc.EnemyName("gold_beetle"), "runaway toast");
        Shot("desk_clear_1920_rare");
        double caughtBefore = g.S.RaresCaught;
        rare.Hp = 1;
        for (int k = 0; k < 80 && g.S.RaresCaught == caughtBefore; k++) FakeRuntime.Run(0.1f);
        if (g.S.RaresCaught == caughtBefore) throw new Exception("the party did not go for the runaway");
        FakeRuntime.Run(1.2f);
        string caughtHead = Loc.Get("rare_caught"); // "... {0} ...! ... +{1}" up to the amount
        caughtHead = caughtHead.Substring(0, caughtHead.IndexOf("{1}")).Replace("{0}", Loc.EnemyName("gold_beetle"));
        ExpectOnScreen(caughtHead, "caught toast");
        // the other ending: it gets away
        FakeRuntime.Run(46f);
        g.S.Stage = 4; g.ResetCombat(); // 46 s on, the party may stand at a boss (no runaways there): back to a plain stage
        g.RareTimer = 0;
        for (int k = 0; k < 100 && !g.RareOnField; k++) FakeRuntime.Run(0.1f);
        var second = g.Enemies.FirstOrDefault(u => u.Rare);
        if (second == null) throw new Exception("no second runaway");
        second.Hp = second.MaxHp = 1e300;
        for (int k = 0; k < (int)(Balance.RareFleeSeconds * 10) + 30 && g.RareOnField; k++) FakeRuntime.Run(0.1f);
        if (g.RareOnField) throw new Exception("the runaway never left");
        FakeRuntime.Run(0.8f);
        ExpectOnScreen(Loc.F("rare_escaped", Loc.EnemyName("gold_beetle")), "got-away toast");
        g.S.Stage = stageBefore; g.ResetCombat();
        FakeRuntime.Run(46f);
    }

    // frames, frenzy glow, a burning enemy's flame, big-hit numbers, the level-up arrow, kill smoke, swaying grass, critters
    private static void Liveliness()
    {
        var g = G;
        int stageBefore = g.S.Stage;
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1032;
        g.S.Stage = 4; g.ResetCombat(); // the meadow: outdoors, butterflies and birds
        FakeRuntime.Run(0.6f);
        Func<string, bool> heroFrame = suffix => FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Sprite" && im.sprite != null
            && im.transform.parent != null && im.transform.parent.gameObject.name.StartsWith("Hero_") && im.sprite.name.Contains(suffix));
        // breathing: the idle and the breathing frame take turns (0.5 s each)
        if (SpriteFactory.Get("hero_digger_breathe") != null)
        {
            bool sawBreath = false, sawIdle = false;
            for (int k = 0; k < 12; k++) { FakeRuntime.Run(0.1f); sawBreath |= heroFrame("_breathe"); sawIdle |= FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Sprite" && im.sprite != null && im.transform.parent != null && im.transform.parent.gameObject.name.StartsWith("Hero_") && (im.sprite.name.EndsWith("digger") || im.sprite.name.EndsWith("digger_bare"))); }
            if (!sawBreath || !sawIdle) throw new Exception("heroes do not breathe (breathe frame " + sawBreath + ", idle " + sawIdle + ")");
        }
        // marching: the walk cycle
        g.TransitionTimer = Balance.StageTransitionTime;
        FakeRuntime.Run(0.3f);
        if (SpriteFactory.Get("hero_digger_walk0") != null && !heroFrame("_walk")) throw new Exception("marching heroes do not use their walk frames");
        g.TransitionTimer = 0;
        FakeRuntime.Run(0.3f);
        // 12-25: a blink now and then, a wind-up before the strike, and the rats notice the cursor
        if (SpriteFactory.Get("hero_digger_blink") != null)
        {
            bool blink = false, windup = false;
            for (int k = 0; k < 240 && !(blink && windup); k++) { FakeRuntime.Run(0.05f); blink |= heroFrame("_blink"); windup |= heroFrame("_windup"); }
            if (!blink) throw new Exception("heroes never blink");
            if (!windup) throw new Exception("heroes strike without a wind-up frame");
            var battle0 = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
            var digger = FakeRuntime.All<UnityEngine.UI.Image>().First(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Sprite" && im.transform.parent != null && im.transform.parent.gameObject.name == "Hero_Digger");
            var corners = new Vector3[4];
            digger.rectTransform.GetWorldCorners(corners);
            RatRpg.Unity.BattleView.CursorOverride = new Vector2((corners[0].x + corners[2].x) / 2f, (corners[0].y + corners[2].y) / 2f);
            bool pleased = false;
            g.Heroes[0].Hp = g.Heroes[0].MaxHp; // a fallen digger notices nothing
            for (int k = 0; k < 120 && !pleased; k++) { if (!g.Heroes[0].Alive) g.Heroes[0].Hp = g.Heroes[0].MaxHp; FakeRuntime.Run(0.05f); pleased = digger.sprite != null && (digger.sprite.name.Contains("_happy") || digger.sprite.name.Contains("_cheer")); }
            RatRpg.Unity.BattleView.CursorOverride = null;
            if (!pleased) throw new Exception("the digger does not notice the cursor on it");
            FakeRuntime.Run(1.0f);
        }
        // C's sitting frame (#189) shows as one of the idle acts, where that art is in
        if (PixelArt.Get("hero_digger_sit") != null)
        {
            var view = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
            var life = ((System.Collections.IList)typeof(RatRpg.Unity.BattleView).GetField("_life", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(view))[0];
            // a quiet moment, whatever the fight was doing: nobody marching, fallen, cheering or mid-blow. Let a blow already
            // in the air land first: its lunge got the rat straight back on its feet (seeds 1 and 8041)
            Runner.enabled = false; g.Enemies.Clear(); g.TransitionTimer = 0; g.Heroes[0].Hp = g.Heroes[0].MaxHp; g.Heroes[0].Cooldown = 1;
            FakeRuntime.Run(0.3f);
            life.GetType().GetField("IdleKind").SetValue(life, 4); life.GetType().GetField("IdleT").SetValue(life, 0f); life.GetType().GetField("IdleDur").SetValue(life, 3f);
            life.GetType().GetField("SinceAttack").SetValue(life, 9f);
            life.GetType().GetField("HappyT").SetValue(life, 0f); life.GetType().GetField("AtkShow").SetValue(life, 0f);
            FakeRuntime.Run(0.2f);
            bool sits = heroFrame("digger_sit");
            Runner.enabled = true;
            g.ResetCombat(); // the enemies cleared above count as neither beaten nor still to come: with the whole stage out already, no more would ever arrive (seed 91901)
            if (!sits) throw new Exception("the sitting frame is never shown (" + string.Join(",", FakeRuntime.All<UnityEngine.UI.Image>().Where(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Sprite" && im.sprite != null).Select(im => im.sprite.name)) + "; act " + life.GetType().GetField("IdleKind").GetValue(life) + ", since " + life.GetType().GetField("SinceAttack").GetValue(life) + ", alive " + g.Heroes[0].Alive + ")");
        }
        // swaying grass and critters
        bool sway = false;
        for (int k = 0; k < 14 && !sway; k++) { FakeRuntime.Run(0.1f); sway = FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Prop" && im.sprite != null && im.sprite.name.EndsWith("_b")); }
        if (SpriteFactory.Get("hd_prop_deco_grass_b") != null && !sway) throw new Exception("grass and flowers do not sway");
        if (SpriteFactory.Get("hd_critter_butterfly0") != null && !FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Critter_butterfly"))
            throw new Exception("no butterfly over the meadow");
        // frenzy: warm light under the party, sparkles when it starts
        g.FrenzyTimer = 10;
        Fire(new GameEvent { Type = GameEventType.FrenzyStarted, V = 10 });
        FakeRuntime.Run(0.2f);
        if (FakeRuntime.All<UnityEngine.UI.Image>().Count(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Glow") < 1) throw new Exception("no frenzy glow under the party");
        // a burning enemy and a big hit on it; a level-up
        // one of our own in a fight that stands still: waiting for one depended on the seed (91901: nobody came;
        // 8703: it fell before its flame was drawn)
        g.ResetCombat(); g.TransitionTimer = 0; g.FrenzyTimer = 10; g.Enemies.Clear();
        foreach (var h in g.Heroes) h.Hp = h.MaxHp;
        Runner.enabled = false;
        var foe = new Unit { Key = "slug", SpriteKey = "slug", IsMinion = true, Hp = 1000, MaxHp = 1000, Interval = 9, Cooldown = 9, SpawnId = 800000001 };
        g.Enemies.Add(foe);
        FakeRuntime.Run(0.5f); // it hops down into place
        foe.BurnTimer = 3; foe.BurnDps = 0;
        Fire(new GameEvent { Type = GameEventType.EnemyBurning, V = 1, S = foe.SpawnId.ToString() });
        Fire(new GameEvent { Type = GameEventType.HeroAttack, A = 2, V = foe.MaxHp * 0.01, S = foe.SpawnId.ToString() });
        FakeRuntime.Run(0.35f); // hits closer together than that add up into one number
        foe.BurnTimer = 3;
        Fire(new GameEvent { Type = GameEventType.HeroAttack, A = 0, V = foe.MaxHp * 0.5, S = foe.SpawnId.ToString() });
        Fire(new GameEvent { Type = GameEventType.LevelUp, A = 1, V = g.S.HeroLevels[1] });
        Fire(new GameEvent { Type = GameEventType.LevelUp, A = 1, V = g.S.HeroLevels[1] }); // a second one inside the same second: no second arrow
        FakeRuntime.Run(0.15f);
        if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Flame" && im.sprite != null)) throw new Exception("no flame over the burning enemy");
        var floats = FakeRuntime.All<UnityEngine.UI.Text>().Where(t => t.gameObject.activeInHierarchy && t.gameObject.name == "Float").ToList();
        var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
        if (!floats.Any(t => Math.Abs(t.rectTransform.localScale.x * battle.Zoom - 2f) < 0.01f && t.color.r > 0.9f && t.color.b < 0.5f)) throw new Exception("big hit is not printed big and gold");
        if (!floats.Any(t => Math.Abs(t.rectTransform.localScale.x * battle.Zoom - 1f) < 0.01f)) throw new Exception("small hit should stay small");
        int arrows = FakeRuntime.All<UnityEngine.UI.Image>().Count(im => im.gameObject.activeInHierarchy && im.sprite != null && (im.sprite.name == "cue_arrow_up" || im.sprite.name == "fx_levelup") && im.gameObject.name == "Proj");
        if (arrows != 1) throw new Exception("level-up arrows: " + arrows + " (want one a second per hero)");
        Shot("desk_clear_1920_life");
        // a kill: smoke puff (C frames)
        foe.Hp = 0; g.Enemies.Remove(foe);
        bool smoke = false;
        for (int k = 0; k < 20 && !smoke; k++) { FakeRuntime.Run(0.05f); smoke = FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "FrameFx"); }
        if (SpriteFactory.Get("hd_fx_smoke0") != null && !smoke && !FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "FrameFx")) throw new Exception("no smoke where the enemy fell");
        Runner.enabled = true;
        g.FrenzyTimer = 0;
        FakeRuntime.Run(0.3f);
        if (FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Glow")) throw new Exception("frenzy glow stays after the frenzy");
        g.S.Stage = stageBefore; g.ResetCombat();
        FakeRuntime.Run(0.3f);
    }

    // G3: the ending is a scene on the strip (cheering party, stars, fireworks) and only then the popup; a click skips it
    private static void EndingScene()
    {
        var g = G;
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1032;
        FakeRuntime.Run(0.4f);
        Func<bool> popup = () => FakeRuntime.All<UnityEngine.UI.Text>().Any(t => t.gameObject.activeInHierarchy && t.text == Loc.Get("ending_title"));
        var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
        // everyone on their feet and staying there, whatever the fight before this did: a reset fight does not wake the fallen,
        // and a stage too hard for them would lay them down again before they cheer (seed 8041)
        g.ResetCombat();
        foreach (var h in g.Heroes) h.Hp = h.MaxHp;
        Runner.enabled = false;
        Fire(new GameEvent { Type = GameEventType.Ending });
        FakeRuntime.Run(0.1f);
        if (popup()) throw new Exception("ending: the popup came before the scene");
        if (!battle.EndingPlaying) throw new Exception("ending: no scene");
        FakeRuntime.Run(1.9f);
        // the hard case on purpose: the party is marching to the next stage right now (seed 24576 hit it by chance) — the cheer wins
        g.TransitionTimer = Balance.StageTransitionTime;
        var ground = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "GroundEdgeLayer");
        float ground0 = ground.anchoredPosition.x;
        FakeRuntime.Run(0.5f);
        if (!g.Marching) throw new Exception("ending: the march to test against is over already");
        if (ground.anchoredPosition.x != ground0) throw new Exception("ending: the ground slides under the cheering party");
        if (FakeRuntime.All<UnityEngine.UI.Image>().Count(im => im.gameObject.activeInHierarchy && im.gameObject.name == "EndingStar") < 6) throw new Exception("ending: too few stars over the party");
        if (SpriteFactory.Get("hero_digger_happy") != null && !FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Sprite" && im.sprite != null && (im.sprite.name.Contains("_happy") || im.sprite.name.Contains("_cheer"))))
            throw new Exception("ending: the party does not cheer");
        Shot("desk_clear_1920_ending");
        g.TransitionTimer = 0;
        Runner.enabled = true;
        FakeRuntime.Run(RatRpg.Unity.BattleView.EndingLength);
        if (battle.EndingPlaying || !popup()) throw new Exception("ending: no popup after the scene");
        Shot("desk_clear_1920_ending_popup");
        FakeRuntime.Click(Loc.Get("ok"));
        FakeRuntime.Run(0.2f);
        // skipping: a click on the strip goes straight to the popup
        Fire(new GameEvent { Type = GameEventType.Ending });
        FakeRuntime.Run(0.5f);
        var skip = FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.activeInHierarchy && b.gameObject.name == "EndingSkip");
        if (skip == null) throw new Exception("ending: nothing to click to skip");
        if (!ui.IsInteractiveAt(new Vector2(960, 40))) throw new Exception("ending: the strip lets the skip click through");
        skip.onClick.Invoke();
        FakeRuntime.Run(0.1f);
        if (battle.EndingPlaying || !popup()) throw new Exception("ending: skip did not go to the popup");
        if (FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "EndingStar")) throw new Exception("ending: stars left behind");
        FakeRuntime.Click(Loc.Get("ok"));
        FakeRuntime.Run(0.2f);
    }

    // G5: toasts are parchment pills, a burst of hats is one line, the first-play guide points at the dock's party tab
    // and goes away for good when the menu opens. G6: the next goal is a ring over the signpost.
    private static void GuideAndBubbles()
    {
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1032;
        FakeRuntime.Run(6f); // older toasts fade
        Fire(new GameEvent { Type = GameEventType.HatUnlocked, A = 0, S = "flower" });
        Fire(new GameEvent { Type = GameEventType.HatUnlocked, A = 1, S = "leaf" });
        Fire(new GameEvent { Type = GameEventType.HatUnlocked, A = 2, S = "acorn" });
        FakeRuntime.Run(1.2f);
        var toasts = FakeRuntime.All<UnityEngine.UI.Text>().Where(t => t.gameObject.activeInHierarchy && t.transform.parent != null && t.transform.parent.gameObject.name == "Toast").ToList();
        int hatLines = toasts.Count(t => t.text.Contains(Loc.Get("hat_flower")) || t.text.Contains(Loc.Get("hat_leaf")));
        if (hatLines != 1) throw new Exception("three hats at once should be one toast, got " + hatLines);
        var pill = FakeRuntime.All<UnityEngine.UI.Image>().FirstOrDefault(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Toast");
        if (SpriteFactory.Get("ui_bubble") != null && (pill == null || pill.sprite == null)) throw new Exception("toasts are not speech pills");
        PlayerPrefs.DeleteKey(RatRpg.Unity.UiRoot.GuideSeenKey);
        ui.StartGuide();
        FakeRuntime.Run(0.3f);
        if (!ui.GuideShowing) throw new Exception("no first-play guide bubble");
        ExpectText(Loc.Get("guide_party"), "guide bubble text");
        if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "GoalRing" && im.sprite != null)) throw new Exception("no goal ring over the signpost");
        Shot("desk_clear_1920_guide");
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.2f);
        if (ui.GuideShowing) throw new Exception("the guide stays after the menu opened");
        ui.SetPanelOpen(false, -1);
        ui.StartGuide();
        FakeRuntime.Run(0.2f);
        if (ui.GuideShowing) throw new Exception("the guide came back after it was seen");
    }

    // C's B plan for day and night: the meadow's bands at dawn, dusk and night, tinted world, lit windows, fireflies
    private static void DayAndNight()
    {
        var g = G;
        int stageBefore = g.S.Stage;
        var bldBefore = (int[])g.S.Buildings.Clone();
        g.S.Buildings[0] = 15; g.S.Buildings[1] = 5; g.S.Buildings[2] = 5; g.S.Buildings[3] = 15; // houses with windows
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1032;
        int zpb = BiomeDef.ZonesPerBiome;
        foreach (var (zone, name) in new[] { (1, "dawn"), (zpb * 2 / 3, "dusk"), (zpb, "night") })
        {
            g.S.Stage = (zone - 1) * Balance.StagesPerZone + 2;
            g.ResetCombat();
            FakeRuntime.Run(2f); // the tint eases in
            var phase = DayNight.PhaseOf("meadow", zone - 1, zpb);
            string band = DayNight.For("meadow", phase).BandSuffix;
            if (band != "" && PixelArt.Get("hd_far_meadow" + band) != null && !FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Far" && im.sprite != null && im.sprite.name.EndsWith(band)))
                throw new Exception("day/night: the far band is not the " + phase + " art");
            if (phase == DayPhase.Night)
            {
                if (PixelArt.Get("hd_critter_firefly0") != null && !FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Critter_firefly")) throw new Exception("day/night: no fireflies at night");
                if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Lit" && im.sprite != null)) throw new Exception("day/night: no lit windows at night");
                // any of them: the one being hit this very moment is red (the foremost comes first since F3b)
                if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(im => im.gameObject.activeInHierarchy && im.gameObject.name == "Sprite" && im.transform.parent != null && im.transform.parent.gameObject.name.StartsWith("Hero_") && im.color.b >= im.color.r && im.color.r < 1)) throw new Exception("day/night: heroes are not tinted for the night");
            }
            Shot("desk_clear_1920_" + name);
        }
        Array.Copy(bldBefore, g.S.Buildings, bldBefore.Length);
        g.S.Stage = stageBefore; g.ResetCombat();
        FakeRuntime.Run(0.3f);
    }

    // E-R2 / E13: the click silhouette — air passes, ground, fighters, dock and the open menu take clicks; a popup takes all
    private static void HitMaskCheck()
    {
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1032;
        FakeRuntime.Run(0.4f);
        var m = ui.Mask;
        if (m == null || RatRpg.Unity.HitMask.Current != m) throw new Exception("hit mask: not published");
        var c = new Vector3[4];
        Func<RectTransform, Vector2> mid = rt => { rt.GetWorldCorners(c); return new Vector2((c[0].x + c[2].x) / 2, (c[0].y + c[2].y) / 2); };
        if (m.Hits(960, 900)) throw new Exception("hit mask: the air over the strip takes clicks");
        if (!m.Hits(960, 10)) throw new Exception("hit mask: the ground does not take clicks");
        var hero = FakeRuntime.All<RectTransform>().First(r => r.gameObject.activeInHierarchy && r.gameObject.name.StartsWith("Hero_"));
        var h = mid(hero);
        if (!m.Hits((int)h.x, (int)h.y)) throw new Exception("hit mask: a hero does not take clicks");
        var dock = FakeRuntime.All<RatRpg.Unity.Dock>().First();
        var d = mid((RectTransform)dock.transform);
        if (!m.Hits((int)d.x, (int)d.y)) throw new Exception("hit mask: the dock does not take clicks");
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.2f);
        var menu = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Menu");
        var mm = mid(menu);
        if (!m.Hits((int)mm.x, (int)mm.y)) throw new Exception("hit mask: the open menu does not take clicks");
        ui.SetPanelOpen(false, -1);
        FakeRuntime.Run(0.2f);
        if (m.Hits((int)mm.x, (int)mm.y)) throw new Exception("hit mask: a closed menu still takes clicks");
        ui.AskClose();
        FakeRuntime.Run(0.1f);
        // 12-25: a popup takes its own box, not the desktop around it, and does not darken the screen
        if (m.Hits(20, 1000)) throw new Exception("hit mask: a popup takes the clicks of the whole desktop");
        var box = mid(FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Box" && r.parent.gameObject.name == "Popup"));
        if (!m.Hits((int)box.x, (int)box.y) || !ui.IsInteractiveAt(box)) throw new Exception("hit mask: a popup's box does not take clicks");
        if (FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "Popup").color.a > 0) throw new Exception("a popup darkens the whole desktop");
        FakeRuntime.Click(Loc.Get("cancel"));
        FakeRuntime.Run(0.2f);
        // E13: a shorter strip (margins) moves the world, not the window; the menu still floats anywhere
        bool runnerClear = ui.Runner.Transparent;
        ui.Runner.Transparent = true; // the platform's see-through mode: full canvas, the strip is the world rect
        Screen.width = 1920; Screen.height = 1032;
        PlayerPrefs.SetInt("strip_margin_l", 300); PlayerPrefs.SetInt("strip_margin_r", 200);
        FakeRuntime.Run(0.3f);
        var brt = FakeRuntime.All<RatRpg.Unity.BattleView>().First().transform as RectTransform;
        if (!ui.Runner.FullCanvas) throw new Exception("E13: no full canvas in see-through mode");
        brt.GetWorldCorners(c);
        if (Math.Abs(c[0].x - 300) > 1.5f || Math.Abs(c[2].x - (1920 - 200)) > 1.5f) throw new Exception("E13: the strip does not follow the world rect: " + c[0].x + ".." + c[2].x);
        if (Screen.width != 1920) throw new Exception("E13: the window changed size");
        Shot("desk_clear_1920_short_strip");
        PlayerPrefs.DeleteKey("strip_margin_l"); PlayerPrefs.DeleteKey("strip_margin_r");
        FakeRuntime.Run(0.3f);
        brt.GetWorldCorners(c);
        if (Math.Abs(c[0].x) > 1.5f) throw new Exception("E13: the strip did not come back to full width");
        ui.Runner.Transparent = runnerClear;
        FakeRuntime.Run(0.3f);
    }
}
