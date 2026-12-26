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
            bool upgrade = EquipFind(it);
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
        /// Equip on the hero that benefits most (keyword gear included: each keyword counts as score, Keywords.cs), what it replaces
        /// is handed on to whoever it suits. Returns true if equipped.
        /// </summary>
        public bool TryAutoEquip(Item it)
        {
            if (_equipDepth > 0) return _equipDepth <= 40 && EquipBest(it); // (every step raises the sum of scores, so chains end long before)
            PrepareScores();
            return EquipBest(it);
        }

        /// <summary>
        /// The same for a new find, told when it makes a real difference (GearUpgraded). One find can move several pieces: one piece
        /// of news for the whole chain. Pieces going back on from the bag (a hire, a new focus tag) are no find and no news.
        /// </summary>
        private bool EquipFind(Item it)
        {
            double dps = PartyDps(), ehp = PartyEhp();
            if (!TryAutoEquip(it)) return false;
            double d = dps > 0 ? PartyDps() / dps : 1, h = ehp > 0 ? PartyEhp() / ehp : 1;
            if (Math.Max(d, h) >= Balance.GearUpgradeNotice)
                for (int i = 0; i < PartySlots; i++)
                    if (S.GetEquippedAt(i, it.Slot) == it) { EmitHero(GameEventType.GearUpgraded, i, Math.Max(d, h), it.Id + ":" + it.Stars + ":" + (d >= h ? "d" : "h")); break; }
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
                var cur = S.GetEquippedAt(i, it.Slot);
                if (cur != null && cur.Pinned) continue; // the player's own pick stays
                if (cur != null && BreaksSynergy(cur, it)) continue;
                double gain = SlotScore(i, it) - SlotScore(i, cur);
                if (gain > bestGain) { bestGain = gain; best = i; }
            }
            if (best < 0) return false;
            _equipDepth++;
            EquipSlotAuto(best, it);
            _equipDepth--;
            return true;
        }

        // what a piece is worth on each seat. Fixed for a whole chain of hand-me-downs: moving weights could swap two pieces for ever
        private readonly double[] _dmgWeight = new double[GameState.MaxPartySlots];
        private KeywordTag? _buildTag;

        private void PrepareScores()
        {
            _buildTag = ChestTag();
            // who does the hitting, at the highest level each seat ever had: today's levels start over at every migration, and going
            // by them would pass the good pieces around at every move
            double top = 0;
            for (int i = 0; i < PartySlots; i++)
            {
                var c = SlotClass(i); int L = S.BestHeroLevels[i];
                _dmgWeight[i] = L <= 0 || SlotEmpty(i) ? -1 : BaseHeroDmg(c, L) * StarMult(i) / HeroDef.Get(c).AttackInterval * (c == HeroClass.EmberMage ? 1.8 : c == HeroClass.Herbalist ? 0.5 : 1); // as PartyDps weighs them
                top = Math.Max(top, _dmgWeight[i]);
            }
            for (int i = 0; i < PartySlots; i++)
                _dmgWeight[i] = _dmgWeight[i] < 0 ? (IsHomeSlot(i) ? Balance.ScoreDmgWeight[i] : Balance.ScoreShareFloor) : Math.Max(Balance.ScoreShareFloor, _dmgWeight[i] / top);
        }

        private double SlotScore(int slot, Item it)
        {
            if (it == null) return 0;
            // judged at the furthest zone ever: at zone 1 of a new run a little crit outweighs any main stat, and by zone 40 it is the
            // other way round, so going by the zone of the moment swapped the same two pieces twice in every run
            double s = it.Score(SlotClass(slot), _dmgWeight[slot], S.PriceZone);
            return _buildTag.HasValue && TagsOn(it, _buildTag.Value) > 0 ? s * (1 + Balance.BuildTagScoreMult) : s;
        }

        /// <summary>What auto-equip thinks a seat would gain by wearing this instead of what it wears (its score, about "% stronger").</summary>
        public double SlotGain(int slot, Item it)
        {
            PrepareScores();
            return SlotScore(slot, it) - SlotScore(slot, S.GetEquippedAt(slot, it.Slot));
        }

        /// <summary>
        /// CORE-05: would putting <paramref name="it"/> over <paramref name="cur"/> lower the synergy tier of the build tag? Auto-equip
        /// never does that. Only that tag: chests keep bringing fresh pieces of it, while guarding every tag would let pieces
        /// many stars behind sit there for good.
        /// </summary>
        private bool BreaksSynergy(Item cur, Item it)
        {
            if (Balance.AutoEquipKeepsTiers == 0 || !_buildTag.HasValue) return false;
            int off = TagsOn(cur, _buildTag.Value), on = TagsOn(it, _buildTag.Value);
            if (off <= on) return false;
            int count = BuildTagCount(_buildTag.Value); // the build, not who happens to be hired yet (QA2-01)
            return KeywordDef.Tier(count - off + on) < KeywordDef.Tier(count);
        }

        /// <summary>Item.Score for a class, wherever it stands (screens; auto-equip itself goes by <see cref="SlotGain"/>).</summary>
        public double EquipScore(Item it, HeroClass h) { return it.Score(h); }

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
            PrepareScores();
            it.Pinned = old != null && SlotScore(slot, it) < SlotScore(slot, old); // what auto-equip would undo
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
            var least = LeastWorthy(it);
            S.Inventory.Remove(least);
            if (least != it && least.HasKeywords) Emit(GameEventType.BagOverflow, (int)least.Rarity, SalvageValue(least), least.Id + ":" + (int)least.Slot + ":" + least.NameSeed);
            Salvage(least);
        }

        /// <summary>
        /// The piece a full bag would melt for the next find that deserves a place more (null while there is room): what screens
        /// point at. The rule itself (<see cref="PutAway"/>) asks the same function; a find can still turn out the least worthy
        /// itself, or change the ranks by being a better piece of some tag.
        /// </summary>
        public Item NextToMelt() { return S.Inventory.Count < Balance.InventoryCap ? null : LeastWorthy(null); }

        /// <summary>The least worthy piece in the bag. Equal ranks: the newcomer first, then the one that has lain there longest.</summary>
        private Item LeastWorthy(Item newcomer)
        {
            var tag = ChestTag();
            Item least = newcomer; int rank = newcomer == null ? int.MaxValue : BagRank(newcomer, tag);
            foreach (var x in S.Inventory)
            {
                if (x == newcomer) continue;
                int r = BagRank(x, tag);
                if (r < rank) { least = x; rank = r; }
            }
            return least;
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

        /// <summary>How good a spare piece is: rarity and stars, a keyword about as much as one of either.</summary>
        private static int Worth(Item it) { return (int)it.Rarity * 2 + it.Stars * 2 + (it.HasKeywords ? 2 : 0) + (it.Keywords.Count > 1 ? 1 : 0); }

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
