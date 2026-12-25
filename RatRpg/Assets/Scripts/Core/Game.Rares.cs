using System;

namespace RatRpg.Core
{
    // Golden runaways (12-25): now and then, instead of a regular enemy, the biome's rare creature steps out. It does not
    // fight; the party drops everything for it; if it is still standing after Balance.RareFleeSeconds it is gone. Caught,
    // it pays gold and chest keys and enters the bestiary. Its timing uses its own dice (_rareRng), never the fight's.
    // Also here: the first guest — a rat that moves in by itself a little after the first migration, so the burrow
    // family starts without having to afford the notice board.
    public sealed partial class Game
    {
        /// <summary>A runaway is on the field right now.</summary>
        public bool RareOnField { get { return RareUnit() != null; } }

        private Unit RareUnit()
        {
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].Rare && Enemies[i].Alive) return Enemies[i];
            return null;
        }

        private void TickRare(double dt)
        {
            if (Offline || ZoneOf(S.BestStageEver) < Balance.RareFirstZone) return;
            if (RareTimer > 0 && !RareOnField) RareTimer -= dt;
        }

        /// <summary>Called where a regular enemy would spawn: true if the runaway took the spot.</summary>
        private bool TrySpawnRare()
        {
            if (Offline || RareTimer > 0 || IsBossStage(S.Stage) || RareOnField) return false;
            if (ZoneOf(S.BestStageEver) < Balance.RareFirstZone) return false;
            // not in the first minutes of a new burrow: one stepped out two seconds after a migration and paid 390 gold
            if (S.Prestiges > 0 && S.RunTime < Balance.RareMinRunSeconds) return false;
            var def = BiomeDef.ForZone(S.Zone).Rare;
            if (def == null) return false;
            RareTimer = _rareRng.Range(Balance.RareIntervalMin, Balance.RareIntervalMax);
            double hp = EnemyHp(S.Stage) * Balance.RareHpMult;
            Enemies.Add(new Unit
            {
                IsHero = false, Key = def.Key, SpriteKey = def.SpriteKey, Rare = true, FleeTimer = Balance.RareFleeSeconds,
                Hp = hp, MaxHp = hp, Atk = 0, Interval = 1e9, Cooldown = 1e9, SpawnId = ++_spawnCounter, IsMinion = true, // extra to the stage's count
            });
            Emit(GameEventType.RareAppeared, S.Zone, 0, def.Key);
            return true;
        }

        /// <summary>Runs the clock of a runaway; true if it just left (the caller removes it).</summary>
        private bool RareFlees(Unit e, double dt)
        {
            e.FleeTimer -= dt;
            if (e.FleeTimer > 0) return false;
            Emit(GameEventType.RareEscaped, S.Zone, 0, e.Key);
            return true;
        }

        /// <summary>Everyone off the field (a wipe, a lost boss, a migration). A runaway standing there got away: say so.</summary>
        private void ClearField()
        {
            var rare = RareUnit();
            if (rare != null) Emit(GameEventType.RareEscaped, S.Zone, 0, rare.Key);
            Enemies.Clear();
        }

        private void OnRareCaught(Unit e)
        {
            S.RaresCaught++;
            OrderProgress(OrderKind.Golden);
            double gold = Math.Max(GoldPerSecEma, GoldPerKill(S.Stage) * 0.5) * Balance.RareGoldSeconds;
            AddGold(gold);
            S.ChestKeys += Balance.RareChestKeys;
            while (S.ChestKeys >= Balance.ChestKeysNeeded)
            {
                S.ChestKeys -= Balance.ChestKeysNeeded;
                GainChest(S.Zone);
            }
            Emit(GameEventType.RareCaught, S.Zone, gold, e.Key);
        }

        /// <summary>A little into the first run after a migration, a rat that heard of the burrow moves in (once).</summary>
        private void TickFirstGuest()
        {
            if (S.FirstGuestCame || S.Prestiges < Balance.RecruitUnlockPrestiges || S.RunTime < Balance.FirstGuestDelay) return;
            S.FirstGuestCame = true;
            if (BurrowFull) return;
            var card = RollRecruit(Balance.PupStarWeights);
            if (card.Stars < 2) card.Stars = 2;
            Join(card);
        }
    }
}
