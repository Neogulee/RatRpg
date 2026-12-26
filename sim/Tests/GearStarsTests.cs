using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>Stars (how deep a find comes from, for good) and the auto-equip that goes by who does the hitting (12-27, notes/analysis-1226/gear-share-plan.md).</summary>
    public static class GearStarsTests
    {
        /// <summary>A plain piece with a middling roll at the party's gear zone.</summary>
        private static Item Piece(Game g, Rarity r, ItemSlot slot, int stars, params Keyword[] kw)
        {
            var it = new Item { Id = g.S.NextItemId++, Slot = slot, Rarity = r, Stars = stars, MainRoll = slot == ItemSlot.Charm ? 0 : 1 };
            if (slot == ItemSlot.Charm) it.Affixes.Add(new Affix(AffixType.DmgPct, 0, 1));
            it.Keywords.AddRange(kw);
            ItemGen.Rescale(it, g.S.GearZone);
            return it;
        }

        private static Game Party(int stage = 255, params int[] levels)
        {
            var g = Kit.Mighty(3, stage, 300, 500);
            g.S.AutoLevel = false;
            for (int i = 0; i < levels.Length; i++) g.S.HeroLevels[i] = g.S.BestHeroLevels[i] = levels[i];
            g.S.EnsureFamily(); g.RefreshHeroStats(true);
            return g;
        }

        // ------------------------------------------------------------------ stars

        [Test] public static void Stars_CapAndFloor_FollowTheDropZone()
        {
            int[] zones = { 1, 12, 13, 37, 49, 60, 61, 120 }, caps = { 1, 1, 2, 4, 5, 5, 6, 10 }, floors = { 0, 0, 0, 1, 2, 2, 3, 7 };
            for (int i = 0; i < zones.Length; i++) { A.Eq(caps[i], ItemGen.StarCap(zones[i]), "cap in zone " + zones[i]); A.Eq(floors[i], ItemGen.StarFloor(zones[i]), "floor in zone " + zones[i]); }
            A.Eq(2, ItemGen.RollStars(null, 50), "no star dice: the floor");
        }

        [Test] public static void Stars_Distribution_MatchesTheChance()
        {
            var rng = new Rng(5); var stars = new Rng(6); var n = new int[12];
            for (int i = 0; i < 20000; i++) n[ItemGen.Generate(rng, i, 50, 0, false, null, stars).Stars]++;
            double[] want = { 0, 0, 0.70, 0.21, 0.063, 0.027 };
            for (int s = 0; s < n.Length; s++) A.Near(s < want.Length ? want[s] : 0, n[s] / 20000.0, s < want.Length && want[s] > 0 ? 0.015 : 0, "★" + s);
        }

        [Test] public static void Stars_MultiplyMainAndPercentOptions_NotTheCappedOnes()
        {
            Func<int, Item> make = stars =>
            {
                var it = new Item { Id = 1, Slot = ItemSlot.Weapon, Rarity = Rarity.Legendary, Stars = stars, MainRoll = 1.1 };
                for (int t = 0; t < 6; t++) it.Affixes.Add(new Affix((AffixType)t, 0, 0.9));
                ItemGen.Rescale(it, 40); return it;
            };
            var a = make(0); var b = make(3); double x = Math.Pow(Balance.StarMult, 3);
            A.Near(x, b.MainPct / a.MainPct, 0.01);
            for (int t = 0; t < 6; t++)
            {
                bool pct = (AffixType)t == AffixType.DmgPct || (AffixType)t == AffixType.HpPct || (AffixType)t == AffixType.GoldPct;
                A.Near(pct ? x : 1, b.Affixes[t].Value / a.Affixes[t].Value, 0.01, ((AffixType)t).ToString());
            }
        }

        [Test] public static void Stars_SurviveRescale_Migration_SaveAndLoad()
        {
            var g = Party();
            var rng = new Rng(9); var stars = new Rng(10);
            for (int i = 0; i < 60; i++) g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, g.S.Zone, 6, true, null, stars));
            Func<Game, bool, string> all = (x, numbers) => string.Join("|", x.S.Equipped.Concat(x.S.Inventory).Select(it => GearKeptTests.Print(it, numbers)));
            A.True(g.S.Equipped.Any(x => x != null && x.Stars >= 2), "starred gear is worn");
            string kinds = all(g, false), numbers0 = all(g, true);
            A.Eq(numbers0, all(new Game(SaveCodec.Deserialize(Kit.Save(g))), true), "save and load:");
            var one = g.S.Equipped.First(x => x != null && x.Stars > 0); string was = GearKeptTests.Print(one, true);
            foreach (int z in new[] { 1, 200, 3, one.Zone }) ItemGen.Rescale(one, z);
            A.Eq(was, GearKeptTests.Print(one, true), "up and down:");
            g.S.RunGoldEarned = 1e15;
            A.True(g.Prestige());
            A.Eq(kinds, all(g, false), "a migration:"); A.Eq(null, Kit.CheckStrict(g));
        }

        [Test] public static void Stars_ComeFromWhereItDropped_NotFromTheGearZone()
        {
            var g = Party(495);
            for (int s = 0; s < 4; s++) foreach (ItemSlot k in Enum.GetValues(typeof(ItemSlot))) g.EquipSlot(s, Piece(g, Rarity.Legendary, k, 5));
            g.S.Stage = 95; g.S.KeepMinRarity = 1;
            var stars = new Rng(4); int seen = 0; long first = g.S.NextItemId;
            for (int i = 0; i < 200; i++) g.ReceiveItem(ItemGen.Generate(new Rng((ulong)i), g.S.NextItemId++, g.S.Zone, 20, true, null, stars));
            foreach (var it in g.S.Inventory.Where(x => x.Id >= first)) { A.True(it.Stars <= 1, "zone 10 gives at most one star, got " + it.Stars); A.Eq(50, it.Zone, "worth the run's best zone:"); seen++; }
            A.True(seen > 5);
        }

        [Test] public static void Stars_NeverMoveTheFightsDice()
        {
            double chance = Balance.StarChance;
            var states = new List<ulong>();
            foreach (double c in new[] { 0, chance })
            {
                Balance.StarChance = c; // (restored by the runner)
                var g = Party(255); var before = g.Rng.State;
                for (int i = 0; i < 300; i++) { g.CartVisibleTimer = 5; g.ClickCart(); g.GainChest(g.S.Zone); }
                A.True(g.Rng.State != before);
                states.Add(g.Rng.State);
            }
            A.Eq(states[0], states[1]);
        }

        [Test] public static void Chest_ItemHasAtLeastCapMinusOneStars_AndOneMainTagKeyword()
        {
            var g = Party(495);
            for (int s = 0; s < 4; s++) foreach (ItemSlot k in Enum.GetValues(typeof(ItemSlot))) { var it = Piece(g, Rarity.Legendary, k, 9); g.EquipSlot(s, it); it.Pinned = true; }
            g.S.GetEquippedAt(0, ItemSlot.Weapon).Keywords.Add(Keyword.HuntBoss); g.RefreshHeroStats(false);
            var stars = new HashSet<int>(); int two = 0;
            for (int i = 0; i < 24; i++) g.GainChest(g.S.Zone);
            foreach (var it in g.S.Inventory)
            {
                stars.Add(it.Stars); A.True(it.Stars == 4 || it.Stars == 5, "★" + it.Stars + " in zone 50");
                A.True(it.Keywords.All(k => KeywordDef.TagOf(k) == KeywordTag.Hunt) && it.Keywords.Count >= 1, "the party's main tag");
                if (it.Keywords.Count > 1) { two++; A.Eq(Rarity.Epic, it.Rarity, "only an epic can roll a second one:"); }
            }
            A.True(g.S.Inventory.Count >= 10 && two < g.S.Inventory.Count);
        }

        [Test] public static void Stars_Save_RoundTrips_OldSavesHaveNone_AndOddNumbersAreClamped()
        {
            string head = "{\"v\":6,\"stage\":95,\"maxStage\":95,\"best\":95,\"gold\":1,\"heroes\":[50,0,0,0,0,0],\"nextItem\":9,\"inventory\":[{\"id\":4,\"slot\":0,\"r\":3,\"q\":1,\"a\":[[0,1]],\"leg\":0,\"n\":4";
            var six = SaveCodec.Deserialize(head + "}]}");
            A.Eq(0, six.Inventory[0].Stars); A.Eq(GameState.CurrentVersion, six.Version);
            var seven = SaveCodec.Deserialize(head + ",\"st\":4}]}");
            A.Eq(4, seven.Inventory[0].Stars);
            A.Near(Math.Pow(Balance.StarMult, 4), seven.Inventory[0].MainPct / six.Inventory[0].MainPct, 0.01);
            string again = SaveCodec.Serialize(seven);
            A.True(again.Contains("\"st\":4")); A.Eq(again, SaveCodec.Serialize(SaveCodec.Deserialize(again)));
            foreach (string odd in new[] { "-3", "2147483647", "1e300" })
            {
                var it = SaveCodec.Deserialize(head + ",\"st\":" + odd + "}]}").Inventory[0];
                A.True(it.Stars >= 0 && it.Stars <= ItemGen.StarCap(Balance.WorldEndZone) && it.MainPct > 0 && !double.IsInfinity(it.MainPct), odd + " -> " + it.Stars);
            }
        }

        [Test] public static void Reroll_KeepsStars_AndRollsAtTheStarredValue()
        {
            var g = Party(); g.S.Ore = 1e12;
            var it = Piece(g, Rarity.Epic, ItemSlot.Weapon, 3);
            foreach (var t in new[] { AffixType.CritChance, AffixType.LifeSteal, AffixType.AtkSpeedPct }) it.Affixes.Add(new Affix(t, 0, 1));
            it.Zone = 0; g.S.Inventory.Add(it); g.RefreshHeroStats(false);
            A.True(g.Reroll(it, 0));
            var a = it.Affixes[0]; // only the "+%" kinds were left to turn into
            A.Near(ItemGen.AffixValue(a.Type, g.S.GearZone, Balance.RarityStatMult[3]) * Math.Pow(Balance.StarMult, 3) * a.Roll, a.Value, 0.06);
            A.Eq(3, it.Stars); A.Eq(null, Kit.CheckStrict(g));
        }

        [Test] public static void FullBag_StarsCountInWorth()
        {
            var g = Party();
            for (int s = 0; s < 4; s++) { var w = Piece(g, Rarity.Legendary, ItemSlot.Weapon, 9); g.EquipSlot(s, w); w.Pinned = true; }
            var dull = Piece(g, Rarity.Legendary, ItemSlot.Weapon, 0); g.S.Inventory.Add(dull);
            while (g.S.Inventory.Count < Balance.InventoryCap) g.S.Inventory.Add(Piece(g, Rarity.Legendary, ItemSlot.Weapon, 5));
            var bright = Piece(g, Rarity.Epic, ItemSlot.Weapon, 4);
            g.ReceiveItem(bright);
            A.True(g.S.Inventory.Contains(bright) && !g.S.Inventory.Contains(dull), "an epic of four stars takes a starless legendary's place");
        }

        [Test] public static void NextToMelt_IsWhatTheNextOverflowMelts()
        {
            var g = Party(495);
            for (int s = 0; s < 4; s++) foreach (ItemSlot k in Enum.GetValues(typeof(ItemSlot))) { var x = Piece(g, Rarity.Legendary, k, 9); g.EquipSlot(s, x); x.Pinned = true; }
            var rng = new Rng(21); var stars = new Rng(22); int melted = 0;
            A.True(g.NextToMelt() == null, "room left: nothing");
            for (int i = 0; i < 400; i++)
            {
                var next = g.NextToMelt(); var bag = new HashSet<Item>(g.S.Inventory);
                A.True((next == null) == (bag.Count < Balance.InventoryCap));
                // no keyword: it cannot outrank another piece of its tag, only push out the least worthy (or be it)
                var find = ItemGen.Generate(rng, g.S.NextItemId++, g.S.Zone, 30, true, (Rarity)rng.Range(3, 5), stars);
                if (rng.Chance(0.1)) find.Rerolls = 1;
                if (next == null && rng.Chance(0.5)) find.Keywords.Add((Keyword)rng.Range(1, 19));
                g.ReceiveItem(find);
                var gone = bag.Where(x => !g.S.Inventory.Contains(x)).ToList();
                if (gone.Count == 0) continue;
                A.True(gone.Count == 1 && gone[0] == next, "find " + i + ": pointed at #" + (next == null ? 0 : next.Id) + ", melted #" + gone[0].Id);
                melted++;
            }
            A.True(melted > 15, "overflows: " + melted);
        }

        // ------------------------------------------------------------------ auto-equip

        [Test] public static void AutoEquip_BestWeaponGoesToTheMainDamageDealer_AndIsHandedDown()
        {
            var g = Party(255, 400, 300, 300, 300);
            var had = new Item[4];
            for (int s = 0; s < 4; s++) { had[s] = Piece(g, Rarity.Epic, ItemSlot.Weapon, s == 0 ? 2 : 1); g.EquipSlot(s, had[s]); }
            var best = Piece(g, Rarity.Epic, ItemSlot.Weapon, 3);
            g.Events.Clear();
            g.ReceiveItem(best);
            A.True(g.S.GetEquippedAt(0, ItemSlot.Weapon) == best, "the keeper hits hardest: hers");
            A.True(g.S.GetEquippedAt(1, ItemSlot.Weapon) == had[0], "what she had goes to the slinger");
            var up = g.Events.Where(e => e.Type == GameEventType.GearUpgraded).ToList();
            A.True(up.Count == 1 && up[0].Slot == 0 && up[0].A == 0 && up[0].S == best.Id + ":3:d" && up[0].V > Balance.GearUpgradeNotice, "one piece of news for the whole chain: " + string.Join(" ", g.Events));
        }

        [Test] public static void AutoEquip_HandMeDowns_AlwaysEnd_AndNeverLowerTheSum()
        {
            foreach (ulong seed in new ulong[] { 1, 2, 3 })
            {
                var g = Party(495, 400, 350, 380, 300);
                g.S.ExpeditionTable = 2; g.PlaceMember(g.AddMember(HeroClass.Digger, 5, MemberTrait.None, KeywordTag.Hunt), 4); g.PlaceMember(g.AddMember(HeroClass.EmberMage, 2, MemberTrait.None, null), 5);
                var rng = new Rng(seed); var stars = new Rng(seed + 9);
                for (int i = 0; i < 300; i++)
                {
                    var it = rng.Chance(0.3) ? ItemGen.GenerateKeyworded(rng, rng, g.S.NextItemId++, rng.Range(1, 50), 8, null, null, 0, stars) : ItemGen.Generate(rng, g.S.NextItemId++, rng.Range(1, 50), 8, false, null, stars);
                    KeywordTag? tag = g.ChestTag();
                    g.ReceiveItem(it);
                    if (g.ChestTag() != tag) continue; // the sum is counted by the build tag of the moment
                    // whoever wears it would not rather have back what lies in the bag... unless the build's tier stands against it
                    for (int s = 0; s < g.PartySlots; s++) if (g.S.GetEquippedAt(s, it.Slot) == it) A.True(g.SlotGain(s, it) == 0);
                }
                A.Eq(null, Kit.Check(g)); A.Eq(null, Kit.CheckStrict(g));
            }
        }

        [Test] public static void AutoEquip_FreeSeat_WeighedByItsOwnDamage()
        {
            var g = Party(255, 400, 300, 300, 300);
            g.S.ExpeditionTable = 1;
            var second = g.AddMember(HeroClass.Digger, 3, MemberTrait.None, null); g.PlaceMember(second, 4); g.S.HeroLevels[4] = g.S.BestHeroLevels[4] = 200; g.RefreshHeroStats(true);
            for (int s = 0; s < 5; s++) g.EquipSlot(s, Piece(g, Rarity.Epic, ItemSlot.Weapon, s == 4 ? 0 : 1));
            var best = Piece(g, Rarity.Epic, ItemSlot.Weapon, 3);
            g.ReceiveItem(best);
            A.True(g.S.GetEquippedAt(0, ItemSlot.Weapon) == best, "a keeper of half the level does not take the first keeper's weapon, however poor her own");
        }

        [Test] public static void AutoEquip_AfterAMove_NothingIsPassedAround()
        {
            // the gear was settled before the migration; hiring everyone back (all at level 1, the shares of a moment upside down) moves none of it
            var g = Party(495, 400, 330, 350, 300);
            var rng = new Rng(12); var stars = new Rng(13);
            for (int i = 0; i < 400; i++) g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, g.S.Zone, 8, true, null, stars));
            for (int i = 0; i < 6; i++) AutoPlayer.TidyInventory(g);
            var worn = g.S.Equipped.ToArray();
            g.S.RunGoldEarned = 1e15; A.True(g.Prestige()); g.S.Gold = 1e30;
            for (int s = 1; s < 4; s++) A.True(g.LevelUpSlot(s));
            A.True(worn.SequenceEqual(g.S.Equipped), "everyone wears what they wore");
        }

        [Test] public static void AutoEquip_BuildTagPiece_CountsDouble_AndOnlyItsTierIsGuarded()
        {
            var g = Party(495);
            for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Epic, ItemSlot.Weapon, 3, s < 3 ? new[] { Keyword.HuntBoss } : new Keyword[0]));
            for (int s = 1; s < 4; s++) g.S.GetEquippedAt(s, ItemSlot.Weapon).Pinned = true; // only the keeper can change
            A.Eq(KeywordTag.Hunt, g.ChestTag().Value); // three: tier 1, one to spare
            var hunt = g.S.GetEquippedAt(0, ItemSlot.Weapon);
            g.ReceiveItem(Piece(g, Rarity.Epic, ItemSlot.Weapon, 4));
            A.True(g.S.GetEquippedAt(0, ItemSlot.Weapon) == hunt, "one star more is not worth a piece of the build");
            var five = Piece(g, Rarity.Epic, ItemSlot.Weapon, 5);
            g.ReceiveItem(five);
            A.True(g.S.GetEquippedAt(0, ItemSlot.Weapon) == five && g.TagTier(KeywordTag.Hunt) == 1, "two are, while the tier holds");
            // ...and not at the price of the tier
            g.EquipSlot(0, Piece(g, Rarity.Epic, ItemSlot.Weapon, 0)); g.S.GetEquippedAt(0, ItemSlot.Weapon).Pinned = true;
            g.S.GetEquippedAt(1, ItemSlot.Weapon).Pinned = false;
            var second = g.S.GetEquippedAt(1, ItemSlot.Weapon);
            g.ReceiveItem(Piece(g, Rarity.Legendary, ItemSlot.Weapon, 8));
            A.True(g.S.GetEquippedAt(1, ItemSlot.Weapon) == second && g.TagTier(KeywordTag.Hunt) == 1, "the build tag's tier is never given up");
            g.EquipSlot(2, Piece(g, Rarity.Epic, ItemSlot.Charm, 3, Keyword.HuntElite)); // hunt 3: still the build
            // another tag's tier is: a pair of embers on two charms gives way to better numbers
            for (int s = 0; s < 4; s++) { var c = Piece(g, Rarity.Rare, ItemSlot.Armor, 0, s < 2 ? new[] { Keyword.EmberKindling } : new Keyword[0]); g.EquipSlot(s, c); c.Pinned = s > 0; }
            A.Eq(1, g.TagTier(KeywordTag.Ember)); A.Eq(KeywordTag.Hunt, g.ChestTag().Value);
            var plate = Piece(g, Rarity.Legendary, ItemSlot.Armor, 6);
            g.ReceiveItem(plate);
            A.True(g.S.GetEquippedAt(0, ItemSlot.Armor) == plate && g.TagTier(KeywordTag.Ember) == 0, "a tag that is not the build does not freeze a slot");
        }

        [Test] public static void ManualEquip_PinRule_UsesTheSameScore()
        {
            var g = Party(495, 400, 300, 300, 300);
            var strong = Piece(g, Rarity.Epic, ItemSlot.Weapon, 5); g.EquipSlot(0, strong);
            var weak = Piece(g, Rarity.Epic, ItemSlot.Weapon, 2); g.S.Inventory.Add(weak);
            g.EquipSlot(0, weak);
            A.True(weak.Pinned, "the game would undo it: the player's pick stays");
            g.EquipSlot(0, strong);
            A.True(!strong.Pinned && !weak.Pinned, "an upgrade is no pin");
            for (int i = 0; i < 20; i++) g.ReceiveItem(ItemGen.Generate(new Rng((ulong)i), g.S.NextItemId++, 1, 0, false));
            A.True(g.S.GetEquippedAt(0, ItemSlot.Weapon) == strong);
        }

        [Test] public static void GearUpgraded_OnlyForARealStep_WithTheRatioOfTheSheet()
        {
            var g = Party(495, 400, 300, 300, 300);
            var w = Piece(g, Rarity.Epic, ItemSlot.Weapon, 3); g.EquipSlot(0, w);
            for (int s = 1; s < 4; s++) { var x = Piece(g, Rarity.Epic, ItemSlot.Weapon, 9); g.EquipSlot(s, x); x.Pinned = true; }
            var near = Piece(g, Rarity.Epic, ItemSlot.Weapon, 3); near.MainRoll = 1.05; near.Zone = 0;
            g.Events.Clear(); g.ReceiveItem(near);
            A.True(g.S.GetEquippedAt(0, ItemSlot.Weapon) == near && !g.Events.Any(e => e.Type == GameEventType.GearUpgraded), "a few percent: worn, no news");
            for (int s = 1; s < 4; s++) { g.S.HeroLevels[s] = 1; } g.RefreshHeroStats(true);
            double before = g.PartyDps();
            var step = Piece(g, Rarity.Epic, ItemSlot.Weapon, 5);
            g.Events.Clear(); g.ReceiveItem(step);
            var e1 = g.Events.Single(e => e.Type == GameEventType.GearUpgraded);
            A.Near(g.PartyDps() / before, e1.V, 1e-9); A.Eq(step.Id + ":5:d", e1.S);
        }
    }
}
