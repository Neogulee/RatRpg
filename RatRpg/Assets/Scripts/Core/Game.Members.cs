using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // The burrow family (F1, notes/roster.md). For now the expedition has one class slot per class (index = HeroClass),
    // filled by a member of that class; S.HeroLevels[class] is the live level of whoever is in the slot.
    // F3 widens this to free slots (rows, 5-6 slots, repeated classes).
    public sealed partial class Game
    {
        /// <summary>Everyone in the burrow.</summary>
        public IReadOnlyList<Member> Members { get { return S.Members; } }

        /// <summary>The member in a class slot (always exists: the founders fill empty slots).</summary>
        public Member PartyMember(HeroClass h) { return S.MemberById(S.Party[(int)h]); }

        public bool InParty(Member m) { return m != null && S.Party[(int)m.Class] == m.Id; }

        /// <summary>Members waiting in the burrow (not on the expedition).</summary>
        public List<Member> Bench()
        {
            var l = new List<Member>();
            foreach (var m in S.Members) if (!InParty(m)) l.Add(m);
            return l;
        }

        /// <summary>A member's training: live for the party, stored for the bench.</summary>
        public int LevelOf(Member m) { return InParty(m) ? S.HeroLevels[(int)m.Class] : m.Level; }

        /// <summary>
        /// Level a member arrives at: their own, or most of the slot's current level if that is higher (catch-up), so a
        /// swap never throws the run back (F4: party DPS right after a swap stays within ~20%).
        /// </summary>
        public int ArrivalLevel(Member m)
        {
            if (!S.IsHired(m.Class)) return 0; // an empty slot is still hired with gold
            int catchUp = (int)Math.Floor(S.HeroLevels[(int)m.Class] * Balance.MemberCatchUpFrac);
            return Math.Max(1, Math.Max(m.Level, catchUp));
        }

        /// <summary>Send <paramref name="m"/> on the expedition in its class slot; whoever was there returns to the burrow with their level.</summary>
        public bool AssignMember(Member m)
        {
            if (m == null || !S.Members.Contains(m) || InParty(m)) return false;
            int slot = (int)m.Class;
            var cur = PartyMember(m.Class);
            if (cur != null) cur.Level = S.HeroLevels[slot];
            int lv = ArrivalLevel(m);
            S.Party[slot] = m.Id;
            m.Job = CampJob.None; // off to the expedition
            S.HeroLevels[slot] = lv;
            m.Level = lv;
            RefreshHeroStats(false);
            Emit(GameEventType.MemberAssigned, slot, lv, m.Id.ToString());
            return true;
        }

        /// <summary>A new rat joins the burrow (F2 sources: grown pup, chest card, notice board).</summary>
        public Member AddMember(HeroClass c, int stars, MemberTrait trait, KeywordTag? tag, int nameIndex = -2, int look = -1)
        {
            var m = new Member { Id = S.NextMemberId++, Class = c, Stars = Math.Max(1, Math.Min(MemberDef.MaxStars, stars)), Trait = trait, Tag = tag };
            m.NameIndex = nameIndex >= -1 ? nameIndex : FreeName();
            m.Look = look >= 0 ? look : (int)(m.Id * 2654435761L % 100000); // look given: the face the notice board showed
            S.Members.Add(m);
            Emit(GameEventType.MemberJoined, (int)c, m.Stars, m.Id.ToString());
            return m;
        }

        /// <summary>A name nobody in the burrow has yet (-1 if the list is used up: falls back to "#n").</summary>
        private int FreeName()
        {
            int n = MemberDef.NameCount;
            var used = new HashSet<int>();
            foreach (var m in S.Members) used.Add(m.NameIndex);
            foreach (var m in S.Board) used.Add(m.NameIndex); // board rats already wear their names
            var free = new List<int>();
            for (int i = 0; i < n; i++) if (!used.Contains(i)) free.Add(i);
            if (free.Count > 0) return free[_kwRng.Range(0, free.Count)];
            int k = n; while (used.Contains(k)) k++;
            return k;
        }

        // ------------------------------------------------------------------ what a member brings (read by stats)

        private double StarMult(HeroClass h) { var m = PartyMember(h); return m == null ? 1 : MemberDef.StarMult(m.Stars); }
        private bool HasTrait(HeroClass h, MemberTrait t) { var m = PartyMember(h); return m != null && m.Trait == t; }
        private bool PartyHasTrait(MemberTrait t)
        {
            for (int i = 0; i < HeroDef.Count; i++) if (S.IsHired((HeroClass)i) && HasTrait((HeroClass)i, t)) return true;
            return false;
        }

        private double TraitDmgMult(Unit u) { return u.IsHero && u.HpFrac >= Balance.TraitBraveAt && HasTrait(u.Class, MemberTrait.Brave) ? 1 + Balance.TraitBraveDmg : 1; }
        private double TraitHurtMult(Unit u) { return u.IsHero && HasTrait(u.Class, MemberTrait.Timid) ? 1 - Balance.TraitTimidCut : 1; }
        private double TraitHealMult(Unit u) { return u.IsHero && HasTrait(u.Class, MemberTrait.Glutton) ? Balance.TraitGluttonHeal : 1; }
        private double TraitHpMult(HeroClass h) { return HasTrait(h, MemberTrait.Stubborn) ? 1 + Balance.TraitStubbornHp : 1; }
        private double TraitSpeed(HeroClass h) { return HasTrait(h, MemberTrait.Nimble) ? 1 + Balance.TraitNimbleSpeed : 1; }
        private double TraitCostMult(HeroClass h) { return HasTrait(h, MemberTrait.Curious) ? 1 - Balance.TraitCuriousDiscount : 1; }
        private double TraitLuck { get { return PartyHasTrait(MemberTrait.Lucky) ? Balance.TraitLuckyLuck : 0; } }

        /// <summary>Loot tags the party members carry (each +1 to that tag's count).</summary>
        private void AddMemberTags(int[] tagCount)
        {
            for (int i = 0; i < HeroDef.Count; i++)
            {
                if (!S.IsHired((HeroClass)i)) continue;
                var m = PartyMember((HeroClass)i);
                if (m != null && m.Tag.HasValue)
                {
                    tagCount[(int)m.Tag.Value]++;
                    _kw[i, (int)KeywordDef.Innate(m.Tag.Value)]++; // born with its tag's keyword (no extra tag count)
                }
            }
        }
    }
}
