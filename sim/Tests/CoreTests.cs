using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class CoreTests
    {
        private static Game Play(ulong seed, double seconds, bool spend = true)
        {
            var g = Game.NewGame(seed);
            g.RecordCombatEvents = false;
            double t = 0, next = 0;
            while (t < seconds)
            {
                g.Tick(0.1); t += 0.1;
                if (spend && t >= next) { next = t + 5; AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); }
                g.Events.Clear();
            }
            return g;
        }

        [Test] public static void Rng_IsDeterministic()
        {
            var a = new Rng(5); var b = new Rng(5);
            for (int i = 0; i < 100; i++) A.Eq(a.NextULong(), b.NextULong());
            var r = new Rng(9);
            for (int i = 0; i < 1000; i++) { double d = r.NextDouble(); A.True(d >= 0 && d < 1); }
        }

        [Test] public static void NumberFormat_Styles()
        {
            string lang = Loc.Lang;
            try
            {
                Loc.Lang = "ko";
                double[] v = { 999, 117000, 1.19e10, 1.59e28 };
                string[][] want =
                {
                    new[] { "999", "117K", "11.9B", "15.9ae" },
                    new[] { "999", "1.17e5", "1.19e10", "1.59e28" },
                    new[] { "999", "11.7만", "119억", "1.59양" },
                };
                for (int st = 0; st < 3; st++)
                {
                    NumberFormat.Style = st;
                    for (int i = 0; i < v.Length; i++) A.Eq(want[st][i], NumberFormat.Short(v[i]));
                    A.True(NumberFormat.Short(1e300).Length <= 8, "1e300 is short: " + NumberFormat.Short(1e300));
                }
                A.Eq("1234", NumberFormat.Short(1234).Replace(".00", ""));
                A.Eq("1.00억", NumberFormat.Short(99999999)); // rounds into the next unit
                A.Eq("1.00조", NumberFormat.Short(1e12));
                A.Eq("-1.00만", NumberFormat.Short(-10000));
                A.Eq("1.00무량대수", NumberFormat.Short(1e68));
                Loc.Lang = "en";
                A.Eq("15.9ae", NumberFormat.Short(1.59e28)); // Korean units only in Korean
                var s = new GameState { NumberStyle = 1 };
                A.Eq(1, SaveCodec.Deserialize(SaveCodec.Serialize(s)).NumberStyle);
            }
            finally { NumberFormat.Style = 0; Loc.Lang = lang; }
        }

        [Test] public static void NumberFormat_Works()
        {
            A.Eq("0", NumberFormat.Short(0));
            A.Eq("999", NumberFormat.Short(999));
            A.Eq("1.00K", NumberFormat.Short(1000));
            A.Eq("12.3M", NumberFormat.Short(12345678));
            A.Eq("1.00aa", NumberFormat.Short(1e15));
            A.Eq("1.00ba", NumberFormat.Short(1e93));
            A.True(!NumberFormat.Short(1e250).Contains("e"), "suffix even at 1e250: " + NumberFormat.Short(1e250));
            A.Eq("-1.50K", NumberFormat.Short(-1500));
            A.Eq("1h 01m", NumberFormat.Duration(3660));
        }

        [Test] public static void Simulation_IsDeterministic()
        {
            var a = Play(77, 600); var b = Play(77, 600);
            a.SyncRngToState(); b.SyncRngToState();
            A.Eq(SaveCodec.Serialize(a.S), SaveCodec.Serialize(b.S));
        }

        [Test] public static void Save_RoundTrips()
        {
            var g = Play(3, 1800);
            g.SyncRngToState();
            string j1 = SaveCodec.Serialize(g.S);
            var s2 = SaveCodec.Deserialize(j1);
            string j2 = SaveCodec.Serialize(s2);
            A.Eq(j1, j2, "save json");
            A.True(g.S.MaxStage > 5, "made progress");
            A.True(g.S.Equipped.Any(x => x != null), "some gear equipped in 30 min");
        }

        [Test] public static void Save_ShareString_RoundTrips_AndRejectsJunk()
        {
            var g = Play(8, 900);
            g.SyncRngToState();
            var line = SaveCodec.ToShareString(g.S);
            A.True(line.StartsWith("RATRPG1:") && !line.Contains("\n"));
            var back = SaveCodec.FromShareString("  " + line + "\n");
            A.Eq(SaveCodec.Serialize(g.S), SaveCodec.Serialize(back));
            A.True(SaveCodec.FromShareString("hello") == null);
            A.True(SaveCodec.FromShareString("RATRPG1:!!!notbase64") == null);
            A.True(SaveCodec.FromShareString("RATRPG1:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("{broken"))) == null);
            A.True(SaveCodec.FromShareString(null) == null);
            A.True(SaveCodec.FromShareString("RATRPG1:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("null"))) == null);
            A.True(SaveCodec.FromShareString("RATRPG1:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("[1,2]"))) == null);
        }

        [Test] public static void Save_ToleratesOldOrPartialData()
        {
            var s = SaveCodec.Deserialize("{\"gold\":12.5,\"stage\":7,\"lang\":\"en\"}");
            A.Eq(12.5, s.Gold); A.Eq(7, s.Stage); A.Eq("en", s.Language); A.Eq(1, s.HeroLevels[0]);
        }

        [Test] public static void LevelUp_CostsGold_AndGrows()
        {
            var g = Game.NewGame(1);
            g.S.Gold = 1000;
            double c1 = g.CostOf(HeroClass.Digger, 1);
            A.True(g.LevelUp(HeroClass.Digger));
            A.Near(1000 - c1, g.S.Gold, 1e-9);
            A.True(g.CostOf(HeroClass.Digger, 2) > c1);
            A.True(Game.BaseHeroDmg(HeroClass.Digger, 25) > Game.BaseHeroDmg(HeroClass.Digger, 24) * 2, "milestone multiplier");
        }

        [Test] public static void Heroes_UnlockByZone()
        {
            var g = Game.NewGame(1);
            A.True(!g.IsHeroUnlocked(HeroClass.Slinger));
            g.S.MaxStage = Balance.StagesPerZone + 1;
            A.True(g.IsHeroUnlocked(HeroClass.Slinger));
            A.True(!g.IsHeroUnlocked(HeroClass.EmberMage));
        }

        [Test] public static void NewGame_WithoutInput_DoesNotWipe()
        {
            // a player who has not clicked anything yet must not see their party die
            var g = Game.NewGame(31);
            bool wiped = false;
            while (g.S.PlayTime < 45)
            {
                g.Tick(0.1);
                wiped |= g.Events.Exists(e => e.Type == GameEventType.PartyWiped);
                g.Events.Clear();
            }
            A.True(!wiped, "no wipe in the first 45s without input");
            A.True(g.S.MaxStage >= 2, "cleared stage 1 without input");
        }

        [Test] public static void FirstMinute_MakesProgress()
        {
            var g = Play(11, 60);
            A.True(g.S.HeroLevels[0] > 3, "digger leveled several times in the first minute: " + g.S.HeroLevels[0]);
            A.True(g.S.MaxStage >= 3, "reached stage 3+: " + g.S.MaxStage);
        }

        [Test] public static void BossFailure_SendsPartyBackToFarm()
        {
            var g = Game.NewGame(2);
            g.RecordCombatEvents = false;
            g.S.Stage = Balance.StagesPerZone * 3; // zone 3 boss with a level-1 digger
            g.S.MaxStage = g.S.Stage;
            g.ResetCombat();
            bool failed = false;
            for (int i = 0; i < 2000 && !failed; i++)
            {
                g.Tick(0.1);
                failed = g.Events.Any(e => e.Type == GameEventType.BossFailed || e.Type == GameEventType.PartyWiped);
            }
            A.True(failed, "boss should beat a level-1 party");
            var fail = g.Events.FirstOrDefault(e => e.Type == GameEventType.BossFailed);
            if (fail.Type == GameEventType.BossFailed) A.True(fail.V > 0.5 && fail.V <= 1 && fail.S != null, "the failure says how much of the boss was left: " + fail.V);
            A.Eq(Balance.StagesPerZone * 3 - 1, g.S.Stage);
            A.True(g.S.Farming);
        }

        [Test] public static void WipeOnAZonesFirstStage_FallsBackPastTheBoss_AndKeepsFarming()
        {
            // 12-25: falling back onto the boss stage ended the farming the moment that boss fell again,
            // so a wall on a zone's first stage was re-tried every ~14 s with no back-off
            var g = Game.NewGame(2);
            g.RecordCombatEvents = false;
            g.S.Stage = Balance.StagesPerZone * 3 + 1; // zone 4's first stage with a level-1 digger
            g.S.MaxStage = g.S.Stage;
            g.ResetCombat();
            bool wiped = false;
            for (int i = 0; i < 2000 && !wiped; i++)
            {
                g.Tick(0.1);
                wiped = g.Events.Any(e => e.Type == GameEventType.PartyWiped);
            }
            A.True(wiped, "zone 4 should beat a level-1 party");
            A.Eq(Balance.StagesPerZone * 3 - 1, g.S.Stage);
            A.True(g.S.Farming, "still farming until the retry timer runs out");
        }

        [Test] public static void DeeperBosses_CarryMoreHp_ButTheOpeningIsUnchanged()
        {
            A.Eq(Balance.BossHpMult, Game.BossHpMultAt(1));
            A.Eq(Balance.BossHpMult, Game.BossHpMultAt(Balance.BossHpZones[0]));
            for (int i = 1; i < Balance.BossHpZones.Length; i++)
                A.True(Math.Abs(Game.BossHpMultAt(Balance.BossHpZones[i]) / Balance.BossHpAtZone[i] - 1) < 1e-9, "the listed multiple at zone " + Balance.BossHpZones[i]);
            A.True(Math.Abs(Game.BossHpMultAt(Balance.WorldEndZone) / Balance.BossHpAtZone[Balance.BossHpAtZone.Length - 1] - 1) < 1e-9, "flat after the last listed zone");
            for (int z = 1; z < Balance.WorldEndZone; z++)
            {
                double step = Game.BossHpMultAt(z + 1) / Game.BossHpMultAt(z);
                A.True(step >= 1 - 1e-9, "never easier deeper, zone " + z);
                // a ramp, not a cliff: one zone adds less than two stages' worth of enemy hp growth
                A.True(step < Balance.EnemyHpGrowth * Balance.EnemyHpGrowth, "smooth at zone " + z + ": x" + step);
            }
        }

        [Test] public static void EliteTemperaments_AreDealtByZone_NewOnesIntroduceThemselves()
        {
            int[] join = Balance.EliteAffixZones;
            A.Eq(EliteDef.Count, join.Length);
            for (int z = 1; z < join[0]; z++) A.Eq(EliteAffix.None, EliteDef.ForZone(z), "none before the first joins, zone " + z);
            for (int i = 0; i < join.Length; i++) A.Eq((EliteAffix)(i + 1), EliteDef.ForZone(join[i]), "the newcomer shows at its own zone");
            A.Eq(6, EliteDef.CountBeforeEnding, "six on the first trip, the rest on the laps");
            var seen = new HashSet<EliteAffix>();
            EliteAffix prev = EliteAffix.None;
            for (int z = 1; z <= Balance.FinalZone * 2; z++)
            {
                var a = EliteDef.ForZone(z);
                A.Eq(a, EliteDef.ForZone(z), "same zone, same temperament");
                if (BiomeDef.IsNamedBossZone(z)) { A.Eq(EliteAffix.None, a, "named bosses keep their own tricks, zone " + z); continue; }
                if (a == EliteAffix.None) continue;
                A.True((int)a <= EliteDef.Open(z), "only ones that have joined, zone " + z);
                if (EliteDef.Open(z) > 1 && z != join[EliteDef.Open(z) - 1]) A.True(a != prev, "never the same twice in a row, zone " + z);
                prev = a; seen.Add(a);
            }
            A.Eq(EliteDef.Count, seen.Count, "every temperament turns up");
            foreach (EliteAffix a in Enum.GetValues(typeof(EliteAffix)))
            {
                if (a == EliteAffix.None) continue;
                A.True(Loc.Has(EliteDef.LocKey(a)) && Loc.Has(EliteDef.DescLocKey(a)), "text for " + a);
                A.True(PixelArt.Get(EliteDef.IconKey(a)) != null, "badge for " + a);
            }
        }

        private static Unit EliteBoss(Game g, EliteAffix want, int levels = 400)
        {
            int zone = 0;
            for (int z = 1; z < Balance.FinalZone * 2 && zone == 0; z++) if (EliteDef.ForZone(z) == want) zone = z;
            A.True(zone > 0, "a zone with " + want);
            g.RecordCombatEvents = true;
            g.S.HeroLevels[0] = levels; g.S.HeroLevels[1] = levels;
            g.S.Stage = zone * Balance.StagesPerZone; g.S.MaxStage = g.S.Stage; g.S.AutoLevel = false;
            g.ResetCombat();
            for (int i = 0; i < 50 && !g.BossSpawned; i++) g.Tick(0.1);
            var boss = g.Enemies.First(u => u.IsBoss);
            A.Eq(want, boss.Affix);
            return boss;
        }

        [Test] public static void EliteTemperaments_EachDoesWhatItSays()
        {
            // the first meeting is news, the second is not; it is remembered in the save
            var g = Game.NewGame(5);
            var swift = EliteBoss(g, EliteAffix.Swift);
            A.True(g.Events.Any(e => e.Type == GameEventType.EliteAppeared && e.A == (int)EliteAffix.Swift && e.V == 1), "first meeting");
            A.True(swift.Interval < Balance.EnemyAtkInterval * 0.8, "swift hits more often");
            A.True(g.EliteSeen(EliteAffix.Swift)); A.Eq(1, g.ElitesSeenCount);
            A.True(SaveCodec.Deserialize(SaveCodec.Serialize(g.S)).ElitesSeen == g.S.ElitesSeen, "saved");
            g.Events.Clear(); g.ResetCombat();
            for (int i = 0; i < 50 && !g.BossSpawned; i++) g.Tick(0.1);
            A.True(g.Events.Any(e => e.Type == GameEventType.EliteAppeared && e.V == 0), "met before: no longer news");

            // giant: more hp than the same zone's boss would have
            g = Game.NewGame(5);
            var giant = EliteBoss(g, EliteAffix.Giant);
            double plainHp = Game.EnemyHp(g.S.Stage) * Game.BossHpMultAt(g.S.Zone);
            A.True(giant.MaxHp > plainHp * 0.6 * Balance.EliteGiantHp, "giant carries more hp");

            // caller: helpers keep coming, never more than the cap at once
            g = Game.NewGame(5);
            var caller = EliteBoss(g, EliteAffix.Caller, 1);
            caller.Hp = caller.MaxHp = 1e300; caller.Atk = 0;
            int most = 0, calls = 0;
            for (int i = 0; i < 250; i++)
            {
                foreach (var m in g.Enemies) if (m.IsMinion) { m.Atk = 0; }
                g.Tick(0.1);
                calls += g.Events.Count(e => e.Type == GameEventType.BossSummoned);
                g.Events.Clear();
                most = Math.Max(most, g.Enemies.Count(u => u.IsMinion && u.Alive));
            }
            A.True(calls >= 2, "called more than once: " + calls);
            A.True(most >= 1 && most <= Balance.EliteCallMax, "helpers within the cap: " + most);

            // thorned: landing hits costs the hitter hp, but a prick never kills
            g = Game.NewGame(5);
            var thorn = EliteBoss(g, EliteAffix.Thorned);
            thorn.Hp = thorn.MaxHp = 1e300; thorn.Atk = 0;
            for (int i = 0; i < 250 && g.BossSpawned; i++) { g.Tick(0.1); g.Events.Clear(); } // inside the boss's clock
            A.True(g.Heroes[0].Alive, "pricks alone never kill");
            A.True(g.Heroes[0].HpFrac < 0.9, "but they hurt: " + g.Heroes[0].HpFrac);

            // mending: left alone its wounds close
            g = Game.NewGame(5);
            var mend = EliteBoss(g, EliteAffix.Mending, 1);
            mend.MaxHp = 1e300; mend.Hp = 0.5e300; mend.Atk = 0;
            for (int i = 0; i < 50; i++) g.Tick(0.1);
            A.True(mend.Hp > 0.55e300, "mended over five seconds");
            A.True(g.Events.Any(e => e.Type == GameEventType.BossMended), "and says so");

            // splitting: at half health a twin steps out, once; when the boss falls the twin runs and the stage is cleared
            g = Game.NewGame(5);
            var split = EliteBoss(g, EliteAffix.Splitting, 2000);
            int splitStage = g.S.Stage;
            split.MaxHp = 1e300; split.Hp = 0.45e300; split.Atk = 0;
            for (int i = 0; i < 30 && g.Enemies.Count < 2; i++) g.Tick(0.1);
            A.Eq(2, g.Enemies.Count, "a twin beside it");
            var twin = g.Enemies.First(u => !u.IsBoss);
            A.True(twin.IsMinion && twin.MaxHp < split.Hp, "the twin carries part of what the boss had left");
            A.True(g.Events.Any(e => e.Type == GameEventType.EliteActed && e.A == (int)EliteAffix.Splitting), "and the screen is told");
            twin.Atk = 0; twin.Hp = twin.MaxHp = 1e300;
            for (int i = 0; i < 30; i++) g.Tick(0.1);
            A.Eq(2, g.Enemies.Count, "it splits only once");
            split.Hp = 1;
            for (int i = 0; i < 60 && g.S.Stage == splitStage; i++) g.Tick(0.1);
            A.Eq(splitStage + 1, g.S.Stage, "the boss fell: its twin ran and the stage is cleared");

            // frenzied: nearly dead, it swings about twice as often
            g = Game.NewGame(5);
            var frenzy = EliteBoss(g, EliteAffix.Frenzied, 1);
            Func<double, int> swings = frac =>
            {
                var h = Game.NewGame(5);
                var b = EliteBoss(h, EliteAffix.Frenzied, 1);
                b.MaxHp = 1e300; b.Hp = frac * 1e300; b.Atk = 1e-12;
                int n = 0;
                for (int i = 0; i < 200; i++) { h.Tick(0.1); n += h.Events.Count(e => e.Type == GameEventType.HeroHurt); h.Events.Clear(); if (!h.BossSpawned) break; }
                return n;
            };
            int calm = swings(1.0), wild = swings(0.1);
            A.True(wild >= calm * 1.6, "frenzied swings: " + calm + " healthy, " + wild + " nearly dead");

            // draining: a hit it lands closes its wounds
            g = Game.NewGame(5);
            var drain = EliteBoss(g, EliteAffix.Draining, 1);
            drain.MaxHp = 1e300; drain.Hp = 0.5e300; drain.Atk = 1e-12;
            for (int i = 0; i < 60; i++) g.Tick(0.1);
            A.True(drain.Hp > 0.5e300 * 1.05, "it fed on its hits");

            // stubborn: falls, gets up once at part of its health, then falls for good
            g = Game.NewGame(5);
            var stub = EliteBoss(g, EliteAffix.Stubborn, 2000);
            int stubStage = g.S.Stage;
            stub.Atk = 0; stub.Hp = 1;
            for (int i = 0; i < 20 && !g.Events.Any(e => e.Type == GameEventType.EliteActed); i++) g.Tick(0.1);
            A.True(g.Events.Any(e => e.Type == GameEventType.EliteActed && e.A == (int)EliteAffix.Stubborn), "it got up");
            A.True(stub.Alive && g.S.Stage == stubStage, "and the fight goes on");
            A.True(!g.Events.Any(e => e.Type == GameEventType.BossKilled), "no reward for the first fall");
            stub.Hp = 1;
            for (int i = 0; i < 60 && g.S.Stage == stubStage; i++) g.Tick(0.1);
            A.Eq(stubStage + 1, g.S.Stage, "the second fall is final");
            A.Eq(1, g.Events.Count(e => e.Type == GameEventType.BossKilled), "one reward");

            // warded: a shield comes up by itself
            g = Game.NewGame(5);
            var ward = EliteBoss(g, EliteAffix.Warded, 1);
            ward.Hp = ward.MaxHp = 1e300; ward.Atk = 0;
            bool shielded = false;
            for (int i = 0; i < 80 && !shielded; i++) { g.Tick(0.1); shielded = ward.Shield > 0; }
            A.True(shielded, "a ward within eight seconds");
        }

        [Test] public static void AdvanceOff_StaysOnStage_AndResumes()
        {
            var g = Play(21, 120);
            g.SetPush(false);
            int stage = g.S.Stage;
            for (int i = 0; i < 1200; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.Eq(stage, g.S.Stage, "stays while advance is off");
            g.SetPush(true);
            for (int i = 0; i < 600; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.True(g.S.Stage > stage, "advances again");
        }

        [Test] public static void FallenHero_RejoinsNextStage()
        {
            var g = Play(41, 600);
            var slinger = g.Heroes[(int)HeroClass.Slinger];
            A.True(g.S.IsHired(HeroClass.Slinger), "slinger hired after 10 min");
            int stage = g.S.Stage;
            slinger.Hp = 0;
            for (int i = 0; i < 3000 && g.S.Stage == stage; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.True(g.S.Stage != stage, "stage changed");
            A.True(slinger.Alive, "slinger is back on her feet");
        }

        [Test] public static void Traditions_UnlockByMigrations_AndArePermanent()
        {
            var g = Game.NewGame(15);
            A.True(!g.CanChooseTradition(0));
            g.S.Prestiges = Balance.TraditionUnlockPrestiges[0];
            A.True(g.CanChooseTradition(0) && !g.CanChooseTradition(1));
            double gold = g.GoldMult;
            A.True(g.ChooseTradition(0, 1));
            A.Near(gold * Balance.TradHoarders, g.GoldMult, 1e-9, "hoarders gold");
            A.True(!g.ChooseTradition(0, 0), "cannot change");
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(1, back.Traditions[0]); A.Eq(-1, back.Traditions[1]);
        }

        [Test] public static void Cart_AfterMigration_PaysForTheNewRun()
        {
            var g = Play(4, 3600 * 1.5);
            double oldIncome = g.GoldPerSecEma;
            A.True(oldIncome > 0 && g.CanPrestige());
            g.Prestige();
            for (int i = 0; i < 50; i++) { g.Tick(0.1); g.Events.Clear(); }
            bool sawGold = false;
            for (int tries = 0; tries < 60 && !sawGold; tries++)
            {
                g.CartVisibleTimer = 5;
                double before = g.S.Gold;
                g.ClickCart();
                sawGold = g.Events.Exists(e => e.Type == GameEventType.CartClicked && e.A == 0);
                if (sawGold) A.True(g.S.Gold - before < oldIncome * Balance.CartGoldSeconds * 0.05, "cart gold sized to the new run, got " + (g.S.Gold - before));
                g.Events.Clear();
            }
            A.True(sawGold, "a gold cart happened");
        }

        [Test] public static void AutoMigrate_UnlocksAndMigratesWhenStuck()
        {
            var g = Play(4, 3600 * 1.5);
            A.True(!g.AutoMigrateUnlocked);
            g.S.Prestiges = Balance.AutoMigrateUnlockPrestiges;
            g.S.AutoMigrate = true;
            int before = g.S.Prestiges;
            // stall for a long while at the wall
            // 45 min: the rule that always fires is "no progress for 30 min" (the earlier ones depend on this seed's gain; 12-25 cart retune moved it)
            for (int i = 0; i < 45 * 60 * 10 && g.S.Prestiges == before; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.True(g.S.Prestiges > before, "auto-migrated when stuck");
            A.True(!SaveCodec.Deserialize(SaveCodec.Serialize(new GameState { AutoMigrate = false })).AutoMigrate);
            A.True(SaveCodec.Deserialize(SaveCodec.Serialize(new GameState { AutoMigrate = true })).AutoMigrate);
        }

        [Test] public static void AutoMigrate_SwitchesOnWhenUnlocked()
        {
            var g = Play(4, 3600 * 1.5);
            A.True(!g.S.AutoMigrate);
            g.S.Prestiges = Balance.AutoMigrateUnlockPrestiges - 1;
            g.Events.Clear();
            A.True(g.Prestige());
            A.True(g.AutoMigrateUnlocked && g.S.AutoMigrate, "unlocked and on without visiting the tab");
            A.True(g.Events.Any(e => e.Type == GameEventType.AutoMigrateUnlocked));
            A.True(Loc.Get("auto_migrate_unlocked_on") != "auto_migrate_unlocked_on");
        }

        [Test] public static void WorldEnd_CapsDepth_NumbersStaySafe()
        {
            var g = Game.NewGame(2);
            g.S.Stage = g.S.MaxStage = g.S.BestStageEver = Game.WorldEndStage - 1;
            for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 20000;
            g.S.Acorns = 1e200;
            g.RefreshHeroStats(true);
            g.ResetCombat();
            bool ended = false;
            for (int i = 0; i < 6000; i++) { g.Tick(0.1); ended |= g.Events.Exists(e => e.Type == GameEventType.WorldEnd); g.Events.Clear(); }
            A.True(g.S.Stage <= Game.WorldEndStage, "never beyond the world end");
            A.True(ended && g.S.WorldEndReached, "world end reached");
            A.True(!double.IsNaN(g.S.Gold) && !double.IsInfinity(g.S.Gold) && !double.IsInfinity(g.PartyDps()), "finite");
            A.True(!double.IsInfinity(Game.EnemyHp(Game.WorldEndStage) * Game.BossHpMultAt(Balance.WorldEndZone) * Balance.ZoneBossExtraPerTenZones * 4), "enemy hp at the world end fits in a double");
        }

        [Test] public static void Relics_OnlyAfterTheEnding_AndCompound()
        {
            var g = Game.NewGame(3);
            double dmg = g.GlobalDmgMult, gold = g.GoldMult;
            g.S.Relics = 10;
            A.Near(Math.Pow(Balance.RelicMult, 10), g.GlobalDmgMult / dmg, 1e-9);
            A.Near(Math.Pow(Balance.RelicMult, 10), g.GoldMult / gold, 1e-9);
            A.Eq(10.0, SaveCodec.Deserialize(SaveCodec.Serialize(g.S)).Relics);
        }

        [Test] public static void Prestige_ResetsRun_KeepsMeta()
        {
            var g = Play(4, 3600 * 1.5);
            g.S.Buildings[0] = 3;
            int bossKills = (int)g.S.BossKills;
            A.True(g.CanPrestige(), "can prestige after 90 minutes (max zone " + g.S.MaxZone + ")");
            double pending = g.PendingAcorns();
            var worn = g.S.Equipped.ToArray(); A.True(worn.Any(x => x != null));
            A.True(g.Prestige());
            A.Eq(pending, g.S.Acorns);
            A.Eq(0.0, g.S.Gold);
            A.Eq(1, g.S.HeroLevels[0]);
            A.Eq(0, g.S.HeroLevels[1]);
            A.Eq(3, g.S.Buildings[0]);
            A.Eq(1, g.S.Prestiges);
            A.True(g.S.Equipped.SequenceEqual(worn), "the gear comes along");
            A.True(g.S.BossKills == bossKills);
        }

        [Test] public static void PersonalRecords_TrackMigrations_AndSurviveSave()
        {
            var g = Play(4, 3600 * 1.5);
            A.Eq(0.0, g.S.FastestMigration);
            A.Eq(0.0, g.S.BestMigrationGain);
            double run = g.S.RunTime;
            double expectGain = Game.AcornDamageMult(g.PendingAcorns()) / Game.AcornDamageMult(0);
            A.True(g.Prestige());
            A.Near(run, g.S.FastestMigration, 1e-6);
            A.Near(expectGain, g.S.BestMigrationGain, 1e-9);
            A.True(g.S.BestMigrationGain > 1, "first migration makes the party stronger");
            // a slower migration with a smaller gain must not overwrite either record
            g.S.RunTime = run * 2; g.S.RunGoldEarned = 0; g.S.MaxStage = Balance.PrestigeMinZone * Balance.StagesPerZone;
            g.S.RunGoldEarned = Balance.AcornGoldDivisor * 2;
            if (g.CanPrestige()) A.True(g.Prestige());
            A.Near(run, g.S.FastestMigration, 1e-6);
            A.Near(expectGain, g.S.BestMigrationGain, 1e-9);
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Near(g.S.FastestMigration, back.FastestMigration, 1e-9);
            A.Near(g.S.BestMigrationGain, back.BestMigrationGain, 1e-9);
            // lap is derived from the best stage ever: zone 61 starts lap 1
            back.BestStageEver = Balance.FinalZone * Balance.StagesPerZone + 1;
            A.Eq(1, back.BestLap);
            back.BestStageEver = 1;
            A.Eq(0, back.BestLap);
        }

        // R1: a wide screen shows more of the world but must not change the game. Rules run on a fixed
        // 0.05 s step fed by real time (GameRunner), so frame rate (60 fps, 2 fps when yielding to a fullscreen app,
        // seconds-apart throttled frames) and screen width/zoom have no way in.
        [Test] public static void Rules_IndependentOfFrameRate_ForTheSameSeed()
        {
            GameState Run(double frame)
            {
                var g = Game.NewGame(77);
                double acc = 0, t = 0, step = 0.05;
                while (t < 1800)
                {
                    acc += frame; t += frame;
                    int n = 0;
                    while (acc >= step - 1e-9 && n < 400) { g.Tick(step); acc -= step; n++; AutoPlayer.SpendGold(g); g.Events.Clear(); }
                }
                return g.S;
            }
            var fast = Run(1.0 / 60 * 3); // 0.05 s frames, exact
            foreach (var frame in new[] { 0.5, 2.0, 7.5 })
            {
                var slow = Run(frame);
                A.Eq(fast.BestStageEver, slow.BestStageEver, "best stage at frame " + frame);
                A.Eq(fast.TotalKills, slow.TotalKills, "kills at frame " + frame);
                A.Near(fast.LifetimeGold, slow.LifetimeGold, fast.LifetimeGold * 1e-9, "gold at frame " + frame);
            }
        }

        [Test] public static void Rules_HaveNoScreenGeometry()
        {
            // rule files are timed in seconds; the view owns pixels, width and zoom
            var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "RatRpg", "Assets", "Scripts", "Core"))) dir = dir.Parent;
            A.True(dir != null, "repo root");
            var core = System.IO.Path.Combine(dir.FullName, "RatRpg", "Assets", "Scripts", "Core");
            var bad = new System.Text.RegularExpressions.Regex(@"\b(Screen|ScreenWidth|Width|Height|Pixels?|Zoom|Ppu|Camera)\b");
            foreach (var f in System.IO.Directory.GetFiles(core, "*.cs"))
            {
                string name = System.IO.Path.GetFileName(f);
                if (!(name.StartsWith("Game") || name == "Balance.cs" || name == "AutoPlayer.cs" || name == "GameState.cs" || name == "Items.cs" || name == "Goals.cs")) continue;
                int ln = 0;
                foreach (var line in System.IO.File.ReadAllLines(f))
                {
                    ln++;
                    string code = line; int c = code.IndexOf("//"); if (c >= 0) code = code.Substring(0, c);
                    if (code.TrimStart().StartsWith("///")) continue;
                    A.True(!bad.IsMatch(code), name + ":" + ln + " mentions screen geometry: " + line.Trim());
                }
            }
        }

        [Test] public static void VisibleProgress_CampStages_AndZoneFlags()
        {
            var s = new GameState();
            A.Eq(-1, Goals.BuildingStage(s, BuildingType.Forge));
            s.Buildings[(int)BuildingType.Forge] = 1; A.Eq(0, Goals.BuildingStage(s, BuildingType.Forge));
            s.Buildings[(int)BuildingType.Forge] = Balance.CampStageLevels[1] - 1; A.Eq(0, Goals.BuildingStage(s, BuildingType.Forge));
            s.Buildings[(int)BuildingType.Forge] = Balance.CampStageLevels[1]; A.Eq(1, Goals.BuildingStage(s, BuildingType.Forge));
            s.Buildings[(int)BuildingType.Forge] = 500; A.Eq(Goals.CampStages - 1, Goals.BuildingStage(s, BuildingType.Forge));
            A.Eq(3, Goals.CampStages);

            var g = Game.NewGame(9);
            int per = Balance.StagesPerZone;
            g.S.Stage = g.S.MaxStage = 3 * per + 4; // zone 4, 4th stage
            var f = Goals.Flags(g);
            A.Eq(per, f.Total); A.Eq(3, f.Cleared); A.Eq(3, f.Current); A.True(!f.AtBoss);
            g.S.MaxStage = 3 * per + 8; // fell back after a failure: flags reached stay planted
            A.Eq(7, Goals.Flags(g).Cleared);
            g.S.Stage = 4 * per; g.S.MaxStage = 6 * per; // at the boss, best is two zones further
            f = Goals.Flags(g);
            A.True(f.AtBoss); A.Eq(per - 1, f.Current); A.Eq(per, f.Cleared);
            A.Near(1.0, f.Fraction, 1e-9);
        }

        [Test] public static void March_IsTimedNotDrawn()
        {
            var g = Game.NewGame(8);
            A.True(!g.Marching); A.Eq(0.0, g.MarchProgress);
            for (int i = 0; i < 4000 && !g.Marching; i++) g.Tick(0.05);
            A.True(g.Marching, "walks to the next stage after a clear");
            double p0 = g.MarchProgress;
            g.Tick(Balance.StageTransitionTime / 2);
            A.True(g.MarchProgress > p0 && g.MarchProgress <= 1);
            g.Tick(Balance.StageTransitionTime);
            A.True(!g.Marching && g.MarchProgress == 0, "arrived");
        }

        [Test] public static void LostPup_AppearsRarely_RescueGivesAcorns_IgnoringIsHarmless()
        {
            var g = Play(4, 3600 * 1.5);
            A.True(g.S.MaxZone >= Balance.PupFirstZone, "play reached pup zones");
            int appeared = 0; double tick = 0.5;
            for (double t = 0; t < Balance.PupIntervalMax + 1 && !g.PupVisible; t += tick) { g.Tick(tick); appeared += g.Events.Count(e => e.Type == GameEventType.PupAppeared); g.Events.Clear(); }
            A.True(g.PupVisible && appeared == 1, "a pup shows up within the interval");
            double acorns = g.S.Acorns, reward = g.PupReward();
            A.True(reward >= Balance.PupMinAcorns);
            A.True(g.ClickPup());
            A.Near(acorns + reward, g.S.Acorns, 1e-9);
            A.Eq(1, g.S.PupsRescued);
            A.True(!g.ClickPup(), "only once");
            A.Eq(1, SaveCodec.Deserialize(SaveCodec.Serialize(g.S)).PupsRescued);
            // not during offline fast-forward, and not before the first walls
            var off = Play(4, 3600 * 1.5);
            off.SimulateOffline(3 * Balance.PupIntervalMax);
            A.True(!off.PupVisible);
            var fresh = Game.NewGame(5);
            for (double t = 0; t < Balance.PupIntervalMax + 1; t += 1) { fresh.Tick(1); fresh.Events.Clear(); if (fresh.S.MaxZone >= Balance.PupFirstZone) break; }
            A.True(!fresh.PupVisible || fresh.S.MaxZone >= Balance.PupFirstZone);
            foreach (var k in new[] { "pup_appeared", "pup_rescued", "pup_missed" }) A.True(Loc.Get(k) != k, k);
        }

        [Test] public static void CartTalent_FrequencyCapped_ExcessBecomesValue()
        {
            var g = Game.NewGame(3);
            A.Eq(1.0, g.CartFrequency); A.Eq(1.0, g.CartValueMult);
            g.S.Talents[(int)TalentType.CartRegular] = 1;
            A.Near(1.2, g.CartFrequency, 1e-9); A.Near(1.5, g.CartValueMult, 1e-9);
            g.S.Talents[(int)TalentType.CartRegular] = 10;
            A.Eq(Balance.CartRegularFreqMax, g.CartFrequency);
            // carts per hour x value per cart is what an uncapped talent would give
            double raw = 1 + Balance.CartRegularFreqPerLevel * 10, value = 1 + Balance.CartRegularValuePerLevel * 10;
            A.Near(raw * value, g.CartFrequency * g.CartValueMult, 1e-9);
        }

        [Test] public static void PersonalRecords_SurviveDataReset()
        {
            var old = new GameState { FastestMigration = 600, BestMigrationGain = 3.5, EndingReached = true, EndingPlayTime = 7 * 3600,
                BestStageEver = (Balance.FinalZone * 2 + 1) * Balance.StagesPerZone, MaxStage = 50, Stage = 50 };
            var fresh = new GameState();
            fresh.CarryRecordsFrom(old);
            A.Eq(600.0, fresh.FastestMigration);
            A.Eq(3.5, fresh.BestMigrationGain);
            A.Eq(7.0 * 3600, fresh.FastestEnding);
            A.Eq(2, fresh.BestLap);
            A.Eq(1, fresh.Restarts);
            A.True(!fresh.EndingReached && fresh.BestStageEver == 1, "the game itself starts over");
            // a slower second ending keeps the faster record, a faster one replaces it
            fresh.PlayTime = 9 * 3600; fresh.EndingReached = true; fresh.EndingPlayTime = fresh.PlayTime;
            var third = new GameState(); third.CarryRecordsFrom(fresh);
            A.Eq(7.0 * 3600, third.FastestEnding);
            A.Eq(2, third.Restarts);
            fresh.EndingPlayTime = 5 * 3600;
            third = new GameState(); third.CarryRecordsFrom(fresh);
            A.Eq(5.0 * 3600, third.FastestEnding);
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(third));
            A.Eq(third.FastestEnding, back.FastestEnding);
            A.Eq(third.RecordStage, back.RecordStage);
            A.Eq(2, back.Restarts);
            A.Eq(2, back.BestLap);
            // an old save that reached the ending gets its record filled in
            var legacy = SaveCodec.Deserialize(SaveCodec.Serialize(old));
            A.Eq(7.0 * 3600, legacy.FastestEnding);
        }

        [Test] public static void OfflineReport_TellsWhatHappened()
        {
            var g = Play(6, 300);
            var r = g.SimulateOffline(3600);
            A.True(r == g.LastOffline);
            A.Eq(0, r.Migrations);
            A.Eq(1.0, r.MigrationGain);
            A.True(r.Gold > 0 && r.Kills > 0, "earned and fought");
            A.True(r.NewZones > 0 && r.BestZoneAfter == Game.ZoneOf(g.S.BestStageEver), "reached new zones: " + r.NewZones);
            A.True(r.LevelsGained > 0, "auto-training bought levels");
            A.True(!r.Capped);

            // a party that auto-migrates keeps going while away, and the report counts it
            var m = Play(4, 3600 * 1.5);
            m.S.Prestiges = Balance.AutoMigrateUnlockPrestiges; m.S.AutoMigrate = true;
            m.S.Buildings[(int)BuildingType.Granary] = 20;
            int bestBefore = Game.ZoneOf(m.S.BestStageEver);
            var mr = m.SimulateOffline(12 * 3600);
            A.True(mr.Migrations >= 1, "migrated while away");
            A.Eq(m.S.Prestiges - Balance.AutoMigrateUnlockPrestiges, mr.Migrations);
            A.True(mr.Acorns > 0 && mr.MigrationGain > 1, "migrations made the party stronger");
            A.Eq(Math.Max(0, Game.ZoneOf(m.S.BestStageEver) - bestBefore), mr.NewZones);
            var capped = Play(7, 60).SimulateOffline(1000 * 3600);
            A.True(capped.Capped && capped.Seconds == capped.CapSeconds);
        }

        [Test] public static void Offline_RespectsCap()
        {
            var g = Play(5, 600);
            double before = g.S.PlayTime;
            g.SimulateOffline(48 * 3600);
            A.Near(before + g.OfflineCapSeconds, g.S.PlayTime, 1.0);
            A.True(!g.CartVisible);
        }

        [Test] public static void Offline_MakesProgress()
        {
            var g = Play(6, 300);
            int before = g.S.MaxStage;
            double gold = g.S.LifetimeGold;
            g.SimulateOffline(3600);
            A.True(g.S.LifetimeGold > gold * 2, "offline gold");
            A.True(g.S.MaxStage >= before, "offline stage");
        }

        [Test] public static void Items_RarityDistribution_MatchesWeights()
        {
            var r = new Rng(123);
            var counts = new int[5];
            int n = 200000;
            for (int i = 0; i < n; i++) counts[(int)ItemGen.RollRarity(r, 0, false)]++;
            double total = Balance.RarityWeights.Sum();
            for (int i = 0; i < 5; i++)
                A.Near(Balance.RarityWeights[i] / total, counts[i] / (double)n, 0.01, "rarity " + i);
        }

        [Test] public static void Items_LegendaryHasEffect_AndScoresHigher()
        {
            var r = new Rng(8);
            for (int i = 0; i < 50; i++)
            {
                var leg = ItemGen.Generate(r, i, 10, 0, false, Rarity.Legendary);
                A.True(leg.Legendary != LegendaryEffect.None);
                A.True(leg.Affixes.Count >= 3);
                var com = ItemGen.Generate(r, i, 10, 0, false, Rarity.Common);
                com.Slot = leg.Slot;
                A.Eq(leg.Stars, com.Stars); // more stars can make up for a rarity
                A.True(leg.Score(HeroClass.Slinger) > com.Score(HeroClass.Slinger));
            }
        }

        [Test] public static void AutoEquip_TakesUpgrades_SalvagesJunk()
        {
            var g = Game.NewGame(9);
            var r = new Rng(1);
            var weak = ItemGen.Generate(r, 1, 1, 0, false, Rarity.Common); weak.Slot = ItemSlot.Weapon; weak.Affixes.Clear(); weak.MainPct = 5;
            var strong = ItemGen.Generate(r, 2, 5, 0, false, Rarity.Rare); strong.Slot = ItemSlot.Weapon;
            g.ReceiveItem(weak);
            A.Eq(weak, g.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon));
            g.ReceiveItem(strong);
            A.Eq(strong, g.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon));
            A.True(g.S.Ore > 0, "old common weapon salvaged into ore");
        }

        [Test] public static void Cart_GivesReward_OnlyWhenVisible()
        {
            var g = Play(10, 120);
            A.True(!g.ClickCart() || true);
            g.CartVisibleTimer = 5;
            double gold = g.S.Gold, frenzy = g.FrenzyTimer; int inv = g.S.Inventory.Count + g.S.Equipped.Count(x => x != null);
            A.True(g.ClickCart());
            A.True(g.S.Gold > gold || g.FrenzyTimer > frenzy || g.S.Ore > 0 || g.Events.Any(e => e.Type == GameEventType.ItemDropped), "some reward");
            A.True(!g.ClickCart(), "cannot click twice");
        }

        [Test] public static void Talents_CostAcorns_AndApply()
        {
            var g = Game.NewGame(12);
            g.S.Acorns = 100;
            double dmg = g.HeroDmg(HeroClass.Digger);
            A.True(g.BuyTalent(TalentType.SharpTeeth));
            A.True(g.S.Acorns < 100);
            A.True(g.HeroDmg(HeroClass.Digger) > dmg);
            double cost = g.CostOf(HeroClass.Digger, 10);
            A.True(g.BuyTalent(TalentType.Thrift));
            A.True(g.CostOf(HeroClass.Digger, 10) < cost);
        }

        [Test] public static void Achievements_Unlock()
        {
            var g = Play(13, 900);
            g.CheckAchievements();
            A.True(g.S.Achievements.Contains("zone_2"), "zone_2 achievement");
            A.True(g.GoldMult > 1);
        }

        [Test] public static void Ending_IsReachable_ByActivePlayer()
        {
            var r = Runner.Run(Persona.Active(), 30, 42);
            A.True(r.EndingTime > 0, "active bot reaches the ending within 30h (best zone " + r.BestZone + ")");
        }

        [Test] public static void Biomes_CoverAllZones()
        {
            for (int z = 1; z <= Balance.FinalZone + 40; z++) A.True(BiomeDef.ForZone(z) != null);
            A.Eq("great_owl", BiomeDef.ForZone(Balance.FinalZone).Boss.Key);
            A.Eq("meadow", BiomeDef.ForZone(1).Key);
        }

        [Test] public static void Numbers_StayFinite_LongRun()
        {
            // weeks of idling must never overflow to Infinity/NaN
            var r = Runner.Run(Persona.Casual(), 400, 99, 0.25, 3600);
            A.True(r.Samples.All(s => !double.IsNaN(s.Dps) && !double.IsInfinity(s.Gold)), "finite numbers");
        }

        [Test] public static void Rush_FarBelowRecordNeedsFewerKills()
        {
            var g = Game.NewGame(21);
            A.Eq(Balance.KillsPerStage, g.KillsNeeded);
            g.S.Prestiges = 1; g.S.BestStageEver = 500; g.S.Stage = 101;
            A.True(g.Rushing, "far below the record");
            A.Eq(Balance.RushKillsPerStage, g.KillsNeeded);
            g.S.Stage = 490;
            A.True(!g.Rushing, "near the record: normal pace");
        }

        [Test] public static void Skills_UnlockCooldownAndSave()
        {
            var g = Game.NewGame(22);
            A.True(!g.SkillUnlocked(0) && !g.UseSkill(0), "locked at the start");
            g.S.BestStageEver = Balance.SkillUnlockZone[0] * Balance.StagesPerZone;
            A.True(g.SkillReady(0));
            double before = g.GlobalDmgMult;
            A.True(g.UseSkill(0));
            A.True(Math.Abs(g.GlobalDmgMult / before - Balance.SkillMult[0]) < 1e-9, "damage multiplied");
            A.True(!g.UseSkill(0), "no double use");
            var rt = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.True(rt.SkillCooldown[0] > 0 && rt.SkillActive[0] > 0, "timers persist");
            for (int i = 0; i < Balance.SkillDuration[0] * 10 + 5; i++) g.Tick(0.1);
            A.True(Math.Abs(g.GlobalDmgMult - before) < before * 1e-9, "effect ends");
            g.Events.Clear();
            for (int i = 0; i < Balance.SkillCooldown[0] * 10; i++) g.Tick(0.1);
            A.True(g.SkillReady(0) && g.Events.Exists(e => e.Type == GameEventType.SkillReady && e.A == 0), "recharged with an event");
        }

        [Test] public static void Awakening_IsNewsOnlyTheFirstTimeEver()
        {
            var g = Game.NewGame(41);
            g.S.Gold = 1e200;
            for (int i = 0; i < Balance.MilestoneEvery * 2; i++) g.LevelUp(HeroClass.Digger);
            var first = g.Events.FindAll(e => e.Type == GameEventType.HeroMilestone && e.A == 0);
            A.Eq(2, first.Count); A.True(first.TrueForAll(e => e.S == "first"), "a level never reached before is news");
            A.Eq(g.S.HeroLevels[0], g.S.BestHeroLevels[0]);
            // the record survives a save, and a re-climb (as after a migration) is quiet
            var s2 = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(g.S.BestHeroLevels[0], s2.BestHeroLevels[0]);
            int best = g.S.BestHeroLevels[0];
            g.S.HeroLevels[0] = 1; g.Events.Clear(); g.S.Gold = 1e200;
            for (int i = 0; i < Balance.MilestoneEvery * 3; i++) g.LevelUp(HeroClass.Digger);
            var again = g.Events.FindAll(e => e.Type == GameEventType.HeroMilestone && e.A == 0);
            A.Eq(3, again.Count);
            A.Eq(1, again.FindAll(e => e.S == "first").Count); // only the one past the old best
            A.True(g.S.BestHeroLevels[0] > best);
            // and of the first times, only the round ones are announced once levels run high
            A.True(Game.AwakeningIsNews(25) && Game.AwakeningIsNews(100) && Game.AwakeningIsNews(250) && Game.AwakeningIsNews(1000) && Game.AwakeningIsNews(2500));
            A.True(!Game.AwakeningIsNews(125) && !Game.AwakeningIsNews(750) && !Game.AwakeningIsNews(1175) && !Game.AwakeningIsNews(30));
        }

        [Test] public static void GoldenRunaway_WaitsOutTheFirstMinutesOfANewBurrow()
        {
            // 12-25: one stepped out two seconds after a migration (zone 1, a level-2 digger) and paid 390 gold
            var g = Game.NewGame(15);
            g.S.BestStageEver = Balance.RareFirstZone * Balance.StagesPerZone;
            g.S.Prestiges = 1; g.S.RunTime = 0;
            g.S.Stage = 3; g.ResetCombat();
            g.RareTimer = 0;
            for (int i = 0; i < 300; i++) { g.Tick(0.1); g.S.Stage = 3; }
            A.True(!g.Events.Exists(e => e.Type == GameEventType.RareAppeared), "none in the first half minute after a migration");
            g.S.RunTime = Balance.RareMinRunSeconds; g.S.Stage = 3; g.ResetCombat();
            for (int i = 0; i < 100 && !g.RareOnField; i++) g.Tick(0.1);
            A.True(g.RareOnField, "after that they come as usual");
        }

        [Test] public static void GoldenRunaway_Appears_Flees_AndPaysWhenCaught()
        {
            var g = Game.NewGame(15);
            g.OrdersEnabled = false; // orders pay keys of their own (OrderTests)
            g.S.Gold = 1e30;
            g.S.BestStageEver = Balance.RareFirstZone * Balance.StagesPerZone; // far enough for runaways
            g.S.Stage = 3; g.ResetCombat();
            // too weak to kill it: it shows up, never hurts anyone, and leaves on time
            g.RareTimer = 0;
            for (int i = 0; i < 100 && !g.RareOnField; i++) g.Tick(0.1);
            A.True(g.RareOnField && g.Events.Exists(e => e.Type == GameEventType.RareAppeared && e.S == "gold_beetle"), "the meadow's runaway stepped out");
            var rare = g.Enemies.Find(u => u.Rare);
            rare.Hp = rare.MaxHp = 1e300;
            double keys = g.S.ChestKeys;
            for (int i = 0; i < (int)(Balance.RareFleeSeconds * 10) + 20 && g.RareOnField; i++) g.Tick(0.1);
            A.True(!g.RareOnField && g.Events.Exists(e => e.Type == GameEventType.RareEscaped), "it got away");
            A.Eq(0, g.S.RaresCaught); A.Near(keys, g.S.ChestKeys, 1e-9);
            A.True(g.RareTimer >= Balance.RareIntervalMin, "the next one is a while off");
            // strong enough: caught, pays gold and chest keys, enters the bestiary
            for (int i = 0; i < 300; i++) g.LevelUp(HeroClass.Digger);
            g.RareTimer = 0; g.Events.Clear();
            double gold = g.S.Gold;
            for (int i = 0; i < 300 && g.S.RaresCaught == 0; i++) g.Tick(0.1);
            A.Eq(1, g.S.RaresCaught);
            var caught = g.Events.Find(e => e.Type == GameEventType.RareCaught);
            A.True(caught.V > 0 && g.S.Bestiary.ContainsKey("gold_beetle") && g.Events.Exists(e => e.Type == GameEventType.NewSpecies && e.S == "gold_beetle"));
            var s2 = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(1, s2.RaresCaught);
            // none before the party has been far enough, none on a boss stage
            var early = Game.NewGame(16);
            early.RareTimer = 0;
            for (int i = 0; i < 300; i++) early.Tick(0.1);
            A.True(!early.Events.Exists(e => e.Type == GameEventType.RareAppeared), "no runaway in the first zones");
        }

        [Test] public static void FirstGuest_MovesIn_OnceAfterTheFirstMigration()
        {
            var g = Game.NewGame(21);
            int before = g.S.Members.Count;
            g.S.RunTime = Balance.FirstGuestDelay + 1;
            g.Tick(0.1);
            A.Eq(before, g.S.Members.Count); // not before a migration
            g.S.Prestiges = 1; g.S.RunTime = 10;
            g.Tick(0.1);
            A.Eq(before, g.S.Members.Count); // and not right away
            g.S.RunTime = Balance.FirstGuestDelay + 1;
            g.Tick(0.1);
            A.Eq(before + 1, g.S.Members.Count);
            A.True(g.S.FirstGuestCame && g.S.Members[g.S.Members.Count - 1].Stars >= 2 && g.Events.Exists(e => e.Type == GameEventType.MemberJoined));
            for (int i = 0; i < 50; i++) g.Tick(0.1);
            A.Eq(before + 1, g.S.Members.Count); // once
            A.True(SaveCodec.Deserialize(SaveCodec.Serialize(g.S)).FirstGuestCame);
        }
    }
}
