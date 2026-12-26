using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// A piece the player put on over a better-scoring one is pinned (CORE-03, Item.Pinned): only the player's own hand or
    /// a migration takes it off again. Followed here through everything else that moves gear or people.
    /// </summary>
    public static class PinnedGearTests
    {
        private static Item Weapon(Game g, double mainPct, params Keyword[] kw)
        {
            var it = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Epic, Zone = g.S.Zone, MainPct = mainPct };
            it.Keywords.AddRange(kw);
            return it;
        }

        private static void IntoBag(Game g, Item it)
        {
            while (g.S.Inventory.Count >= Balance.InventoryCap) g.SalvageFromInventory(g.S.Inventory[0]);
            g.S.Inventory.Add(it);
        }

        [Test] public static void PinnedPiece_StaysThroughDropsChestsLoadsAndFamilyChanges()
        {
            var g = Kit.Mighty(6, 95, 120);
            g.S.Prestiges = 2;
            for (int slot = 0; slot < g.PartySlots; slot++) g.EquipSlot(slot, Weapon(g, 500));
            A.True(!g.S.Equipped.Any(x => x != null && x.Pinned), "putting gear on an empty hand is no pin");
            var pick = Weapon(g, 5, Keyword.EmberOnCrit);
            IntoBag(g, pick);
            var before = g.S.GetEquippedAt(0, ItemSlot.Weapon);
            g.EquipSlot(0, pick);
            Func<Game, string, bool> stillOn = (game, when) =>
            {
                var worn = game.S.GetEquippedAt(0, ItemSlot.Weapon);
                A.True(worn != null && worn.Id == pick.Id && worn.Pinned, "the player's pick is no longer worn (or no longer pinned) " + when + ": " + (worn == null ? "nothing" : "#" + worn.Id + (worn.Pinned ? " pinned" : " not pinned")));
                A.Eq(null, Kit.Check(game), when + ":");
                return true;
            };
            A.True(g.S.Inventory.Contains(before) && !before.Pinned, "what it replaced waits in the bag");
            stillOn(g, "right after putting it on");
            // everything the game does with gear by itself
            var rng = new Rng(8);
            for (int i = 0; i < 80; i++) g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, g.S.Zone + 5, 6, i % 3 == 0));
            for (int i = 0; i < 40; i++) g.GainChest(g.S.Zone + 3);
            stillOn(g, "after 80 drops and 40 chests");
            foreach (var tag in new KeywordTag?[] { KeywordTag.Hunt, KeywordTag.Ember, null }) g.SetFocusTag(tag);
            AutoPlayer.TidyInventory(g); AutoPlayer.KeepFavorites(g, g.MainTag());
            stillOn(g, "after focus changes and the bots' tidying");
            for (int i = 0; i < 600; i++) { g.Tick(0.1); if (i % 100 == 0) { g.CartVisibleTimer = 5; g.ClickCart(); } g.Events.Clear(); }
            stillOn(g, "after a minute of fights and carts");
            g.SimulateOffline(900);
            stillOn(g, "after a quarter of an hour away");
            // a load keeps the pin
            g = new Game(SaveCodec.Deserialize(Kit.Save(g)));
            stillOn(g, "after a load");
            for (int i = 0; i < 20; i++) g.ReceiveItem(ItemGen.Generate(rng, g.S.NextItemId++, g.S.Zone + 9, 9, true));
            stillOn(g, "after a load and better drops");
            // people come and go: gear stays with the slot
            var keeper2 = g.AddMember(HeroClass.Digger, 4, MemberTrait.Brave, KeywordTag.Stone);
            A.True(g.AssignMember(keeper2));
            stillOn(g, "after another keeper took the slot");
            var twin = g.AddMember(HeroClass.Digger, 4, MemberTrait.None, null);
            A.True(g.Merge(keeper2, twin));
            stillOn(g, "after a merge");
            g.SetBackRow(HeroClass.Digger, true);
            var worker = g.AddMember(HeroClass.Herbalist, 2, MemberTrait.None, null);
            g.AssignJob(worker, CampJob.Cook); g.ReleaseMember(worker);
            stillOn(g, "after row, job and release");
            // work on the piece itself does not unpin it
            var mine = g.S.GetEquippedAt(0, ItemSlot.Weapon);
            g.S.Ore = 1e12;
            g.S.Stage = g.S.MaxStage = g.S.BestStageEver = g.S.Stage + 60; // six zones on: the pick is behind now
            A.True(g.Refit(mine), "refit");
            stillOn(g, "after a refit");
            mine.Affixes.Add(new Affix(AffixType.GoldPct, 3));
            A.True(g.Reroll(mine, 0), "reroll");
            stillOn(g, "after a reroll");
            A.True(g.SetHeirloom(mine) && g.SetHeirloom(null));
            stillOn(g, "after marking and unmarking it");
            // the player's own hand: an upgrade over it. The pick goes to the bag unpinned; an upgrade is not a pin
            var better = Weapon(g, 5000);
            IntoBag(g, better);
            g.EquipSlot(0, better);
            A.True(g.S.GetEquippedAt(0, ItemSlot.Weapon) == better && !better.Pinned, "an upgrade put on by hand is worn, and is not a pin");
            A.True(g.S.Inventory.Contains(mine) && !mine.Pinned, "the pick waits in the bag, no longer anyone's pin");
            A.Eq(null, Kit.Check(g));
            // four far better weapons: each slot ends up with one of them, the keeper's too — a hand-made upgrade is no pin
            for (int i = 1; i <= 4; i++) g.ReceiveItem(Weapon(g, 50000 * i));
            var kept = g.S.GetEquippedAt(0, ItemSlot.Weapon);
            A.True(kept != better && kept.MainPct >= 50000 && !kept.Pinned, "auto-equip is free to replace a hand-made upgrade with something better still: " + kept.MainPct);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void PinnedHeirloom_CrossesAMigration_AndComesBackFreeToBeOutgrown()
        {
            var g = Kit.Mighty(6, 95, 120);
            g.EquipSlot(1, Weapon(g, 500));
            var pick = Weapon(g, 5, Keyword.HuntBoss);
            IntoBag(g, pick);
            g.EquipSlot(1, pick);
            A.True(pick.Pinned && g.SetHeirloom(pick));
            g.S.RunGoldEarned = 1e13;
            g.Events.Clear();
            A.True(g.Prestige());
            // it waits for the slinger's hire, unpinned; nothing else of the old run is left, pinned or not
            A.True(g.S.HeirloomPending == pick && g.S.HeirloomHero == 1 && !pick.Pinned && pick.Heirloom && pick.Zone == 1, "the pick waits for its hero, scaled back and unpinned");
            A.True(g.S.Equipped.All(x => x == null) && g.S.Inventory.Count == 0, "the rest was melted");
            A.Eq(0, Kit.Count(g, GameEventType.HeirloomReturned));
            A.Eq(null, Kit.Check(g));
            g.S.Gold = 1e6;
            A.True(g.LevelUp(HeroClass.Slinger));
            var back = g.Events.FindAll(e => e.Type == GameEventType.HeirloomReturned);
            A.True(back.Count == 1 && back[0].Slot == 1 && back[0].A == (int)HeroClass.Slinger && back[0].S == pick.Id.ToString(), "HeirloomReturned once, for the slinger's slot");
            A.True(g.S.GetEquippedAt(1, ItemSlot.Weapon) == pick && g.S.HeirloomPending == null && !pick.Pinned, "back on its hero, not pinned");
            // the new run outgrows it like any other piece (it has a keyword, so it is kept in the bag)
            var better = Weapon(g, 800);
            g.ReceiveItem(better);
            A.True(g.S.GetEquippedAt(1, ItemSlot.Weapon) == better || g.S.GetEquippedAt(0, ItemSlot.Weapon) == better, "a better drop is worn");
            A.True(g.S.Equipped.Contains(pick) || g.S.Inventory.Contains(pick), "and the old heirloom is still the party's");
            for (int h = 0; h < 2; h++) g.LevelUp((HeroClass)h);
            A.Eq(1, g.Events.Count(e => e.Type == GameEventType.HeirloomReturned), "later level-ups do not return it again");
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Fuzz_PinnedGear_ChangesOnlyByThePlayersHandOrAMigration()
        {
            // random play with gear handed out; whenever a worn piece is pinned, the next step either was a hand-equip or a
            // migration, or the very same piece is still on that slot and still pinned (also across a save and load)
            int pinnedSteps = 0, pins = 0;
            foreach (var seed in new ulong[] { 2, 5, 13, 21 })
                for (int variant = 1; variant < 3; variant++)
                {
                    var f = FuzzRun.Start(seed, variant, true);
                    string act = "";
                    f.Probe = run => act = run.Last; // the action itself (a long wait after it may leave its own note)
                    for (int i = 0; i < 1300; i++)
                    {
                        var s = f.G.S;
                        var was = new Dictionary<int, long>();
                        for (int k = 0; k < s.Equipped.Length; k++) if (s.Equipped[k] != null && s.Equipped[k].Pinned) was[k] = s.Equipped[k].Id;
                        int prestiges = s.Prestiges;
                        f.StepOnce();
                        f.G.Events.Clear();
                        s = f.G.S;
                        string err = Kit.Check(f.G);
                        A.True(err == null, "seed " + seed + " start " + variant + " step " + f.Step + ": " + err + "\n  " + f.Tail());
                        if (was.Count == 0) continue;
                        pinnedSteps++;
                        if (s.Prestiges != prestiges) continue;         // a migration melts the old run's gear
                        bool byHand = act.StartsWith("equip") && !act.EndsWith("-");
                        foreach (var kv in was)
                        {
                            var now = s.Equipped[kv.Key];
                            if (byHand && kv.Key / 3 == HandSlot(act)) continue; // the player changed that rat's gear
                            if (now == null || now.Id != kv.Value || !now.Pinned)
                                throw new AssertFailed("seed " + seed + " start " + variant + " step " + f.Step + ": pinned item #" + kv.Value + " on slot " + kv.Key / 3 + "/" + (ItemSlot)(kv.Key % 3)
                                    + " is now " + (now == null ? "gone" : "#" + now.Id + (now.Pinned ? " (pinned)" : " (not pinned)")) + " after " + act + "\n  " + f.Tail());
                        }
                    }
                    foreach (var it in f.G.S.Equipped) if (it != null && it.Pinned) pins++;
                }
            A.True(pinnedSteps > 300, "the runs really wore pinned gear: " + pinnedSteps + " steps (" + pins + " pinned at the end)");
        }

        /// <summary>The slot of a fuzz "equip&lt;hero&gt;#id" action.</summary>
        private static int HandSlot(string action)
        {
            int i = "equip".Length, n = 0;
            if (i >= action.Length || !char.IsDigit(action[i])) return -1;
            while (i < action.Length && char.IsDigit(action[i])) n = n * 10 + (action[i++] - '0');
            return n;
        }
    }
}
