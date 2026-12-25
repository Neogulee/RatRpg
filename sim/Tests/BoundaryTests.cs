using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// Edges (12-25): the first and last zones, one huge tick, a month away, gold at the number ceiling, levels at the
    /// save ceiling, a full burrow, a full bag, a party of one, exact thresholds.
    /// </summary>
    public static class BoundaryTests
    {
        private static double CpuSeconds() { return System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds; }

        private static bool Real(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }

        [Test] public static void Zones_FirstAndLast_FormulasAndContentHold()
        {
            foreach (int zone in new[] { 1, 2, 12, 59, 60, 61, 120, 240, 241, 299, 300 })
            {
                int first = (zone - 1) * Balance.StagesPerZone + 1, last = zone * Balance.StagesPerZone;
                foreach (int stage in new[] { first, last })
                {
                    double hp = Game.EnemyHp(stage), atk = Game.EnemyAtk(stage), gold = Game.GoldPerKill(stage);
                    A.True(hp > 0 && Real(hp) && atk > 0 && Real(atk) && gold > 0 && Real(gold), "stage " + stage + " numbers: " + hp + " / " + atk + " / " + gold);
                    A.Eq(zone, Game.ZoneOf(stage));
                }
                A.True(Game.IsBossStage(last) && !Game.IsBossStage(first), "zone " + zone + " ends with its boss");
                var biome = BiomeDef.ForZone(zone);
                A.True(biome != null && biome.Enemies.Length > 0 && biome.Boss != null && biome.Rare != null, "zone " + zone + " has a biome with a boss and a runaway");
                int open = Game.SpeciesOpen(biome, zone);
                A.True(open >= 1 && open <= biome.Enemies.Length, "zone " + zone + " species open: " + open);
                double bossMult = Game.BossHpMultAt(zone);
                A.True(bossMult >= 1 && Real(bossMult), "zone " + zone + " boss hp multiple " + bossMult);
                var affix = EliteDef.ForZone(zone);
                A.True((int)affix >= 0 && (int)affix <= EliteDef.Count, "zone " + zone + " temperament " + (int)affix);
                if (BiomeDef.IsNamedBossZone(zone)) A.Eq(EliteAffix.None, affix, "a named boss has no temperament (zone " + zone + ")");
                int trophy = TrophyDef.OfZone(zone), tier = TrophyDef.TierOfZone(zone);
                A.True(trophy >= 0 && trophy < TrophyDef.Count && tier >= 1 && tier <= TrophyDef.MaxTier, "zone " + zone + " trophy " + trophy + " tier " + tier);
                int lap = BiomeDef.Lap(zone);
                A.True(lap >= 0 && lap <= 4, "zone " + zone + " lap " + lap);
                foreach (var lang in Loc.Languages)
                {
                    string keep = Loc.Lang;
                    try
                    {
                        Loc.Lang = lang;
                        A.True(Loc.BiomeName(zone).Length > 1 && Loc.BiomeTitle(zone).Length > 1 && !Loc.BiomeTitle(zone).Contains("lap_") && !Loc.BiomeName(zone).Contains("biome_"), "zone " + zone + " has a name in " + lang);
                    }
                    finally { Loc.Lang = keep; }
                }
            }
            A.Eq(0, BiomeDef.Lap(1)); A.Eq(0, BiomeDef.Lap(Balance.FinalZone)); A.Eq(1, BiomeDef.Lap(Balance.FinalZone + 1)); A.Eq(4, BiomeDef.Lap(Balance.WorldEndZone));
            A.Eq(Balance.WorldEndZone * Balance.StagesPerZone, Game.WorldEndStage);
            A.Eq(Game.WorldEndStage, GameState.MaxStageAllowed);
            // deeper is never easier, never poorer
            for (int stage = 2; stage <= Game.WorldEndStage; stage++)
                A.True(Game.EnemyHp(stage) > Game.EnemyHp(stage - 1) && Game.EnemyAtk(stage) > Game.EnemyAtk(stage - 1) && Game.GoldPerKill(stage) > Game.GoldPerKill(stage - 1), "stage " + stage + " is harder and richer than the one before");
            for (int zone = 2; zone <= Balance.WorldEndZone; zone++)
                A.True(Game.BossHpMultAt(zone) >= Game.BossHpMultAt(zone - 1) - 1e-9, "boss hp multiple never drops (zone " + zone + ")");
            // the toughest thing in the game falls to one capped hit, and a capped hit times every stacking bonus is still a number
            double worst = Game.EnemyHp(Game.WorldEndStage) * Game.BossHpMultAt(Balance.WorldEndZone) * Balance.ZoneBossExtraPerTenZones * 1.4 * Balance.EliteGiantHp;
            A.True(worst < Game.NumberCeiling / 1e20, "the last boss (" + worst.ToString("0.##e0") + " hp) is well under the number ceiling");
        }

        [Test] public static void WorldEnd_LastStage_FarmsOnWithoutDrift()
        {
            var g = Kit.Mighty(2, Game.WorldEndStage - 2, 20000, 1e200);
            int worldEnds = 0, beyond = 0;
            for (int i = 0; i < 1500; i++)
            {
                g.Tick(0.1);
                worldEnds += Kit.Count(g, GameEventType.WorldEnd);
                foreach (var e in g.Events) if (e.Type == GameEventType.NewMaxStage && e.A > Game.WorldEndStage) beyond++;
                g.Events.Clear();
            }
            A.Eq(1, worldEnds, "the world's end is announced once");
            A.Eq(0, beyond, "no stage past the last one is ever announced");
            A.Eq(Game.WorldEndStage, g.S.Stage); A.Eq(Game.WorldEndStage, g.S.MaxStage); A.Eq(Game.WorldEndStage, g.S.BestStageEver);
            A.True(g.S.WorldEndReached && g.S.EndingReached, "flags");
            double kills = g.S.TotalKills, bosses = g.S.BossKills, relics = g.S.Relics;
            for (int i = 0; i < 600; i++) { g.Tick(0.1); worldEnds += Kit.Count(g, GameEventType.WorldEnd); g.Events.Clear(); }
            A.Eq(1, worldEnds, "...and not again while farming it");
            A.True(g.S.BossKills > bosses && g.S.TotalKills > kills, "the last boss keeps coming back to be beaten");
            A.Eq(relics, g.S.Relics, "no relics from repeating the last zone");
            A.True(g.S.Relics <= Balance.WorldEndZone - Balance.FinalZone, "relics bounded by the zones there are: " + g.S.Relics);
            A.Eq(null, Kit.Check(g));
            string j = Kit.Save(g);
            var back = SaveCodec.Deserialize(j);
            A.Eq(j, SaveCodec.Serialize(back));
            A.Eq(Game.WorldEndStage, back.Stage);
            A.True(back.WorldEndReached);
        }

        [Test] public static void OneHugeTick_IsSafe_WhateverItsLength()
        {
            // the game always feeds small steps (GameRunner: fixed step, sleeps go through SimulateOffline), but a single
            // call with any length must leave a sound, saveable state behind
            foreach (double dt in new[] { 0.0, 1e-9, 1.0, 60.0, 3600.0, 30 * 86400.0 })
            {
                var g = Kit.Played(3, 420);
                double before = g.S.PlayTime;
                g.Tick(dt);
                A.Near(before + dt, g.S.PlayTime, 1e-6 * Math.Max(1, dt), "play time after a tick of " + dt);
                A.Eq(null, Kit.Check(g), "right after one tick of " + dt + " s:");
                for (int i = 0; i < 200; i++) { g.Tick(0.1); g.Events.Clear(); }
                A.Eq(null, Kit.Check(g), "200 normal ticks after one tick of " + dt + " s:");
                string j = Kit.Save(g);
                A.Eq(j, SaveCodec.Serialize(SaveCodec.Deserialize(j)), "save after a tick of " + dt);
            }
        }

        [Test] public static void Offline_CoarseAndFineSteps_AgreeOnProgress()
        {
            // the offline catch-up uses 0.25 s steps; the same hour in 0.05 s steps must land in the same place, give or take
            string save = Kit.Save(Kit.Played(21, 1200));
            var a = new Game(SaveCodec.Deserialize(save)); var b = new Game(SaveCodec.Deserialize(save));
            int start = a.S.BestStageEver;
            var ra = a.SimulateOffline(3600, 0.25); var rb = b.SimulateOffline(3600, 0.05);
            A.Near(a.S.PlayTime, b.S.PlayTime, 1e-3, "both simulated the same hour");
            A.True(a.S.BestStageEver > start && b.S.BestStageEver > start, "an hour away is progress: " + start + " -> " + a.S.BestStageEver + " / " + b.S.BestStageEver);
            A.True(Math.Abs(a.S.BestStageEver - b.S.BestStageEver) <= 20, "coarse steps reached stage " + a.S.BestStageEver + ", fine steps " + b.S.BestStageEver);
            A.True(ra.Gold > 0 && rb.Gold > 0 && ra.Gold / rb.Gold < 50 && rb.Gold / ra.Gold < 50, "gold earned: coarse " + ra.Gold.ToString("0.##e0") + ", fine " + rb.Gold.ToString("0.##e0"));
            A.Eq(null, Kit.Check(a)); A.Eq(null, Kit.Check(b));
        }

        [Test] public static void Offline_AMonthAway_IsCapped_Quick_AndTidy()
        {
            var g = Kit.Played(31, 900, true);
            double play = g.S.PlayTime, cap = g.OfflineCapSeconds;
            double cpu = CpuSeconds();
            var r = g.SimulateOffline(30 * 86400.0);
            cpu = CpuSeconds() - cpu;
            A.True(r.Capped && r.Requested == 30 * 86400.0 && r.Seconds == cap && r.CapSeconds == cap, "capped at the granary's " + cap / 3600 + " h");
            A.Near(play + cap, g.S.PlayTime, 1.0, "exactly the capped time was simulated");
            A.True(cpu < 2.0, "a month away took " + cpu.ToString("0.00") + " s of cpu (limit 2 s)");
            A.True(!g.Offline && g.RecordCombatEvents, "the offline flags are put back");
            A.True(g.Events.Count < 20000, "the event list of a capped absence stays small: " + g.Events.Count);
            A.True(!g.Events.Exists(e => e.Type == GameEventType.HeroAttack || e.Type == GameEventType.EnemyKilled || e.Type == GameEventType.HeroHurt), "no combat chatter is recorded while away");
            A.True(!g.Events.Exists(e => e.Type == GameEventType.CartAppeared || e.Type == GameEventType.PupAppeared || e.Type == GameEventType.RareAppeared), "nothing that needs a click turns up while away");
            A.True(r.Kills > 0 && r.Gold > 0 && r.LevelsGained > 0 && r.BestZoneAfter >= r.BestZoneBefore, "the report tells of progress");
            A.Eq(null, Kit.Check(g));
            // no time, negative time, not-a-number: nothing happens and nothing breaks
            foreach (double odd in new[] { 0.0, -1.0, -1e300, double.NaN })
            {
                double t = g.S.PlayTime;
                var z = g.SimulateOffline(odd);
                A.Eq(t, g.S.PlayTime, "no time passes for an absence of " + odd);
                A.True(z.Gold == 0 && z.Kills == 0 && z.Migrations == 0 && !z.Capped, "an empty report for an absence of " + odd);
            }
            // a second month right after: the same cap again, still sound
            var r2 = g.SimulateOffline(1e12);
            A.True(r2.Capped && r2.Seconds == g.OfflineCapSeconds || r2.Seconds == r2.CapSeconds, "capped again");
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Gold_AtTheNumberCeiling_SpendsAndStaysReal()
        {
            var g = Kit.Mighty(7, 400, 100, 1e140);
            g.S.Gold = g.S.RunGoldEarned = g.S.LifetimeGold = Game.NumberCeiling;
            for (int i = 0; i < 100; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.True(g.S.Gold <= Game.NumberCeiling && g.S.LifetimeGold <= Game.NumberCeiling && g.S.RunGoldEarned <= Game.NumberCeiling, "kills at the ceiling do not push past it");
            A.Eq(null, Kit.Check(g), "ticking at the ceiling:");
            A.True(!NumberFormat.Short(g.S.Gold).ToLowerInvariant().Contains("e+") && NumberFormat.Short(Game.NumberCeiling).Length <= 7, "the ceiling still prints short: " + NumberFormat.Short(Game.NumberCeiling));
            // spend all of it: buying stops by itself, nothing goes negative or NaN
            for (int h = 0; h < HeroDef.Count; h++)
            {
                int bought = g.LevelUpMany((HeroClass)h, 200000);
                A.True(bought > 100 && bought < 200000, "hero " + h + " bought " + bought + " levels and then could not afford more");
                A.True(!g.CanLevel((HeroClass)h) || g.S.Gold >= g.CostOf((HeroClass)h, g.S.HeroLevels[h]), "CanLevel agrees with the purse");
            }
            A.True(g.S.Gold >= 0 && Real(g.S.Gold), "gold left: " + g.S.Gold);
            for (int h = 0; h < HeroDef.Count; h++)
            {
                double dmg = g.HeroDmg((HeroClass)h), hp = g.HeroMaxHp((HeroClass)h), cost = g.CostOf((HeroClass)h, g.S.HeroLevels[h]);
                A.True(dmg > 0 && dmg <= Game.NumberCeiling && hp > 0 && hp <= Game.NumberCeiling, "hero " + h + " at level " + g.S.HeroLevels[h] + ": dmg " + dmg + " hp " + hp);
                A.True(!double.IsNaN(cost) && cost > 0, "next level cost " + cost);
            }
            Goals.Describe(g); Goals.Next(g);
            for (int i = 0; i < 100; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.Eq(null, Kit.Check(g), "after spending it all:");
            // migrate with the ceiling's worth of run gold: acorns are astronomic but real, the next run is sound
            g.S.RunGoldEarned = Game.NumberCeiling;
            double pending = g.PendingAcorns();
            A.True(Real(pending) && pending > 1e100, "pending acorns " + pending);
            A.True(g.Prestige());
            A.True(Real(g.S.Acorns) && Real(g.GlobalDmgMult) && Real(g.AcornRate) && Real(g.PupReward()), "acorn numbers after the migration");
            AutoPlayer.SpendAcorns(g);
            for (int i = 0; i < 300; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.Eq(null, Kit.Check(g), "the run after:");
            string j = Kit.Save(g);
            A.Eq(j, SaveCodec.Serialize(SaveCodec.Deserialize(j)), "save");
        }

        [Test] public static void HeroLevels_AtTheSaveCeiling_StatsStayReal()
        {
            // the highest levels a save may hold (Sanitize clamps there): every stat overflows inside and is capped outside
            int top = GameState.MaxHeroLevel;
            var st = SaveCodec.Deserialize("{\"heroes\":[" + top + "," + (top + 5) + ",2147483647,999999999],\"stage\":500,\"maxStage\":500,\"best\":500,\"gold\":1e300}");
            for (int i = 0; i < HeroDef.Count; i++) A.Eq(top, st.HeroLevels[i], "level clamped");
            var g = new Game(st);
            A.Eq(null, Kit.Check(g));
            for (int h = 0; h < HeroDef.Count; h++)
            {
                A.True(!g.LevelUp((HeroClass)h) && !g.CanLevel((HeroClass)h), "nothing left to buy at the ceiling");
                A.True(double.IsPositiveInfinity(g.CostOf((HeroClass)h, top)) || g.CostOf((HeroClass)h, top) > Game.NumberCeiling, "the next level is beyond any purse");
                A.True(!double.IsNaN(g.LevelCostN((HeroClass)h, 1)) && !double.IsNaN(g.LevelCostN((HeroClass)h, 100000)), "bulk cost is not NaN");
            }
            A.Eq(1e300, g.S.Gold);
            A.Eq("", Goals.Describe(g), "no goal is offered when nothing can be bought");
            A.Eq(0, AutoPlayer.SpendGold(g));
            for (int i = 0; i < 400; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.Eq(null, Kit.Check(g), "after fighting at the level ceiling:");
            A.True(g.S.MaxStage > 500, "and they do win fights: stage " + g.S.MaxStage);
            // level costs: positive, never NaN, never cheaper than the level before, all the way up
            double prev = 0;
            foreach (int lv in new[] { 0, 1, 24, 25, 100, 1000, 5000, 9000, 9500, 9800, 10000, 100000, top })
            {
                double c = Game.LevelCost(HeroClass.Digger, lv);
                A.True(c > 0 && !double.IsNaN(c) && c >= prev, "cost at level " + lv + ": " + c);
                prev = c;
                A.True(!double.IsNaN(Game.BaseHeroDmg(HeroClass.Digger, lv)) && !double.IsNaN(Game.BaseHeroHp(HeroClass.Digger, lv)) && Game.BaseHeroDmg(HeroClass.Digger, lv) >= 0, "base stats at level " + lv);
            }
            A.Eq(0.0, Game.BaseHeroDmg(HeroClass.Digger, 0)); A.Eq(0.0, Game.BaseHeroHp(HeroClass.Digger, -3));
        }

        [Test] public static void FullBurrow_NobodyGetsIn_UntilThereIsRoom()
        {
            var g = Kit.Veteran(4);
            while (!g.BurrowFull) g.AddMember((HeroClass)(g.S.Members.Count % HeroDef.Count), 1 + g.S.Members.Count % MemberDef.MaxStars, MemberTrait.None, null);
            A.Eq(Balance.MemberCap, g.S.Members.Count);
            var names = g.S.Members.Where(m => m.NameIndex >= 0).Select(m => m.NameIndex).ToList();
            A.Eq(names.Count, names.Distinct().Count(), "everyone in a full burrow has their own name");
            A.True(names.All(n => n < MemberDef.NameCount), "the name list is long enough for a full burrow and a board (" + MemberDef.NameCount + " names)");
            for (int i = 0; i < 20; i++) g.Tick(0.1);
            A.Eq(Balance.BoardSize, g.Board.Count, "the board still shows rats");
            g.S.Acorns = 1e9;
            A.True(!g.CanRecruit(0) && g.Recruit(0) == null && g.Board.Count == Balance.BoardSize, "no hiring into a full burrow; the card stays and no acorns are taken");
            A.Eq(1e9, g.S.Acorns);
            // chests never squeeze a rat in
            for (int i = 0; i < 150; i++) g.GainChest(5);
            A.Eq(Balance.MemberCap, g.S.Members.Count);
            A.True(g.S.Inventory.Count <= Balance.InventoryCap);
            // a pup that grows up with no room becomes acorns, once
            g.PupVisibleTimer = 1;
            A.True(g.ClickPup());
            double acorns = g.S.Acorns;
            g.S.Nursery[0] = g.S.PlayTime - Balance.PupGrowSeconds - 1;
            g.Events.Clear();
            g.Tick(0.1);
            A.Eq(1, Kit.Count(g, GameEventType.BurrowFull)); A.Eq(0, Kit.Count(g, GameEventType.MemberJoined)); A.Eq(0, Kit.Count(g, GameEventType.PupGrown));
            A.True(g.S.Acorns > acorns && g.S.Nursery.Count == 0 && g.S.Members.Count == Balance.MemberCap, "acorns instead of a member");
            // the first guest finds the door shut, and does not come back later
            A.True(!g.S.FirstGuestCame);
            g.S.PlayTime += Balance.FirstGuestDelay + 1; g.S.RunTime = Balance.FirstGuestDelay + 1;
            g.Tick(0.1);
            A.True(g.S.FirstGuestCame && g.S.Members.Count == Balance.MemberCap, "the guest came and left");
            // room for exactly one
            var gone = g.Bench()[0];
            A.True(g.ReleaseMember(gone) && !g.BurrowFull && !g.ReleaseMember(gone), "released once");
            A.True(g.CanRecruit(0));
            var hired = g.Recruit(0);
            A.True(hired != null && g.BurrowFull && !g.CanRecruit(0) && g.S.Members.Contains(hired) && g.Board.Count == Balance.BoardSize - 1, "one hire fills it again");
            // a merge makes room too
            var a = g.Bench()[0];
            var twin = g.Bench().FirstOrDefault(m => m != a && m.Class == a.Class && m.Stars == a.Stars);
            if (twin == null) { var other = g.Bench().First(m => m != a); g.ReleaseMember(other); twin = g.AddMember(a.Class, a.Stars, MemberTrait.None, null); }
            if (a.Stars < MemberDef.MaxStars) { A.True(g.Merge(a, twin)); A.True(!g.BurrowFull, "two became one"); }
            A.Eq(null, Kit.Check(g));
            string j = Kit.Save(g);
            A.Eq(j, SaveCodec.Serialize(SaveCodec.Deserialize(j)), "a full burrow saves cleanly");
        }

        [Test] public static void FullBag_OverflowIsSalvaged_NeverLost()
        {
            var g = Kit.Mighty(2, 55, 50);
            double oreBefore = g.S.Ore;
            // epic charms with nothing on them: worth keeping by rarity, never an upgrade for anyone
            for (int i = 0; i < Balance.InventoryCap + 10; i++) g.ReceiveItem(new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Charm, Rarity = Rarity.Epic, Zone = 1 });
            A.Eq(Balance.InventoryCap, g.S.Inventory.Count);
            A.Near(oreBefore + 10 * Balance.SalvageOre[(int)Rarity.Epic], g.S.Ore, 1e-9, "the ten that did not fit were salvaged");
            // chests into a full bag: worn or salvaged, the bag never grows past its cap
            for (int i = 0; i < 40; i++) { g.GainChest(g.S.Zone); A.True(g.S.Inventory.Count <= Balance.InventoryCap, "bag at " + g.S.Inventory.Count); }
            // wearing something from a full bag: whatever is displaced is worn elsewhere, kept or salvaged — the bag never overflows
            // (whether the piece asked for stays on is TEST-02 in reports/an-test.md: a better-scored old piece takes its place back)
            var charm = g.S.Inventory.First(x => x.Slot == ItemSlot.Charm && !x.HasKeywords);
            g.Equip(HeroClass.Digger, charm);
            A.True(g.S.Inventory.Count <= Balance.InventoryCap, "bag at " + g.S.Inventory.Count + " after a swap");
            A.True(g.S.Inventory.Contains(charm) || g.S.Equipped.Contains(charm), "the piece is still ours");
            // "keep legendary only": an epic with no keywords is not kept even when there is room
            g.SalvageFromInventory(g.S.Inventory[0]);
            int n = g.S.Inventory.Count;
            g.S.KeepMinRarity = (int)Rarity.Legendary;
            g.ReceiveItem(new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Charm, Rarity = Rarity.Epic, Zone = 1 });
            A.Eq(n, g.S.Inventory.Count);
            // salvaging something that is not in the bag does nothing
            double ore = g.S.Ore;
            g.SalvageFromInventory(new Item { Id = 5, Rarity = Rarity.Legendary, Zone = 50 });
            var worn = g.S.Equipped.First(x => x != null);
            g.SalvageFromInventory(worn);
            A.True(g.S.Ore == ore && g.S.Equipped.Contains(worn), "only bag items can be salvaged from the bag");
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void PartyOfOne_AndAFallenParty_KeepGoing()
        {
            // nobody hired is not a state the game can be in: the keeper is always there
            var st = new GameState();
            for (int i = 0; i < HeroDef.Count; i++) st.HeroLevels[i] = 0;
            var solo = new Game(st);
            A.Eq(1, solo.S.HeroLevels[0]);
            A.True(solo.Heroes[0].Alive && solo.PartyDps() > 0 && solo.PartyEhp() > 0);
            A.Eq(1, SaveCodec.Deserialize("{\"heroes\":[0,0,0,0]}").HeroLevels[0]);
            A.Eq(1, SaveCodec.Deserialize("{\"heroes\":[-50]}").HeroLevels[0]);
            // alone, wearing keywords that talk about allies: nothing divides by an empty party
            solo.S.Gold = 1e6; solo.LevelUpMany(HeroClass.Digger, 60);
            var ally = new Item { Id = solo.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 1, MainPct = 10 };
            ally.Keywords.Add(Keyword.SwarmPack); ally.Keywords.Add(Keyword.SwarmFollow); ally.Keywords.Add(Keyword.SwarmRally);
            var food = new Item { Id = solo.S.NextItemId++, Slot = ItemSlot.Armor, Rarity = Rarity.Rare, Zone = 1, MainPct = 10 };
            food.Keywords.Add(Keyword.CheeseOnKill); food.Keywords.Add(Keyword.CheeseOnClear); food.Keywords.Add(Keyword.CheeseStash);
            solo.Equip(HeroClass.Digger, ally); solo.Equip(HeroClass.Digger, food);
            for (int i = 0; i < 600; i++) { solo.Tick(0.1); solo.Events.Clear(); }
            A.Eq(null, Kit.Check(solo));
            A.True(solo.S.MaxStage > 3, "a lone keeper still advances: " + solo.S.MaxStage);

            // everyone down at once: one wipe, a wait, then the whole party is back on the stage before
            var w = Kit.Mighty(3, 12, 5);
            w.S.AutoLevel = false;
            var brute = Kit.Foe(w, 1e30, 1e30, 0.2);
            brute.Cooldown = 0.1;
            int wipes = 0; double wipedAt = -1;
            for (int i = 0; i < 40; i++)
            {
                w.Tick(0.1);
                if (Kit.Count(w, GameEventType.PartyWiped) > 0) { wipes += Kit.Count(w, GameEventType.PartyWiped); if (wipedAt < 0) wipedAt = w.S.PlayTime; }
                w.Events.Clear();
                if (wipedAt >= 0) break;
            }
            A.Eq(1, wipes, "the party was wiped");
            A.True(w.RespawnTimer > 0 && w.Enemies.Count == 0, "the field is cleared and the party waits");
            for (int i = 0; i < HeroDef.Count; i++) A.Eq(0.0, w.Heroes[i].Hp, "hero " + i + " is down");
            A.Eq(11, w.S.Stage); A.Eq(12, w.S.MaxStage); A.True(w.S.Farming && w.S.FailStreak == 1);
            double kills = w.S.TotalKills;
            for (double t = 0; t < Balance.PartyRespawnTime - 0.3; t += 0.1) { w.Tick(0.1); wipes += Kit.Count(w, GameEventType.PartyWiped); w.Events.Clear(); }
            A.True(w.Enemies.Count == 0 && w.S.TotalKills == kills && wipes == 1, "nothing happens while the party is down");
            for (int i = 0; i < 6; i++) w.Tick(0.1);
            for (int i = 0; i < HeroDef.Count; i++) A.Near(w.Heroes[i].MaxHp, w.Heroes[i].Hp, w.Heroes[i].MaxHp * 0.3, "hero " + i + " is back");
            A.Eq(null, Kit.Check(w));
        }

        [Test] public static void Stage1_Wipe_StaysOnStage1_AndRecovers()
        {
            var g = Game.NewGame(6);
            g.S.AutoLevel = false;
            var brute = Kit.Foe(g, 1e30, 1e30, 0.2);
            brute.Cooldown = 0.1;
            bool wiped = false;
            for (int i = 0; i < 30 && !wiped; i++) { g.Tick(0.1); wiped = Kit.Count(g, GameEventType.PartyWiped) > 0; g.Events.Clear(); }
            A.True(wiped, "the keeper fell on stage 1");
            A.Eq(1, g.S.Stage); A.Eq(1, g.S.MaxStage);
            A.True(g.S.Farming && g.S.FarmTimer > 0 && g.S.FarmTimer <= Balance.FarmRetryMaxSeconds, "a retry is scheduled: " + g.S.FarmTimer);
            for (int i = 0; i < 1500; i++) { g.Tick(0.1); A.True(g.S.Stage >= 1, "stage never drops below 1"); g.Events.Clear(); }
            A.True(g.S.MaxStage >= 2, "after the retry time the party moves on: stage " + g.S.MaxStage);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void HeadStart_NeverLandsOnABoss_OrPastTheRecord()
        {
            var g = Game.NewGame(1);
            int max = Enums.TalentMaxLevel[(int)TalentType.HeadStart];
            for (int best = 1; best <= GameState.MaxStageAllowed; best++)
                for (int lv = 0; lv <= max; lv++)
                {
                    g.S.BestStageEver = best; g.S.Talents[(int)TalentType.HeadStart] = lv;
                    int st = g.HeadStartStage();
                    if (st < 1 || st > best || Game.IsBossStage(st) || st > best * Balance.TalentHeadStartMaxFraction + 1 || (lv == 0 && st != 1))
                        throw new AssertFailed("best stage " + best + ", shortcut level " + lv + " starts at stage " + st);
                }
            // and the migration really starts there, with supplies that do not count toward the next migration
            var m = Kit.Mighty(3, 400, 300);
            m.S.Talents[(int)TalentType.HeadStart] = max;
            m.S.RunGoldEarned = 1e12;
            int land = m.HeadStartStage();
            A.True(land > 100, "a deep record skips far: " + land);
            A.True(m.Prestige());
            A.Eq(land, m.S.Stage); A.Eq(land, m.S.MaxStage); A.Eq(400, m.S.BestStageEver);
            A.True(m.S.Gold > 0, "supplies for where the party lands");
            A.Eq(0.0, m.S.RunGoldEarned, "supplies are not run gold");
            A.Eq(0.0, m.PendingAcorns());
            A.Eq(null, Kit.Check(m));
        }

        [Test] public static void Migration_Thresholds_AreExact()
        {
            var g = Game.NewGame(1);
            g.S.MaxStage = g.S.BestStageEver = (Balance.PrestigeMinZone - 1) * Balance.StagesPerZone; // the boss stage of the zone before
            g.S.RunGoldEarned = 1e30;
            A.Eq(0.0, g.PendingAcorns(), "one stage short of the migration zone");
            A.True(!g.CanPrestige() && !g.Prestige());
            g.S.MaxStage = g.S.BestStageEver = g.S.MaxStage + 1;
            A.True(g.PendingAcorns() > 0 && g.CanPrestige(), "the first stage of the migration zone is enough");
            g.S.RunGoldEarned = Balance.AcornGoldDivisor * 0.999999;
            A.Eq(0.0, g.PendingAcorns()); A.True(!g.CanPrestige() && !g.Prestige(), "a hair short of one acorn");
            g.S.RunGoldEarned = Balance.AcornGoldDivisor * 4;
            A.Eq(2.0, g.PendingAcorns());
            g.S.RunGoldEarned = Balance.AcornGoldDivisor;
            A.Eq(1.0, g.PendingAcorns());
            g.S.Gold = 777; g.S.RunTime = 55;
            g.Events.Clear();
            A.True(g.Prestige());
            A.Eq(1, Kit.Count(g, GameEventType.Prestige));
            A.Eq(1.0, g.S.Acorns); A.Eq(1.0, g.S.TotalAcornsEarned); A.Eq(1, g.S.Prestiges);
            A.Eq(0.0, g.S.Gold); A.Eq(0.0, g.S.RunGoldEarned); A.Eq(0.0, g.S.RunTime); A.Eq(1, g.S.Stage); A.Eq(1, g.S.MaxStage);
            A.Eq(55.0, g.S.FastestMigration);
            A.True(g.S.HeroLevels[0] == 1 && g.S.HeroLevels.Skip(1).All(l => l == 0) && g.S.Equipped.All(x => x == null) && g.S.Inventory.Count == 0, "a fresh run");
            A.True(!g.CanPrestige() && !g.Prestige(), "not twice in a row");
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Talents_BoughtToTheirCaps_StopThere()
        {
            var g = Game.NewGame(1);
            g.S.Acorns = 1e300;
            for (int t = 0; t < Enums.TalentCount; t++)
            {
                int max = Enums.TalentMaxLevel[t], bought = 0;
                double last = 0;
                while (bought <= max + 5)
                {
                    double cost = Game.TalentCost((TalentType)t, g.S.Talents[t]);
                    if (!g.BuyTalent((TalentType)t)) break;
                    A.True(cost >= last && cost >= 1 && Real(cost), "talent " + t + " cost at level " + bought + ": " + cost);
                    last = cost; bought++;
                }
                A.Eq(max, bought, "talent " + (TalentType)t + " stops at its cap");
                A.True(!g.CanBuyTalent((TalentType)t) && !g.BuyTalent((TalentType)t));
            }
            A.True(Real(g.GlobalDmgMult) && Real(g.GlobalHpMult) && Real(g.GoldMult) && Real(g.Luck) && g.Luck > 0, "every multiplier at the caps is a number");
            A.True(g.CostOf(HeroClass.Digger, 1) > 0 && g.CostOf(HeroClass.Digger, 1) < Game.LevelCost(HeroClass.Digger, 1), "thrift at its cap still charges something");
            A.Near(Balance.CartRegularFreqMax, g.CartFrequency, 1e-12, "cart frequency capped");
            A.True(g.CartValueMult > 1 && Real(g.CartValueMult), "the rest became value: x" + g.CartValueMult);
            A.True(g.HeadStartStages(Enums.TalentMaxLevel[(int)TalentType.HeadStart]) <= g.S.BestStageEver * Balance.TalentHeadStartMaxFraction, "shortcut capped");
            for (int i = 0; i < 200; i++) ItemGen.Generate(g.Rng, i + 1, 5, g.Luck, i % 2 == 0);
            A.Eq(null, Kit.Check(g));
            // without acorns nothing is sold, and a purchase never leaves a negative balance
            var p = Game.NewGame(2);
            A.True(!p.BuyTalent(TalentType.SharpTeeth));
            p.S.Acorns = Game.TalentCost(TalentType.SharpTeeth, 0);
            A.True(p.BuyTalent(TalentType.SharpTeeth));
            A.Eq(0.0, p.S.Acorns);
        }

        [Test] public static void Village_Buildings_CostsAndPurse_Edges()
        {
            var g = Game.NewGame(1);
            A.True(!g.BuyBuilding(BuildingType.Forge), "no ore, no building");
            double c0 = Game.BuildingCost(0);
            g.S.Ore = c0 - 0.01;
            A.True(!g.BuyBuilding(BuildingType.Forge));
            g.S.Ore = c0;
            A.True(g.BuyBuilding(BuildingType.Forge));
            A.Eq(0.0, g.S.Ore); A.Eq(1, g.S.Buildings[(int)BuildingType.Forge]);
            double prev = 0;
            for (int lv = 0; lv <= 3000; lv += lv < 50 ? 1 : 50)
            {
                double c = Game.BuildingCost(lv);
                A.True(c > 0 && !double.IsNaN(c) && c >= prev, "building cost at level " + lv + ": " + c);
                prev = c;
            }
            // a bottomless purse still ends: the cost outgrows any number of ore
            g.S.Ore = 1e300;
            int bought = 0;
            while (bought < 5000 && g.BuyBuilding(BuildingType.Granary)) bought++;
            A.True(bought > 100 && bought < 5000, "granary levels bought with 1e300 ore: " + bought);
            A.True(g.S.Ore >= 0 && Real(g.S.Ore) && Real(g.OfflineCapSeconds) && Real(g.ForgeMult), "ore " + g.S.Ore + ", offline cap " + g.OfflineCapSeconds);
            A.Eq(Math.Min(72, Balance.BaseOfflineCapHours + Balance.GranaryHoursPerLevel * bought) * 3600, g.OfflineCapSeconds, "at most three days to catch up on (CORE-10)");
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Craft_RefitRerollHeirloom_Edges()
        {
            var g = Kit.Mighty(2, 205, 100);
            var it = ItemGen.Generate(new Rng(4), g.S.NextItemId++, 3, 0, false, Rarity.Epic);
            g.S.Inventory.Add(it);
            double cost = g.RefitCost(it);
            A.True(cost >= 1 && cost == Math.Ceiling(cost), "refit cost is a whole number of ore: " + cost);
            g.S.Ore = cost - 0.5;
            A.True(!g.CanRefit(it) && !g.Refit(it), "half an ore short");
            g.S.Ore = cost;
            A.True(g.Refit(it));
            A.Eq(0.0, g.S.Ore); A.Eq(g.S.Zone, it.Zone);
            A.Eq(0.0, g.RefitCost(it), "already at the zone");
            g.S.Ore = 1e9;
            A.True(!g.CanRefit(it) && !g.Refit(it), "nothing to refit");
            A.Eq(1e9, g.S.Ore);
            A.True(!g.Refit(null) && !g.Reroll(null, 0) && g.RefitCost(null) == 0 && g.RerollCost(null) == 0, "no item, no deal");
            A.True(!g.Reroll(it, -1) && !g.Reroll(it, it.Affixes.Count) && !g.Reroll(it, int.MaxValue), "no such option");
            A.Eq(1e9, g.S.Ore);
            double rc = g.RerollCost(it);
            g.S.Ore = rc - 0.5; A.True(!g.Reroll(it, 0));
            g.S.Ore = rc;
            var kinds = it.Affixes.Select(x => x.Type).ToList();
            A.True(g.Reroll(it, 0));
            A.Eq(0.0, g.S.Ore);
            A.True(g.RerollCost(it) > rc, "the next reroll costs more");
            A.True(it.Affixes.Select(x => x.Type).Distinct().Count() == it.Affixes.Count && !kinds.Skip(1).Contains(it.Affixes[0].Type) && it.Affixes[0].Type != kinds[0], "a different option, never a duplicate of the others");
            A.True(it.Affixes.All(x => x.Value >= 0 && Real(x.Value)));
            // an item with every option kind already on it has nothing to turn into: the reroll keeps its kind
            var full = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Charm, Rarity = Rarity.Legendary, Zone = g.S.Zone };
            for (int t = 0; t < 6; t++) full.Affixes.Add(new Affix((AffixType)t, 5));
            g.S.Inventory.Add(full);
            g.S.Ore = 1e12;
            A.True(g.Reroll(full, 2));
            A.Eq(AffixType.GoldPct, full.Affixes[2].Type);
            // heirloom: only something the party has; one at a time; clearing is always fine
            A.True(!g.SetHeirloom(new Item { Id = 424242 }), "not ours");
            A.True(g.Heirloom == null);
            A.True(g.SetHeirloom(it) && g.Heirloom == it);
            A.True(g.SetHeirloom(full) && g.Heirloom == full, "the mark moves");
            A.True(g.SetHeirloom(null) && g.Heirloom == null && g.S.HeirloomId == 0);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Roster_RefusesWhatMakesNoSense()
        {
            var g = Kit.Veteran(8);
            var keeper = g.PartyMember(HeroClass.Digger);
            var stranger = new Member { Id = 9999, Class = HeroClass.Digger, Stars = 3 };
            A.True(!g.AssignMember(null) && !g.AssignMember(stranger) && !g.AssignMember(keeper), "assign: nobody, a stranger, someone already there");
            A.True(!g.ReleaseMember(null) && !g.ReleaseMember(stranger) && !g.ReleaseMember(keeper), "release: nobody, a stranger, a party member");
            A.True(!g.AssignJob(null, CampJob.Ore) && !g.AssignJob(stranger, CampJob.Ore) && !g.AssignJob(keeper, CampJob.Ore) && !g.AssignJob(keeper, CampJob.None), "jobs are for the bench");
            A.True(!g.Merge(keeper, keeper) && !g.Merge(null, keeper) && !g.Merge(keeper, null) && !g.Merge(keeper, stranger), "merge needs two of ours");
            var a = g.AddMember(HeroClass.Digger, 3, MemberTrait.Brave, KeywordTag.Stone);
            var b = g.AddMember(HeroClass.Digger, 2, MemberTrait.None, null);
            var c = g.AddMember(HeroClass.Slinger, 3, MemberTrait.None, null);
            A.True(!g.Merge(a, b) && !g.Merge(a, c), "different stars, different class");
            // camp jobs: two per job, resting is always allowed, the third is refused
            var w1 = g.AddMember(HeroClass.Herbalist, 1, MemberTrait.None, null); var w2 = g.AddMember(HeroClass.Herbalist, 1, MemberTrait.None, null); var w3 = g.AddMember(HeroClass.Herbalist, 2, MemberTrait.None, null);
            A.True(g.AssignJob(w1, CampJob.Cook) && g.AssignJob(w2, CampJob.Cook) && !g.AssignJob(w3, CampJob.Cook) && g.AssignJob(w1, CampJob.Cook), "two cooks; asking again for the same job is fine");
            A.Eq(Balance.CampJobMax, g.JobCount(CampJob.Cook));
            double hp = g.HeroMaxHp(HeroClass.Digger);
            // merging two workers leaves one worker, and the party's bonus follows at once
            A.True(g.Merge(w1, w2));
            A.Eq(1, g.JobCount(CampJob.Cook)); A.Eq(2, w1.Stars);
            A.True(g.HeroMaxHp(HeroClass.Digger) < hp, "one cook fewer");
            A.Near(g.HeroMaxHp(HeroClass.Digger), g.Heroes[0].MaxHp, 1e-9, "the fighting keeper already has the new max hp");
            A.True(g.AssignJob(w3, CampJob.Cook), "the freed spot can be taken");
            // the one on the expedition is the one who stays, whichever way round the merge is asked
            g.Events.Clear();
            A.True(g.Merge(a, keeper));
            A.True(g.S.Members.Contains(keeper) && !g.S.Members.Contains(a) && g.PartyMember(HeroClass.Digger) == keeper && keeper.Stars == 4, "the keeper stays and gains the star");
            A.True(keeper.Tag == KeywordTag.Stone && keeper.Trait == MemberTrait.Brave, "and inherits what he lacked");
            A.Eq(1, Kit.Count(g, GameEventType.MembersMerged));
            // five stars is the top
            var top1 = g.AddMember(HeroClass.EmberMage, 5, MemberTrait.None, null); var top2 = g.AddMember(HeroClass.EmberMage, 5, MemberTrait.None, null);
            A.True(!g.CanMerge(top1, top2) && !g.Merge(top1, top2));
            // sending a worker on the expedition ends the job
            A.True(g.AssignJob(c, CampJob.Scout));
            A.True(g.AssignMember(c));
            A.True(c.Job == CampJob.None && g.JobCount(CampJob.Scout) == 0 && g.PartyMember(HeroClass.Slinger) == c);
            A.Eq(null, Kit.Check(g));
        }
    }
}
