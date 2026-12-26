using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// CORE-12: how far a party gets must not depend on the tick length. The game ticks at (double)0.05f (GameRunner.Step is
    /// a float: not the same as 0.05), the balance report at 0.2, offline catch-up at 0.25.
    /// </summary>
    public static class TickLengthTests
    {
        private const double Real = (double)0.05f;

        // ------------------------------------------------------------------ the game on the screen has not changed

        /// <summary>A save as text, numbers cut to 10 digits (the last bits of Math.Pow differ between processors).</summary>
        private static string Print(Game g, bool raw = false)
        {
            string s = Kit.Save(g);
            if (!raw) s = Regex.Replace(s, @"-?\d+\.\d+(E[+-]?\d+)?|-?\d+E[+-]?\d+", m => double.Parse(m.Value, CultureInfo.InvariantCulture).ToString("G10", CultureInfo.InvariantCulture));
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "").Substring(0, 16);
        }

        /// <summary>A plain attentive player at a given tick: trains, builds, tidies, migrates, clicks carts.</summary>
        private static Game Play(Game g, double hours, double dt)
        {
            g.RecordCombatEvents = false;
            double next = 0, end = g.S.PlayTime + hours * 3600;
            while (g.S.PlayTime < end)
            {
                g.Tick(dt);
                if (g.S.PlayTime >= next)
                {
                    next = g.S.PlayTime + 60;
                    AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); AutoPlayer.TidyInventory(g); AutoPlayer.ChooseTraditions(g);
                    if (AutoPlayer.ShouldPrestige(g, g.SecondsSinceProgress)) { g.Prestige(); AutoPlayer.SpendAcorns(g); }
                    else AutoPlayer.SpendAcorns(g, 0.1);
                }
                if (g.CartVisible && g.CartVisibleTimer < 10) g.ClickCart();
                if (g.PupVisible && g.PupVisibleTimer < 10) g.ClickPup();
                g.Events.Clear();
            }
            return g;
        }

        /// <summary>
        /// Recorded before CORE-12 was fixed (main cc5480f + #211): the fix may change the report's and the offline tick, never
        /// the game on the screen. A change of rules or balance moves these on purpose: run with RATRPG_TICKPRINT=3 (hours)
        /// and RATRPG_TEST=RealTick to print the new ones. (Printed anew 12-26: housekeeping, orders, the table, EnemyHpGrowth 1.223.)
        /// </summary>
        [Test] public static void RealTick_PlaysExactlyAsBefore()
        {
            string hours = Environment.GetEnvironmentVariable("RATRPG_TICKPRINT");
            if (hours != null)
            {
                foreach (ulong seed in new ulong[] { 42, 43, 44, 45, 46, 47, 48, 49 })
                {
                    var g = Play(Game.NewGame(seed), double.Parse(hours), Real);
                    Console.WriteLine("TP " + seed + " " + Print(g, true) + " " + Print(g) + " stage " + g.S.BestStageEver + " kills " + g.S.TotalKills + " migrations " + g.S.Prestiges + " rng " + g.Rng.State + " interval " + Enumerable.Range(0, 4).Min(i => g.SlotInterval(i)).ToString("0.000"));
                }
                return;
            }
            Same(42, "0AF33A92534177BC", 460, 9563, 12137472886629549102);
            Same(49, "F9EB04B8677254B8", 460, 10431, 14346172805932729152);
        }

        private static void Same(ulong seed, string print, int stage, double kills, ulong rng)
        {
            var g = Play(Game.NewGame(seed), 3, Real);
            string say = "seed " + seed + ", 3 h at the game's own tick (new rules or balance? see the comment above): ";
            A.Eq(stage, g.S.BestStageEver, say + "best stage");
            A.Eq(kills, g.S.TotalKills, say + "kills");
            A.Eq(rng, g.Rng.State, say + "dice");
            A.Eq(print, Print(g), say + "the whole save");
        }

        // ------------------------------------------------------------------ and every other tick plays the same game

        [Test] public static void HeroAttacks_DoNotDependOnTickSize()
        {
            Balance.BossTimeLimit = 1e9; // (restored by the runner)
            int swings0 = 0; double dmg0 = 0;
            foreach (double dt in new[] { Real, 0.2, 0.25, 0.5 })
            {
                var g = Game.NewGame(1);
                g.RecordCombatEvents = true; g.S.AutoLevel = false;
                int[] levels = { 1600, 1559, 1518, 1484 };
                for (int i = 0; i < 4; i++) g.S.HeroLevels[i] = levels[i];
                g.S.Traditions[1] = 1; // twice the tonic: the slinger swings every 0.12 s
                g.S.Stage = g.S.MaxStage = g.S.BestStageEver = 10;
                g.S.EnsureFamily(); g.ResetCombat(); g.RefreshHeroStats(true);
                for (int k = 0; k < 400 && g.Enemies.Count == 0; k++) g.Tick(0.01);
                var boss = g.Enemies[0];
                boss.MaxHp = boss.Hp = 1e300; boss.Atk = 0; boss.Affix = EliteAffix.None; boss.Named = false; boss.Trait = boss.Trait2 = boss.LapTrait = boss.LapEcho = EnemyTrait.None;
                int from = g.Heroes.Take(4).Sum(u => u.AttackCount);
                double dmg = 0; g.Events.Clear();
                for (int n = (int)Math.Round(300 / dt); n > 0; n--)
                {
                    g.Tick(dt);
                    foreach (var e in g.Events) if (e.Type == GameEventType.HeroAttack) dmg += e.V;
                    g.Events.Clear(); boss.Hp = 1e300;
                }
                int swings = g.Heroes.Take(4).Sum(u => u.AttackCount) - from;
                if (dt == Real) { swings0 = swings; dmg0 = dmg; continue; }
                A.Near(1, swings / (double)swings0, 0.01, "swings in 300 s at a tick of " + dt + " against the game's own");
                A.Near(1, dmg / dmg0, 0.03, "damage in 300 s at a tick of " + dt + " against the game's own");
            }
        }

        [Test] public static void Stages_PassAtTheSamePace_AtAnyTick()
        {
            double stages0 = 0;
            foreach (double dt in new[] { Real, 0.2, 0.25, 0.5 })
            {
                var g = Game.NewGame(1);
                g.RecordCombatEvents = false; g.S.AutoLevel = false;
                for (int i = 0; i < 4; i++) g.S.HeroLevels[i] = 2000; // everything falls in one blow: only the clocks count
                g.S.Prestiges = 1; g.S.BestStageEver = 100000; g.S.FirstGuestCame = true;
                g.S.Stage = g.S.MaxStage = 11;
                g.S.EnsureFamily(); g.ResetCombat(); g.RefreshHeroStats(true);
                for (int n = (int)Math.Round(600 / dt); n > 0; n--) { g.Tick(dt); g.Events.Clear(); }
                double stages = g.S.Stage - 11;
                if (dt == Real) { stages0 = stages; A.True(stages > 100, "stages passed: " + stages); continue; }
                A.Near(1, stages / stages0, 0.05, "stages passed in 600 s at a tick of " + dt + " (" + stages + ") against the game's own (" + stages0 + ")");
            }
        }

        [Test] public static void Offline_KeepsPaceWithOnline()
        {
            double on = 0, off = 0; // several saves: one alone is at the mercy of its dice
            for (ulong seed = 8000; seed < 8036; seed++) // one save swings by +-10%: four were not enough (32 seeds: 0.995)
            {
                var g = Play(Game.NewGame(seed), 3, 0.2);
                g.S.AutoMigrate = true;
                string save = Kit.Save(g);
                var a = new Game(SaveCodec.Deserialize(save)) { RecordCombatEvents = false };
                var b = new Game(SaveCodec.Deserialize(save));
                double k = g.S.TotalKills;
                for (int n = (int)(7200 / 0.05); n > 0; n--) { a.Tick(Real); a.Events.Clear(); }
                b.SimulateOffline(7200);
                on += a.S.TotalKills - k; off += b.S.TotalKills - k;
            }
            A.Near(1, off / on, 0.05, "kills in two hours away (" + off + ") against two hours with the window open (" + on + ")");
        }

        [Test] public static void Poison_DealsTheSameAtAnyTick()
        {
            foreach (double dt in new[] { Real, 0.05, 0.2, 0.25, 0.5 })
            {
                var g = Kit.Mighty(1, 1, 50);
                Kit.Foe(g); g.SpawnedThisStage = 1000; g.TransitionTimer = 0;
                var u = g.Heroes[0];
                u.MaxHp = u.Hp = 1e6; u.PoisonDps = 100; u.PoisonTimer = 0.9;
                foreach (var h in g.Heroes) h.Cooldown = 1000; // no herbs
                for (int n = (int)Math.Round(2 / dt); n > 0; n--) g.Tick(dt);
                A.Near(90, 1e6 - u.Hp, 1, "0.9 s of 100 poison a second at a tick of " + dt);
            }
        }
    }
}
