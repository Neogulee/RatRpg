using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // Player actions: leveling, buying, migrating, traditions.
    public sealed partial class Game
    {
        // ============================================================== player actions

        public bool CanLevel(HeroClass h) { return CanLevelSlot((int)h); }
        public bool CanLevelSlot(int slot) { return SlotUnlocked(slot) && S.Gold >= SlotCost(slot, S.HeroLevels[slot]); }

        public bool LevelUp(HeroClass h) { return LevelUpSlot((int)h); }

        /// <summary>Train the rat in a slot one level (a home slot at level 0: hire it).</summary>
        public bool LevelUpSlot(int i)
        {
            if (!SlotUnlocked(i)) return false;
            int cls = (int)SlotClass(i);
            double c = SlotCost(i, S.HeroLevels[i]);
            if (S.Gold < c) return false;
            S.Gold -= c;
            int before = S.HeroLevels[i];
            S.HeroLevels[i]++;
            int L = S.HeroLevels[i];
            if (before == 0)
            {
                bool first = (S.HeroesEverHired & (1 << cls)) == 0;
                S.HeroesEverHired |= 1 << cls;
                EmitHero(GameEventType.HeroHired, i, first ? 1 : 0); // V=1: the first time ever
                var u = Heroes[i];
                u.MaxHp = SlotMaxHp(i); u.Hp = RespawnTimer > 0 ? 0 : u.MaxHp; u.Cooldown = 0.5; u.Interval = SlotInterval(i);
                AutoEquipFromInventory();
            }
            else EmitHeroCombat(GameEventType.LevelUp, i, L);
            bool bestEver = L > S.BestHeroLevels[i];
            if (bestEver) S.BestHeroLevels[i] = L;
            if (L % Balance.MilestoneEvery == 0) EmitHero(GameEventType.HeroMilestone, i, L, bestEver ? "first" : null); // S="first": never been this high (re-climbs after a migration stay quiet)
            if (L % Balance.MilestoneEvery == 0) OrderProgress(OrderKind.Awaken);
            if (L == Balance.SkillUnlockLevel || L == Balance.Skill2UnlockLevel) EmitHero(GameEventType.SkillUnlocked, i, L);
            RefreshHeroStats(false);
            return true;
        }

        /// <summary>
        /// Which first-time awakenings are worth a toast: every one up to level 100, then 250, 500, 1000, 2500, 5000...
        /// (a climbing run passes an awakening every few seconds late on; the play log had 136 of them in 3 hours).
        /// </summary>
        public static bool AwakeningIsNews(int level)
        {
            if (level <= 0 || level % Balance.MilestoneEvery != 0) return false;
            if (level <= 100) return true;
            int m = level;
            while (m % 10 == 0) m /= 10;
            return m == 1 || m == 5 || m == 25;
        }

        /// <summary>Buy as many levels as affordable up to max; returns count bought.</summary>
        public int LevelUpMany(HeroClass h, int max) { return LevelUpManySlot((int)h, max); }
        public int LevelUpManySlot(int slot, int max)
        {
            int n = 0;
            while (n < max && LevelUpSlot(slot)) n++;
            return n;
        }

        public bool BuyBuilding(BuildingType b)
        {
            int lv = S.Buildings[(int)b];
            double c = BuildingCost(lv);
            if (S.Ore < c) return false;
            S.Ore -= c;
            if (_autoSpending) _autoOreSpent += c;
            S.Buildings[(int)b]++;
            Emit(GameEventType.BuildingUp, (int)b, lv + 1, _autoSpending ? "auto" : null);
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
            if (_autoSpending) _autoAcornsSpent += TalentCost(t, lv);
            S.Acorns -= TalentCost(t, lv);
            S.Talents[(int)t]++;
            Emit(GameEventType.TalentUp, (int)t, lv + 1, _autoSpending ? "auto" : null);
            RefreshHeroStats(false);
            return true;
        }

        public int TotalBuildingLevels()
        {
            int n = 0;
            foreach (var b in S.Buildings) n += b;
            return n;
        }

        // ------------------------------------------------------------ housekeeping (auto-build, auto-talents)
        public bool AutoSpendUnlocked { get { return S.Prestiges >= Balance.AutoSpendUnlockPrestiges; } }
        /// <summary>The teahouse is buying buildings / talents by itself right now (unlocked and switched on): no need to point the player at them.</summary>
        public bool AutoBuildOn { get { return AutoSpendUnlocked && S.AutoBuild; } }
        public bool AutoTalentsOn { get { return AutoSpendUnlocked && S.AutoTalents; } }
        private bool _autoSpending;                         // purchases made now are the teahouse's own
        private double _autoOreSpent, _autoAcornsSpent;     // running totals this session, so reports can tell "earned" from "left over"
        /// <summary>Acorns the last migration put straight into talents: the held acorns right after it were this much higher.</summary>
        public double AcornsSpentAtMigration { get; private set; }

        /// <summary>Spend ore and acorns the way the bots do, for whichever switch is on. Quiet: one AutoSpent for the lot.</summary>
        private void Housekeep(bool build, double talentFraction)
        {
            if (!AutoSpendUnlocked) return;
            _autoSpending = true;
            int b = build && AutoBuildOn ? AutoPlayer.SpendOre(this, false) : 0; // not the table: who sits there is the player's to say, so when to pay for it is too
            int t = AutoTalentsOn ? AutoPlayer.SpendAcorns(this, talentFraction) : 0;
            _autoSpending = false;
            if (_off != null) { _off.AutoBuildings += b; _off.AutoTalents += t; } // for the welcome-back report
            if (b + t > 0) Emit(GameEventType.AutoSpent, b, t);
        }

        public bool AutoMigrateUnlocked { get { return S.Prestiges >= Balance.AutoMigrateUnlockPrestiges; } }

        // ------------------------------------------------------------ active skills
        public bool AutoSkillsUnlocked { get { return S.Prestiges >= Balance.AutoSkillUnlockPrestiges; } }
        public bool SkillUnlocked(int i) { return S.Prestiges > 0 || ZoneOf(S.BestStageEver) >= Balance.SkillUnlockZone[i]; }
        public bool SkillReady(int i) { return SkillUnlocked(i) && S.SkillCooldown[i] <= 0; }
        public double SkillMultNow(int i) { return S.SkillActive[i] > 0 ? Balance.SkillMult[i] : 1; }

        public bool UseSkill(int i)
        {
            if (i < 0 || i >= GameState.SkillCount || !SkillReady(i)) return false;
            S.SkillActive[i] = Balance.SkillDuration[i];
            S.SkillCooldown[i] = Balance.SkillCooldown[i];
            Emit(GameEventType.SkillUsed, i, Balance.SkillDuration[i]);
            return true;
        }

        private void TickSkills(double dt)
        {
            for (int i = 0; i < GameState.SkillCount; i++)
            {
                if (S.SkillActive[i] > 0) S.SkillActive[i] = Math.Max(0, S.SkillActive[i] - dt);
                if (S.SkillCooldown[i] > 0)
                {
                    S.SkillCooldown[i] -= dt;
                    if (S.SkillCooldown[i] <= 0) { S.SkillCooldown[i] = 0; if (SkillUnlocked(i)) Emit(GameEventType.SkillReady, i); }
                }
            }
        }

        public double SecondsSinceProgress { get { return S.PlayTime - _lastProgressTime; } }

        public double PendingAcorns()
        {
            if (S.MaxZone < Balance.PrestigeMinZone) return 0;
            double a = Math.Floor(Math.Pow(S.RunGoldEarned / Balance.AcornGoldDivisor, Balance.AcornExponent));
            return double.IsNaN(a) || double.IsInfinity(a) ? 0 : a;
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

        /// <summary>
        /// Ore for the village that a migration now would bring: by the zones climbed this run, so moving again right after a
        /// move (possible once the shortcut lands deep) brings none.
        /// </summary>
        public double MigrationOre()
        {
            int climbed = Math.Max(0, S.MaxZone - ZoneOf(S.RunStartStage));
            return Math.Floor(Balance.MigrationOrePerZone * climbed * (1 + Balance.MigrationOreDepth * (S.MaxZone - 1)));
        }

        public bool Prestige()
        {
            if (!CanPrestige()) return false;
            double gain = PendingAcorns();
            int prevMax = S.MaxStage;
            double gainMult = AcornDamageMult(S.Acorns + gain) / AcornDamageMult(S.Acorns);
            if (gainMult > S.BestMigrationGain) S.BestMigrationGain = gainMult;
            if (S.FastestMigration <= 0 || S.RunTime < S.FastestMigration) S.FastestMigration = S.RunTime;
            S.Acorns += gain;
            S.TotalAcornsEarned += gain;
            S.Prestiges++;
            // gear, worn and in the bag, comes along (12-26); its numbers go back to where the new run sets off (ScaleGear below)
            GainOre(MigrationOre(), OreSource.Migration);
            S.Gold = 0;
            S.RunGoldEarned = 0;
            S.RunTime = 0;
            for (int i = 0; i < S.HeroLevels.Length; i++) S.HeroLevels[i] = 0;
            S.HeroLevels[0] = 1;
            for (int i = HeroDef.Count; i < PartySlots; i++) if (!SlotEmpty(i)) { S.HeroLevels[i] = 1; S.HeroesEverHired |= 1 << (int)SlotMember(i).Class; } // free slots come along like the first digger: no second hiring
            foreach (var m in S.Members) m.Level = 0; // everyone starts the new burrow fresh
            S.EnsureFamily();
            S.Stage = HeadStartStage();
            S.MaxStage = S.Stage;
            S.RunStartStage = S.Stage;
            S.ScaleGear();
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
            AcornRatePeak = 0;
            // income average belongs to the old run; carrying it over made early carts absurdly rich
            GoldPerSecEma = 0;
            _goldThisSecond = 0;
            ResetCombat();
            RefreshHeroStats(true);
            Emit(GameEventType.Prestige, S.Prestiges, gain, prevMax.ToString());
            if (_off != null) { _off.Migrations++; _off.Acorns += gain; } // for the welcome-back report
            if (S.Prestiges == Balance.AutoMigrateUnlockPrestiges) { S.AutoMigrate = true; Emit(GameEventType.AutoMigrateUnlocked); } // on by default: hands-off players shouldn't need to find the toggle
            if (S.Prestiges == Balance.AutoSkillUnlockPrestiges) Emit(GameEventType.SkillReady, -1, 2); // V=2: skills now auto-cast
            if (S.Prestiges == Balance.AutoSpendUnlockPrestiges) { S.AutoBuild = S.AutoTalents = true; S.AutoSpendOffer = false; Emit(GameEventType.AutoSpendUnlocked); } // on by default, same reason
            double spentBefore = _autoAcornsSpent;
            Housekeep(false, Balance.AutoTalentFraction);
            AcornsSpentAtMigration = _autoAcornsSpent - spentBefore;
            _lastProgressTime = S.PlayTime;
            return true;
        }

        public bool ClickCart()
        {
            if (CartVisibleTimer <= 0) return false;
            CartVisibleTimer = 0;
            OrderProgress(OrderKind.Carts);
            double r = Rng.NextDouble();
            double bonus = CartValueMult;
            double luckBonus = 1 + Balance.CartRegularValuePerLevel * S.Talents[(int)TalentType.CartRegular];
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
                var it = ItemGen.Generate(Rng, S.NextItemId++, S.Zone, Luck + 2 + luckBonus, false, null, _starRng);
                Emit(GameEventType.CartClicked, 2, (int)it.Rarity);
                ReceiveItem(it);
            }
            return true;
        }

        public bool CartVisible { get { return CartVisibleTimer > 0; } }
        public bool PupVisible { get { return PupVisibleTimer > 0; } }

        /// <summary>
        /// The brigade is walking to the next stage. Rules are timed in seconds (<see cref="Balance.StageTransitionTime"/>),
        /// never in pixels: the view stretches the walk over whatever width/zoom it has, and balance stays the same.
        /// </summary>
        public bool Marching { get { return TransitionTimer > 0; } }
        /// <summary>0 at the start of the walk, 1 on arrival (0 when not marching).</summary>
        public double MarchProgress { get { return TransitionTimer > 0 ? Math.Min(1, Math.Max(0, 1 - TransitionTimer / Balance.StageTransitionTime)) : 0; } }

        /// <summary>Acorns a rescued pup brings: a share of what you hold or would get by migrating now.</summary>
        public double PupReward() { return Math.Max(Balance.PupMinAcorns, Math.Ceiling(Balance.PupAcornShare * Math.Max(S.Acorns, PendingAcorns()))); }

        /// <summary>Walk the lost pup home: acorns now (they count toward the damage bonus straight away).</summary>
        public bool ClickPup()
        {
            if (PupVisibleTimer <= 0) return false;
            PupVisibleTimer = 0;
            double a = PupReward();
            S.Acorns += a;
            S.PupsRescued++;
            NursePup(); // F2: grows into a member
            RefreshHeroStats(false);
            Emit(GameEventType.PupRescued, S.PupsRescued, a);
            return true;
        }

        public void SetPush(bool push)
        {
            S.AutoPush = push;
            if (push) { S.FarmTimer = 0; S.FailStreak = 0; }
        }
    }
}
