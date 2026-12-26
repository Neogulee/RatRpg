using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// 12-26 independent check of "gear stays through migrations" (PR #224, notes/analysis-1226/qa-gear-keep.md): the promises
    /// the feature leans on, as property and fuzz tests. What GearKeptTests shows on one hand-made party, these look at over
    /// many seeds, many migrations and a random player (equip, salvage, reroll, seats, save and load in between).
    /// </summary>
    public static class GearKeptQaTests
    {
        private static IEnumerable<Item> Owned(GameState s) { return s.Equipped.Where(x => x != null).Concat(s.Inventory); }

        private static Item Piece(Game g, Rarity r, ItemSlot slot, params Keyword[] kw)
        {
            var it = ItemGen.Generate(new Rng(1), g.S.NextItemId++, g.S.Zone, 0, false, r);
            it.Slot = slot; it.MainRoll = slot == ItemSlot.Charm ? 0 : 1; it.Affixes.Clear(); it.Legendary = LegendaryEffect.None; it.Keywords.AddRange(kw); it.Zone = 0;
            ItemGen.Rescale(it, g.S.GearZone);
            return it;
        }

        // ------------------------------------------------------------------ nothing is lost, nothing is made twice

        /// <summary>
        /// A piece of gear leaves the party in one way only: melted for ore. Whatever the random player does — migrate, hire,
        /// swap seats, fill the bag to the brim, save and load — every piece that is gone was paid for (the salvage tally
        /// rose by at least its zone 1 price), a migration and a load move nothing at all, and an id is never handed out twice.
        /// </summary>
        [Test] public static void Fuzz_GearLeavesOnlyByMelting_AndAMigrationMovesNothing()
        {
            int gone = 0, migrations = 0, loads = 0, fullBag = 0;
            foreach (var seed in new ulong[] { 3, 4, 9, 14, 22 })
                for (int variant = 0; variant < 3; variant++)
                {
                    var f = FuzzRun.Start(seed, variant, true);
                    string where = "seed " + seed + " start " + variant;
                    Dictionary<long, Item> before = null; Game was = null; double tally = 0; long nextId = 0; string places = null;
                    Action snap = () =>
                    {
                        was = f.G; before = new Dictionary<long, Item>();
                        foreach (var it in Owned(f.G.S)) before[it.Id] = it;
                        tally = f.G.OreTally[(int)Game.OreSource.Salvage]; nextId = f.G.S.NextItemId;
                        places = string.Join("|", f.G.S.Equipped.Select(x => GearKeptTests.Print(x))) + "//" + string.Join("|", f.G.S.Inventory.Select(x => GearKeptTests.Print(x)));
                    };
                    Action<string> look = when =>
                    {
                        var s = f.G.S;
                        var now = new HashSet<long>(Owned(s).Select(x => x.Id));
                        string at = where + " step " + f.Step + " (" + when + " " + f.Last + ")";
                        foreach (var it in Owned(s))
                            if (!before.ContainsKey(it.Id) && it.Id < nextId) throw new AssertFailed(at + ": item #" + it.Id + " appeared with an id from before (next was " + nextId + ")\n  " + f.Tail());
                        var lost = before.Values.Where(x => !now.Contains(x.Id)).ToList();
                        bool moved = f.Last == "migrate+" && when == "right after";
                        if (f.G != was || moved)
                        {
                            // a load, a migration: the same pieces in the same places
                            string after = string.Join("|", s.Equipped.Select(x => GearKeptTests.Print(x))) + "//" + string.Join("|", s.Inventory.Select(x => GearKeptTests.Print(x)));
                            if (after != places) throw new AssertFailed(at + ": gear moved or changed\n  was " + places + "\n  now " + after + "\n  " + f.Tail());
                            if (moved) { migrations++; foreach (var it in Owned(s)) if (it.Zone != s.GearZone) throw new AssertFailed(at + ": item #" + it.Id + " is at zone " + it.Zone + ", the new run at " + s.GearZone); }
                            else loads++;
                        }
                        else if (lost.Count > 0)
                        {
                            double paid = f.G.OreTally[(int)Game.OreSource.Salvage] - tally, least = lost.Sum(x => Balance.SalvageOre[(int)x.Rarity]);
                            if (paid < least - 1e-9) throw new AssertFailed(at + ": " + lost.Count + " piece(s) gone (" + string.Join(", ", lost.Select(x => "#" + x.Id + " " + x.Rarity)) + ") but only " + paid + " ore came from melting (at least " + least + ")\n  " + f.Tail());
                            gone += lost.Count;
                        }
                        if (s.Inventory.Count == Balance.InventoryCap) fullBag++;
                        snap();
                    };
                    snap();
                    f.Probe = run => look("right after");
                    for (int i = 0; i < 1400; i++)
                    {
                        f.StepOnce();
                        look("after the wait following");
                        string err = Kit.Check(f.G);
                        A.True(err == null, where + " step " + f.Step + ": " + err + "\n  " + f.Tail());
                        f.G.Events.Clear();
                    }
                }
            A.True(gone > 300 && migrations > 5 && loads > 100 && fullBag > 300, "the runs went through what they are meant to shake: melted " + gone + ", migrations " + migrations + ", loads " + loads + ", looks at a full bag " + fullBag);
        }

        /// <summary>Same seed, same play: the same gear to the last digit after hours with several migrations (also with a load in the middle).</summary>
        [Test] public static void SameSeed_SameGear_ThroughMigrations_AlsoWithALoadOnTheWay()
        {
            Func<bool, string> play = reload =>
            {
                var g = new Game(SaveCodec.Deserialize(Kit.Save(Kit.Veteran(12))));
                int moves = g.S.Prestiges;
                for (int i = 0; i < 2 * 3600 * 5; i++)
                {
                    g.Tick(0.2);
                    if (i % 300 == 0) { AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); }
                    g.Events.Clear();
                    if (reload && i == 3600 * 5) g = new Game(SaveCodec.Deserialize(Kit.Save(g)));
                }
                A.True(g.S.Prestiges >= moves + 2, "migrated on the way: " + (g.S.Prestiges - moves));
                A.True(Owned(g.S).Count() >= 12, "geared: " + Owned(g.S).Count());
                A.Eq(null, Kit.CheckStrict(g));
                return g.S.Prestiges + " z" + g.S.GearZone + " " + string.Join("|", g.S.Equipped.Concat(g.S.Inventory).Select(x => GearKeptTests.Print(x, true)));
            };
            // (a load is not invisible: the fight in progress is not saved, so the dice fall differently after it — but the same way every time)
            A.Eq(play(false), play(false), "twice the same:");
            A.Eq(play(true), play(true), "twice the same with a save and load half way:");
        }

        // ------------------------------------------------------------------ the build inside a run (CORE-05)

        /// <summary>
        /// With everyone hired and no focus tag, nothing the game does by itself with gear (drops, chests, tidying the bag)
        /// ever leaves the party with fewer synergy tiers in total. (Right after a migration this does not hold yet: QA2-01.)
        /// </summary>
        [Test] public static void InARun_EveryoneHired_AutoEquipNeverLowersTheSumOfTiers()
        {
            int best = 0, swaps = 0;
            foreach (ulong seed in new ulong[] { 1, 2, 3, 4, 5, 6 })
            {
                var g = Kit.Mighty(seed, 255, 300, 500);
                g.S.Prestiges = 2; g.S.AutoLevel = false;
                var rng = new Rng(seed * 31 + 7);
                int tiers = 0;
                for (int i = 0; i < 700; i++)
                {
                    int what = rng.Range(0, 10);
                    if (what < 6) g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, rng.Range(1, g.S.Zone + 1), rng.Range(0, 12), rng.Chance(0.3)));
                    else if (what < 9) g.GainChest(g.S.Zone);
                    else AutoPlayer.TidyInventory(g);
                    foreach (var e in g.Events) if (e.Type == GameEventType.ItemEquipped) swaps++;
                    g.Events.Clear();
                    int now = 0; for (int t = 0; t < KeywordDef.TagCount; t++) now += g.TagTier((KeywordTag)t);
                    A.True(now >= tiers, "seed " + seed + " piece " + i + ": tiers in all " + tiers + " -> " + now);
                    tiers = now;
                }
                A.Eq(null, Kit.Check(g)); A.Eq(null, Kit.CheckStrict(g));
                best = Math.Max(best, tiers);
            }
            A.True(best >= 2 && swaps > 200, "builds formed (" + best + " tiers) through many swaps (" + swaps + ")");
        }

        // ------------------------------------------------------------------ rerolling

        [Test] public static void Reroll_TouchesOneOptionOnly_StaysInRange_AndFollowsTheZoneLikeTheRest()
        {
            var g = Kit.Mighty(7, 255, 300, 500);
            g.S.Prestiges = 1; g.S.AutoLevel = false; g.LootEnabled = false; g.S.Ore = 1e12;
            var rng = new Rng(77);
            var pool = new List<Item>();
            for (int i = 0; i < 40; i++) { var it = ItemGen.GenerateKeyworded(rng, rng, g.S.NextItemId++, g.S.Zone, 20); if (it.Affixes.Count > 0) pool.Add(it); }
            A.True(pool.Count > 20);
            g.S.Inventory.AddRange(pool.Take(Balance.InventoryCap));
            g.RefreshHeroStats(false);
            int done = 0;
            foreach (var it in g.S.Inventory.ToArray())
                for (int n = 0; n < 6; n++)
                {
                    int ix = rng.Range(0, it.Affixes.Count);
                    string kw = string.Join(",", it.Keywords); var leg = it.Legendary; double q = it.MainRoll, main = it.MainPct; int rr = it.Rerolls;
                    var others = it.Affixes.Where((a, k) => k != ix).Select(a => a.Type + ":" + a.Roll.ToString("R") + ":" + a.Value.ToString("R")).ToList();
                    var kinds = new HashSet<AffixType>(it.Affixes.Select(a => a.Type));
                    double cost = g.RerollCost(it), ore = g.S.Ore;
                    A.Eq(Math.Max(1, Math.Ceiling(Balance.RerollSalvageMult * g.SalvageValue(it) * Math.Pow(Balance.RerollCostGrowth, rr))), cost);
                    A.True(g.Reroll(it, ix));
                    A.Eq(ore - cost, g.S.Ore); A.Eq(rr + 1, it.Rerolls);
                    A.True(g.RerollCost(it) > cost, "the next one costs more");
                    var a2 = it.Affixes[ix];
                    A.True(!kinds.Contains(a2.Type), "a kind the item did not have: " + a2.Type);
                    A.True(a2.Roll >= Balance.AffixRollMin && a2.Roll <= Balance.AffixRollMax, "roll " + a2.Roll);
                    A.Eq(Math.Round(ItemGen.AffixValue(a2.Type, g.S.GearZone, Balance.RarityStatMult[(int)it.Rarity]) * (a2.Type == AffixType.DmgPct || a2.Type == AffixType.HpPct || a2.Type == AffixType.GoldPct ? ItemGen.StarsMult(it.Stars) : 1) * a2.Roll, 1), a2.Value);
                    A.True(others.SequenceEqual(it.Affixes.Where((a, k) => k != ix).Select(a => a.Type + ":" + a.Roll.ToString("R") + ":" + a.Value.ToString("R"))), "the other options are as they were");
                    A.True(kw == string.Join(",", it.Keywords) && leg == it.Legendary && q == it.MainRoll && main == it.MainPct, "keywords, power and the main number too");
                    done++;
                }
            A.True(done > 100);
            A.Eq(null, Kit.CheckStrict(g));
            // refused: no such option, no item, no ore — and nothing is charged
            var one = g.S.Inventory[0]; int count = one.Rerolls; double held = g.S.Ore;
            A.True(!g.Reroll(one, -1) && !g.Reroll(one, one.Affixes.Count) && !g.Reroll(null, 0));
            g.S.Ore = g.RerollCost(one) - 1; held = g.S.Ore;
            A.True(!g.Reroll(one, 0) && g.S.Ore == held && one.Rerolls == count);
            // the rerolled pieces through a migration, the climb after it and a load: same rolls, numbers of the zone
            g.S.Ore = 0; g.S.RunGoldEarned = 1e15;
            var rolled = g.S.Inventory.Select(x => GearKeptTests.Print(x)).ToList();
            A.True(g.Prestige());
            A.True(rolled.SequenceEqual(g.S.Inventory.Select(x => GearKeptTests.Print(x))), "rerolls, counts and all, came along");
            A.Eq(null, Kit.CheckStrict(g));
            var b = new Game(SaveCodec.Deserialize(Kit.Save(g)));
            A.True(rolled.SequenceEqual(b.S.Inventory.Select(x => GearKeptTests.Print(x))), "and through a save");
            A.True(b.S.Inventory.All(x => x.Rerolls == 6) && b.RerollCost(b.S.Inventory[0]) == g.RerollCost(g.S.Inventory[0]), "the count that makes the next one dearer is kept");
        }

        // ------------------------------------------------------------------ a full bag

        /// <summary>
        /// The bag is full for good now. Whatever drops: it never holds more than its places; what the player spent ore on never
        /// leaves; a keyword piece leaves the bag for the fire only if one as good of each of its tags, for the same part, stays
        /// (so another build can be collected), and the game says so (BagOverflow, QA2-03); every piece that left was melted for ore.
        /// </summary>
        [Test] public static void FullBag_AStreamOfFinds_NeverBurnsTheBestOfATag_AndTellsWhatItBurns()
        {
            Func<Item, int> worth = it => (int)it.Rarity * 2 + (it.HasKeywords ? 2 : 0) + (it.Keywords.Count > 1 ? 1 : 0);
            int burnt = 0, tags = 0;
            foreach (ulong seed in new ulong[] { 1, 2, 3, 4 })
            {
                var g = Kit.Mighty(seed, 255, 300, 500);
                g.S.Prestiges = 2; g.S.AutoLevel = false; g.RecordCombatEvents = true;
                g.S.KeepMinRarity = (int)Rarity.Uncommon + (int)(seed % 4);
                var rng = new Rng(seed * 17 + 3);
                for (int i = 0; i < 60; i++) g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, g.S.Zone, rng.Range(0, 6), false));
                for (int i = 0; i < 400 && g.S.Inventory.Count < Balance.InventoryCap; i++) g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, g.S.Zone, 8, true, i % 2 == 0 ? Rarity.Legendary : (Rarity?)null));
                A.Eq(Balance.InventoryCap, g.S.Inventory.Count, "seed " + seed + ": the bag filled up");
                var worked = g.S.Inventory[rng.Range(0, g.S.Inventory.Count)]; worked.Rerolls = 1; // the player's own
                g.Events.Clear();
                for (int i = 0; i < 700; i++)
                {
                    var had = new HashSet<Item>(Owned(g.S)); var bag = new HashSet<Item>(g.S.Inventory); double ore = g.S.Ore;
                    if (rng.Chance(0.5)) g.ReceiveItem(ItemGen.GenerateKeyworded(rng, rng, g.S.NextItemId++, g.S.Zone, rng.Range(0, 30)));
                    else g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, rng.Range(1, g.S.Zone + 1), rng.Range(0, 30), rng.Chance(0.3)));
                    var has = new HashSet<Item>(Owned(g.S)); string at = "seed " + seed + " find " + i;
                    var left = had.Where(x => !has.Contains(x)).ToList(); int melted = g.Events.Count(e => e.Type == GameEventType.ItemSalvaged);
                    var told = g.Events.Where(e => e.Type == GameEventType.BagOverflow).ToList();
                    g.Events.Clear();
                    A.True(g.S.Inventory.Count <= Balance.InventoryCap, at + ": bag " + g.S.Inventory.Count);
                    A.True(left.Count <= melted && (left.Count == 0 || g.S.Ore > ore), at + ": " + left.Count + " piece(s) left the party, " + melted + " melted, ore " + ore + " -> " + g.S.Ore);
                    A.True(Owned(g.S).Contains(worked), at + ": the piece the player rerolled is gone");
                    foreach (var x in left.Where(x => bag.Contains(x) && x.HasKeywords))
                    {
                        burnt++;
                        A.True(told.Any(e => e.S.StartsWith(x.Id + ":") && e.A == (int)x.Rarity && e.V > 0), at + ": #" + x.Id + " was burnt without a word");
                        foreach (var k in x.Keywords)
                            A.True(g.S.Inventory.Any(y => y.Slot == x.Slot && worth(y) >= worth(x) && y.Keywords.Any(q => KeywordDef.TagOf(q) == KeywordDef.TagOf(k))), at + ": the best " + KeywordDef.TagOf(k) + " " + x.Slot + " was burnt");
                    }
                }
                tags = Math.Max(tags, g.S.Inventory.SelectMany(x => x.Keywords).Select(k => KeywordDef.TagOf(k)).Distinct().Count());
                A.Eq(null, Kit.Check(g)); A.Eq(null, Kit.CheckStrict(g));
            }
            A.True(burnt > 20 && tags >= 5, "pieces made room (" + burnt + ") and most builds stayed collectable (" + tags + " tags in one bag)");
        }

        // ------------------------------------------------------------------ seats nobody sits in

        /// <summary>
        /// A rat sent home from a free seat leaves nothing lying there (QA2-06: until 12-27 the pieces stayed on the empty seat,
        /// out of sight and out of reach): each goes to whoever it suits or the bag, none is lost while there is room, and
        /// whoever sits down next is dressed from the bag. A rat moving over to an empty seat takes its gear along.
        /// </summary>
        [Test] public static void EmptiedFreeSeat_GivesItsGearBack_AndTheNextRatIsDressedFromTheBag()
        {
            var g = Kit.Mighty(3, 255, 300, 500);
            g.S.Prestiges = 3; g.S.ExpeditionTable = 2; g.S.AutoLevel = false;
            for (int s = 0; s < 4; s++) foreach (var slot in new[] { ItemSlot.Weapon, ItemSlot.Armor, ItemSlot.Charm }) { var it = Piece(g, Rarity.Legendary, slot); if (slot == ItemSlot.Charm) it.Affixes.Add(new Affix(AffixType.GoldPct, 0, 1)); it.Zone = 0; g.EquipSlot(s, it); }
            var first = g.AddMember(HeroClass.Slinger, 3, MemberTrait.None, null);
            A.True(g.PlaceMember(first, 4));
            var hers = new[] { Piece(g, Rarity.Epic, ItemSlot.Weapon, Keyword.EmberKindling, Keyword.EmberOnCrit), Piece(g, Rarity.Epic, ItemSlot.Armor), Piece(g, Rarity.Epic, ItemSlot.Charm) };
            hers[2].Affixes.Add(new Affix(AffixType.GoldPct, 0, 1)); // a charm with nothing on it is worth nothing to anyone
            foreach (var it in hers) { it.Zone = 0; g.EquipSlot(4, it); }
            A.Eq(2, g.TagCount(KeywordTag.Ember));
            // over to the other seat: gear and all
            A.True(g.SwapSlots(4, 5));
            A.True(Enumerable.Range(0, 3).All(k => g.S.GetEquippedAt(5, (ItemSlot)k) == hers[k] && g.S.GetEquippedAt(4, (ItemSlot)k) == null), "her things moved with her");
            A.Eq(2, g.TagCount(KeywordTag.Ember));
            A.Eq(null, Kit.Check(g)); A.Eq(null, Kit.CheckStrict(g));
            // home: nothing stays on the seat, nothing is lost
            A.True(g.UnassignSlot(5));
            A.True(Enumerable.Range(0, 3).All(k => g.S.GetEquippedAt(5, (ItemSlot)k) == null), "the seat is bare");
            A.True(hers.All(x => Owned(g.S).Contains(x)), "every piece is still the party's");
            A.Eq(null, Kit.Check(g)); A.Eq(null, Kit.CheckStrict(g));
            g.S.RunGoldEarned = 1e15;
            A.True(g.Prestige());
            g = new Game(SaveCodec.Deserialize(Kit.Save(g)));
            A.True(hers.All(x => Owned(g.S).Any(y => y.Id == x.Id)), "also after a migration and a load");
            var next = g.AddMember(HeroClass.Herbalist, 2, MemberTrait.None, null);
            A.True(g.PlaceMember(next, 4) && g.SlotHired(4));
            A.True(Enumerable.Range(0, 3).All(k => g.S.GetEquippedAt(4, (ItemSlot)k) != null) && g.SlotGearSum(4, AffixType.DmgPct) > 0, "the next rat is dressed at once");
            A.Eq(null, Kit.Check(g)); A.Eq(null, Kit.CheckStrict(g));
            // a save from before, with pieces lying on an empty seat: they come back on load
            var st = SaveCodec.Deserialize(Kit.Save(g));
            var lost = Piece(g, Rarity.Legendary, ItemSlot.Charm); lost.Id = st.NextItemId++; st.SetEquippedAt(5, ItemSlot.Charm, lost);
            var old = new Game(st);
            A.True(old.S.GetEquippedAt(5, ItemSlot.Charm) == null && Owned(old.S).Contains(lost));
            A.Eq(null, Kit.Check(old));
        }

        // ------------------------------------------------------------------ the migration's ore

        [Test] public static void MigrationOre_IsForZonesClimbedThisRun_Only()
        {
            foreach (int head in new[] { 0, 3, Enums.TalentMaxLevel[(int)TalentType.HeadStart] })
            {
                var g = Kit.Mighty(5, 605, 300, 500);
                g.S.Prestiges = 4; g.S.AutoLevel = false; g.S.Talents[(int)TalentType.HeadStart] = head;
                double last = -1;
                for (int stage = g.S.RunStartStage; stage <= 605; stage += 7)
                {
                    g.S.MaxStage = Math.Max(g.S.MaxStage, stage);
                    int climbed = g.S.MaxZone - Game.ZoneOf(g.S.RunStartStage);
                    A.Eq(Math.Floor(Balance.MigrationOrePerZone * climbed * (1 + Balance.MigrationOreDepth * (g.S.MaxZone - 1))), g.MigrationOre());
                    A.True(g.MigrationOre() >= last, "never less for going further");
                    last = g.MigrationOre();
                }
                g.S.MaxStage = 605; g.S.RunGoldEarned = 1e15;
                double ore = g.S.Ore, due = g.MigrationOre();
                A.True(g.Prestige());
                A.Eq(ore + due, g.S.Ore, "paid once, at the move");
                A.Eq(g.S.Stage, g.S.RunStartStage);
                A.Eq(0.0, g.MigrationOre(), "head start " + head + ": nothing for where the shortcut dropped the party (zone " + g.S.Zone + ")");
                // stepping back to farm, or a load, changes nothing
                g.S.MaxStage += 25; due = g.MigrationOre();
                g.S.Stage = Math.Max(1, g.S.MaxStage - 20); g.S.Farming = true;
                A.Eq(due, g.MigrationOre());
                var b = new Game(SaveCodec.Deserialize(Kit.Save(g)));
                A.Eq(due, b.MigrationOre(), "the run's start is saved:");
            }
            // a save that says the run set off beyond where it stands is put right
            var st = SaveCodec.Deserialize(Kit.Save(Kit.Mighty(5, 105, 50)));
            st.RunStartStage = 9999; st.Sanitize();
            A.True(st.RunStartStage <= st.MaxStage && new Game(st).MigrationOre() == 0);
        }

        // ------------------------------------------------------------------ saves of version 5

        /// <summary>A v5 item as that version wrote it: its own zone, numbers at that zone, [kind, value] options.</summary>
        private static string V5(Item it)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("{\"id\":").Append(it.Id).Append(",\"slot\":").Append((int)it.Slot).Append(",\"r\":").Append((int)it.Rarity).Append(",\"z\":").Append(it.Zone)
              .Append(",\"m\":").Append(it.MainPct.ToString("R", ci)).Append(",\"a\":[");
            for (int i = 0; i < it.Affixes.Count; i++) sb.Append(i > 0 ? "," : "").Append('[').Append((int)it.Affixes[i].Type).Append(',').Append(it.Affixes[i].Value.ToString("R", ci)).Append(']');
            sb.Append("],\"leg\":").Append((int)it.Legendary).Append(",\"n\":").Append(it.NameSeed);
            if (it.Rerolls > 0) sb.Append(",\"rr\":").Append(it.Rerolls);
            if (it.Pinned) sb.Append(",\"pin\":true");
            if (it.Keywords.Count > 0) sb.Append(",\"kw\":[").Append(string.Join(",", it.Keywords.Select(k => ((int)k).ToString()))).Append(']');
            return sb.Append('}').ToString();
        }

        [Test] public static void OldSave_V5_GearOfEveryZoneAndRarity_BecomesTheSamePieceAtTheRunsZone()
        {
            var rng = new Rng(55);
            foreach (int stage in new[] { 5, 95, 255, 595 })
            {
                var worn = new List<Item>(); var bag = new List<Item>();
                long id = 1;
                for (int i = 0; i < 18; i++) { var it = ItemGen.GenerateKeyworded(rng, rng, id++, rng.Range(1, 70), rng.Range(0, 20)); it.Slot = (ItemSlot)(i % 3); if (it.Slot == ItemSlot.Charm) { it.MainPct = 0; it.MainRoll = 0; } else if (it.MainRoll <= 0) { it.MainRoll = 1; it.MainPct = Math.Round(ItemGen.MainValue(it.Zone, Balance.RarityStatMult[(int)it.Rarity]), 1); } worn.Add(it); }
                for (int i = 0; i < Balance.InventoryCap; i++) { var it = ItemGen.Generate(rng, id++, rng.Range(1, 70), rng.Range(0, 20), rng.Chance(0.5)); if (i % 5 == 0) it.Rerolls = 1 + i % 3; bag.Add(it); }
                foreach (var it in worn.Concat(bag)) { int z = it.Zone; it.Stars = 0; it.Zone = 0; ItemGen.Rescale(it, z); } // there were no stars then
                worn[4].Pinned = true;
                string json = "{\"v\":5,\"stage\":" + stage + ",\"maxStage\":" + stage + ",\"best\":700,\"gold\":10,\"heroes\":[50,50,50,50,0,0],\"prestiges\":3,\"nextItem\":" + id
                    + ",\"equipped\":[" + string.Join(",", worn.Take(12).Select(V5)) + "],\"inventory\":[" + string.Join(",", bag.Select(V5)) + "]}";
                A.Eq(SaveKind.Ok, SaveCodec.Inspect(json));
                var s = SaveCodec.Deserialize(json);
                A.Eq(GameState.CurrentVersion, s.Version);
                A.Eq(null, Kit.Check(new Game(s))); A.Eq(null, Kit.CheckStrict(new Game(s)));
                int zone = s.GearZone, seen = 0;
                foreach (var old in worn.Take(12).Concat(bag))
                {
                    var now = Owned(s).First(x => x.Id == old.Id);
                    A.True(now.Slot == old.Slot && now.Rarity == old.Rarity && now.Legendary == old.Legendary && now.NameSeed == old.NameSeed && now.Rerolls == old.Rerolls
                        && now.Keywords.SequenceEqual(old.Keywords) && now.Affixes.Select(a => a.Type).SequenceEqual(old.Affixes.Select(a => a.Type)), "item #" + old.Id + " is the same piece");
                    A.Eq(zone, now.Zone);
                    // the number it would have had, had it dropped in this zone with the same luck (v5 kept one decimal: within half a percent)
                    var twin = old.Clone(); ItemGen.Rescale(twin, zone);
                    A.Near(twin.MainPct, now.MainPct, 0.005 * twin.MainPct + 0.11, "item #" + old.Id + " main at zone " + zone + " (from zone " + old.Zone + ")");
                    for (int k = 0; k < now.Affixes.Count; k++)
                    {
                        A.Near(twin.Affixes[k].Value, now.Affixes[k].Value, 0.02 * twin.Affixes[k].Value + 0.11, "item #" + old.Id + " option " + now.Affixes[k].Type + " at zone " + zone + " (from zone " + old.Zone + ")");
                        A.True(now.Affixes[k].Roll >= Balance.AffixRollMin && now.Affixes[k].Roll <= Balance.AffixRollMax);
                    }
                    seen++;
                }
                A.Eq(12 + Balance.InventoryCap, seen);
                A.True(s.Equipped[4].Pinned, "a pin on a worn piece is kept");
                string again = SaveCodec.Serialize(s);
                A.Eq(again, SaveCodec.Serialize(SaveCodec.Deserialize(again)), "and from here on it saves as version " + GameState.CurrentVersion + ":");
            }
        }

        [Test] public static void OldSave_V5_WaitingHeirloom_GetsAPlaceEvenInAFullBag()
        {
            var rng = new Rng(8);
            var bag = new List<Item>();
            for (int i = 0; i < Balance.InventoryCap; i++) bag.Add(ItemGen.Generate(rng, 100 + i, 10, 5, false, Rarity.Legendary));
            string wait = "{\"id\":12,\"slot\":1,\"r\":4,\"z\":1,\"m\":66,\"a\":[[1,41.6]],\"leg\":3,\"n\":7,\"hl\":true,\"kw\":[9]}";
            string json = "{\"v\":5,\"stage\":95,\"maxStage\":95,\"best\":300,\"gold\":10,\"heroes\":[50,0,0,0,0,0],\"prestiges\":2,\"inventory\":[" + string.Join(",", bag.Select(V5))
                + "],\"heirloomId\":12,\"heirloomHero\":1,\"heirloomPending\":" + wait + ",\"nextItem\":200}";
            var s = SaveCodec.Deserialize(json);
            A.Eq(Balance.InventoryCap, s.Inventory.Count);
            A.True(s.Inventory.Any(x => x.Id == 12 && x.Keywords.Count == 1 && x.Legendary == (LegendaryEffect)3), "the heirloom that waited for its hero is in the bag");
            A.Eq(null, Kit.Check(new Game(s)));
            A.True(s.NextItemId >= 200 && Owned(s).Select(x => x.Id).Distinct().Count() == Owned(s).Count());
        }
    }
}
