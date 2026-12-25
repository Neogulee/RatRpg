// CORE-03: equipping by hand must stick, and must never destroy an item.
// Failed before the fix (the old item jumps straight back; a plain rare put on by hand is salvaged).
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core03Tests
    {
        [Test] public static void ManualEquip_OfALowerScoreItem_Sticks()
        {
            var g = Game.NewGame(3);
            var a = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 5, MainPct = 100 };
            var b = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 5, MainPct = 20 };
            b.Keywords.Add(Keyword.EmberKindling); // wanted for its keyword, not its number
            g.S.SetEquipped(HeroClass.Digger, ItemSlot.Weapon, a);
            g.S.Inventory.Add(b);
            g.RefreshHeroStats(true);
            g.Equip(HeroClass.Digger, b);
            A.True(g.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon) == b, "the digger wears what the player put on");
            A.True(g.S.Inventory.Contains(a), "the old weapon waits in the bag");
        }

        [Test] public static void ManualEquip_NeverSalvagesAnItem()
        {
            var g = Game.NewGame(3);
            g.S.HeroLevels[1] = 1; g.S.EnsureFamily();
            var a = new Item { Id = 1, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 5, MainPct = 100 };
            var c = new Item { Id = 2, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 5, MainPct = 90 };
            var b = new Item { Id = 3, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 5, MainPct = 20 };
            g.S.SetEquipped(HeroClass.Digger, ItemSlot.Weapon, a); g.S.SetEquipped(HeroClass.Slinger, ItemSlot.Weapon, c); g.S.Inventory.Add(b);
            g.RefreshHeroStats(true);
            double ore = g.S.Ore;
            g.Equip(HeroClass.Digger, b);
            int found = 0;
            foreach (var it in new[] { a, b, c })
            {
                bool worn = false; foreach (var e in g.S.Equipped) if (e == it) worn = true;
                if (worn || g.S.Inventory.Contains(it)) found++;
            }
            A.Eq(3, found, "all three weapons still exist (worn or in the bag):");
            A.Eq(ore, g.S.Ore, "nothing was melted for ore:");
        }

        [Test] public static void ManualEquip_SurvivesTheAutomaticTidyingAndASave()
        {
            var g = Game.NewGame(3);
            var a = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 5, MainPct = 100 };
            var b = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 5, MainPct = 20 };
            g.S.SetEquipped(HeroClass.Digger, ItemSlot.Weapon, a); g.S.Inventory.Add(b);
            g.RefreshHeroStats(true);
            g.Equip(HeroClass.Digger, b);
            g.Equip(HeroClass.Digger, b); // pressing it twice changes nothing
            g.SetFocusTag(KeywordTag.Hunt); // looks through the bag again
            A.Eq(b.Id, g.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon).Id, "after the bag was gone through:");
            var re = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(g.S)));
            re.SetFocusTag(null);
            re.ReceiveItem(new Item { Id = 50, Slot = ItemSlot.Weapon, Rarity = Rarity.Epic, Zone = 9, MainPct = 300 });
            A.Eq(b.Id, re.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon).Id, "after a load and a better drop:");
            A.Eq(2, re.S.Inventory.Count, "the old weapon and the drop wait in the bag:");
            re.Equip(HeroClass.Digger, re.S.Inventory[0]);
            A.True(!re.S.Inventory.Exists(x => x.Pinned), "what was taken off is no longer the player's pick");
        }

        [Test] public static void ManualEquip_OfAnUpgrade_DoesNotStopAutoEquip()
        {
            var g = Game.NewGame(3);
            Item W(double main) { return new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Epic, Zone = 5, MainPct = main }; }
            var a = W(50); var b = W(100); var c = W(200); var low = W(20);
            g.Equip(HeroClass.Digger, a); // onto an empty hook
            A.True(!a.Pinned, "nothing was passed over");
            g.S.Inventory.Add(b);
            g.Equip(HeroClass.Digger, b);
            A.True(!b.Pinned, "an upgrade needs no pin");
            g.ReceiveItem(c);
            A.True(g.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon) == c, "a better drop goes on by itself");
            g.S.Inventory.Add(low);
            g.Equip(HeroClass.Digger, low);
            A.True(low.Pinned, "a lower one put on by hand is a choice");
            g.ReceiveItem(W(300));
            A.True(g.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon) == low, "and stays");
        }
    }
}
