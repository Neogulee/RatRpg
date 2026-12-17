using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>A personality quirk (F1, notes/roster.md). Append only: the number is saved.</summary>
    public enum MemberTrait
    {
        None = 0,
        Glutton = 1,    // 먹보: heals received x2 (cheese, herbs)
        Curious = 2,    // 호기심: training (level-ups) costs less
        Diligent = 3,   // 부지런: camp jobs +50% (F3)
        Timid = 4,      // 겁쟁이: takes less damage in the back row (F3; until rows exist: always a little less)
        Brave = 5,      // 용감: more damage while at full-ish health
        Lucky = 6,      // 행운: better item luck while in the party
        Stubborn = 7,   // 고집쟁이: more max HP
        Nimble = 8,     // 날쌘: attacks a little faster
    }

    /// <summary>
    /// One rat of the burrow family: a class, a name, star grade, a quirk and a loot tag. Level lives here (not on the
    /// class slot), so swapping members moves their training with them.
    /// </summary>
    public sealed class Member
    {
        public long Id;
        public HeroClass Class;
        public int NameIndex = -1;       // into Loc "rat_name_N"; -1 = the class's own name (converted heroes)
        public int Stars = 3;            // 1..5, base power x MemberDef.StarMult
        public MemberTrait Trait;
        public KeywordTag? Tag;          // counts +1 toward that tag's synergy while in the party
        public int Level;                // this run's training (0 = not hired)
        public int Look;                 // appearance seed for C's combinations (head/hair/clothes palette)
        public CampJob Job;              // F3: work while not on the expedition

        public Member Clone() { return (Member)MemberwiseClone(); }
    }

    public static class MemberDef
    {
        public const int MaxStars = 5;
        public static readonly int TraitCount = Enum.GetValues(typeof(MemberTrait)).Length; // incl. None

        /// <summary>Base power multiplier of a star grade (3 stars = 1.0 so converted heroes don't change).</summary>
        public static double StarMult(int stars) { return 1 + Balance.MemberStarStep * (Math.Max(1, Math.Min(MaxStars, stars)) - 3); }

        public static string TraitLocKey(MemberTrait t) { return "trait_" + (int)t; }
        public static string TraitDescLocKey(MemberTrait t) { return "traitd_" + (int)t; }
        public static string NameLocKey(int i) { return "rat_name_" + i; }

        /// <summary>How many rat names the text tables have (C can grow the list: keys rat_name_0..N-1).</summary>
        public static int NameCount
        {
            get { int n = 0; while (n < 500 && Loc.Get(NameLocKey(n)) != NameLocKey(n)) n++; return n; }
        }

        /// <summary>Display name: the founding four keep theirs ("굴착병 도토"), others are "class + name".</summary>
        public static string NameOf(Member m)
        {
            if (m.NameIndex < 0) return Loc.HeroName(m.Class);
            string k = NameLocKey(m.NameIndex), v = Loc.Get(k);
            if (v == k) v = "#" + (m.NameIndex + 1);
            return Loc.F("member_name_fmt", Loc.Get("class_" + (int)m.Class), v);
        }
    }
}
