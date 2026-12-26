using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>What a rat left in the burrow does (F3). Append only: saved.</summary>
    public enum CampJob { None = 0, Ore = 1, Cook = 2, Scout = 3 }

    // Rows, camp jobs and merging (F3, notes/roster.md). Camp work only shows as numbers (no workers on the strip).
    public sealed partial class Game
    {
        // ------------------------------------------------------------------ rows

        /// <summary>Is this slot in the back row? (default: everyone front)</summary>
        public bool InBackRow(HeroClass h) { return InBackRowSlot((int)h); }
        public bool InBackRowSlot(int slot) { return S.BackRow[slot]; }

        public void SetBackRow(HeroClass h, bool back) { SetBackRowSlot((int)h, back); }
        public void SetBackRowSlot(int slot, bool back)
        {
            if (S.BackRow[slot] == back) return;
            S.BackRow[slot] = back;
            EmitHero(GameEventType.RowChanged, slot, back ? 1 : 0);
        }

        /// <summary>Who enemies swing at: the front row first (a front digger taunts — the first one standing), then the back row.</summary>
        private Unit RowTarget()
        {
            for (int i = 0; i < PartySlots; i++)
                if (Heroes[i].Class == HeroClass.Digger && S.IsHiredAt(i) && Heroes[i].Alive && !S.BackRow[i]) return Heroes[i];
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < PartySlots; i++)
                {
                    var u = Heroes[i];
                    if (S.IsHiredAt(u.Slot) && u.Alive && S.BackRow[i] == (pass == 1)) return u;
                }
            return null;
        }

        /// <summary>Damage a hero takes, by row (back row is harder to reach; timid rats love it there).</summary>
        private double RowHurtMult(Unit u)
        {
            if (!u.IsHero || !S.BackRow[u.Slot]) return 1;
            double m = 1 - Balance.BackRowHurtCut;
            if (HasTrait(u.Slot, MemberTrait.Timid)) m *= (1 - Balance.TraitTimidBackCut) / (1 - Balance.TraitTimidCut); // timid: 25% in back instead of 10%
            return m;
        }

        /// <summary>A melee digger in the back row hits softer.</summary>
        private double RowDmgMult(Unit u) { return u.IsHero && u.Class == HeroClass.Digger && S.BackRow[u.Slot] ? 1 - Balance.BackRowMeleeCut : 1; }

        // ------------------------------------------------------------------ camp jobs

        public int JobCount(CampJob j)
        {
            int n = 0;
            foreach (var m in S.Members) if (m.Job == j && !InParty(m)) n++;
            return n;
        }

        public bool CanAssignJob(Member m, CampJob j)
        {
            return m != null && S.Members.Contains(m) && !InParty(m) && (j == CampJob.None || m.Job == j || JobCount(j) < Balance.CampJobMax);
        }

        /// <summary>Give a bench rat a camp job (None = rest). Joining the expedition ends the job.</summary>
        public bool AssignJob(Member m, CampJob j)
        {
            if (!CanAssignJob(m, j)) return false;
            m.Job = j;
            RefreshHeroStats(false);
            return true;
        }

        /// <summary>A worker's output weight: stars x diligence.</summary>
        private double WorkerPower(Member m)
        {
            return MemberDef.StarMult(m.Stars) * (m.Trait == MemberTrait.Diligent ? 1 + Balance.TraitDiligentJob : 1);
        }

        private double JobPower(CampJob j)
        {
            double p = 0;
            foreach (var m in S.Members) if (m.Job == j && !InParty(m)) p += WorkerPower(m);
            return p;
        }

        /// <summary>Ore the miners dig per hour now.</summary>
        public double CampOrePerHour { get { return JobPower(CampJob.Ore) * Balance.CampOrePerHour * (1 + 0.15 * (Math.Max(1, S.Zone) - 1)); } }
        /// <summary>Party max HP bonus from the cooks (0.12 = +12%).</summary>
        public double CampCookHp { get { return Math.Min(Balance.CampCookHpCap, JobPower(CampJob.Cook) * Balance.CampCookHpPct); } }
        /// <summary>Extra chest card luck from the scouts.</summary>
        public double CampScoutLuck { get { return JobPower(CampJob.Scout) * Balance.CampScoutLuck; } }

        private void TickCamp(double dt)
        {
            double ore = CampOrePerHour;
            if (ore > 0) { GainOre(ore * dt / 3600, OreSource.Camp); S.CampOreDug += ore * dt / 3600; }
        }

        // ------------------------------------------------------------------ merging

        /// <summary>Two rats of the same class and stars become one with a star more (keeps the first's quirk, tag and name).</summary>
        public bool CanMerge(Member a, Member b)
        {
            return a != null && b != null && a != b && S.Members.Contains(a) && S.Members.Contains(b)
                && a.Class == b.Class && a.Stars == b.Stars && a.Stars < MemberDef.MaxStars && !(InParty(a) && InParty(b));
        }

        public bool Merge(Member a, Member b)
        {
            if (!CanMerge(a, b)) return false;
            if (InParty(b)) { var t = a; a = b; b = t; } // the one on the expedition stays
            a.Stars++;
            if (!a.Tag.HasValue) a.Tag = b.Tag;
            if (a.Trait == MemberTrait.None) a.Trait = b.Trait;
            a.Level = Math.Max(a.Level, b.Level);
            S.Members.Remove(b);
            RefreshHeroStats(false);
            Emit(GameEventType.MembersMerged, (int)a.Class, a.Stars, a.Id.ToString());
            return true;
        }
    }
}
