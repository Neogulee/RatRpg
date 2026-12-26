using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // Boss chests (L2, notes/loot.md; no choice since 2026-12-18 — an idle game shouldn't wait for a click, notes/game-feel.md).
    // Bosses grow chest keys; a full set opens a chest on the spot: one keyword item that keeps the party's build going
    // (its main tag, ChestMainTagKeywords of them), put on whoever it suits best — or, sometimes after the first migration, a rat.
    // All chest dice are the keyword stream (_kwRng): chests never move the fight's dice.
    public sealed partial class Game
    {
        /// <summary>0..1 toward the next chest.</summary>
        public double ChestKeyProgress { get { return Math.Min(1, S.ChestKeys / Balance.ChestKeysNeeded); } }

        private void OnBossKilledForChest(bool firstEver)
        {
            S.ChestKeys += firstEver ? Balance.ChestKeysFirstKill : Balance.ChestKeysPerBoss;
            while (S.ChestKeys >= Balance.ChestKeysNeeded)
            {
                S.ChestKeys -= Balance.ChestKeysNeeded;
                GainChest(S.Zone);
            }
        }

        /// <summary>A chest: opens at once. ChestOpened: B = 1 (always automatic), S = the item's tag index or "-1" (a rat / no keyword).</summary>
        public void GainChest(int zone)
        {
            S.ChestsOpened++;
            var rat = MaybeChestRat();
            if (rat != null)
            {
                Join(rat);
                Emit(GameEventType.ChestOpened, 0, 1, "-1");
                return;
            }
            var main = ChestTag();
            var tag = main ?? (KeywordTag)_kwRng.Range(0, KeywordDef.TagCount);
            var it = ItemGen.GenerateKeyworded(_kwRng, _kwRng, S.NextItemId++, Math.Max(Math.Max(1, zone), S.Zone),
                Luck + Balance.ChestLuck + CampScoutLuck, null, tag, main.HasValue ? Balance.ChestMainTagKeywords : 0);
            if (LootEnabled) Take(it);
            Emit(GameEventType.ChestOpened, 0, 1, it.Keywords.Count > 0 ? ((int)KeywordDef.TagOf(it.Keywords[0])).ToString() : "-1");
        }

        /// <summary>Equip where it helps most, else keep it in the bag (or salvage when the bag is full).</summary>
        private void Take(Item it)
        {
            if (it.Rarity == Rarity.Legendary) S.LegendariesFound++;
            if (TryAutoEquip(it)) return;
            if (S.Inventory.Count < Balance.InventoryCap) S.Inventory.Add(it);
            else Salvage(it);
        }

        /// <summary>Saves from before 2026-12-18 may hold chests on the shelf or cards on the table: settle them now.</summary>
        private void SettleLegacyChests()
        {
            if (S.ChestOffer.Count > 0)
            {
                Item best = null; double bestScore = double.MinValue;
                foreach (var c in S.ChestOffer)
                {
                    if (c.Recruit != null) continue;
                    double sc = 0;
                    for (int h = 0; h < PartySlots; h++) if (S.IsHiredAt(h)) sc = Math.Max(sc, c.Score(SlotClass(h)));
                    if (sc > bestScore) { bestScore = sc; best = c; }
                }
                S.ChestOffer.Clear();
                if (best != null) { S.ChestsOpened++; Take(best); }
            }
            var zones = new List<int>(S.ChestZones);
            S.ChestZones.Clear();
            foreach (var z in zones) GainChest(z);
        }

        /// <summary>
        /// The build tag the player chose (12-25, a visit to the gear tab — not a pick the game holds out), or null = follow
        /// the party. Chests bring gear of it and auto-equip values its keywords more (Balance.FocusTagScoreBonus).
        /// </summary>
        public KeywordTag? FocusTag { get { return S.FocusTag >= 0 && S.FocusTag < KeywordDef.TagCount ? (KeywordTag)S.FocusTag : (KeywordTag?)null; } }

        /// <summary>Choose the build tag (null = back to following the party). The bag is looked through again with the new taste.</summary>
        public void SetFocusTag(KeywordTag? tag)
        {
            int v = tag.HasValue ? (int)tag.Value : -1;
            if (v == S.FocusTag) return;
            S.FocusTag = v;
            AutoEquipFromInventory();
        }

        /// <summary>The tag the next boss chest brings: the chosen one, else the party's main tag (null = any).</summary>
        public KeywordTag? ChestTag() { return FocusTag ?? MainTag(); }

        /// <summary>The party's main tag (most keywords; ties go to the lower tag). Null if the party has none.</summary>
        public KeywordTag? MainTag()
        {
            int best = -1, n = 0;
            for (int t = 0; t < KeywordDef.TagCount; t++) if (_tagCount[t] > n) { n = _tagCount[t]; best = t; }
            return best < 0 ? (KeywordTag?)null : (KeywordTag)best;
        }
    }
}
