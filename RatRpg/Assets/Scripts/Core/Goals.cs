using System;

namespace RatRpg.Core
{
    /// <summary>
    /// The one short-term thing worth saving gold for, shown under the zone title so there is
    /// always a visible "next" (hire the next hero, or the cheapest upcoming awakening).
    /// </summary>
    public static class Goals
    {
        public struct Goal
        {
            public HeroClass Hero;
            public int TargetLevel;   // 1 = hire
            public double Cost;
            public double Progress;    // 0..1 of the cost in hand
        }

        public static Goal Next(Game g)
        {
            // the next hero to hire comes first, in roster order
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (g.S.IsHired(h)) continue;
                double c = g.LevelCostN(h, 1);
                return new Goal { Hero = h, TargetLevel = 1, Cost = c, Progress = Frac(g.S.Gold, c) };
            }
            Goal best = default(Goal);
            best.Cost = double.MaxValue;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                int lv = g.S.HeroLevels[i];
                int target = (lv / Balance.MilestoneEvery + 1) * Balance.MilestoneEvery;
                double c = g.LevelCostN(h, target - lv);
                if (c < best.Cost) best = new Goal { Hero = h, TargetLevel = target, Cost = c, Progress = Frac(g.S.Gold, c) };
            }
            return best;
        }

        public static string Describe(Game g)
        {
            var goal = Next(g);
            if (goal.Cost >= double.MaxValue || double.IsNaN(goal.Cost)) return "";
            string money = NumberFormat.Short(Math.Min(g.S.Gold, goal.Cost)) + " / " + NumberFormat.Short(goal.Cost);
            return goal.TargetLevel <= 1
                ? Loc.F("goal_hire", Loc.HeroName(goal.Hero), money)
                : Loc.F("goal_awaken", Loc.HeroName(goal.Hero), goal.TargetLevel, money);
        }

        private static double Frac(double have, double need) { return need <= 0 ? 1 : Math.Max(0, Math.Min(1, have / need)); }
    }
}
