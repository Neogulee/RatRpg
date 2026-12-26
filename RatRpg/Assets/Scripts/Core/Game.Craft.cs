using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // Working on a favorite piece (L3, notes/loot.md): reroll one non-keyword option for ore, sized from the item's own
    // salvage value. Reroll dice are the keyword stream. (Refit and heirloom went on 12-26: gear stays with the party
    // through migrations and its numbers follow the run's zone by themselves.)
    public sealed partial class Game
    {
        /// <summary>Ore to reroll one option of <paramref name="it"/>; grows with every reroll of that item.</summary>
        public double RerollCost(Item it)
        {
            if (it == null) return 0;
            return Math.Max(1, Math.Ceiling(Balance.RerollSalvageMult * ItemGen.SalvageValue(it) * Math.Pow(Balance.RerollCostGrowth, it.Rerolls)));
        }

        public bool CanReroll(Item it, int affixIndex)
        {
            return it != null && affixIndex >= 0 && affixIndex < it.Affixes.Count && S.Ore >= RerollCost(it);
        }

        /// <summary>Reroll option <paramref name="affixIndex"/> into a different option type (keywords are never touched).</summary>
        public bool Reroll(Item it, int affixIndex)
        {
            if (!CanReroll(it, affixIndex)) return false;
            S.Ore -= RerollCost(it);
            it.Rerolls++;
            var used = new HashSet<AffixType>();
            foreach (var a in it.Affixes) used.Add(a.Type);
            var pool = new List<AffixType>();
            for (int t = 0; t < 6; t++) if (!used.Contains((AffixType)t)) pool.Add((AffixType)t);
            var type = pool.Count > 0 ? pool[_kwRng.Range(0, pool.Count)] : it.Affixes[affixIndex].Type;
            double mult = Balance.RarityStatMult[(int)it.Rarity];
            it.Affixes[affixIndex] = ItemGen.RollAffix(_kwRng, type, it.Zone, mult);
            RefreshHeroStats(false);
            Emit(GameEventType.ItemRerolled, affixIndex, (int)type, it.Id.ToString());
            return true;
        }
    }
}
