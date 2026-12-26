using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// 12-26 (user): gear stays with the party through a migration — what is worn and what is in the bag. Its numbers follow
    /// the furthest zone of the run; what an item keeps for good is its rarity, keywords, power, option kinds and rolls.
    /// </summary>
    public static class GearKeptTests
    {
        /// <summary>Everything that makes an item what it is; <paramref name="numbers"/> adds what it is worth right now.</summary>
        internal static string Print(Item it, bool numbers = false)
        {
            if (it == null) return "-";
            return "#" + it.Id + " " + it.Slot + " " + it.Rarity + " " + it.Legendary + " n" + it.NameSeed + " rr" + it.Rerolls + (it.Pinned ? " pin" : "") + " q" + it.MainRoll.ToString("R")
                + " [" + string.Join(",", it.Affixes.Select(a => a.Type + ":" + a.Roll.ToString("R"))) + "] {" + string.Join(",", it.Keywords) + "}"
                + (numbers ? " z" + it.Zone + " " + it.MainPct.ToString("R") + " (" + string.Join(",", it.Affixes.Select(a => a.Value.ToString("R"))) + ")" : "");
        }

        private static List<string> All(Game g, bool numbers = false) { return g.S.Equipped.Concat(g.S.Inventory).Select(x => Print(x, numbers)).ToList(); }

        /// <summary>Four heroes deep in a run, geared by chests and drops, ready to migrate.</summary>
        private static Game Geared(ulong seed = 5, int stage = 255)
        {
            var g = Kit.Mighty(seed, stage, 300, 500);
            g.S.Prestiges = 1; g.S.AutoLevel = false;
            var rng = new Rng(seed + 1);
            for (int i = 0; i < 60; i++) g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, g.S.Zone, 6, true));
            for (int i = 0; i < 12; i++) g.GainChest(g.S.Zone);
            g.S.RunGoldEarned = 1e13;
            A.True(g.S.Equipped.Count(x => x != null) == 12 && g.S.Inventory.Count > 0, "everyone is dressed and the bag holds something");
            g.Events.Clear();
            return g;
        }

        private static void ClimbTo(Game g, int stage)
        {
            // the way the game does it: clearing stage after stage (GoToStage is private, so win them)
            for (int i = 0; i < 400000 && g.S.MaxStage < stage; i++) { g.Tick(0.1); g.Events.Clear(); }
            A.True(g.S.MaxStage >= stage, "climbed to " + g.S.MaxStage + " of " + stage);
        }

        private static double Usual(Item it, int zone) { return (Balance.ItemMainBasePct + Balance.ItemMainPerZonePct * (zone - 1)) * Balance.RarityStatMult[(int)it.Rarity]; }

        [Test] public static void Migration_KeepsWhatIsWornAndWhatIsInTheBag()
        {
            var g = Geared();
            var before = All(g);
            A.True(g.S.Equipped.Any(x => x != null && x.HasKeywords), "a keyword piece among them");
            A.True(g.Prestige());
            A.True(All(g).SequenceEqual(before), "same pieces in the same places: ids, keywords, option kinds, rolls");
            A.True(!g.Events.Any(e => e.Type == GameEventType.ItemSalvaged || e.Type == GameEventType.ItemEquipped), "nothing melted, nothing moved");
            A.Eq(null, Kit.Check(g)); A.Eq(null, Kit.CheckStrict(g));
            // and again, through a load
            g = new Game(SaveCodec.Deserialize(Kit.Save(g)));
            g.S.MaxStage = 200; g.S.RunGoldEarned = 1e14;
            A.True(g.Prestige() && All(g).SequenceEqual(before), "a second move changes nothing either");
        }

        [Test] public static void Numbers_ArriveAtTheNewRunsZone_ClimbWithIt_AndNeverSlipBackToFarm()
        {
            var g = Geared();
            var it = g.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon);
            A.Eq(26, it.Zone); A.Near(Usual(it, 26) * it.MainRoll, it.MainPct, 0.051);
            A.True(g.Prestige());
            A.Eq(1, g.S.Zone);
            foreach (var x in g.S.Equipped.Concat(g.S.Inventory)) if (x != null) A.Eq(1, x.Zone, "item #" + x.Id);
            A.Near(Usual(it, 1) * it.MainRoll, it.MainPct, 0.051, "a zone 1 weapon with the same roll");
            g.S.HeroLevels[0] = 400; g.RefreshHeroStats(true); g.LootEnabled = false; // the same pieces all the way
            double hp = g.Heroes[0].MaxHp, main = it.MainPct;
            ClimbTo(g, 41);
            A.Eq(5, it.Zone); A.Near(Usual(it, 5) * it.MainRoll, it.MainPct, 0.051);
            A.True(it.MainPct > main && g.Heroes[0].MaxHp > hp, "worth more, and the wearer feels it at once");
            A.Eq(null, Kit.CheckStrict(g));
            g.LootEnabled = true;
            // back to farm: the stage falls, the numbers don't
            double at5 = it.MainPct;
            g.S.Stage = 12; g.S.Farming = true; g.RefreshHeroStats(false);
            A.Eq(at5, it.MainPct); A.Eq(5, it.Zone);
            g.ReceiveItem(ItemGen.Generate(new Rng(3), g.S.NextItemId++, g.S.Zone, 0, false, Rarity.Legendary));
            A.Eq(null, Kit.CheckStrict(g), "a find from down there is worth as much as the rest:");
        }

        [Test] public static void Shortcut_LandsWithGearOfThatZone()
        {
            var g = Geared(5, 605);
            g.S.Talents[(int)TalentType.HeadStart] = Enums.TalentMaxLevel[(int)TalentType.HeadStart];
            A.True(g.Prestige());
            A.True(g.S.Zone > 10, "the shortcut skips ahead: zone " + g.S.Zone);
            A.Eq(g.S.Stage, g.S.RunStartStage);
            A.True(g.S.Equipped.Where(x => x != null).All(x => x.Zone == g.S.Zone));
            A.Eq(null, Kit.CheckStrict(g));
        }

        [Test] public static void OldPieceAndNewFind_WithTheSameRolls_AreWorthTheSame()
        {
            foreach (int first in new[] { 1, 12, 80 })
                foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
                {
                    var old = ItemGen.Generate(new Rng(9), 1, first, 0, false, r);
                    var fresh = ItemGen.Generate(new Rng(9), 1, 40, 0, false, r);
                    ItemGen.Rescale(old, 77); ItemGen.Rescale(old, 3); ItemGen.Rescale(old, 40);
                    A.Eq(Print(fresh, true), Print(old, true), "found in zone " + first + ":");
                    A.Eq(ItemGen.SalvageValue(fresh), ItemGen.SalvageValue(old));
                    A.Eq(fresh.Score(HeroClass.Slinger), old.Score(HeroClass.Slinger));
                }
        }

        [Test] public static void Reroll_WorksTheSameBeforeAndAfterAMigration()
        {
            var g = Geared();
            var it = g.S.Equipped.First(x => x != null && x.Affixes.Count >= 2);
            g.S.Ore = 1e9;
            double deep = g.RerollCost(it);
            A.True(g.Reroll(it, 0));
            A.True(it.Affixes[0].Roll >= Balance.AffixRollMin && it.Affixes[0].Roll <= Balance.AffixRollMax);
            A.Eq(null, Kit.CheckStrict(g), "rerolled to this zone's numbers:");
            var rolled = Print(it);
            A.True(g.Prestige());
            A.Eq(rolled, Print(it), "the reroll came along");
            A.True(it.Rerolls == 1 && Math.Abs(g.RerollCost(it) - deep * Balance.RerollCostGrowth) <= 1, "the same price as before the move (QA2-02), dearer only for having been rerolled");
            A.True(g.Reroll(it, 1) && it.Rerolls == 2);
            A.Eq(null, Kit.CheckStrict(g)); A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Migration_PaysOreForTheClimb_NoneForGear_NoneForMovingAgainAtOnce()
        {
            var g = Geared();
            g.S.Talents[(int)TalentType.HeadStart] = 3;
            double ore = g.S.Ore, due = g.MigrationOre();
            A.Near(Math.Floor(Balance.MigrationOrePerZone * 25 * (1 + 0.15 * 25)), due, 1e-9, "25 zones climbed, at zone 26");
            var bare = Geared();
            for (int i = 0; i < bare.S.Equipped.Length; i++) bare.S.Equipped[i] = null;
            bare.S.Inventory.Clear();
            A.Eq(due, bare.MigrationOre(), "the same with nothing on");
            A.True(g.Prestige());
            A.Eq(ore + due, g.S.Ore);
            A.True(g.S.Zone > 1); // landed by the shortcut
            g.S.RunGoldEarned = 1e14; g.S.MaxStage = Math.Max(g.S.MaxStage, 81); g.S.RunStartStage = g.S.MaxStage; // one deep kill can already be worth acorns
            ore = g.S.Ore;
            A.True(g.Prestige());
            A.Eq(ore, g.S.Ore, "no climb, no ore:");
        }

        [Test] public static void GearOfAHeroNotHiredYet_Waits_AndCountsFromTheHire()
        {
            var g = Geared();
            A.True(g.Prestige());
            var hers = Enumerable.Range(0, 3).Select(k => g.S.GetEquippedAt(1, (ItemSlot)k)).ToArray();
            A.True(hers.All(x => x != null) && !g.S.IsHiredAt(1));
            var keeper = Enumerable.Range(0, 3).SelectMany(k => g.S.GetEquippedAt(0, (ItemSlot)k).Keywords).Count();
            A.Eq(keeper, Enumerable.Range(0, KeywordDef.TagCount).Sum(t => g.TagCount((KeywordTag)t)), "only the keeper's keywords count");
            double gold = g.GoldMult, alone = g.PartyDps();
            // drops meanwhile go to whoever is here, or the bag: never onto or off a place nobody is at
            var rng = new Rng(4);
            for (int i = 0; i < 40; i++) g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, 1, 9, true));
            A.True(Enumerable.Range(0, 3).All(k => g.S.GetEquippedAt(1, (ItemSlot)k) == hers[k]), "her things are where she left them");
            for (int k = 0; k < 3; k++) { hers[k].Affixes.Add(new Affix(AffixType.GoldPct, 0, 1)); hers[k].Zone = 0; }
            g.RefreshHeroStats(false);
            double before = g.GoldMult;
            g.S.Gold = 1e6;
            A.True(g.LevelUp(HeroClass.Slinger));
            A.True(g.GoldMult > before && g.PartyDps() > alone && g.SlotGearSum(1, AffixType.DmgPct) > 0, "from her hire on they count");
            A.Eq(null, Kit.Check(g)); A.Eq(null, Kit.CheckStrict(g));
        }

        [Test] public static void OldSave_V5_ReadsNumbersAsRolls_AndTheWaitingHeirloomGoesToTheBag()
        {
            // as version 5 wrote them: zone, main value, [kind, value]; marks for the heirloom
            string worn = "{\"id\":11,\"slot\":0,\"r\":3,\"z\":10,\"m\":193.2,\"a\":[[0,98],[3,4.2]],\"leg\":0,\"n\":4,\"hl\":true,\"rr\":2,\"kw\":[1]}"; // rolls 1.0 / 1.0 ...
            string wait = "{\"id\":12,\"slot\":1,\"r\":4,\"z\":1,\"m\":66,\"a\":[[1,41.6]],\"leg\":3,\"n\":7,\"hl\":true,\"kw\":[9]}";
            string bag = "{\"id\":13,\"slot\":2,\"r\":1,\"z\":4,\"m\":0,\"a\":[[2,9999]],\"leg\":0,\"n\":7}";
            string json = "{\"v\":5,\"stage\":95,\"maxStage\":95,\"best\":300,\"gold\":10,\"heroes\":[50,0,0,0,0,0],\"prestiges\":2,\"equipped\":[" + worn + "],\"inventory\":[" + bag + "],\"heirloomId\":11,\"heirloomHero\":1,\"heirloomPending\":" + wait + ",\"nextItem\":14}";
            A.Eq(SaveKind.Ok, SaveCodec.Inspect(json));
            var s = SaveCodec.Deserialize(json);
            A.Eq(GameState.CurrentVersion, s.Version);
            var w = s.Equipped[0];
            A.True(w.Id == 11 && w.Zone == 10 && w.Rerolls == 2 && w.Keywords.Count == 1);
            A.Near(1.0, w.MainRoll, 1e-9); A.Near(193.2, w.MainPct, 1e-9, "same zone, same number:"); A.Near(98, w.Affixes[0].Value, 1e-9);
            var h = s.Inventory.Find(x => x.Id == 12);
            A.True(h != null && s.Inventory.Count == 2, "the waiting heirloom is in the bag");
            A.True(h.Legendary == (LegendaryEffect)3 && h.Zone == 10 && h.MainPct > 66, "worth this run's zone like the rest");
            A.True(s.Inventory.Find(x => x.Id == 13).Affixes[0].Roll <= Balance.AffixRollMax, "a number the dice could never give is brought into range");
            string again = SaveCodec.Serialize(s);
            A.True(!again.Contains("heirloom") && !again.Contains("\"hl\"") && !again.Contains("\"z\""), "nothing of it is written any more");
            A.Eq(again, SaveCodec.Serialize(SaveCodec.Deserialize(again)));
            A.Eq(null, Kit.Check(new Game(s)));
            // a mark without a waiting piece (the usual case) is simply gone
            var plain = SaveCodec.Deserialize(json.Replace("\"heirloomPending\":" + wait, "\"heirloomPending\":null"));
            A.True(plain.Inventory.Count == 1 && plain.Equipped[0] != null);
        }

        [Test] public static void SaveAndLoad_GearNumbersAreExactlyTheSame()
        {
            foreach (int stage in new[] { 15, 255, 1205 })
            {
                var g = Geared(8, stage);
                var b = new Game(SaveCodec.Deserialize(Kit.Save(g)));
                A.True(All(b, true).SequenceEqual(All(g, true)), "at stage " + stage);
                A.Eq(g.PartyDps(), b.PartyDps()); A.Eq(g.GoldMult, b.GoldMult);
                g.S.Stage = Math.Max(1, stage - 30); // farming further back than the best
                b = new Game(SaveCodec.Deserialize(Kit.Save(g)));
                A.True(All(b, true).SequenceEqual(All(g, true)), "farming below stage " + stage);
            }
        }

        [Test] public static void EveryTickLength_AndTimeAway_LeavesGearAtTheRunsZone()
        {
            string save = Kit.Save(Kit.Veteran(5)); // migrates by itself
            foreach (double dt in new[] { 0.05, 0.1, 0.25, 1.0 })
            {
                var g = new Game(SaveCodec.Deserialize(save));
                int moves = g.S.Prestiges, seen = 0, zone = g.S.GearZone;
                for (double t = 0; t < 3 * 3600; t += dt)
                {
                    g.Tick(dt); g.Events.Clear();
                    if (g.S.GearZone == zone) continue;
                    zone = g.S.GearZone; seen++;
                    string err = Kit.CheckStrict(g);
                    A.True(err == null, "tick " + dt + " at " + t + ": " + err);
                }
                A.True(seen > 5 && g.S.Prestiges > moves, "tick " + dt + ": the zone moved " + seen + " times, migrations " + (g.S.Prestiges - moves));
            }
            // away: in one go or in slices, the same gear to the last digit, also after a load
            var a = new Game(SaveCodec.Deserialize(save)); a.SimulateOffline(2.5 * 3600);
            var b = new Game(SaveCodec.Deserialize(save)); b.BeginOffline(2.5 * 3600); while (!b.StepOffline(777)) b.Events.Clear(); b.EndOffline();
            A.True(All(a, true).SequenceEqual(All(b, true)));
            A.Eq(null, Kit.CheckStrict(a));
            A.True(All(new Game(SaveCodec.Deserialize(Kit.Save(a))), true).SequenceEqual(All(a, true)));
        }

        [Test] public static void SynergyNews_OnlyWhenTheBuildReallyGrows_NotAtEveryHireAfterAMove()
        {
            var g = Kit.Mighty(3, 255, 300, 500);
            g.S.AutoLevel = false;
            g.Events.Clear();
            for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Epic, ItemSlot.Weapon, Keyword.EmberKindling));
            A.Eq(2, g.Events.Count(e => e.Type == GameEventType.SynergyTierUp), "ember 2, ember 4");
            for (int moves = 0; moves < 2; moves++)
            {
                g.S.RunGoldEarned = 1e15; g.S.MaxStage = Math.Max(g.S.MaxStage, 255); g.Events.Clear();
                A.True(g.Prestige());
                g.S.Gold = 1e30;
                for (int s = 1; s < 4; s++) A.True(g.LevelUpSlot(s));
                A.Eq(2, g.TagTier(KeywordTag.Ember));
                A.Eq(0, g.Events.Count(e => e.Type == GameEventType.SynergyTierUp), "the same build is no news");
            }
            g.EquipSlot(0, Piece(g, Rarity.Epic, ItemSlot.Charm, Keyword.EmberOnCrit)); g.EquipSlot(1, Piece(g, Rarity.Epic, ItemSlot.Charm, Keyword.EmberOnCrit));
            A.Eq(1, g.Events.Count(e => e.Type == GameEventType.SynergyTierUp && e.V == 3), "ember 6 is");
        }

        // ------------------------------------------------------------------ the bag never empties by itself now

        private static Item Piece(Game g, Rarity r, ItemSlot slot, params Keyword[] kw)
        {
            var it = ItemGen.Generate(new Rng(1), g.S.NextItemId++, g.S.Zone, 0, false, r);
            it.Slot = slot; it.MainRoll = slot == ItemSlot.Charm ? 0 : 1; it.Affixes.Clear(); it.Legendary = LegendaryEffect.None; it.Keywords.AddRange(kw); it.Zone = 0;
            ItemGen.Rescale(it, g.S.GearZone);
            return it;
        }

        [Test] public static void FullBag_TheLeastWorthyMakesRoom_ForSomethingWorthierOnly()
        {
            var g = Kit.Mighty(3, 95, 100);
            for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Legendary, ItemSlot.Weapon)); // nobody needs the finds below
            var plain = Piece(g, Rarity.Epic, ItemSlot.Weapon); g.S.Inventory.Add(plain);
            var worked = Piece(g, Rarity.Uncommon, ItemSlot.Weapon); worked.Rerolls = 1; g.S.Inventory.Add(worked);
            while (g.S.Inventory.Count < Balance.InventoryCap) g.S.Inventory.Add(Piece(g, Rarity.Epic, ItemSlot.Weapon, Keyword.EmberKindling));
            double ore = g.S.Ore;
            var same = Piece(g, Rarity.Epic, ItemSlot.Weapon);
            g.ReceiveItem(same);
            A.True(g.S.Inventory.Contains(plain) && !g.S.Inventory.Contains(same) && g.S.Ore > ore, "no worthier than what is there: melted");
            var better = Piece(g, Rarity.Epic, ItemSlot.Weapon, Keyword.HuntBoss);
            g.ReceiveItem(better);
            A.True(g.S.Inventory.Contains(better) && !g.S.Inventory.Contains(plain), "the plain epic made room for the keyword one");
            A.True(g.S.Inventory.Contains(worked), "what the player spent ore on stays");
            A.Eq(Balance.InventoryCap, g.S.Inventory.Count);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void AutoEquip_DoesNotBreakASynergyTier_UnlessForTheFocusTag()
        {
            var g = Kit.Mighty(3, 95, 100);
            g.EquipSlot(0, Piece(g, Rarity.Rare, ItemSlot.Weapon, Keyword.EmberKindling));
            for (int s = 1; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Legendary, ItemSlot.Weapon));
            g.EquipSlot(0, Piece(g, Rarity.Rare, ItemSlot.Charm, Keyword.EmberOnCrit));
            A.Eq(1, g.TagTier(KeywordTag.Ember));
            var kept = g.S.GetEquippedAt(0, ItemSlot.Weapon);
            g.ReceiveItem(Piece(g, Rarity.Legendary, ItemSlot.Weapon));
            A.True(g.S.GetEquippedAt(0, ItemSlot.Weapon) == kept && g.TagTier(KeywordTag.Ember) == 1, "stronger numbers, but the pair of embers would be gone");
            var ember = Piece(g, Rarity.Legendary, ItemSlot.Weapon, Keyword.EmberKindling);
            g.ReceiveItem(ember);
            A.True(g.S.GetEquippedAt(0, ItemSlot.Weapon) == ember && g.TagTier(KeywordTag.Ember) == 1, "a better one of the same tag is welcome");
            // the player asked for Hunt: its pieces may take an ember's place
            g.SetFocusTag(KeywordTag.Hunt);
            var hunt = Piece(g, Rarity.Legendary, ItemSlot.Charm, Keyword.HuntBoss);
            for (int s = 1; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Legendary, ItemSlot.Charm, Keyword.HuntBoss, Keyword.HuntElite));
            g.ReceiveItem(hunt);
            A.True(g.S.GetEquippedAt(0, ItemSlot.Charm) == hunt, "the focus tag comes first");
            A.Eq(null, Kit.Check(g));
        }
    }
}
