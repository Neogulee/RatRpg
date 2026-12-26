using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>Everything that is saved. Runtime-only combat state lives in <see cref="Game"/>.</summary>
    public sealed class GameState
    {
        public const int CurrentVersion = 7; // 2: item keywords (L1), 3: burrow family members (F1), 4: party slots (F3b), 5: expedition table, orders, housekeeping, 6: gear stays through migrations (rolls saved, heirloom gone), 7: gear stars
        public int Version = CurrentVersion;

        // currencies
        public double Gold;
        public double Ore;
        public double Acorns;              // held prestige currency
        public double Relics;              // post-game shards from bosses beyond the final zone
        public double TotalAcornsEarned;
        public double RunGoldEarned;
        public double LifetimeGold;

        // progress
        public int Stage = 1;
        public int MaxStage = 1;           // highest stage reached this run
        public int BestStageEver = 1;
        public int RunStartStage = 1;      // where this run set off (1, or past the shortcut)
        public bool Farming;
        public double FarmTimer;
        public const int MaxFailStreak = 30;
        public int FailStreak;             // consecutive failures at the current wall (retry backs off)
        public int WallStage;              // stage of the current wall
        public double WallBestHpFrac = 1;  // lowest boss/enemy hp fraction reached at that wall

        // party. Everything here is per party SLOT (F3b): slots 0..HeroDef.Count-1 are the home slots, one per class
        // (slot number = class number, always a rat of that class); the slots after them are free (any class, may be empty).
        public const int MaxPartySlots = 6;
        public int[] HeroLevels = new int[MaxPartySlots];       // live level of whoever is in each slot (0 = not hired / empty)
        public List<Member> Members = new List<Member>();       // the burrow family (F1)
        public long[] Party = new long[MaxPartySlots];          // member id in each slot (0 = empty)
        public long NextMemberId = 1;
        public List<double> Nursery = new List<double>();       // F2: play time each rescued pup was brought home (grows into a member)
        public List<Member> Board = new List<Member>();         // F2: rats on the camp notice board (not members yet)
        public double BoardRefreshAt;
        public bool[] BackRow = new bool[MaxPartySlots];        // F3: slot in the back row
        public double CampOreDug;                               // F3: lifetime ore from camp miners
        public Item[] Equipped = new Item[MaxPartySlots * 3];   // [slot * 3 + ItemSlot]: gear stays with the slot when rats swap
        public List<Item> Inventory = new List<Item>();
        public double ChestKeys;                              // toward the next boss chest (L2)
        public List<int> ChestZones = new List<int>();        // legacy: chests waiting on the shelf (pre 2026-12-18 saves; settled on load)
        public List<Item> ChestOffer = new List<Item>();      // legacy: an opened chest's cards (pre 2026-12-18 saves; settled on load)
        public int ChestsOpened;
        public long NextItemId = 1;

        // meta
        public int[] Buildings = new int[Enums.BuildingCount];
        public const int MaxExpeditionTable = MaxPartySlots - 4;
        public int ExpeditionTable;                           // F3b: village building "expedition table", each level opens a free party slot (0..2)
        public int[] Talents = new int[Enums.TalentCount];
        public const int SkillCount = 2;
        public double[] SkillCooldown = new double[SkillCount]; // seconds until usable again
        public double[] SkillActive = new double[SkillCount];   // seconds of effect left
        public int[] Traditions = { -1, -1, -1 };
        public int[] HeroHats = { -1, -1, -1, -1, -1, -1 };  // per slot; cosmetic, -1 = none   // per tier: -1 = not chosen, 0 = A, 1 = B
        public List<string> Achievements = new List<string>();
        public Dictionary<string, double> Bestiary = new Dictionary<string, double>(); // base enemy key -> kills

        // stats
        public double TotalKills;
        public double BossKills;
        public int Prestiges;
        public int LegendariesFound;
        public int CartsSeen;
        public int HeroesEverHired;   // bitmask: rejoining after a migration is not news
        public int[] LegendaryPowers = new int[HeroDef.Count]; // per class: bitmask of legendary effects ever equipped (codex)
        public int[] BestHeroLevels = new int[MaxPartySlots];  // per slot: highest level ever (an awakening below it is a re-climb, not news)
        public const int LegendaryPowerKinds = 6;
        public int LegendaryCodexCount()
        {
            int n = 0;
            foreach (var m in LegendaryPowers) for (int b = 1; b <= LegendaryPowerKinds; b++) if ((m & (1 << b)) != 0) n++;
            return n;
        }
        public double PlayTime;            // seconds the game simulated in total (online + offline)
        public double RunTime;             // seconds since last prestige
        public bool EndingReached;
        public bool WorldEndReached;
        public double EndingPlayTime;
        // personal records (survive migrations; reset only with the save)
        public double FastestMigration;    // shortest run (seconds) that ended in a migration, 0 = none yet
        public double BestMigrationGain;   // largest single-migration damage multiplier gain (after/before), 0 = none yet
        public int PupsRescued;
        public int RaresCaught;            // golden runaways caught (12-25)
        public int ElitesSeen;             // bit per EliteAffix ever met (12-25)
        public int[] Trophies = new int[TrophyDef.Count]; // tier of each boss trophy, 0 = not yet (12-25; kept through migrations)
        public bool FirstGuestCame;        // the rat that moves in by itself after the first migration (12-25)
        public double FastestEnding;       // shortest PlayTime to the ending over every save (kept through a data reset)
        public int RecordStage;            // best stage reached before the last data reset (0 = never reset)
        public int Restarts;               // data resets so far
        public int BestLap { get { return BiomeDef.Lap((Math.Max(BestStageEver, RecordStage) - 1) / Balance.StagesPerZone + 1); } }

        /// <summary>A data reset starts a new game but keeps the personal records, so a second run has something to beat.</summary>
        public void CarryRecordsFrom(GameState old)
        {
            if (old == null) return;
            FastestMigration = old.FastestMigration;
            BestMigrationGain = old.BestMigrationGain;
            FastestEnding = old.FastestEnding;
            if (old.EndingReached && old.EndingPlayTime > 0 && (FastestEnding <= 0 || old.EndingPlayTime < FastestEnding)) FastestEnding = old.EndingPlayTime;
            RecordStage = Math.Max(old.RecordStage, old.BestStageEver);
            Restarts = old.Restarts + 1;
        }

        // regulars' orders (12-25, Game.Orders.cs; all kept through migrations)
        public List<Order> Orders = new List<Order>();     // what hangs on the board now (index = slot)
        public int OrderStamps;                            // stamps earned so far
        public double OrderSwapAt;                         // play time from which one order may be swapped again

        // settings
        public bool AutoLevel = true;      // active once auto-training is unlocked (zone 3)
        public bool AutoPush = true;
        public bool AutoMigrate;           // unlocked after AutoMigrateUnlockPrestiges migrations
        public bool AutoSpendOffer;         // an older save past the unlock: both switches start off, and the player is told once that they exist
        public bool AutoBuild, AutoTalents; // housekeeping: spend ore / acorns by itself, unlocked after AutoSpendUnlockPrestiges migrations
        public double[] HeroAutoWeights = AutoPlayer.DefaultSlotWeights(); // per slot; 0 = auto-training skips it
        public int KeepMinRarity = (int)Rarity.Epic; // unequipped items below this are salvaged
        public int FocusTag = -1;          // 12-25: the build tag the player asked for (KeywordTag index); -1 = follow the party's main tag
        public string Language = "ko";
        public int NumberStyle;            // NumberFormat.Style: 0 letters, 1 scientific, 2 Korean units

        // what the clocks of Game showed at the last save (Game.SyncRngToState): a relaunch must not re-roll them
        public bool TimersSaved;           // false = a save from before 12-25: they start fresh
        public double CartTimer, PupTimer, RareTimer, FrenzyTimer, GoldPerSecEma;

        // bookkeeping
        public ulong RngState = 0x1234567UL;
        public double LastSaveUnix;

        public static int MaxStageAllowed { get { return Balance.WorldEndZone * Balance.StagesPerZone; } }
        public const int MaxHeroLevel = 1000000;

        /// <summary>Clamp anything a damaged or hand-edited save could contain into a playable state.</summary>
        public void Sanitize()
        {
            Gold = Num(Gold); Ore = Num(Ore); Acorns = Num(Acorns); Relics = Math.Min(Num(Relics), Balance.WorldEndZone - Balance.FinalZone); /* one per zone past the ending */ TotalAcornsEarned = Num(TotalAcornsEarned);
            RunGoldEarned = Num(RunGoldEarned); LifetimeGold = Num(LifetimeGold);
            ChestKeys = Math.Min(Num(ChestKeys), Balance.ChestKeysNeeded * 4); ChestsOpened = Math.Max(0, ChestsOpened);
            TotalKills = Num(TotalKills); BossKills = Num(BossKills);
            PlayTime = Math.Min(Num(PlayTime), 3.2e9); /* a century: far below where adding a tick stops counting */ RunTime = Math.Min(Num(RunTime), PlayTime);
            BoardRefreshAt = Math.Min(Num(BoardRefreshAt), PlayTime + Balance.BoardRefreshSeconds);
            for (int i = 0; i < Nursery.Count; i++) Nursery[i] = Math.Min(Num(Nursery[i]), PlayTime);
            EndingPlayTime = Num(EndingPlayTime); FastestMigration = Num(FastestMigration); FastestEnding = Num(FastestEnding);
            if (EndingReached && FastestEnding <= 0) FastestEnding = EndingPlayTime; // saves from before the record existed
            RecordStage = Clamp(RecordStage, 0, MaxStageAllowed); Restarts = Math.Max(0, Restarts); BestMigrationGain = Math.Min(Num(BestMigrationGain), 1e12); FarmTimer = Math.Min(Num(FarmTimer), 3600); LastSaveUnix = Num(LastSaveUnix);
            CartTimer = Math.Min(Num(CartTimer), Balance.CartIntervalMax); PupTimer = Math.Min(Num(PupTimer), Balance.PupIntervalMax); RareTimer = Math.Min(Num(RareTimer), Balance.RareIntervalMax);
            int regular = Enums.TalentMaxLevel[(int)TalentType.CartRegular]; // the longest frenzy: that talent at its cap (Game.CartValueMult)
            FrenzyTimer = Math.Min(Num(FrenzyTimer), Balance.CartFrenzyTime * (1 + Balance.CartRegularValuePerLevel * regular) * Math.Max(1, (1 + Balance.CartRegularFreqPerLevel * regular) / Balance.CartRegularFreqMax));
            GoldPerSecEma = Math.Min(Num(GoldPerSecEma), Game.NumberCeiling);
            Stage = Clamp(Stage, 1, MaxStageAllowed);
            MaxStage = Clamp(MaxStage, Stage, MaxStageAllowed);
            BestStageEver = Clamp(BestStageEver, MaxStage, MaxStageAllowed);
            RunStartStage = Clamp(RunStartStage, 1, MaxStage);
            WallBestHpFrac = Math.Min(1, Num(WallBestHpFrac)); WallStage = Clamp(WallStage, 0, MaxStageAllowed);
            Prestiges = Math.Max(0, Prestiges); LegendariesFound = Math.Max(0, LegendariesFound); FailStreak = Clamp(FailStreak, 0, MaxFailStreak);
            KeepMinRarity = Clamp(KeepMinRarity, (int)Rarity.Uncommon, (int)Rarity.Legendary);
            if (FocusTag < -1 || FocusTag >= KeywordDef.TagCount) FocusTag = -1;
            ExpeditionTable = Clamp(ExpeditionTable, 0, MaxExpeditionTable); // before the family: it decides which slots exist
            for (int i = 0; i < HeroLevels.Length; i++) HeroLevels[i] = Clamp(HeroLevels[i], i == 0 ? 1 : 0, MaxHeroLevel);
            EnsureFamily();
            for (int i = 0; i < Buildings.Length; i++) Buildings[i] = Clamp(Buildings[i], 0, 100); // costs grow x1.6 a level: nobody gets near this
            for (int i = 0; i < HeroHats.Length; i++) HeroHats[i] = Clamp(HeroHats[i], -1, Hats.Keys.Length - 1);
            for (int i = 0; i < Traditions.Length; i++) Traditions[i] = Clamp(Traditions[i], -1, 1);
            for (int i = 0; i < Talents.Length; i++) Talents[i] = Clamp(Talents[i], 0, Enums.TalentMaxLevel[i]);
            for (int i = 0; i < HeroAutoWeights.Length; i++) HeroAutoWeights[i] = Math.Min(10, Num(HeroAutoWeights[i]));
            if (SkillCooldown == null || SkillCooldown.Length != SkillCount) SkillCooldown = new double[SkillCount];
            if (SkillActive == null || SkillActive.Length != SkillCount) SkillActive = new double[SkillCount];
            for (int i = 0; i < SkillCount; i++)
            {
                SkillCooldown[i] = Math.Min(Num(SkillCooldown[i]), Balance.SkillCooldown[i]);
                SkillActive[i] = Math.Min(Num(SkillActive[i]), Balance.SkillDuration[i]);
            }
            if (LegendaryPowers == null || LegendaryPowers.Length != HeroDef.Count) LegendaryPowers = new int[HeroDef.Count];
            for (int i = 0; i < LegendaryPowers.Length; i++) LegendaryPowers[i] &= 0x7E; // bits 1..6
            if (BestHeroLevels == null || BestHeroLevels.Length != MaxPartySlots) BestHeroLevels = new int[MaxPartySlots];
            for (int i = 0; i < BestHeroLevels.Length; i++) BestHeroLevels[i] = Math.Max(0, Math.Max(BestHeroLevels[i], i < HeroLevels.Length ? HeroLevels[i] : 0));
            for (int i = 0; i < Equipped.Length; i++)
            {
                var it = Equipped[i];
                if (it == null) continue;
                SanitizeItem(it);
                if ((int)it.Slot != i % 3) { Equipped[i] = null; continue; } // item in the wrong slot
                // powers worn before the codex counted chests and hand-equips
                var wearer = it.Legendary == LegendaryEffect.None ? null : MemberById(Party[i / 3]);
                if (wearer != null) LegendaryPowers[(int)wearer.Class] |= 1 << (int)it.Legendary;
            }
            Inventory.RemoveAll(x => x == null);
            foreach (var it in Inventory) SanitizeItem(it);
            RememberHired();
            ChestOffer.RemoveAll(x => x == null);
            foreach (var it in ChestOffer) SanitizeItem(it);
            foreach (var it in Inventory) it.Pinned = false; // only what someone wears can be the player's pick
            foreach (var it in ChestOffer) it.Pinned = false;
            Board.RemoveAll(m => m == null);
            foreach (var m in Board) SanitizeMember(m);
            var known = new HashSet<string>();
            foreach (var a in AchievementDef.All) known.Add(a.Id);
            Achievements.RemoveAll(id => !known.Remove(id)); // unknown ids and repeats (each one is worth gold)
            while (Inventory.Count > Balance.InventoryCap) Inventory.RemoveAt(Inventory.Count - 1);
            // the next id is above every id in use (two items with one id confuse the menu)
            if (NextItemId < 1 || NextItemId > MaxItemId) NextItemId = 1;
            foreach (var it in Equipped) if (it != null) NextItemId = Math.Max(NextItemId, it.Id + 1);
            foreach (var it in Inventory) NextItemId = Math.Max(NextItemId, it.Id + 1);
            foreach (var it in ChestOffer) NextItemId = Math.Max(NextItemId, it.Id + 1);
            ScaleGear();
            var keys = new List<string>(Bestiary.Keys);
            foreach (var k in keys) if (!BiomeDef.IsKnownEnemy(k)) Bestiary.Remove(k); else Bestiary[k] = Num(Bestiary[k]);
            NumberStyle = Clamp(NumberStyle, 0, 2);
            Orders.RemoveAll(o => !Order.Valid(o));
            for (int i = 0; i < Orders.Count; i++)
            {
                var o = Orders[i];
                o.Need = Math.Max(1, o.Need); o.Progress = Clamp(o.Progress, 0, o.Need); o.Idle = Num(o.Idle);
                for (int k = Orders.Count - 1; k > i; k--) if (Orders[k].Kind == o.Kind) Orders.RemoveAt(k); // never two of a kind
            }
            while (Orders.Count > Balance.OrderSlots) Orders.RemoveAt(Orders.Count - 1);
            OrderStamps = Math.Max(0, OrderStamps); OrderSwapAt = Math.Min(Num(OrderSwapAt), PlayTime + Balance.OrderSwapSeconds);
            if (Language != "ko" && Language != "en") Language = "ko";
        }

        /// <summary>Whoever is at work has been hired: saves from before <see cref="HeroesEverHired"/> had no record of it, and
        /// the first rat is there from the start.</summary>
        public void RememberHired()
        {
            for (int i = 0; i < PartySlots; i++)
            {
                var rat = IsHiredAt(i) ? MemberById(Party[i]) : null;
                if (rat != null) HeroesEverHired |= 1 << (int)rat.Class;
            }
        }

        private const long MaxItemId = 1L << 53; // ids are saved as doubles

        /// <summary>A rat's own fields (not its id): the party, the notice board, a chest card.</summary>
        private static void SanitizeMember(Member m)
        {
            m.Stars = Clamp(m.Stars, 1, MemberDef.MaxStars);
            m.Level = Clamp(m.Level, 0, MaxHeroLevel);
            if ((int)m.Class < 0 || (int)m.Class >= HeroDef.Count) m.Class = HeroClass.Digger;
            if ((int)m.Trait < 0 || (int)m.Trait >= MemberDef.TraitCount) m.Trait = MemberTrait.None;
            if (m.Tag.HasValue && ((int)m.Tag.Value < 0 || (int)m.Tag.Value >= KeywordDef.TagCount)) m.Tag = null;
            if ((int)m.Job < 0 || (int)m.Job > 3) m.Job = CampJob.None;
            if (m.Look == int.MinValue) m.Look = 0; // has no positive twin (MemberLook negates)
        }

        private static void SanitizeItem(Item it)
        {
            if (it.Id < 0 || it.Id > MaxItemId) it.Id = 0;
            if (it.Recruit != null) SanitizeMember(it.Recruit);
            it.Slot = (ItemSlot)Clamp((int)it.Slot, 0, 2);
            it.Rarity = (Rarity)Clamp((int)it.Rarity, 0, 4);
            it.Legendary = (LegendaryEffect)Clamp((int)it.Legendary, 0, 6);
            it.Zone = Clamp(it.Zone, 1, MaxStageAllowed);
            it.MainPct = Math.Min(Num(it.MainPct), 1e9); it.MainRoll = Num(it.MainRoll);
            it.NameSeed = Math.Max(0, it.NameSeed);
            for (int i = 0; i < it.Affixes.Count; i++)
            {
                var a = it.Affixes[i];
                a.Type = (AffixType)Clamp((int)a.Type, 0, 5);
                a.Value = Math.Min(Num(a.Value), 1e9); a.Roll = Num(a.Roll);
                it.Affixes[i] = a;
            }
            it.Stars = Clamp(it.Stars, 0, ItemGen.StarCap(Balance.WorldEndZone));
            // the rolls are what the numbers come from (saves up to v5 have only the numbers): inside what the dice can give
            ItemGen.ReadRolls(it);
            it.MainRoll = it.Slot == ItemSlot.Charm ? 0 : Math.Min(Balance.ItemMainRollMax, Math.Max(Balance.ItemMainRollMin, it.MainRoll));
            for (int i = 0; i < it.Affixes.Count; i++)
            {
                var a = it.Affixes[i];
                it.Affixes[i] = new Affix(a.Type, a.Value, Math.Min(Balance.AffixRollMax, Math.Max(Balance.AffixRollMin, a.Roll)));
            }
            it.Zone = 0; // the numbers are written again for the run's zone (ScaleGear)
        }

        private static double Num(double v) { return double.IsNaN(v) || double.IsInfinity(v) || v < 0 ? 0 : v; }
        private static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }

        // ---- by slot (F3b); the class versions below mean the class's home slot (its first slot)
        public Item GetEquippedAt(int slot, ItemSlot s) { return Equipped[slot * 3 + (int)s]; }
        public void SetEquippedAt(int slot, ItemSlot s, Item it) { Equipped[slot * 3 + (int)s] = it; }
        public bool IsHiredAt(int slot) { return HeroLevels[slot] > 0; }

        public Item GetEquipped(HeroClass h, ItemSlot s) { return GetEquippedAt((int)h, s); }
        public void SetEquipped(HeroClass h, ItemSlot s, Item it) { SetEquippedAt((int)h, s, it); }
        public bool HasTradition(int tier, int choice) { return Traditions[tier] == choice; }
        public bool IsHired(HeroClass h) { return IsHiredAt((int)h); }

        /// <summary>How many party slots are open: the home slots, plus one free slot per level of the expedition table.</summary>
        public int PartySlots { get { return HeroDef.Count + ExpeditionTable; } }

        public Member MemberById(long id)
        {
            foreach (var m in Members) if (m.Id == id) return m;
            return null;
        }

        /// <summary>
        /// Every home slot holds a member of its class; saves from before the family (v&lt;3) become the founding four
        /// (3 stars, no quirk, no tag, their levels). Free slots hold a rat found nowhere else in the party, or nobody.
        /// Also writes the live levels back onto the party members.
        /// </summary>
        public void EnsureFamily()
        {
            if (Party == null || Party.Length != MaxPartySlots) Array.Resize(ref Party, MaxPartySlots);
            if (BackRow == null || BackRow.Length != MaxPartySlots) Array.Resize(ref BackRow, MaxPartySlots);
            Members.RemoveAll(m => m == null);
            var seen = new HashSet<long>();
            foreach (var m in Members)
            {
                if (m.Id <= 0 || seen.Contains(m.Id)) m.Id = NextMemberId++;
                seen.Add(m.Id);
                if (m.Id >= NextMemberId) NextMemberId = m.Id + 1;
                SanitizeMember(m);
            }
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var m = MemberById(Party[i]);
                if (m == null || (int)m.Class != i)
                {
                    m = Members.Find(x => (int)x.Class == i && x.NameIndex == -1) ?? Members.Find(x => (int)x.Class == i);
                    if (m == null) { m = new Member { Id = NextMemberId++, Class = (HeroClass)i, Stars = 3, NameIndex = -1, Level = HeroLevels[i] }; Members.Add(m); }
                    Party[i] = m.Id;
                }
                m.Level = HeroLevels[i];
                m.Job = CampJob.None; // nobody fights and works at once (a hand-edited save could say so)
            }
            for (int i = HeroDef.Count; i < MaxPartySlots; i++)
            {
                var m = i < PartySlots && Party[i] != 0 && Array.IndexOf(Party, Party[i]) == i ? MemberById(Party[i]) : null;
                if (m == null) { Party[i] = 0; HeroLevels[i] = 0; continue; }
                m.Level = HeroLevels[i];
                m.Job = CampJob.None;
            }
        }
        public int Zone { get { return (Stage - 1) / Balance.StagesPerZone + 1; } }
        public int MaxZone { get { return (MaxStage - 1) / Balance.StagesPerZone + 1; } }

        /// <summary>
        /// The zone all gear the party has is worth: the furthest zone of this run. A migration brings it back to where the new
        /// run sets off, the climb raises it again, and stepping back to farm changes nothing.
        /// </summary>
        public int GearZone { get { return MaxZone; } }

        /// <summary>
        /// The zone gear work is priced at (salvage, reroll): the furthest zone ever. Not the run's: with that, rerolling right
        /// after a migration was up to eight times cheaper than before it, for the very same result (QA2-02, QA2-04).
        /// </summary>
        public int PriceZone { get { return (BestStageEver - 1) / Balance.StagesPerZone + 1; } }

        /// <summary>Bring everything worn and in the bag to <see cref="GearZone"/>. Cheap when nothing moved.</summary>
        public void ScaleGear()
        {
            int z = GearZone;
            foreach (var it in Equipped) if (it != null && it.Zone != z) ItemGen.Rescale(it, z);
            foreach (var it in Inventory) if (it.Zone != z) ItemGen.Rescale(it, z);
            foreach (var it in ChestOffer) if (it != null && it.Zone != z) ItemGen.Rescale(it, z);
        }
    }
}
