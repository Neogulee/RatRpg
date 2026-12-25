using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    public struct Affix
    {
        public AffixType Type;
        public double Value; // percent points for Pct types, fraction-percent for crit/lifesteal (e.g. 5 = 5%)

        public Affix(AffixType t, double v) { Type = t; Value = v; }
    }

    public sealed class Item
    {
        public long Id;
        public ItemSlot Slot;
        public Rarity Rarity;
        public int Zone;           // item level
        public double MainPct;     // weapon: +dmg%, armor: +hp%, charm: 0
        public List<Affix> Affixes = new List<Affix>();
        public LegendaryEffect Legendary;
        public int NameSeed;       // picks a flavor name
        public List<Keyword> Keywords = new List<Keyword>(); // trigger options with a tag (L1); empty on numeric gear
        public int Rerolls;        // L3: times an option was rerolled (raises the next cost)
        public bool Heirloom;      // L3: came across a migration (cheaper refits)
        public bool Pinned;        // put on by hand over a better-scoring one: auto-equip leaves it alone until the player changes it (or a migration)
        public Member Recruit;     // F2: a chest card that is a rat, not gear (picking it adds the rat; it is never equipped)
        public bool HasKeywords { get { return Keywords.Count > 0; } }

        public double AffixSum(AffixType t)
        {
            double s = 0;
            for (int i = 0; i < Affixes.Count; i++) if (Affixes[i].Type == t) s += Affixes[i].Value;
            return s;
        }

        /// <summary>
        /// Single comparable number used for auto-equip. Approximates the % power the item adds.
        /// </summary>
        public double Score(HeroClass forClass)
        {
            double dmgW = forClass == HeroClass.Herbalist ? 0.6 : forClass == HeroClass.Digger ? 0.8 : 1.0;
            double hpW = forClass == HeroClass.Digger ? 1.0 : 0.6;
            double s = 0;
            if (Slot == ItemSlot.Weapon) s += MainPct * dmgW;
            if (Slot == ItemSlot.Armor) s += MainPct * hpW;
            foreach (var a in Affixes)
            {
                switch (a.Type)
                {
                    case AffixType.DmgPct: s += a.Value * dmgW; break;
                    case AffixType.HpPct: s += a.Value * hpW; break;
                    case AffixType.GoldPct: s += a.Value * 0.7; break;
                    case AffixType.CritChance: s += a.Value * 2.0 * dmgW; break;
                    case AffixType.AtkSpeedPct: s += a.Value * 1.2 * dmgW; break;
                    case AffixType.LifeSteal: s += a.Value * 2.0 * hpW; break;
                }
            }
            if (Legendary != LegendaryEffect.None) s += 40 + 8 * Zone;
            foreach (var k in Keywords) s += KeywordDef.ScoreOf(k, Zone);
            if (Recruit != null) return 0; // rat cards are judged by people, not by gear score
            return s;
        }

        public Item Clone()
        {
            var c = (Item)MemberwiseClone();
            c.Affixes = new List<Affix>(Affixes);
            c.Keywords = new List<Keyword>(Keywords);
            c.Recruit = Recruit == null ? null : Recruit.Clone();
            return c;
        }
    }

    public static class ItemGen
    {
        public static Rarity RollRarity(Rng rng, double luck, bool boss)
        {
            // luck shifts weight from common toward higher tiers
            double[] w = (double[])Balance.RarityWeights.Clone();
            double l = luck + (boss ? 1.0 : 0.0);
            w[0] /= (1 + l);
            w[1] *= (1 + 0.3 * l);
            w[2] *= (1 + 0.6 * l);
            w[3] *= (1 + 1.0 * l);
            w[4] *= (1 + 1.4 * l);
            double total = 0;
            foreach (var x in w) total += x;
            double r = rng.NextDouble() * total;
            for (int i = 0; i < w.Length; i++)
            {
                if (r < w[i]) return (Rarity)i;
                r -= w[i];
            }
            return Rarity.Common;
        }

        public static Item Generate(Rng rng, long id, int zone, double luck, bool boss, Rarity? forced = null)
        {
            var it = new Item
            {
                Id = id,
                Slot = (ItemSlot)rng.Range(0, 3),
                Rarity = forced ?? RollRarity(rng, luck, boss),
                Zone = Math.Max(1, zone),
                NameSeed = rng.Range(0, 1000),
            };
            int r = (int)it.Rarity;
            double mult = Balance.RarityStatMult[r];
            double main = (Balance.ItemMainBasePct + Balance.ItemMainPerZonePct * (it.Zone - 1)) * mult;
            it.MainPct = it.Slot == ItemSlot.Charm ? 0 : Math.Round(main * rng.Range(0.85, 1.15), 1);

            int n = Balance.RarityAffixCount[r] + (it.Slot == ItemSlot.Charm ? 1 : 0);
            var used = new HashSet<AffixType>();
            for (int i = 0; i < n; i++)
            {
                AffixType t;
                int guard = 0;
                do { t = (AffixType)rng.Range(0, 6); } while (used.Contains(t) && ++guard < 20);
                used.Add(t);
                it.Affixes.Add(new Affix(t, Math.Round(AffixValue(t, it.Zone, mult) * rng.Range(0.7, 1.3), 1)));
            }
            if (it.Rarity == Rarity.Legendary)
                it.Legendary = (LegendaryEffect)rng.Range(1, 7);
            return it;
        }

        /// <summary>
        /// Gear with keywords (boss chests, L2). Same numbers as a normal drop of that rarity (at least rare), plus keywords
        /// rolled from <paramref name="kwRng"/> so the fight's dice don't move. <paramref name="tag"/> forces every keyword's tag.
        /// </summary>
        public static Item GenerateKeyworded(Rng rng, Rng kwRng, long id, int zone, double luck, Rarity? forced = null, KeywordTag? tag = null, int minKeywords = 0)
        {
            var r = forced ?? RollRarity(rng, luck, true);
            if (r < Rarity.Rare) r = Rarity.Rare;
            var it = Generate(rng, id, zone, luck, true, r);
            int n = Math.Max(KeywordDef.CountFor(it.Rarity, kwRng), minKeywords);
            for (int i = 0; i < n; i++)
            {
                var pool = tag.HasValue ? KeywordDef.OfTag(tag.Value) : new List<Keyword>(KeywordDef.All);
                pool.RemoveAll(k => it.Keywords.Contains(k));
                if (pool.Count == 0) break;
                it.Keywords.Add(pool[kwRng.Range(0, pool.Count)]);
            }
            return it;
        }

        /// <summary>Rescale an item's numbers to another zone (refit / heirloom). Keywords and legendary power are untouched.</summary>
        public static void Rescale(Item it, int zone)
        {
            zone = Math.Max(1, zone);
            if (zone == it.Zone) return;
            double mult = Balance.RarityStatMult[(int)it.Rarity];
            double oldMain = Balance.ItemMainBasePct + Balance.ItemMainPerZonePct * (it.Zone - 1);
            double newMain = Balance.ItemMainBasePct + Balance.ItemMainPerZonePct * (zone - 1);
            if (oldMain > 0) it.MainPct = Math.Round(it.MainPct * newMain / oldMain, 1);
            for (int i = 0; i < it.Affixes.Count; i++)
            {
                var a = it.Affixes[i];
                double o = AffixValue(a.Type, it.Zone, mult), n = AffixValue(a.Type, zone, mult);
                if (o > 0) it.Affixes[i] = new Affix(a.Type, Math.Round(a.Value * n / o, 1));
            }
            it.Zone = zone;
        }

        public static double AffixValue(AffixType t, int zone, double rarityMult)
        {
            switch (t)
            {
                case AffixType.DmgPct: return (8 + 3.0 * (zone - 1)) * rarityMult;
                case AffixType.HpPct: return (8 + 3.0 * (zone - 1)) * rarityMult;
                case AffixType.GoldPct: return (6 + 2.0 * (zone - 1)) * rarityMult;
                case AffixType.CritChance: return Math.Min(15, 2 + 0.6 * rarityMult + 0.05 * zone);
                case AffixType.AtkSpeedPct: return Math.Min(40, 4 + 2.5 * rarityMult + 0.1 * zone);
                case AffixType.LifeSteal: return Math.Min(20, 1 + 1.5 * rarityMult + 0.05 * zone);
            }
            return 0;
        }

        public static double SalvageValue(Item it)
        {
            return Math.Round(Balance.SalvageOre[(int)it.Rarity] * (1 + 0.15 * (it.Zone - 1)));
        }
    }
}
