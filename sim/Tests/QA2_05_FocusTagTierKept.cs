using System;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// QA2-05: auto-equip used to trade the tier of the tag the player chose for another tag's (it guarded the sum). It guards
    /// the build tag's own tier now.
    /// </summary>
    public static class QA2_05_FocusTagTierKept
    {
        private static Item Piece(Game g, Rarity r, ItemSlot slot, params Keyword[] kw)
        {
            var it = ItemGen.Generate(new Rng(1), g.S.NextItemId++, g.S.Zone, 0, false, r);
            it.Slot = slot; it.MainRoll = slot == ItemSlot.Charm ? 0 : 1; it.Affixes.Clear(); it.Legendary = LegendaryEffect.None; it.Keywords.AddRange(kw); it.Zone = 0;
            ItemGen.Rescale(it, g.S.GearZone);
            return it;
        }

        [Test] public static void AutoEquip_NeverLowersTheTierOfTheTagThePlayerChose()
        {
            var g = Kit.Mighty(3, 255, 300, 500);
            g.S.AutoLevel = false;
            for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Legendary, ItemSlot.Armor));
            g.EquipSlot(0, Piece(g, Rarity.Rare, ItemSlot.Weapon, Keyword.EmberKindling));
            g.EquipSlot(1, Piece(g, Rarity.Rare, ItemSlot.Weapon, Keyword.EmberKindling));
            g.EquipSlot(2, Piece(g, Rarity.Legendary, ItemSlot.Weapon, Keyword.HuntBoss));
            g.EquipSlot(3, Piece(g, Rarity.Legendary, ItemSlot.Weapon));
            g.SetFocusTag(KeywordTag.Ember);
            A.Eq(1, g.TagTier(KeywordTag.Ember)); A.Eq(0, g.TagTier(KeywordTag.Hunt));
            g.ReceiveItem(Piece(g, Rarity.Legendary, ItemSlot.Weapon, Keyword.HuntElite)); // hunt 1 -> 2 if it takes an ember weapon's place
            A.Eq(1, g.TagTier(KeywordTag.Ember), "the player asked for Ember: its tier is not traded for a Hunt tier. ember tier");
        }
    }
}
