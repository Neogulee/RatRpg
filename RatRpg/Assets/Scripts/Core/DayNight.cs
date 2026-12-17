namespace RatRpg.Core
{
    public enum DayPhase { Dawn, Day, Dusk, Night }

    /// <summary>Day/night look, style B "repaint + lights" (chosen by the user 2026-12-18; owned by stream C).
    /// The view: far/mid bands swap to hd_far_/hd_mid_&lt;biome&gt;&lt;BandSuffix&gt;; ground, props, critters and enemies get
    /// SpriteRenderer.color = World; heroes get Hero (lighter, so the party stays readable); every sprite that has a
    /// "lit_&lt;sprite name&gt;" overlay draws it untinted on top with alpha Lit; Fireflies = scatter hd_critter_firefly0/1.</summary>
    public static class DayNight
    {
        public struct Look
        {
            public string BandSuffix; // "", "_dawn", "_dusk", "_night"
            public string World;      // hex tint for ground/props/enemies
            public string Hero;       // hex tint for heroes
            public float Lit;         // alpha of the lit_ overlays (0 = off)
            public bool Fireflies;
        }

        /// <summary>zoneInBiome: 0-based zone inside the biome. A biome walks from dawn to night as it goes on.</summary>
        public static DayPhase PhaseOf(string biome, int zoneInBiome, int zonesPerBiome)
        {
            if (biome == "sewer") return DayPhase.Day;       // underground: no sky
            if (biome == "owltower") return DayPhase.Night;  // always night up there
            float t = zonesPerBiome <= 1 ? 0.5f : zoneInBiome / (float)(zonesPerBiome - 1);
            if (t < 0.2f) return DayPhase.Dawn;
            if (t < 0.55f) return DayPhase.Day;
            if (t < 0.8f) return DayPhase.Dusk;
            return DayPhase.Night;
        }

        public static Look For(string biome, DayPhase p)
        {
            if (biome == "sewer") return new Look { BandSuffix = "", World = "ffffff", Hero = "ffffff", Lit = 0.6f };   // lamps glow in the dark
            if (biome == "owltower") return new Look { BandSuffix = "", World = "d8dcf0", Hero = "e8ecf8", Lit = 0.85f, Fireflies = true }; // its art is already night
            switch (p)
            {
                case DayPhase.Dawn: return new Look { BandSuffix = "_dawn", World = "fff0e0", Hero = "fff8f0" };
                case DayPhase.Dusk: return new Look { BandSuffix = "_dusk", World = "ffd1bd", Hero = "ffe6d6", Lit = 0.5f };
                case DayPhase.Night: return new Look { BandSuffix = "_night", World = "7585c7", Hero = "b8c2eb", Lit = 0.85f, Fireflies = true };
                default: return new Look { BandSuffix = "", World = "ffffff", Hero = "ffffff" };
            }
        }
    }
}
