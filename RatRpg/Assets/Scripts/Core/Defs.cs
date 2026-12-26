using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    public enum HeroClass { Digger = 0, Slinger = 1, Herbalist = 2, EmberMage = 3 }

    public sealed class HeroDef
    {
        public HeroClass Class;
        public string Key;
        public double BaseDmg;
        public double BaseHp;
        public double AttackInterval;
        public int UnlockZone;
        public double BaseCost;

        public static readonly HeroDef[] All =
        {
            new HeroDef { Class = HeroClass.Digger,    Key = "digger",    BaseDmg = 5.0, BaseHp = 70, AttackInterval = 1.2, UnlockZone = 1, BaseCost = 5 },
            new HeroDef { Class = HeroClass.Slinger,   Key = "slinger",   BaseDmg = 7.0, BaseHp = 26, AttackInterval = 0.9, UnlockZone = 2, BaseCost = 120 },
            new HeroDef { Class = HeroClass.Herbalist, Key = "herbalist", BaseDmg = 2.5, BaseHp = 32, AttackInterval = 1.5, UnlockZone = 3, BaseCost = 1500 },
            new HeroDef { Class = HeroClass.EmberMage, Key = "embermage", BaseDmg = 5.0, BaseHp = 22, AttackInterval = 2.0, UnlockZone = 5, BaseCost = 2.5e4 },
        };

        public static HeroDef Get(HeroClass c) { return All[(int)c]; }
        public static int Count { get { return All.Length; } }
    }

    /// <summary>Biome mechanics carried by individual enemy kinds.</summary>
    public enum EnemyTrait
    {
        None = 0,
        Poison = 1,   // hits leave a damage-over-time; healing cleanses it
        Armored = 2,  // halves incoming damage, except embers which melt armor
        BackRow = 3,  // ignores the digger's taunt and shoots the most wounded hero
        Shielder = 4, // periodically shields an ally
    }

    public sealed class EnemyDef
    {
        public string Key;
        public string SpriteKey;
        public double HpMult = 1;
        public double AtkMult = 1;
        public EnemyTrait Trait;
    }

    public sealed class BiomeDef
    {
        public string Key;
        public EnemyDef[] Enemies;
        public EnemyDef Boss;
        public EnemyDef Rare;   // 12-25: the biome's golden runaway (no attack, flees, pays well when caught)

        public static readonly BiomeDef[] All =
        {
            new BiomeDef { Key = "meadow",
                Enemies = new[] { E("beetle", 1.0, 0.9), E("slug", 1.3, 0.7), E("sparrow", 0.8, 1.2), E("hopper", 0.7, 1.3) },
                Boss = E("toad_chief", 1, 1), Rare = E("gold_beetle", 1, 0) },
            new BiomeDef { Key = "mushroom",
                Enemies = new[] { E("shroomling", 1.1, 0.9, EnemyTrait.Poison), E("spider", 0.9, 1.2, EnemyTrait.Poison), E("mole_bandit", 1.2, 1.0), E("puffball", 0.9, 1.0, EnemyTrait.Poison) },
                Boss = E("spider_queen", 1, 1, EnemyTrait.Poison), Rare = E("gold_shroom", 1, 0) },
            new BiomeDef { Key = "sewer",
                Enemies = new[] { E("roach", 0.8, 1.1), E("sludge", 1.4, 0.8, EnemyTrait.Armored), E("trap_golem", 1.2, 1.1, EnemyTrait.Armored), E("piranha", 0.7, 1.4) },
                Boss = E("sewer_croc", 1, 1, EnemyTrait.Armored), Rare = E("gold_fish", 1, 0) },
            new BiomeDef { Key = "catcastle",
                Enemies = new[] { E("cat_soldier", 1.1, 1.1), E("cat_archer", 0.85, 1.3, EnemyTrait.BackRow), E("furball", 1.3, 0.8), E("empty_armor", 1.3, 0.9, EnemyTrait.Armored) },
                Boss = E("cat_captain", 1, 1, EnemyTrait.BackRow), Rare = E("lucky_cat", 1, 0) },
            new BiomeDef { Key = "owltower",
                Enemies = new[] { E("bat", 0.8, 1.2, EnemyTrait.BackRow), E("snake", 1.1, 1.1, EnemyTrait.Poison), E("owl_sage", 1.2, 1.0, EnemyTrait.Shielder), E("wisp", 0.8, 1.2, EnemyTrait.BackRow) },
                Boss = E("great_owl", 1, 1, EnemyTrait.Shielder), Rare = E("gold_bat", 1, 0) },
        };

        private static EnemyDef E(string key, double hp, double atk, EnemyTrait trait = EnemyTrait.None)
        {
            return new EnemyDef { Key = key, SpriteKey = key, HpMult = hp, AtkMult = atk, Trait = trait };
        }

        /// <summary>Every enemy kind in biome order (regulars, the boss, then the golden runaway), for the bestiary.</summary>
        public static IEnumerable<EnemyDef> AllEnemies()
        {
            foreach (var b in All)
            {
                foreach (var e in b.Enemies) yield return e;
                yield return b.Boss;
                if (b.Rare != null) yield return b.Rare;
            }
        }

        /// <summary>Kinds per biome (a bestiary row).</summary>
        public static int KindsPerBiome { get { return All[0].Enemies.Length + 1 + (All[0].Rare != null ? 1 : 0); } }
        public static int EnemyKindCount { get { int n = 0; foreach (var b in All) n += b.Enemies.Length + 1 + (b.Rare != null ? 1 : 0); return n; } }

        public static bool IsKnownEnemy(string key)
        {
            foreach (var e in AllEnemies()) if (e.Key == key) return true;
            return false;
        }

        public static int ZonesPerBiome { get { return Math.Max(1, Balance.FinalZone / All.Length); } }

        /// <summary>The biome's named boss guards its last zone; other zones end with an elite.</summary>
        public static bool IsNamedBossZone(int zone) { return zone % ZonesPerBiome == 0; }

        /// <summary>0 for the first trip through the biomes (zones 1..FinalZone), then 1, 2, ... per repeat.</summary>
        public static int Lap(int zone) { return Math.Max(0, (zone - 1) / Balance.FinalZone); }

        /// <summary>Each lap after the ending teaches every enemy one more trick, on top of its biome's.</summary>
        public static EnemyTrait LapTrait(int zone)
        {
            switch (Lap(zone))
            {
                case 0: return EnemyTrait.None;
                case 1: return EnemyTrait.Armored;   // Ancient: hardened hides
                case 2: return EnemyTrait.Poison;    // Legendary: venom
                case 3: return EnemyTrait.Shielder;  // Mythic: wards
                default: return EnemyTrait.BackRow;  // World's End: they go for the weak
            }
        }

        /// <summary>
        /// The last lap (World's End) also echoes one earlier lap's trick per biome, picked to be one that biome
        /// doesn't already field, so each stretch of the final lap asks for a different hero.
        /// </summary>
        public static EnemyTrait LapEchoTrait(int zone)
        {
            if (Lap(zone) < 4) return EnemyTrait.None;
            switch (ForZone(zone).Key)
            {
                case "meadow": return EnemyTrait.Armored;    // embers
                case "mushroom": return EnemyTrait.Shielder; // focus fire
                case "sewer": return EnemyTrait.Poison;      // herbs
                case "catcastle": return EnemyTrait.Shielder;
                default: return EnemyTrait.Armored;          // owl tower already has venom and wards
            }
        }

        public static BiomeDef ForZone(int zone)
        {
            int zonesPerBiome = ZonesPerBiome;
            int idx = (zone - 1) / zonesPerBiome;
            if (idx >= All.Length) idx = (idx - All.Length) % All.Length; // endless loops biomes
            return All[idx];
        }
    }

    public enum Rarity { Common = 0, Uncommon = 1, Rare = 2, Epic = 3, Legendary = 4 }

    public enum ItemSlot { Weapon = 0, Armor = 1, Charm = 2 }

    public enum AffixType { DmgPct = 0, HpPct = 1, GoldPct = 2, CritChance = 3, AtkSpeedPct = 4, LifeSteal = 5 }

    public enum LegendaryEffect
    {
        None = 0,
        Chain = 1,      // attacks also hit one more enemy
        Thorns = 2,     // reflect 50% of damage taken
        Midas = 3,      // kills by this hero give double gold
        SecondWind = 4, // once per party life, revive at 50% hp
        Berserk = 5,    // +100% damage below 50% hp
        Fortune = 6,    // +50% item drop chance for the party
    }

    public enum BuildingType { Forge = 0, TrainingHall = 1, Granary = 2, Treasury = 3 }

    public enum TalentType { SharpTeeth = 0, GoldenWhiskers = 1, ThickFur = 2, LuckyTail = 3, HeadStart = 4, Thrift = 5, CartRegular = 6 }

    public static class Enums
    {
        public static readonly int BuildingCount = Enum.GetValues(typeof(BuildingType)).Length;
        public static readonly int TalentCount = Enum.GetValues(typeof(TalentType)).Length;
        public static readonly int[] TalentMaxLevel = { 999, 999, 999, 20, 10, 10, 10 };
    }

    public enum AchievementKind { MaxZone, TotalKills, Prestiges, LegendariesFound, BossKills, HeroLevel, Lap, LegendaryCodex, Bestiary }

    public sealed class AchievementDef
    {
        public string Id;
        public AchievementKind Kind;
        public double Threshold;

        public static readonly AchievementDef[] All = Build();

        private static AchievementDef[] Build()
        {
            var list = new System.Collections.Generic.List<AchievementDef>();
            foreach (var z in new[] { 2, 5, 10, 15, 20, 25, 30, 40, 50, 60, 75, 100, 150, 200, 300 })
                list.Add(new AchievementDef { Id = "zone_" + z, Kind = AchievementKind.MaxZone, Threshold = z });
            foreach (var k in new[] { 100, 1000, 10000, 100000, 1000000 })
                list.Add(new AchievementDef { Id = "kills_" + k, Kind = AchievementKind.TotalKills, Threshold = k });
            foreach (var p in new[] { 1, 3, 5, 10, 25 })
                list.Add(new AchievementDef { Id = "prestige_" + p, Kind = AchievementKind.Prestiges, Threshold = p });
            foreach (var l in new[] { 1, 5, 20 })
                list.Add(new AchievementDef { Id = "legend_" + l, Kind = AchievementKind.LegendariesFound, Threshold = l });
            foreach (var b in new[] { 10, 50, 200, 1000 })
                list.Add(new AchievementDef { Id = "boss_" + b, Kind = AchievementKind.BossKills, Threshold = b });
            foreach (var h in new[] { 25, 50, 100, 200, 400 })
                list.Add(new AchievementDef { Id = "herolv_" + h, Kind = AchievementKind.HeroLevel, Threshold = h });
            // post-ending and collection goals
            for (int lap = 1; lap <= 4; lap++)
                list.Add(new AchievementDef { Id = "lap_" + lap, Kind = AchievementKind.Lap, Threshold = lap });
            foreach (var c in new[] { 6, 12, 24 })
                list.Add(new AchievementDef { Id = "codex_" + c, Kind = AchievementKind.LegendaryCodex, Threshold = c });
            foreach (var n in new[] { 10, 20, BiomeDef.EnemyKindCount }) // 20 was "all of them" until 12-25 (saves hold its id)
                list.Add(new AchievementDef { Id = "bestiary_" + n, Kind = AchievementKind.Bestiary, Threshold = n });
            return list.ToArray();
        }
    }
}

