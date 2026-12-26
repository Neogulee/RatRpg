using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// The event kinds no test counted yet (12-26): purchases and craft (one per deed, none when refused), what becomes
    /// of a drop, and a boss fight's ledger — one rage and one failure per attempt, "closer" only when it was closer, a
    /// temperament introduced once.
    /// </summary>
    public static class EventLedgerTests
    {
        /// <summary>A lone keeper who cannot die (thick fur at its cap) and hits as hard as his level says: fights that end by the clock.</summary>
        private static Game Tank(ulong seed, int stage, int level)
        {
            var g = Game.NewGame(seed);
            g.RecordCombatEvents = false;
            g.S.AutoLevel = false;
            g.S.Talents[(int)TalentType.ThickFur] = Enums.TalentMaxLevel[(int)TalentType.ThickFur];
            g.S.HeroLevels[0] = level; g.S.BestHeroLevels[0] = level;
            g.S.Stage = g.S.MaxStage = g.S.BestStageEver = stage;
            g.RefreshHeroStats(true);
            g.ResetCombat();
            return g;
        }

        private static void Strength(Game g, int level)
        {
            g.S.HeroLevels[0] = level; g.S.BestHeroLevels[0] = Math.Max(g.S.BestHeroLevels[0], level);
            g.RefreshHeroStats(true);
        }

        /// <summary>Tick until the boss attempt under way has failed; every event of it.</summary>
        private static List<GameEvent> UntilBossFails(Game g, int maxTicks = 6000)
        {
            var all = new List<GameEvent>();
            for (int i = 0; i < maxTicks; i++)
            {
                g.Tick(0.1);
                bool failed = g.Events.Exists(e => e.Type == GameEventType.BossFailed);
                all.AddRange(g.Events); g.Events.Clear();
                if (failed) return all;
            }
            throw new AssertFailed("no boss failure in " + maxTicks + " ticks (stage " + g.S.Stage + ", max " + g.S.MaxStage + ")");
        }

        private static int N(List<GameEvent> l, GameEventType t) { return l.Count(e => e.Type == t); }

        [Test] public static void Events_PurchasesAndCraft_OnePerDeed_NoneWhenRefused()
        {
            var g = Kit.Mighty(4, 205, 100);
            g.S.AutoLevel = false;
            g.RecordCombatEvents = true;
            g.S.Gold = 0; g.S.Ore = 0; g.S.Acorns = 0;
            g.Events.Clear();
            A.True(!g.LevelUp(HeroClass.Digger) && g.LevelUpMany(HeroClass.Slinger, 5) == 0 && !g.BuyBuilding(BuildingType.Forge) && !g.BuyTalent(TalentType.SharpTeeth) && !g.UseSkill(7)
                && !g.Refit(null) && !g.Reroll(null, 0) && !g.Prestige() && !g.ClickCart() && !g.ClickPup() && g.Recruit(0) == null && !g.ChooseTradition(0, 0) && !g.SetHeirloom(new Item { Id = 99 }), "everything is refused");
            A.Eq(0, g.Events.Count, "a refused deed says nothing: " + string.Join(" ", g.Events));
            // buildings and talents: the kind and the new level
            g.S.Ore = Game.BuildingCost(0) + Game.BuildingCost(1);
            A.True(g.BuyBuilding(BuildingType.Granary) && g.BuyBuilding(BuildingType.Granary) && !g.BuyBuilding(BuildingType.Granary));
            A.True(g.Events.Count == 2 && g.Events.All(e => e.Type == GameEventType.BuildingUp && e.A == (int)BuildingType.Granary) && g.Events[0].V == 1 && g.Events[1].V == 2, "two BuildingUp, levels 1 and 2");
            g.Events.Clear();
            g.S.Acorns = Game.TalentCost(TalentType.ThickFur, 0);
            A.True(g.BuyTalent(TalentType.ThickFur) && !g.BuyTalent(TalentType.ThickFur));
            A.True(g.Events.Count == 1 && g.Events[0].Type == GameEventType.TalentUp && g.Events[0].A == (int)TalentType.ThickFur && g.Events[0].V == 1, "one TalentUp");
            // levels: one LevelUp each; the 25th also an awakening, the first time ever
            g.Events.Clear();
            g.S.Gold = g.LevelCostN(HeroClass.Digger, 25) * 1.001;
            A.Eq(25, g.LevelUpMany(HeroClass.Digger, 25));
            A.Eq(25, g.Events.Count(e => e.Type == GameEventType.LevelUp && e.Slot == 0 && e.A == (int)HeroClass.Digger));
            var awake = g.Events.FindAll(e => e.Type == GameEventType.HeroMilestone);
            A.True(awake.Count == 1 && awake[0].V == 125 && awake[0].S == "first" && awake[0].Slot == 0 && g.Events.Count == 26, "25 LevelUp and one awakening at 125");
            A.True(Enumerable.Range(0, 25).All(i => g.Events.FindAll(e => e.Type == GameEventType.LevelUp)[i].V == 101 + i), "LevelUp carries the new level");
            // craft: refit says the new zone, reroll which option became what; a second refit has nothing to do
            var it = ItemGen.Generate(new Rng(4), g.S.NextItemId++, 3, 0, false, Rarity.Epic);
            g.S.Inventory.Add(it); g.S.Ore = 1e9;
            g.Events.Clear();
            A.True(g.Refit(it) && !g.Refit(it));
            A.True(g.Events.Count == 1 && g.Events[0].Type == GameEventType.ItemRefit && g.Events[0].A == g.S.Zone && g.Events[0].S == it.Id.ToString(), "one ItemRefit to zone " + g.S.Zone);
            g.Events.Clear();
            A.True(g.Reroll(it, 1) && !g.Reroll(it, 99) && !g.Reroll(it, -1));
            A.True(g.Events.Count == 1 && g.Events[0].Type == GameEventType.ItemRerolled && g.Events[0].A == 1 && (AffixType)(int)g.Events[0].V == it.Affixes[1].Type && g.Events[0].S == it.Id.ToString(), "one ItemRerolled for option 1");
            // salvage by hand: the ore it gave; a second time there is nothing to salvage
            g.Events.Clear();
            double ore = g.S.Ore;
            g.SalvageFromInventory(it); g.SalvageFromInventory(it);
            A.True(g.Events.Count == 1 && g.Events[0].Type == GameEventType.ItemSalvaged && g.Events[0].A == (int)Rarity.Epic && g.Events[0].V == g.S.Ore - ore && g.Events[0].V > 0, "one ItemSalvaged with its ore");
            A.Eq(null, Kit.Check(g));

            // what becomes of a drop: always one ItemDropped; worn = one ItemEquipped before it; melted = one ItemSalvaged after it
            var solo = Game.NewGame(2);
            solo.RecordCombatEvents = true;
            solo.Events.Clear();
            var weapon = new Item { Id = solo.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 1, MainPct = 50 };
            solo.ReceiveItem(weapon);
            A.True(solo.Events.Count == 2 && solo.Events[0].Type == GameEventType.ItemEquipped && solo.Events[0].Slot == 0 && solo.Events[0].S == weapon.Id.ToString()
                && solo.Events[1].Type == GameEventType.ItemDropped && solo.Events[1].V == 1 && solo.Events[1].Slot == 0 && solo.Events[1].A == (int)Rarity.Rare && solo.Events[1].S == "0:0", "an upgrade: worn, then announced: " + string.Join(" ", solo.Events));
            solo.Events.Clear();
            solo.ReceiveItem(new Item { Id = solo.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Common, Zone = 1, MainPct = 1 });
            A.True(solo.Events.Count == 2 && solo.Events[0].Type == GameEventType.ItemDropped && solo.Events[0].V == 0 && solo.Events[0].Slot == -1 && solo.Events[0].S == "-1:0" && solo.Events[1].Type == GameEventType.ItemSalvaged && solo.Events[1].V > 0, "junk: announced, then melted: " + string.Join(" ", solo.Events));
            solo.Events.Clear();
            solo.ReceiveItem(new Item { Id = solo.S.NextItemId++, Slot = ItemSlot.Charm, Rarity = Rarity.Epic, Zone = 1 });
            A.True(solo.Events.Count == 1 && solo.Events[0].Type == GameEventType.ItemDropped && solo.Events[0].V == 0 && solo.S.Inventory.Count == 1, "worth keeping: announced, into the bag");
            // with combat chatter off the salvage line is not recorded, the drop still is
            solo.RecordCombatEvents = false; solo.Events.Clear();
            solo.ReceiveItem(new Item { Id = solo.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Common, Zone = 1, MainPct = 1 });
            A.True(solo.Events.Count == 1 && solo.Events[0].Type == GameEventType.ItemDropped, "ItemDropped is not combat chatter");
        }

        [Test] public static void Events_BossAttempt_OneRageOneFailure_CloserOnlyWhenItWasCloser()
        {
            // zone 3's boss against a keeper who cannot die: every attempt ends by the clock
            var g = Tank(11, 30, 20);
            var first = UntilBossFails(g);
            var fail1 = first.Find(e => e.Type == GameEventType.BossFailed);
            A.Eq(1, N(first, GameEventType.BossFailed)); A.Eq(1, N(first, GameEventType.BossEnraged)); A.Eq(0, N(first, GameEventType.PartyWiped)); A.Eq(0, N(first, GameEventType.BossKilled));
            A.True(fail1.A == 30 && fail1.V > 0.5 && fail1.V < 0.95 && fail1.S != null && fail1.S.StartsWith("elite:"), "BossFailed carries the stage, what was left of the boss (" + fail1.V.ToString("0.00") + ") and who it was");
            A.Eq(0, N(first, GameEventType.WallCloser), "the first attempt at a wall has nothing to be closer than");
            A.True(g.S.Stage == 29 && g.S.Farming && g.S.FailStreak == 1 && g.S.WallStage == 30 && g.S.WallBestHpFrac == fail1.V, "back a stage, the best attempt remembered");
            A.True(first.FindIndex(e => e.Type == GameEventType.BossEnraged) < first.FindIndex(e => e.Type == GameEventType.BossFailed), "the rage comes before the end");
            // stronger: the second attempt gets clearly further — said once, with how far
            Strength(g, 26);
            g.SetPush(true);
            var second = UntilBossFails(g);
            var fail2 = second.Find(e => e.Type == GameEventType.BossFailed);
            var closer = second.FindAll(e => e.Type == GameEventType.WallCloser);
            A.True(fail2.V < fail1.V - 0.05, "the stronger keeper got further: " + fail2.V.ToString("0.00") + " after " + fail1.V.ToString("0.00"));
            A.True(closer.Count == 1 && closer[0].A == 30 && closer[0].V == fail2.V, "WallCloser once, with what was left");
            A.Eq(1, N(second, GameEventType.BossFailed)); A.Eq(1, N(second, GameEventType.BossEnraged));
            A.True(N(second, GameEventType.NewMaxStage) == 0 && g.S.MaxStage == 30, "no progress was made, none is announced");
            // the same strength again: about as far, so nothing to announce
            g.SetPush(true);
            var third = UntilBossFails(g);
            var fail3 = third.Find(e => e.Type == GameEventType.BossFailed);
            A.True(Math.Abs(fail3.V - fail2.V) < 0.05, "the third attempt ends about where the second did: " + fail3.V.ToString("0.00") + " / " + fail2.V.ToString("0.00"));
            A.Eq(0, N(third, GameEventType.WallCloser), "not closer by more than a hair: not said");
            A.True(g.S.FailStreak == 1 && g.S.WallBestHpFrac == fail2.V, "advance-on resets the streak; the best attempt stands");
            // strong enough: the wall falls — one BossKilled (a first), no failure, and the wall's memory is cleared
            Strength(g, 60);
            g.SetPush(true);
            var won = new List<GameEvent>();
            for (int i = 0; i < 3000 && g.S.MaxStage < 31; i++) { g.Tick(0.1); won.AddRange(g.Events); g.Events.Clear(); }
            var kill = won.FindAll(e => e.Type == GameEventType.BossKilled);
            A.True(kill.Count == 1 && kill[0].A == 30 && kill[0].V == 1 && kill[0].S == fail1.S, "BossKilled once, a first, the same boss");
            A.True(N(won, GameEventType.BossFailed) == 0 && N(won, GameEventType.WallCloser) == 0 && g.S.WallBestHpFrac == 1 && g.S.FailStreak == 0 && !g.S.Farming, "no failure on the way, the wall forgotten");
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Events_Temperament_IsIntroducedOnce_ThenJustAppears()
        {
            // zone 5's boss is the first with a temperament (Swift). Each time it steps out: one EliteAppeared; the first one
            // ever says so (V = 1) — never again, not next attempt, not after a load, not after a migration
            int stage = Balance.EliteAffixZones[0] * Balance.StagesPerZone;
            var affix = EliteDef.ForZone(Balance.EliteAffixZones[0]);
            A.True(affix != EliteAffix.None, "zone " + Balance.EliteAffixZones[0] + " has a temperament");
            var g = Tank(12, stage, 90);
            A.True(!g.EliteSeen(affix) && g.ElitesSeenCount == 0);
            var first = UntilBossFails(g);
            var met = first.FindAll(e => e.Type == GameEventType.EliteAppeared);
            A.True(met.Count == 1 && met[0].A == (int)affix && met[0].V == 1 && met[0].S != null, "introduced: " + string.Join(" ", met));
            A.True(g.EliteSeen(affix) && g.ElitesSeenCount == 1);
            g.SetPush(true);
            var second = UntilBossFails(g);
            met = second.FindAll(e => e.Type == GameEventType.EliteAppeared);
            A.True(met.Count == 1 && met[0].A == (int)affix && met[0].V == 0, "the second meeting is not an introduction");
            // after a load
            var re = new Game(SaveCodec.Deserialize(Kit.Save(g)));
            A.True(re.EliteSeen(affix));
            re.SetPush(true);
            met = UntilBossFails(re).FindAll(e => e.Type == GameEventType.EliteAppeared);
            A.True(met.Count == 1 && met[0].V == 0, "nor is the one after a load");
            // after a migration (the list of temperaments met is kept)
            re.S.RunGoldEarned = 1e12; re.S.MaxStage = Math.Max(re.S.MaxStage, 90); re.S.BestStageEver = Math.Max(re.S.BestStageEver, 90);
            A.True(re.Prestige());
            A.True(re.EliteSeen(affix) && re.ElitesSeenCount == 1, "met temperaments survive a migration");
            A.Eq(null, Kit.Check(re));
        }
    }
}
