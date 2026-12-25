using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // Keeping a favorite piece (L3, notes/loot.md): refit (bring an item's level up to the current zone),
    // reroll (one non-keyword option), heirloom (one item survives a migration, scaled back to zone 1).
    // Costs are in ore, sized from the item's own salvage value. Reroll dice are the keyword stream.
    public sealed partial class Game
    {
        /// <summary>Ore to bring <paramref name="it"/> up to the current zone (0 if already there or above).</summary>
        public double RefitCost(Item it)
        {
            if (it == null || it.Zone >= S.Zone) return 0;
            var probe = it.Clone();
            ItemGen.Rescale(probe, S.Zone);
            double dz = S.Zone - it.Zone;
            double cost = Balance.RefitSalvageMult * ItemGen.SalvageValue(probe) * Math.Min(1, dz / Balance.RefitFullCostZones);
            if (it.Heirloom) cost *= Balance.HeirloomRefitDiscount;
            return Math.Max(1, Math.Ceiling(cost));
        }

        public bool CanRefit(Item it) { return it != null && it.Zone < S.Zone && S.Ore >= RefitCost(it); }

        /// <summary>Refit: the item's numbers become those of the current zone (keywords and legendary power stay).</summary>
        public bool Refit(Item it)
        {
            if (!CanRefit(it)) return false;
            S.Ore -= RefitCost(it);
            ItemGen.Rescale(it, S.Zone);
            RefreshHeroStats(false);
            Emit(GameEventType.ItemRefit, it.Zone, 0, it.Id.ToString());
            return true;
        }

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
            it.Affixes[affixIndex] = new Affix(type, Math.Round(ItemGen.AffixValue(type, it.Zone, mult) * _kwRng.Range(0.7, 1.3), 1));
            RefreshHeroStats(false);
            Emit(GameEventType.ItemRerolled, affixIndex, (int)type, it.Id.ToString());
            return true;
        }

        // ------------------------------------------------------------------ heirloom

        /// <summary>The item marked to survive the next migration (equipped or in the bag), or null.</summary>
        public Item Heirloom
        {
            get
            {
                if (S.HeirloomId == 0) return null;
                foreach (var it in S.Equipped) if (it != null && it.Id == S.HeirloomId) return it;
                foreach (var it in S.Inventory) if (it.Id == S.HeirloomId) return it;
                return null;
            }
        }

        /// <summary>Mark an equipped or stored item as the heirloom (null clears). One at a time.</summary>
        public bool SetHeirloom(Item it)
        {
            if (it == null) { S.HeirloomId = 0; return true; }
            bool owned = S.Inventory.Contains(it);
            foreach (var e in S.Equipped) if (e == it) owned = true;
            if (!owned) return false;
            S.HeirloomId = it.Id;
            return true;
        }

        /// <summary>Called by Prestige before gear melts: pulls the heirloom out, scaled back to zone 1.</summary>
        private void TakeHeirloomAcross()
        {
            var it = Heirloom;
            S.HeirloomId = 0;
            if (it == null) return;
            int hero = -1;
            for (int i = 0; i < S.Equipped.Length; i++) if (S.Equipped[i] == it) { hero = i / 3; S.Equipped[i] = null; }
            S.Inventory.Remove(it);
            ItemGen.Rescale(it, 1);
            it.Heirloom = true;
            it.Pinned = false; // a new run: free to be outgrown again
            S.HeirloomPending = it;
            S.HeirloomHero = hero;
        }

        /// <summary>After a migration / a hire: the waiting heirloom goes back on its hero (or the bag if it had none).</summary>
        private void PlaceHeirloom()
        {
            var it = S.HeirloomPending;
            if (it == null) return;
            if (S.HeirloomHero >= PartySlots || (S.HeirloomHero >= HeroDef.Count && SlotEmpty(S.HeirloomHero))) S.HeirloomHero = -1; // its free slot stands empty now
            if (S.HeirloomHero >= 0 && !S.IsHiredAt(S.HeirloomHero)) return; // waits for that hero's hire
            S.HeirloomPending = null;
            if (S.HeirloomHero >= 0) EquipSlotAuto(S.HeirloomHero, it);
            else if (!TryAutoEquip(it)) S.Inventory.Add(it);
            if (S.HeirloomHero >= 0) EmitHero(GameEventType.HeirloomReturned, S.HeirloomHero, 0, it.Id.ToString());
            else Emit(GameEventType.HeirloomReturned, -1, 0, it.Id.ToString());
            S.HeirloomHero = -1;
        }
    }
}
