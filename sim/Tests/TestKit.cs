using System;
using System.Collections.Generic;
using System.Text;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// Shared helpers of the 12-25 test additions (fuzz, save round trips, boundaries, event contracts):
    /// ready-made game states, the state invariants every one of those tests leans on, and a random player.
    /// </summary>
    internal static class Kit
    {
        // ------------------------------------------------------------------ states

        /// <summary>A game played by the bots for <paramref name="seconds"/> (gold and ore spent every 5 s).</summary>
        public static Game Played(ulong seed, double seconds, bool combatEvents = false, double dt = 0.1)
        {
            var g = Game.NewGame(seed);
            g.RecordCombatEvents = combatEvents;
            double t = 0, next = 0;
            while (t < seconds)
            {
                g.Tick(dt); t += dt;
                if (t >= next) { next = t + 5; AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); }
                g.Events.Clear();
            }
            return g;
        }

        /// <summary>Everyone hired at <paramref name="level"/> standing at <paramref name="stage"/> (records follow, so a save of it is clean).</summary>
        public static Game Mighty(ulong seed, int stage, int level, double acorns = 0)
        {
            var g = Game.NewGame(seed);
            g.RecordCombatEvents = false;
            g.S.Stage = g.S.MaxStage = stage;
            g.S.BestStageEver = Math.Max(g.S.BestStageEver, stage);
            for (int i = 0; i < HeroDef.Count; i++) { g.S.HeroLevels[i] = level; g.S.BestHeroLevels[i] = level; }
            g.S.HeroesEverHired = 0xF;
            g.S.Acorns = acorns; g.S.TotalAcornsEarned = acorns;
            g.S.EnsureFamily();
            g.RefreshHeroStats(true);
            g.ResetCombat();
            return g;
        }

        /// <summary>The start of a run several migrations in: board, traditions, auto-migration and auto-skills are open.</summary>
        public static Game Veteran(ulong seed, int prestiges = 7, int bestStage = 300)
        {
            var st = new GameState { RngState = seed, Prestiges = prestiges, Acorns = 5000, TotalAcornsEarned = 5000, BestStageEver = bestStage, AutoMigrate = true, HeroesEverHired = 0xF };
            st.Talents[(int)TalentType.SharpTeeth] = 4;
            st.Talents[(int)TalentType.HeadStart] = 2;
            st.Sanitize();
            return new Game(st, seed) { RecordCombatEvents = false };
        }

        /// <summary>A hand-made enemy in front of the party.</summary>
        public static Unit Foe(Game g, double hp = 1e12, double atk = 1e-9, double interval = 999, bool boss = false)
        {
            var u = new Unit { Key = "beetle", SpriteKey = "beetle", Hp = hp, MaxHp = hp, Atk = atk, Interval = interval, Cooldown = interval, IsBoss = boss, SpawnId = 100000 + g.Enemies.Count };
            g.Enemies.Add(u);
            return u;
        }

        public static string Save(Game g) { g.SyncRngToState(); return SaveCodec.Serialize(g.S); }

        public static string Share(string json) { return SaveCodec.SharePrefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(json)); }

        public static int Count(Game g, GameEventType t)
        {
            int n = 0;
            foreach (var e in g.Events) if (e.Type == t) n++;
            return n;
        }

        /// <summary>Where two texts first differ, with a little context (for save comparisons).</summary>
        public static string FirstDiff(string a, string b)
        {
            int n = Math.Min(a.Length, b.Length), i = 0;
            while (i < n && a[i] == b[i]) i++;
            if (i == n && a.Length == b.Length) return "(same)";
            int from = Math.Max(0, i - 60);
            return "at " + i + ": <" + a.Substring(from, Math.Min(a.Length - from, 120)) + "> vs <" + b.Substring(from, Math.Min(b.Length - from, 120)) + ">";
        }

        public static string RepoRoot()
        {
            var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "RatRpg", "Assets", "Scripts", "Core"))) dir = dir.Parent;
            return dir == null ? null : dir.FullName;
        }

        // ------------------------------------------------------------------ invariants

        private static bool Bad(double v) { return double.IsNaN(v) || double.IsInfinity(v) || v < 0; }

        /// <summary>
        /// What must hold after any sequence of public actions and ticks: money, health and levels are real numbers,
        /// and the party, the burrow family and the gear point at each other consistently. Null = fine.
        /// </summary>
        public static string Check(Game g)
        {
            var s = g.S;
            // ---- money and counters
            if (Bad(s.Gold) || s.Gold > Game.NumberCeiling) return "Gold " + s.Gold;
            if (Bad(s.Ore)) return "Ore " + s.Ore;
            if (Bad(s.Acorns)) return "Acorns " + s.Acorns;
            if (Bad(s.Relics)) return "Relics " + s.Relics;
            if (Bad(s.TotalAcornsEarned)) return "TotalAcornsEarned " + s.TotalAcornsEarned;
            if (Bad(s.RunGoldEarned)) return "RunGoldEarned " + s.RunGoldEarned;
            if (Bad(s.LifetimeGold)) return "LifetimeGold " + s.LifetimeGold;
            if (Bad(s.ChestKeys) || s.ChestKeys >= Balance.ChestKeysNeeded) return "ChestKeys " + s.ChestKeys;
            if (Bad(s.TotalKills) || Bad(s.BossKills)) return "kills " + s.TotalKills + "/" + s.BossKills;
            if (g.KillsThisStage > g.SpawnedThisStage) return "kill-twice: " + g.KillsThisStage + " kills from " + g.SpawnedThisStage + " spawns on stage " + s.Stage; // CORE-02
            if (Bad(s.PlayTime) || Bad(s.RunTime) || s.RunTime > s.PlayTime + 1e-6) return "time " + s.PlayTime + "/" + s.RunTime;
            if (Bad(s.CampOreDug)) return "CampOreDug " + s.CampOreDug;
            if (Bad(g.GoldPerSecEma)) return "GoldPerSecEma " + g.GoldPerSecEma;
            if (g.OfflineRunning || g.Offline) return "the game was left in offline mode (running " + g.OfflineRunning + ", offline " + g.Offline + ")";
            if (Bad(g.PartyDps()) || Bad(g.PartyEhp())) return "party dps/ehp " + g.PartyDps() + "/" + g.PartyEhp();
            if (Bad(g.GoldMult) || Bad(g.GlobalDmgMult)) return "multipliers " + g.GoldMult + "/" + g.GlobalDmgMult;
            if (Bad(g.PendingAcorns())) return "PendingAcorns " + g.PendingAcorns();
            // ---- progress
            if (s.Stage < 1 || s.Stage > s.MaxStage || s.MaxStage > s.BestStageEver || s.BestStageEver > GameState.MaxStageAllowed)
                return "stage order " + s.Stage + "/" + s.MaxStage + "/" + s.BestStageEver;
            if (s.Prestiges < 0 || s.FailStreak < 0) return "prestiges/failstreak " + s.Prestiges + "/" + s.FailStreak;
            // ---- heroes (every party slot: the four classes' own and the table's free seats, F3b)
            for (int i = 0; i < Game.MaxPartySlots; i++)
            {
                int lv = s.HeroLevels[i];
                if (lv < (i == 0 ? 1 : 0) || lv > GameState.MaxHeroLevel) return "hero " + i + " level " + lv;
                var u = g.Heroes[i];
                if (Bad(u.Hp)) return "hero " + i + " hp " + u.Hp;
                if (lv > 0)
                {
                    if (!(u.MaxHp > 0) || double.IsInfinity(u.MaxHp)) return "hero " + i + " max hp " + u.MaxHp;
                    if (u.Hp > u.MaxHp * (1 + 1e-9)) return "hero " + i + " hp " + u.Hp + " over max " + u.MaxHp;
                    if (!(u.Interval > 0) || double.IsInfinity(u.Interval)) return "hero " + i + " interval " + u.Interval;
                    if (Bad(g.SlotDmg(i))) return "hero " + i + " dmg " + g.SlotDmg(i);
                }
                else if (u.Hp != 0) return "unhired hero " + i + " has hp " + u.Hp;
            }
            // ---- enemies and timers
            if (g.Enemies.Count > 16) return "enemies on the field: " + g.Enemies.Count;
            foreach (var e in g.Enemies)
            {
                if (e == null) return "null enemy";
                if (double.IsNaN(e.Hp) || !(e.MaxHp > 0) || double.IsInfinity(e.MaxHp) || Bad(e.Atk)) return "enemy " + e.Key + " hp " + e.Hp + "/" + e.MaxHp + " atk " + e.Atk;
                if (e.KillCounted) return "enemy " + e.Key + " #" + e.SpawnId + " was paid out and is still on the field (one enemy dies once)";
            }
            if (double.IsNaN(g.CartTimer) || double.IsNaN(g.PupTimer) || double.IsNaN(g.RareTimer) || double.IsNaN(g.FrenzyTimer) || double.IsNaN(g.BossTimer)
                || double.IsNaN(g.SpawnTimer) || double.IsNaN(g.TransitionTimer) || double.IsNaN(g.RespawnTimer) || double.IsNaN(g.ReviveTimer)) return "a timer is NaN";
            for (int i = 0; i < GameState.SkillCount; i++)
                if (Bad(s.SkillActive[i]) || s.SkillActive[i] > Balance.SkillDuration[i] || Bad(s.SkillCooldown[i]) || s.SkillCooldown[i] > Balance.SkillCooldown[i])
                    return "skill " + i + " timers " + s.SkillActive[i] + "/" + s.SkillCooldown[i];
            // ---- meta
            for (int i = 0; i < s.Talents.Length; i++) if (s.Talents[i] < 0 || s.Talents[i] > Enums.TalentMaxLevel[i]) return "talent " + i + " = " + s.Talents[i];
            for (int i = 0; i < s.Buildings.Length; i++) if (s.Buildings[i] < 0) return "building " + i + " = " + s.Buildings[i];
            for (int i = 0; i < s.Traditions.Length; i++) if (s.Traditions[i] < -1 || s.Traditions[i] > 1) return "tradition " + i + " = " + s.Traditions[i];
            for (int i = 0; i < s.Trophies.Length; i++) if (s.Trophies[i] < 0 || s.Trophies[i] > TrophyDef.MaxTier) return "trophy " + i + " = " + s.Trophies[i];
            // ---- the burrow family
            var ids = new HashSet<long>();
            foreach (var m in s.Members)
            {
                if (m == null) return "null member";
                if (m.Id <= 0 || m.Id >= s.NextMemberId || !ids.Add(m.Id)) return "member id " + m.Id + " (next " + s.NextMemberId + ")";
                if ((int)m.Class < 0 || (int)m.Class >= HeroDef.Count) return "member class " + (int)m.Class;
                if (m.Stars < 1 || m.Stars > MemberDef.MaxStars) return "member stars " + m.Stars;
                if (m.Level < 0 || m.Level > GameState.MaxHeroLevel) return "member level " + m.Level;
                if (m.Tag.HasValue && ((int)m.Tag.Value < 0 || (int)m.Tag.Value >= KeywordDef.TagCount)) return "member tag " + (int)m.Tag.Value;
                if ((int)m.Trait < 0 || (int)m.Trait >= MemberDef.TraitCount) return "member trait " + (int)m.Trait;
                if (g.InParty(m) && m.Job != CampJob.None) return "party member " + m.Id + " still has camp job " + m.Job;
            }
            if (s.Members.Count > Balance.MemberCap) return "burrow over its cap: " + s.Members.Count;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var pm = s.MemberById(s.Party[i]);
                if (pm == null || (int)pm.Class != i) return "party slot " + i + " -> " + (pm == null ? "nobody" : "class " + (int)pm.Class);
            }
            for (int i = HeroDef.Count; i < Game.MaxPartySlots; i++)
            {
                if (i >= g.PartySlots && s.Party[i] != 0) return "locked seat " + i + " holds member " + s.Party[i];
                if (s.Party[i] == 0) { if (s.HeroLevels[i] != 0) return "empty seat " + i + " has level " + s.HeroLevels[i]; continue; }
                if (s.MemberById(s.Party[i]) == null) return "seat " + i + " holds nobody we know: " + s.Party[i];
                for (int k = 0; k < i; k++) if (s.Party[k] == s.Party[i]) return "member " + s.Party[i] + " stands in slots " + k + " and " + i;
            }
            for (int j = 1; j <= 3; j++) if (g.JobCount((CampJob)j) > Balance.CampJobMax) return "too many workers on job " + j + ": " + g.JobCount((CampJob)j);
            if (s.Nursery.Count > Balance.NurseryMax) return "nursery " + s.Nursery.Count;
            for (int i = 0; i < s.Nursery.Count; i++)
                if (Bad(s.Nursery[i]) || s.Nursery[i] > s.PlayTime + 1e-6 || (i > 0 && s.Nursery[i] < s.Nursery[i - 1])) return "nursery times out of order";
            if (s.Board.Count > Balance.BoardSize) return "board " + s.Board.Count;
            for (int i = 0; i < s.Board.Count; i++)
                for (int k = i + 1; k < s.Board.Count; k++)
                    if (s.Board[i].Class == s.Board[k].Class) return "board shows two of class " + (int)s.Board[i].Class;
            // ---- gear
            var seen = new HashSet<Item>(); var itemIds = new HashSet<long>();
            for (int i = 0; i < s.Equipped.Length; i++)
            {
                var it = s.Equipped[i];
                if (it == null) continue;
                if ((int)it.Slot != i % 3) return "equipped slot " + i + " holds a " + it.Slot;
                string err = ItemErr(s, it, seen, itemIds);
                if (err != null) return "equipped: " + err;
            }
            if (s.Inventory.Count > Balance.InventoryCap) return "bag over its cap: " + s.Inventory.Count;
            foreach (var it in s.Inventory)
            {
                if (it == null) return "null item in the bag";
                string err = ItemErr(s, it, seen, itemIds);
                if (err != null) return "bag: " + err;
            }
            if (s.HeirloomPending != null)
            {
                string err = ItemErr(s, s.HeirloomPending, seen, itemIds);
                if (err != null) return "waiting heirloom: " + err;
            }
            // a pin is the player's "leave this on": it only means something on a piece that is worn
            foreach (var it in s.Inventory) if (it.Pinned) return "bag: item #" + it.Id + " is pinned though nobody wears it";
            if (s.HeirloomPending != null && s.HeirloomPending.Pinned) return "waiting heirloom: item #" + s.HeirloomPending.Id + " is pinned though nobody wears it";
            // ---- the synergy counts the fight reads are what the party really wears and is
            var tags = new int[KeywordDef.TagCount];
            for (int h = 0; h < g.PartySlots; h++)
            {
                if (!g.SlotHired(h)) continue;
                for (int sl = 0; sl < 3; sl++)
                {
                    var it = g.SlotEquipped(h, (ItemSlot)sl);
                    if (it == null) continue;
                    foreach (var k in it.Keywords) if (k != Keyword.None) tags[(int)KeywordDef.TagOf(k)]++;
                }
                var pm = g.SlotMember(h);
                if (pm != null && pm.Tag.HasValue) tags[(int)pm.Tag.Value]++;
            }
            for (int t = 0; t < KeywordDef.TagCount; t++)
                if (tags[t] != g.TagCount((KeywordTag)t)) return "tag " + (KeywordTag)t + " count " + g.TagCount((KeywordTag)t) + " but the party carries " + tags[t];
            return null;
        }

        private static string ItemErr(GameState s, Item it, HashSet<Item> seen, HashSet<long> ids)
        {
            if (!seen.Add(it)) return "item #" + it.Id + " is held twice";
            if (!ids.Add(it.Id)) return "two items share id " + it.Id;
            if (it.Id <= 0 || it.Id >= s.NextItemId) return "item id " + it.Id + " (next " + s.NextItemId + ")";
            if ((int)it.Rarity < 0 || (int)it.Rarity > 4 || (int)it.Slot < 0 || (int)it.Slot > 2) return "item #" + it.Id + " rarity/slot " + (int)it.Rarity + "/" + (int)it.Slot;
            if (it.Zone < 1 || Bad(it.MainPct)) return "item #" + it.Id + " zone " + it.Zone + " main " + it.MainPct;
            foreach (var a in it.Affixes) if (Bad(a.Value) || (int)a.Type < 0 || (int)a.Type > 5) return "item #" + it.Id + " option " + a.Type + " " + a.Value;
            if (it.Keywords.Count > 3) return "item #" + it.Id + " has " + it.Keywords.Count + " keywords";
            for (int i = 0; i < it.Keywords.Count; i++)
                for (int k = i + 1; k < it.Keywords.Count; k++)
                    if (it.Keywords[i] == it.Keywords[k]) return "item #" + it.Id + " repeats keyword " + it.Keywords[i];
            return null;
        }

        /// <summary>
        /// Stricter promises (each one labelled "name: detail"): the heirloom mark points at an item the party still has,
        /// the cached hero stats are what the formulas say now, and a stage never counts more kills than it spawned.
        /// </summary>
        public static string CheckStrict(Game g)
        {
            var l = StrictErrors(g);
            return l.Count == 0 ? null : l[0];
        }

        /// <summary>Every stricter promise broken right now (see <see cref="CheckStrict"/>), each as "name: detail".</summary>
        public static List<string> StrictErrors(Game g)
        {
            var l = new List<string>();
            var s = g.S;
            if (s.HeirloomId != 0 && g.Heirloom == null) l.Add("heirloom-lost: marked item #" + s.HeirloomId + " is neither worn nor in the bag");
            for (int i = 0; i < g.PartySlots; i++)
            {
                if (!g.SlotHired(i)) continue;
                var u = g.Heroes[i];
                double hp = g.SlotMaxHp(i), iv = g.SlotInterval(i);
                if (Math.Abs(u.MaxHp - hp) > 1e-9 * Math.Max(1, hp)) { l.Add("stale-maxhp: hero " + i + " fights with " + u.MaxHp + " but the rules say " + hp); break; }
                if (Math.Abs(u.Interval - iv) > 1e-9 * Math.Max(1, iv)) { l.Add("stale-interval: hero " + i + " fights with " + u.Interval + " but the rules say " + iv); break; }
            }
            return l;
        }
    }

    /// <summary>
    /// A random player: every public action of <see cref="Game"/> with random arguments (valid and not), random waits,
    /// save/load in the middle. Deterministic for a seed; keeps the last actions so a failure names its way there.
    /// </summary>
    internal sealed class FuzzRun
    {
        public Game G;
        public readonly Rng R;
        public readonly ulong Seed;
        /// <summary>Also hand out gold, ore, acorns, items and rats (reaches deep states in a few thousand steps).</summary>
        public readonly bool Grants;
        public int Step;
        public int Reloads, Prestiges;
        /// <summary>Demand that the save of the running game is byte-identical to what loading it gives (the rule since 12-25).</summary>
        public bool StrictSaves = true;
        private readonly string[] _log = new string[40];
        private int _n;

        public FuzzRun(Game g, ulong seed, bool grants)
        {
            G = g; Seed = seed; Grants = grants;
            R = new Rng(seed * 7919UL + 13UL);
        }

        /// <summary>Called right after the action, before the wait (a wait can heal what an action left stale).</summary>
        public Action<FuzzRun> Probe;
        /// <summary>The most recent action ("migrate+", "release7-", ...).</summary>
        public string Last = "";

        private void Note(string s) { Last = s; _log[_n % _log.Length] = Step + ":" + s; _n++; }

        /// <summary>The last actions, oldest first ("step:action+" = it took effect, "-" = refused).</summary>
        public string Tail()
        {
            var sb = new StringBuilder();
            for (int i = Math.Max(0, _n - _log.Length); i < _n; i++) sb.Append(_log[i % _log.Length]).Append(' ');
            return sb.ToString();
        }

        private HeroClass Hero() { return (HeroClass)R.Range(0, HeroDef.Count); }

        private Item AnyItem()
        {
            var l = new List<Item>();
            foreach (var it in G.S.Equipped) if (it != null) l.Add(it);
            l.AddRange(G.S.Inventory);
            return l.Count == 0 ? null : l[R.Range(0, l.Count)];
        }

        private Member AnyMember() { return G.S.Members.Count == 0 ? null : G.S.Members[R.Range(0, G.S.Members.Count)]; }

        private static string Ok(bool b) { return b ? "+" : "-"; }

        /// <summary>One random action, then a random wait.</summary>
        public void StepOnce()
        {
            Step++;
            Act();
            if (Probe != null) Probe(this);
            int n = R.Range(0, 14);
            double dt = R.Chance(0.8) ? 0.1 : R.Chance(0.5) ? 0.25 : 0.05;
            for (int i = 0; i < n; i++) G.Tick(dt);
            if (R.Chance(0.004))
            {
                double big = R.Chance(0.5) ? 1 : R.Chance(0.5) ? 60 : 3600;
                G.Tick(big);
                Note("tick" + big);
            }
        }

        private void Act()
        {
            var g = G; var s = g.S;
            if (R.Chance(0.15)) { ActSeats(); return; }
            switch (R.Range(0, Grants ? 35 : 29))
            {
                case 0: { var h = Hero(); Note("lv" + (int)h + Ok(g.LevelUp(h))); break; }
                case 1: { var h = Hero(); int n = R.Range(1, 60); Note("lvN" + (int)h + "x" + g.LevelUpMany(h, n)); break; }
                case 2: { int b = R.Range(0, Enums.BuildingCount); Note("build" + b + Ok(g.BuyBuilding((BuildingType)b))); break; }
                case 3: { int t = R.Range(0, Enums.TalentCount); Note("talent" + t + Ok(g.BuyTalent((TalentType)t))); break; }
                case 4: { bool ok = g.Prestige(); if (ok) Prestiges++; Note("migrate" + Ok(ok)); break; }
                case 5: Note("cart" + Ok(g.ClickCart())); break;
                case 6: Note("pup" + Ok(g.ClickPup())); break;
                case 7: { int i = R.Range(-1, 3); Note("skill" + i + Ok(g.UseSkill(i))); break; }
                case 8: { bool p = R.Chance(0.7); g.SetPush(p); Note("push" + (p ? 1 : 0)); break; }
                case 9: { int tier = R.Range(0, 3), c = R.Range(-1, 3); Note("trad" + tier + "/" + c + Ok(g.ChooseTradition(tier, c))); break; }
                case 10:
                {
                    var h = Hero();
                    if (s.Inventory.Count == 0 || !s.IsHired(h)) { Note("equip-"); break; }
                    var it = s.Inventory[R.Range(0, s.Inventory.Count)];
                    g.Equip(h, it);
                    Note("equip" + (int)h + "#" + it.Id);
                    break;
                }
                case 11:
                {
                    if (s.Inventory.Count == 0) { Note("salvage-"); break; }
                    var it = s.Inventory[R.Range(0, s.Inventory.Count)];
                    g.SalvageFromInventory(it);
                    Note("salvage#" + it.Id);
                    break;
                }
                case 12: { var it = AnyItem(); Note("refit" + (it == null ? "0" : "#" + it.Id) + Ok(g.Refit(it))); break; }
                case 13: { var it = AnyItem(); int i = R.Range(-1, 4); Note("reroll" + (it == null ? "0" : "#" + it.Id) + "/" + i + Ok(g.Reroll(it, i))); break; }
                case 14: { var it = R.Chance(0.2) ? null : AnyItem(); Note("heirloom" + (it == null ? "0" : "#" + it.Id) + Ok(g.SetHeirloom(it))); break; }
                case 15: { KeywordTag? t = R.Chance(0.3) ? (KeywordTag?)null : (KeywordTag)R.Range(0, KeywordDef.TagCount); g.SetFocusTag(t); Note("focus" + (t.HasValue ? ((int)t.Value).ToString() : "x")); break; }
                case 16: { var m = AnyMember(); Note("assign" + (m == null ? 0 : m.Id) + Ok(g.AssignMember(m))); break; }
                case 17: { var m = AnyMember(); Note("release" + (m == null ? 0 : m.Id) + Ok(g.ReleaseMember(m))); break; }
                case 18: { var a = AnyMember(); var b = AnyMember(); Note("merge" + (a == null ? 0 : a.Id) + "," + (b == null ? 0 : b.Id) + Ok(g.Merge(a, b))); break; }
                case 19: { var m = AnyMember(); var j = (CampJob)R.Range(0, 4); Note("job" + (m == null ? 0 : m.Id) + "/" + (int)j + Ok(g.AssignJob(m, j))); break; }
                case 20: { var h = Hero(); bool back = R.Chance(0.5); g.SetBackRow(h, back); Note("row" + (int)h + (back ? "b" : "f")); break; }
                case 21: { int i = R.Range(-1, 4); Note("recruit" + i + Ok(g.Recruit(i) != null)); break; }
                case 22:
                {
                    int w = R.Range(0, 5);
                    if (w == 0) s.AutoLevel = !s.AutoLevel;
                    else if (w == 1) s.AutoMigrate = !s.AutoMigrate;
                    else if (w == 2) s.KeepMinRarity = R.Range((int)Rarity.Uncommon, (int)Rarity.Legendary + 1);
                    else if (w == 3) s.HeroAutoWeights[R.Range(0, HeroDef.Count)] = R.Range(0, 3);
                    else s.Language = s.Language == "ko" ? "en" : "ko";
                    Note("set" + w);
                    break;
                }
                case 23: { int i = R.Range(0, HeroDef.Count); s.HeroHats[i] = Hats.Next(s, s.HeroHats[i]); Note("hat" + i + "=" + s.HeroHats[i]); break; }
                case 24:
                {
                    double[] secs = { 0, 5, 60, 600, -5, double.NaN };
                    double sec = secs[R.Range(0, secs.Length)];
                    if (R.Chance(0.5)) { g.SimulateOffline(sec); Note("offline" + sec); break; }
                    // the runner's way (CORE-11): in slices, the event list emptied in between as often as not
                    g.BeginOffline(sec);
                    int slices = 1;
                    while (!g.StepOffline(R.Range(1, 400))) { slices++; if (R.Chance(0.5)) g.Events.Clear(); }
                    var rep = g.EndOffline();
                    if (rep == null || rep != g.LastOffline || !(rep.Seconds >= 0) || rep.Gold < 0 || rep.Kills < 0 || rep.Migrations < 0) throw new AssertFailed("the report of a sliced absence of " + sec + " s is off");
                    Note("offline" + sec + "/" + slices);
                    break;
                }
                case 25:
                {
                    // save, load, and play on with the loaded game. The save of the running game is, to the letter, what
                    // loading it and saving again gives (TEST-07, fixed 12-25: a load used to tighten bestLv and failStreak)
                    g.SyncRngToState();
                    string j = SaveCodec.Serialize(s);
                    var st = SaveCodec.Deserialize(j);
                    string j2 = SaveCodec.Serialize(st);
                    string j3 = SaveCodec.Serialize(SaveCodec.Deserialize(j2));
                    if (SaveCodec.Inspect(j) != SaveKind.Ok) throw new AssertFailed("the save guard calls the game's own save " + SaveCodec.Inspect(j));
                    if (j2 != j3) throw new AssertFailed("a loaded save changed by saving and loading it again " + Kit.FirstDiff(j2, j3));
                    if (StrictSaves && j != j2) throw new AssertFailed("a save changed by loading and saving it again " + Kit.FirstDiff(j, j2));
                    G = new Game(st) { RecordCombatEvents = g.RecordCombatEvents };
                    Reloads++;
                    Note("reload");
                    break;
                }
                case 26:
                {
                    int w = R.Range(0, 8);
                    if (w == 0) AutoPlayer.SpendGold(g);
                    else if (w == 1) AutoPlayer.SpendOre(g);
                    else if (w == 2) AutoPlayer.SpendAcorns(g);
                    else if (w == 3) AutoPlayer.ManageRoster(g, (AutoPlayer.RosterStrategy)R.Range(0, 4), R);
                    else if (w == 4) AutoPlayer.KeepFavorites(g, g.MainTag());
                    else if (w == 5) AutoPlayer.TidyInventory(g);
                    else if (w == 6) AutoPlayer.ChooseTraditions(g, R.Range(-1, 2));
                    else AutoPlayer.UseSkillsSmart(g);
                    Note("bot" + w);
                    break;
                }
                case 27: { for (int i = 0; i < 30; i++) g.Tick(0.1); Note("wait"); break; }
                case 28: { g.ResetCombat(); Note("resetCombat"); break; }
                // ---- grants: not player actions, they only bring the deep parts of the game within a short run's reach
                case 29: s.Gold = Math.Min(Game.NumberCeiling, s.Gold + Game.GoldPerKill(s.Stage) * Math.Pow(10, R.Range(0, 9))); Note("+gold"); break;
                case 30: s.RunGoldEarned = Math.Min(Game.NumberCeiling, s.RunGoldEarned + Balance.AcornGoldDivisor * Math.Pow(10, R.Range(0, 8))); Note("+runGold"); break;
                case 31: s.Ore += Math.Pow(10, R.Range(0, 7)); Note("+ore"); break;
                case 32: s.Acorns += Math.Pow(10, R.Range(0, 5)); Note("+acorns"); break;
                case 33:
                {
                    if (R.Chance(0.5)) { g.GainChest(s.Zone); Note("+chest"); }
                    else { var it = ItemGen.Generate(g.Rng, s.NextItemId++, s.Zone, R.Range(0, 30), R.Chance(0.3)); g.ReceiveItem(it); Note("+item#" + it.Id); }
                    break;
                }
                default:
                {
                    if (g.BurrowFull) { Note("+rat-"); break; }
                    var m = g.AddMember(Hero(), R.Range(1, 6), (MemberTrait)R.Range(0, MemberDef.TraitCount), R.Chance(0.6) ? (KeywordTag?)(KeywordTag)R.Range(0, KeywordDef.TagCount) : null);
                    Note("+rat" + m.Id);
                    break;
                }
            }
        }

        /// <summary>The table, its seats, the regulars' orders and the housekeeping switches (12-26: QA-06 hid here).</summary>
        private void ActSeats()
        {
            var g = G; var s = g.S;
            switch (R.Range(0, 9))
            {
                case 0: case 1:
                    if (Grants && R.Chance(0.5)) s.Ore += Balance.TableCost[Balance.TableCost.Length - 1];
                    Note("table" + Ok(g.UpgradeTable()));
                    break;
                case 2: case 3: { var m = AnyMember(); int to = R.Range(0, Game.MaxPartySlots); Note("place" + (m == null ? 0 : m.Id) + ">" + to + Ok(g.PlaceMember(m, to))); break; }
                case 4: { int at = R.Range(0, Game.MaxPartySlots); Note("unseat" + at + Ok(g.UnassignSlot(at))); break; }
                case 5: { int a = R.Range(0, Game.MaxPartySlots), b = R.Range(0, Game.MaxPartySlots); Note("trade" + a + "," + b + Ok(g.SwapSlots(a, b))); break; }
                case 6: { int i = R.Range(-1, 5); Note("order" + i + Ok(g.SwapOrder(i))); break; }
                case 7: { if (R.Chance(0.5)) s.AutoBuild = !s.AutoBuild; else s.AutoTalents = !s.AutoTalents; Note("house"); break; }
                default:
                {
                    int at = R.Range(0, g.PartySlots);
                    if (s.Inventory.Count > 0 && g.SlotHired(at) && R.Chance(0.5)) { var it = s.Inventory[R.Range(0, s.Inventory.Count)]; g.EquipSlot(at, it); Note("equip" + at + "#" + it.Id); }
                    else Note("lvSlot" + at + "x" + g.LevelUpManySlot(at, R.Range(1, 40)));
                    break;
                }
            }
        }

        /// <summary>The three kinds of start a seed is run from: a new game, a strong party at stage 1, a veteran's new run.</summary>
        public static FuzzRun Start(ulong seed, int variant, bool grants)
        {
            Game g;
            if (variant == 0) g = Game.NewGame(seed);
            else if (variant == 1) g = Kit.Mighty(seed, 1, 300);
            else g = Kit.Veteran(seed);
            g.RecordCombatEvents = seed % 2 == 1;
            return new FuzzRun(g, seed, grants);
        }
    }
}
