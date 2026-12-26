using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// The time away, worked off in slices (CORE-11: BeginOffline / StepOffline / EndOffline) — what the runner leans on:
    /// slices of any size land where one go does, the flags and the report hold at every point of the life cycle, and the
    /// rules that surround it (auto-migration, the clocks a save keeps) behave the same in slices as in one go.
    /// </summary>
    public static class OfflineSliceTests
    {
        /// <summary>A veteran's run a few minutes in: auto-migration is on, so hours away hold several migrations.</summary>
        internal static string VeteranSave(ulong seed, int warmTicks = 6000)
        {
            var g = Kit.Veteran(seed);
            for (int i = 0; i < warmTicks; i++) { g.Tick(0.1); g.Events.Clear(); }
            return Kit.Save(g);
        }

        [Test] public static void Offline_Slices_OfAnySize_LandWhereOneGoDoes_MigrationsIncluded()
        {
            string save = VeteranSave(5);
            const double away = 2.5 * 3600;
            var a = new Game(SaveCodec.Deserialize(save));
            int prestiges = a.S.Prestiges; double earned = a.S.TotalAcornsEarned, mult = Game.AcornDamageMult(a.S.Acorns);
            var ra = a.SimulateOffline(away);
            string end = Kit.Save(a);
            A.True(ra.Migrations >= 1, "the veteran migrated while away: " + ra.Migrations);
            A.Eq(a.S.Prestiges - prestiges, ra.Migrations, "the report counts every migration");
            A.Near(a.S.TotalAcornsEarned - earned, ra.Acorns, 1e-9 * Math.Max(1, ra.Acorns), "the report's acorns are what the migrations gave");
            A.Near(Game.AcornDamageMult(a.S.Acorns) / mult, ra.MigrationGain, 1e-9 * ra.MigrationGain, "the report's gain is the damage multiple after / before");
            A.True(ra.ZoneAfter == a.S.Zone && ra.BestZoneAfter == Game.ZoneOf(a.S.BestStageEver) && ra.BestZoneAfter >= ra.BestZoneBefore && ra.LevelsGained > 0 && ra.Kills > 0, "the rest of the report");
            foreach (int slice in new[] { 1, 7, 1000, int.MaxValue })
            {
                var b = new Game(SaveCodec.Deserialize(save));
                b.BeginOffline(away);
                int calls = 1;
                while (!b.StepOffline(slice)) { calls++; A.True(b.OfflineRunning && b.Offline && !b.RecordCombatEvents, "flags between slices of " + slice); }
                var rb = b.EndOffline();
                A.Eq(end, Kit.Save(b), "the state after slices of " + slice + ":");
                A.True(ra.Migrations == rb.Migrations && ra.Acorns == rb.Acorns && ra.MigrationGain == rb.MigrationGain && ra.Gold == rb.Gold && ra.Ore == rb.Ore && ra.Kills == rb.Kills
                    && ra.LevelsGained == rb.LevelsGained && ra.Seconds == rb.Seconds && ra.ZoneAfter == rb.ZoneAfter && ra.BestZoneAfter == rb.BestZoneAfter && ra.Legendaries == rb.Legendaries && ra.Relics == rb.Relics,
                    "the report after slices of " + slice + " (migrations " + rb.Migrations + " vs " + ra.Migrations + ")");
                A.True(slice == int.MaxValue ? calls == 1 : calls >= (int)(away / 0.25 / slice), "slices of " + slice + " took " + calls + " calls");
            }
        }

        [Test] public static void Offline_Slices_LifeCycle_FlagsTimeAndReport()
        {
            var g = Kit.Played(15, 600, true);
            double t0 = g.S.PlayTime;
            // nothing begun: stepping is "done", ending gives the last report (none yet), nothing moves
            A.True(!g.OfflineRunning && g.StepOffline(10) && g.EndOffline() == null && g.S.PlayTime == t0 && !g.Offline && g.RecordCombatEvents, "before any absence");
            g.CartVisibleTimer = 9;
            g.Events.Clear();
            g.BeginOffline(600);
            A.True(g.OfflineRunning && g.Offline && !g.RecordCombatEvents && !g.CartVisible && g.S.PlayTime == t0, "begun: flags set, the cart gone, no time passed yet");
            A.True(!g.StepOffline(100), "100 ticks of 2400 is not all");
            A.Near(t0 + 25, g.S.PlayTime, 1e-6, "100 ticks = 25 s");
            A.True(!g.StepOffline(0) && !g.StepOffline(-3), "no ticks asked: not done, and");
            A.Near(t0 + 25, g.S.PlayTime, 1e-6, "no time passed");
            A.True(g.StepOffline(int.MaxValue), "the rest");
            A.Near(t0 + 600, g.S.PlayTime, 1e-6, "all of it, no more");
            A.True(g.StepOffline(1000) && g.OfflineRunning, "done stays done until it is ended");
            A.Near(t0 + 600, g.S.PlayTime, 1e-6, "stepping a finished absence adds nothing");
            A.True(!g.Events.Exists(e => e.Type == GameEventType.HeroAttack || e.Type == GameEventType.EnemyKilled || e.Type == GameEventType.LevelUp
                || e.Type == GameEventType.CartAppeared || e.Type == GameEventType.PupAppeared || e.Type == GameEventType.RareAppeared), "no combat chatter and nothing to click while away");
            var r = g.EndOffline();
            A.True(r != null && r == g.LastOffline && r.Requested == 600 && r.Seconds == 600 && !r.Capped && r.Kills > 0 && r.Gold > 0, "the report");
            A.True(!g.OfflineRunning && !g.Offline && g.RecordCombatEvents, "ended: flags as they were");
            A.True(g.EndOffline() == r && g.StepOffline(5) && !g.Offline, "ending twice changes nothing");
            A.Near(t0 + 600, g.S.PlayTime, 1e-6);
            // an absence of no length, of negative length, of no number at all: over at once, an empty report, flags back
            foreach (double odd in new[] { 0.0, -5.0, double.NaN, double.NegativeInfinity })
            {
                double t = g.S.PlayTime;
                g.BeginOffline(odd);
                A.True(g.OfflineRunning && g.StepOffline(1), "an absence of " + odd + " is done at the first step");
                var z = g.EndOffline();
                A.True(z.Seconds == 0 && z.Gold == 0 && z.Kills == 0 && z.Migrations == 0 && !z.Capped && g.S.PlayTime == t && !g.Offline && g.RecordCombatEvents, "an absence of " + odd);
            }
            // longer than the granary allows: exactly the cap, in slices too; the last step is a partial one when it must be
            double cap = g.OfflineCapSeconds, tc = g.S.PlayTime;
            g.BeginOffline(double.PositiveInfinity);
            while (!g.StepOffline(5000)) g.Events.Clear();
            var capped = g.EndOffline();
            A.True(capped.Capped && capped.Seconds == cap && double.IsPositiveInfinity(capped.Requested), "capped at " + cap);
            A.Near(tc + cap, g.S.PlayTime, 1e-3);
            double tp = g.S.PlayTime;
            g.BeginOffline(1.1);
            int steps = 0;
            while (!g.StepOffline(1)) steps++;
            g.EndOffline();
            A.Eq(4, steps, "1.1 s = four quarter-second ticks and a tenth");
            A.Near(tp + 1.1, g.S.PlayTime, 1e-9);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Offline_ClocksThatNeedAClick_StandStillWhileAway_AFrenzyDoesNot()
        {
            // a save keeps the cart, pup and runaway clocks (CORE-06); the time away must not run them down (nobody is there
            // to click) nor roll them again — in one go or in slices; a frenzy is the party's own and runs out
            var g = Kit.Mighty(3, 85, 150);
            for (int i = 0; i < 50; i++) g.Tick(0.1);
            g.CartTimer = 111; g.PupTimer = 222; g.RareTimer = 333; g.FrenzyTimer = 20;
            g.Events.Clear();
            string save = Kit.Save(g);
            foreach (int slice in new[] { int.MaxValue, 500 })
            {
                var re = new Game(SaveCodec.Deserialize(save));
                A.True(re.CartTimer == 111 && re.PupTimer == 222 && re.RareTimer == 333 && re.FrenzyTimer == 20, "loaded as saved");
                re.BeginOffline(2 * 3600);
                while (!re.StepOffline(slice)) re.Events.Clear();
                re.EndOffline();
                A.True(re.CartTimer == 111 && re.PupTimer == 222 && re.RareTimer == 333, "after two hours away (slices of " + slice + "): cart " + re.CartTimer + ", pup " + re.PupTimer + ", runaway " + re.RareTimer);
                A.True(re.FrenzyTimer <= 0, "the frenzy ran out: " + re.FrenzyTimer);
                A.True(!re.CartVisible && !re.PupVisible && !re.RareOnField, "nothing waiting on the strip");
                // saved right after the catch-up they are still there...
                var again = new Game(SaveCodec.Deserialize(Kit.Save(re)));
                A.True(again.CartTimer == 111 && again.PupTimer == 222 && again.RareTimer == 333 && again.FrenzyTimer == 0, "saved again after the catch-up");
                // ...and back at the desk the cart comes when its time is up: not sooner, not rolled anew
                re.Events.Clear();
                int carts = 0;
                for (int i = 0; i < 1100; i++) { re.Tick(0.1); carts += Kit.Count(re, GameEventType.CartAppeared); re.Events.Clear(); }
                A.Eq(0, carts, "110 s back: the cart is not due yet");
                for (int i = 0; i < 30; i++) { re.Tick(0.1); carts += Kit.Count(re, GameEventType.CartAppeared); re.Events.Clear(); }
                A.Eq(1, carts, "113 s back: it has come, once");
            }
        }

        [Test] public static void AutoMigrate_WhileAway_OnlyWhenItIsOn_AndUnlocked()
        {
            string save = VeteranSave(5);
            Func<Action<GameState>, OfflineReport> away = tweak =>
            {
                var st = SaveCodec.Deserialize(save);
                tweak(st);
                var g = new Game(st);
                int before = g.S.Prestiges;
                g.BeginOffline(2.5 * 3600);
                while (!g.StepOffline(2000)) { }
                var r = g.EndOffline();
                A.Eq(g.S.Prestiges - before, r.Migrations, "report vs state");
                A.Eq(null, Kit.Check(g));
                return r;
            };
            A.True(away(st => { }).Migrations >= 1, "on and unlocked: the veteran migrates while away");
            A.Eq(0, away(st => st.AutoMigrate = false).Migrations, "switched off: never");
            A.Eq(0, away(st => { st.Prestiges = Balance.AutoMigrateUnlockPrestiges - 1; st.AutoMigrate = true; }).Migrations, "not unlocked yet: never, whatever the switch says");
        }
    }
}
