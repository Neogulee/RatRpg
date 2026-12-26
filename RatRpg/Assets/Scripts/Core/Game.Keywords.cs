using System;

namespace RatRpg.Core
{
    // Keyword options and tag synergies (L1, notes/loot.md). Numbers live in Balance; keyword dice use their own
    // stream (_kwRng) so a party without keywords fights exactly as before.
    public sealed partial class Game
    {
        private readonly int[,] _kw = new int[GameState.MaxPartySlots, 32];     // [slot, keyword] copies equipped
        private readonly int[] _tagCount = new int[KeywordDef.TagCount];
        private bool _anyKeyword;

        /// <summary>How many equipped keywords of this tag the hired party has.</summary>
        public int TagCount(KeywordTag t) { return _tagCount[(int)t]; }
        /// <summary>Synergy tier of a tag (0 = none, 1..3 at 2/4/6).</summary>
        public int TagTier(KeywordTag t) { return KeywordDef.Tier(_tagCount[(int)t]); }
        /// <summary>Copies of a keyword the hero wears.</summary>
        public int KeywordCount(HeroClass h, Keyword k) { return SlotKeywordCount((int)h, k); }
        public int SlotKeywordCount(int slot, Keyword k) { return _kw[slot, (int)k]; }

        /// <summary>Tag count if <paramref name="it"/> replaced what <paramref name="h"/> wears in its slot (for "3→4: spread on" previews).</summary>
        public int TagCountIf(KeywordTag t, HeroClass h, Item it) { return TagCountIfSlot(t, (int)h, it); }
        public int TagCountIfSlot(KeywordTag t, int slot, Item it)
        {
            int n = _tagCount[(int)t];
            var cur = S.IsHiredAt(slot) ? S.GetEquippedAt(slot, it.Slot) : null;
            if (cur != null) foreach (var k in cur.Keywords) if (KeywordDef.TagOf(k) == t) n--;
            foreach (var k in it.Keywords) if (KeywordDef.TagOf(k) == t) n++;
            return n;
        }

        /// <summary>
        /// The build's tag count: what every home slot wears whether or not its hero is hired yet in this run, plus the free seats
        /// someone sits in, plus their tags. In a fight <see cref="TagCount"/> counts (only who is there); this one is what the
        /// party will have again once everybody is back, so choices about gear go by it (QA2-01: right after a migration the
        /// keeper is alone, the fight's tiers read 0, and auto-equip traded the build away).
        /// </summary>
        public int BuildTagCount(KeywordTag t)
        {
            int n = 0;
            for (int i = 0; i < PartySlots; i++)
            {
                if (SlotEmpty(i)) continue;
                for (int part = 0; part < 3; part++) n += TagsOn(S.GetEquippedAt(i, (ItemSlot)part), t);
                var m = SlotMember(i);
                if (m != null && m.Tag == t) n++;
            }
            return n;
        }
        public int BuildTagTier(KeywordTag t) { return KeywordDef.Tier(BuildTagCount(t)); }

        private static int TagsOn(Item it, KeywordTag t)
        {
            int n = 0;
            if (it != null) foreach (var k in it.Keywords) if (k != Keyword.None && KeywordDef.TagOf(k) == t) n++;
            return n;
        }

        private readonly int[] _tierWas = new int[KeywordDef.TagCount];
        private bool _kwSeen; // the first refresh (new game / load) is not news

        private void RefreshKeywords()
        {
            Array.Clear(_kw, 0, _kw.Length);
            Array.Clear(_tagCount, 0, _tagCount.Length);
            _anyKeyword = false;
            for (int i = 0; i < PartySlots; i++)
            {
                if (!S.IsHiredAt(i)) continue;
                for (int part = 0; part < 3; part++)
                {
                    var it = S.GetEquippedAt(i, (ItemSlot)part);
                    if (it == null) continue;
                    foreach (var k in it.Keywords)
                    {
                        if (k == Keyword.None) continue;
                        _kw[i, (int)k]++;
                        _tagCount[(int)KeywordDef.TagOf(k)]++;
                        _anyKeyword = true;
                    }
                }
            }
            AddMemberTags(_tagCount); // members' own tags (F1)
            for (int t = 0; t < KeywordDef.TagCount; t++) if (_tagCount[t] > 0) _anyKeyword = true;
            for (int t = 0; t < KeywordDef.TagCount; t++)
            {
                int tier = BuildTagTier((KeywordTag)t); // the build's: the same pieces are no news when their heroes are hired again (QA2-14)
                if (_kwSeen && tier > _tierWas[t]) Emit(GameEventType.SynergyTierUp, t, tier);
                _tierWas[t] = tier;
            }
            _kwSeen = true;
        }

