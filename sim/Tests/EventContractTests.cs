using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// What the screen and the sound hang on (12-25): each kind of event comes exactly when the rules say, once — no
    /// doubles (two toasts, two sounds), no gaps (a cart on screen that never leaves).
    /// </summary>
    public static class EventContractTests
    {
        private static List<GameEvent> Of(List<GameEvent> all, GameEventType t) { return all.FindAll(e => e.Type == t); }

        [Test] public static void Events_AnOrdinarySession_AnnouncesEachThingOnce_InOrder()
        {
            // 25 minutes of a new game with the bots, every event kept
            var g = Game.NewGame(41);
            g.RecordCombatEvents = true;
            var all = new List<GameEvent>();
            for (int i = 0; i < 15000; i++)
            {
                g.Tick(0.1);
                if (i % 50 == 0) { AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); }
                all.AddRange(g.Events); g.Events.Clear();
            }
            var s = g.S;
            // stages and zones: every new one once, one after the other
            var stages = Of(all, GameEventType.NewMaxStage).Select(e => e.A).ToList();
            A.True(stages.Count > 20, "the session went somewhere: " + stages.Count + " new stages");
            for (int i = 0; i < stages.Count; i++) A.Eq(i + 2, stages[i], "new max stage #" + i);
            A.Eq(s.MaxStage, stages.Last());
            var zones = Of(all, GameEventType.NewZone);
            for (int i = 0; i < zones.Count; i++) { A.Eq(i + 2, zones[i].A, "new zone #" + i); A.Eq(1.0, zones[i].V, "a zone never seen before"); }
            A.Eq(s.MaxZone, zones.Count + 1);
            A.True(Of(all, GameEventType.StageCleared).Count >= stages.Count, "every advance followed a cleared stage");
            // kills: the counters and the events tell the same story
            A.Eq((int)s.TotalKills, Of(all, GameEventType.EnemyKilled).Count, "EnemyKilled events = total kills");
            A.Eq((int)s.BossKills, Of(all, GameEventType.BossKilled).Count, "BossKilled events = boss kills");
            A.Eq((int)s.BossKills, Of(all, GameEventType.EnemyKilled).Count(e => e.A == 1), "boss kills are flagged on EnemyKilled");
            var species = Of(all, GameEventType.NewSpecies).Select(e => e.S).ToList();
            A.True(species.Count == species.Distinct().Count() && species.Count == s.Bestiary.Count, "each species is new once: " + species.Count + " / " + s.Bestiary.Count);
            // hires and levels
            var hires = Of(all, GameEventType.HeroHired);
            A.True(hires.Count == hires.Select(e => e.A).Distinct().Count() && hires.All(e => e.V == 1), "each hero is hired once, as news");
            A.Eq(s.HeroLevels.Count(l => l > 0) - 1, hires.Count, "the keeper was there from the start; everyone else was hired");
            A.Eq(s.HeroLevels.Sum() - 1, hires.Count + Of(all, GameEventType.LevelUp).Count, "one event per level bought");
            var awakenings = Of(all, GameEventType.HeroMilestone);
            A.Eq(s.HeroLevels.Sum(l => l / Balance.MilestoneEvery), awakenings.Count, "one awakening per 25 levels");
            A.True(awakenings.All(e => e.S == "first" && e.V % Balance.MilestoneEvery == 0) && awakenings.Select(e => e.A + ":" + e.V).Distinct().Count() == awakenings.Count, "each awakening once, all first-time");
            var skills = Of(all, GameEventType.SkillUnlocked);
            for (int h = 0; h < HeroDef.Count; h++)
            {
                A.Eq(s.HeroLevels[h] >= Balance.SkillUnlockLevel ? 1 : 0, skills.Count(e => e.A == h && e.V == Balance.SkillUnlockLevel), "hero " + h + " first skill");
                A.Eq(s.HeroLevels[h] >= Balance.Skill2UnlockLevel ? 1 : 0, skills.Count(e => e.A == h && e.V == Balance.Skill2UnlockLevel), "hero " + h + " second skill");
                if (h > 0) A.True(Of(all, GameEventType.HeroUnlocked).Count(e => e.A == h) <= 1, "hero " + h + " is offered once");
            }
            A.Eq(s.MaxZone >= Balance.AutoLevelUnlockZone ? 1 : 0, Of(all, GameEventType.AutoLevelUnlocked).Count, "auto-training is announced once");
            // collections
            var ach = Of(all, GameEventType.Achievement).Select(e => e.S).ToList();
            A.True(ach.Count == ach.Distinct().Count() && ach.Count == s.Achievements.Count && ach.Count > 0, "each achievement once: " + ach.Count + " / " + s.Achievements.Count);
            var hats = Of(all, GameEventType.HatUnlocked).Select(e => e.A).ToList();
            A.True(hats.Count == hats.Distinct().Count() && hats.Count == Hats.UnlockedCount(s), "each hat once: " + hats.Count + " / " + Hats.UnlockedCount(s));
            A.True(Of(all, GameEventType.ItemDropped).Count(e => e.A == (int)Rarity.Legendary) <= s.LegendariesFound, "legendaries counted");
            A.True(Of(all, GameEventType.VillageAffordable).Count <= 1 && Of(all, GameEventType.PrestigeAvailable).Count <= 1, "one-time hints are one-time");
            // failures: one event per failed attempt, and each sends the party back
            int fails = Of(all, GameEventType.BossFailed).Count + Of(all, GameEventType.PartyWiped).Count;
            A.True(fails > 0, "this session met a wall");
            A.True(Of(all, GameEventType.BossFailed).All(e => e.V >= 0 && e.V <= 1 && Game.IsBossStage(e.A)), "BossFailed carries the boss stage and how much of the boss was left");
            // every event is stamped with a time that never runs backwards
            for (int i = 1; i < all.Count; i++) A.True(all[i].Time >= all[i - 1].Time, all[i] + " before " + all[i - 1]);
            A.True(all.Last().Time <= s.PlayTime + 1e-9);
        }

        [Test] public static void Events_Cart_EveryVisitEndsExactlyOnce()
        {
            var g = Game.NewGame(9);
            g.RecordCombatEvents = false;
            int appeared = 0, clicked = 0, missed = 0, frenzies = 0, visit = 0;
            bool open = false;
            for (int i = 0; i < 54000; i++)
            {
                g.Tick(0.1);
                if (i % 50 == 0) AutoPlayer.SpendGold(g);
                // click every other cart, a few seconds after it shows
                if (g.CartVisible && visit % 2 == 0 && g.CartVisibleTimer < Balance.CartVisibleTime - 3) A.True(g.ClickCart());
                foreach (var e in g.Events)
                {
                    if (e.Type == GameEventType.CartAppeared) { A.True(!open, "a cart came while one was still there"); open = true; appeared++; visit++; A.Eq(appeared, e.A, "carts are numbered"); }
                    else if (e.Type == GameEventType.CartClicked) { A.True(open, "a click with no cart"); open = false; clicked++; A.True(e.A >= 0 && e.A <= 2, "reward kind"); }
                    else if (e.Type == GameEventType.CartMissed) { A.True(open, "a miss with no cart"); open = false; missed++; }
                    else if (e.Type == GameEventType.FrenzyStarted) frenzies++;
                }
                A.Eq(open, g.CartVisible, "the events and the cart on screen agree");
                g.Events.Clear();
            }
            A.True(appeared >= 12 && clicked >= 5 && missed >= 5, "carts in 90 minutes: " + appeared + " came, " + clicked + " clicked, " + missed + " missed");
            A.Eq(appeared, clicked + missed + (open ? 1 : 0));
            A.Eq(appeared, g.S.CartsSeen);
            A.True(frenzies <= clicked, "a frenzy only starts from a click");
            A.True(!g.ClickCart() || open, "no cart, no click");
        }

        [Test] public static void Events_Pup_EveryVisitEndsExactlyOnce_AndRescuesGrowUp()
        {
            var g = Kit.Mighty(4, 85, 150);
            int appeared = 0, rescued = 0, missed = 0, visit = 0, grown = 0, joined = 0;
            bool open = false;
            int members = g.S.Members.Count;
            for (int i = 0; i < 80000; i++) // 5.5 hours in 0.25 s steps
            {
                g.Tick(0.25);
                if (g.PupVisible && visit % 2 == 1 && g.PupVisibleTimer < Balance.PupVisibleTime - 5) A.True(g.ClickPup());
                foreach (var e in g.Events)
                {
                    if (e.Type == GameEventType.PupAppeared) { A.True(!open, "a pup came while one was still there"); open = true; appeared++; visit++; }
                    else if (e.Type == GameEventType.PupRescued) { A.True(open); open = false; rescued++; A.Eq(rescued, e.A, "rescues are numbered"); A.True(e.V >= Balance.PupMinAcorns, "acorns for a rescue"); }
                    else if (e.Type == GameEventType.PupMissed) { A.True(open); open = false; missed++; }
                    else if (e.Type == GameEventType.PupGrown) grown++;
                    else if (e.Type == GameEventType.MemberJoined) joined++;
                }
                A.Eq(open, g.PupVisible, "the events and the pup on screen agree");
                g.Events.Clear();
            }
            A.True(appeared >= 5 && rescued >= 2 && missed >= 2, "pups in 5.5 hours: " + appeared + " came, " + rescued + " rescued, " + missed + " missed");
            A.Eq(appeared, rescued + missed + (open ? 1 : 0));
            A.Eq(rescued, g.S.PupsRescued);
            A.Eq(rescued, grown + g.S.Nursery.Count, "every rescued pup is grown or still growing");
            A.True(grown >= 1 && joined >= grown && g.S.Members.Count == members + joined, "grown pups are members: " + grown);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Events_Ending_AndRelics_OncePerThing()
        {
            int last = Balance.FinalZone * Balance.StagesPerZone;
            var g = Kit.Mighty(2, last - 1, 20000, 1e200);
            var all = new List<GameEvent>();
            for (int i = 0; i < 3000; i++) { g.Tick(0.1); all.AddRange(g.Events); g.Events.Clear(); }
            A.True(g.S.EndingReached && g.S.MaxStage > last + 20, "past the ending: stage " + g.S.MaxStage);
            A.Eq(1, Of(all, GameEventType.Ending).Count);
            A.Eq(1, Of(all, GameEventType.HatUnlocked).Count(e => e.S == "crown"), "the crown comes with the ending, once");
            A.True(g.S.EndingPlayTime > 0 && g.S.EndingPlayTime == Of(all, GameEventType.Ending)[0].Time && g.S.FastestEnding == g.S.EndingPlayTime, "the ending's time is kept");
            // relic shards: one per new best zone past the final one, announced with the running total
            var relics = Of(all, GameEventType.RelicFound);
            A.Eq(g.S.MaxZone - Balance.FinalZone, (int)g.S.Relics, "one shard per new zone beyond the ending");
            A.Eq((int)g.S.Relics, relics.Count);
            for (int i = 0; i < relics.Count; i++) A.Eq(i + 1.0, relics[i].V, "running total on shard #" + i);
            // the first lap's biome is entered once and is news
            var biomes = Of(all, GameEventType.BiomeEntered);
            A.True(biomes.Count >= 1 && biomes[0].A == Balance.FinalZone + 1 && biomes[0].V == 1 && biomes[0].S == BiomeDef.All[0].Key, "the meadow again, as a new land");
            A.Eq(biomes.Count, biomes.Select(e => e.A).Distinct().Count());
            // reloading does not announce the ending, the crown or old achievements again
            var g2 = new Game(SaveCodec.Deserialize(Kit.Save(g)));
            var later = new List<GameEvent>();
            for (int i = 0; i < 600; i++) { g2.Tick(0.1); later.AddRange(g2.Events); g2.Events.Clear(); }
            A.Eq(0, Of(later, GameEventType.Ending).Count);
            A.Eq(0, Of(later, GameEventType.HatUnlocked).Count(e => e.S == "crown"));
            var had = new HashSet<string>(Of(all, GameEventType.Achievement).Select(e => e.S));
            A.True(Of(later, GameEventType.Achievement).All(e => !had.Contains(e.S)), "no achievement is announced twice across a reload");
            A.True(g2.S.BossKills > g.S.BossKills, "and the game went on");
        }

        [Test] public static void Events_Migrations_UnlocksAndHints_ComeOnce()
        {
            var g = Kit.Mighty(5, 90, 300);
            g.S.AutoLevel = false;
            var all = new List<GameEvent>();
            int reach = Balance.PrestigeMinZone * Balance.StagesPerZone;
            // before migrating: "you can migrate" is said once, however long you wait
            g.S.RunGoldEarned = 1e12;
            for (int i = 0; i < 100; i++) { g.Tick(0.1); all.AddRange(g.Events); g.Events.Clear(); }
            A.Eq(1, Of(all, GameEventType.PrestigeAvailable).Count, "one hint in ten seconds of waiting");
            for (int k = 1; k <= 10; k++)
            {
                g.S.MaxStage = Math.Max(g.S.MaxStage, reach); g.S.BestStageEver = Math.Max(g.S.BestStageEver, g.S.MaxStage);
                g.S.RunGoldEarned = 1e12;
                var ev = new List<GameEvent>();
                A.True(g.Prestige(), "migration " + k);
                ev.AddRange(g.Events); g.Events.Clear();
                for (int i = 0; i < 30; i++) { g.Tick(0.1); ev.AddRange(g.Events); g.Events.Clear(); }
                var p = Of(ev, GameEventType.Prestige);
                A.True(p.Count == 1 && p[0].A == k && p[0].V > 0, "migration " + k + " is announced once with its number and acorns");
                A.Eq(k == Balance.AutoMigrateUnlockPrestiges ? 1 : 0, Of(ev, GameEventType.AutoMigrateUnlocked).Count, "auto-migration unlock at migration " + k);
                A.Eq(k == Balance.AutoSkillUnlockPrestiges ? 1 : 0, Of(ev, GameEventType.SkillReady).Count(e => e.A == -1), "auto-skills unlock at migration " + k);
                for (int t = 0; t < 3; t++)
                    A.Eq(k == Balance.TraditionUnlockPrestiges[t] ? 1 : 0, Of(ev, GameEventType.TraditionAvailable).Count(e => e.A == t), "tradition " + t + " offered at migration " + k);
                A.Eq(0, Of(ev, GameEventType.PrestigeAvailable).Count, "no migration hint right after one");
                all.AddRange(ev);
            }
            A.True(g.S.AutoMigrate, "auto-migration is switched on when it unlocks");
            // choosing a tradition: one event, and never again for that tier
            g.Events.Clear();
            A.True(g.ChooseTradition(0, 1));
            A.True(!g.ChooseTradition(0, 0) && !g.ChooseTradition(0, 1) && !g.ChooseTradition(1, 2) && !g.ChooseTradition(1, -1), "a second choice, and choices that do not exist");
            var chosen = Of(g.Events, GameEventType.TraditionChosen);
            A.True(chosen.Count == 1 && chosen[0].A == 0 && chosen[0].V == 1);
            A.Eq(1, g.S.Traditions[0]); A.Eq(-1, g.S.Traditions[1]);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Events_Skills_UsedThenReady_OnceEach()
        {
            var g = Kit.Mighty(1, 105, 100);
            A.True(g.SkillUnlocked(0) && g.SkillUnlocked(1) && g.SkillReady(0));
            g.Events.Clear();
            A.True(g.UseSkill(0));
            A.True(!g.UseSkill(0) && !g.UseSkill(-1) && !g.UseSkill(GameState.SkillCount) && !g.UseSkill(int.MaxValue), "not twice, and not skills that do not exist");
            var used = g.Events.FindAll(e => e.Type == GameEventType.SkillUsed);
            A.True(used.Count == 1 && used[0].A == 0 && used[0].V == Balance.SkillDuration[0]);
            A.Eq(Balance.SkillMult[0], g.SkillMultNow(0)); A.Eq(1.0, g.SkillMultNow(1));
            int ready = 0, readyOther = 0; double readyAt = -1, start = g.S.PlayTime;
            bool wasActive = true;
            for (int i = 0; i < (int)(Balance.SkillCooldown[0] * 10) + 50; i++)
            {
                g.Tick(0.1);
                foreach (var e in g.Events) if (e.Type == GameEventType.SkillReady) { if (e.A == 0) { ready++; readyAt = g.S.PlayTime - start; } else readyOther++; }
                g.Events.Clear();
                if (wasActive && g.SkillMultNow(0) == 1) { wasActive = false; A.Near(Balance.SkillDuration[0], g.S.PlayTime - start, 0.15, "the effect lasts its duration"); }
            }
            A.Eq(1, ready, "ready again is said once"); A.Eq(0, readyOther, "the other skill was never used");
            A.Near(Balance.SkillCooldown[0], readyAt, 0.15, "at the end of the cooldown");
            A.True(g.SkillReady(0) && g.UseSkill(0), "and it can be used again");
        }

        [Test] public static void Events_Family_OnePerChange()
        {
            var g = Kit.Veteran(8);
            g.Tick(0.1); // the board fills on the first tick
            A.Eq(1, Kit.Count(g, GameEventType.BoardRefreshed));
            A.Eq(Balance.BoardSize, g.Events.Find(e => e.Type == GameEventType.BoardRefreshed).A);
            g.Events.Clear();
            var m = g.AddMember(HeroClass.Slinger, 4, MemberTrait.Nimble, KeywordTag.Hunt);
            var joined = g.Events.FindAll(e => e.Type == GameEventType.MemberJoined);
            A.True(joined.Count == 1 && joined[0].A == (int)HeroClass.Slinger && joined[0].V == 4 && joined[0].S == m.Id.ToString(), "MemberJoined carries class, stars, id");
            g.Events.Clear();
            A.True(g.AssignMember(m));
            var assigned = g.Events.FindAll(e => e.Type == GameEventType.MemberAssigned);
            A.True(assigned.Count == 1 && assigned[0].A == (int)HeroClass.Slinger && assigned[0].S == m.Id.ToString(), "MemberAssigned carries slot and id");
            g.Events.Clear();
            A.True(!g.AssignMember(m));
            A.Eq(0, g.Events.Count, "a refused action says nothing");
            // rows: only a real change is an event
            g.SetBackRow(HeroClass.Slinger, false);
            A.Eq(0, g.Events.Count);
            g.SetBackRow(HeroClass.Slinger, true); g.SetBackRow(HeroClass.Slinger, true);
            A.True(g.Events.Count == 1 && g.Events[0].Type == GameEventType.RowChanged && g.Events[0].A == 1 && g.Events[0].V == 1);
            g.Events.Clear();
            g.SetBackRow(HeroClass.Slinger, false);
            A.True(g.Events.Count == 1 && g.Events[0].V == 0);
            // hiring from the board: one MemberJoined; a refusal: nothing
            g.Events.Clear();
            g.S.Acorns = 0;
            A.True(g.Recruit(0) == null && g.Events.Count == 0, "no acorns, no hire, no event");
            g.S.Acorns = 1e9;
            var hired = g.Recruit(0);
            A.True(hired != null && Kit.Count(g, GameEventType.MemberJoined) == 1 && g.Events.Find(e => e.Type == GameEventType.MemberJoined).S == hired.Id.ToString());
            // the board is refreshed once per period
            g.Events.Clear();
            g.S.BoardRefreshAt = g.S.PlayTime + 1;
            for (int i = 0; i < 8; i++) g.Tick(0.1);
            A.Eq(0, Kit.Count(g, GameEventType.BoardRefreshed), "not before its time");
            for (int i = 0; i < 40; i++) g.Tick(0.1);
            A.Eq(1, Kit.Count(g, GameEventType.BoardRefreshed), "once when the time comes");
            A.Near(Balance.BoardRefreshSeconds, g.BoardRefreshIn, 5, "and the next one is a full period away");
            // chests: one event each, naming the tag of what was inside (or -1 for a rat)
            g.Events.Clear();
            int opened = g.S.ChestsOpened, members = g.S.Members.Count;
            for (int i = 0; i < 40; i++) g.GainChest(g.S.Zone);
            var chests = g.Events.FindAll(e => e.Type == GameEventType.ChestOpened);
            A.Eq(40, chests.Count); A.Eq(opened + 40, g.S.ChestsOpened);
            A.True(chests.All(e => { int tag; return int.TryParse(e.S, out tag) && tag >= -1 && tag < KeywordDef.TagCount; }), "ChestOpened names a tag or -1");
            A.Eq(g.S.Members.Count - members, chests.Count(e => e.S == "-1"), "a chest marked -1 held a rat");
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Events_Offline_ReportsWithoutCombatChatter()
        {
            var g = Kit.Played(15, 900, true);
            g.Events.Clear();
            // a cart on screen when the player leaves is gone when they return — without paying
            g.CartVisibleTimer = 10;
            double gold = g.S.LifetimeGold;
            var r = g.SimulateOffline(1800);
            A.True(!g.CartVisible && !g.ClickCart(), "the cart did not wait");
            A.True(g.RecordCombatEvents && !g.Offline, "flags restored");
            A.Eq(0, g.Events.Count(e => e.Type == GameEventType.HeroAttack || e.Type == GameEventType.HeroHurt || e.Type == GameEventType.EnemyKilled || e.Type == GameEventType.LevelUp || e.Type == GameEventType.StageCleared));
            A.Eq(0, g.Events.Count(e => e.Type == GameEventType.CartAppeared || e.Type == GameEventType.CartClicked || e.Type == GameEventType.PupAppeared || e.Type == GameEventType.RareAppeared));
            A.Near(g.S.LifetimeGold - gold, r.Gold, Math.Max(1, r.Gold * 1e-9), "the report's gold is what was earned");
            A.True(r.Kills > 0 && r.Seconds == 1800 && !r.Capped && r.Migrations == 0, "half an hour, in full");
            A.True(g.Events.Count(e => e.Type == GameEventType.NewMaxStage) == g.Events.Select(e => e.Type == GameEventType.NewMaxStage ? e.A : -1).Where(a => a >= 0).Distinct().Count(), "no stage is announced twice while away");
            A.True(g.Events.TrueForAll(e => e.Time <= g.S.PlayTime + 1e-9));
        }

        [Test] public static void Events_EveryType_HasAnEmitSite_InTheRules()
        {
            // an enum value nothing emits is a promise the screen waits on forever
            string root = Kit.RepoRoot();
            A.True(root != null, "repo root");
            var text = new System.Text.StringBuilder();
            foreach (var f in System.IO.Directory.GetFiles(System.IO.Path.Combine(root, "RatRpg", "Assets", "Scripts", "Core"), "Game*.cs")) text.Append(System.IO.File.ReadAllText(f)).Append('\n');
            string src = text.ToString();
            var dead = new List<string>();
            foreach (GameEventType t in Enum.GetValues(typeof(GameEventType)))
                if (!Regex.IsMatch(src, @"(\bEmit\w*\(\s*|\bType\s*=\s*)GameEventType\." + t + @"\b")) dead.Add(t.ToString()); // Emit, EmitCombat, EmitHero, EmitHeroCombat, or a GameEvent built by hand
            A.True(dead.Count == 0, "event types nothing emits: " + string.Join(", ", dead));
            // and the numbers are append-only at the ends the save and the views lean on
            A.Eq(0, (int)GameEventType.HeroHired);
            A.True(Enum.GetValues(typeof(GameEventType)).Length >= 71, "event types are only ever added");
        }
    }
}
