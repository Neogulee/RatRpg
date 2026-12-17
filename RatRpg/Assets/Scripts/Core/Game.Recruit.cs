using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // Getting new rats (F2, notes/roster.md): a rescued pup grows up, a chest card can be a rat, the camp notice board.
    // All recruit dice are the keyword stream: none of this moves the fight.
    public sealed partial class Game
    {
        public bool BurrowFull { get { return S.Members.Count >= Balance.MemberCap; } }

        // ------------------------------------------------------------------ shared roll

        private Member RollRecruit(double[] starWeights, HeroClass? cls = null, ICollection<HeroClass> avoid = null)
        {
            HeroClass c;
            if (cls.HasValue) c = cls.Value;
            else
            {
                var pool = new List<HeroClass>();
                for (int i = 0; i < HeroDef.Count; i++) if (avoid == null || !avoid.Contains((HeroClass)i)) pool.Add((HeroClass)i);
                if (pool.Count == 0) for (int i = 0; i < HeroDef.Count; i++) pool.Add((HeroClass)i);
                c = pool[_kwRng.Range(0, pool.Count)];
            }
            double tot = 0; foreach (var w in starWeights) tot += w;
            double r = _kwRng.Range(0.0, tot); int stars = 1;
            for (int i = 0; i < starWeights.Length; i++) { r -= starWeights[i]; if (r <= 0) { stars = i + 1; break; } }
            var trait = _kwRng.Chance(Balance.RecruitTraitChance) ? (MemberTrait)_kwRng.Range(1, MemberDef.TraitCount) : MemberTrait.None;
            var tag = _kwRng.Chance(Balance.RecruitTagChance) ? (KeywordTag?)_kwRng.Range(0, KeywordDef.TagCount) : null;
            return new Member { Class = c, Stars = stars, Trait = trait, Tag = tag, NameIndex = FreeName() }; // named now so cards can show it
        }

        /// <summary>Let a rolled recruit into the burrow (a name is picked now). Full burrow: acorns instead.</summary>
        private Member Join(Member card)
        {
            if (BurrowFull)
            {
                double a = Math.Max(1, Math.Ceiling(Balance.RecruitFullAcornShare * Math.Max(S.Acorns, PendingAcorns())));
                S.Acorns += a;
                RefreshHeroStats(false);
                Emit(GameEventType.BurrowFull, 0, a);
                return null;
            }
            bool taken = card.NameIndex < 0 || S.Members.Exists(x => x.NameIndex == card.NameIndex);
            return AddMember(card.Class, card.Stars, card.Trait, card.Tag, taken ? -2 : card.NameIndex);
        }

        /// <summary>Send a bench rat away (makes room). Party members can't be released.</summary>
        public bool ReleaseMember(Member m)
        {
            if (m == null || InParty(m) || !S.Members.Contains(m)) return false;
            S.Members.Remove(m);
            return true;
        }

        // ------------------------------------------------------------------ 1. pups grow up

        /// <summary>Pups rescued and growing (play time of rescue each).</summary>
        public int PupsGrowing { get { return S.Nursery.Count; } }

        /// <summary>0..1 for the oldest growing pup.</summary>
        public double NextPupGrowth { get { return S.Nursery.Count == 0 ? 0 : Math.Min(1, (S.PlayTime - S.Nursery[0]) / Balance.PupGrowSeconds); } }

        private void NursePup()
        {
            if (S.Nursery.Count < Balance.NurseryMax) S.Nursery.Add(S.PlayTime);
        }

        private void TickNursery()
        {
            while (S.Nursery.Count > 0 && S.PlayTime - S.Nursery[0] >= Balance.PupGrowSeconds)
            {
                S.Nursery.RemoveAt(0);
                var m = Join(RollRecruit(Balance.PupStarWeights));
                if (m != null) Emit(GameEventType.PupGrown, (int)m.Class, m.Stars, m.Id.ToString());
            }
        }

        // ------------------------------------------------------------------ 2. chest rat cards

        /// <summary>Maybe turn the "any tag" card of an offer into a rat card (an Item with <see cref="Item.Recruit"/>).</summary>
        private void MaybeRatCard(List<Item> offer, int anyIndex)
        {
            if (S.Prestiges < Balance.RecruitUnlockPrestiges || BurrowFull || !_kwRng.Chance(Balance.ChestRatCardChance)) return;
            var card = new Item { Id = S.NextItemId++, Slot = ItemSlot.Charm, Rarity = Rarity.Rare, Zone = S.Zone, Recruit = RollRecruit(Balance.ChestStarWeights) };
            if (card.Recruit.Stars >= 5) card.Rarity = Rarity.Legendary; else if (card.Recruit.Stars >= 4) card.Rarity = Rarity.Epic;
            offer[anyIndex] = card;
        }

        // ------------------------------------------------------------------ 3. the camp notice board

        public bool BoardUnlocked { get { return S.Prestiges >= Balance.RecruitUnlockPrestiges; } }
        /// <summary>Rats on the notice board (0..BoardSize; distinct classes).</summary>
        public IReadOnlyList<Member> Board { get { return S.Board; } }
        /// <summary>Seconds of play until the board gets new rats.</summary>
        public double BoardRefreshIn { get { return Math.Max(0, S.BoardRefreshAt - S.PlayTime); } }

        public double RecruitCost(Member card)
        {
            int st = Math.Max(1, Math.Min(MemberDef.MaxStars, card.Stars));
            return Math.Max(1, Math.Ceiling(Balance.BoardAcornShare[st - 1] * Math.Max(Balance.BoardMinAcornBase, S.Acorns)));
        }

        public bool CanRecruit(int i) { return BoardUnlocked && i >= 0 && i < S.Board.Count && !BurrowFull && S.Acorns >= RecruitCost(S.Board[i]); }

        /// <summary>Hire a rat from the board with acorns.</summary>
        public Member Recruit(int i)
        {
            if (!CanRecruit(i)) return null;
            var card = S.Board[i];
            S.Acorns -= RecruitCost(card);
            S.Board.RemoveAt(i);
            var m = Join(card);
            RefreshHeroStats(false);
            return m;
        }

        private void TickBoard()
        {
            if (!BoardUnlocked || S.PlayTime < S.BoardRefreshAt) return;
            S.BoardRefreshAt = S.PlayTime + Balance.BoardRefreshSeconds;
            S.Board.Clear();
            var used = new List<HeroClass>();
            for (int i = 0; i < Balance.BoardSize; i++)
            {
                var c = RollRecruit(Balance.BoardStarWeights, null, used);
                used.Add(c.Class);
                S.Board.Add(c);
            }
            Emit(GameEventType.BoardRefreshed, S.Board.Count);
        }

        private void TickRecruit()
        {
            if (S.Nursery.Count > 0) TickNursery();
            TickBoard();
        }
    }
}
