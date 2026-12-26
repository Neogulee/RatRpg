// CORE-04: the legendary codex records a power however the hero came to wear it (hand, chest, handed on), not only drops.
// Failed before the fix (codex 0 after a hand equip and after 60 chests).
using System.Collections.Generic;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core04Tests
    {
        [Test] public static void LegendaryCodex_CountsAHandEquip()
        {
            var g = Game.NewGame(3);
            var it = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Charm, Rarity = Rarity.Legendary, Zone = 3, Legendary = LegendaryEffect.Midas };
            g.S.Inventory.Add(it);
            g.Equip(HeroClass.Digger, it);
            A.Eq(1, g.S.LegendaryCodexCount(), "codex entries after putting a legendary on by hand:");
        }

        [Test] public static void LegendaryCodex_CountsChestLegendaries()
        {
            var g = Game.NewGame(8);
            g.S.HeroLevels = new[] { 5, 5, 5, 5, 0, 0 }; g.S.EnsureFamily(); g.RefreshHeroStats(true);
            Balance.ChestLuck = 400; // nearly every chest item legendary (restored by the test runner)
            for (int i = 0; i < 60; i++) g.GainChest(10);
            var worn = new HashSet<string>();
            for (int h = 0; h < HeroDef.Count; h++)
                for (int sl = 0; sl < 3; sl++)
                {
                    var e = g.S.GetEquipped((HeroClass)h, (ItemSlot)sl);
                    if (e != null && e.Legendary != LegendaryEffect.None) worn.Add(h + ":" + e.Legendary);
                }
            A.True(worn.Count > 0, "the chests brought a legendary someone wears");
            A.True(g.S.LegendaryCodexCount() >= worn.Count, "codex " + g.S.LegendaryCodexCount() + " < powers worn right now " + worn.Count);
        }

        [Test] public static void LegendaryCodex_CountsOldSaves_AndSurvivesAMigration()
        {
            var g = SlotTests.Mid();
            g.S.RunGoldEarned = 1e14; g.S.HeroLevels[0] = 60;
            var it = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Charm, Rarity = Rarity.Legendary, Zone = 3, Legendary = LegendaryEffect.Midas };
            g.S.SetEquipped(HeroClass.Digger, ItemSlot.Charm, it); // worn without the codex knowing: a save from before the fix
            A.Eq(0, g.S.LegendaryCodexCount());
            A.Eq(1, SaveCodec.Deserialize(SaveCodec.Serialize(g.S)).LegendaryCodexCount(), "after loading that save:");
            g = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(g.S)));
            A.True(g.Prestige());
            A.True(g.S.GetEquipped(HeroClass.Digger, ItemSlot.Charm).Legendary == LegendaryEffect.Midas, "still on the digger after the move");
            A.Eq(1, g.S.LegendaryCodexCount(), "after the move:");
        }

        [Test] public static void LegendaryDrop_IsNewsOnlyTheFirstTime()
        {
            var g = Game.NewGame(3);
            for (int i = 0; i < 2; i++)
            {
                g.Events.Clear();
                g.ReceiveItem(new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Charm, Rarity = Rarity.Legendary, Zone = 1, Legendary = LegendaryEffect.Midas, Affixes = { new Affix(AffixType.DmgPct, 5 + i) } }); // the second a better one
                A.Eq(i == 0 ? 2.0 : 1.0, g.Events.Find(e => e.Type == GameEventType.ItemDropped).V, "drop " + i + ":");
            }
        }
    }
}
