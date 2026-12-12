using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>Everything that is saved. Runtime-only combat state lives in <see cref="Game"/>.</summary>
    public sealed class GameState
    {
        public const int CurrentVersion = 1;
        public int Version = CurrentVersion;

        // currencies
        public double Gold;
        public double Ore;
        public double Acorns;              // held prestige currency
        public double TotalAcornsEarned;
        public double RunGoldEarned;
        public double LifetimeGold;

        // progress
        public int Stage = 1;
        public int MaxStage = 1;           // highest stage reached this run
        public int BestStageEver = 1;
        public bool Farming;
        public double FarmTimer;
        public int FailStreak;             // consecutive failures at the current wall (retry backs off)

        // party
        public int[] HeroLevels = new int[HeroDef.Count];
        public Item[] Equipped = new Item[HeroDef.Count * 3];
        public List<Item> Inventory = new List<Item>();
        public long NextItemId = 1;

        // meta
        public int[] Buildings = new int[Enums.BuildingCount];
        public int[] Talents = new int[Enums.TalentCount];
        public List<string> Achievements = new List<string>();

        // stats
        public double TotalKills;
        public double BossKills;
        public int Prestiges;
        public int LegendariesFound;
        public double PlayTime;            // seconds the game simulated in total (online + offline)
        public double RunTime;             // seconds since last prestige
        public bool EndingReached;
        public double EndingPlayTime;

        // settings
        public bool AutoLevel = true;      // active once auto-training is unlocked (zone 3)
        public bool AutoPush = true;
        public double[] HeroAutoWeights = (double[])AutoPlayer.HeroWeights.Clone(); // 0 = auto-training skips this hero
        public int KeepMinRarity = (int)Rarity.Epic; // unequipped items below this are salvaged
        public string Language = "ko";

        // bookkeeping
        public ulong RngState = 0x1234567UL;
        public double LastSaveUnix;

        public Item GetEquipped(HeroClass h, ItemSlot s) { return Equipped[(int)h * 3 + (int)s]; }
        public void SetEquipped(HeroClass h, ItemSlot s, Item it) { Equipped[(int)h * 3 + (int)s] = it; }
        public bool IsHired(HeroClass h) { return HeroLevels[(int)h] > 0; }
        public int Zone { get { return (Stage - 1) / Balance.StagesPerZone + 1; } }
        public int MaxZone { get { return (MaxStage - 1) / Balance.StagesPerZone + 1; } }
    }
}