        /// <summary>Strength of a keyword's effect on a hero: copies x its tag's synergy multiplier.</summary>
        private double Kw(Unit u, Keyword k)
        {
            if (!_anyKeyword || u == null || !u.IsHero) return 0;
            int n = _kw[u.Slot, (int)k];
            if (n == 0) return 0;
            var tag = KeywordDef.TagOf(k);
            var m = SlotMember(u.Slot);
            double specialist = m != null && m.Tag == tag ? Balance.MemberTagSpecialist : 1; // F4: a rat of that tag wields it better
            return n * Balance.SynergyTagMult[TagTier(tag)] * specialist;
        }

        private double KwHeroCount(Keyword k)
        {
            double s = 0;
            for (int i = 0; i < PartySlots; i++) if (S.IsHiredAt(i) && Heroes[i].Alive) s += Kw(Heroes[i], k);
            return s;
        }

        // ---------------------------------------------------------- party-wide tier effects (read by stats)

        /// <summary>Heals of every kind (herbs, cheese) x this.</summary>
        public double HealMult { get { return 1 + Balance.CheeseTierHealMult * TagTier(KeywordTag.Cheese); } }
        private double SwarmHaste { get { return TagTier(KeywordTag.Swarm) >= 3 ? 1 + Balance.SwarmHasteTier3 : 1; } }
        private double TreasureGoldMult { get { return TagTier(KeywordTag.Treasure) >= 2 ? 1 + Balance.TreasureGoldTier2 : 1; } }
        private double TreasureDropMult { get { return TagTier(KeywordTag.Treasure) >= 3 ? 1 + Balance.TreasureDropTier3 : 1; } }
        /// <summary>Boss time limit, longer with a hunting party.</summary>
        public double BossTimeLimitNow { get { return Balance.BossTimeLimit * (TagTier(KeywordTag.Hunt) >= 2 ? 1 + Balance.HuntTimerTier2 : 1) + TrophyBossSeconds; } }

        // ---------------------------------------------------------- hooks

        /// <summary>Damage multiplier from keywords for a hero hit (before armor/shields).</summary>
        private double KwDamageMult(Unit attacker, Unit target)
        {
            if (!_anyKeyword || !attacker.IsHero) return 1;
            double m = 1;
            if (target.IsBoss) m *= (1 + Balance.HuntBossPct * KwHeroCount(Keyword.HuntBoss)) * (TagTier(KeywordTag.Hunt) >= 3 ? 1 + Balance.HuntBossTier3 : 1);
            if (target.IsMinion || (target.Key != null && target.Key.StartsWith("elite:"))) m *= 1 + Balance.HuntElitePct * KwHeroCount(Keyword.HuntElite);
            if (target.HpFrac < Balance.HuntExecuteAt) m *= 1 + Balance.HuntExecutePct * KwHeroCount(Keyword.HuntExecute);
            double pack = Kw(attacker, Keyword.SwarmPack);
            if (pack > 0)
            {
                int others = 0;
                for (int i = 0; i < PartySlots; i++) if (Heroes[i] != attacker && S.IsHiredAt(i) && Heroes[i].Alive) others++;
                m *= 1 + Balance.SwarmPackPct * pack * others;
            }
            if (attacker.TreasureCharge > 0) { m *= 1 + attacker.TreasureCharge; attacker.TreasureCharge = 0; }
            if (attacker.StoneScales > 0) m *= 1 + Balance.StoneFistPct * attacker.StoneScales; // stone fist
            int ct = TagTier(KeywordTag.Cheese);
            if (ct > 0 && attacker.HpFrac >= Balance.CheeseWellFedAt) m *= 1 + Balance.CheeseWellFedDmg[ct]; // well fed
            return m;
        }

