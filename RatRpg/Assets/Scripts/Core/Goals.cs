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
            public int Slot;          // party slot (F3b)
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
                return new Goal { Hero = h, Slot = i, TargetLevel = 1, Cost = c, Progress = Frac(g.S.Gold, c) };
            }
            Goal best = default(Goal);
            best.Cost = double.MaxValue;
            for (int i = 0; i < g.PartySlots; i++)
            {
                if (!g.SlotHired(i)) continue;
                var h = g.SlotClass(i);
                int lv = g.S.HeroLevels[i];
                int target = (lv / Balance.MilestoneEvery + 1) * Balance.MilestoneEvery;
                double c = g.SlotLevelCostN(i, target - lv);
                if (c < best.Cost) best = new Goal { Hero = h, Slot = i, TargetLevel = target, Cost = c, Progress = Frac(g.S.Gold, c) };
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

        // ---- visible progress (R2): what the camp, the burrow rooms and the zone flags draw ----

        /// <summary>Number of art stages a camp building has (0..CampStages-1).</summary>
        public static int CampStages { get { return Balance.CampStageLevels.Length; } }

        /// <summary>Art stage of a village building: -1 = not built yet, 0..CampStages-1 grows with its level.</summary>
        public static int BuildingStage(GameState s, BuildingType b)
        {
            int lv = s.Buildings[(int)b], stage = -1;
            for (int i = 0; i < Balance.CampStageLevels.Length; i++) if (lv >= Balance.CampStageLevels[i]) stage = i;
            return stage;
        }

        /// <summary>Zone flags: one flag per stage of the current zone, the last one is the boss.</summary>
        public struct ZoneFlags
        {
            public int Total;      // stages in a zone (last = boss)
            public int Cleared;    // flags already planted this run (from the furthest stage reached in this zone)
            public int Current;    // 0-based flag the brigade is at now
            public bool AtBoss;
            public double Fraction { get { return Total <= 0 ? 0 : (double)Cleared / Total; } }
        }

        public static ZoneFlags Flags(Game g)
        {
            int per = Balance.StagesPerZone, zone = g.S.Zone;
            int first = (zone - 1) * per + 1;
            int furthest = Math.Max(g.S.Stage, g.S.MaxStage); // past this zone's boss this run = every flag planted
            return new ZoneFlags
            {
                Total = per,
                Cleared = Math.Max(0, Math.Min(per, furthest - first)),
                Current = g.S.Stage - first,
                AtBoss = Game.IsBossStage(g.S.Stage),
            };
        }

        private static double Frac(double have, double need) { return need <= 0 ? 1 : Math.Max(0, Math.Min(1, have / need)); }
    }
}
