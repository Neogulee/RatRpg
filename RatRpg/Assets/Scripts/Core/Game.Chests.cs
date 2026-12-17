using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // Boss chests = draft (L2, notes/loot.md). Bosses grow chest keys; a full set gives a chest (max ChestMax waiting).
    // Opening shows ChestOfferSize keyword items: one of the party's main tag, one of another tag, one of any tag.
    // Pick one; the rest become ore. A chest that would overflow opens itself and takes the best score — never a loss.
    // All chest dice are the keyword stream (_kwRng): chests never move the fight's dice.
    public sealed partial class Game
    {
        /// <summary>Chests waiting to be opened (not counting an offer already on the table).</summary>
        public int ChestsWaiting { get { return S.ChestZones.Count; } }
        /// <summary>An opened chest's cards (empty when none is open).</summary>
        public IReadOnlyList<Item> ChestOffer { get { return S.ChestOffer; } }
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

        /// <summary>A new chest. If the shelf is full the oldest opens itself first (best score, nothing lost).</summary>
        public void GainChest(int zone)
        {
            if (S.ChestZones.Count >= Balance.ChestMax) AutoOpenOldest();
            S.ChestZones.Add(Math.Max(1, zone));
            Emit(GameEventType.ChestReady, S.ChestZones.Count);
        }

        /// <summary>Put the oldest chest's cards on the table (no-op if one is already open). False if there is none.</summary>
        public bool OpenChest()
        {
            if (S.ChestOffer.Count > 0) return true;
            if (S.ChestZones.Count == 0) return false;
            int zone = S.ChestZones[0];
            S.ChestZones.RemoveAt(0);
            S.ChestOffer.AddRange(MakeOffer(Math.Max(zone, S.Zone)));
            Emit(GameEventType.ChestOffered, S.ChestOffer.Count); // cards come at today's level: an old chest is not a worse chest
            return true;
        }

        /// <summary>Take card <paramref name="index"/>; equip it on <paramref name="equipOn"/> if given (and hired), else to the bag. The rest become ore.</summary>
        public bool PickChest(int index, HeroClass? equipOn = null) { return PickChest(index, equipOn, false); }

        private bool PickChest(int index, HeroClass? equipOn, bool auto)
        {
            if (index < 0 || index >= S.ChestOffer.Count) return false;
            var offer = new List<Item>(S.ChestOffer);
            S.ChestOffer.Clear();
            var pick = offer[index];
            for (int i = 0; i < offer.Count; i++) if (i != index && offer[i].Recruit == null) Salvage(offer[i]);
            S.ChestsOpened++;
            if (pick.Recruit != null)
            {
                Join(pick.Recruit);
                Emit(GameEventType.ChestOpened, index, auto ? 1 : 0, "-1");
                return true;
            }
            if (pick.Rarity == Rarity.Legendary) S.LegendariesFound++;
            if (equipOn.HasValue && S.IsHired(equipOn.Value)) Equip(equipOn.Value, pick);
            else if (!TryAutoEquip(pick))
            {
                if (S.Inventory.Count < Balance.InventoryCap) S.Inventory.Add(pick);
                else Salvage(pick);
            }
            Emit(GameEventType.ChestOpened, index, auto ? 1 : 0, pick.Keywords.Count > 0 ? ((int)KeywordDef.TagOf(pick.Keywords[0])).ToString() : "-1");
            return true;
        }

        /// <summary>Best card of an offer by score for the hero it suits most (what the auto-open takes).</summary>
        public int BestCard(IReadOnlyList<Item> offer)
        {
            int best = 0; double bestScore = double.MinValue;
            for (int i = 0; i < offer.Count; i++)
            {
                if (offer[i].Recruit != null) continue; // the auto-open takes gear, never a rat (that is the player's call)
                double s = 0;
                for (int h = 0; h < HeroDef.Count; h++) if (S.IsHired((HeroClass)h)) s = Math.Max(s, offer[i].Score((HeroClass)h));
                if (s > bestScore) { bestScore = s; best = i; }
            }
            return best;
        }

        private void AutoOpenOldest()
        {
            // an open offer left on the table goes first, then the oldest chest
            if (S.ChestOffer.Count == 0 && !OpenChest()) return;
            PickChest(BestCard(S.ChestOffer), null, true);
        }

        /// <summary>The party's main tag (most keywords; ties go to the lower tag). Null if the party has none.</summary>
        public KeywordTag? MainTag()
        {
            int best = -1, n = 0;
            for (int t = 0; t < KeywordDef.TagCount; t++) if (_tagCount[t] > n) { n = _tagCount[t]; best = t; }
            return best < 0 ? (KeywordTag?)null : (KeywordTag)best;
        }

        private List<Item> MakeOffer(int zone)
        {
            var main = MainTag() ?? (KeywordTag)_kwRng.Range(0, KeywordDef.TagCount);
            int other = _kwRng.Range(0, KeywordDef.TagCount - 1);
            if (other >= (int)main) other++;
            var tags = new KeywordTag?[] { main, (KeywordTag)other, null };
            var offer = new List<Item>();
            for (int i = 0; i < Balance.ChestOfferSize && i < tags.Length; i++)
                offer.Add(ItemGen.GenerateKeyworded(_kwRng, _kwRng, S.NextItemId++, zone, Luck + Balance.ChestLuck + CampScoutLuck, null, tags[i],
                    i == 0 && MainTag().HasValue ? Balance.ChestMainTagKeywords : 0)); // the "keep building" card: 2 of your tag
            if (offer.Count >= 3) MaybeRatCard(offer, 2); // F2: the "any tag" card is sometimes a rat
            // shuffle so "the main tag" isn't always the left card
            for (int i = offer.Count - 1; i > 0; i--) { int j = _kwRng.Range(0, i + 1); var t = offer[i]; offer[i] = offer[j]; offer[j] = t; }
            return offer;
        }
    }
}