        /// <summary>After a hero's main hit landed (not chains, not follow-ups).</summary>
        private void KwAfterHit(Unit attacker, Unit target, double dealt, bool crit)
        {
            if (!_anyKeyword || !attacker.IsHero) return;
            bool burn = false;
            if (Kw(attacker, Keyword.EmberEveryThird) > 0 && attacker.AttackCount % 3 == 0) burn = true;
            if (crit && Kw(attacker, Keyword.EmberOnCrit) > 0) burn = true;
            if (!target.Kindled && Kw(attacker, Keyword.EmberKindling) > 0) { burn = true; }
            target.Kindled = true;
            if (burn && target.Alive)
            {
                double strength = Math.Max(Kw(attacker, Keyword.EmberEveryThird), Math.Max(Kw(attacker, Keyword.EmberOnCrit), Kw(attacker, Keyword.EmberKindling)));
                double dps = dealt * Balance.BurnFraction * strength / Balance.BurnDuration;
                Ignite(target, dps);
                if (TagTier(KeywordTag.Ember) >= 2)
                    for (int i = 0; i < Enemies.Count; i++)
                    {
                        var o = Enemies[i];
                        if (o != target && o.Alive) { Ignite(o, dps * Balance.EmberSpreadFraction); break; }
                    }
            }
            // swarm: allies with Follow sometimes strike too (follow-ups don't trigger more follow-ups)
            if (!_inFollowUp)
            {
                for (int i = 0; i < PartySlots; i++)
                {
                    var o = Heroes[i];
                    if (o == attacker || !S.IsHiredAt(o.Slot) || !o.Alive) continue;
                    double f = Kw(o, Keyword.SwarmFollow);
                    if (f <= 0) continue;
                    double chance = Math.Min(0.9, Balance.SwarmFollowChance * f + (TagTier(KeywordTag.Swarm) >= 2 ? Balance.SwarmFollowBonusTier2 : 0));
                    if (!_kwRng.Chance(chance)) continue;
                    var t = FrontEnemy();
                    if (t == null) break;
                    _inFollowUp = true;
                    HitEnemy(o, t, SlotDmg(o.Slot) * Balance.SwarmFollowDmg, false);
                    _inFollowUp = false;
                }
            }
        }
        private bool _inFollowUp;

        private void Ignite(Unit e, double dps)
        {
            if (dps <= 0 || double.IsNaN(dps)) return;
            e.BurnDps = Math.Max(e.BurnDps, dps);
            e.BurnTimer = Balance.BurnDuration;
            EmitCombat(GameEventType.EnemyBurning, 0, dps, e.SpawnId.ToString());
        }

