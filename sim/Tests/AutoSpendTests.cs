using System;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>Housekeeping (DES-01): the teahouse spends ore and acorns by itself after a few migrations.</summary>
    public static class AutoSpendTests
    {
        private static Game Unlocked(ulong seed = 11)
        {
            var g = Game.NewGame(seed);
            g.S.Prestiges = Balance.AutoSpendUnlockPrestiges;
            g.S.AutoBuild = g.S.AutoTalents = true;
            g.Events.Clear();
            return g;
        }

        private static void Run(Game g, double seconds) { for (int i = 0; i < seconds * 10; i++) g.Tick(0.1); }

        [Test] public static void AutoSpend_UnlocksOnSecondMigration_SwitchedOn()
        {
            var g = Game.NewGame(4);
            const int at = 2;
            A.Eq(at, Balance.AutoSpendUnlockPrestiges);
            for (int n = 1; n <= 4; n++)
            {
                g.S.MaxStage = g.S.Stage = Balance.PrestigeMinZone * Balance.StagesPerZone;
                g.S.RunGoldEarned = Balance.AcornGoldDivisor * 1e6 * Math.Pow(100, n);
                g.Events.Clear();
                A.True(g.Prestige(), "migration " + n);
                A.Eq(n >= at, g.S.AutoBuild && g.S.AutoTalents, "switched on after migration " + n);
                A.Eq(n >= at, g.AutoSpendUnlocked);
                A.Eq(n == at ? 1 : 0, g.Events.Count(e => e.Type == GameEventType.AutoSpendUnlocked), "unlock event at migration " + n);
                A.Eq(n >= at, g.S.Talents.Sum() > 0, "acorns go into talents right after migration " + n);
            }
        }

        [Test] public static void AutoBuild_SpendsOreLikeTheBot()
        {
            var g = Unlocked();
            g.S.Ore = 117000; // the user's save, 12-25
            Run(g, 2.5);
            // the bot's rule: always the best value next, and save for it when it is out of reach (a poorer one may still be affordable)
            int next = Enumerable.Range(0, Enums.BuildingCount).OrderBy(b => Game.BuildingCost(g.S.Buildings[b]) / AutoPlayer.BuildingWeights[b]).First();
            A.True(g.S.Ore < Game.BuildingCost(g.S.Buildings[next]), "the best buy is still affordable: building " + next + ", ore " + g.S.Ore);
            A.True(g.S.Ore < 117000 * 0.15, "most of the ore is used, left " + g.S.Ore);
            A.True(g.TotalBuildingLevels() >= 60, "levels " + g.TotalBuildingLevels());

            var off = Unlocked();
            off.S.AutoBuild = false;
            off.S.Ore = 117000;
            Run(off, 2.5);
            A.True(off.S.Ore >= 117000, "switched off: the ore stays");
            A.Eq(0, off.TotalBuildingLevels());
        }

        [Test] public static void AutoTalents_KeepsMostAcorns()
        {
            var g = Unlocked();
            g.S.Acorns = 1e9;
            Run(g, 2.5);
            A.True(g.S.Talents.Sum() > 0);
            A.True(g.S.Acorns >= 2.5e8, "acorns left " + g.S.Acorns);
            for (int t = 0; t < Enums.TalentCount; t++)
                A.True(g.S.Talents[t] >= Enums.TalentMaxLevel[t] || Game.TalentCost((TalentType)t, g.S.Talents[t]) > Balance.AutoTalentIdleFraction * g.S.Acorns, "a cheap talent is left: " + (TalentType)t);
        }

        [Test] public static void AutoSpend_EventsAreQuiet()
        {
            var g = Unlocked();
            g.S.Ore = 5000; g.S.Acorns = 1000;
            Run(g, 2.5);
            var ups = g.Events.Where(e => e.Type == GameEventType.BuildingUp || e.Type == GameEventType.TalentUp).ToList();
            A.True(ups.Count > 0 && ups.All(e => e.S == "auto"), "own purchases are marked");
            var spent = g.Events.Where(e => e.Type == GameEventType.AutoSpent).ToList();
            A.Eq(1, spent.Count, "one event per batch");
            A.Eq(ups.Count(e => e.Type == GameEventType.BuildingUp), spent[0].A);
            A.Eq((double)ups.Count(e => e.Type == GameEventType.TalentUp), spent[0].V);
            // the player's own click is not
            g.Events.Clear();
            g.S.Ore = 1e6;
            A.True(g.BuyBuilding(BuildingType.Forge));
            A.True(g.Events.Single(e => e.Type == GameEventType.BuildingUp).S == null, "a click is not marked auto");
        }

        [Test] public static void AutoSpend_SaveRoundTrip_AndOldSaveDefault()
        {
            foreach (var on in new[] { true, false })
            {
                var back = SaveCodec.Deserialize(SaveCodec.Serialize(new GameState { Prestiges = 5, AutoBuild = on, AutoTalents = !on }));
                A.Eq(on, back.AutoBuild); A.Eq(!on, back.AutoTalents);
            }
            foreach (var n in new[] { 1, 5 })
            {
                string old = SaveCodec.Serialize(new GameState { Prestiges = n }).Replace("\"autoBuild\"", "\"x1\"").Replace("\"spendOffer\"", "\"x3\"").Replace("\"autoTalents\"", "\"x2\"");
                var s = SaveCodec.Deserialize(old);
                A.True(!s.AutoBuild && !s.AutoTalents, "old save, " + n + " migrations: off");
                A.Eq(n == 5, s.AutoSpendOffer, "old save, " + n + " migrations: told only when it is unlocked");
            }
        }

        [Test] public static void AutoSpend_OldSavePastTheUnlock_KeepsItsOre_AndIsToldOnce()
        {
            string old = SaveCodec.Serialize(new GameState { Prestiges = 7, Ore = 117000, Acorns = 1e9 }).Replace("\"autoBuild\"", "\"x1\"").Replace("\"autoTalents\"", "\"x2\"").Replace("\"spendOffer\"", "\"x3\"").Replace("\"v\":5", "\"v\":3");
            Func<Game, int> offers = x => x.Events.Count(e => e.Type == GameEventType.AutoSpendUnlocked && e.V == 1);
            var g = new Game(SaveCodec.Deserialize(old));
            g.SimulateOffline(1800); // the first start after an update usually comes back from an absence
            A.Eq(0, offers(g), "not said while nobody is looking");
            A.True(g.S.AutoSpendOffer, "still to be said");
            A.Eq(0, g.LastOffline.AutoBuildings + g.LastOffline.AutoTalents);
            Run(g, 5);
            A.Eq(1, offers(g), "told once");
            A.True(g.S.Ore >= 117000 && g.TotalBuildingLevels() == 0 && g.S.Talents.Sum() == 0, "nothing was spent, ore " + g.S.Ore);
            Run(g, 60);
            A.Eq(1, offers(g), "and not again");
            var again = new Game(SaveCodec.Deserialize(Kit.Save(g)));
            Run(again, 5);
            A.Eq(0, offers(again), "nor after the next start");
            A.True(!again.S.AutoBuild && !again.S.AutoTalents, "still off");
        }

        [Test] public static void AutoBuild_LeavesTheTableToThePlayer_AndTheReportSaysWhatItBought()
        {
            var g = Kit.Veteran(3);
            g.S.AutoBuild = true; g.S.AutoTalents = false; g.S.AutoMigrate = false;
            g.AddMember(HeroClass.Slinger, 3, MemberTrait.None, null); // someone to seat
            g.S.Ore = 117000;
            int before = g.TotalBuildingLevels();
            var r = g.SimulateOffline(120);
            A.Eq(0, g.TableLevel, "the table is not housekeeping's to buy");
            A.True(r.AutoBuildings > 0, "buildings were bought");
            A.Eq(g.TotalBuildingLevels() - before, r.AutoBuildings, "and the welcome-back report counts them");
            A.Eq(0, r.AutoTalents);
        }

        [Test] public static void AutoSpend_Off_GameIsExactlyAsBefore()
        {
            // "before the feature" = the unlock is out of reach; past the unlock, both switches off
            Func<bool, Game> play = feature =>
            {
                Balance.AutoSpendUnlockPrestiges = feature ? 2 : int.MaxValue;
                var g = Game.NewGame(77);
                g.S.Prestiges = 6; g.S.Acorns = 5000; g.S.Ore = 3000; g.S.AutoMigrate = true;
                for (int i = 0; i < 30 * 60 * 10; i++) g.Tick(0.1);
                return g;
            };
            Game with = play(true), without = play(false);
            A.Eq(without.S.BestStageEver, with.S.BestStageEver);
            A.Eq(without.S.LifetimeGold, with.S.LifetimeGold);
            A.Eq(without.S.Gold, with.S.Gold);
            A.Eq(without.S.Ore, with.S.Ore);
            A.Eq(without.Events.Count, with.Events.Count);
            A.True(with.S.Ore >= 3000 && with.TotalBuildingLevels() == 0, "nothing was bought");
        }

        [Test] public static void AutoSpend_ReportsCountWhatWasEarned()
        {
            // the welcome-back summary says what came in, not what is left after the teahouse went shopping
            var g = Unlocked();
            g.S.Ore = 117000;
            var r = g.SimulateOffline(60);
            A.True(g.S.Ore < 117000 && r.Ore < 117000, "spent ore is not income");
            A.True(Math.Abs(g.S.Ore + g.S.Buildings.Sum(lv => Enumerable.Range(0, lv).Sum(l => Game.BuildingCost(l))) - 117000 - r.Ore) < 1, "earned ore " + r.Ore);
        }
    }
}
