using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // The burrow family (F1, notes/roster.md): who is in the burrow and what each rat brings. Who stands where: Game.Slots.cs.
    public sealed partial class Game
    {
        /// <summary>Everyone in the burrow.</summary>
        public IReadOnlyList<Member> Members { get { return S.Members; } }

        /// <summary>The member in a class's home slot (always exists: the founders fill empty home slots).</summary>
        public Member PartyMember(HeroClass h) { return SlotMember((int)h); }

        public bool InParty(Member m) { return SlotOf(m) >= 0; }

        /// <summary>Members waiting in the burrow (not on the expedition).</summary>
        public List<Member> Bench()
        {
            var l = new List<Member>();
            foreach (var m in S.Members) if (!InParty(m)) l.Add(m);
            return l;
        }

        /// <summary>A member's training: live for the party, stored for the bench.</summary>
        public int LevelOf(Member m) { int s = SlotOf(m); return s >= 0 ? S.HeroLevels[s] : m.Level; }

        /// <summary>Level a member arrives at in its class's home slot (see <see cref="ArrivalLevel(Member,int)"/>).</summary>
        public int ArrivalLevel(Member m) { return ArrivalLevel(m, (int)m.Class); }

        /// <summary>Send <paramref name="m"/> on the expedition in its class's home slot; whoever was there returns to the burrow with their level.</summary>
        public bool AssignMember(Member m) { return m != null && PlaceMember(m, (int)m.Class); }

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

        private double StarMult(int slot) { var m = SlotMember(slot); return m == null ? 1 : MemberDef.StarMult(m.Stars); }
        private bool HasTrait(int slot, MemberTrait t) { var m = SlotMember(slot); return m != null && m.Trait == t; }
        private bool PartyHasTrait(MemberTrait t)
        {
            for (int i = 0; i < PartySlots; i++) if (S.IsHiredAt(i) && HasTrait(i, t)) return true;
            return false;
        }

        private double TraitDmgMult(Unit u) { return u.IsHero && u.HpFrac >= Balance.TraitBraveAt && HasTrait(u.Slot, MemberTrait.Brave) ? 1 + Balance.TraitBraveDmg : 1; }
        private double TraitHurtMult(Unit u) { return u.IsHero && HasTrait(u.Slot, MemberTrait.Timid) ? 1 - Balance.TraitTimidCut : 1; }
        private double TraitHealMult(Unit u) { return u.IsHero && HasTrait(u.Slot, MemberTrait.Glutton) ? Balance.TraitGluttonHeal : 1; }
        private double TraitHpMult(int slot) { return HasTrait(slot, MemberTrait.Stubborn) ? 1 + Balance.TraitStubbornHp : 1; }
        private double TraitSpeed(int slot) { return HasTrait(slot, MemberTrait.Nimble) ? 1 + Balance.TraitNimbleSpeed : 1; }
        private double TraitCostMult(int slot) { return HasTrait(slot, MemberTrait.Curious) ? 1 - Balance.TraitCuriousDiscount : 1; }
        private double TraitLuck { get { return PartyHasTrait(MemberTrait.Lucky) ? Balance.TraitLuckyLuck : 0; } }

        /// <summary>Loot tags the party members carry (each +1 to that tag's count).</summary>
        private void AddMemberTags(int[] tagCount)
        {
            for (int i = 0; i < PartySlots; i++)
            {
                if (!S.IsHiredAt(i)) continue;
                var m = SlotMember(i);
                if (m != null && m.Tag.HasValue)
                {
                    tagCount[(int)m.Tag.Value]++;
                    _kw[i, (int)KeywordDef.Innate(m.Tag.Value)]++; // born with its tag's keyword (no extra tag count)
                }
            }
        }
    }
}
