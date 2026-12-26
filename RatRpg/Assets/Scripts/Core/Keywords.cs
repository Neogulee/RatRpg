using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>Build direction a keyword belongs to. The party's count of each tag unlocks synergy tiers (2/4/6).</summary>
    public enum KeywordTag { Ember = 0, Cheese = 1, Stone = 2, Swarm = 3, Hunt = 4, Treasure = 5 }

    /// <summary>
    /// Trigger-type item options ("when X, do Y"), separate from the "+%" affixes. Each has exactly one tag.
    /// Append only: the number is saved.
    /// </summary>
    public enum Keyword
    {
        None = 0,
        // Ember: burns
        EmberEveryThird = 1,   // every 3rd attack sets the target burning
        EmberOnCrit = 2,       // critical hits set the target burning
        EmberKindling = 3,     // the first hit on each enemy sets it burning
        // Cheese: healing
        CheeseOnKill = 4,      // kills toss a cheese crumb: heals the most wounded ally
        CheeseOnClear = 5,     // clearing a stage heals the whole party
        CheeseStash = 6,       // once per stage, falling low eats a stashed wedge (big self heal)
        // Stone: toughness
        StoneScales = 7,       // getting hit grows a stone scale: less damage taken, stacks, resets each stage
        StoneSpikes = 8,       // getting hit reflects part of the damage
        StoneGuard = 9,        // the first hit each stage is blocked
        // Swarm: teamwork
        SwarmFollow = 10,      // when an ally attacks, sometimes strike too
        SwarmPack = 11,        // more damage for every ally standing
        SwarmRally = 12,       // when an ally kills, this hero's next attack comes sooner
        // Hunt: big targets
        HuntBoss = 13,         // more damage to bosses
        HuntElite = 14,        // more damage to elites and minions
        HuntExecute = 15,      // more damage to enemies below 40% of their health (Balance.HuntExecuteAt)
        // Treasure: riches
        TreasureCharge = 16,   // picking up gold from a kill powers up the next attack
        TreasureGold = 17,     // kills by this hero give more gold
        TreasureOre = 18,      // kills by this hero sometimes give ore
    }

    public static class KeywordDef
    {
        public const int TagCount = 6;
        public static readonly int Count = Enum.GetValues(typeof(Keyword)).Length; // incl. None

        public static KeywordTag TagOf(Keyword k)
        {
            switch (k)
            {
                case Keyword.EmberEveryThird: case Keyword.EmberOnCrit: case Keyword.EmberKindling: return KeywordTag.Ember;
                case Keyword.CheeseOnKill: case Keyword.CheeseOnClear: case Keyword.CheeseStash: return KeywordTag.Cheese;
                case Keyword.StoneScales: case Keyword.StoneSpikes: case Keyword.StoneGuard: return KeywordTag.Stone;
                case Keyword.SwarmFollow: case Keyword.SwarmPack: case Keyword.SwarmRally: return KeywordTag.Swarm;
                case Keyword.HuntBoss: case Keyword.HuntElite: case Keyword.HuntExecute: return KeywordTag.Hunt;
                default: return KeywordTag.Treasure;
            }
        }

        /// <summary>Every real keyword (no None), in enum order.</summary>
        public static readonly Keyword[] All = BuildAll();
        private static Keyword[] BuildAll()
        {
            var l = new List<Keyword>();
            foreach (Keyword k in Enum.GetValues(typeof(Keyword))) if (k != Keyword.None) l.Add(k);
            return l.ToArray();
        }

        /// <summary>The keywords of one tag.</summary>
        public static List<Keyword> OfTag(KeywordTag t)
        {
            var l = new List<Keyword>();
            foreach (var k in All) if (TagOf(k) == t) l.Add(k);
            return l;
        }

        /// <summary>Synergy tier for a tag count: 0 below the first threshold, then 1..3 at 2/4/6.</summary>
        public static int Tier(int count)
        {
            int t = 0;
            for (int i = 0; i < Balance.SynergyThresholds.Length; i++) if (count >= Balance.SynergyThresholds[i]) t = i + 1;
            return t;
        }

        /// <summary>How many keywords an item of this rarity rolls (rare 1, epic 1-2, legendary 1 beside its power).</summary>
        public static int CountFor(Rarity r, Rng rng)
        {
            switch (r)
            {
                case Rarity.Rare: return 1;
                case Rarity.Epic: return rng.Chance(Balance.EpicSecondKeywordChance) ? 2 : 1;
                case Rarity.Legendary: return 1;
                default: return 0;
            }
        }

        /// <summary>Rough % power a keyword adds, so scores and the auto-equip setting can compare it with numbers.</summary>
        public static double ScoreOf(Keyword k, int zone)
        {
            return k == Keyword.None ? 0 : Balance.KeywordScoreBase + Balance.KeywordScorePerZone * Math.Max(0, zone - 1);
        }

        /// <summary>The keyword a rat of this tag is born with (F: a tagged member fights as if wearing it).</summary>
        public static Keyword Innate(KeywordTag t)
        {
            switch (t)
            {
                case KeywordTag.Ember: return Keyword.EmberEveryThird;
                case KeywordTag.Cheese: return Keyword.CheeseOnKill;
                case KeywordTag.Stone: return Keyword.StoneScales;
                case KeywordTag.Swarm: return Keyword.SwarmPack;
                case KeywordTag.Hunt: return Keyword.HuntBoss;
                default: return Keyword.TreasureGold;
            }
        }

        public static string LocKey(Keyword k) { return "kw_" + (int)k; }
        /// <summary>One-line "when X, Y" text of a keyword.</summary>
        public static string DescLocKey(Keyword k) { return "kwd_" + (int)k; }
        public static string TagLocKey(KeywordTag t) { return "tag_" + (int)t; }
        /// <summary>One-line build description of a tag at a tier (1..3).</summary>
        public static string TierLocKey(KeywordTag t, int tier) { return "tag_" + (int)t + "_" + tier; }

        /// <summary>
        /// The line shown for a synergy tier, with today's numbers from Balance (12-25: the lines used to carry their own
        /// numbers and five of them had drifted — "x1.5" for x1.75, "+20 %" boss time for +50 %, "-10 %" damage for -30 %).
        /// {0} = that tag's keyword-effect multiple at this tier; {1}.. = the tier's own numbers, in percent.
        /// </summary>
        public static string TierText(KeywordTag t, int tier)
        {
            tier = Math.Max(1, Math.Min(3, tier));
            string mult = Balance.SynergyTagMult[tier].ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            double a = 0, b = 0, c = 0;
            switch (t)
            {
                case KeywordTag.Cheese: a = Balance.CheeseTierHealMult * tier; b = Balance.CheeseWellFedDmg[tier]; c = Balance.CheeseWellFedAt; break;
                case KeywordTag.Stone: a = Balance.StoneWallPct; break;
                case KeywordTag.Swarm: a = Balance.SwarmHasteTier3; break;
                case KeywordTag.Hunt: a = tier >= 3 ? Balance.HuntBossTier3 : Balance.HuntTimerTier2; break;
                case KeywordTag.Treasure: a = Balance.TreasureGoldTier2; break;
            }
            return Loc.F(TierLocKey(t, tier), mult, Pct(a), Pct(b), Pct(c));
        }
        private static string Pct(double v) { return Math.Round(v * 100).ToString(System.Globalization.CultureInfo.InvariantCulture); }
    }
}