namespace RatRpg.Core
{
    /// <summary>Purely cosmetic hats, unlocked by achievements (the crown by finishing the game).</summary>
    public static class Hats
    {
        public static readonly string[] Keys = { "flower", "leaf", "acorn", "beret", "helmet", "wizard", "bow", "crown", "feather", "halo", "laurel", "horns", "tiara" };
        // >= 0: that many achievements; -1: the ending; -2: World's End lap reached; -3: legendary codex complete; -10-n: lap n reached
        public static readonly int[] RequiredAchievements = { 3, 6, 10, 14, 18, 22, 26, -1, -2, -3, -11, -12, -13 };
        public const int SpriteHeadRow = 12; // hero sprite row (from the top) where a hat's brim sits: on the crown of the head, between the ears, the fringe showing under it (job headwear is off while a hat is worn; 14 sat down on the teahouse heroes' eyebrows)
        public const int SpriteHeadCol = 21; // head centre, counted from the hero sprite's left edge (incl. tools/art.py's 1px outline margin)
        public const int SpriteHeight = 49; // hero sprite height in pixels (48px heroes + 1px top margin)

        public static bool IsUnlocked(GameState s, int hat)
        {
            if (hat < 0 || hat >= Keys.Length) return false;
            int req = RequiredAchievements[hat];
            if (req <= -10) return BiomeDef.Lap(Game.ZoneOf(s.BestStageEver)) >= -req - 10;
            switch (req)
            {
                case -1: return s.EndingReached;
                case -2: return BiomeDef.Lap(Game.ZoneOf(s.BestStageEver)) >= 4;
                case -3: return s.LegendaryCodexCount() >= HeroDef.Count * GameState.LegendaryPowerKinds;
            }
            return s.Achievements.Count >= RequiredAchievements[hat];
        }

        public static int UnlockedCount(GameState s)
        {
            int n = 0;
            for (int i = 0; i < Keys.Length; i++) if (IsUnlocked(s, i)) n++;
            return n;
        }

        /// <summary>Next hat for a hero, cycling through unlocked ones and "none" (-1).</summary>
        public static int Next(GameState s, int current)
        {
            int n = Keys.Length + 1; // slots: -1 (none), 0..Keys.Length-1
            for (int k = 1; k <= n; k++)
            {
                int cand = (current + 1 + k) % n - 1;
                if (cand == -1 || IsUnlocked(s, cand)) return cand;
            }
            return -1;
        }
    }
}
