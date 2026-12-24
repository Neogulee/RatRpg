using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    public enum GameEventType
    {
        HeroHired, LevelUp, HeroMilestone, SkillUnlocked,
        NewMaxStage, NewZone, StageCleared, BossKilled, BossFailed, PartyWiped,
        EnemyKilled, HeroAttack, HeroHealed, HeroHurt,
        ItemDropped, ItemEquipped, ItemSalvaged,
        CartAppeared, CartClicked, CartMissed, FrenzyStarted,
        Prestige, Achievement, BuildingUp, TalentUp, Ending, HeroUnlocked, HeroRevived,
        AutoLevelUnlocked, PrestigeAvailable, VillageAffordable,
        BiomeEntered, BossEnraged, BossSummoned, EnemyShielded, HeroPoisoned, NewSpecies,
        TraditionAvailable, TraditionChosen, HatUnlocked, WallCloser, AutoMigrateUnlocked, RelicFound, WorldEnd,
        BossSlamWindup, BossSlam, SkillUsed, SkillReady,
        PupAppeared, PupRescued, PupMissed,
        EnemyBurning,          // keyword burn lit (combat-only; V = burn dps, S = enemy SpawnId)
        ItemRefit,             // L3: item brought up to the current zone (A = new zone, S = item id)
        ItemRerolled,          // L3: an option rerolled (A = option index, V = new AffixType, S = item id)
        HeirloomReturned,      // L3: the heirloom is back after a migration (A = hero or -1 = bag, S = item id)
        MemberJoined,          // F1: a rat joined the burrow (A = class, V = stars, S = member id)
        PupGrown,              // F2: a rescued pup grew into a member (A = class, V = stars, S = member id; MemberJoined also fires)
        BoardRefreshed,        // F2: new rats on the camp notice board (A = count)
        BurrowFull,            // F2: a newcomer couldn't fit — became acorns (V = acorns)
        RowChanged,            // F3: a class slot moved row (A = class, V = 1 back / 0 front)
        MembersMerged,         // F3: two rats became one (A = class, V = new stars, S = member id)
        MemberAssigned,        // F1: a member took a class slot on the expedition (A = slot, V = arrival level, S = member id)
        SynergyTierUp,         // a tag synergy reached a new tier (A = KeywordTag, V = tier 1..3)
        ChestOpened,           // a boss chest opened (always by itself since 2026-12-18; V = 1, S = tag of its item's first keyword, "-1" = rat/none)
        RareAppeared,          // a golden runaway is on the field (A = zone, S = species key)
        RareCaught,            // ...and was caught (A = zone, V = gold, S = species key)
        RareEscaped,           // ...or got away (S = species key)
        EliteAppeared,         // a zone boss with a temperament stepped out (A = EliteAffix, V = 1 the first time ever, S = spawn id)
        BossMended,            // a mending boss closed some wounds (V = hp, S = spawn id)
        TrophyGained,          // a named boss left its keepsake (A = trophy 0..4, V = tier 1..5, S = boss key)
        EliteActed,            // a temperament's one-off move (A = EliteAffix: Splitting = a twin stepped out, Stubborn = it got up; S = spawn id)
    }

    public struct GameEvent
    {
        public GameEventType Type;
        public double Time;
        public int A;          // hero index / stage / rarity etc.
        public double V;       // amount
        public string S;       // id

        public override string ToString() { return Type + "(" + A + "," + V + "," + S + ")"; }
    }

    public sealed class Unit
    {
        public bool IsHero;
        public HeroClass Class;
        public string Key;
        public string SpriteKey;
        public bool IsBoss;
        public double Hp, MaxHp;
        public double Atk;
        public double Interval;
        public double Cooldown;
        public bool SecondWindUsed;
        public double WeakenTimer;   // singed by embers: deals less damage
        public EnemyTrait Trait;
        public EnemyTrait LapTrait;   // extra trick from post-ending laps
        public EnemyTrait LapEcho;    // the final lap's second trick (see BiomeDef.LapEchoTrait)
        public bool Has(EnemyTrait t) { return t != EnemyTrait.None && (Trait == t || Trait2 == t || LapTrait == t || LapEcho == t); }
        public double Shield;        // absorbs damage first
        public double ShieldTimer;
        public bool Enraged;
        public bool Summoned;        // boss already called minions
        public bool IsMinion;        // summoned: does not count toward stage kills
        public EliteAffix Affix;     // a zone boss's temperament (12-25)
        public double AffixTimer;    // caller: next call; mending: next tick
        public bool AffixUsed;       // splitting: has split; stubborn: has stood up
        public EnemyTrait Trait2;    // a second trick a temperament adds (warded = shielder)
        public bool Rare;            // a golden runaway: no attack, gone when FleeTimer runs out
        public double FleeTimer;
        public bool Named;           // biome's named boss: has a signature slam
        public double SlamTimer;
        public double SlamWindup;    // > 0 while winding up (telegraph)
        public double SlamWindupFrac { get { return SlamWindup > 0 ? 1 - SlamWindup / Balance.BossSlamWindup : 0; } }
        public double PoisonDps;     // heroes: damage per second from poison
        public double PoisonTimer;
        public int AttackCount;
        public long SpawnId;
        // keywords (L1)
        public double BurnDps, BurnTimer;  // enemies: keyword burn
        public bool Kindled;               // enemies: already hit once (Kindling burns the first hit only)
        public double TreasureCharge;      // heroes: next attack bonus from a kill
        public int StoneScales;            // heroes: stacks this stage
        public bool GuardUsed, StashUsed;  // heroes: once per stage
        public bool Alive { get { return Hp > 0; } }
        public double HpFrac { get { return MaxHp <= 0 ? 0 : Hp / MaxHp; } }
    }

    /// <summary>
    /// The whole game simulation. Deterministic for a given state + seed. No Unity dependencies.
    /// Call <see cref="Tick"/> with small dt (0.05..0.25s).
    /// </summary>
    public sealed partial class Game
    {
        public readonly GameState S;
        public readonly Rng Rng;
        public readonly List<GameEvent> Events = new List<GameEvent>();
        public bool RecordCombatEvents = true;   // turn off in simulations for speed
        public bool Offline;                      // offline fast-forward: no cart

        public readonly Unit[] Heroes = new Unit[HeroDef.Count];
        public readonly List<Unit> Enemies = new List<Unit>();

        // transient run state
        public int KillsThisStage;
        public int SpawnedThisStage;
        public double SpawnTimer;
        public double TransitionTimer;
        public double RespawnTimer;
        public double BossTimer;
        public bool BossSpawned;
        public double CartTimer;
        public double CartVisibleTimer;
        public double PupTimer;          // until a lost pup wanders by (online only)
        public double PupVisibleTimer;   // > 0 while it is on screen
        private readonly Rng _pupRng;
        public double RareTimer;         // until the next golden runaway (online only)
        private readonly Rng _rareRng;
        private readonly Rng _kwRng;     // keyword dice (follow-ups, ore) and chest keyword rolls: never shifts the fight's stream    // own stream: a pup never shifts the fight's dice
        public double FrenzyTimer;
        public double ReviveTimer;
        public double GoldPerSecEma;
        private double _goldThisSecond;
        private double _secondAcc;
        private double _achAcc;
        private double _autoAcc;
        private long _spawnCounter;
        private bool _prestigeNotified;
        /// <summary>Acorns per hour this run if you migrated now, and the best that rate has been this run.
        /// Once it falls clearly below its peak, the run has passed its most efficient point.</summary>
        /// Measured as log growth of the acorn damage multiplier, since that is what compounds run over run.
        public double AcornRate
        {
            get
            {
                if (S.RunTime <= 1) return 0;
                double k = Balance.AcornDmgBonus, a = S.Acorns;
                return Math.Log((1 + k * (a + PendingAcorns())) / (1 + k * a)) / S.RunTime * 3600;
            }
        }
        public double AcornRatePeak;
        /// <summary>The damage multiplier a stash of acorns gives (what the acorn count actually means).</summary>
        public static double AcornDamageMult(double acorns) { return 1 + Balance.AcornDmgBonus * acorns; }

        /// <summary>For a bonus of (1 + per * level): how much one more level adds, in % of what you have now.</summary>
        public static double NextLevelGainPct(double per, int level) { return per / (1 + per * level) * 100; }
        private double _lastProgressTime;
        private bool _villageNotified;
        private readonly bool[] _traditionNotified = new bool[3];

        public Game(GameState state, ulong? seed = null)
        {
            S = state;
            Rng = new Rng(seed ?? state.RngState);
            for (int i = 0; i < HeroDef.Count; i++)
                Heroes[i] = new Unit { IsHero = true, Class = (HeroClass)i, Key = HeroDef.All[i].Key };
            if (S.HeroLevels[0] <= 0) S.HeroLevels[0] = 1; // the digger is always with you
            S.EnsureFamily();
            RefreshHeroStats(true);
            CartTimer = Rng.Range(Balance.CartIntervalMin, Balance.CartIntervalMax) * 0.5;
            _pupRng = new Rng((seed ?? state.RngState) ^ 0x9E3779B97F4A7C15UL);
            _kwRng = new Rng((seed ?? state.RngState) ^ 0xC2B2AE3D27D4EB4FUL);
            PupTimer = _pupRng.Range(Balance.PupFirstDelayMin, Balance.PupFirstDelayMax); // the first pup comes soon after the first walls
            _rareRng = new Rng((seed ?? state.RngState) ^ 0x165667B19E3779F9UL); // its own stream (it shared the keyword stream's seed until 12-25)
            RareTimer = _rareRng.Range(Balance.RareFirstDelayMin, Balance.RareFirstDelayMax);
            SettleLegacyChests();
        }

        public static Game NewGame(ulong seed)
        {
            var st = new GameState { RngState = seed };
            return new Game(st, seed);
        }

        public double Time { get { return S.PlayTime; } }

        // ============================================================== formulas

        public static double EnemyHp(int stage) { return Balance.EnemyHpBase * Math.Pow(Balance.EnemyHpGrowth, stage - 1); }
        /// <summary>How many regular enemies' worth of hp a boss of this zone carries (deeper bosses are a longer fight).</summary>
        public static double BossHpMultAt(int zone)
        {
            int[] zs = Balance.BossHpZones; double[] ms = Balance.BossHpAtZone;
            int n = Math.Min(zs.Length, ms.Length);
            if (n == 0 || zone <= zs[0]) return Balance.BossHpMult;
            double prevM = Balance.BossHpMult; int prevZ = zs[0];
            for (int i = 0; i < n; i++)
            {
                if (zone <= zs[i])
                {
                    if (zs[i] <= prevZ) return ms[i];
                    double t = (zone - prevZ) / (double)(zs[i] - prevZ);
                    return prevM * Math.Pow(ms[i] / prevM, t);
                }
                prevM = ms[i]; prevZ = zs[i];
            }
            return prevM;
        }
        public static double EnemyAtk(int stage) { return Balance.EnemyAtkBase * Math.Pow(Balance.EnemyAtkGrowth, stage - 1); }
        public static double GoldPerKill(int stage) { return Balance.GoldBase * Math.Pow(Balance.GoldGrowth, stage - 1); }
        public static bool IsBossStage(int stage) { return stage % Balance.StagesPerZone == 0; }
        public static int ZoneOf(int stage) { return (stage - 1) / Balance.StagesPerZone + 1; }

        public static double LevelCost(HeroClass h, int currentLevel)
        {
            return HeroDef.Get(h).BaseCost * Math.Pow(Balance.HeroCostGrowth, currentLevel);
        }

        /// <summary>Level cost including the Thrift talent discount.</summary>
        public double CostOf(HeroClass h, int currentLevel)
        {
            return LevelCost(h, currentLevel) * Math.Pow(1 - Balance.ThriftDiscountPerLevel, S.Talents[(int)TalentType.Thrift]) * TraitCostMult(h);
        }

        /// <summary>Auto-training (auto level-up) unlocks at zone 3 or after the first migration.</summary>
        public bool AutoLevelUnlocked { get { return S.Prestiges > 0 || ZoneOf(S.BestStageEver) >= Balance.AutoLevelUnlockZone; } }

        public double LevelCostN(HeroClass h, int n)
        {
            // geometric series cost for buying n levels
            int L = S.HeroLevels[(int)h];
            double r = Balance.HeroCostGrowth;
            return CostOf(h, L) * (Math.Pow(r, n) - 1) / (r - 1);
        }

        public static double BaseHeroDmg(HeroClass h, int level)
        {
            if (level <= 0) return 0;
            var d = HeroDef.Get(h);
            return d.BaseDmg * level * Math.Pow(Balance.MilestoneDmgMult, level / Balance.MilestoneEvery);
        }

        public static double BaseHeroHp(HeroClass h, int level)
        {
            if (level <= 0) return 0;
            var d = HeroDef.Get(h);
            return d.BaseHp * (1 + Balance.HpPerLevel * (level - 1)) * Math.Pow(Balance.MilestoneHpMult, level / Balance.MilestoneEvery);
        }

        public static double BuildingCost(int level) { return Math.Round(Balance.BuildingCostBase * Math.Pow(Balance.BuildingCostGrowth, level)); }
        public static double TalentCost(TalentType t, int level)
        {
            double mult = t == TalentType.Thrift ? 2 : t == TalentType.HeadStart ? 1.5 : 1;
            return Math.Ceiling(Balance.TalentCostBase * mult * Math.Pow(Balance.TalentCostGrowth, level));
        }

        public double ForgeMult { get { return 1 + Balance.ForgePerLevel * S.Buildings[(int)BuildingType.Forge]; } }

        public double GearSum(HeroClass h, AffixType t)
        {
            double s = 0;
            for (int slot = 0; slot < 3; slot++)
            {
                var it = S.GetEquipped(h, (ItemSlot)slot);
                if (it == null) continue;
                s += it.AffixSum(t);
                if (t == AffixType.DmgPct && it.Slot == ItemSlot.Weapon) s += it.MainPct;
                if (t == AffixType.HpPct && it.Slot == ItemSlot.Armor) s += it.MainPct;
            }
            if (t == AffixType.DmgPct || t == AffixType.HpPct || t == AffixType.GoldPct) s *= ForgeMult;
            return s;
        }

        public bool HasLegendary(HeroClass h, LegendaryEffect e)
        {
            for (int slot = 0; slot < 3; slot++)
            {
                var it = S.GetEquipped(h, (ItemSlot)slot);
                if (it != null && it.Legendary == e) return true;
            }
            return false;
        }

        public bool PartyHasLegendary(LegendaryEffect e)
        {
            for (int i = 0; i < HeroDef.Count; i++) if (S.IsHired((HeroClass)i) && HasLegendary((HeroClass)i, e)) return true;
            return false;
        }

        public int AchievementCount { get { return S.Achievements.Count; } }

        /// <summary>Relic shards compound: each one multiplies damage and gold.</summary>
        public double RelicPower { get { return Math.Pow(Balance.RelicMult, S.Relics); } }

        public double GlobalDmgMult
        {
            get
            {
                return (1 + Balance.AcornDmgBonus * S.Acorns)
                     * RelicPower
                     * (1 + Balance.TalentDmgPerLevel * S.Talents[(int)TalentType.SharpTeeth])
                     * (1 + Balance.TrainingPerLevel * S.Buildings[(int)BuildingType.TrainingHall])
                     * EmberAura
                     * SlingerMark
                     * (S.HasTradition(1, 0) ? Balance.TradArmorBreakAtk : 1)
                     * (FrenzyTimer > 0 ? Balance.CartFrenzyMult : 1)
                     * SkillMultNow(0);
            }
        }

        public double GlobalHpMult
        {
            get
            {
                return (1 + Balance.TalentHpPerLevel * S.Talents[(int)TalentType.ThickFur])
                     * (S.HasTradition(2, 1) ? Balance.TradSturdyTailsHp : 1)
                     * TrophyHpMult;
            }
        }

        // ---------- burrow traditions
        public bool TraditionUnlocked(int tier) { return S.Prestiges >= Balance.TraditionUnlockPrestiges[tier]; }

        public bool CanChooseTradition(int tier) { return TraditionUnlocked(tier) && S.Traditions[tier] < 0; }

        public bool ChooseTradition(int tier, int choice)
        {
            if (!CanChooseTradition(tier) || choice < 0 || choice > 1) return false;
            S.Traditions[tier] = choice;
            Emit(GameEventType.TraditionChosen, tier, choice);
            RefreshHeroStats(false);
            return true;
        }

        public double GoldMult
        {
            get
            {
                double gear = 0;
                for (int i = 0; i < HeroDef.Count; i++) if (S.IsHired((HeroClass)i)) gear += GearSum((HeroClass)i, AffixType.GoldPct);
                return (1 + Balance.AcornGoldBonus * S.Acorns)
                     * (1 + Balance.TalentGoldPerLevel * S.Talents[(int)TalentType.GoldenWhiskers])
                     * (1 + Balance.TreasuryPerLevel * S.Buildings[(int)BuildingType.Treasury])
                     * (1 + Balance.AchievementGoldBonus * AchievementCount)
                     * (1 + Balance.BestiaryGoldBonus * S.Bestiary.Count)
                     * (S.HasTradition(0, 1) ? Balance.TradHoarders : 1)
                     * RelicPower
                     * SkillMultNow(1)
                     * (1 + gear / 100.0)
                     * TreasureGoldMult;
            }
        }

        public double Luck
        {
            get
            {
                return Balance.TalentLuckPerLevel * S.Talents[(int)TalentType.LuckyTail] + TraitLuck;
            }
        }

        public double HeroDmg(HeroClass h)
        {
            var u = Heroes[(int)h];
            double d = BaseHeroDmg(h, S.HeroLevels[(int)h]) * GlobalDmgMult * (1 + GearSum(h, AffixType.DmgPct) / 100.0) * StarMult(h);
            if (u.Alive && u.HpFrac < 0.5 && HasLegendary(h, LegendaryEffect.Berserk)) d *= 2;
            return double.IsNaN(d) ? 0 : Math.Min(d, NumberCeiling);
        }

        public double HeroMaxHp(HeroClass h)
        {
            double v = BaseHeroHp(h, S.HeroLevels[(int)h]) * GlobalHpMult * HerbAura * (1 + GearSum(h, AffixType.HpPct) / 100.0) * StarMult(h) * TraitHpMult(h) * (1 + CampCookHp);
            return double.IsNaN(v) ? 1 : Math.Min(v, NumberCeiling);
        }

        /// <summary>The slinger marks weak spots: enemies take more damage, growing with her milestones.</summary>
        public double SlingerMark
        {
            get
            {
                int L = S.HeroLevels[(int)HeroClass.Slinger];
                if (L <= 0) return 1;
                return 1 + Balance.SlingerMarkBase + Balance.SlingerMarkPerMilestone * (L / Balance.MilestoneEvery);
            }
        }

        /// <summary>The ember mage's kindling: party damage grows with his milestones.</summary>
        public double EmberAura
        {
            get
            {
                int L = S.HeroLevels[(int)HeroClass.EmberMage];
                if (L <= 0) return 1;
                return 1 + Balance.EmberAuraBase + Balance.EmberAuraPerMilestone * (L / Balance.MilestoneEvery);
            }
        }

        /// <summary>The herbalist's bitter tonic: party attack speed grows with her milestones.</summary>
        public double HerbHaste
        {
            get
            {
                int L = S.HeroLevels[(int)HeroClass.Herbalist];
                if (L <= 0) return 1;
                double per = Balance.HerbHastePerMilestone * (S.HasTradition(1, 1) ? Balance.TradAntidoteHaste : 1);
                return 1 + per * (L / Balance.MilestoneEvery);
            }
        }

        /// <summary>The herbalist's brew: party max HP grows with her milestones.</summary>
        public double HerbAura
        {
            get
            {
                int L = S.HeroLevels[(int)HeroClass.Herbalist];
                if (L <= 0) return 1;
                return 1 + Balance.HerbAuraBase + Balance.HerbAuraPerMilestone * (L / Balance.MilestoneEvery);
            }
        }

        public double HeroInterval(HeroClass h)
        {
            return HeroDef.Get(h).AttackInterval / (1 + GearSum(h, AffixType.AtkSpeedPct) / 100.0) / HerbHaste / SwarmHaste / TraitSpeed(h);
        }

        public double HeroCrit(HeroClass h)
        {
            return Math.Min(0.75, Balance.CritChanceBase + GearSum(h, AffixType.CritChance) / 100.0 + (S.HasTradition(2, 0) ? Balance.TradSharpEyesCrit : 0));
        }

        public double CritMult { get { return Balance.CritMult + (S.HasTradition(2, 0) ? 0.5 : 0); } }

        /// <summary>Rough damage-per-second of the party (used for UI, bots and analytics).</summary>
        public double PartyDps()
        {
            double s = 0;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!S.IsHired(h)) continue;
                double d = HeroDmg(h) / HeroInterval(h) * (1 + HeroCrit(h) * (CritMult - 1));
                if (h == HeroClass.EmberMage) d *= 1.8; // aoe
                if (h == HeroClass.Herbalist) d *= 0.5; // spends time healing
                s += d;
            }
            return s;
        }

        public double PartyEhp()
        {
            double s = 0;
            for (int i = 0; i < HeroDef.Count; i++) if (S.IsHired((HeroClass)i)) s += HeroMaxHp((HeroClass)i);
            return s;
        }

        public bool IsHeroUnlocked(HeroClass h)
        {
            int need = HeroDef.Get(h).UnlockZone;
            if (S.MaxZone >= need) return true;
            // after the first migration, heroes you have met before can be hired right away
            return S.Prestiges > 0 && ZoneOf(S.BestStageEver) >= need;
        }

        // ============================================================== events

        private void Emit(GameEventType t, int a = 0, double v = 0, string s = null)
        {
            Events.Add(new GameEvent { Type = t, Time = S.PlayTime, A = a, V = v, S = s });
        }

        private void EmitCombat(GameEventType t, int a = 0, double v = 0, string s = null)
        {
            if (RecordCombatEvents) Emit(t, a, v, s);
        }

        // ============================================================== hero stats

        public void RefreshHeroStats(bool fullHeal)
        {
            RefreshKeywords();
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                var u = Heroes[i];
                if (!S.IsHired(h)) { u.Hp = 0; u.MaxHp = 0; continue; }
                double frac = u.MaxHp > 0 ? u.Hp / u.MaxHp : 1;
                u.MaxHp = HeroMaxHp(h);
                u.Interval = HeroInterval(h);
                if (fullHeal) { u.Hp = u.MaxHp; u.PoisonTimer = 0; u.PoisonDps = 0; }
                else if (frac > 0) u.Hp = Math.Max(1e-9, frac * u.MaxHp);
                // dead heroes stay dead until respawn
            }
        }

    }
}
