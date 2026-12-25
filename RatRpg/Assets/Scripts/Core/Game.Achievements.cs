using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // Achievement checks.
    public sealed partial class Game
    {
        // ============================================================== achievements

        // hats already announced (seeded on the first check, so a loaded save doesn't re-announce old hats).
        // Kept across calls: lap / codex hats unlock from progress made between checks, not from the achievements below.
        private bool[] _hatsKnown;

        private void MarkHatKnown(int hat)
        {
            if (_hatsKnown != null && hat >= 0 && hat < _hatsKnown.Length) _hatsKnown[hat] = true;
        }

        public void CheckAchievements()
        {
            if (_hatsKnown == null)
            {
                _hatsKnown = new bool[Hats.Keys.Length];
                for (int h = 0; h < _hatsKnown.Length; h++) _hatsKnown[h] = Hats.IsUnlocked(S, h);
            }
            int maxHeroLv = 0;
            foreach (var l in S.HeroLevels) if (l > maxHeroLv) maxHeroLv = l;
            foreach (var a in AchievementDef.All)
            {
                if (S.Achievements.Contains(a.Id)) continue;
                double v = 0;
                switch (a.Kind)
                {
                    case AchievementKind.MaxZone: v = ZoneOf(S.BestStageEver); break;
                    case AchievementKind.TotalKills: v = S.TotalKills; break;
                    case AchievementKind.Prestiges: v = S.Prestiges; break;
                    case AchievementKind.LegendariesFound: v = S.LegendariesFound; break;
                    case AchievementKind.BossKills: v = S.BossKills; break;
                    case AchievementKind.HeroLevel: v = maxHeroLv; break;
                    case AchievementKind.Lap: v = BiomeDef.Lap(ZoneOf(S.BestStageEver)); break;
                    case AchievementKind.LegendaryCodex: v = S.LegendaryCodexCount(); break;
                    case AchievementKind.Bestiary: v = S.Bestiary.Count; break;
                }
                if (v >= a.Threshold)
                {
                    S.Achievements.Add(a.Id);
                    Emit(GameEventType.Achievement, 0, 0, a.Id);
                }
            }
            for (int h = 0; h < _hatsKnown.Length; h++)
                if (!_hatsKnown[h] && Hats.IsUnlocked(S, h)) { _hatsKnown[h] = true; Emit(GameEventType.HatUnlocked, h, 0, Hats.Keys[h]); }
        }

        /// <summary>Saves the RNG position and the running clocks, so a reloaded game goes on where this one was.</summary>
        public void SyncRngToState()
        {
            S.RngState = Rng.State;
            S.CartTimer = Math.Max(0, CartTimer); S.PupTimer = Math.Max(0, PupTimer); S.RareTimer = Math.Max(0, RareTimer);
            S.FrenzyTimer = Math.Max(0, FrenzyTimer); S.GoldPerSecEma = GoldPerSecEma;
            S.TimersSaved = true;
        }
    }
}