        private void TickBurns(double dt)
        {
            if (!_anyKeyword) return;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e.BurnTimer <= 0 || !e.Alive) continue;
                double step = Math.Min(dt, e.BurnTimer);
                e.BurnTimer -= dt;
                e.Hp -= e.BurnDps * step;
                if (e.BurnTimer <= 0) e.BurnDps = 0;
                if (!e.Alive) OnEnemyKilled(e, null);
            }
        }

        /// <summary>On a kill: cheese, treasure, swarm rally, ember blast.</summary>
        private void KwOnKill(Unit e, Unit killer, ref double gold)
        {
            if (!_anyKeyword) return;
            if (e.BurnTimer > 0 && TagTier(KeywordTag.Ember) >= 3)
            {
                double blast = e.MaxHp * Balance.EmberBlastPctMaxHp;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var o = Enemies[i];
                    if (o == e || !o.Alive) continue;
                    o.Hp -= blast;
                    if (!o.Alive) OnEnemyKilled(o, null);
                }
            }
            if (TagTier(KeywordTag.Cheese) >= 3) HealParty(Balance.CheeseFeastPct);
            if (killer == null || !killer.IsHero) return;
            double c = Kw(killer, Keyword.CheeseOnKill);
            if (c > 0)
            {
                var low = LowestHero();
                if (low != null) Heal(low, low.MaxHp * Balance.CheeseKillHealPct * c);
            }
            gold *= 1 + Balance.TreasureGoldPct * Kw(killer, Keyword.TreasureGold);
            double ch = Kw(killer, Keyword.TreasureCharge);
            if (ch > 0) killer.TreasureCharge = Balance.TreasureChargePct * ch;
            double ore = Kw(killer, Keyword.TreasureOre);
            if (ore > 0 && _kwRng.Chance(Math.Min(0.9, Balance.TreasureOreChance * ore))) GainOre(Math.Max(1, Math.Floor(S.Zone / 3.0)), OreSource.Kills);
            for (int i = 0; i < PartySlots; i++)
            {
                var o = Heroes[i];
                if (o == killer || !S.IsHiredAt(o.Slot) || !o.Alive) continue;
                double r = Kw(o, Keyword.SwarmRally);
                if (r > 0) o.Cooldown -= o.Interval * Math.Min(0.9, Balance.SwarmRallyCut * r);
            }
        }

        /// <summary>Damage a hero is about to take, after stone effects. Also grows scales / spends the guard.</summary>
        private double KwHeroHurt(Unit hero, Unit attacker, double dmg)
        {
            if (!_anyKeyword) return dmg;
            if (TagTier(KeywordTag.Stone) >= 2) dmg *= 1 - Balance.StoneWallPct;
            if (!hero.GuardUsed && Kw(hero, Keyword.StoneGuard) > 0) { hero.GuardUsed = true; return 0; }
            if (hero.StoneScales > 0) dmg *= Math.Max(0.2, 1 - Balance.StoneScalePct * hero.StoneScales);
            double sc = Kw(hero, Keyword.StoneScales);
            if (sc > 0) hero.StoneScales = (int)Math.Min(Balance.StoneScaleMax * Math.Max(1, sc), hero.StoneScales + 1);
            double reflect = Balance.StoneSpikesPct * Kw(hero, Keyword.StoneSpikes) + (TagTier(KeywordTag.Stone) >= 3 ? Balance.StoneMirrorPct : 0);
            if (reflect > 0 && attacker != null && attacker.Alive)
            {
                // spiked stone strikes back with the hero's own weight (a small foe's tap would reflect next to nothing)
                attacker.Hp -= Math.Max(dmg, SlotDmg(hero.Slot)) * reflect;
                if (!attacker.Alive) OnEnemyKilled(attacker, hero);
            }
            return dmg;
        }

        /// <summary>After a hero took damage: the cheese stash.</summary>
        private void KwAfterHurt(Unit hero)
        {
            if (!_anyKeyword || !hero.Alive || hero.StashUsed) return;
            double s = Kw(hero, Keyword.CheeseStash);
            if (s > 0 && hero.HpFrac < Balance.CheeseStashAt) { hero.StashUsed = true; Heal(hero, hero.MaxHp * Math.Min(0.9, Balance.CheeseStashHealPct * s)); }
        }

        /// <summary>A stage was cleared / a new stage begins: cheese on clear, reset per-stage keyword state.</summary>
        private void KwOnStageStart(bool cleared)
        {
            for (int i = 0; i < PartySlots; i++) { var u = Heroes[i]; u.StoneScales = 0; u.GuardUsed = false; u.StashUsed = false; u.TreasureCharge = 0; }
            if (!_anyKeyword || !cleared) return;
            double c = KwHeroCount(Keyword.CheeseOnClear);
            if (c > 0) HealParty(Balance.CheeseClearHealPct * c);
        }

        private void HealParty(double pct)
        {
            for (int i = 0; i < PartySlots; i++)
            {
                var u = Heroes[i];
                if (S.IsHiredAt(u.Slot) && u.Alive) Heal(u, u.MaxHp * pct);
            }
        }

        private void Heal(Unit u, double amount)
        {
            if (!u.Alive || amount <= 0) return;
            u.Hp = Math.Min(u.MaxHp, u.Hp + amount * HealMult * TraitHealMult(u));
            if (TagTier(KeywordTag.Cheese) >= 2) { u.PoisonTimer = 0; u.PoisonDps = 0; }
        }
    }
}
