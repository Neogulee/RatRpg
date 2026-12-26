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

        /// <summary>Where ore comes from, for the simulator's reports (this session only, not saved).</summary>
        public enum OreSource { Kills, Salvage, Migration, Camp, Orders }
        public readonly double[] OreTally = new double[5];
        private void GainOre(double ore, OreSource from)
        {
            S.Ore += ore;
            OreTally[(int)from] += ore;
        }

        /// <summary>Experiments: false = drops and chests bring no gear (the dice still roll, so the fight is the same).</summary>
        public bool LootEnabled = true;

        public void ReceiveItem(Item it)
        {
            if (!LootEnabled) return;
            if (it.Rarity == Rarity.Legendary) S.LegendariesFound++;
            // V: 0 = kept/salvaged, 1 = equipped as an upgrade, 2 = gave a hero a legendary power they lacked.
            // The UI only celebrates 2 — legendaries are common enough later that "found one" alone is noise.
            var had = it.Legendary != LegendaryEffect.None ? (int[])S.LegendaryPowers.Clone() : null;
            bool upgrade = TryAutoEquip(it);
            int heroGot = -1; // slot
            if (upgrade)
                for (int i = 0; i < PartySlots && heroGot < 0; i++)
                    if (S.GetEquippedAt(i, it.Slot) == it) heroGot = i;
            // first time ever this hero wields this power (survives migrations): a codex entry
            bool newPower = false;
            if (had != null && heroGot >= 0) newPower = (had[(int)Heroes[heroGot].Class] & (1 << (int)it.Legendary)) == 0;
            Events.Add(new GameEvent { Type = GameEventType.ItemDropped, Time = S.PlayTime, A = (int)it.Rarity, V = newPower ? 2 : upgrade ? 1 : 0, Slot = heroGot, S = (heroGot < 0 ? -1 : (int)Heroes[heroGot].Class) + ":" + (int)it.Legendary });
            if (!upgrade) PutAway(it, it.HasKeywords || (int)it.Rarity >= S.KeepMinRarity);
        }

        /// <summary>Ore this piece melts into: the same before and after a migration (GameState.PriceZone).</summary>
        public double SalvageValue(Item it) { return ItemGen.SalvageValue(it, S.PriceZone); }

        private void Salvage(Item it)
        {
            double ore = SalvageValue(it);
            GainOre(ore, OreSource.Salvage);
            EmitCombat(GameEventType.ItemSalvaged, (int)it.Rarity, ore);
        }

        /// <summary>
        /// Equip on the hero that benefits most (keyword gear included: each keyword counts as score, Keywords.cs). Returns true if equipped.
        /// </summary>
        public bool TryAutoEquip(Item it)
        {
            // one find can move several pieces (the replaced one goes to whoever it suits): the whole chain is one upgrade
            if (_equipDepth > 0) return EquipBest(it);
            double dps = PartyDps(), ehp = PartyEhp();
            _equipDepth++;
            bool worn = EquipBest(it);
            _equipDepth--;
            if (!worn) return false;
            double d = dps > 0 ? PartyDps() / dps : 1, h = ehp > 0 ? PartyEhp() / ehp : 1;
            if (Math.Max(d, h) >= Balance.GearUpgradeNotice)
                for (int i = 0; i < PartySlots; i++)
                    if (S.GetEquippedAt(i, it.Slot) == it) { EmitHero(GameEventType.GearUpgraded, i, Math.Max(d, h), it.Id + ":0:" + (d >= h ? "d" : "h")); break; }
            return true;
        }
        private int _equipDepth;

        private bool EquipBest(Item it)
        {
            int best = -1; double bestGain = 0;
            ItemGen.Rescale(it, S.GearZone); // found further back while farming: worth as much as anything else the party has
            for (int i = 0; i < PartySlots; i++)
            {
                if (!S.IsHiredAt(i)) continue;
                var h = Heroes[i].Class;
                var cur = S.GetEquippedAt(i, it.Slot);
                if (cur != null && cur.Pinned) continue; // the player's own pick stays
                if (cur != null && BreaksSynergy(cur, it)) continue;
                double gain = EquipScore(it, h) - (cur == null ? 0 : EquipScore(cur, h));
                if (gain > bestGain) { bestGain = gain; best = i; }
            }
            if (best < 0) return false;
            EquipSlotAuto(best, it);
            return true;
        }

        /// <summary>
        /// CORE-05: would putting <paramref name="it"/> over <paramref name="cur"/> leave the party with fewer synergy tiers? Gear
        /// stays for good now, so a build is worth keeping: auto-equip never does that. Tags the player did not ask for may give
        /// way to a piece of the tag they did (the focus tag).
        /// </summary>
        private bool BreaksSynergy(Item cur, Item it)
        {
            if (Balance.AutoEquipKeepsTiers == 0 || !cur.HasKeywords) return false;
            int change = 0;
            for (int t = 0; t < KeywordDef.TagCount; t++)
            {
                var tag = (KeywordTag)t;
                int off = TagsOn(cur, tag), on = TagsOn(it, tag);
                if (off == on) continue;
                int count = BuildTagCount(tag), now = KeywordDef.Tier(count), then = KeywordDef.Tier(count - off + on); // the build, not who happens to be hired yet
                if (S.FocusTag >= 0 && t != S.FocusTag && then < now && TagsOn(it, (KeywordTag)S.FocusTag) > 0) continue;
                change += then - now;
            }
            return change < 0;
        }

        /// <summary>Item.Score as auto-equip sees it: keywords of the player's focus tag count extra.</summary>
        public double EquipScore(Item it, HeroClass h)
        {
            double s = it.Score(h);
            if (S.FocusTag < 0 || it.Recruit != null) return s;
            foreach (var k in it.Keywords)
                if (k != Keyword.None && (int)KeywordDef.TagOf(k) == S.FocusTag) s += KeywordDef.ScoreOf(k, it.Zone) * Balance.FocusTagScoreBonus;
            return s;
        }

        public void Equip(HeroClass h, Item it) { EquipSlot((int)h, it); }

        /// <summary>
        /// The player puts an item on the rat in a party slot. One that scores lower than what it replaces is a choice for its
        /// keyword or power: it is pinned (<see cref="Item.Pinned"/>) and stays. An upgrade is what auto-equip would do anyway: no pin.
        /// what it replaces waits in the bag, never handed on or melted (the item it swaps with has just left the bag).
        /// </summary>
        public void EquipSlot(int slot, Item it)
        {
            var old = S.GetEquippedAt(slot, it.Slot);
            if (old == it) return;
            ItemGen.Rescale(it, S.GearZone);
            var h = Heroes[slot].Class;
            it.Pinned = old != null && EquipScore(it, h) < EquipScore(old, h);
            Wear(slot, it);
            if (old != null)
            {
                PutAway(old, true); // melted only when the new item did not come out of a full bag
            }
            RefreshHeroStats(false);
        }

        private void Wear(int slot, Item it)
        {
            S.Inventory.Remove(it);
            var old = S.GetEquippedAt(slot, it.Slot);
            if (old != null) old.Pinned = false;
            S.SetEquippedAt(slot, it.Slot, it);
            // the codex (per class) counts every way of coming to wear a power: drop, chest, by hand, handed on
            if (it.Legendary != LegendaryEffect.None) S.LegendaryPowers[(int)Heroes[slot].Class] |= 1 << (int)it.Legendary;
            EmitHero(GameEventType.ItemEquipped, slot, (int)it.Rarity, it.Id.ToString());
        }

        /// <summary>The game puts an item on; what it replaces goes to whoever it suits, else the bag / salvage.</summary>
        private void EquipSlotAuto(int slot, Item it)
        {
            var old = S.GetEquippedAt(slot, it.Slot);
            Wear(slot, it);
            if (old != null)
            {
                // the old item may fit someone else
                if (!TryAutoEquip(old)) PutAway(old, old.HasKeywords || (int)old.Rarity >= S.KeepMinRarity || old.Rerolls > 0);
            }
            RefreshHeroStats(false);
        }

        /// <summary>
        /// Something nobody wears: into the bag if it is worth keeping, else salvage. The bag stays through migrations, so it is
        /// full most of the time: then the least worthy piece of all, the new one included, is melted. A keyword piece that goes
        /// this way is told (BagOverflow, QA2-03).
        /// </summary>
        private void PutAway(Item it, bool keep)
        {
            if (!keep) { Salvage(it); return; }
            ItemGen.Rescale(it, S.GearZone);
            S.Inventory.Add(it);
            if (S.Inventory.Count <= Balance.InventoryCap) return;
            var tag = ChestTag();
            Item least = it; int rank = BagRank(it, tag);
            foreach (var x in S.Inventory)
            {
                if (x == it) continue;
                int r = BagRank(x, tag);
                if (r < rank) { least = x; rank = r; } // ties: what is there stays
            }
            S.Inventory.Remove(least);
            if (least != it && least.HasKeywords) Emit(GameEventType.BagOverflow, (int)least.Rarity, SalvageValue(least), least.Id + ":" + (int)least.Slot + ":" + least.NameSeed);
            Salvage(least);
        }

        /// <summary>
        /// A piece's right to its place in a full bag: first what the player spent ore on, then the best two of the build tag for
        /// each part, then the best piece of every other tag for each part (so another build can be collected), then worth.
        /// </summary>
        private int BagRank(Item it, KeywordTag? build)
        {
            int rank = Worth(it);
            if (it.Rerolls > 0) return rank + 3000;
            foreach (var k in it.Keywords)
            {
                if (k == Keyword.None) continue;
                var tag = KeywordDef.TagOf(k); int better = 0;
                foreach (var x in S.Inventory)
                    if (x != it && x.Slot == it.Slot && TagsOn(x, tag) > 0 && (Worth(x) > Worth(it) || (Worth(x) == Worth(it) && S.Inventory.IndexOf(x) < S.Inventory.IndexOf(it)))) better++;
                if (tag == build && better < 2) return rank + 2000;
                if (better == 0) rank = Math.Max(rank, Worth(it) + 1000);
            }
            return rank;
        }

        /// <summary>How good a spare piece is: rarity, a keyword about as much as one rarity.</summary>
        private static int Worth(Item it) { return (int)it.Rarity * 2 + (it.HasKeywords ? 2 : 0) + (it.Keywords.Count > 1 ? 1 : 0); }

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
