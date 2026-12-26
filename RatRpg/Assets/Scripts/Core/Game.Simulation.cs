using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // The tick: spawning, combat, stage flow, offline catch-up.
    public sealed partial class Game
    {
        // ============================================================== simulation

        public void ResetCombat()
        {
            ClearField();
            KillsThisStage = 0;
            SpawnedThisStage = 0;
            SpawnTimer = 0.3;
            TransitionTimer = 0;
            RespawnTimer = 0;
            BossSpawned = false;
            BossTimer = 0;
            for (int i = 0; i < PartySlots; i++) { Heroes[i].SecondWindUsed = false; Heroes[i].Cooldown = 0.3 + 0.1 * i; }
        }

        /// <summary>Advance offline time using the real simulation at a coarse step. Returns what happened (also kept in <see cref="LastOffline"/>).</summary>
        public OfflineReport SimulateOffline(double seconds, double dt = 0.25)
        {
            BeginOffline(seconds, dt);
            while (!StepOffline(int.MaxValue)) { }
            return EndOffline();
        }

        // The same in slices (CORE-11: 15 hours took half a second or more inside one frame): BeginOffline, StepOffline
        // once a frame until it says true, EndOffline. Do not Tick, save or spend in between.
        private OfflineReport _off;
        private double _offT, _offDt, _offAutoOre, _offAutoAcorns;
        private bool _offPrevOffline, _offPrevRec;
        private int _offPrevLevels;

        /// <summary>A sliced fast-forward is under way.</summary>
        public bool OfflineRunning { get { return _off != null; } }

        public void BeginOffline(double seconds, double dt = 0.25)
        {
            if (_off != null) { StepOffline(int.MaxValue); EndOffline(); } // one at a time: the absence under way is finished first
            if (!(seconds > 0)) seconds = 0; // NaN too
            if (!(dt > 0) || double.IsInfinity(dt)) dt = 0.25; // a step of no length would never get there
            double cap = OfflineCapSeconds;
            _off = new OfflineReport
            {
                Requested = seconds, Seconds = Math.Min(seconds, cap), CapSeconds = cap,
                GoldBefore = S.LifetimeGold, OreBefore = S.Ore, KillsBefore = S.TotalKills, AcornsBefore = S.Acorns, RelicsBefore = S.Relics,
                BestZoneBefore = ZoneOf(S.BestStageEver), ZoneBefore = S.Zone, LegendsBefore = S.LegendariesFound,
                LevelsBefore = SumLevels(),
            };
            _offT = 0; _offDt = dt;
            _offPrevOffline = Offline; _offPrevRec = RecordCombatEvents;
            _offAutoOre = _autoOreSpent; _offAutoAcorns = _autoAcornsSpent;
            Offline = true; RecordCombatEvents = false;
            CartVisibleTimer = 0;
            _offPrevLevels = _off.LevelsBefore;
        }

        /// <summary>Up to <paramref name="maxTicks"/> more ticks; true when all the time has been simulated.</summary>
        public bool StepOffline(int maxTicks)
        {
            var r = _off;
            if (r == null) return true;
            for (int n = 0; n < maxTicks && _offT < r.Seconds; n++)
            {
                double step = Math.Min(_offDt, r.Seconds - _offT);
                int migrations = r.Migrations; // counted by Prestige itself: the caller may empty the event list between slices
                Tick(step);
                _offT += step;
                int lv = SumLevels();
                if (r.Migrations == migrations) r.LevelsGained += Math.Max(0, lv - _offPrevLevels); // a migration resets levels: not a loss to report
                _offPrevLevels = lv;
            }
            return _offT >= r.Seconds;
        }

        public OfflineReport EndOffline()
        {
            var r = _off;
            if (r == null) return LastOffline;
            _off = null;
            Offline = _offPrevOffline; RecordCombatEvents = _offPrevRec;
            r.Gold = Math.Max(0, S.LifetimeGold - r.GoldBefore);
            r.Ore = Math.Max(0, S.Ore + (_autoOreSpent - _offAutoOre) - r.OreBefore);
            r.Kills = Math.Max(0, S.TotalKills - r.KillsBefore);
            r.Relics = Math.Max(0, S.Relics - r.RelicsBefore);
            r.BestZoneAfter = ZoneOf(S.BestStageEver);
            r.ZoneAfter = S.Zone;
            r.Legendaries = S.LegendariesFound - r.LegendsBefore;
            r.MigrationGain = r.Migrations > 0 ? AcornDamageMult(S.Acorns + (_autoAcornsSpent - _offAutoAcorns)) / AcornDamageMult(r.AcornsBefore) : 1;
            LastOffline = r;
            return r;
        }

        private int SumLevels() { int n = 0; foreach (var l in S.HeroLevels) n += l; return n; }

        /// <summary>The most recent offline fast-forward, for the welcome-back summary.</summary>
        public OfflineReport LastOffline;

        private const double MaxOfflineHours = 72; // about a million ticks to catch up on: the most one return may cost
        public double OfflineCapSeconds
        {
            get { return Math.Min(MaxOfflineHours, Balance.BaseOfflineCapHours + Balance.GranaryHoursPerLevel * S.Buildings[(int)BuildingType.Granary]) * 3600; }
        }

        // Tick length (CORE-12): the game ticks at 0.05 s, the balance report at 0.2, offline catch-up at 0.25. What is left of a
        // tick when a timer runs out is played, not dropped, so all three play the same game. At the game's own tick nothing is
        // ever left over: (double)0.05f lands a hair past zero (sim/Tests/TickLengthTests.cs holds it to the old results).
        private const double TickEps = 1e-9;      // a timer this close to zero has run out (0.6 - 3 x 0.2 is not quite 0)
        private const double CarryMin = 1e-6;     // less than this is not worth playing (0.05f leaves about 1e-8 every time)
        private const int MaxSwingsPerTick = 8;

        public void Tick(double dt)
        {
            if (!(dt > 0) || double.IsInfinity(dt)) return; // also NaN: it would stick in the play time for good
            S.PlayTime += dt;
            S.RunTime += dt;
            if (FrenzyTimer > 0) FrenzyTimer -= dt;
            TickSkills(dt);

            TickCart(dt);
            TickPup(dt);
            TickRare(dt);
            TickFirstGuest();
            TickRecruit();
            TickCamp(dt);
            TickOrders(dt);
            TickBookkeeping(dt);

            // party wiped -> wait
            if (RespawnTimer > 0)
            {
                RespawnTimer -= dt;
                if (RespawnTimer > TickEps) return;
                double left = -RespawnTimer;
                RespawnTimer = 0;
                RefreshHeroStats(true);
                for (int i = 0; i < PartySlots; i++) Heroes[i].SecondWindUsed = false;
                if (!(left > CarryMin)) return;
                dt = left; // back on their feet mid-tick: the rest of it is played
            }

            if (TransitionTimer > 0)
            {
                double walk = TransitionTimer < dt - CarryMin ? TransitionTimer : dt;
                TransitionTimer -= dt;
                // light regen while walking
                for (int i = 0; i < PartySlots; i++)
                {
                    var u = Heroes[i];
                    if (u.Alive) u.Hp = Math.Min(u.MaxHp, u.Hp + u.MaxHp * 0.05 * walk);
                }
                if (TransitionTimer > TickEps) return;
                double rest = -TransitionTimer;
                TransitionTimer = 0;
                if (!(rest > CarryMin)) return;
                dt = rest; // arrived mid-tick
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
            TickBurns(dt);
            TickEnemies(dt);
            CheckStageState();
        }

        private double CartFrequencyRaw { get { return 1 + Balance.CartRegularFreqPerLevel * S.Talents[(int)TalentType.CartRegular]; } }
        /// <summary>How much more often than base the cart comes (capped so it doesn't nag).</summary>
        public double CartFrequency { get { return Math.Min(Balance.CartRegularFreqMax, CartFrequencyRaw); } }
        /// <summary>Cart reward multiplier: the talent's value bonus, plus any frequency lost to the cap.</summary>
        public double CartValueMult { get { return (1 + Balance.CartRegularValuePerLevel * S.Talents[(int)TalentType.CartRegular]) * (CartFrequencyRaw / CartFrequency); } }

        /// <summary>A lost pup crosses the strip now and then: a reason to look up, small loss if you don't.</summary>
        private void TickPup(double dt)
        {
            if (Offline || S.MaxZone < Balance.PupFirstZone) return;
            if (PupVisibleTimer > 0)
            {
                PupVisibleTimer -= dt;
                if (PupVisibleTimer <= 0) Emit(GameEventType.PupMissed);
                return;
            }
            PupTimer -= dt;
            if (PupTimer <= 0)
            {
                PupTimer = _pupRng.Range(Balance.PupIntervalMin, Balance.PupIntervalMax);
                PupVisibleTimer = Balance.PupVisibleTime;
                Emit(GameEventType.PupAppeared);
            }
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
                double freq = CartFrequency;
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
                if (S.RunTime > 120) AcornRatePeak = Math.Max(AcornRatePeak, AcornRate);
                CheckAchievements();
                if (!_prestigeNotified && CanPrestige()) { _prestigeNotified = true; Emit(GameEventType.PrestigeAvailable, S.Prestiges); }
                if (!_villageNotified && !AutoBuildOn && S.Ore >= BuildingCost(0) && TotalBuildingLevels() == 0) { _villageNotified = true; Emit(GameEventType.VillageAffordable); }
                for (int t = 0; t < 3; t++)
                    if (CanChooseTradition(t) && !_traditionNotified[t]) { _traditionNotified[t] = true; Emit(GameEventType.TraditionAvailable, t); }
                if (AutoSkillsUnlocked) AutoPlayer.UseSkillsSmart(this);
                if (AutoMigrateUnlocked && S.AutoMigrate && AutoPlayer.ShouldPrestige(this, SecondsSinceProgress)) Prestige();
                if (S.AutoSpendOffer && !Offline)
                {
                    if (AutoSpendUnlocked && !S.AutoBuild && !S.AutoTalents) Emit(GameEventType.AutoSpendUnlocked, 0, 1); // V=1: it is there, switched off
                    S.AutoSpendOffer = false;
                }
                Housekeep(true, Balance.AutoTalentIdleFraction);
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
                    BossTimer = BossTimeLimitNow;
                }
                else
                {
                    BossTimer -= dt;
                    if (BossTimer <= 0 && Enemies.Count > 0) FailBoss();
                }
                return;
            }
            if (SpawnedThisStage >= KillsNeeded) return;
            double before = SpawnTimer;
            SpawnTimer -= dt;
            if (SpawnTimer <= TickEps && Enemies.Count < Balance.MaxConcurrentEnemies)
            {
                // ran out within this tick: the remainder counts toward the next one. Was waiting for room: a fresh interval.
                double over = before > TickEps && -SpawnTimer > CarryMin ? -SpawnTimer : 0;
                if (!TrySpawnRare()) SpawnEnemy(false);
                SpawnTimer = Balance.SpawnInterval - over;
            }
        }

        private void SpawnEnemy(bool boss)
        {
            int zone = S.Zone;
            var biome = BiomeDef.ForZone(zone);
            bool named = boss && BiomeDef.IsNamedBossZone(zone);
            var def = named ? biome.Boss
                : boss ? biome.Enemies[zone % SpeciesOpen(biome, zone)]
                : biome.Enemies[Rng.Range(0, SpeciesOpen(biome, zone))];
            double hp = EnemyHp(S.Stage) * def.HpMult;
            double atk = EnemyAtk(S.Stage) * def.AtkMult;
            if (boss)
            {
                hp *= BossHpMultAt(zone) * (named ? Balance.ZoneBossExtraPerTenZones : 1);
                atk *= Balance.BossAtkMult * (named ? 1.2 : 1);
            }
            var u = new Unit
            {
                IsHero = false, Key = boss && !named ? "elite:" + def.Key : def.Key, SpriteKey = def.SpriteKey, IsBoss = boss, Trait = def.Trait, LapTrait = BiomeDef.LapTrait(ZoneOf(S.Stage)), LapEcho = BiomeDef.LapEchoTrait(ZoneOf(S.Stage)), Hp = hp, MaxHp = hp, Atk = atk,
                Interval = Balance.EnemyAtkInterval * (boss ? 1.1 : Rng.Range(0.9, 1.1)),
                Cooldown = Balance.EnemyAtkInterval * Rng.Range(0.5, 1.0),
                SpawnId = ++_spawnCounter,
                Named = named, SlamTimer = Balance.BossSlamInterval * 0.6,
            };
            Enemies.Add(u);
            SpawnedThisStage++;
            if (boss && !named) ApplyEliteAffix(u, zone);
        }

        /// <summary>
        /// How many of a biome's species roam at this zone: they join one by one across the biome
        /// (<see cref="Balance.SpeciesJoinZones"/>), so a biome keeps bringing something new (G: "something new" gap).
        /// </summary>
        public static int SpeciesOpen(BiomeDef biome, int zone)
        {
            int inBiome = (zone - 1) % BiomeDef.ZonesPerBiome; // 0-based zone within the biome
            int open = 0;
            for (int i = 0; i < Balance.SpeciesJoinZones.Length; i++) if (inBiome >= Balance.SpeciesJoinZones[i]) open = i + 1;
            return Math.Max(1, Math.Min(biome.Enemies.Length, open));
        }

        private void SpawnMinion(Unit boss)
        {
            var biome = BiomeDef.ForZone(S.Zone);
            var def = biome.Enemies[Rng.Range(0, SpeciesOpen(biome, ZoneOf(S.Stage)))];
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
            var rare = RareUnit(); // everyone drops what they are doing for a golden runaway
            if (rare != null) return rare;
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].Alive) return Enemies[i];
            return null;
        }

        private Unit WeakestEnemy()
        {
            Unit best = RareUnit();
            if (best != null) return best;
            for (int i = 0; i < Enemies.Count; i++)
                if (Enemies[i].Alive && (best == null || Enemies[i].Hp < best.Hp)) best = Enemies[i];
            return best;
        }

        private Unit LowestHero()
        {
            Unit best = null;
            for (int i = 0; i < PartySlots; i++)
            {
                var u = Heroes[i];
                if (!S.IsHiredAt(u.Slot) || !u.Alive) continue;
                if (best == null || u.HpFrac < best.HpFrac) best = u;
            }
            return best;
        }

        /// <summary>Herbalist's Mending Root: periodically revives a fallen ally.</summary>
        private void TickRevive(double dt)
        {
            int healer = AliveOf(HeroClass.Herbalist);
            if (healer < 0) return;
            if (ReviveTimer > 0) { ReviveTimer -= dt; return; }
            for (int i = 0; i < PartySlots; i++)
            {
                var u = Heroes[i];
                if (!S.IsHiredAt(u.Slot) || u.Alive) continue;
                u.Hp = u.MaxHp * 0.5;
                u.Cooldown = 0.5;
                int L = S.HeroLevels[healer];
                ReviveTimer = Math.Max(Balance.ReviveCooldownMin, Balance.ReviveCooldown - Balance.ReviveCooldownPerMilestone * (L / Balance.MilestoneEvery));
                EmitHero(GameEventType.HeroRevived, i);
                return;
            }
        }

        private void TickHeroes(double dt)
        {
            if (FrontEnemy() == null) return;
            for (int i = 0; i < PartySlots; i++)
            {
                var u = Heroes[i];
                if (!S.IsHiredAt(u.Slot) || !u.Alive) continue;
                u.Cooldown -= dt;
                if (u.Cooldown > 0) continue;
                // a tick longer than the attack interval holds several swings; a shorter one holds one. (Not "all that is owed":
                // a rally cuts cooldowns, and paying that back at once would change the game at its own tick.)
                int allowed = u.Interval > 0 ? Math.Min(MaxSwingsPerTick, 1 + (int)(dt / u.Interval)) : 1;
                bool fieldEmpty = false;
                for (int n = 0; n < allowed && (n == 0 || (u.Cooldown <= 0 && u.Alive)); n++)
                {
                    u.Cooldown += u.Interval;
                    if (n == allowed - 1 && u.Cooldown < 0) u.Cooldown = 0; // more owed than this tick can hold: dropped
                    u.AttackCount++;
                    HeroAct(u);
                    if (FrontEnemy() != null) continue;
                    fieldEmpty = true;
                    if (allowed > 1 && u.Cooldown < 0) u.Cooldown = 0; // no saving swings for the next enemy
                    break;
                }
                if (fieldEmpty) break;
            }
        }

        private void HeroAct(Unit u)
        {
            var h = u.Class;
            int L = S.HeroLevels[u.Slot];
            bool skill1 = L >= Balance.SkillUnlockLevel, skill2 = L >= Balance.Skill2UnlockLevel;
            double dmg = SlotDmg(u.Slot);
            _lastCrit = Rng.Chance(SlotCrit(u.Slot));
            if (_lastCrit) dmg *= CritMult;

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
                        double heal = low.MaxHp * Math.Min(0.5, Balance.HealPctOfMaxHp + (skill1 ? 0.06 : 0) + (skill2 ? 0.06 : 0) + 0.02 * (L / Balance.MilestoneEvery)) * HealMult * TraitHealMult(low);
                        low.Hp = Math.Min(low.MaxHp, low.Hp + heal);
                        low.PoisonTimer = 0; low.PoisonDps = 0; // herbs cleanse poison
                        EmitHeroCombat(GameEventType.HeroHealed, low.Slot, heal);
                        // Skill 2: Spore Burst — small heal to everyone
                        if (skill2)
                            for (int i = 0; i < PartySlots; i++)
                            {
                                var o = Heroes[i];
                                if (S.IsHiredAt(o.Slot) && o.Alive) o.Hp = Math.Min(o.MaxHp, o.Hp + o.MaxHp * 0.04);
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

        private bool _lastCrit; // the hero hit being resolved was a critical (for Ember "on crit")

        private void HitEnemy(Unit attacker, Unit target, double dmg, bool allowChain = true, bool chained = false)
        {
            if (target == null || !target.Alive) return;
            if (!chained) dmg *= KwDamageMult(attacker, target) * TraitDmgMult(attacker) * RowDmgMult(attacker);
            if (target.Has(EnemyTrait.Armored) && attacker.Class != HeroClass.EmberMage && !S.HasTradition(1, 0)) dmg *= 1 - Balance.ArmorReduction;
            if (target.IsBoss && S.HasTradition(0, 0)) dmg *= Balance.TradBossHunter;
            if (target.Has(EnemyTrait.Armored)) dmg *= TrophyArmoredMult;
            if (target.Shield > 0)
            {
                double absorbed = Math.Min(target.Shield, dmg);
                target.Shield -= absorbed;
                dmg -= absorbed;
            }
            target.Hp -= dmg;
            EmitHeroCombat(GameEventType.HeroAttack, attacker.Slot, dmg, target.SpawnId.ToString());
            if (target.Affix == EliteAffix.Thorned && !chained) EliteThorns(attacker, target);
            if (!chained) KwAfterHit(attacker, target, dmg, _lastCrit && !_inFollowUp);
            double ls = SlotGearSum(attacker.Slot, AffixType.LifeSteal);
            if (ls > 0 && attacker.Alive) attacker.Hp = Math.Min(attacker.MaxHp, attacker.Hp + attacker.MaxHp * ls / 100.0 * 0.3);
            if (!target.Alive) OnEnemyKilled(target, attacker);
            else if (target.Affix == EliteAffix.Splitting) EliteSplit(target);
            else if (target.IsBoss && !target.Summoned && BiomeDef.IsNamedBossZone(S.Zone) && target.HpFrac < Balance.SummonAtHpFraction)
            {
                target.Summoned = true;
                SpawnMinion(target);
                SpawnMinion(target);
                Emit(GameEventType.BossSummoned, 0, 0, target.Key);
            }
            if (allowChain && SlotHasLegendary(attacker.Slot, LegendaryEffect.Chain))
            {
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e != target && e.Alive) { HitEnemy(attacker, e, dmg * 0.6, false, true); break; }
                }
            }
        }

        private void OnEnemyKilled(Unit e, Unit killer)
        {
            if (e.IsBoss && EliteStandsUp(e)) return; // a stubborn boss: not yet
            if (e.KillCounted) return;
            e.KillCounted = true;
            if (!e.IsMinion) KillsThisStage++;
            if (e.Rare) OnRareCaught(e);
            string species = e.Key.StartsWith("elite:") ? e.Key.Substring(6) : e.Key;
            double seen;
            S.Bestiary.TryGetValue(species, out seen);
            S.Bestiary[species] = seen + 1;
            if (seen == 0) Emit(GameEventType.NewSpecies, 0, 0, species);
            S.TotalKills++;
            OrderProgress(OrderKind.Hunt, species);
            double g = GoldPerKill(S.Stage) * (e.IsBoss ? Balance.BossGoldMult : 1) * GoldMult;
            if (killer != null && SlotHasLegendary(killer.Slot, LegendaryEffect.Midas)) g *= 2;
            KwOnKill(e, killer, ref g);
            AddGold(g);
            EmitCombat(GameEventType.EnemyKilled, e.IsBoss ? 1 : 0, g, e.Key);
            if (Rng.Chance(Balance.OreChancePerKill * (1 + 0.1 * LeadLevel(HeroClass.Digger) / 25.0))) GainOre(Math.Max(1, Math.Floor(S.Zone / 3.0)), OreSource.Kills);

            double drop = e.IsBoss ? Balance.BossItemDropChance : Balance.ItemDropChance;
            if (PartyHasLegendary(LegendaryEffect.Fortune)) drop *= 1.5;
            drop *= (1 + Luck) * TreasureDropMult;
            if (Rng.Chance(drop))
                ReceiveItem(ItemGen.Generate(Rng, S.NextItemId++, S.Zone, Luck, e.IsBoss, null, _starRng));

            if (e.IsBoss)
            {
                S.BossKills++;
                OrderProgress(OrderKind.Bosses);
                // never beaten before; the last boss of all is fought again and again, but falls for the first time once
                bool firstEver = S.Stage >= S.BestStageEver && !(S.WorldEndReached && S.Stage >= WorldEndStage);
                Emit(GameEventType.BossKilled, S.Stage, firstEver ? 1 : 0, e.Key); // V=1: a boss never beaten before
                OnBossKilledForChest(firstEver);
                if (e.Named) OnNamedBossKilledForTrophy(S.Zone);
                ScatterHelpers();

                if (!S.EndingReached && S.Zone >= Balance.FinalZone)
                {
                    S.EndingReached = true;
                    S.EndingPlayTime = S.PlayTime;
                    if (S.FastestEnding <= 0 || S.PlayTime < S.FastestEnding) S.FastestEnding = S.PlayTime;
                    Emit(GameEventType.Ending);
                    int crown = System.Array.IndexOf(Hats.Keys, "crown");
                    Emit(GameEventType.HatUnlocked, crown, 0, "crown");
                    MarkHatKnown(crown);
                }
            }
        }

        private void TickEnemies(double dt)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (!e.Alive) continue;
                if (e.Rare)
                {
                    // a golden runaway never fights; when its time is up it is gone
                    if (RareFlees(e, dt)) { Enemies.RemoveAt(i); i--; }
                    continue;
                }
                if (e.WeakenTimer > 0) e.WeakenTimer -= dt;
                if (e.Affix != EliteAffix.None) TickEliteAffix(e, dt);
                if (e.Has(EnemyTrait.Shielder))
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
                if (e.IsBoss && !e.Enraged && BossTimer < BossTimeLimitNow * Balance.EnrageAtFraction)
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
                e.Cooldown += e.Interval * EliteIntervalMult(e);
                var target = e.Has(EnemyTrait.BackRow) ? MostWoundedHero() : RowTarget();
                if (target == null) break; // nobody left to hit: settle the wipe below in this same tick (CORE-19)
                double dmg = e.Atk * (e.WeakenTimer > 0 ? 1 - Balance.SingeReduction : 1) * (e.Enraged ? Balance.EnrageAtkMult : 1);
                if (e.Has(EnemyTrait.BackRow) && S.HasTradition(1, 1)) dmg *= Balance.TradAntidoteBackRow;
                if (e.Has(EnemyTrait.BackRow)) dmg *= TrophyBackRowMult;
                dmg = KwHeroHurt(target, e, dmg * TraitHurtMult(target) * RowHurtMult(target));
                target.Hp -= dmg;
                KwAfterHurt(target);
                EmitHeroCombat(GameEventType.HeroHurt, target.Slot, dmg, e.SpawnId.ToString()); // S = attacker (for its attack frame)
                if (e.Affix == EliteAffix.Draining && dmg > 0) EliteDrain(e);
                if (e.Has(EnemyTrait.Poison) && target.Alive && !S.HasTradition(1, 1))
                {
                    target.PoisonDps = Math.Max(target.PoisonDps, dmg * Balance.PoisonFraction * TrophyPoisonMult / Balance.PoisonDuration);
                    target.PoisonTimer = Balance.PoisonDuration;
                    EmitHeroCombat(GameEventType.HeroPoisoned, target.Slot);
                }
                if (e.Alive && SlotHasLegendary(target.Slot, LegendaryEffect.Thorns)) // a stone reflect may have felled it already
                {
                    e.Hp -= dmg * 0.5 * Math.Max(1, SlotDmg(target.Slot) / Math.Max(1, e.Atk) * 0.1);
                    if (!e.Alive) OnEnemyKilled(e, target);
                }
                if (!target.Alive)
                {
                    if (!target.SecondWindUsed && SlotHasLegendary(target.Slot, LegendaryEffect.SecondWind))
                    {
                        target.SecondWindUsed = true;
                        target.Hp = target.MaxHp * 0.5;
                    }
                    else target.Hp = 0;
                }
            }
            // party wipe?
            bool anyAlive = false;
            for (int i = 0; i < PartySlots; i++) if (S.IsHiredAt(i) && Heroes[i].Alive) { anyAlive = true; break; }
            if (!anyAlive) PartyWipe();
        }

        private void BossSlam(Unit e)
        {
            double dmg = e.Atk * Balance.BossSlamMult * (e.WeakenTimer > 0 ? 1 - Balance.SingeReduction : 1) * (e.Enraged ? Balance.EnrageAtkMult : 1);
            EmitCombat(GameEventType.BossSlam, 0, dmg, e.SpawnId.ToString());
            for (int i = 0; i < PartySlots; i++)
            {
                var h = Heroes[i];
                if (!S.IsHiredAt(h.Slot) || !h.Alive) continue;
                h.Hp -= dmg;
                EmitHeroCombat(GameEventType.HeroHurt, h.Slot, dmg);
                if (h.Alive) continue;
                if (!h.SecondWindUsed && SlotHasLegendary(h.Slot, LegendaryEffect.SecondWind)) { h.SecondWindUsed = true; h.Hp = h.MaxHp * 0.5; }
                else h.Hp = 0;
            }
        }

        private Unit PoisonedHero()
        {
            for (int i = 0; i < PartySlots; i++)
            {
                var u = Heroes[i];
                if (S.IsHiredAt(u.Slot) && u.Alive && u.PoisonTimer > 0) return u;
            }
            return null;
        }

        private Unit MostWoundedHero()
        {
            Unit best = null;
            for (int i = 0; i < PartySlots; i++)
            {
                var u = Heroes[i];
                if (!S.IsHiredAt(u.Slot) || !u.Alive) continue;
                if (best == null || u.HpFrac < best.HpFrac) best = u;
            }
            return best;
        }

        /// <summary>Poison ticks; a hero killed by poison can still use Second Wind.</summary>
        private void TickPoison(double dt)
        {
            for (int i = 0; i < PartySlots; i++)
            {
                var u = Heroes[i];
                if (u.PoisonTimer <= 0) continue;
                double step = u.PoisonTimer < dt - CarryMin ? u.PoisonTimer : dt;
                u.PoisonTimer -= dt;
                if (!u.Alive) { u.PoisonTimer = 0; continue; }
                u.Hp -= u.PoisonDps * step;
                if (u.PoisonTimer <= 0) u.PoisonDps = 0;
                if (!u.Alive)
                {
                    if (!u.SecondWindUsed && SlotHasLegendary(u.Slot, LegendaryEffect.SecondWind)) { u.SecondWindUsed = true; u.Hp = u.MaxHp * 0.5; }
                    else u.Hp = 0;
                    u.PoisonTimer = 0; u.PoisonDps = 0;
                }
            }
        }

        private void CheckStageState()
        {
            // clean dead enemies
            for (int i = Enemies.Count - 1; i >= 0; i--) if (!Enemies[i].Alive) Enemies.RemoveAt(i);
            bool boss = IsBossStage(S.Stage);
            bool cleared = boss ? (BossSpawned && Enemies.Count == 0) : (KillsThisStage >= KillsNeeded && Enemies.Count == 0);
            if (!cleared) return;

            EmitCombat(GameEventType.StageCleared, S.Stage);
            KwOnStageStart(true);
            // farming repeats the current stage until the retry timer runs out
            // with "advance" switched off the party keeps repeating the current stage
            int next = (boss || (!S.Farming && S.AutoPush)) ? S.Stage + 1 : S.Stage;
            if (boss) S.Farming = false;
            GoToStage(next);
        }

        public static int WorldEndStage { get { return Balance.WorldEndZone * Balance.StagesPerZone; } }

        private void GoToStage(int stage)
        {
            KwOnStageStart(false);
            int prevZone = S.Zone, gearZone = S.GearZone;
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
                if (S.GearZone > gearZone) RefreshHeroStats(false); // everyone's gear is worth the new zone from here on
                if (ZoneOf(S.Stage) > prevZone)
                {
                    Emit(GameEventType.NewZone, ZoneOf(S.Stage), ZoneOf(S.Stage) > ZoneOf(S.BestStageEver) ? 1 : 0); // V=1: never been this far
                    if (BiomeDef.ForZone(ZoneOf(S.Stage)) != BiomeDef.ForZone(prevZone)) Emit(GameEventType.BiomeEntered, ZoneOf(S.Stage), S.Stage > S.BestStageEver ? 1 : 0, BiomeDef.ForZone(ZoneOf(S.Stage)).Key); // V=1: first visit ever
                    if (S.Prestiges == 0 && ZoneOf(S.Stage) == Balance.AutoLevelUnlockZone) Emit(GameEventType.AutoLevelUnlocked);
                    for (int k = 0; k < GameState.SkillCount; k++)
                        if (S.Prestiges == 0 && ZoneOf(S.Stage) == Balance.SkillUnlockZone[k] && ZoneOf(S.Stage) > ZoneOf(S.BestStageEver))
                            Emit(GameEventType.SkillReady, k, 1); // V=1: just unlocked
                    for (int i = 0; i < HeroDef.Count; i++)
                        if (HeroDef.All[i].UnlockZone == ZoneOf(S.Stage) && !S.IsHired((HeroClass)i) && (S.HeroesEverHired & (1 << i)) == 0) // an old friend is not news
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
            ClearField();
            KillsThisStage = 0;
            SpawnedThisStage = 0;
            SpawnTimer = 0.4;
            BossSpawned = false;
            TransitionTimer = Balance.StageTransitionTime;
            // fallen heroes dust themselves off between stages
            for (int i = 0; i < PartySlots; i++)
            {
                var u = Heroes[i];
                if (S.IsHiredAt(u.Slot) && !u.Alive && RespawnTimer <= 0) { u.Hp = u.MaxHp * Balance.StageReviveHpFraction; u.Cooldown = 0.5; }
            }
        }

        /// <summary>Retry delay grows with consecutive failures so a wall is not a spam of defeats.</summary>
        private void StartFarming()
        {
            S.Farming = true;
            S.FailStreak = Math.Min(GameState.MaxFailStreak, S.FailStreak + 1); // the wait stops growing long before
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
            Unit boss = null;
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].IsBoss) { boss = Enemies[i]; break; }
            if (Enemies.Count > 0) RecordWallAttempt((boss ?? Enemies[0]).HpFrac);
            // V = how much of the boss was left (0 = unknown): the failure line says how close it was
            Emit(GameEventType.BossFailed, S.Stage, boss != null ? Math.Max(0, Math.Min(1, boss.HpFrac)) : 0, boss != null ? boss.Key : null);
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
            ClearField();
            RespawnTimer = Balance.PartyRespawnTime;
            StartFarming();
            // fall back to the stage before, but never onto a boss stage: beating that boss again ends the farming
            // at once, so a wall on a zone's first stage used to be re-tried every ~14 s with no back-off at all
            int back = S.Stage - 1;
            if (back > 1 && IsBossStage(back)) back--;
            GoToStage(Math.Max(1, back));
            TransitionTimer = 0;
        }
    }

    /// <summary>What an offline fast-forward did, so the welcome-back popup can tell it as a story.</summary>
    public sealed class OfflineReport
    {
        public double Requested, Seconds, CapSeconds;           // time away, time simulated, granary cap
        public bool Capped { get { return Requested > CapSeconds; } }
        public double Gold, Ore, Kills, Acorns, Relics;          // gained while away (acorns: from migrations)
        public int Migrations;                                   // auto-migrations while away
        public double MigrationGain = 1;                         // damage multiplier after / before (1 = no migration)
        public int LevelsGained;                                 // hero levels bought, summed over every run while away
        public int AutoBuildings, AutoTalents;                   // levels housekeeping bought
        public int Legendaries;
        public int ZoneBefore, ZoneAfter;                        // current zone (drops after a migration)
        public int BestZoneBefore, BestZoneAfter;
        public int NewZones { get { return Math.Max(0, BestZoneAfter - BestZoneBefore); } } // never-seen zones reached
        // bookkeeping
        internal double GoldBefore, OreBefore, KillsBefore, AcornsBefore, RelicsBefore;
        internal int LegendsBefore, LevelsBefore;
    }
}
