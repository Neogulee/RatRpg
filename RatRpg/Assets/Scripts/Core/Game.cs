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
        BossSlamWindup, BossSlam,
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
        public double Shield;        // absorbs damage first
        public double ShieldTimer;
        public bool Enraged;
        public bool Summoned;        // boss already called minions
        public bool IsMinion;        // summoned: does not count toward stage kills
        public bool Named;           // biome's named boss: has a signature slam
        public double SlamTimer;
        public double SlamWindup;    // > 0 while winding up (telegraph)
        public double SlamWindupFrac { get { return SlamWindup > 0 ? 1 - SlamWindup / Balance.BossSlamWindup : 0; } }
        public double PoisonDps;     // heroes: damage per second from poison
        public double PoisonTimer;
        public int AttackCount;
        public long SpawnId;
        public bool Alive { get { return Hp > 0; } }
        public double HpFrac { get { return MaxHp <= 0 ? 0 : Hp / MaxHp; } }
    }

    /// <summary>
    /// The whole game simulation. Deterministic for a given state + seed. No Unity dependencies.
    /// Call <see cref="Tick"/> with small dt (0.05..0.25s).
    /// </summary>
    public sealed class Game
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
        public double FrenzyTimer;
        public double ReviveTimer;
        public double GoldPerSecEma;
        private double _goldThisSecond;
        private double _secondAcc;
        private double _achAcc;
        private double _autoAcc;
        private long _spawnCounter;
        private bool _prestigeNotified;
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
            RefreshHeroStats(true);
            CartTimer = Rng.Range(Balance.CartIntervalMin, Balance.CartIntervalMax) * 0.5;
        }

        public static Game NewGame(ulong seed)
        {
            var st = new GameState { RngState = seed };
            return new Game(st, seed);
        }

        public double Time { get { return S.PlayTime; } }

        // ============================================================== formulas

        public static double EnemyHp(int stage) { return Balance.EnemyHpBase * Math.Pow(Balance.EnemyHpGrowth, stage - 1); }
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
            return LevelCost(h, currentLevel) * Math.Pow(1 - Balance.ThriftDiscountPerLevel, S.Talents[(int)TalentType.Thrift]);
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
                     * (FrenzyTimer > 0 ? Balance.CartFrenzyMult : 1);
            }
        }

        public double GlobalHpMult
        {
            get
            {
                return (1 + Balance.TalentHpPerLevel * S.Talents[(int)TalentType.ThickFur])
                     * (S.HasTradition(2, 1) ? Balance.TradSturdyTailsHp : 1);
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
                     * (1 + gear / 100.0);
            }
        }

        public double Luck
        {
            get
            {
                return Balance.TalentLuckPerLevel * S.Talents[(int)TalentType.LuckyTail];
            }
        }

        public double HeroDmg(HeroClass h)
        {
            var u = Heroes[(int)h];
            double d = BaseHeroDmg(h, S.HeroLevels[(int)h]) * GlobalDmgMult * (1 + GearSum(h, AffixType.DmgPct) / 100.0);
            if (u.Alive && u.HpFrac < 0.5 && HasLegendary(h, LegendaryEffect.Berserk)) d *= 2;
            return double.IsNaN(d) ? 0 : Math.Min(d, NumberCeiling);
        }

        public double HeroMaxHp(HeroClass h)
        {
            double v = BaseHeroHp(h, S.HeroLevels[(int)h]) * GlobalHpMult * HerbAura * (1 + GearSum(h, AffixType.HpPct) / 100.0);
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
                return 1 + Balance.HerbHastePerMilestone * (L / Balance.MilestoneEvery);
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
            return HeroDef.Get(h).AttackInterval / (1 + GearSum(h, AffixType.AtkSpeedPct) / 100.0) / HerbHaste;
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

        // ============================================================== player actions

        public bool CanLevel(HeroClass h) { return IsHeroUnlocked(h) && S.Gold >= CostOf(h, S.HeroLevels[(int)h]); }

        public bool LevelUp(HeroClass h)
        {
            if (!IsHeroUnlocked(h)) return false;
            int i = (int)h;
            double c = CostOf(h, S.HeroLevels[i]);
            if (S.Gold < c) return false;
            S.Gold -= c;
            int before = S.HeroLevels[i];
            S.HeroLevels[i]++;
            int L = S.HeroLevels[i];
            if (before == 0)
            {
                bool first = (S.HeroesEverHired & (1 << i)) == 0;
                S.HeroesEverHired |= 1 << i;
                Emit(GameEventType.HeroHired, i, first ? 1 : 0); // V=1: the first time ever
                var u = Heroes[i];
                u.MaxHp = HeroMaxHp(h); u.Hp = RespawnTimer > 0 ? 0 : u.MaxHp; u.Cooldown = 0.5; u.Interval = HeroInterval(h);
                AutoEquipFromInventory();
            }
            else EmitCombat(GameEventType.LevelUp, i, L);
            if (L % Balance.MilestoneEvery == 0) Emit(GameEventType.HeroMilestone, i, L);
            if (L == Balance.SkillUnlockLevel || L == Balance.Skill2UnlockLevel) Emit(GameEventType.SkillUnlocked, i, L);
            RefreshHeroStats(false);
            return true;
        }

        /// <summary>Buy as many levels as affordable up to max; returns count bought.</summary>
        public int LevelUpMany(HeroClass h, int max)
        {
            int n = 0;
            while (n < max && LevelUp(h)) n++;
            return n;
        }

        public bool BuyBuilding(BuildingType b)
        {
            int lv = S.Buildings[(int)b];
            double c = BuildingCost(lv);
            if (S.Ore < c) return false;
            S.Ore -= c;
            S.Buildings[(int)b]++;
            Emit(GameEventType.BuildingUp, (int)b, lv + 1);
            RefreshHeroStats(false);
            return true;
        }

        public bool CanBuyTalent(TalentType t)
        {
            int lv = S.Talents[(int)t];
            return lv < Enums.TalentMaxLevel[(int)t] && S.Acorns >= TalentCost(t, lv);
        }

        public bool BuyTalent(TalentType t)
        {
            if (!CanBuyTalent(t)) return false;
            int lv = S.Talents[(int)t];
            S.Acorns -= TalentCost(t, lv);
            S.Talents[(int)t]++;
            Emit(GameEventType.TalentUp, (int)t, lv + 1);
            RefreshHeroStats(false);
            return true;
        }

        public int TotalBuildingLevels()
        {
            int n = 0;
            foreach (var b in S.Buildings) n += b;
            return n;
        }

        public bool AutoMigrateUnlocked { get { return S.Prestiges >= Balance.AutoMigrateUnlockPrestiges; } }

        public double SecondsSinceProgress { get { return S.PlayTime - _lastProgressTime; } }

        public double PendingAcorns()
        {
            if (S.MaxZone < Balance.PrestigeMinZone) return 0;
            return Math.Floor(Math.Pow(S.RunGoldEarned / Balance.AcornGoldDivisor, Balance.AcornExponent));
        }

        /// <summary>Re-climbing well below the record: stages go by quickly.</summary>
        public bool Rushing { get { return S.Prestiges > 0 && S.Stage < S.BestStageEver * Balance.RushBelowFrac; } }
        public int KillsNeeded { get { return Rushing ? Balance.RushKillsPerStage : Balance.KillsPerStage; } }

        public bool CanPrestige() { return PendingAcorns() >= 1; }

        /// <summary>How many stages the Shortcut talent skips at a given level (scales with best progress).</summary>
        public int HeadStartStages(int level)
        {
            double frac = Math.Min(Balance.TalentHeadStartMaxFraction, Balance.TalentHeadStartFractionPerLevel * level);
            return (int)(S.BestStageEver * frac);
        }

        public int HeadStartStage()
        {
            int st = HeadStartStages(S.Talents[(int)TalentType.HeadStart]);
            // never start on a boss stage
            if (st > 0 && IsBossStage(st + 1)) st--;
            return Math.Max(1, st + 1);
        }

        public bool Prestige()
        {
            if (!CanPrestige()) return false;
            double gain = PendingAcorns();
            int prevMax = S.MaxStage;
            S.Acorns += gain;
            S.TotalAcornsEarned += gain;
            S.Prestiges++;
            // equipped and stored gear is melted into ore for the village
            double ore = 0;
            for (int i = 0; i < S.Equipped.Length; i++) if (S.Equipped[i] != null) { ore += ItemGen.SalvageValue(S.Equipped[i]); S.Equipped[i] = null; }
            foreach (var it in S.Inventory) ore += ItemGen.SalvageValue(it);
            S.Inventory.Clear();
            S.Ore += ore;
            S.Gold = 0;
            S.RunGoldEarned = 0;
            S.RunTime = 0;
            for (int i = 0; i < S.HeroLevels.Length; i++) S.HeroLevels[i] = 0;
            S.HeroLevels[0] = 1;
            S.Stage = HeadStartStage();
            S.MaxStage = S.Stage;
            // skipping ahead comes with supplies, so the party can be trained for where it lands
            if (S.Stage > 1)
            {
                double supplies = GoldPerKill(S.Stage) * GoldMult * Balance.HeadStartSupplyKills;
                AddGold(supplies);
                S.RunGoldEarned -= supplies; // not counted toward the next migration
            }
            S.Farming = false;
            S.FailStreak = 0;
            _prestigeNotified = false;
            // income average belongs to the old run; carrying it over made early carts absurdly rich
            GoldPerSecEma = 0;
            _goldThisSecond = 0;
            ResetCombat();
            RefreshHeroStats(true);
            Emit(GameEventType.Prestige, S.Prestiges, gain, prevMax.ToString());
            if (S.Prestiges == Balance.AutoMigrateUnlockPrestiges) Emit(GameEventType.AutoMigrateUnlocked);
            _lastProgressTime = S.PlayTime;
            return true;
        }

        public bool ClickCart()
        {
            if (CartVisibleTimer <= 0) return false;
            CartVisibleTimer = 0;
            double r = Rng.NextDouble();
            double bonus = 1 + 0.5 * S.Talents[(int)TalentType.CartRegular];
            if (r < 0.5)
            {
                double est = Math.Max(GoldPerSecEma, GoldPerKill(S.Stage) * 0.5) * Balance.CartGoldSeconds * bonus;
                AddGold(est);
                Emit(GameEventType.CartClicked, 0, est);
            }
            else if (r < 0.8)
            {
                FrenzyTimer = Balance.CartFrenzyTime * bonus;
                Emit(GameEventType.CartClicked, 1, FrenzyTimer);
                Emit(GameEventType.FrenzyStarted, 0, FrenzyTimer);
            }
            else
            {
                var it = ItemGen.Generate(Rng, S.NextItemId++, S.Zone, Luck + 2 + bonus, false);
                Emit(GameEventType.CartClicked, 2, (int)it.Rarity);
                ReceiveItem(it);
            }
            return true;
        }

        public bool CartVisible { get { return CartVisibleTimer > 0; } }

        public void SetPush(bool push)
        {
            S.AutoPush = push;
            if (push) { S.FarmTimer = 0; S.FailStreak = 0; }
        }

        // ============================================================== items

        public const double NumberCeiling = 1e300;

        private void AddGold(double g)
        {
            if (double.IsNaN(g) || g < 0) return;
            g = Math.Min(g, NumberCeiling);
            S.Gold = Math.Min(NumberCeiling, S.Gold + g);
            S.RunGoldEarned = Math.Min(NumberCeiling, S.RunGoldEarned + g);
            S.LifetimeGold = Math.Min(NumberCeiling, S.LifetimeGold + g);
            _goldThisSecond += g;
        }

        public void ReceiveItem(Item it)
        {
            if (it.Rarity == Rarity.Legendary) S.LegendariesFound++;
            // V: 0 = kept/salvaged, 1 = equipped as an upgrade, 2 = gave a hero a legendary power they lacked.
            // The UI only celebrates 2 — legendaries are common enough later that "found one" alone is noise.
            bool upgrade = TryAutoEquip(it);
            int heroGot = -1;
            if (upgrade)
                for (int i = 0; i < HeroDef.Count && heroGot < 0; i++)
                    if (S.GetEquipped((HeroClass)i, it.Slot) == it) heroGot = i;
            // first time ever this hero wields this power (survives migrations): a codex entry
            bool newPower = false;
            if (upgrade && it.Legendary != LegendaryEffect.None && heroGot >= 0)
            {
                int bit = 1 << (int)it.Legendary;
                newPower = (S.LegendaryPowers[heroGot] & bit) == 0;
                S.LegendaryPowers[heroGot] |= bit;
            }
            Emit(GameEventType.ItemDropped, (int)it.Rarity, newPower ? 2 : upgrade ? 1 : 0, heroGot + ":" + (int)it.Legendary);
            if (upgrade) return;
            if ((int)it.Rarity >= S.KeepMinRarity && S.Inventory.Count < Balance.InventoryCap)
            {
                S.Inventory.Add(it);
                return;
            }
            Salvage(it);
        }

        private void Salvage(Item it)
        {
            double ore = ItemGen.SalvageValue(it);
            S.Ore += ore;
            EmitCombat(GameEventType.ItemSalvaged, (int)it.Rarity, ore);
        }

        /// <summary>Equip on the hero that benefits most. Returns true if equipped.</summary>
        public bool TryAutoEquip(Item it)
        {
            int best = -1; double bestGain = 0;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!S.IsHired(h)) continue;
                var cur = S.GetEquipped(h, it.Slot);
                double gain = it.Score(h) - (cur == null ? 0 : cur.Score(h));
                if (gain > bestGain) { bestGain = gain; best = i; }
            }
            if (best < 0) return false;
            Equip((HeroClass)best, it);
            return true;
        }

        public void Equip(HeroClass h, Item it)
        {
            S.Inventory.Remove(it);
            var old = S.GetEquipped(h, it.Slot);
            S.SetEquipped(h, it.Slot, it);
            Emit(GameEventType.ItemEquipped, (int)h, (int)it.Rarity, it.Id.ToString());
            if (old != null)
            {
                // the old item may fit someone else
                if (!TryAutoEquip(old))
                {
                    if ((int)old.Rarity >= S.KeepMinRarity && S.Inventory.Count < Balance.InventoryCap) S.Inventory.Add(old);
                    else Salvage(old);
                }
            }
            RefreshHeroStats(false);
        }

        public void SalvageFromInventory(Item it)
        {
            if (S.Inventory.Remove(it)) Salvage(it);
        }

        private void AutoEquipFromInventory()
        {
            var copy = new List<Item>(S.Inventory);
            foreach (var it in copy)
            {
                S.Inventory.Remove(it);
                if (!TryAutoEquip(it)) S.Inventory.Add(it);
            }
        }

        // ============================================================== simulation

        public void ResetCombat()
        {
            Enemies.Clear();
            KillsThisStage = 0;
            SpawnedThisStage = 0;
            SpawnTimer = 0.3;
            TransitionTimer = 0;
            RespawnTimer = 0;
            BossSpawned = false;
            BossTimer = 0;
            for (int i = 0; i < HeroDef.Count; i++) { Heroes[i].SecondWindUsed = false; Heroes[i].Cooldown = 0.3 + 0.1 * i; }
        }

        /// <summary>Advance offline time using the real simulation at a coarse step.</summary>
        public void SimulateOffline(double seconds, double dt = 0.25)
        {
            double cap = (Balance.BaseOfflineCapHours + Balance.GranaryHoursPerLevel * S.Buildings[(int)BuildingType.Granary]) * 3600;
            seconds = Math.Min(seconds, cap);
            bool prevOffline = Offline, prevRec = RecordCombatEvents;
            Offline = true; RecordCombatEvents = false;
            CartVisibleTimer = 0;
            double t = 0;
            while (t < seconds)
            {
                double step = Math.Min(dt, seconds - t);
                Tick(step);
                t += step;
            }
            Offline = prevOffline; RecordCombatEvents = prevRec;
        }

        public double OfflineCapSeconds
        {
            get { return (Balance.BaseOfflineCapHours + Balance.GranaryHoursPerLevel * S.Buildings[(int)BuildingType.Granary]) * 3600; }
        }

        public void Tick(double dt)
        {
            S.PlayTime += dt;
            S.RunTime += dt;
            if (FrenzyTimer > 0) FrenzyTimer -= dt;

            TickCart(dt);
            TickBookkeeping(dt);

            // party wiped -> wait
            if (RespawnTimer > 0)
            {
                RespawnTimer -= dt;
                if (RespawnTimer <= 0)
                {
                    RespawnTimer = 0;
                    RefreshHeroStats(true);
                    for (int i = 0; i < HeroDef.Count; i++) Heroes[i].SecondWindUsed = false;
                }
                return;
            }

            if (TransitionTimer > 0)
            {
                TransitionTimer -= dt;
                // light regen while walking
                for (int i = 0; i < HeroDef.Count; i++)
                {
                    var u = Heroes[i];
                    if (u.Alive) u.Hp = Math.Min(u.MaxHp, u.Hp + u.MaxHp * 0.05 * dt);
                }
                return;
            }

            if (S.Farming && S.AutoPush)
            {
                S.FarmTimer -= dt;
                if (S.FarmTimer <= 0) S.Farming = false;
            }

            TickSpawning(dt);
            TickRevive(dt);
            TickHeroes(dt);
            TickPoison(dt);
            TickEnemies(dt);
            CheckStageState();
        }

        private void TickCart(double dt)
        {
            if (Offline) return;
            if (CartVisibleTimer > 0)
            {
                CartVisibleTimer -= dt;
                if (CartVisibleTimer <= 0) Emit(GameEventType.CartMissed);
                return;
            }
            CartTimer -= dt;
            if (CartTimer <= 0)
            {
                double freq = 1 + 0.2 * S.Talents[(int)TalentType.CartRegular];
                CartTimer = Rng.Range(Balance.CartIntervalMin, Balance.CartIntervalMax) / freq;
                CartVisibleTimer = Balance.CartVisibleTime;
                S.CartsSeen++;
                Emit(GameEventType.CartAppeared, S.CartsSeen);
            }
        }

        private void TickBookkeeping(double dt)
        {
            _secondAcc += dt;
            if (_secondAcc >= 1.0)
            {
                double gps = _goldThisSecond / _secondAcc;
                GoldPerSecEma = GoldPerSecEma <= 0 ? gps : GoldPerSecEma * 0.95 + gps * 0.05;
                _goldThisSecond = 0;
                _secondAcc = 0;
            }
            _achAcc += dt;
            if (_achAcc >= 2.0)
            {
                _achAcc = 0;
                CheckAchievements();
                if (!_prestigeNotified && CanPrestige()) { _prestigeNotified = true; Emit(GameEventType.PrestigeAvailable, S.Prestiges); }
                if (!_villageNotified && S.Ore >= BuildingCost(0) && TotalBuildingLevels() == 0) { _villageNotified = true; Emit(GameEventType.VillageAffordable); }
                for (int t = 0; t < 3; t++)
                    if (CanChooseTradition(t) && !_traditionNotified[t]) { _traditionNotified[t] = true; Emit(GameEventType.TraditionAvailable, t); }
                if (AutoMigrateUnlocked && S.AutoMigrate && AutoPlayer.ShouldPrestige(this, SecondsSinceProgress)) Prestige();
            }

            if (AutoLevelUnlocked && S.AutoLevel)
            {
                _autoAcc += dt;
                if (_autoAcc >= 1.0) { _autoAcc = 0; AutoPlayer.SpendGold(this, S.HeroAutoWeights); }
            }
        }

        private void TickSpawning(double dt)
        {
            bool boss = IsBossStage(S.Stage);
            if (boss)
            {
                if (!BossSpawned)
                {
                    SpawnEnemy(true);
                    BossSpawned = true;
                    BossTimer = Balance.BossTimeLimit;
                }
                else
                {
                    BossTimer -= dt;
                    if (BossTimer <= 0 && Enemies.Count > 0) FailBoss();
                }
                return;
            }
            if (SpawnedThisStage >= KillsNeeded) return;
            SpawnTimer -= dt;
            if (SpawnTimer <= 0 && Enemies.Count < Balance.MaxConcurrentEnemies)
            {
                SpawnEnemy(false);
                SpawnTimer = Balance.SpawnInterval;
            }
        }

        private void SpawnEnemy(bool boss)
        {
            int zone = S.Zone;
            var biome = BiomeDef.ForZone(zone);
            bool named = boss && BiomeDef.IsNamedBossZone(zone);
            var def = named ? biome.Boss
                : boss ? biome.Enemies[zone % biome.Enemies.Length]
                : biome.Enemies[Rng.Range(0, biome.Enemies.Length)];
            double hp = EnemyHp(S.Stage) * def.HpMult;
            double atk = EnemyAtk(S.Stage) * def.AtkMult;
            if (boss)
            {
                hp *= Balance.BossHpMult * (named ? Balance.ZoneBossExtraPerTenZones : 1);
                atk *= Balance.BossAtkMult * (named ? 1.2 : 1);
            }
            var u = new Unit
            {
                IsHero = false, Key = boss && !named ? "elite:" + def.Key : def.Key, SpriteKey = def.SpriteKey, IsBoss = boss, Trait = def.Trait, Hp = hp, MaxHp = hp, Atk = atk,
                Interval = Balance.EnemyAtkInterval * (boss ? 1.1 : Rng.Range(0.9, 1.1)),
                Cooldown = Balance.EnemyAtkInterval * Rng.Range(0.5, 1.0),
                SpawnId = ++_spawnCounter,
                Named = named, SlamTimer = Balance.BossSlamInterval * 0.6,
            };
            Enemies.Add(u);
            SpawnedThisStage++;
        }

        private void SpawnMinion(Unit boss)
        {
            var biome = BiomeDef.ForZone(S.Zone);
            var def = biome.Enemies[Rng.Range(0, biome.Enemies.Length)];
            double hp = EnemyHp(S.Stage) * def.HpMult * 1.5;
            var u = new Unit
            {
                IsHero = false, Key = def.Key, SpriteKey = def.SpriteKey, Trait = def.Trait, IsMinion = true,
                Hp = hp, MaxHp = hp, Atk = EnemyAtk(S.Stage) * def.AtkMult,
                Interval = Balance.EnemyAtkInterval, Cooldown = Balance.EnemyAtkInterval * 0.8, SpawnId = ++_spawnCounter,
            };
            Enemies.Add(u);
        }

        private Unit FrontEnemy()
        {
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].Alive) return Enemies[i];
            return null;
        }

        private Unit WeakestEnemy()
        {
            Unit best = null;
            for (int i = 0; i < Enemies.Count; i++)
                if (Enemies[i].Alive && (best == null || Enemies[i].Hp < best.Hp)) best = Enemies[i];
            return best;
        }

        private Unit LowestHero()
        {
            Unit best = null;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var u = Heroes[i];
                if (!S.IsHired(u.Class) || !u.Alive) continue;
                if (best == null || u.HpFrac < best.HpFrac) best = u;
            }
            return best;
        }

        /// <summary>Herbalist's Mending Root: periodically revives a fallen ally.</summary>
        private void TickRevive(double dt)
        {
            var herb = Heroes[(int)HeroClass.Herbalist];
            if (!S.IsHired(HeroClass.Herbalist) || !herb.Alive) return;
            if (ReviveTimer > 0) { ReviveTimer -= dt; return; }
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var u = Heroes[i];
                if (!S.IsHired(u.Class) || u.Alive) continue;
                u.Hp = u.MaxHp * 0.5;
                u.Cooldown = 0.5;
                int L = S.HeroLevels[(int)HeroClass.Herbalist];
                ReviveTimer = Math.Max(Balance.ReviveCooldownMin, Balance.ReviveCooldown - Balance.ReviveCooldownPerMilestone * (L / Balance.MilestoneEvery));
                Emit(GameEventType.HeroRevived, i);
                return;
            }
        }

        private void TickHeroes(double dt)
        {
            if (FrontEnemy() == null) return;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var u = Heroes[i];
                if (!S.IsHired(u.Class) || !u.Alive) continue;
                u.Cooldown -= dt;
                if (u.Cooldown > 0) continue;
                u.Cooldown += u.Interval;
                if (u.Cooldown < 0) u.Cooldown = 0;
                u.AttackCount++;
                HeroAct(u);
                if (FrontEnemy() == null) break;
            }
        }

        private void HeroAct(Unit u)
        {
            var h = u.Class;
            int L = S.HeroLevels[(int)h];
            bool skill1 = L >= Balance.SkillUnlockLevel, skill2 = L >= Balance.Skill2UnlockLevel;
            double dmg = HeroDmg(h);
            if (Rng.Chance(HeroCrit(h))) dmg *= CritMult;

            switch (h)
            {
                case HeroClass.Digger:
                    // Tunnel Strike: every 4th swing deals triple damage (skill 2: also stuns -> delays enemy)
                    if (skill1 && u.AttackCount % 4 == 0)
                    {
                        dmg *= 3;
                        var t = FrontEnemy();
                        if (skill2 && t != null) t.Cooldown += 0.8;
                    }
                    HitEnemy(u, FrontEnemy(), dmg);
                    break;
                case HeroClass.Slinger:
                    HitEnemy(u, WeakestEnemy(), dmg);
                    // Double Shot
                    if (skill1 && Rng.Chance(skill2 ? 0.45 : 0.25)) HitEnemy(u, WeakestEnemy(), dmg * 0.8);
                    break;
                case HeroClass.Herbalist:
                {
                    var low = LowestHero();
                    double threshold = Balance.HealThreshold;
                    var poisoned = PoisonedHero();
                    if (poisoned != null && (low == null || low.HpFrac >= threshold)) low = poisoned;
                    if (low != null && (low.HpFrac < threshold || low.PoisonTimer > 0))
                    {
                        double heal = low.MaxHp * Math.Min(0.5, Balance.HealPctOfMaxHp + (skill1 ? 0.06 : 0) + (skill2 ? 0.06 : 0) + 0.02 * (L / Balance.MilestoneEvery));
                        low.Hp = Math.Min(low.MaxHp, low.Hp + heal);
                        low.PoisonTimer = 0; low.PoisonDps = 0; // herbs cleanse poison
                        EmitCombat(GameEventType.HeroHealed, (int)low.Class, heal);
                        // Skill 2: Spore Burst — small heal to everyone
                        if (skill2)
                            for (int i = 0; i < HeroDef.Count; i++)
                            {
                                var o = Heroes[i];
                                if (S.IsHired(o.Class) && o.Alive) o.Hp = Math.Min(o.MaxHp, o.Hp + o.MaxHp * 0.04);
                            }
                    }
                    else HitEnemy(u, FrontEnemy(), dmg);
                    break;
                }
                case HeroClass.EmberMage:
                {
                    double aoe = dmg * (skill1 ? 1.3 : 1.0);
                    // Ember Burst hits every enemy; skill 2 adds extra damage to bosses.
                    // (killing does not remove from Enemies until CheckStageState, so index iteration is safe)
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var e = Enemies[ei];
                        if (!e.Alive) continue;
                        e.WeakenTimer = Balance.SingeDuration;
                        HitEnemy(u, e, e.IsBoss && skill2 ? aoe * 1.5 : aoe, false);
                    }
                    break;
                }
            }
        }

        private void HitEnemy(Unit attacker, Unit target, double dmg, bool allowChain = true)
        {
            if (target == null || !target.Alive) return;
            if (target.Trait == EnemyTrait.Armored && attacker.Class != HeroClass.EmberMage && !S.HasTradition(1, 0)) dmg *= 1 - Balance.ArmorReduction;
            if (target.IsBoss && S.HasTradition(0, 0)) dmg *= Balance.TradBossHunter;
            if (target.Shield > 0)
            {
                double absorbed = Math.Min(target.Shield, dmg);
                target.Shield -= absorbed;
                dmg -= absorbed;
            }
            target.Hp -= dmg;
            EmitCombat(GameEventType.HeroAttack, (int)attacker.Class, dmg, target.SpawnId.ToString());
            var h = attacker.Class;
            double ls = GearSum(h, AffixType.LifeSteal);
            if (ls > 0 && attacker.Alive) attacker.Hp = Math.Min(attacker.MaxHp, attacker.Hp + attacker.MaxHp * ls / 100.0 * 0.3);
            if (!target.Alive) OnEnemyKilled(target, attacker);
            else if (target.IsBoss && !target.Summoned && BiomeDef.IsNamedBossZone(S.Zone) && target.HpFrac < Balance.SummonAtHpFraction)
            {
                target.Summoned = true;
                SpawnMinion(target);
                SpawnMinion(target);
                Emit(GameEventType.BossSummoned, 0, 0, target.Key);
            }
            if (allowChain && HasLegendary(h, LegendaryEffect.Chain))
            {
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e != target && e.Alive) { HitEnemy(attacker, e, dmg * 0.6, false); break; }
                }
            }
        }

        private void OnEnemyKilled(Unit e, Unit killer)
        {
            if (!e.IsMinion) KillsThisStage++;
            string species = e.Key.StartsWith("elite:") ? e.Key.Substring(6) : e.Key;
            double seen;
            S.Bestiary.TryGetValue(species, out seen);
            S.Bestiary[species] = seen + 1;
            if (seen == 0) Emit(GameEventType.NewSpecies, 0, 0, species);
            S.TotalKills++;
            double g = GoldPerKill(S.Stage) * (e.IsBoss ? Balance.BossGoldMult : 1) * GoldMult;
            if (killer != null && HasLegendary(killer.Class, LegendaryEffect.Midas)) g *= 2;
            AddGold(g);
            EmitCombat(GameEventType.EnemyKilled, e.IsBoss ? 1 : 0, g, e.Key);
            if (Rng.Chance(Balance.OreChancePerKill * (1 + 0.1 * S.HeroLevels[0] / 25.0))) S.Ore += Math.Max(1, Math.Floor(S.Zone / 3.0));

            double drop = e.IsBoss ? Balance.BossItemDropChance : Balance.ItemDropChance;
            if (PartyHasLegendary(LegendaryEffect.Fortune)) drop *= 1.5;
            drop *= 1 + Luck;
            if (Rng.Chance(drop))
                ReceiveItem(ItemGen.Generate(Rng, S.NextItemId++, S.Zone, Luck, e.IsBoss));

            if (e.IsBoss)
            {
                S.BossKills++;
                Emit(GameEventType.BossKilled, S.Stage, S.Stage >= S.BestStageEver ? 1 : 0, e.Key); // V=1: a boss never beaten before

                if (!S.EndingReached && S.Zone >= Balance.FinalZone)
                {
                    S.EndingReached = true;
                    S.EndingPlayTime = S.PlayTime;
                    Emit(GameEventType.Ending);
                    Emit(GameEventType.HatUnlocked, Hats.Keys.Length - 1, 0, "crown");
                }
            }
        }

        private void TickEnemies(double dt)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (!e.Alive) continue;
                if (e.WeakenTimer > 0) e.WeakenTimer -= dt;
                if (e.Trait == EnemyTrait.Shielder)
                {
                    e.ShieldTimer -= dt;
                    if (e.ShieldTimer <= 0)
                    {
                        e.ShieldTimer = Balance.ShieldInterval;
                        Unit ally = e;
                        for (int k = 0; k < Enemies.Count; k++)
                            if (Enemies[k].Alive && Enemies[k].HpFrac < ally.HpFrac) ally = Enemies[k];
                        ally.Shield = Math.Max(ally.Shield, e.MaxHp * Balance.ShieldFraction);
                        EmitCombat(GameEventType.EnemyShielded, 0, ally.Shield, ally.SpawnId.ToString());
                    }
                }
                if (e.IsBoss && !e.Enraged && BossTimer < Balance.BossTimeLimit * Balance.EnrageAtFraction)
                {
                    e.Enraged = true;
                    Emit(GameEventType.BossEnraged, 0, 0, e.Key);
                }
                if (e.Named)
                {
                    if (e.SlamWindup > 0)
                    {
                        e.SlamWindup -= dt;
                        if (e.SlamWindup <= 0) { e.SlamWindup = 0; BossSlam(e); }
                        continue; // busy winding up
                    }
                    e.SlamTimer -= dt;
                    if (e.SlamTimer <= 0)
                    {
                        e.SlamTimer = Balance.BossSlamInterval;
                        e.SlamWindup = Balance.BossSlamWindup;
                        EmitCombat(GameEventType.BossSlamWindup, 0, 0, e.SpawnId.ToString());
                        continue;
                    }
                }
                e.Cooldown -= dt;
                if (e.Cooldown > 0) continue;
                e.Cooldown += e.Interval;
                var target = e.Trait == EnemyTrait.BackRow ? MostWoundedHero() : EnemyTarget();
                if (target == null) return;
                double dmg = e.Atk * (e.WeakenTimer > 0 ? 1 - Balance.SingeReduction : 1) * (e.Enraged ? Balance.EnrageAtkMult : 1);
                if (e.Trait == EnemyTrait.BackRow && S.HasTradition(1, 1)) dmg *= Balance.TradAntidoteBackRow;
                target.Hp -= dmg;
                EmitCombat(GameEventType.HeroHurt, (int)target.Class, dmg);
                if (e.Trait == EnemyTrait.Poison && target.Alive && !S.HasTradition(1, 1))
                {
                    target.PoisonDps = Math.Max(target.PoisonDps, dmg * Balance.PoisonFraction / Balance.PoisonDuration);
                    target.PoisonTimer = Balance.PoisonDuration;
                    EmitCombat(GameEventType.HeroPoisoned, (int)target.Class);
                }
                if (HasLegendary(target.Class, LegendaryEffect.Thorns))
                {
                    e.Hp -= dmg * 0.5 * Math.Max(1, HeroDmg(target.Class) / Math.Max(1, e.Atk) * 0.1);
                    if (!e.Alive) OnEnemyKilled(e, target);
                }
                if (!target.Alive)
                {
                    if (!target.SecondWindUsed && HasLegendary(target.Class, LegendaryEffect.SecondWind))
                    {
                        target.SecondWindUsed = true;
                        target.Hp = target.MaxHp * 0.5;
                    }
                    else target.Hp = 0;
                }
            }
            // party wipe?
            bool anyAlive = false;
            for (int i = 0; i < HeroDef.Count; i++) if (S.IsHired(Heroes[i].Class) && Heroes[i].Alive) { anyAlive = true; break; }
            if (!anyAlive) PartyWipe();
        }

        private void BossSlam(Unit e)
        {
            double dmg = e.Atk * Balance.BossSlamMult * (e.WeakenTimer > 0 ? 1 - Balance.SingeReduction : 1) * (e.Enraged ? Balance.EnrageAtkMult : 1);
            EmitCombat(GameEventType.BossSlam, 0, dmg, e.SpawnId.ToString());
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = Heroes[i];
                if (!S.IsHired(h.Class) || !h.Alive) continue;
                h.Hp -= dmg;
                EmitCombat(GameEventType.HeroHurt, (int)h.Class, dmg);
                if (h.Alive) continue;
                if (!h.SecondWindUsed && HasLegendary(h.Class, LegendaryEffect.SecondWind)) { h.SecondWindUsed = true; h.Hp = h.MaxHp * 0.5; }
                else h.Hp = 0;
            }
        }

        private Unit PoisonedHero()
        {
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var u = Heroes[i];
                if (S.IsHired(u.Class) && u.Alive && u.PoisonTimer > 0) return u;
            }
            return null;
        }

        private Unit MostWoundedHero()
        {
            Unit best = null;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var u = Heroes[i];
                if (!S.IsHired(u.Class) || !u.Alive) continue;
                if (best == null || u.HpFrac < best.HpFrac) best = u;
            }
            return best;
        }

        /// <summary>Poison ticks; a hero killed by poison can still use Second Wind.</summary>
        private void TickPoison(double dt)
        {
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var u = Heroes[i];
                if (u.PoisonTimer <= 0) continue;
                u.PoisonTimer -= dt;
                if (!u.Alive) { u.PoisonTimer = 0; continue; }
                u.Hp -= u.PoisonDps * dt;
                if (u.PoisonTimer <= 0) u.PoisonDps = 0;
                if (!u.Alive)
                {
                    if (!u.SecondWindUsed && HasLegendary(u.Class, LegendaryEffect.SecondWind)) { u.SecondWindUsed = true; u.Hp = u.MaxHp * 0.5; }
                    else u.Hp = 0;
                    u.PoisonTimer = 0; u.PoisonDps = 0;
                }
            }
        }

        private Unit EnemyTarget()
        {
            // the digger taunts; otherwise random living hero weighted toward the front
            var d = Heroes[0];
            if (S.IsHired(HeroClass.Digger) && d.Alive) return d;
            Unit pick = null;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var u = Heroes[i];
                if (S.IsHired(u.Class) && u.Alive) { pick = u; break; }
            }
            return pick;
        }

        private void CheckStageState()
        {
            // clean dead enemies
            for (int i = Enemies.Count - 1; i >= 0; i--) if (!Enemies[i].Alive) Enemies.RemoveAt(i);
            bool boss = IsBossStage(S.Stage);
            bool cleared = boss ? (BossSpawned && Enemies.Count == 0) : (KillsThisStage >= KillsNeeded && Enemies.Count == 0);
            if (!cleared) return;

            EmitCombat(GameEventType.StageCleared, S.Stage);
            // farming repeats the current stage until the retry timer runs out
            // with "advance" switched off the party keeps repeating the current stage
            int next = (boss || (!S.Farming && S.AutoPush)) ? S.Stage + 1 : S.Stage;
            if (boss) S.Farming = false;
            GoToStage(next);
        }

        public static int WorldEndStage { get { return Balance.WorldEndZone * Balance.StagesPerZone; } }

        private void GoToStage(int stage)
        {
            int prevZone = S.Zone;
            if (stage > WorldEndStage)
            {
                // the deepest burrow: nothing lies beyond, keep farming the last stage
                stage = WorldEndStage;
                if (!S.WorldEndReached) { S.WorldEndReached = true; Emit(GameEventType.WorldEnd); }
            }
            S.Stage = Math.Max(1, stage);
            if (S.Stage > S.MaxStage)
            {
                _lastProgressTime = S.PlayTime;
                S.FailStreak = 0;
                S.WallBestHpFrac = 1;
                S.MaxStage = S.Stage;
                Emit(GameEventType.NewMaxStage, S.Stage);
                if (ZoneOf(S.Stage) > prevZone)
                {
                    Emit(GameEventType.NewZone, ZoneOf(S.Stage), ZoneOf(S.Stage) > ZoneOf(S.BestStageEver) ? 1 : 0); // V=1: never been this far
                    if (BiomeDef.ForZone(ZoneOf(S.Stage)) != BiomeDef.ForZone(prevZone)) Emit(GameEventType.BiomeEntered, ZoneOf(S.Stage), S.Stage > S.BestStageEver ? 1 : 0, BiomeDef.ForZone(ZoneOf(S.Stage)).Key); // V=1: first visit ever
                    if (S.Prestiges == 0 && ZoneOf(S.Stage) == Balance.AutoLevelUnlockZone) Emit(GameEventType.AutoLevelUnlocked);
                    for (int i = 0; i < HeroDef.Count; i++)
                        if (HeroDef.All[i].UnlockZone == ZoneOf(S.Stage) && !S.IsHired((HeroClass)i))
                            Emit(GameEventType.HeroUnlocked, i);
                }
                if (S.MaxStage > S.BestStageEver)
                {
                    int prevBestZone = ZoneOf(S.BestStageEver);
                    S.BestStageEver = S.MaxStage;
                    // post-game: one relic shard per new best zone beyond the final zone (bounded by progress, no runaway)
                    int newZone = ZoneOf(S.BestStageEver);
                    if (S.EndingReached && newZone > Balance.FinalZone && newZone > prevBestZone)
                    {
                        S.Relics += newZone - Math.Max(prevBestZone, Balance.FinalZone);
                        Emit(GameEventType.RelicFound, 0, S.Relics);
                    }
                }
            }
            Enemies.Clear();
            KillsThisStage = 0;
            SpawnedThisStage = 0;
            SpawnTimer = 0.4;
            BossSpawned = false;
            TransitionTimer = Balance.StageTransitionTime;
            // fallen heroes dust themselves off between stages
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var u = Heroes[i];
                if (S.IsHired(u.Class) && !u.Alive && RespawnTimer <= 0) { u.Hp = u.MaxHp * Balance.StageReviveHpFraction; u.Cooldown = 0.5; }
            }
        }

        /// <summary>Retry delay grows with consecutive failures so a wall is not a spam of defeats.</summary>
        private void StartFarming()
        {
            S.Farming = true;
            S.FailStreak++;
            S.FarmTimer = Math.Min(Balance.FarmRetryMaxSeconds, Balance.FarmRetrySeconds * Math.Pow(2, S.FailStreak - 1));
        }

        /// <summary>At a wall, tell the player when an attempt got further than before.</summary>
        private void RecordWallAttempt(double remainingFrac)
        {
            if (S.WallStage != S.Stage) { S.WallStage = S.Stage; S.WallBestHpFrac = 1; }
            if (remainingFrac < S.WallBestHpFrac - 0.05)
            {
                bool first = S.WallBestHpFrac >= 1;
                S.WallBestHpFrac = remainingFrac;
                if (!first) Emit(GameEventType.WallCloser, S.Stage, remainingFrac);
            }
        }

        private void FailBoss()
        {
            if (Enemies.Count > 0) RecordWallAttempt(Enemies[0].HpFrac);
            Emit(GameEventType.BossFailed, S.Stage);
            StartFarming();
            GoToStage(S.Stage - 1);
            TransitionTimer = Balance.StageTransitionTime;
        }

        private void PartyWipe()
        {
            // how far through the stage the party got (kills, or the boss's remaining hp)
            double remaining = IsBossStage(S.Stage) && Enemies.Count > 0 ? Enemies[0].HpFrac : 1 - Math.Min(1, KillsThisStage / (double)KillsNeeded);
            RecordWallAttempt(remaining);
            Emit(GameEventType.PartyWiped, S.Stage);
            Enemies.Clear();
            RespawnTimer = Balance.PartyRespawnTime;
            StartFarming();
            int back = IsBossStage(S.Stage) ? S.Stage - 1 : Math.Max(1, S.Stage - 1);
            GoToStage(back);
            TransitionTimer = 0;
        }

        // ============================================================== achievements

        public void CheckAchievements()
        {
            var hatWas = new bool[Hats.Keys.Length];
            for (int h = 0; h < hatWas.Length; h++) hatWas[h] = Hats.IsUnlocked(S, h);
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
                }
                if (v >= a.Threshold)
                {
                    S.Achievements.Add(a.Id);
                    Emit(GameEventType.Achievement, 0, 0, a.Id);
                }
            }
            for (int h = 0; h < hatWas.Length; h++)
                if (!hatWas[h] && Hats.IsUnlocked(S, h)) Emit(GameEventType.HatUnlocked, h, 0, Hats.Keys[h]);
        }

        /// <summary>Saves the RNG position so a reloaded game continues the same stream.</summary>
        public void SyncRngToState() { S.RngState = Rng.State; }
    }
}
