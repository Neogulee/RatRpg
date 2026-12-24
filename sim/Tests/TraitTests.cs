using System;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class TraitTests
    {
        /// <summary>A game frozen on a stage: no natural spawns, given hero levels.</summary>
        private static Game Arena(int zone, int digger, int slinger, int herb, int mage, ulong seed = 5)
        {
            var g = Game.NewGame(seed);
            g.RecordCombatEvents = true;
            g.S.Stage = (zone - 1) * Balance.StagesPerZone + 2;
            g.S.MaxStage = g.S.BestStageEver = g.S.Stage;
            g.S.HeroLevels[0] = digger; g.S.HeroLevels[1] = slinger; g.S.HeroLevels[2] = herb; g.S.HeroLevels[3] = mage;
            g.RefreshHeroStats(true);
            g.ResetCombat();
            g.SpawnedThisStage = Balance.KillsPerStage; // no natural spawns
            g.KillsThisStage = -1000;                    // never "clears"
            return g;
        }

        private static Unit Add(Game g, EnemyTrait t, double hp = 1e30, double atk = 1e-9, double interval = 999)
        {
            var u = new Unit { Key = "beetle", SpriteKey = "beetle", Hp = hp, MaxHp = hp, Atk = atk, Interval = interval, Cooldown = interval, Trait = t, SpawnId = g.Enemies.Count + 100 };
            g.Enemies.Add(u);
            return u;
        }

        private static double DamageDealt(int digger, int mage, EnemyTrait t)
        {
            var g = Arena(10, digger, 0, 0, mage);
            var e = Add(g, t);
            for (int i = 0; i < 300; i++) { g.Tick(0.1); g.Events.Clear(); }
            return e.MaxHp - e.Hp;
        }

        [Test] public static void Armored_HalvesDamage_ExceptEmbers()
        {
            double normal = DamageDealt(100, 0, EnemyTrait.None);
            double armored = DamageDealt(100, 0, EnemyTrait.Armored);
            A.Near(0.5, armored / normal, 0.08, "digger vs armor");
            double mNormal = DamageDealt(1, 150, EnemyTrait.None);
            double mArmored = DamageDealt(1, 150, EnemyTrait.Armored);
            A.Near(1.0, mArmored / mNormal, 0.05, "embers melt armor");
        }

        [Test] public static void Poison_Lingers_AndHerbsCleanse()
        {
            var g = Arena(10, 100, 0, 0, 0);
            var e = Add(g, EnemyTrait.Poison, atk: 1, interval: 0.5);
            for (int i = 0; i < 10; i++) { g.Tick(0.1); g.Events.Clear(); }
            var d = g.Heroes[0];
            A.True(d.PoisonTimer > 0 && d.PoisonDps > 0, "digger poisoned");
            double hp = d.Hp;
            e.Interval = e.Cooldown = 999; // stop new hits
            for (int i = 0; i < 10; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.True(d.Hp < hp, "poison keeps hurting");

            var h = Arena(10, 100, 0, 100, 0);
            var e2 = Add(h, EnemyTrait.Poison, atk: 1, interval: 0.5);
            bool cleansed = false;
            for (int i = 0; i < 100; i++)
            {
                h.Tick(0.1);
                cleansed |= h.Events.Any(x => x.Type == GameEventType.HeroHealed);
                h.Events.Clear();
            }
            A.True(cleansed, "herbalist treats the poisoned hero");
        }

        [Test] public static void BackRow_IgnoresTaunt()
        {
            var g = Arena(10, 100, 100, 0, 0);
            var slinger = g.Heroes[1];
            slinger.Hp = slinger.MaxHp * 0.5;
            double digger = g.Heroes[0].Hp, before = slinger.Hp;
            Add(g, EnemyTrait.BackRow, atk: slinger.MaxHp * 0.01, interval: 0.3);
            for (int i = 0; i < 5; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.True(slinger.Hp < before, "archer hit the wounded slinger");
            A.Near(digger, g.Heroes[0].Hp, 1e-6, "digger untouched");
        }

        [Test] public static void Shielder_ShieldsAllies()
        {
            var g = Arena(10, 1, 0, 0, 0);
            var s = Add(g, EnemyTrait.Shielder, hp: 1000);
            s.ShieldTimer = 0;
            g.Tick(0.1);
            A.True(g.Enemies.Any(x => x.Shield > 0), "someone got a shield");
            A.True(g.Events.Any(x => x.Type == GameEventType.EnemyShielded));
        }

        [Test] public static void Boss_Enrages_NearTimeout()
        {
            var g = Game.NewGame(3);
            g.S.Stage = g.S.MaxStage = Balance.StagesPerZone; // zone 1 boss
            g.ResetCombat();
            g.Tick(0.1);
            A.True(g.Enemies.Count == 1 && g.Enemies[0].IsBoss);
            g.BossTimer = Balance.BossTimeLimit * Balance.EnrageAtFraction - 0.5;
            g.Enemies[0].Hp = g.Enemies[0].MaxHp = 1e30;
            g.Tick(0.1);
            A.True(g.Enemies[0].Enraged, "boss enraged");
        }

        [Test] public static void NamedBoss_TelegraphsThenSlamsWholeParty()
        {
            var g = Game.NewGame(5);
            int zone = BiomeDef.ZonesPerBiome;
            g.S.Stage = g.S.MaxStage = zone * Balance.StagesPerZone;
            for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 300;
            g.RefreshHeroStats(true);
            g.ResetCombat();
            for (int i = 0; i < 10 && g.Enemies.Count == 0; i++) g.Tick(0.05);
            var boss = g.Enemies.Single(x => x.IsBoss);
            A.True(boss.Named, "zone boss is named");
            boss.Hp = boss.MaxHp = 1e30;
            boss.SlamTimer = 0.01;
            g.Events.Clear();
            g.Tick(0.05);
            A.True(boss.SlamWindup > 0 && g.Events.Any(x => x.Type == GameEventType.BossSlamWindup), "telegraph first");
            boss.Cooldown = 0; // would attack now, but winding up blocks it
            var hp = g.Heroes.Select(h => h.Hp).ToArray();
            g.Events.Clear();
            g.Tick(Balance.BossSlamWindup * 0.5);
            A.True(!g.Events.Any(x => x.Type == GameEventType.HeroHurt), "no normal attacks while winding up");
            g.Tick(Balance.BossSlamWindup);
            A.True(g.Events.Any(x => x.Type == GameEventType.BossSlam), "slam lands");
            int hurt = g.Events.Count(x => x.Type == GameEventType.HeroHurt);
            A.True(hurt >= 4, "every hero is hit by the slam, got " + hurt);
            // elites (unnamed bosses) never slam
            g.S.Stage = g.S.MaxStage = (zone - 1) * Balance.StagesPerZone;
            g.ResetCombat();
            for (int i = 0; i < 10 && g.Enemies.Count == 0; i++) g.Tick(0.05);
            A.True(g.Enemies.All(x => !x.Named), "elites are not named");
        }

        [Test] public static void NamedBoss_SummonsMinions_ThatDoNotCount()
        {
            var g = Game.NewGame(4);
            int zone = BiomeDef.ZonesPerBiome;
            g.S.Stage = g.S.MaxStage = zone * Balance.StagesPerZone;
            for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 400;
            g.RefreshHeroStats(true);
            g.ResetCombat();
            g.Tick(0.1);
            var boss = g.Enemies[0];
            A.True(boss.IsBoss && !boss.Key.StartsWith("elite:"), "named boss");
            boss.MaxHp = 1e20; boss.Hp = 0.5e20 + 1; // the next hit crosses 50%
            bool summoned = false;
            for (int i = 0; i < 200 && !summoned; i++)
            {
                g.Tick(0.05);
                summoned |= g.Events.Any(x => x.Type == GameEventType.BossSummoned);
                g.Events.Clear();
            }
            A.True(summoned, "boss summoned");
            A.True(g.Enemies.Count(x => x.IsMinion) <= 2);
            A.Eq(0, g.KillsThisStage, "minions are not stage kills");
        }

        [Test] public static void Traditions_EachDoWhatTheySay()
        {
            // boss hunter: triple damage to bosses only
            double Dealt(int tier, int choice, bool boss, EnemyTrait trait)
            {
                var g = Arena(10, 100, 0, 0, 0, seed: 9);
                g.S.Traditions[tier] = choice;
                var e = Add(g, trait);
                e.IsBoss = boss;
                g.BossSpawned = true;
                g.BossTimer = 1e9;
                for (int i = 0; i < 200; i++) { g.Tick(0.1); g.Events.Clear(); }
                return e.MaxHp - e.Hp;
            }
            A.Near(Balance.TradBossHunter, Dealt(0, 0, true, EnemyTrait.None) / Dealt(0, 1, true, EnemyTrait.None), 0.05, "boss hunter vs bosses");
            A.Near(Balance.TradArmorBreakAtk / (1 - Balance.ArmorReduction), Dealt(1, 0, false, EnemyTrait.Armored) / Dealt(1, 1, false, EnemyTrait.Armored), 0.08, "armor breakers");

            var h = Game.NewGame(1);
            double hp = h.HeroMaxHp(HeroClass.Digger);
            h.S.Traditions[2] = 1;
            A.Near(Balance.TradSturdyTailsHp, h.HeroMaxHp(HeroClass.Digger) / hp, 1e-9, "sturdy tails hp");
            var c = Game.NewGame(1);
            double crit = c.HeroCrit(HeroClass.Slinger);
            c.S.Traditions[2] = 0;
            A.Near(Balance.TradSharpEyesCrit, c.HeroCrit(HeroClass.Slinger) - crit, 1e-9, "sharp eyes crit");
            A.Near(Balance.CritMult + 0.5, c.CritMult, 1e-9);

            // antidote: no poison
            var p = Arena(10, 100, 0, 0, 0);
            p.S.Traditions[1] = 1;
            Add(p, EnemyTrait.Poison, atk: 1, interval: 0.3);
            for (int i = 0; i < 20; i++) { p.Tick(0.1); p.Events.Clear(); }
            A.True(p.Heroes[0].PoisonTimer <= 0, "antidote prevents poison");
        }

        [Test] public static void Biome_Entered_EventFires()
        {
            var g = Game.NewGame(6);
            g.S.Stage = g.S.MaxStage = BiomeDef.ZonesPerBiome * Balance.StagesPerZone; // last stage of biome 1
            for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 400;
            g.RefreshHeroStats(true);
            g.ResetCombat();
            bool entered = false;
            for (int i = 0; i < 2000 && !entered; i++)
            {
                g.Tick(0.1);
                entered |= g.Events.Any(x => x.Type == GameEventType.BiomeEntered && x.S == "mushroom");
                g.Events.Clear();
            }
            A.True(entered, "entered the mushroom grove");
        }

        [Test] public static void Laps_AddAnEnemyTrickAfterTheEnding()
        {
            A.Eq(EnemyTrait.None, BiomeDef.LapTrait(Balance.FinalZone));
            A.Eq(EnemyTrait.Armored, BiomeDef.LapTrait(Balance.FinalZone + 1));
            A.Eq(EnemyTrait.Poison, BiomeDef.LapTrait(Balance.FinalZone * 2 + 1));
            var g = Game.NewGame(31);
            g.S.Stage = g.S.MaxStage = (Balance.FinalZone + 1) * Balance.StagesPerZone - 5;
            g.ResetCombat();
            for (int i = 0; i < 20 && g.Enemies.Count == 0; i++) g.Tick(0.05);
            A.True(g.Enemies.Count > 0 && g.Enemies.All(e => e.Has(EnemyTrait.Armored)), "ancient foes are armored");
        }

        [Test] public static void FinalLap_EchoesAnEarlierTrick_PerBiome()
        {
            int lap4 = Balance.FinalZone * 4 + 1, perBiome = BiomeDef.ZonesPerBiome;
            A.Eq(EnemyTrait.None, BiomeDef.LapEchoTrait(lap4 - 1));
            var seen = new System.Collections.Generic.HashSet<EnemyTrait>();
            for (int b = 0; b < BiomeDef.All.Length; b++)
            {
                int z = lap4 + b * perBiome;
                var echo = BiomeDef.LapEchoTrait(z);
                A.True(echo != EnemyTrait.None && echo != EnemyTrait.BackRow, "every final-lap biome adds a second trick");
                A.True(Loc.Get("lap_echo_" + (int)echo) != "lap_echo_" + (int)echo, "echo tip text exists");
                seen.Add(echo);
            }
            A.Eq(3, seen.Count);
            var g = Game.NewGame(32);
            g.S.Stage = g.S.MaxStage = g.S.BestStageEver = (lap4 - 1) * Balance.StagesPerZone + 2;
            g.ResetCombat();
            for (int i = 0; i < 20 && g.Enemies.Count == 0; i++) g.Tick(0.05);
            A.True(g.Enemies.Count > 0 && g.Enemies.All(e => e.Has(EnemyTrait.BackRow) && e.Has(BiomeDef.LapEchoTrait(lap4))), "both tricks at once");
        }

        // ---------------------------------------------------------- boss trophies (12-25)

        [Test] public static void Trophy_FromEachNamedBoss_OnceAndKeptForGood()
        {
            var g = Game.NewGame(5);
            g.RecordCombatEvents = true;
            int bossZone = BiomeDef.ZonesPerBiome; // the meadow's named boss
            g.S.HeroLevels[0] = 600; g.S.AutoLevel = false;
            g.S.Stage = bossZone * Balance.StagesPerZone; g.S.MaxStage = g.S.BestStageEver = g.S.Stage;
            g.RefreshHeroStats(true); g.ResetCombat();
            double hpBefore = g.HeroMaxHp(HeroClass.Digger);
            GameEvent got = default(GameEvent); int gained = 0;
            for (int i = 0; i < 400 && g.S.Stage == bossZone * Balance.StagesPerZone; i++)
            {
                g.Tick(0.1);
                foreach (var e in g.Events) if (e.Type == GameEventType.TrophyGained) { got = e; gained++; }
                g.Events.Clear();
            }
            A.Eq(1, gained, "the toad chief leaves its drum");
            A.Eq(0, got.A); A.Eq(1.0, got.V); A.Eq("toad_chief", got.S);
            A.Eq(1, g.TrophyTier(0)); A.Eq(1, g.TrophyCount);
            A.Near(hpBefore * (1 + Balance.TrophyDrumHp), g.HeroMaxHp(HeroClass.Digger), hpBefore * 1e-9, "the drum's hp is there at once");
            // beating it again is not news
            g.S.Stage = bossZone * Balance.StagesPerZone; g.ResetCombat();
            for (int i = 0; i < 400 && g.S.Stage == bossZone * Balance.StagesPerZone; i++) { g.Tick(0.1); A.True(!g.Events.Any(e => e.Type == GameEventType.TrophyGained), "no second drum"); g.Events.Clear(); }
            // kept through a save and a migration
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(1, back.Trophies[0]);
            g.S.RunGoldEarned = 1e30; g.S.MaxStage = Math.Max(g.S.MaxStage, Balance.PrestigeMinZone * Balance.StagesPerZone + 1);
            A.True(g.Prestige(), "migrates");
            A.Eq(1, g.TrophyTier(0), "a trophy survives the migration");
        }

        [Test] public static void Trophy_TiersFollowTheLaps_AndOldSavesGetTheirs()
        {
            A.Eq(BiomeDef.ZonesPerBiome, TrophyDef.ZoneOf(0, 1));
            A.Eq(Balance.FinalZone, TrophyDef.ZoneOf(TrophyDef.Count - 1, 1));
            A.Eq(Balance.FinalZone + BiomeDef.ZonesPerBiome, TrophyDef.ZoneOf(0, 2));
            for (int i = 0; i < TrophyDef.Count; i++)
                for (int tier = 1; tier <= TrophyDef.MaxTier; tier++)
                {
                    int z = TrophyDef.ZoneOf(i, tier);
                    A.True(BiomeDef.IsNamedBossZone(z), "a named boss stands there");
                    A.Eq(i, TrophyDef.OfZone(z)); A.Eq(tier, TrophyDef.TierOfZone(z));
                    A.True(Loc.Has(TrophyDef.LocKey(i)) && Loc.Has(TrophyDef.DescLocKey(i)) && PixelArt.Get(TrophyDef.IconKey(i)) != null, "text and art for trophy " + i);
                    A.True(Game.TrophyEffectText(i, tier).IndexOf('{') < 0, "its number is filled in");
                }
            // the next one to earn: the first named boss the party has not passed
            var g = Game.NewGame(5);
            int nt, ntier, nzone;
            g.NextTrophy(out nt, out ntier, out nzone);
            A.Eq(0, nt); A.Eq(1, ntier); A.Eq(BiomeDef.ZonesPerBiome, nzone);
            for (int i = 0; i < TrophyDef.Count; i++) g.S.Trophies[i] = 1;
            g.NextTrophy(out nt, out ntier, out nzone);
            A.Eq(0, nt); A.Eq(2, ntier); A.Eq(Balance.FinalZone + BiomeDef.ZonesPerBiome, nzone);
            // a save from before trophies: the bosses it has passed have left theirs
            var s = new GameState(); s.BestStageEver = s.MaxStage = (Balance.FinalZone + 2 * BiomeDef.ZonesPerBiome) * Balance.StagesPerZone + 3; s.Stage = 1;
            string json = SaveCodec.Serialize(s);
            int cut = json.IndexOf("\"trophies\"");
            A.True(cut > 0, "trophies are saved");
            int end = json.IndexOf(']', cut);
            string old = json.Substring(0, cut) + "\"trophiesGone\"" + json.Substring(cut + "\"trophies\"".Length, end - cut - "\"trophies\"".Length) + json.Substring(end);
            var loaded = SaveCodec.Deserialize(old);
            A.Eq(2, loaded.Trophies[0], "second-lap drum"); A.Eq(2, loaded.Trophies[1]); A.Eq(1, loaded.Trophies[2]); A.Eq(1, loaded.Trophies[4]);
        }

        [Test] public static void Trophies_EachAnswerADanger()
        {
            // croc tooth: more damage to armored enemies only
            Func<int, EnemyTrait, double> dealt = (tier, trait) =>
            {
                var g = Arena(10, 100, 0, 0, 0);
                g.S.Trophies[2] = tier;
                var e = Add(g, trait);
                for (int i = 0; i < 300; i++) { g.Tick(0.1); g.Events.Clear(); }
                return e.MaxHp - e.Hp;
            };
            A.Near(1 + 2 * Balance.TrophyToothArmored, dealt(2, EnemyTrait.Armored) / dealt(0, EnemyTrait.Armored), 0.03, "tooth II vs armor");
            A.Near(1.0, dealt(2, EnemyTrait.None) / dealt(0, EnemyTrait.None), 1e-9, "nothing against plain hides");

            // queen's silk: poison ticks softer
            Func<int, double> poison = tier =>
            {
                var g = Arena(10, 100, 0, 0, 0);
                g.S.Trophies[1] = tier;
                Add(g, EnemyTrait.Poison, atk: 1, interval: 0.5);
                for (int i = 0; i < 10; i++) { g.Tick(0.1); g.Events.Clear(); }
                return g.Heroes[0].PoisonDps;
            };
            A.Near(1 - 2 * Balance.TrophySilkPoison, poison(2) / poison(0), 1e-6, "silk II");

            // captain's bell: back-row hunters hit softer
            Func<int, double> archer = tier =>
            {
                var g = Arena(10, 100, 100, 0, 0);
                g.S.Trophies[3] = tier;
                var slinger = g.Heroes[1];
                double before = slinger.Hp = slinger.MaxHp * 0.5;
                Add(g, EnemyTrait.BackRow, atk: slinger.MaxHp * 0.01, interval: 0.3);
                for (int i = 0; i < 5; i++) { g.Tick(0.1); g.Events.Clear(); }
                return before - slinger.Hp;
            };
            A.Near(1 - 3 * Balance.TrophyBellBackRow, archer(3) / archer(0), 1e-6, "bell III");

            // owl feather: seconds on the boss's clock
            var o = Game.NewGame(5);
            double limit = o.BossTimeLimitNow;
            o.S.Trophies[4] = 4;
            A.Near(limit + 4 * Balance.TrophyFeatherSeconds, o.BossTimeLimitNow, 1e-9, "feather IV");
        }
    }
}
