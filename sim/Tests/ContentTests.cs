using System.Collections.Generic;
using System;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class ContentTests
    {
        [Test] public static void Loc_AllEntriesHaveBothLanguages()
        {
            foreach (var kv in Loc.Entries)
            {
                A.Eq(2, kv.Value.Length, kv.Key);
                A.True(!string.IsNullOrWhiteSpace(kv.Value[0]) && !string.IsNullOrWhiteSpace(kv.Value[1]), "empty text for " + kv.Key);
                // placeholders must match between languages
                for (int i = 0; i < 5; i++)
                {
                    string ph = "{" + i + "}";
                    A.Eq(kv.Value[0].Contains(ph), kv.Value[1].Contains(ph), "placeholder " + ph + " mismatch in " + kv.Key);
                }
            }
        }

        [Test] public static void Loc_CoversAllContent()
        {
            foreach (var h in HeroDef.All) { A.True(Loc.Has("hero_" + h.Key), h.Key); A.True(Loc.Has("herodesc_" + h.Key), h.Key); }
            foreach (var b in BiomeDef.All)
            {
                A.True(Loc.Has("biome_" + b.Key), b.Key);
                foreach (var e in b.Enemies.Concat(new[] { b.Boss, b.Rare })) A.True(Loc.Has("enemy_" + e.Key), e.Key);
            }
            for (int i = 0; i < 5; i++) A.True(Loc.Has("rarity_" + i));
            for (int i = 0; i < 6; i++) A.True(Loc.Has("affix_" + i));
            for (int i = 1; i < 7; i++) A.True(Loc.Has("leg_" + i));
            for (int i = 0; i < Enums.BuildingCount; i++) { A.True(Loc.Has("bld_" + i)); A.True(Loc.Has("blddesc_" + i)); }
            for (int i = 0; i < Enums.TalentCount; i++) { A.True(Loc.Has("talent_" + i)); A.True(Loc.Has("talentdesc_" + i)); }
            foreach (var a in AchievementDef.All) A.True(!Loc.AchievementName(a).StartsWith("ach_"), a.Id);
        }

        [Test] public static void Loc_KoreanParticles_FollowTheName()
        {
            A.Eq("대왕 부엉이가 분노했다!", Loc.Josa("대왕 부엉이이(가) 분노했다!"));
            A.Eq("거미 여왕이 부하를 불렀다!", Loc.Josa("거미 여왕이(가) 부하를 불렀다!"));
            A.Eq("투석꾼 체리를 고용할 수 있어요!", Loc.Josa("투석꾼 체리을(를) 고용할 수 있어요!"));
            A.Eq("굴착병 도토를 고용", Loc.Josa("굴착병 도토을(를) 고용"));
            A.Eq("고양이 기사단장이 분노", Loc.Josa("고양이 기사단장이(가) 분노"));
            A.Eq("Owl이(가)", Loc.Josa("Owl이(가)"));
            Loc.Lang = "ko";
            A.True(!Loc.F("boss_enraged", Loc.EnemyName("great_owl")).Contains("("), Loc.F("boss_enraged", Loc.EnemyName("great_owl")));
        }

        [Test] public static void Loc_ItemNames_BothLanguages()
        {
            var r = new Rng(3);
            foreach (var lang in Loc.Languages)
            {
                Loc.Lang = lang;
                for (int i = 0; i < 100; i++)
                {
                    var it = ItemGen.Generate(r, i, 7, 1, i % 10 == 0);
                    A.True(Loc.ItemName(it).Length > 2);
                    A.True(!Loc.ItemDescription(it, 1.2).Contains("{"), "unformatted placeholder");
                }
            }
            Loc.Lang = "ko";
        }

        [Test] public static void Bosses_NamedOnBiomeFinale_ElitesElsewhere()
        {
            A.True(BiomeDef.IsNamedBossZone(BiomeDef.ZonesPerBiome));
            A.True(BiomeDef.IsNamedBossZone(Balance.FinalZone));
            A.True(!BiomeDef.IsNamedBossZone(1));
            Loc.Lang = "ko";
            A.Eq("우두머리 풍뎅이", Loc.EnemyName("elite:beetle"));
            Loc.Lang = "en";
            A.Eq("Elite Beetle", Loc.EnemyName("elite:beetle"));
            Loc.Lang = "ko";
            var g = Game.NewGame(1);
            g.S.Stage = Balance.StagesPerZone; g.S.MaxStage = g.S.Stage; g.ResetCombat();
            g.Tick(0.1);
            A.True(g.Enemies.Count == 1 && g.Enemies[0].Key.StartsWith("elite:") && g.Enemies[0].IsBoss, "zone 1 boss is an elite");
            A.True(PixelArt.Get("enemy_" + g.Enemies[0].SpriteKey) != null, "elite sprite");
        }

        [Test] public static void Bestiary_RecordsKills_AndSaves()
        {
            var g = Game.NewGame(12);
            g.RecordCombatEvents = false;
            bool discovered = false;
            for (int i = 0; i < 600; i++) { g.Tick(0.1); discovered |= g.Events.Exists(e => e.Type == GameEventType.NewSpecies); g.Events.Clear(); }
            A.True(discovered && g.S.Bestiary.Count > 0, "species discovered");
            foreach (var k in g.S.Bestiary.Keys) A.True(BiomeDef.IsKnownEnemy(k), k);
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(g.S.Bestiary.Count, back.Bestiary.Count);
            A.Eq(30, BiomeDef.EnemyKindCount); // 4 regulars + the boss + the golden runaway, in 5 biomes
        }

        [Test] public static void Hats_UnlockByAchievements_AndCycle()
        {
            var s = new GameState();
            A.Eq(0, Hats.UnlockedCount(s));
            A.Eq(-1, Hats.Next(s, -1), "nothing unlocked: stays none");
            for (int i = 0; i < 6; i++) s.Achievements.Add("a" + i);
            A.Eq(2, Hats.UnlockedCount(s));
            A.Eq(0, Hats.Next(s, -1)); A.Eq(1, Hats.Next(s, 0)); A.Eq(-1, Hats.Next(s, 1));
            s.EndingReached = true;
            A.True(Hats.IsUnlocked(s, Array.IndexOf(Hats.Keys, "crown")), "crown after ending");
            foreach (var k in Hats.Keys) { A.True(PixelArt.Get("prop_hat_" + k) != null, k); A.True(Loc.Has("hat_" + k), k); }
            // lap hats: one per lap after the ending
            int laurel = Array.IndexOf(Hats.Keys, "laurel"), horns = Array.IndexOf(Hats.Keys, "horns"), tiara = Array.IndexOf(Hats.Keys, "tiara");
            A.True(!Hats.IsUnlocked(s, laurel));
            s.BestStageEver = (Balance.FinalZone * 2 + 1) * Balance.StagesPerZone; // lap 2
            A.True(Hats.IsUnlocked(s, laurel) && Hats.IsUnlocked(s, horns) && !Hats.IsUnlocked(s, tiara), "laps 1-2 only");
            s.HeroHats[2] = 1;
            A.Eq(1, SaveCodec.Deserialize(SaveCodec.Serialize(s)).HeroHats[2]);
        }

        [Test] public static void PixelArt_AllSpritesValid()
        {
            foreach (var kv in PixelArt.All)
            {
                var s = kv.Value;
                A.True(s.Height > 0 && s.Width > 0, kv.Key);
                foreach (var row in s.Rows)
                {
                    A.Eq(s.Width, row.Length, kv.Key + " row width");
                    foreach (char c in row) A.True(s.Palette.ContainsKey(c), kv.Key + " missing palette " + c);
                }
            }
        }

        [Test] public static void PixelArt_CoversAllCharacters()
        {
            foreach (var h in HeroDef.All) A.True(PixelArt.Get("hero_" + h.Key) != null, h.Key);
            foreach (var b in BiomeDef.All)
                foreach (var e in b.Enemies.Concat(new[] { b.Boss, b.Rare })) A.True(PixelArt.Get("enemy_" + e.SpriteKey) != null, e.Key);
            foreach (var p in new[] { "cart", "crown", "acorn", "coin", "ore" }) A.True(PixelArt.Get("prop_" + p) != null, p);
        }

        [Test] public static void Goals_PointAtHireThenCheapestAwakening()
        {
            var g = Game.NewGame(8);
            var goal = Goals.Next(g);
            A.True(goal.TargetLevel == 1 && !g.S.IsHired(goal.Hero), "first goal is a hire");
            for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 30 + i;
            g.RefreshHeroStats(true);
            goal = Goals.Next(g);
            A.True(goal.TargetLevel == 50, "next awakening is Lv.50, got " + goal.TargetLevel);
            A.True(goal.Cost > 0 && goal.Cost < double.MaxValue);
            Loc.Lang = "ko"; A.True(Goals.Describe(g).Contains("각성"));
            Loc.Lang = "en"; A.True(Goals.Describe(g).Contains("awakens"));
        }

        [Test] public static void LegendaryToast_OnlyForANewPower()
        {
            var g = Game.NewGame(12);
            var rng = new Rng(3);
            var a = ItemGen.Generate(rng, 9001, 5, 0, false, Rarity.Legendary);
            g.Events.Clear();
            g.ReceiveItem(a);
            var e1 = g.Events.Single(e => e.Type == GameEventType.ItemDropped);
            A.Eq(2.0, e1.V);                    // the digger had no such power: celebrate
            A.True(e1.S.StartsWith("0:"), "names the hero who got it: " + e1.S);
            // a better legendary with the same power in the same slot: upgrade, but no fanfare
            var b = ItemGen.Generate(rng, 9002, 50, 0, false, Rarity.Legendary);
            b.Slot = a.Slot; b.Legendary = a.Legendary; b.Affixes.Clear(); b.Affixes.AddRange(a.Affixes); b.Affixes.Add(new Affix(AffixType.DmgPct, 0, 1.3)); // same zone, same numbers: better by an option
            b.MainRoll = a.MainRoll; b.Zone = 0;
            g.Events.Clear();
            g.ReceiveItem(b);
            A.Eq(1.0, g.Events.Single(e => e.Type == GameEventType.ItemDropped).V);
            A.Eq(1, g.S.LegendaryCodexCount());
            // the codex survives migration: the same power again on a fresh run is not "new"
            g.S.RunGoldEarned = 1e12; g.S.MaxStage = g.S.BestStageEver = 200;
            A.True(g.Prestige(), "migrated");
            var c = ItemGen.Generate(rng, 9003, 5, 0, false, Rarity.Legendary);
            c.Slot = a.Slot; c.Legendary = a.Legendary;
            g.Events.Clear();
            g.ReceiveItem(c);
            var ec = g.Events.Single(e => e.Type == GameEventType.ItemDropped);
            A.True(ec.V < 2, "already in the codex");
            var rt = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(1, rt.LegendaryCodexCount());
        }

        [Test] public static void PostEndingGoals_AchievementsAndHats()
        {
            var g = Game.NewGame(41);
            int feather = Array.IndexOf(Hats.Keys, "feather"), halo = Array.IndexOf(Hats.Keys, "halo");
            A.True(!Hats.IsUnlocked(g.S, feather) && !Hats.IsUnlocked(g.S, halo));
            g.S.BestStageEver = (Balance.FinalZone * 4 + 1) * Balance.StagesPerZone;
            for (int i = 0; i < HeroDef.Count; i++) g.S.LegendaryPowers[i] = 0x7E;
            A.Eq(24, g.S.LegendaryCodexCount());
            A.True(Hats.IsUnlocked(g.S, feather), "World's End feather");
            A.True(Hats.IsUnlocked(g.S, halo), "codex halo");
            for (int i = 0; i < 25; i++) g.Tick(0.1);
            foreach (var id in new[] { "lap_4", "codex_24" }) A.True(g.S.Achievements.Contains(id), "achievement " + id);
            foreach (var a in AchievementDef.All) { Loc.Lang = "ko"; A.True(Loc.AchievementName(a).Length > 0); }
        }

        [Test] public static void Enemies_HaveIdleAndAttackFrames_SameSize()
        {
            foreach (var e in BiomeDef.AllEnemies())
            {
                var idle = PixelArt.Get("enemy_" + e.SpriteKey);
                var atk = PixelArt.Get("enemy_" + e.SpriteKey + "_atk");
                A.True(idle != null && atk != null, "frames for " + e.SpriteKey);
                A.Eq(idle.Width, atk.Width, e.SpriteKey);
                A.Eq(idle.Height, atk.Height, e.SpriteKey);
            }
        }

        [Test] public static void HeroHurt_NamesTheAttacker()
        {
            var g = Game.NewGame(9);
            g.ResetCombat();
            for (int i = 0; i < 10 && g.Enemies.Count == 0; i++) g.Tick(0.05);
            foreach (var en in g.Enemies) en.Cooldown = 0;
            g.Events.Clear();
            g.Tick(0.05);
            var hits = g.Events.Where(x => x.Type == GameEventType.HeroHurt).ToList();
            A.True(hits.Count > 0, "someone attacked");
            foreach (var h in hits) A.True(g.Enemies.Any(en => en.SpawnId.ToString() == h.S), "attacker id " + h.S);
        }

        [Test] public static void Quips_BiomeHeroLines_AndBossLines_Exist()
        {
            foreach (var b in BiomeDef.All)
            {
                foreach (var h in HeroDef.All) A.True(Loc.Has("quip_idle_" + b.Key + "_" + h.Key), b.Key + "/" + h.Key);
                A.True(Loc.Has("bossline_" + b.Boss.SpriteKey), "boss line " + b.Boss.Key);
                foreach (var e in b.Enemies.Concat(new[] { b.Boss, b.Rare })) A.True(Loc.Has("enemylore_" + e.Key), "lore " + e.Key);
            }
        }

        [Test] public static void Quips_FitTheBubble()
        {
            // the bubble is at most 220px: ~16 Korean or ~30 Latin characters per line
            foreach (var kv in Loc.Entries)
            {
                if (kv.Key.StartsWith("enemylore_")) { A.True(kv.Value[0].Length <= 40 && kv.Value[1].Length <= 72, kv.Key + " lore too long"); continue; }
                if (!kv.Key.StartsWith("quip_") && !kv.Key.StartsWith("bossline_")) continue;
                foreach (var line in kv.Value[0].Split('|')) A.True(line.Length <= 16, kv.Key + " ko too long: " + line);
                foreach (var line in kv.Value[1].Split('|')) A.True(line.Length <= 30, kv.Key + " en too long: " + line);
            }
        }

        [Test] public static void Text_KeepsTheTeahousePremise()
        {
            // 12-25 concept (notes/concept.md): the burrow became the attic teahouse; the old words must not drift back in.
            // "굴" also sits inside innocent words (개굴 = croak, 굴러 = rolling), so it only counts as a word of its own.
            var old = new System.Text.RegularExpressions.Regex("(^|[^가-힣])굴($|[^가-힣]|[은을이의로에도과])|굴착|땅굴|쥐굴|캠프");
            foreach (var kv in Loc.Entries)
            {
                A.True(!old.IsMatch(kv.Value[0]), kv.Key + " ko is back in the burrow: " + kv.Value[0]);
                A.True(kv.Value[1].IndexOf("burrow", StringComparison.OrdinalIgnoreCase) < 0, kv.Key + " en is back in the burrow: " + kv.Value[1]);
            }
        }

        [Test] public static void LapHat_AnnouncedWhenLapReached_CrownEventPointsAtCrown()
        {
            var g = Game.NewGame(12);
            g.CheckAchievements(); // a running game has checked before
            g.S.BestStageEver = (Balance.FinalZone + 1) * Balance.StagesPerZone; // into lap 1, between checks
            g.Events.Clear();
            g.CheckAchievements();
            A.True(g.Events.Any(e => e.Type == GameEventType.HatUnlocked && e.S == "laurel" && Hats.Keys[e.A] == "laurel"), "laurel announced");
            g.Events.Clear();
            g.CheckAchievements();
            A.True(!g.Events.Any(e => e.Type == GameEventType.HatUnlocked), "announced once");
            // the ending's crown event must name the crown's own slot
            var g2 = Game.NewGame(13);
            g2.S.Stage = g2.S.MaxStage = Balance.FinalZone * Balance.StagesPerZone;
            for (int i = 0; i < HeroDef.Count; i++) g2.S.HeroLevels[i] = 100000;
            g2.RefreshHeroStats(true);
            g2.ResetCombat();
            for (int i = 0; i < 400 && !g2.S.EndingReached; i++) g2.Tick(0.05);
            A.True(g2.S.EndingReached, "ending reached");
            var crown = g2.Events.First(e => e.Type == GameEventType.HatUnlocked && e.S == "crown");
            A.Eq("crown", Hats.Keys[crown.A]);
            A.Eq(1, g2.Events.Count(e => e.Type == GameEventType.HatUnlocked && e.S == "crown"));
        }

        [Test] public static void Heroes_HaveHappyAndHurtPortraits()
        {
            foreach (var h in HeroDef.All)
            {
                var idle = PixelArt.Get("hero_" + h.Key);
                foreach (var face in new[] { "_happy", "_hurt" })
                {
                    var f = PixelArt.Get("hero_" + h.Key + face);
                    A.True(f != null, h.Key + face);
                    A.Eq(idle.Width, f.Width); A.Eq(idle.Height, f.Height);
                }
            }
        }

        [Test] public static void NamedBosses_HaveTheirOwnAttackPose()
        {
            foreach (var b in BiomeDef.All)
            {
                var boss = PixelArt.Get("enemy_" + b.Boss.SpriteKey + "_atk");
                // a minion with the same body shape shares the generic pose; the boss must not
                foreach (var e in b.Enemies.Concat(BiomeDef.All.SelectMany(x => x.Enemies)))
                {
                    var m = PixelArt.Get("enemy_" + e.SpriteKey + "_atk");
                    A.True(string.Join("", boss.Rows) != string.Join("", m.Rows), b.Boss.Key + " shares a pose with " + e.Key);
                }
            }
        }

        [Test] public static void BossSizedPictures_AreTwiceTheMinionSprite()
        {
            // a zone's boss is a minion drawn twice as big: "hd_enemy_<key>" has twice the pixels so the view can draw it
            // at half the units (same box on screen, pixels as fine as the party's). The golden runaways are never bosses.
            foreach (var b in BiomeDef.All)
                foreach (var e in b.Enemies.Concat(new[] { b.Boss }))
                {
                    var small = PixelArt.Get("enemy_" + e.SpriteKey);
                    foreach (var suffix in new[] { "", "_atk" })
                    {
                        var big = PixelArt.Get("hd_enemy_" + e.SpriteKey + suffix);
                        A.True(big != null, "hd_enemy_" + e.SpriteKey + suffix);
                        A.Eq(small.Width * 2, big.Width, e.SpriteKey + suffix);
                        A.Eq(small.Height * 2, big.Height, e.SpriteKey + suffix);
                        for (int lap = 1; lap <= 4; lap++)
                        {
                            var tint = PixelArt.Get("hd_enemy_" + e.SpriteKey + suffix + "@lap" + lap);
                            A.True(tint != null && tint != big, e.SpriteKey + suffix + " lap " + lap);
                            A.Eq(string.Join("", big.Rows), string.Join("", tint.Rows));
                            A.True(tint.Palette['a'] != big.Palette['a'], "body re-tinted " + e.SpriteKey);
                            // the same lap colour as the minion's, so an elite and its minions match
                            A.Eq(PixelArt.Get("enemy_" + e.SpriteKey + "@lap" + lap).Palette['a'], tint.Palette['a']);
                            A.Eq(big.Palette['k'], tint.Palette['k']);
                        }
                    }
                    A.True(string.Join("", PixelArt.Get("hd_enemy_" + e.SpriteKey).Rows) != string.Join("", PixelArt.Get("hd_enemy_" + e.SpriteKey + "_atk").Rows), e.SpriteKey + " strikes");
                }
            foreach (var b in BiomeDef.All) A.True(PixelArt.Get("hd_enemy_" + b.Rare.SpriteKey) == null, "no boss-sized runaway");
        }

        [Test] public static void LapVariants_RetintBodyOnly()
        {
            foreach (var e in BiomeDef.AllEnemies())
                for (int lap = 1; lap <= 4; lap++)
                    foreach (var suffix in new[] { "", "_atk" })
                    {
                        var plain = PixelArt.Get("enemy_" + e.SpriteKey + suffix);
                        var tint = PixelArt.Get("enemy_" + e.SpriteKey + suffix + "@lap" + lap);
                        A.True(tint != null && tint != plain, e.Key + suffix + " lap " + lap);
                        A.Eq(string.Join("", plain.Rows), string.Join("", tint.Rows));
                        A.True(tint.Palette['a'] != plain.Palette['a'], "body re-tinted " + e.Key);
                        A.Eq(plain.Palette['k'], tint.Palette['k']);
                        A.True(PixelArt.Get("enemy_" + e.SpriteKey + suffix + "@lap" + lap) == tint, "cached");
                    }
            A.True(PixelArt.Get("enemy_beetle@lap0") == PixelArt.Get("enemy_beetle"), "lap 0 is plain");
            A.True(PixelArt.Get("prop_coin@lap2") == PixelArt.Get("prop_coin"), "non-enemies stay plain");
            A.True(PixelArt.Get("enemy_beetle@lapX") == null && PixelArt.Get("nope@lap1") == null);
            // each lap has its own look
            var bodies = Enumerable.Range(1, 4).Select(l => PixelArt.Get("enemy_slug@lap" + l).Palette['a']).Distinct().Count();
            A.Eq(4, bodies);
        }

        [Test] public static void Achievements_HaveFlavourTitles()
        {
            foreach (var lang in Loc.Languages)
            {
                Loc.Lang = lang;
                foreach (var a in AchievementDef.All)
                {
                    var t = Loc.AchievementTitle(a);
                    A.True(t != null && t.Length <= (lang == "ko" ? 8 : 20), a.Id + " title " + t);
                    A.True(Loc.AchievementFull(a).StartsWith(t) && Loc.AchievementFull(a).EndsWith(Loc.AchievementName(a)), a.Id);
                }
            }
            Loc.Lang = "ko";
            A.Eq("첫 발걸음 · 지역 2 도달", Loc.AchievementFull("zone_2"));
        }

        static double Lum(string hex)
        {
            int v = Convert.ToInt32(hex, 16);
            return (0.2126 * ((v >> 16) & 255) + 0.7152 * ((v >> 8) & 255) + 0.0722 * (v & 255)) / 255.0;
        }

        [Test] public static void Silhouettes_HaveDarkEdges_ForAnyWallpaper()
        {
            // transparent window: a light pixel touching the outside would vanish on a white desktop
            foreach (var ps in PixelArt.All.Values.ToList())
            {
                bool hat = ps.Name.StartsWith("prop_hat_");
                if (!(hat || ps.Name.StartsWith("hero_") || ps.Name.StartsWith("enemy_") || ps.Name.StartsWith("icon_") || ps.Name.StartsWith("cue_") || ps.Name.StartsWith("pup")) || ps.Name.Contains("@")) continue;
                for (int y = 0; y < ps.Height; y++)
                    for (int x = 0; x < ps.Width; x++)
                    {
                        var c = ps.Palette[ps.Rows[y][x]];
                        if (c == null || Lum(c) <= 0.45) continue;
                        if (hat && y == ps.Height - 1) continue; // rests on the hero's head
                        bool outside = false;
                        foreach (var d in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            int nx = x + d.Item1, ny = y + d.Item2;
                            if (nx < 0 || ny < 0 || nx >= ps.Width || ny >= ps.Height) { if (ny < ps.Height) outside = true; continue; } // bottom edge = ground
                            if (ps.Palette[ps.Rows[ny][nx]] == null) outside = true;
                        }
                        A.True(!outside, ps.Name + " light edge at " + x + "," + y);
                    }
            }
        }

        [Test] public static void GroundStrips_TileAndFade()
        {
            foreach (var b in BiomeDef.All)
            {
                var g = PixelArt.Get("ground_" + b.Key);
                A.True(g != null, "ground " + b.Key);
                A.Eq(32, g.Width); A.Eq(48, g.Height); // hero pixel density: the view stretches it to 48x72 units
                for (int x = 0; x < g.Width; x++)
                {
                    A.True(g.Palette[g.Rows[8][x]] != null, b.Key + " surface row is solid");
                    A.True(g.Palette[g.Rows[20][x]] != null, b.Key + " soil is solid");
                }
                int lastRowSolid = g.Rows[g.Height - 1].Count(ch => g.Palette[ch] != null);
                A.True(lastRowSolid <= 4, b.Key + " fades out at the bottom");
            }
        }

        [Test] public static void MiniModeIcons_Exist()
        {
            foreach (var k in new[] { "gold", "ore", "acorn", "tab_party", "tab_gear", "tab_village", "tab_migrate", "tab_records", "tab_settings",
                                      "expand", "collapse", "minimize", "close", "pin", "drag" })
            {
                var ic = PixelArt.Get("icon_" + k);
                A.True(ic != null, "icon_" + k);
                A.Eq(12, ic.Width); A.Eq(12, ic.Height);
            }
        }

        [Test] public static void GlanceCues_Exist()
        {
            foreach (var k in new[] { "sparkle_0", "sparkle_1", "sparkle_2", "arrow_down", "arrow_up", "badge" })
                A.True(PixelArt.Get("cue_" + k) != null, "cue_" + k);
            // the twinkle frames share a size so they can swap in place
            A.Eq(PixelArt.Get("cue_sparkle_0").Width, PixelArt.Get("cue_sparkle_2").Width);
        }

        [Test] public static void LostPup_FramesSwapInPlace_AndAreSmallerThanHeroes()
        {
            var idle = PixelArt.Get("pup");
            var hero = PixelArt.Get("hero_digger");
            A.True(idle != null && idle.Height < hero.Height && idle.Width < hero.Width, "a baby is smaller");
            foreach (var k in new[] { "pup_walk0", "pup_walk1", "pup_look" })
            {
                var f = PixelArt.Get(k);
                A.True(f != null, k);
                A.Eq(idle.Width, f.Width); A.Eq(idle.Height, f.Height);
            }
        }

        [Test] public static void PixelFont_ShipsWithItsLicense()
        {
            // Galmuri (OFL-1.1): the licence must travel with the font files
            string dir = null; // the tests run from sim/, the repo root or bin/ — walk up to the repo
            foreach (var start in new[] { System.IO.Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                for (var d = new System.IO.DirectoryInfo(start); d != null && dir == null; d = d.Parent)
                {
                    string c = System.IO.Path.Combine(d.FullName, "RatRpg", "Assets", "Resources", "Fonts");
                    if (System.IO.Directory.Exists(c)) dir = c;
                }
            A.True(dir != null, "Resources/Fonts found");
            foreach (var f in new[] { "Galmuri11.ttf", "Galmuri9.ttf", "Galmuri-OFL.txt" })
                A.True(System.IO.File.Exists(System.IO.Path.Combine(dir, f)), f);
            A.True(System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "Galmuri-OFL.txt")).Contains("SIL Open Font License"), "OFL text");
        }

        [Test] public static void Dock_KeepsBsLayout_AtDoubleResolution()
        {
            // B's dock layout (78x44 placeholder px, from the bottom-left: WorldArt.DockBoard / DockDoor / DockSign) doubled:
            // the money sign stays light for dark text. 12-26: 88 rows, the sign 8 px higher (DockSign.y 31), clear of the lid knob
            var d = PixelArt.Get("hd_dock");
            A.True(d != null, "hd_dock");
            A.Eq(156, d.Width); A.Eq(88, d.Height);
            Func<int, int, double> lumAt = (x, yFromBottom) => Lum(d.Palette[d.Rows[d.Height - 1 - yFromBottom][x]] ?? "000000");
            A.True(lumAt((38 + 17) * 2, (31 + 4) * 2) > 0.7, "money sign is light");
            string knob = d.Palette[d.Rows[29][109]];                // the lid knob, 3 rows under the sign's lower edge (rows 0..26)
            A.True(knob != null && Lum(knob) < 0.5, "the teapot's lid knob shows under the sign");
            var lit = PixelArt.Get("lit_hd_dock");
            A.True(lit != null && lit.Width == d.Width && lit.Height == d.Height, "the night lights are the dock's size");
            A.True(d.Palette[d.Rows[d.Height - 1 - 4][(49 + 6) * 2]] != null, "door is drawn");
            A.True(d.Palette[d.Rows[d.Height - 1 - (13 + 10) * 2][(1 + 14) * 2]] != null, "board is drawn");
            // pressed / menu-open state: same size, only the door cell (x 49..60, y 0..13, doubled) changes
            var o = PixelArt.Get("hd_dock_open");
            A.True(o != null, "hd_dock_open");
            A.Eq(d.Width, o.Width); A.Eq(d.Height, o.Height);
            int changed = 0;
            for (int y = 0; y < d.Height; y++)
                for (int x = 0; x < d.Width; x++)
                {
                    if (d.Palette[d.Rows[y][x]] == o.Palette[o.Rows[y][x]]) continue;
                    changed++;
                    int yb = d.Height - 1 - y;
                    A.True(x >= 49 * 2 - 6 && x < 61 * 2 + 6 && yb < 14 * 2 + 4, "open door stays in the door cell at " + x + "," + y);
                }
            A.True(changed > 40, "door visibly opens");
        }

        [Test] public static void FarBands_HaveNoRuledTop_AndTileWithoutAStep()
        {
            // 12-26, see-through mode on a real desktop: the sewer's far band was one wall with a straight top and stood there
            // like a pane of glass; the other biomes' clouds touched into a belt with an even top. A band must not keep one
            // height: no row holds the top of more than a fifth of the columns, no flat run is longer than 32 columns, and
            // where the picture repeats (column 0 after the last one) the top does not jump.
            foreach (var b in BiomeDef.All)
            {
                var p = PixelArt.Get("hd_far_" + b.Key);
                A.True(p != null, "hd_far_" + b.Key);
                var top = new int[p.Width];
                for (int x = 0; x < p.Width; x++) { int y = 0; while (y < p.Height && p.Palette[p.Rows[y][x]] == null) y++; top[x] = y; }
                var perRow = new int[p.Height + 1]; int run = 1, longest = 1;
                for (int x = 0; x < p.Width; x++)
                {
                    perRow[top[x]]++;
                    run = x > 0 && top[x] == top[x - 1] && top[x] < p.Height ? run + 1 : 1;
                    if (run > longest) longest = run;
                }
                for (int y = 0; y < p.Height; y++) A.True(perRow[y] * 5 <= p.Width, b.Key + ": row " + y + " is the top of " + perRow[y] + " columns, a ruled line");
                A.True(longest <= 32, b.Key + ": the top stays flat for " + longest + " columns");
                A.True(Math.Abs(top[0] - top[p.Width - 1]) <= 3, b.Key + ": the top jumps where the band repeats (" + top[p.Width - 1] + " -> " + top[0] + ")");
            }
        }

        [Test] public static void GroundEnds_ContinueTheTile_AndBreakOffRagged()
        {
            // 12-26 (B1's UI-09): ground_<biome>_end, the right end of the ground in the tile's own box (the view draws it where
            // the last tile was and mirrors it for the left end). Its inner edge is the tile's, so no seam; its outer edge is
            // not a ruled line: the turf hangs over a face that runs back, and both outer columns are mostly air.
            foreach (var b in BiomeDef.All)
            {
                var g = PixelArt.Get("ground_" + b.Key); var e = PixelArt.Get("ground_" + b.Key + "_end");
                A.True(e != null, "ground_" + b.Key + "_end");
                A.Eq(g.Width, e.Width); A.Eq(g.Height, e.Height);
                for (int y = 6; y < 32; y++) A.Eq(g.Palette[g.Rows[y][0]], e.Palette[e.Rows[y][0]]);       // joins the tile to its left
                A.True(e.Palette[e.Rows[2][0]] != null && e.Palette[e.Rows[0][0]] == null, b.Key + ": the mound starts about where the grass line's bumps are");
                var last = new int[32]; int air30 = 0, air31 = 0;
                for (int y = 0; y < 32; y++)                     // the rows the strip shows (the rest is under its bottom edge)
                {
                    last[y] = -1;
                    for (int x = 0; x < e.Width; x++) if (e.Palette[e.Rows[y][x]] != null) last[y] = x;
                    if (e.Palette[e.Rows[y][30]] == null) air30++;
                    if (e.Palette[e.Rows[y][31]] == null) air31++;
                }
                A.True(air31 >= 28 && air30 >= 20, b.Key + ": the end is a wall (" + air30 + ", " + air31 + " clear rows in the last two columns)");
                A.True(last[8] >= 28 && last[8] - last[24] >= 4, b.Key + ": the turf does not hang over the face (" + last[8] + " over " + last[24] + ")");
                var ends = new HashSet<int>(); for (int y = 12; y < 29; y++) ends.Add(last[y]);
                A.True(ends.Count >= 3, b.Key + ": the broken face is a straight line");
            }
        }

        [Test] public static void StripEnds_OnePieceABiome_StandsInFrontOfTheCut()
        {
            // 12-26: hd_end_<biome>, something to stand where the strip ends, instead of the ground's own broken end above, when the
            // far band's cut is to be hidden too (the view places it; mirrored for the other end). 40x64,
            // resting on the strip's bottom edge, feet line 24 rows up. The layers behind may start anywhere in columns 15..24:
            // there the piece is solid from the bottom up past the ground slab and the grass bumps (36 rows), and taller than both.
            foreach (var b in BiomeDef.All)
            {
                var p = PixelArt.Get("hd_end_" + b.Key);
                A.True(p != null, "hd_end_" + b.Key);
                A.Eq(40, p.Width); A.Eq(64, p.Height);
                Func<int, int, bool> ink = (x, yFromBottom) => p.Palette[p.Rows[p.Height - 1 - yFromBottom][x]] != null;
                for (int x = 15; x <= 24; x++)
                    for (int y = 0; y < 36; y++) A.True(ink(x, y), b.Key + ": a hole at column " + x + ", " + y + " rows up - the cut would show through");
                int height = 0;
                for (int y = 0; y < p.Height; y++) for (int x = 0; x < p.Width; x++) if (ink(x, y)) height = y + 1;
                A.True(height >= 46, b.Key + ": only " + height + " rows tall, the far band's cut stays in view");
                bool leftClear = false, rightClear = false;       // not a box itself: both sides leave air somewhere below the top
                for (int y = 0; y < height; y++) { leftClear |= !ink(0, y) && !ink(1, y); rightClear |= !ink(p.Width - 1, y) && !ink(p.Width - 2, y); }
                A.True(leftClear && rightClear, b.Key + ": the piece fills its box to the edge");
            }
        }

        [Test] public static void Motion_FramesSwapInPlace()
        {
            // R5: every animation frame has the size of the frame it alternates with
            foreach (var h in HeroDef.All)
                foreach (var tail in new[] { "", "_bare" })
                {
                    var idle = PixelArt.Get("hero_" + h.Key + tail);
                    foreach (var f in new[] { "_breathe", "_walk0", "_walk1", "_walk2", "_walk3" })
                    {
                        var p = PixelArt.Get("hero_" + h.Key + f + tail);
                        A.True(p != null, h.Key + f + tail);
                        A.Eq(idle.Width, p.Width); A.Eq(idle.Height, p.Height);
                    }
                }
            for (int i = 1; i < 3; i++) A.Eq(PixelArt.Get("hd_fx_smoke0").Width, PixelArt.Get("hd_fx_smoke" + i).Width);
            foreach (var d in new[] { "grass", "flower", "fern", "clover" })
                A.Eq(PixelArt.Get("hd_prop_deco_" + d).Width, PixelArt.Get("hd_prop_deco_" + d + "_b").Width);
            foreach (var k in new[] { "butterfly", "bird", "snail" })
                A.Eq(PixelArt.Get("hd_critter_" + k + "0").Height, PixelArt.Get("hd_critter_" + k + "1").Height);
        }

        [Test] public static void LootArt_AndKeywordText_Fit()
        {
            // L1/L2 art: a badge per tag (12 and 24), a wooden chest per grade, slot icons, rarity frames
            foreach (KeywordTag t in Enum.GetValues(typeof(KeywordTag)))
            {
                string k = t.ToString().ToLowerInvariant();
                A.Eq(12, PixelArt.Get("icon_tag_" + k).Width); A.Eq(24, PixelArt.Get("icon_tag_" + k + "_24").Width);
                A.True(Loc.Has("tag_" + (int)t), "tag name " + k);
            }
            for (int g = 0; g < 3; g++) { A.True(PixelArt.Get("chest_" + g + "_closed") != null && PixelArt.Get("chest_" + g + "_open") != null, "chest " + g); }
            foreach (ItemSlot sl in Enum.GetValues(typeof(ItemSlot))) A.True(PixelArt.Get("icon_slot_" + sl.ToString().ToLowerInvariant()) != null, "slot " + sl);
            foreach (Rarity r in Enum.GetValues(typeof(Rarity))) A.True(PixelArt.Get("frame_item_" + (int)r) != null, "frame " + r);
            A.True(PixelArt.Get("frame_item_keyword") != null);
            // L3: keyword names <= 12 Korean chars, one-line descriptions
            foreach (var kv in Loc.Entries)
            {
                if (kv.Key.StartsWith("kw_")) A.True(kv.Value[0].Length <= 12, kv.Key + " name too long");
                if (kv.Key.StartsWith("kwd_") || (kv.Key.StartsWith("tag_") && kv.Key.Count(ch => ch == '_') == 2))
                    A.True(kv.Value[0].Length <= 36 && kv.Value[1].Length <= 72, kv.Key + " line too long: " + kv.Value[0]);
            }
        }

        [Test] public static void UiMaterial_NineSlices_AreSquareEnoughToSlice()
        {
            // R6 style A: every 9-slice piece leaves a middle to stretch (border*2 < size), action icons fit their 24x24 box
            var border = new Dictionary<string, int> { { "ui_frame", 8 }, { "ui_title", 6 }, { "ui_tab_on", 4 }, { "ui_tab_off", 4 }, { "ui_card", 4 }, { "ui_button", 4 }, { "ui_bubble", 4 } };
            foreach (var kv in border)
            {
                var p = PixelArt.Get(kv.Key);
                A.True(p != null, kv.Key);
                A.True(p.Width > kv.Value * 2 && p.Height > kv.Value * 2, kv.Key + " has a middle");
            }
            A.True(PixelArt.Get("ui_bubble_tail") != null);
            foreach (var k in new[] { "skill0", "skill1", "push_on", "push_off" }) { var a = PixelArt.Get("hd_act_" + k); A.Eq(24, a.Width); A.Eq(24, a.Height); }
        }

        [Test] public static void DayNight_BandsLightsAndPhases()
        {
            // style B: every biome has a re-painted far/mid band per phase, same size as the day band
            foreach (var b in BiomeDef.All)
                foreach (var layer in new[] { "far", "mid" })
                {
                    var day = PixelArt.Get("hd_" + layer + "_" + b.Key);
                    foreach (var ph in new[] { DayPhase.Dawn, DayPhase.Dusk, DayPhase.Night })
                    {
                        string suf = DayNight.For("meadow", ph).BandSuffix;
                        var p = PixelArt.Get("hd_" + layer + "_" + b.Key + suf);
                        A.True(p != null, b.Key + layer + suf);
                        A.Eq(day.Width, p.Width); A.Eq(day.Height, p.Height);
                    }
                }
            // lit overlays line up with their sprite and only add light where the sprite has pixels nearby
            int lits = 0;
            foreach (var kv in PixelArt.All)
            {
                if (!kv.Key.StartsWith("lit_")) continue;
                lits++;
                var src = PixelArt.Get(kv.Key.Substring(4));
                A.True(src != null, kv.Key);
                A.Eq(src.Width, kv.Value.Width); A.Eq(src.Height, kv.Value.Height);
            }
            A.True(lits >= 12, "houses, digger lamp and ember frames have lights");
            A.True(PixelArt.Get("lit_hero_embermage") != null && PixelArt.Get("lit_hd_house_0_2") != null); // the lantern (the keeper carries a tray, not a lamp)
            A.True(PixelArt.Get("hd_critter_firefly0") != null && PixelArt.Get("hd_critter_firefly1") != null);
            // a biome goes dawn -> night in order; sewer never gets a sky, owl tower is always night
            int n = BiomeDef.ZonesPerBiome;
            A.Eq(DayPhase.Dawn, DayNight.PhaseOf("meadow", 0, n));
            A.Eq(n > 1 ? DayPhase.Night : DayPhase.Day, DayNight.PhaseOf("meadow", n - 1, n));
            for (int k = 1; k < n; k++) A.True(DayNight.PhaseOf("meadow", k, n) >= DayNight.PhaseOf("meadow", k - 1, n));
            A.Eq(DayPhase.Day, DayNight.PhaseOf("sewer", n - 1, n));
            A.Eq(DayPhase.Night, DayNight.PhaseOf("owltower", 0, n));
            foreach (DayPhase ph in System.Enum.GetValues(typeof(DayPhase)))
            {
                var l = DayNight.For("meadow", ph);
                A.Eq(6, l.World.Length); A.Eq(6, l.Hero.Length);
                A.True(l.Lit >= 0 && l.Lit <= 1);
            }
        }

        [Test] public static void PixelArt_HoldsExactlyWhatArtPyDrew()
        {
            // 12-26: PixelArt.cs keeps every row once (R) and a sprite lists row numbers (3.2MB -> 1.2MB). The sprites the
            // game holds must still be, to the byte, what tools/art.py drew: the sha256 over every sprite's name, palette
            // and rows is written into the file by art.py (from the pictures, before they are split into the row table)
            // and recomputed here from PixelArt.All. tools/pixelart_read.py computes the same number from a PixelArt.cs
            // of either form, which is how the row-table file was shown to equal the old one-literal-per-row file.
            var names = PixelArt.All.Keys.Where(n => n.IndexOf("@lap") < 0).ToList(); // lap re-tints are made on demand (PixelArt.Get)
            names.Sort(string.CompareOrdinal);
            A.Eq(PixelArt.SpriteCount, names.Count);
            var sb = new System.Text.StringBuilder();
            foreach (var n in names)
            {
                var sp = PixelArt.All[n];
                A.Eq(n, sp.Name);
                var keys = sp.Palette.Keys.ToList(); keys.Sort();
                var used = new HashSet<char>(sp.Rows.SelectMany(r => r));
                A.True(used.SetEquals(keys), n + ": the palette lists exactly the letters its rows use");
                foreach (var r in sp.Rows) A.Eq(sp.Rows[0].Length, r.Length);
                sb.Append(n).Append('\n').Append(string.Join(",", keys.Select(k => k + "=" + (sp.Palette[k] ?? "null")))).Append('\n');
                sb.Append(string.Join("\n", sp.Rows)).Append("\n\n");
            }
            string hex;
            using (var sha = System.Security.Cryptography.SHA256.Create())
                hex = string.Concat(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).Select(x => x.ToString("x2")));
            A.Eq(PixelArt.Fingerprint, hex);
        }

        [Test] public static void TraitIcons_OnePerQuirk_InBothSizes_EachItsOwnShapeAndColour()
        {
            // backlog F2 (12-26): icon_trait_<n> 12x12 and icon_trait_<n>_24 24x24, n = the MemberTrait number (the tag badges' sizes).
            // A quirk must not be taken for another one: every drawing differs, and so does the colour it is mostly made of.
            var shapes = new HashSet<string>(); var mains = new Dictionary<string, MemberTrait>();
            foreach (MemberTrait t in Enum.GetValues(typeof(MemberTrait)))
            {
                var small = PixelArt.Get("icon_trait_" + (int)t); var big = PixelArt.Get("icon_trait_" + (int)t + "_24");
                if (t == MemberTrait.None) { A.True(small == null && big == null, "no quirk, no icon"); continue; }
                A.True(small != null && big != null, "icon for " + t);
                A.Eq(12, small.Width); A.Eq(12, small.Height); A.Eq(24, big.Width); A.Eq(24, big.Height);
                A.True(Loc.Has(MemberDef.TraitLocKey(t)), "a name to go with it");
                foreach (var sp in new[] { small, big })
                {
                    var count = new Dictionary<string, int>(); int ink = 0, filled = 0;
                    foreach (var row in sp.Rows)
                        foreach (char ch in row)
                        {
                            string c = sp.Palette[ch];
                            if (c == null) continue;
                            filled++;
                            if (c == "3a2420") { ink++; continue; }
                            int had; count.TryGetValue(c, out had); count[c] = had + 1;
                        }
                    A.True(ink >= sp.Width && filled >= sp.Width * sp.Height / 4, sp.Name + " is outlined and fills its cell (" + filled + " px)");
                    for (int x = 0; x < sp.Width; x++) A.True(sp.Palette[sp.Rows[0][x]] == null || sp.Palette[sp.Rows[0][x]] == "3a2420", sp.Name + ": nothing but outline on the top edge");
                    if (sp == small)
                    {
                        string main = count.OrderByDescending(kv => kv.Value).First().Key;
                        A.True(!mains.ContainsKey(main), t + " is mostly the same colour as " + (mains.ContainsKey(main) ? mains[main].ToString() : "") + " (" + main + ")");
                        mains[main] = t;
                        A.True(shapes.Add(string.Join("|", sp.Rows.Select(r => new string(r.Select(ch => sp.Palette[ch] == null ? '.' : '#').ToArray())))), t + " has another quirk's silhouette");
                    }
                }
            }
            A.Eq(MemberDef.TraitCount - 1, shapes.Count);
            // the tag badges they sit next to are the same two sizes
            var tag = PixelArt.Get("icon_tag_cheese"); var tag24 = PixelArt.Get("icon_tag_cheese_24");
            A.True(tag != null && tag24 != null && tag.Width == 12 && tag24.Width == 24, "tag badge sizes");
        }

        // ---- 12-26 hair styles and outfit colours for the teahouse rats (backlog F1; tools/hero_styles.py, Core/MemberLook)

        private static Member Rat(HeroClass c, int look) { return new Member { Id = 7, Class = c, NameIndex = 3, Look = look }; }

        [Test] public static void HairStyles_EveryFrameOfEveryStyleIsDrawn()
        {
            foreach (var h in HeroDef.All)
            {
                int styles = MemberLook.StylesOf(h.Class);
                A.True(styles >= 3, h.Key + " has the founder's hair and at least two more styles, found " + styles);
                var frames = PixelArt.All.Keys.Where(k => k.StartsWith("hero_" + h.Key) && !k.Contains("~")).ToList();
                A.True(frames.Count >= 28, h.Key + " frames: " + frames.Count);
                for (int n = 1; n < styles; n++)
                {
                    foreach (var f in frames)
                    {
                        var own = PixelArt.Get(f); var st = PixelArt.Get(f + "~s" + n);
                        A.True(st != null, f + "~s" + n + " is missing: that frame would fall back to the founder's hair");
                        A.Eq(own.Width, st.Width); A.Eq(own.Height, st.Height);
                    }
                    // the hair really is another shape, and the feet stand where the founder's do (same rows at the bottom)
                    var a = PixelArt.Get("hero_" + h.Key); var b = PixelArt.Get("hero_" + h.Key + "~s" + n);
                    int differ = 0;
                    for (int y = 0; y < a.Height; y++)
                        for (int x = 0; x < a.Width; x++)
                            if (a.Palette[a.Rows[y][x]] != b.Palette[b.Rows[y][x]]) differ++;
                    A.True(differ >= 40, h.Key + " style " + n + " differs from the founder in only " + differ + " pixels");
                    for (int y = a.Height - 6; y < a.Height; y++)
                        for (int x = 0; x < a.Width; x++)
                            A.True(a.Palette[a.Rows[y][x]] == b.Palette[b.Rows[y][x]], h.Key + " style " + n + ": the feet moved (row " + y + ")");
                }
                A.True(PixelArt.Get("hero_" + h.Key + "~s" + styles) == null, "StylesOf counts every style there is");
            }
        }

        [Test] public static void HairStyles_KeepTheLightsWhereTheFoundersAre()
        {
            // the lit_ overlay of a member's sprite is the founder's (BattleView.LitOf drops what follows "~"): a spark or a
            // lantern flame must sit on the same pixels whatever the hair
            int checkedLit = 0;
            foreach (var kv in PixelArt.All)
            {
                if (!kv.Key.StartsWith("lit_hero_")) continue;
                string frame = kv.Key.Substring(4);
                var own = PixelArt.Get(frame);
                var key = HeroDef.All.First(h => frame.StartsWith("hero_" + h.Key));
                for (int n = 1; n < MemberLook.StylesOf(key.Class); n++)
                {
                    var st = PixelArt.Get(frame + "~s" + n);
                    for (int y = 0; y < own.Height; y++)
                        for (int x = 0; x < own.Width; x++)
                            if (kv.Value.Rows[y][x] == 'L')
                                A.True(own.Palette[own.Rows[y][x]] == st.Palette[st.Rows[y][x]], frame + "~s" + n + ": the light at " + x + "," + y + " is covered");
                    checkedLit++;
                }
            }
            A.True(checkedLit >= 20, "lit hero frames checked against their styles: " + checkedLit);
        }

        [Test] public static void MemberLook_StyleAndOutfit_AreReadOffTheLookNumber()
        {
            foreach (var h in HeroDef.All)
            {
                int styles = MemberLook.StylesOf(h.Class);
                var seenStyle = new HashSet<int>(); var seenOutfit = new HashSet<int>(); var seenBoth = new HashSet<int>();
                for (int look = 0; look < 3000; look++)
                {
                    var m = Rat(h.Class, look);
                    int st = MemberLook.StyleOf(m), o = MemberLook.OutfitOf(m);
                    A.True(st >= 0 && st < styles && o >= 0 && o < MemberLook.OutfitKinds, "look " + look + " -> style " + st + " outfit " + o);
                    A.Eq(st, MemberLook.StyleOf(Rat(h.Class, look)));        // the same number, the same girl: nothing else is stored
                    seenStyle.Add(st); seenOutfit.Add(o); seenBoth.Add(st * 100 + o);
                    // the colours a rat already had are untouched by the new parts
                    int fur = look % MemberLook.FurKinds, hair = (look / MemberLook.FurKinds) % MemberLook.HairKinds;
                    if (!(fur == 0 && hair == (int)h.Class)) { A.Eq(fur, MemberLook.FurOf(m)); A.Eq(hair, MemberLook.HairOf(m)); }
                    A.Eq((look / (MemberLook.FurKinds * MemberLook.HairKinds)) % MemberLook.EyeKinds, MemberLook.EyesOf(m));
                    A.True(MemberLook.Suffix(m).StartsWith("~f") && MemberLook.Suffix(m).EndsWith("s" + st + "o" + o), MemberLook.Suffix(m));
                }
                A.Eq(styles, seenStyle.Count); A.Eq(MemberLook.OutfitKinds, seenOutfit.Count);
                A.Eq(styles * MemberLook.OutfitKinds, seenBoth.Count);     // style and outfit do not march in step
                foreach (int look in new[] { -1, -99999, int.MaxValue, int.MinValue + 1 })
                {
                    var m = Rat(h.Class, look);
                    A.True(MemberLook.StyleOf(m) >= 0 && MemberLook.StyleOf(m) < styles && MemberLook.OutfitOf(m) >= 0 && MemberLook.OutfitOf(m) < MemberLook.OutfitKinds, "look " + look);
                    A.True(MemberLook.Apply(PixelArt.Get("hero_" + h.Key), m) != null, "look " + look + " draws");
                }
                // the founding four stay as drawn
                var founder = new Member { Id = 1, Class = h.Class, NameIndex = -1, Look = 1234 };
                A.Eq(0, MemberLook.StyleOf(founder)); A.Eq(0, MemberLook.OutfitOf(founder)); A.Eq("", MemberLook.Suffix(founder));
                A.True(ReferenceEquals(PixelArt.Get("hero_" + h.Key), MemberLook.Apply(PixelArt.Get("hero_" + h.Key), founder)), "the founder's sprite is the drawn one");
            }
        }

        [Test] public static void MemberLook_Apply_WearsTheStyleAndTheOutfit()
        {
            foreach (var h in HeroDef.All)
            {
                var drawn = PixelArt.Get("hero_" + h.Key);
                var drawnColours = new HashSet<string>(drawn.Palette.Values.Where(v => v != null));
                var seen = new HashSet<string>();
                for (int look = 0; look < 400; look++)
                {
                    var m = Rat(h.Class, look);
                    int st = MemberLook.StyleOf(m), o = MemberLook.OutfitOf(m);
                    foreach (var frame in new[] { "", "_atk", "_walk2_bare", "_sit" })
                    {
                        var src = PixelArt.Get("hero_" + h.Key + frame);
                        var got = MemberLook.Apply(src, m);
                        A.Eq(src.Name + MemberLook.Suffix(m), got.Name);     // LitOf and the sprite cache read the name
                        var art = st > 0 ? PixelArt.Get(src.Name + "~s" + st) : src;
                        A.True(ReferenceEquals(art.Rows, got.Rows), src.Name + " look " + look + " wears style " + st);
                        A.Eq(art.Palette.Count, got.Palette.Count);
                    }
                    var face = MemberLook.Apply(drawn, m);
                    var colours = new HashSet<string>(face.Palette.Values.Where(v => v != null));
                    if (o > 0)
                    {
                        // another dress: at least one colour the founder never wears, and the skin, the outline and the white apron stay
                        A.True(colours.Any(c => !drawnColours.Contains(c)), h.Key + " look " + look + " outfit " + o + " changed nothing");
                        A.True(colours.Contains("f8dcc6") && colours.Contains("3a2420"), "skin and outline stay");
                    }
                    seen.Add(string.Join(",", face.Rows) + "|" + string.Join(",", face.Palette.OrderBy(kv => kv.Key).Select(kv => kv.Value)));
                }
                A.True(seen.Count >= 150, h.Key + ": 400 looks gave only " + seen.Count + " different rats");
                // a frame nobody drew a style for keeps the founder's hair instead of failing
                var odd = new PixelSprite { Name = "hero_" + h.Key + "_nosuchframe", Rows = drawn.Rows, Palette = drawn.Palette };
                A.True(ReferenceEquals(drawn.Rows, MemberLook.Apply(odd, Rat(h.Class, 5)).Rows), "fallback");
            }
            // the herbalist's sprout stays green under a dress of another colour (its greens are its own)
            var herb = PixelArt.Get("hero_herbalist");
            for (int look = 0; look < 200; look++)
            {
                var m = Rat(HeroClass.Herbalist, look);
                if (MemberLook.OutfitOf(m) == 0) continue;
                var got = MemberLook.Apply(herb, m);
                A.True(got.Palette.Values.Contains("88ae7a") && !got.Palette.Values.Contains("86ac78"), "look " + look + ": sprout green kept, dress green gone");
            }
            // and the hearth keeper's lantern stays dark iron whatever her dress (its greys are its own)
            var ember = PixelArt.Get("hero_embermage");
            for (int look = 0; look < 200; look++)
            {
                var m = Rat(HeroClass.EmberMage, look);
                if (MemberLook.OutfitOf(m) == 0) continue;
                var got = MemberLook.Apply(ember, m);
                A.True(got.Palette.Values.Contains("48444e") && !got.Palette.Values.Contains("46424c"), "look " + look + ": lantern grey kept, dress grey gone");
            }
        }
    }
}
