using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>
    /// Heuristic decision maker. Used by the in-game "auto training" feature and by the balance simulator's bots.
    /// </summary>
    public static class AutoPlayer
    {
        public static readonly double[] HeroWeights = { 1.0, 1.25, 0.8, 1.1 };

        /// <summary>Spend gold on hero levels. Returns number of levels bought.</summary>
        public static int SpendGold(Game g, double[] weights = null, int maxBuys = 2000)
        {
            weights = weights ?? HeroWeights;
            int bought = 0;
            for (int iter = 0; iter < maxBuys; iter++)
            {
                int best = -1; double bestScore = double.MaxValue;
                for (int i = 0; i < HeroDef.Count; i++)
                {
                    var h = (HeroClass)i;
                    if (weights[i] <= 0 || !g.IsHeroUnlocked(h)) continue;
                    int L = g.S.HeroLevels[i];
                    double cost = g.CostOf(h, L);
                    if (L == 0) { if (g.S.Gold >= cost) { best = i; bestScore = -1; break; } continue; }
                    double score = cost / weights[i];
                    // close to a milestone? pull it forward
                    int toMilestone = Balance.MilestoneEvery - L % Balance.MilestoneEvery;
                    if (toMilestone <= 3) score *= 0.5;
                    if (score < bestScore) { bestScore = score; best = i; }
                }
                if (best < 0) break;
                if (!g.LevelUp((HeroClass)best)) break;
                bought++;
            }
            return bought;
        }

        public static readonly double[] BuildingWeights = { 1.0, 1.2, 0.5, 1.0 };

        public static int SpendOre(Game g)
        {
            int n = 0;
            for (int iter = 0; iter < 200; iter++)
            {
                int best = -1; double bestScore = double.MaxValue;
                for (int b = 0; b < Enums.BuildingCount; b++)
                {
                    double c = Game.BuildingCost(g.S.Buildings[b]) / BuildingWeights[b];
                    if (c < bestScore) { bestScore = c; best = b; }
                }
                if (best < 0 || !g.BuyBuilding((BuildingType)best)) break;
                n++;
            }
            return n;
        }

        private static readonly TalentType[] TalentPriority =
        {
            TalentType.HeadStart, TalentType.SharpTeeth, TalentType.Thrift, TalentType.GoldenWhiskers,
            TalentType.ThickFur, TalentType.LuckyTail, TalentType.CartRegular,
        };

        /// <summary>Spend acorns on talents while keeping most of them as the passive multiplier.</summary>
        public static int SpendAcorns(Game g, double maxFraction = 0.3)
        {
            int n = 0;
            for (int iter = 0; iter < 100; iter++)
            {
                bool any = false;
                foreach (var t in TalentPriority)
                {
                    int lv = g.S.Talents[(int)t];
                    if (lv >= Enums.TalentMaxLevel[(int)t]) continue;
                    double c = Game.TalentCost(t, lv);
                    double limit = maxFraction;
                    if (c > g.S.Acorns * limit) continue;
                    if (g.BuyTalent(t)) { n++; any = true; }
                }
                if (!any) break;
            }
            return n;
        }

        /// <summary>
        /// Recommend migrating: when the pending gain is large relative to what is held,
        /// or progress has stalled and the gain is still meaningful.
        /// </summary>
        public static double PrestigeRatio = 1.0;
        public static double PrestigeStallSeconds = 300;
        public static double PrestigeRateDrop = 0.85;   // migrate once acorns/hour falls below this share of the run's peak (0 = off)
        public static double PrestigeHugeRatio = 1e9; // disabled: early migrations were found to slow progress

        public static bool ShouldPrestige(Game g, double secondsSinceProgress)
        {
            double p = g.PendingAcorns();
            if (p < 1) return false;
            double held = g.S.Acorns + 1;
            if (p >= held * PrestigeHugeRatio + 4) return true;                             // huge gain
            if (secondsSinceProgress > PrestigeStallSeconds && p >= held * PrestigeRatio) return true; // stalled
            if (secondsSinceProgress > 1800) return true;                                  // stuck for long
            // past the run's most efficient point: still creeping forward, but acorns/hour is falling
            if (PrestigeRateDrop > 0 && g.AcornRatePeak > 0 && p >= held * PrestigeRatio && g.AcornRate < g.AcornRatePeak * PrestigeRateDrop) return true;
            return false;
        }

        /// <summary>Policy: -1 = alternate A,B,A ; 0 = always A ; 1 = always B.</summary>
        public static void ChooseTraditions(Game g, int policy = -1)
        {
            if (policy == -2) return; // never choose (ablation)
            for (int t = 0; t < 3; t++)
            {
                if (!g.CanChooseTradition(t)) continue;
                int c = policy >= 0 ? policy : t % 2;
                if (policy >= 100) // ablation: 1xyz digits per tier, 0/1 = choice, 9 = skip that tier
                {
                    int digit = (policy / (int)Math.Pow(10, 2 - t)) % 10;
                    if (digit == 9) continue;
                    c = digit;
                }
                g.ChooseTradition(t, c);
            }
        }

        /// <summary>Equip anything in the inventory that is an upgrade.</summary>
        public static void TidyInventory(Game g)
        {
            var copy = g.S.Inventory.ToArray();
            foreach (var it in copy) g.TryAutoEquip(it);
        }

        // ---------------------------------------------------------------- chest drafting (L4 bots)

        public enum DraftStrategy { None, Greedy, Focus, Random }

        private static int TagHits(Item it, KeywordTag t)
        {
            int n = 0;
            if (it != null) foreach (var k in it.Keywords) if (KeywordDef.TagOf(k) == t) n++;
            return n;
        }

        /// <summary>
        /// Open every waiting chest and pick by <paramref name="s"/>. Greedy: best score, on the hero it upgrades most.
        /// Focus: the card with most keywords of <paramref name="focus"/> (null = the party's main tag), on a hero whose
        /// slot has fewer of that tag. Random: any card, any hero. Also keeps an heirloom marked and refits cheap keyword
        /// gear (Greedy/Focus). Returns the number of picks.
        /// </summary>
        public static int DraftChests(Game g, DraftStrategy s, KeywordTag? focus, Rng rng)
        {
            if (s == DraftStrategy.None) return 0;
            int picks = 0;
            while (g.OpenChest() && picks < 10)
            {
                var offer = g.ChestOffer;
                int card; HeroClass? hero;
                if (s == DraftStrategy.Random)
                {
                    card = rng.Range(0, offer.Count);
                    var hired = new List<HeroClass>();
                    for (int i = 0; i < HeroDef.Count; i++) if (g.S.IsHired((HeroClass)i)) hired.Add((HeroClass)i);
                    hero = hired.Count > 0 ? hired[rng.Range(0, hired.Count)] : (HeroClass?)null;
                }
                else if (s == DraftStrategy.Greedy) { card = g.BestCard(offer); hero = BestScoreHero(g, offer[card]); }
                else
                {
                    var tag = focus ?? g.MainTag() ?? KeywordDef.TagOf(offer[g.BestCard(offer)].Keywords[0]);
                    int rat = -1;
                    for (int i = 0; i < offer.Count; i++) if (offer[i].Recruit != null && offer[i].Recruit.Tag == tag && offer[i].Recruit.Stars >= 3) rat = i;
                    if (rat >= 0) { g.PickChest(rat); picks++; continue; }
                    card = 0;
                    while (card < offer.Count - 1 && offer[card].Recruit != null) card++;
                    for (int i = card + 1; i < offer.Count; i++)
                    {
                        if (offer[i].Recruit != null) continue;
                        int a = TagHits(offer[i], tag), b = TagHits(offer[card], tag);
                        if (a > b || (a == b && offer[i].Score(HeroClass.Digger) > offer[card].Score(HeroClass.Digger))) card = i;
                    }
                    hero = TagHits(offer[card], tag) > 0 ? FocusHero(g, offer[card], tag) : BestScoreHero(g, offer[card]);
                }
                g.PickChest(card, hero);
                picks++;
            }
            if (s == DraftStrategy.Greedy || s == DraftStrategy.Focus) KeepFavorites(g, s == DraftStrategy.Focus ? (focus ?? g.MainTag()) : null);
            return picks;
        }

        private static HeroClass? BestScoreHero(Game g, Item it)
        {
            HeroClass? best = null; double bestGain = 0;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!g.S.IsHired(h)) continue;
                var cur = g.S.GetEquipped(h, it.Slot);
                double gain = it.Score(h) - (cur == null ? 0 : cur.Score(h));
                if (gain > bestGain) { bestGain = gain; best = h; }
            }
            return best;
        }

        private static HeroClass? FocusHero(Game g, Item it, KeywordTag tag)
        {
            // where the tag count goes up, the hero who gains (or loses) least in raw score
            HeroClass? best = null; double bestGain = double.MinValue;
            int mine = TagHits(it, tag);
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!g.S.IsHired(h)) continue;
                var cur = g.S.GetEquipped(h, it.Slot);
                if (TagHits(cur, tag) >= mine) continue;
                double gain = it.Score(h) - (cur == null ? 0 : cur.Score(h));
                if (gain > bestGain) { bestGain = gain; best = h; }
            }
            return best;
        }

        // ---------------------------------------------------------------- roster (F4 bots)

        public enum RosterStrategy { None, BestStars, TagMatch, Random }

        /// <summary>
        /// Keep the expedition staffed by strategy (None = never touch). BestStars: most stars per class; TagMatch: a rat
        /// carrying the party's main tag first, then stars; Random: anyone of the class. Also hires cheap board rats,
        /// merges pairs and puts the bench to work (ore first, then cooks, then scouts).
        /// <paramref name="onSwap"/> gets (party DPS before, after) for every swap.
        /// </summary>
        public static int ManageRoster(Game g, RosterStrategy s, Rng rng, Action<double, double> onSwap = null)
        {
            if (s == RosterStrategy.None) return 0;
            var want = s == RosterStrategy.TagMatch ? BestRosterTag(g) : null;
            // hire from the notice board when it is cheap (a tag-matcher pays more for its tag)
            for (int i = g.Board.Count - 1; i >= 0; i--)
            {
                var b = g.Board[i];
                double share = want.HasValue && b.Tag == want ? Balance.BotRecruitAcornShareTag : Balance.BotRecruitAcornShare;
                if (g.CanRecruit(i) && b.Stars >= 2 && g.RecruitCost(b) <= g.S.Acorns * share) g.Recruit(i);
            }
            // merge same class + stars pairs on the bench
            for (bool merged = true; merged;)
            {
                merged = false;
                var bench = g.Bench();
                for (int i = 0; i < bench.Count && !merged; i++)
                    for (int j = i + 1; j < bench.Count && !merged; j++)
                        if (g.CanMerge(bench[i], bench[j])) merged = g.Merge(bench[i], bench[j]);
            }
            int swaps = 0;
            var tag = s == RosterStrategy.TagMatch ? want : g.MainTag();
            for (int c = 0; c < HeroDef.Count; c++)
            {
                var cls = (HeroClass)c;
                var cur = g.PartyMember(cls);
                Member pick = cur;
                foreach (var m in g.Members)
                {
                    if (m.Class != cls || m == cur) continue;
                    if (s == RosterStrategy.Random) { if (rng.Chance(0.1)) pick = m; continue; }
                    if (Better(m, pick, s == RosterStrategy.TagMatch ? tag : null)) pick = m;
                }
                if (pick == cur) continue;
                double before = g.PartyDps();
                if (g.AssignMember(pick)) { swaps++; if (onSwap != null) onSwap(before, g.PartyDps()); }
            }
            // put the bench to work
            foreach (var m in g.Bench())
            {
                if (m.Job != CampJob.None) continue;
                foreach (var j in new[] { CampJob.Ore, CampJob.Cook, CampJob.Scout })
                    if (g.AssignJob(m, j)) break;
            }
            return swaps;
        }

        /// <summary>The tag worth building: gear keywords on now + one per class that has a rat carrying it.</summary>
        private static KeywordTag? BestRosterTag(Game g)
        {
            int best = -1; double bestScore = 0;
            for (int t = 0; t < KeywordDef.TagCount; t++)
            {
                double sc = 0;
                for (int c = 0; c < HeroDef.Count; c++)
                {
                    if (!g.S.IsHired((HeroClass)c)) continue;
                    for (int sl = 0; sl < 3; sl++) { var it = g.S.GetEquipped((HeroClass)c, (ItemSlot)sl); if (it != null) foreach (var k in it.Keywords) if ((int)KeywordDef.TagOf(k) == t) sc++; }
                    foreach (var m in g.Members) if ((int)m.Class == c && m.Tag.HasValue && (int)m.Tag.Value == t) { sc += 1; break; }
                }
                if (sc > bestScore) { bestScore = sc; best = t; }
            }
            return best < 0 ? (KeywordTag?)null : (KeywordTag)best;
        }

        private static bool Better(Member a, Member b, KeywordTag? tag)
        {
            if (tag.HasValue)
            {
                // weigh it like a player: star power, plus a bonus for carrying the build's tag
                double va = MemberDef.StarMult(a.Stars) * (a.Tag == tag ? 1 + Balance.BotTagValue : 1);
                double vb = MemberDef.StarMult(b.Stars) * (b.Tag == tag ? 1 + Balance.BotTagValue : 1);
                if (Math.Abs(va - vb) > 1e-9) return va > vb;
            }
            if (a.Stars != b.Stars) return a.Stars > b.Stars;
            return a.Level > b.Level;
        }

        /// <summary>Mark the best keyword piece as heirloom and refit keyword gear that fell behind, if cheap.</summary>
        public static void KeepFavorites(Game g, KeywordTag? tag)
        {
            Item fav = null; double favVal = -1;
            foreach (var it in g.S.Equipped)
            {
                if (it == null || !it.HasKeywords) continue;
                double v = (tag.HasValue ? TagHits(it, tag.Value) * 1000 : 0) + it.Keywords.Count * 100 + (int)it.Rarity;
                if (v > favVal) { favVal = v; fav = it; }
                if (it.Zone < g.S.Zone - 2 && g.RefitCost(it) <= g.S.Ore * 0.3) g.Refit(it);
            }
            if (fav != null) g.SetHeirloom(fav);
        }

        /// <summary>An attentive player: gold skill whenever it is up, Rally saved for boss attempts.</summary>
        public static void UseSkillsSmart(Game g)
        {
            g.UseSkill(1);
            if (Game.IsBossStage(g.S.Stage) && g.Enemies.Count > 0 && g.TransitionTimer <= 0) g.UseSkill(0);
        }
    }
}
