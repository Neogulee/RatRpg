using System;

namespace RatRpg.Core
{
    /// <summary>
    /// A zone boss's temperament (12-25). Zone bosses ("elites": every zone that is not a biome's named boss) were the
    /// zone's regular creature with more hp and nothing else; since bosses became walls (Balance.BossHpAtZone) the party
    /// spends real time in front of them, so each zone's boss now fights in its own way. Which one a zone gets is fixed
    /// by the zone number (no dice: the fight's random stream is untouched).
    /// </summary>
    public enum EliteAffix
    {
        None = 0,
        Swift = 1,     // hits much more often, a little softer
        Giant = 2,     // bigger: more hp, slower and heavier hits
        Caller = 3,    // keeps calling helpers
        Thorned = 4,   // every hit on it pricks the hero who made it
        Mending = 5,   // its wounds close while it fights
        Warded = 6,    // raises a shield again and again
    }

    public static class EliteDef
    {
        public const int Count = 6;

        public static string LocKey(EliteAffix a) { return "elite_" + (int)a; }
        public static string DescLocKey(EliteAffix a) { return "elited_" + (int)a; }
        /// <summary>Art key of its small badge (PixelArt "prop_elite_<name>").</summary>
        public static string IconKey(EliteAffix a) { return "prop_elite_" + a.ToString().ToLowerInvariant(); }

        /// <summary>How many temperaments roam by this zone (they join one by one: Balance.EliteAffixZones).</summary>
        public static int Open(int zone)
        {
            int open = 0;
            for (int i = 0; i < Balance.EliteAffixZones.Length && i < Count; i++) if (zone >= Balance.EliteAffixZones[i]) open = i + 1;
            return open;
        }

        /// <summary>
        /// The temperament of this zone's boss. None for named bosses and before the first one joins. A temperament shows
        /// up first at the zone where it joins; after that zones are dealt from the open ones, never the same twice in a row.
        /// </summary>
        public static EliteAffix ForZone(int zone)
        {
            EliteAffix prev = EliteAffix.None;
            int first = Balance.EliteAffixZones.Length > 0 ? Balance.EliteAffixZones[0] : int.MaxValue;
            for (int z = Math.Max(1, first); z <= zone; z++)
            {
                EliteAffix a = Pick(z, prev);
                if (z == zone) return a;
                if (a != EliteAffix.None) prev = a;
            }
            return EliteAffix.None;
        }

        private static EliteAffix Pick(int zone, EliteAffix prev)
        {
            if (BiomeDef.IsNamedBossZone(zone)) return EliteAffix.None;
            int open = Open(zone);
            if (open == 0) return EliteAffix.None;
            if (zone == Balance.EliteAffixZones[open - 1]) return (EliteAffix)open; // the newcomer introduces itself
            if (open == 1) return (zone - Balance.EliteAffixZones[0]) % 2 == 0 ? (EliteAffix)1 : EliteAffix.None; // alone, it takes every other zone
            int h = (int)((((uint)zone * 2654435761u) >> 12) % (uint)open) + 1;
            if (open > 1 && (EliteAffix)h == prev) h = h % open + 1;
            return (EliteAffix)h;
        }
    }

    public sealed partial class Game
    {
        /// <summary>The temperament of the boss on the field (None if there is none).</summary>
        public EliteAffix BossAffixNow
        {
            get
            {
                for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].IsBoss && Enemies[i].Alive) return Enemies[i].Affix;
                return EliteAffix.None;
            }
        }

        /// <summary>Has the player ever met this temperament? (the first meeting explains it)</summary>
        public bool EliteSeen(EliteAffix a) { return a != EliteAffix.None && (S.ElitesSeen & (1 << (int)a)) != 0; }
        public int ElitesSeenCount { get { int n = 0; for (int i = 1; i <= EliteDef.Count; i++) if ((S.ElitesSeen & (1 << i)) != 0) n++; return n; } }

        /// <summary>Shapes a freshly made zone boss by its temperament. Returns the hp it should start with.</summary>
        private void ApplyEliteAffix(Unit u, int zone)
        {
            var a = EliteDef.ForZone(zone);
            u.Affix = a;
            if (a == EliteAffix.None) return;
            switch (a)
            {
                case EliteAffix.Swift: u.Interval *= Balance.EliteSwiftInterval; u.Atk *= Balance.EliteSwiftAtk; break;
                case EliteAffix.Giant: u.MaxHp *= Balance.EliteGiantHp; u.Hp = u.MaxHp; u.Atk *= Balance.EliteGiantAtk; u.Interval *= Balance.EliteGiantInterval; break;
                case EliteAffix.Caller: u.AffixTimer = Balance.EliteCallFirst; break;
                case EliteAffix.Mending: u.AffixTimer = 1; break;
                case EliteAffix.Warded: u.Trait2 = EnemyTrait.Shielder; u.ShieldTimer = Balance.EliteWardFirst; break;
            }
            bool first = !EliteSeen(a);
            S.ElitesSeen |= 1 << (int)a;
            Emit(GameEventType.EliteAppeared, (int)a, first ? 1 : 0, u.SpawnId.ToString());
        }

        /// <summary>Per-tick part of a temperament (callers, menders).</summary>
        private void TickEliteAffix(Unit e, double dt)
        {
            if (e.Affix == EliteAffix.Caller)
            {
                e.AffixTimer -= dt;
                if (e.AffixTimer > 0) return;
                e.AffixTimer = Balance.EliteCallInterval;
                int helpers = 0;
                for (int k = 0; k < Enemies.Count; k++) if (Enemies[k].IsMinion && !Enemies[k].Rare && Enemies[k].Alive) helpers++;
                if (helpers >= Balance.EliteCallMax) return;
                SpawnMinion(e);
                Emit(GameEventType.BossSummoned, 0, e.Summoned ? 1 : 0, e.Key); // V = 1: not its first call (no toast again)
                e.Summoned = true;
            }
            else if (e.Affix == EliteAffix.Mending)
            {
                e.AffixTimer -= dt;
                if (e.AffixTimer > 0) return;
                e.AffixTimer += 1;
                if (e.Hp >= e.MaxHp) return;
                double heal = Math.Min(e.MaxHp - e.Hp, e.MaxHp * Balance.EliteMendPctPerSec * (e.BurnTimer > 0 ? 1 - Balance.EliteMendBurnCut : 1));
                e.Hp += heal;
                EmitCombat(GameEventType.BossMended, 0, heal, e.SpawnId.ToString());
            }
        }

        /// <summary>A thorned boss pricks whoever lands a hit (a share of that hero's own max hp; stone and guards soften it).</summary>
        private void EliteThorns(Unit attacker, Unit target)
        {
            if (target.Affix != EliteAffix.Thorned || !attacker.IsHero || !attacker.Alive) return;
            double dmg = KwHeroHurt(attacker, null, attacker.MaxHp * Balance.EliteThornPct);
            if (dmg <= 0) return;
            // a prick never lands the killing blow by itself: thorns wear a hero down, the boss's own hits finish it
            attacker.Hp = Math.Max(attacker.MaxHp * 0.01, attacker.Hp - dmg);
            EmitCombat(GameEventType.HeroHurt, (int)attacker.Class, dmg, target.SpawnId.ToString());
        }
    }
}
