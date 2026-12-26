namespace RatRpg.Core
{
    /// <summary>
    /// Every tunable number lives here. The balance simulator (sim/) measures the effect of changes.
    /// Fields are static (not const) so the simulator can run what-if experiments.
    /// </summary>
    public static class Balance
    {
        // ---------- World ----------
        public static int StagesPerZone = 10;
        public static int FinalZone = 60;            // beating this zone's boss = "ending"
        public static int WorldEndZone = 300;        // endless mode stops here: beyond ~360 zones doubles overflow
        public static int KillsPerStage = 8;
        // Rush: after migrating, stages well below the all-time record need only a few kills (re-climbs are spawn-bound otherwise)
        public static double RushBelowFrac = 0.85;
        public static int RushKillsPerStage = 4;
        public static int MaxConcurrentEnemies = 3;
        public static double SpawnInterval = 0.6;
        public static double StageTransitionTime = 1.2;
        public static double BossTimeLimit = 30.0;
        public static double PartyRespawnTime = 4.0;
        public static double StageReviveHpFraction = 0.3; // fallen heroes rejoin at this hp when the stage changes
        public static double FarmRetrySeconds = 40.0;   // after a failure, auto-retry pushing after this long
        public static double FarmRetryMaxSeconds = 320.0; // doubles per consecutive failure up to this

        // ---------- Enemies ----------
        public static double EnemyHpBase = 9;
        public static double EnemyHpGrowth = 1.2325;     // per stage. 12-26: 1.223 -> 1.227 gear kept through migrations; 12-27: -> 1.2325 stars and auto-equip by who hits (+0.001 = +0.5 / +0.7 / +1.0 h of active / casual / idle ending)
        public static double EnemyAtkBase = 1.0;
        public static double EnemyAtkGrowth = 1.125;     // per stage
        public static double EnemyAtkInterval = 1.6;
        public static double BossHpMult = 9.0;
        // 12-25: a boss was never the wall (0 % of wipes, 9 % of failures by its clock; a frontier boss used a median 2 % of the clock),
        // so its slam, rage and helpers were hardly ever seen. Deeper bosses carry more hp: BossHpMult up to the first zone listed,
        // then the listed multiples at the listed zones, growing evenly (in ratio) in between and flat after the last.
        public static int[] BossHpZones = { 3, 15, 60, 72 };
        // F3b: zone 72+ 300 -> 420. Two more seats made late bosses fall inside their clock again (boss share of failures 0.37 -> 0.15; now 0.38)
        public static double[] BossHpAtZone = { 9, 40, 40, 420 };
        public static double BossAtkMult = 5.0;
        public static double ZoneBossExtraPerTenZones = 1.5; // the named boss at the end of each biome (every 12 zones) is tougher

        // ---------- Biome traits & boss patterns ----------
        public static double PoisonFraction = 0.4;        // of the hit dealt again over PoisonDuration
        public static double PoisonDuration = 4.0;
        public static double ArmorReduction = 0.5;        // armored enemies take this much less (not from embers)
        public static double ShieldInterval = 6.0;
        public static double ShieldFraction = 0.15;       // of the shielder's max hp
        public static double EnrageAtFraction = 0.4;      // boss enrages when this fraction of the time limit remains
        public static double EnrageAtkMult = 1.5;
        // Named biome bosses wind up a slam that hits the whole party (telegraphed; no normal attacks while winding up).
        public static double BossSlamInterval = 9.0;
        public static double BossSlamWindup = 1.6;
        public static double BossSlamMult = 0.6;   // per hero, x boss attack
        public static double SummonAtHpFraction = 0.5;    // named bosses call two minions once
        // boss trophies (12-25, Game.Trophies.cs): per tier (tier = lap + 1, up to 5)
        public static double TrophyDrumHp = 0.08;           // Toad Drum: party max hp
        public static double TrophySilkPoison = 0.15;       // Queen's Silk: poison damage taken (cut, capped at 90 %)
        public static double TrophyToothArmored = 0.12;     // Croc Tooth: damage to armored enemies
        public static double TrophyBellBackRow = 0.10;      // Captain's Bell: damage from back-row hunters (cut, capped at 90 %)
        public static double TrophyFeatherSeconds = 2.0;    // Owl Feather: seconds on every boss's clock
        // zone-boss temperaments (12-25, Game.Elites.cs): which zone each one joins at (Swift, Giant, Caller, Thorned, Mending, Warded)
        // the last two of the first trip sit where little else was new (zones 40 and 52: hours 2.4 and 4); four more join on the first lap
        public static int[] EliteAffixZones = { 5, 9, 16, 27, 40, 52, 66, 78, 90, 102 };
        public static double EliteSwiftInterval = 0.55, EliteSwiftAtk = 0.8;
        public static double EliteGiantHp = 1.5, EliteGiantAtk = 1.35, EliteGiantInterval = 1.3;
        public static double EliteCallFirst = 3.0, EliteCallInterval = 5.5; public static int EliteCallMax = 2;
        public static double EliteThornPct = 0.06;          // of the hitting hero's max hp, per hit landed
        public static double EliteMendPctPerSec = 0.02;     // of its max hp
        public static double EliteMendBurnCut = 0.5;        // a burning boss mends this much less
        public static double EliteWardFirst = 3.0;          // seconds to its first shield (then ShieldInterval)
        public static double EliteSplitAt = 0.5, EliteSplitTwinHp = 0.5, EliteSplitTwinAtk = 0.7; // twin: share of the boss's remaining hp, of its attack
        public static double EliteFrenzyMin = 0.45;         // attack interval x max(this, hp fraction)
        public static double EliteDrainPct = 0.04;          // of its max hp per hit landed
        public static double EliteStubbornHp = 0.35;        // of its max hp when it gets up

        // ---------- Rewards ----------
        public static double GoldBase = 3.0;
        public static double GoldGrowth = 1.15;        // per stage
        public static double BossGoldMult = 8.0;
        public static double OreChancePerKill = 0.05;
        public static double ItemDropChance = 0.035;
        public static double BossItemDropChance = 1.0;

        // ---------- Heroes ----------
        public static double HeroCostGrowth = 1.075;
        public static int MilestoneEvery = 25;
        public static double MilestoneDmgMult = 3.0;
        public static double MilestoneHpMult = 2.6;
        public static double HpPerLevel = 0.12;        // linear hp growth per level (fraction of base)
        public static double CritChanceBase = 0.05;
        public static double CritMult = 2.0;
        public static int SkillUnlockLevel = 10;
        public static int Skill2UnlockLevel = 50;
        public static double HealPctOfMaxHp = 0.2;
        public static double HealThreshold = 0.75;
        public static double ReviveCooldown = 10;
        public static double ReviveCooldownPerMilestone = 0.5;
        public static double ReviveCooldownMin = 6;
        public static double HerbHastePerMilestone = 0.055;
        public static double HerbAuraBase = 0.10;          // party +max hp when the herbalist is hired
        public static double HerbAuraPerMilestone = 0.4;   // + per herbalist milestone
        public static double SlingerMarkBase = 0.10;       // enemies take more damage while the slinger is hired
        public static double SlingerMarkPerMilestone = 0.2;
        public static double EmberAuraBase = 0.10;         // party +damage when the ember mage is hired
        public static double EmberAuraPerMilestone = 0.3;  // + per mage milestone
        public static double SingeDuration = 4.0;          // ember mage: hit enemies deal less damage
        public static double SingeReduction = 0.35;

        // ---------- Items ----------
        public static double[] RarityWeights = { 60, 26, 10, 3.4, 0.6 };
        public static double[] RarityStatMult = { 1.0, 1.4, 2.0, 2.8, 4.0 };
        public static int[] RarityAffixCount = { 0, 1, 2, 3, 3 };
        public static double ItemMainBasePct = 15;       // weapon dmg% / armor hp% at zone 1
        public static double ItemMainPerZonePct = 6;     // + per zone
        public static double ItemMainRollMin = 0.85, ItemMainRollMax = 1.15; // luck of the roll: main stat...
        public static double AffixRollMin = 0.7, AffixRollMax = 1.3;         // ...and options. Kept for good; the zone part follows the run
        // stars (12-27, notes/analysis-1226/gear-share-plan.md): what the depth of a find leaves on it for good. The numbers of all gear
        // follow the run's zone, so without them nothing found later was better than what one had; the cap AND the floor climb with depth
        public static double StarChance = 0.3;      // from the floor up: this chance of one more, up to the cap
        public static int StarZonesPerCap = 12;     // cap = StarCapBase + (drop zone - 1) / this: one more per biome, on and on
        public static int StarCapBase = 1;
        public static int StarSpread = 3;           // floor = cap - this
        public static double StarMult = 1.5;        // main stat and "+%" options x this per star (crit, speed, lifesteal have caps: untouched)
        public static int ChestStarFloor = 1;       // boss chest gear: at least cap - this
        public static double[] SalvageOre = { 1, 2, 5, 12, 30 };
        public static double SalvageOrePerZone = 0.10; // 12-26: was 0.15. Gear that stays is replaced by its betters all run long, so more of it melts (`gearshare` table 4)
        public static int InventoryCap = 24;

        // ---------- Village (ore) ----------
        // ---- keywords & tag synergies (L1, notes/loot.md) ----
        public static int[] SynergyThresholds = { 2, 4, 6 };     // party count of one tag -> tier 1/2/3
        public static double[] SynergyTagMult = { 1.0, 1.75, 2.5, 3.5 }; // that tag's keyword effects x this per tier (0..3)
        public static double EpicSecondKeywordChance = 0.35;
        public static double KeywordScoreBase = 10, KeywordScorePerZone = 2; // auto-equip "value" of one keyword
        // auto-equip's score (12-27): damage numbers count by who does the hitting, so the best goes to the main damage dealer and
        // what it replaces is handed on. Before, they went to whoever's gear was oldest: the active ending was 1.1 h slower for it
        public static double[] ScoreDmgWeight = { 1.0, 0.45, 0.03, 0.05 }; // by class, before its hero was ever hired
        public static double ScoreShareFloor = 0.03;   // after that: its gearless damage a second (at its best level ever) over the party's best, never below this
        public static double[] ScoreHpWeight = { 1.0, 0.3, 0.3, 0.3 };     // by class
        public static double BuildTagScoreMult = 1.0;  // a piece with the build tag (chosen, else the party's main) scores x (1 + this): about 1.7 stars
        public static double GearUpgradeNotice = 1.10; // an auto-equip that lifts the party's damage or hp (sheet) this much is news (GearUpgraded)
        public static int AutoEquipKeepsTiers = 1;     // CORE-05: auto-equip never swaps a synergy tier away for numbers (0 = scores only)
        // ember
        public static double BurnFraction = 1.2;     // of the hit that lit it, dealt over BurnDuration
        public static double BurnDuration = 3.0;
        public static double EmberSpreadFraction = 0.8;   // tier 2: a new burn also lights one other enemy at this strength
        public static double EmberBlastPctMaxHp = 0.3;   // tier 3: a burning enemy that dies blasts the others for this share of its max HP
        // cheese
        public static double CheeseKillHealPct = 0.04;    // of the wounded ally's max HP
        public static double CheeseClearHealPct = 0.08;   // party, on stage clear
        public static double CheeseStashAt = 0.3, CheeseStashHealPct = 0.35;
        public static double CheeseTierHealMult = 0.5;    // tier 1+: every heal (herbs too) +50% per tier
        public static double CheeseFeastPct = 0.04;
        public static double[] CheeseWellFedDmg = { 0, 0.1, 0.25, 0.5 };  // by cheese tier: party damage while the hitter is above WellFedAt HP
        public static double CheeseWellFedAt = 0.7;       // "well fed" = the hitter has at least this share of its HP
        // stone
        public static double StoneScalePct = 0.06;        // damage taken -6% per scale
        public static int StoneScaleMax = 8;
        public static double StoneFistPct = 0.1;     // each stone scale also adds this much damage to its hero (stone fist)
        public static double StoneSpikesPct = 1.0;        // counter-strike: x max(damage taken, the hero's hit)
        public static double StoneWallPct = 0.3;         // tier 2: the whole party takes this much less
        public static double StoneMirrorPct = 1.0;        // tier 3: every hero reflects this share
        // swarm
        public static double SwarmFollowChance = 0.2, SwarmFollowDmg = 0.5;
        public static double SwarmPackPct = 0.06;         // +6% damage per other standing ally
        public static double SwarmRallyCut = 0.3;         // of this hero's attack interval, on an ally's kill
        public static double SwarmFollowBonusTier2 = 0.15;
        public static double SwarmHasteTier3 = 0.2;      // whole party attack speed
        // hunt
        // 12-25: hunt keywords work for the whole party while their wearer stands (they used to count only on the wearer,
        // and gear lands on whoever has the weakest piece — on anyone but the digger a hunt keyword did nothing: focus Hunt
        // stopped 16 stages short of following the party, and doubling the numbers did not move it). Last Bite 0.6 @ 1/3 -> 1.0 @ 40 %.
        public static double HuntBossPct = 0.6, HuntElitePct = 0.6, HuntExecutePct = 1.0, HuntExecuteAt = 0.4;
        public static double HuntTimerTier2 = 0.5;        // boss time limit
        public static double HuntBossTier3 = 1.0;         // party damage to bosses
        // treasure
        public static double TreasureChargePct = 0.5;     // next attack after a kill
        public static double TreasureGoldPct = 0.3;
        public static double TreasureOreChance = 0.15;
        public static double TreasureGoldTier2 = 0.35;    // party gold
        public static double TreasureDropTier3 = 1.0;     // item drop chance

        // ---- boss chests = draft (L2). `bosskills` sim: active ~60 boss kills/h (first-ever 2-15/h) ->
        //      1 key per boss, 3 for a first-ever one. L4: 22 keys a chest = ~3.5-4 picks/h (active), ending active 6.2h (18: 5.5h)
        public static double ChestKeysNeeded = 22, ChestKeysPerBoss = 1, ChestKeysFirstKill = 3;
        public static double ChestLuck = 1.0;       // extra rarity luck for the chest item
        public static int ChestMainTagKeywords = 1;  // the chest item carries this many keywords of the party's main tag (12-27: was 2: three pieces finished tier 3 and rats of the tag had nothing to add)

        // ---- keeping a favorite (L3): rerolling one option costs this many salvages of the item, more each time
        public static double RerollSalvageMult = 1.0, RerollCostGrowth = 1.5;

        // ---- burrow family (F1, notes/roster.md). 3 stars = today's heroes exactly
        public static double MemberTagSpecialist = 2.0;   // a member's own keywords of its tag work x this (matching rats to the build pays)
        public static double MemberStarStep = 0.2;         // base damage/HP per star away from 3 (1 star 0.6x .. 5 stars 1.4x)
        public static double MemberCatchUpFrac = 1.0;      // a member joining the party arrives at least at this share of the slot's current level (F4)
        // the expedition table (F3b): ore for its 1st / 2nd level (= the 5th / 6th party slot), open after the first migration like the notice board.
        // `slots 8 12`: 120/1200 opened both by 1.8h (active); 800/20000 = 1.6h and 4.7h, +2% best stage at 12h, other buildings unchanged
        public static double[] TableCost = { 1500, 20000 }; // 12-26 with the orders in and the tick fixed: 1st was 800 (see notes/gameplay.md)
        public static int TableUnlockPrestiges = 1;
        // training in a free slot costs the same whatever the class (home slots: 5 .. 25000 by class, which made a second digger
        // 100x a second ember mage): who to send is a question of role, stars, quirk and tag, not of price. Also the power knob.
        public static double[] FreeSlotBaseCost = { 600, 1500 }; // 12-26: 5th was 120 (the 6th seat opens around the ending, so it can stay cheap)
        public static double EmptySlotJoinFrac = 0.8;      // F3b: a rat sent to an empty free slot arrives at least at this share of the party's average level
        public static double TraitGluttonHeal = 2.0, TraitCuriousDiscount = 0.15, TraitTimidCut = 0.10, TraitBraveDmg = 0.15, TraitBraveAt = 0.7;
        public static double TraitLuckyLuck = 0.10, TraitStubbornHp = 0.2, TraitNimbleSpeed = 0.10;

        // ---- getting rats (F2)
        public static int MemberCap = 24;                 // burrow size (release rats to make room)
        public static double RecruitFullAcornShare = 0.03; // a newcomer that can't fit becomes this share of acorns
        public static double RecruitTraitChance = 0.7, RecruitTagChance = 0.6;
        public static double PupGrowSeconds = 2 * 3600;   // play time from rescue to a new member
        public static int NurseryMax = 4;
        public static double[] PupStarWeights = { 40, 35, 20, 5, 0 };
        public static int RecruitUnlockPrestiges = 1;     // chest rat cards and the notice board open after the first migration
        public static double ChestRatCardChance = 0.2;    // a chest holds a rat instead of gear
        public static double[] ChestStarWeights = { 0, 30, 45, 20, 5 };
        public static int BoardSize = 3;                  // distinct classes
        public static double BoardRefreshSeconds = 6 * 3600;
        public static double[] BoardStarWeights = { 30, 35, 25, 8, 2 };
        public static double[] BoardAcornShare = { 0.02, 0.04, 0.08, 0.15, 0.25 }; // of held acorns, by stars
        public static double BoardMinAcornBase = 10;

        // ---- rows, camp jobs, merging (F3)
        public static double BackRowHurtCut = 0.2;      // back row takes 20% less (when something reaches it)
        public static double BackRowMeleeCut = 0.2;     // a digger in the back row hits 20% softer (and doesn't taunt)
        public static double TraitTimidBackCut = 0.25;  // timid in the back row: 25% less instead of 10%
        public static double TraitDiligentJob = 0.5;
        public static int CampJobMax = 2;               // workers per job
        public static double CampOrePerHour = 6;        // per 3-star miner at zone 1 (+15% of that per zone: x (1 + 0.15 (zone - 1)))
        public static double CampCookHpPct = 0.04, CampCookHpCap = 0.2;
        public static double CampScoutLuck = 0.25;

        public static double BotRecruitAcornShare = 0.1, BotRecruitAcornShareTag = 0.15;
        public static double BotTableWeight = 3;          // F3b bots: the table's ore cost counts as this many times cheaper next to the other buildings
        public static double BotTagValue = 0.25;          // F4 tag-matching bot: a rat with the build's tag is worth +25% over its stars // F4 bots hire board rats costing at most this share of held acorns

        // ---- pacing of "something new" (G request): a biome's species join one by one
        public static int[] SpeciesJoinZones = { 0, 0, 6, 9 }; // 0-based zone of the biome where its 1st/2nd/3rd species start roaming

        // camp art / burrow rooms (R2): a built building is drawn at stage 0, grows at these levels.
        // `village` sim: casual reaches ~5 at 2h and ~15 at 8h, idle at 2-4h / 8h, active at 2h / 6h.
        public static int[] CampStageLevels = { 1, 5, 15 };
        public static double BuildingCostBase = 8;
        public static double BuildingCostGrowth = 1.6;
        public static double ForgePerLevel = 0.10;       // +gear effect
        public static double TrainingPerLevel = 0.15;    // +damage
        public static double TreasuryPerLevel = 0.12;    // +gold
        public static double GranaryHoursPerLevel = 1.0; // +offline cap hours
        public static double BaseOfflineCapHours = 4.0;

        // ---------- Prestige ----------
        public static int PrestigeMinZone = 9;   // was 6: the efficiency rule then migrated for +1 acorn at 12 min, which feels like a pointless reset
        public static double AcornGoldDivisor = 1.0e6;
        public static double AcornExponent = 0.5;
        public static double AcornDmgBonus = 0.03;       // per held acorn
        public static double AcornGoldBonus = 0.0;       // per held acorn

        // gear stays with the party since 12-26 (it used to melt here); the village still gets its ore: for every zone climbed
        // this run, this many ore, worth more the deeper the run got
        public static double MigrationOrePerZone = 2;
        public static double MigrationOreDepth = 0.15;   // +15 % a zone of the run\'s furthest

        // ---------- Talents (cost in acorns) ----------
        public static double TalentCostBase = 1;
        public static double TalentCostGrowth = 1.45;
        public static double TalentDmgPerLevel = 0.25;
        public static double TalentGoldPerLevel = 0.25;
        public static double TalentHpPerLevel = 0.25;
        public static double TalentLuckPerLevel = 0.15;
        public static double ThriftDiscountPerLevel = 0.06;
        public static int AutoLevelUnlockZone = 3;
        public static double TalentHeadStartFractionPerLevel = 0.04; // of best stage ever, per level
        public static double TalentHeadStartMaxFraction = 0.4;
        public static double HeadStartSupplyKills = 60;   // starting gold = this many kills' worth at the start stage

        // ---------- Post-game ----------
        public static double RelicMult = 1.2;            // per relic shard (one per new best zone after the ending), damage and gold

        // ---------- Automation ----------
        // "housekeeping" (12-25, DES-01): the teahouse spends ore and acorns by itself, by the same rules as AutoPlayer
        public static int AutoSpendUnlockPrestiges = 2;   // switched on when unlocked, like auto-migrate. At 3 the wait itself cost 17 % (untended_cost), at 2: 5.5 % (12-26)
        public static double AutoTalentFraction = 0.1;     // right after a migration: a talent may cost up to this share of the held acorns (0.3 slowed the idle ending 11.8 -> 15.2 h)
        public static double AutoTalentIdleFraction = 0.1; // during a run: hold on to more of the acorn bonus
        public static int AutoMigrateUnlockPrestiges = 5; // was 10; switched on by default when unlocked (A11: hands-off players, notes/gameplay.md)

        // ---------- Burrow traditions (pick one of two per tier) ----------
        public static int[] TraditionUnlockPrestiges = { 2, 5, 9 };
        public static double TradBossHunter = 3.0;      // T0-A: damage vs bosses
        public static double TradHoarders = 2.5;        // T0-B: gold
        public static double TradArmorBreakAtk = 1.5;   // T1-A: armor ignored + damage
        public static double TradAntidoteBackRow = 0.5; // T1-B: poison immunity + back-row damage taken
        public static double TradAntidoteHaste = 2.0;   // T1-B: herbalist's tonic (attack speed aura) multiplied
        public static double TradSharpEyesCrit = 0.25;  // T2-A: crit chance (+0.5 crit mult)
        public static double TradSturdyTailsHp = 3.0;   // T2-B: party hp

        // ---------- Cheese cart (attention reward) ----------
        // 12-25 (user): fewer, richer carts. Was 120~300 s / 90 s of gold / 30 s frenzy: ~22 of the 26 "look up" moments an hour
        // were carts, close to nagging someone at work. Interval x1.43, reward x1.43: the same output per hour.
        public static double CartIntervalMin = 170;
        public static double CartIntervalMax = 430;
        public static double CartVisibleTime = 15;
        // 12-25 golden runaways: each biome's rare creature. It never attacks, runs off after RareFleeSeconds, and pays
        // gold + chest keys when caught (the party goes for it first). Own dice. Fills the long "nothing new" stretches
        // of re-climbs (the second run sat 27 min in the meadow with nothing unseen) and gives the bestiary a chase.
        public static int RareFirstZone = 6;             // best zone ever before the first one shows
        public static double RareFirstDelayMin = 240, RareFirstDelayMax = 360;
        public static double RareIntervalMin = 420, RareIntervalMax = 780; // online seconds between runaways
        public static double RareHpMult = 8;             // x a regular enemy of the stage: a few seconds of everyone's damage at the frontier
        public static double RareFleeSeconds = 14;
        public static double RareMinRunSeconds = 180;      // after a migration, none in the first minutes (the re-climb pays next to nothing)
        public static double RareGoldSeconds = 60;       // gold = this many seconds of income
        public static double RareChestKeys = 2;          // toward the next boss chest
        public static double FirstGuestDelay = 480;      // run seconds after the first migration until a rat hears of the burrow and moves in
        // 12-25 regulars' orders (Game.Orders.cs): three orders that fill and pay by themselves — something always moving at a wall.
        public static int OrderFirstZone = 6;            // best zone ever before the board opens (the first boss failures start here)
        public static int OrderSlots = 3;
        public static int[] OrderHuntNeeds = { 80, 180, 320 };
        public static int[] OrderBossNeeds = { 15, 25, 40 };
        public static int[] OrderGoldenNeeds = { 3, 4 };
        public static int[] OrderCartNeeds = { 5, 7 };
        public static int[] OrderAwakenNeeds = { 60, 120 };
        public static int OrderEasyStamps = 5;           // the first few orders ask for less: the first wall (10-40 min) should already see one filled
        public static double OrderEasyFrac = 0.3;
        public static double OrderGoldSeconds = 20;      // gold = this many seconds of income
        public static double OrderOreBase = 20, OrderOrePerZone = 0.15; // ore = base x (1 + this x (zone - 1))
        public static double OrderKeys = 1;              // toward the next boss chest
        public static double OrderSwapSeconds = 1800;    // play time between swaps by hand
        public static double OrderStaleSeconds = 1800;   // no progress for this long (left the biome, never clicks carts): a new order comes by itself
        public static int OrderStampsPerTier = 10;
        public static double RegularGoldBonus = 0.02;    // gold per regulars' tier
        public static int[] RegularGuestTiers = { 1, 3, 6, 10 }; // a regular of 3+ stars moves in
        public static double[] RegularStarWeights = { 0, 0, 65, 28, 7 };
        // lost pup: rare "look up" moment (A12). Separate dice from the fight.
        public static int PupFirstZone = 8;              // after the first walls: acorns already mean something
        public static double PupIntervalMin = 1800;      // online seconds between pups
        public static double PupIntervalMax = 3600;
        public static double PupFirstDelayMin = 600, PupFirstDelayMax = 900; // G novelty: meet the pup early (counted from zone PupFirstZone)
        public static double PupVisibleTime = 30;        // twice the cart: someone at work needs time to notice
        public static double PupAcornShare = 0.05;       // of max(held acorns, acorns a migration now would give)
        public static double PupMinAcorns = 1;
        public static double CartRegularFreqPerLevel = 0.2;  // "regular cart" talent: cart frequency +20% per level...
        public static double CartRegularFreqMax = 1.4;       // ...up to this (glance rhythm: an uncapped cart nagged every ~70s late game);
                                                             // frequency past the cap turns into a richer cart (gold, frenzy length), same output per hour
        public static double CartRegularValuePerLevel = 0.5; // cart gold / frenzy length +50% per level
        public static double CartGoldSeconds = 130;      // gold burst = this many seconds of income
        public static double CartFrenzyMult = 3.0;
        // Active skills (click to use). 0 = Rally Horn (damage), 1 = Cheese Sniffer (gold).
        public static int[] SkillUnlockZone = { 5, 10 };
        public static double[] SkillMult = { 2.0, 2.0 };
        public static double[] SkillDuration = { 30, 45 };
        public static double[] SkillCooldown = { 240, 420 };
        public static int AutoSkillUnlockPrestiges = 6;   // veteran brigade: skills fire on their own (Rally still waits for bosses)
        public static double CartFrenzyTime = 43;

        // ---------- Achievements ----------
        public static double AchievementGoldBonus = 0.02;
        public static double BestiaryGoldBonus = 0.02;   // per enemy kind discovered
    }
}
