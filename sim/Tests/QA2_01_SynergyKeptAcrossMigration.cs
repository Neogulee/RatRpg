using System;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// QA2-01: auto-equip keeps the build's synergy tiers (CORE-05), also right after a migration, when only the keeper is
    /// hired: the tiers it protects are the build's (Game.BuildTagCount), not the ones the fight counts at that moment.
    /// </summary>
    public static class QA2_01_SynergyKeptAcrossMigration
    {
        private static Item Piece(Game g, Rarity r, ItemSlot slot, params Keyword[] kw)
        {
            var it = ItemGen.Generate(new Rng(1), g.S.NextItemId++, g.S.Zone, 0, false, r);
            it.Slot = slot; it.MainRoll = slot == ItemSlot.Charm ? 0 : 1; it.Affixes.Clear(); it.Legendary = LegendaryEffect.None; it.Keywords.AddRange(kw); it.Zone = 0;
            ItemGen.Rescale(it, g.S.GearZone);
            return it;
        }

        /// <summary>불씨 4(단계 2): 영웅 넷이 키워드 무기 하나씩. 보관함에는 CORE-05가 막아 둔 숫자 전설 무기 하나.</summary>
        private static Game EmberFour(out Item blocked)
        {
            var g = Kit.Mighty(3, 255, 300, 500);
            g.S.Prestiges = 3; g.S.AutoLevel = false;
            for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Epic, ItemSlot.Weapon, Keyword.EmberKindling));
            for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Legendary, ItemSlot.Armor));
            for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Legendary, ItemSlot.Charm));
            blocked = Piece(g, Rarity.Legendary, ItemSlot.Weapon);
            g.ReceiveItem(blocked);
            A.True(g.S.Inventory.Contains(blocked) && g.TagTier(KeywordTag.Ember) == 2, "in the run the protection holds: ember 4, the numeric legendary waits in the bag");
            g.S.RunGoldEarned = 1e15;
            return g;
        }

        [Test] public static void HiringTheOthersBack_DoesNotLetTheBagBreakTheBuild()
        {
            Item blocked;
            var g = EmberFour(out blocked);
            A.True(g.Prestige());
            g.S.Gold = 1e30;
            for (int s = 1; s < 4; s++) A.True(g.LevelUpSlot(s));
            A.Eq(4, g.TagCount(KeywordTag.Ember), "everyone is back, nobody touched the gear: ember count");
            A.Eq(2, g.TagTier(KeywordTag.Ember));
        }

        [Test] public static void ADropWhileTheKeeperIsAlone_DoesNotBreakTheBuild()
        {
            Item blocked;
            var g = EmberFour(out blocked);
            A.True(g.Prestige());
            g.ReceiveItem(Piece(g, Rarity.Legendary, ItemSlot.Weapon)); // the first minutes of the new run
            g.S.Gold = 1e30;
            for (int s = 1; s < 4; s++) A.True(g.LevelUpSlot(s));
            A.Eq(4, g.TagCount(KeywordTag.Ember), "everyone is back: ember count");
        }

        [Test] public static void TheNextChest_FollowsTheBuild_NotTheKeeperAlone()
        {
            Item blocked;
            var g = EmberFour(out blocked);
            g.EquipSlot(0, Piece(g, Rarity.Legendary, ItemSlot.Charm, Keyword.HuntBoss)); // the keeper alone wears as much Hunt as Ember
            g.S.GetEquippedAt(0, ItemSlot.Weapon).Keywords.Clear(); g.RefreshHeroStats(false);
            A.Eq(KeywordTag.Ember, g.MainTag().Value);
            A.True(g.Prestige());
            A.Eq(0, g.TagCount(KeywordTag.Ember)); A.Eq(3, g.BuildTagCount(KeywordTag.Ember));
            A.Eq(KeywordTag.Ember, g.ChestTag().Value, "three embers wait for their heroes");
        }

        [Test] public static void PlayedForHours_NoTierIsEverLostToAutoEquip()
        {
            // a bot that leaves the family and the focus tag alone: only the game moves gear, so the tiers can only grow
            int moves = 0, most = 0;
            foreach (ulong seed in new ulong[] { 3, 7, 11 })
            {
                var g = Game.NewGame(seed); g.RecordCombatEvents = false;
                int tiers = 0; double next = 0;
                while (g.S.PlayTime < 5 * 3600)
                {
                    g.Tick(0.2);
                    if (g.S.PlayTime >= next)
                    {
                        next = g.S.PlayTime + 60;
                        AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); AutoPlayer.TidyInventory(g); AutoPlayer.ChooseTraditions(g);
                        if (AutoPlayer.ShouldPrestige(g, g.SecondsSinceProgress) && g.Prestige()) { moves++; AutoPlayer.SpendAcorns(g); }
                    }
                    g.Events.Clear();
                    int now = Runner.BuildOf(g)[1];
                    A.True(now >= tiers, "seed " + seed + " at " + (int)g.S.PlayTime + " s, migration " + g.S.Prestiges + ": synergy tiers " + tiers + " -> " + now);
                    tiers = now;
                }
                most = Math.Max(most, tiers);
            }
            A.True(moves >= 10 && most >= 1, "the bots migrated (" + moves + ") and wore a synergy (" + most + ")");
        }
    }
}
