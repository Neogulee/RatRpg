using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // Item drops, equipping and salvage.
    public sealed partial class Game
    {
        // ============================================================== items

        public const double NumberCeiling = 1e300;

        private void AddGold(double g)
        {
            if (double.IsNaN(g) || g < 0) return;
            g = Math.Min(g, NumberCeiling);
            S.Gold = Math.Min(NumberCeiling, S.Gold + g);
            S.RunGoldEarned = Math.Min(NumberCeiling, S.RunGoldEarned + g);
            S.LifetimeGold = Math.Min(NumberCeiling, S.LifetimeGold + g);
            _goldThisSecond += g;
        }

        public void ReceiveItem(Item it)
        {
            if (it.Rarity == Rarity.Legendary) S.LegendariesFound++;
            // V: 0 = kept/salvaged, 1 = equipped as an upgrade, 2 = gave a hero a legendary power they lacked.
            // The UI only celebrates 2 — legendaries are common enough later that "found one" alone is noise.
            bool upgrade = TryAutoEquip(it);
            int heroGot = -1;
            if (upgrade)
                for (int i = 0; i < HeroDef.Count && heroGot < 0; i++)
                    if (S.GetEquipped((HeroClass)i, it.Slot) == it) heroGot = i;
            // first time ever this hero wields this power (survives migrations): a codex entry
            bool newPower = false;
            if (upgrade && it.Legendary != LegendaryEffect.None && heroGot >= 0)
            {
                int bit = 1 << (int)it.Legendary;
                newPower = (S.LegendaryPowers[heroGot] & bit) == 0;
                S.LegendaryPowers[heroGot] |= bit;
            }
            Emit(GameEventType.ItemDropped, (int)it.Rarity, newPower ? 2 : upgrade ? 1 : 0, heroGot + ":" + (int)it.Legendary);
            if (upgrade) return;
            if ((it.HasKeywords || (int)it.Rarity >= S.KeepMinRarity) && S.Inventory.Count < Balance.InventoryCap)
            {
                S.Inventory.Add(it);
                return;
            }
            Salvage(it);
        }

        private void Salvage(Item it)
        {
            double ore = ItemGen.SalvageValue(it);
            S.Ore += ore;
            EmitCombat(GameEventType.ItemSalvaged, (int)it.Rarity, ore);
        }

        /// <summary>
        /// Equip on the hero that benefits most. Returns true if equipped.
        /// Keyword gear is the player's build: unless <see cref="GameState.AutoEquipKeywords"/> is on, it is never put on
        /// automatically and never taken off for a bigger number.
        /// </summary>
        public bool TryAutoEquip(Item it)
        {
            if (it.HasKeywords && !S.AutoEquipKeywords) return false;
            int best = -1; double bestGain = 0;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!S.IsHired(h)) continue;
                var cur = S.GetEquipped(h, it.Slot);
                if (cur != null && cur.HasKeywords && !S.AutoEquipKeywords) continue; // keep the chosen keyword piece
                double gain = it.Score(h) - (cur == null ? 0 : cur.Score(h));
                if (gain > bestGain) { bestGain = gain; best = i; }
            }
            if (best < 0) return false;
            Equip((HeroClass)best, it);
            return true;
        }

        public void Equip(HeroClass h, Item it)
        {
            S.Inventory.Remove(it);
            var old = S.GetEquipped(h, it.Slot);
            S.SetEquipped(h, it.Slot, it);
            Emit(GameEventType.ItemEquipped, (int)h, (int)it.Rarity, it.Id.ToString());
            if (old != null)
            {
                // the old item may fit someone else
                if (!TryAutoEquip(old))
                {
                    if ((old.HasKeywords || (int)old.Rarity >= S.KeepMinRarity) && S.Inventory.Count < Balance.InventoryCap) S.Inventory.Add(old);
                    else Salvage(old);
                }
            }
            RefreshHeroStats(false);
        }

        public void SalvageFromInventory(Item it)
        {
            if (S.Inventory.Remove(it)) Salvage(it);
        }

        private void AutoEquipFromInventory()
        {
            var copy = new List<Item>(S.Inventory);
            foreach (var it in copy)
            {
                S.Inventory.Remove(it);
                if (!TryAutoEquip(it)) S.Inventory.Add(it);
            }
        }
    }
}
