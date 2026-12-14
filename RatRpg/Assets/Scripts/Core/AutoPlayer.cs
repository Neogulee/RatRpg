using System;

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

        /// <summary>An attentive player: gold skill whenever it is up, Rally saved for boss attempts.</summary>
        public static void UseSkillsSmart(Game g)
        {
            g.UseSkill(1);
            if (Game.IsBossStage(g.S.Stage) && g.Enemies.Count > 0 && g.TransitionTimer <= 0) g.UseSkill(0);
        }
    }
}
