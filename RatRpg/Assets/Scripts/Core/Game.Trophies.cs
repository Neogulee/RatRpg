using System;

namespace RatRpg.Core
{
    /// <summary>
    /// Boss trophies (12-25). Each biome's named boss leaves a keepsake the first time it falls, and a better one each lap
    /// after the ending (tier = lap + 1, up to MaxTier). A trophy is kept for good — migrations do not touch it — and each
    /// one answers a different danger, so the laps (whose enemies all learn one more trick) have something to aim at:
    /// before this, nothing new turned up for ten hours and more after the ending.
    /// </summary>
    public static class TrophyDef
    {
        public const int Count = 5;      // one per biome, in biome order
        public const int MaxTier = 5;    // the first trip and four laps
        public static readonly string[] Keys = { "drum", "silk", "tooth", "bell", "feather" };

        public static string LocKey(int trophy) { return "trophy_" + trophy; }
        public static string DescLocKey(int trophy) { return "trophyd_" + trophy; }
        public static string IconKey(int trophy) { return "prop_trophy_" + Keys[trophy]; }

        /// <summary>Which trophy a zone's biome keeps (0..Count-1).</summary>
        public static int OfZone(int zone) { return Array.IndexOf(BiomeDef.All, BiomeDef.ForZone(zone)); }
        /// <summary>The tier a named boss of this zone gives.</summary>
        public static int TierOfZone(int zone) { return Math.Min(MaxTier, BiomeDef.Lap(zone) + 1); }
        /// <summary>The zone whose boss gives this trophy at this tier.</summary>
        public static int ZoneOf(int trophy, int tier) { return (tier - 1) * Balance.FinalZone + (trophy + 1) * BiomeDef.ZonesPerBiome; }
        public static string Roman(int tier) { return tier <= 0 ? "" : tier == 1 ? "I" : tier == 2 ? "II" : tier == 3 ? "III" : tier == 4 ? "IV" : "V"; }
    }

    public sealed partial class Game
    {
        public int TrophyTier(int trophy) { return trophy >= 0 && trophy < TrophyDef.Count ? S.Trophies[trophy] : 0; }
        public int TrophyCount { get { int n = 0; for (int i = 0; i < TrophyDef.Count; i++) if (S.Trophies[i] > 0) n++; return n; } }

        // ---- what each one does (numbers in Balance) ----
        /// <summary>Toad Drum: the whole party's max hp.</summary>
        private double TrophyHpMult { get { return 1 + Balance.TrophyDrumHp * S.Trophies[0]; } }
        /// <summary>Queen's Silk: poison hurts this much less.</summary>
        private double TrophyPoisonMult { get { return Math.Max(0.1, 1 - Balance.TrophySilkPoison * S.Trophies[1]); } }
        /// <summary>Croc Tooth: damage to armored enemies.</summary>
        private double TrophyArmoredMult { get { return 1 + Balance.TrophyToothArmored * S.Trophies[2]; } }
        /// <summary>Captain's Bell: back-row hunters hit this much softer.</summary>
        private double TrophyBackRowMult { get { return Math.Max(0.1, 1 - Balance.TrophyBellBackRow * S.Trophies[3]); } }
        /// <summary>Owl Feather: extra seconds on every boss's clock.</summary>
        private double TrophyBossSeconds { get { return Balance.TrophyFeatherSeconds * S.Trophies[4]; } }

        /// <summary>The number shown for a trophy at a tier (percent, or seconds for the feather).</summary>
        public static double TrophyAmount(int trophy, int tier)
        {
            switch (trophy)
            {
                case 0: return Math.Round(Balance.TrophyDrumHp * tier * 100);
                case 1: return Math.Round(Math.Min(0.9, Balance.TrophySilkPoison * tier) * 100);
                case 2: return Math.Round(Balance.TrophyToothArmored * tier * 100);
                case 3: return Math.Round(Math.Min(0.9, Balance.TrophyBellBackRow * tier) * 100);
                default: return Balance.TrophyFeatherSeconds * tier;
            }
        }

        /// <summary>"Party max hp +16%" — the trophy's effect at a tier, with today's numbers.</summary>
        public static string TrophyEffectText(int trophy, int tier) { return Loc.F(TrophyDef.DescLocKey(trophy), TrophyAmount(trophy, Math.Max(1, tier))); }

        private void OnNamedBossKilledForTrophy(int zone)
        {
            int i = TrophyDef.OfZone(zone), tier = TrophyDef.TierOfZone(zone);
            if (i < 0 || tier <= S.Trophies[i]) return;
            S.Trophies[i] = tier;
            RefreshHeroStats(false);
            Emit(GameEventType.TrophyGained, i, tier, BiomeDef.ForZone(zone).Boss.Key);
        }

        /// <summary>
        /// The next trophy the party has not earned: the nearest named boss ahead of the best zone ever whose keepsake
        /// would be new or better. Zone = 0 when every trophy is at its last tier.
        /// </summary>
        public void NextTrophy(out int trophy, out int tier, out int zone)
        {
            trophy = -1; tier = 0; zone = 0;
            for (int t = 1; t <= TrophyDef.MaxTier; t++)
                for (int i = 0; i < TrophyDef.Count; i++)
                {
                    if (S.Trophies[i] >= t) continue;
                    int z = TrophyDef.ZoneOf(i, t);
                    if (z > Balance.WorldEndZone) continue;
                    if (zone == 0 || z < zone) { zone = z; trophy = i; tier = t; }
                }
        }

        /// <summary>Saves from before trophies: every named boss below the best zone ever has been beaten.</summary>
        public static void SettleTrophies(GameState s)
        {
            int bestZone = ZoneOf(s.BestStageEver);
            for (int i = 0; i < TrophyDef.Count; i++)
                for (int t = TrophyDef.MaxTier; t >= 1; t--)
                    if (bestZone > TrophyDef.ZoneOf(i, t)) { s.Trophies[i] = Math.Max(s.Trophies[i], t); break; }
        }
    }
}
