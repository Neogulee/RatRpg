using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    public struct Affix
    {
        public AffixType Type;
        public double Value; // at the item's zone: percent points for Pct types, fraction-percent for crit/lifesteal (e.g. 5 = 5%)
        public double Roll;  // how good a roll it was (Balance.AffixRollMin..Max x the usual value); 0 = not known yet, read off Value

        public Affix(AffixType t, double v, double roll = 0) { Type = t; Value = v; Roll = roll; }
    }

    public sealed class Item
    {
        public long Id;
        public ItemSlot Slot;
        public Rarity Rarity;
        public int Zone;           // the zone MainPct and the options' values are for. Gear in the party's hands follows GameState.GearZone
        public double MainPct;     // weapon: +dmg%, armor: +hp%, charm: 0
        public double MainRoll;    // how good a roll MainPct was (like Affix.Roll); 0 = not known yet
        public List<Affix> Affixes = new List<Affix>();
        public LegendaryEffect Legendary;
        public int NameSeed;       // picks a flavor name
        public List<Keyword> Keywords = new List<Keyword>(); // trigger options with a tag (L1); empty on numeric gear
        public int Rerolls;        // L3: times an option was rerolled (raises the next cost)
        public bool Pinned;        // put on by hand over a better-scoring one: auto-equip leaves it alone until the player changes it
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
            if (it.Slot != ItemSlot.Charm)
            {
                it.MainRoll = Math.Round(rng.Range(Balance.ItemMainRollMin, Balance.ItemMainRollMax), 3);
                it.MainPct = Math.Round(MainValue(it.Zone, mult) * it.MainRoll, 1);
            }

            int n = Balance.RarityAffixCount[r] + (it.Slot == ItemSlot.Charm ? 1 : 0);
            var used = new HashSet<AffixType>();
            for (int i = 0; i < n; i++)
            {
                AffixType t;
                int guard = 0;
                do { t = (AffixType)rng.Range(0, 6); } while (used.Contains(t) && ++guard < 20);
                used.Add(t);
                it.Affixes.Add(RollAffix(rng, t, it.Zone, mult));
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

        public static Affix RollAffix(Rng rng, AffixType t, int zone, double rarityMult)
        {
            double roll = Math.Round(rng.Range(Balance.AffixRollMin, Balance.AffixRollMax), 3);
            return new Affix(t, Math.Round(AffixValue(t, zone, rarityMult) * roll, 1), roll);
        }

        /// <summary>
        /// Write the item's numbers for another zone. They are worked out from the rolls every time, never from the old numbers,
        /// so going up and down any number of times loses nothing. Rolls not known yet are read off the numbers first.
        /// Keywords, legendary power and option kinds are untouched.
        /// </summary>
        public static void Rescale(Item it, int zone)
        {
            zone = Math.Max(1, zone);
            if (zone == it.Zone) return;
            ReadRolls(it);
            double mult = Balance.RarityStatMult[(int)it.Rarity];
            if (it.Slot != ItemSlot.Charm) it.MainPct = Math.Round(MainValue(zone, mult) * it.MainRoll, 1);
            for (int i = 0; i < it.Affixes.Count; i++)
            {
                var a = it.Affixes[i];
                it.Affixes[i] = new Affix(a.Type, Math.Round(AffixValue(a.Type, zone, mult) * a.Roll, 1), a.Roll);
            }
            it.Zone = zone;
        }

        /// <summary>Fill in the rolls of an item that only has numbers (saves up to v5).</summary>
        public static void ReadRolls(Item it)
        {
            double mult = Balance.RarityStatMult[Math.Max(0, Math.Min(Balance.RarityStatMult.Length - 1, (int)it.Rarity))]; // may be called before a save is checked
            int from = Math.Max(1, it.Zone);
            if (it.MainRoll <= 0 && it.Slot != ItemSlot.Charm) it.MainRoll = it.MainPct / MainValue(from, mult);
            for (int i = 0; i < it.Affixes.Count; i++)
            {
                var a = it.Affixes[i];
                if (a.Roll <= 0) it.Affixes[i] = new Affix(a.Type, a.Value, a.Value / AffixValue(a.Type, from, mult));
            }
        }

        public static double MainValue(int zone, double rarityMult)
        {
            return (Balance.ItemMainBasePct + Balance.ItemMainPerZonePct * (zone - 1)) * rarityMult;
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

        /// <summary>Ore a piece melts into, priced at a zone (Game.SalvageValue: the furthest zone ever).</summary>
        public static double SalvageValue(Item it, int zone)
        {
            return Math.Round(Balance.SalvageOre[(int)it.Rarity] * (1 + Balance.SalvageOrePerZone * (Math.Max(1, zone) - 1)));
        }
        public static double SalvageValue(Item it) { return SalvageValue(it, it.Zone); }
    }
}
