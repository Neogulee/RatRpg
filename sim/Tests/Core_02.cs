// CORE-02: an enemy killed by a stone reflect must not be killed a second time by the Thorns legendary on the same hit.
// Failed before the fix (8 spawned, 16 kills counted, double gold); passes with Unit.KillCounted / the e.Alive guard.
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core02Tests
    {
        [Test] public static void Enemy_KilledByReflect_CountsOnce()
        {
            var g = Game.NewGame(11);
            g.S.HeroLevels[0] = 60; // one reflect kills a stage-1 enemy
            var it = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Armor, Rarity = Rarity.Legendary, Zone = 1, Legendary = LegendaryEffect.Thorns };
            it.Keywords.Add(Keyword.StoneSpikes);
            g.S.SetEquipped(HeroClass.Digger, ItemSlot.Armor, it);
            g.RefreshHeroStats(true);
            int spawned = 0, ticks = 0;
            while (g.S.Stage == 1 && ticks++ < 4000)
            {
                g.Heroes[0].Cooldown = 1000; // the digger never swings: only what hits him dies
                int before = g.SpawnedThisStage;
                g.Tick(0.05);
                if (g.S.Stage == 1) spawned = g.SpawnedThisStage; else spawned = System.Math.Max(spawned, before);
                A.True(g.S.TotalKills <= System.Math.Max(spawned, before), "kills " + g.S.TotalKills + " but only " + System.Math.Max(spawned, before) + " enemies ever stepped out");
            }
            A.Eq((double)Balance.KillsPerStage, g.S.TotalKills, "kills counted for the first stage:");
        }
    }
}
