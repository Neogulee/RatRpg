using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RatRpg.Core
{
    /// <summary>What a text claiming to be a save is (<see cref="SaveCodec.Inspect"/>).</summary>
    public enum SaveKind
    {
        Damaged,   // not JSON, or JSON without what every save has
        Ok,
        Newer,     // written by a newer build: reading and saving it here would lose what this build does not know
    }

    /// <summary>Dependency-free JSON save format (Unity's JsonUtility is not available in the simulator).</summary>
    public static class SaveCodec
    {
        // ------------------------------------------------------------ public API

        public static string Serialize(GameState s)
        {
            s.EnsureFamily(); // party levels onto their members
            var o = new Dictionary<string, object>
            {
                ["v"] = s.Version,
                ["gold"] = s.Gold, ["ore"] = s.Ore, ["acorns"] = s.Acorns, ["relics"] = s.Relics, ["acornsTotal"] = s.TotalAcornsEarned,
                ["runGold"] = s.RunGoldEarned, ["lifeGold"] = s.LifetimeGold,
                ["stage"] = s.Stage, ["maxStage"] = s.MaxStage, ["best"] = s.BestStageEver, ["runFrom"] = s.RunStartStage,
                ["farming"] = s.Farming, ["farmTimer"] = Math.Max(0, s.FarmTimer), ["failStreak"] = s.FailStreak, ["wallStage"] = s.WallStage, ["wallBest"] = s.WallBestHpFrac,
                ["heroes"] = ToList(s.HeroLevels),
                ["equipped"] = EquippedToList(s.Equipped),
                ["inventory"] = ItemsToList(s.Inventory),
                ["members"] = s.Members.ConvertAll(m => (object)MemberTo(m)),
                ["nursery"] = s.Nursery.ConvertAll(t => (object)t), ["board"] = s.Board.ConvertAll(m => (object)MemberTo(m)), ["boardAt"] = s.BoardRefreshAt,
                ["party"] = new List<object>(Array.ConvertAll(s.Party, id => (object)(double)id)),
                ["nextMember"] = (double)s.NextMemberId,
                ["backRow"] = new List<object>(Array.ConvertAll(s.BackRow, b => (object)b)), ["campOre"] = s.CampOreDug,
                ["chestKeys"] = s.ChestKeys, ["chestOffer"] = ItemsToList(s.ChestOffer), ["chestsOpened"] = s.ChestsOpened,
                ["chests"] = s.ChestZones.ConvertAll(z => (object)(double)z),
                ["nextItem"] = (double)s.NextItemId,
                ["buildings"] = ToList(s.Buildings), ["table"] = s.ExpeditionTable,
                ["talents"] = ToList(s.Talents),
                ["traditions"] = ToList(s.Traditions),
                ["hats"] = ToList(s.HeroHats),
                ["ach"] = new List<object>(s.Achievements.ConvertAll(x => (object)x)),
                ["bestiary"] = BestiaryTo(s.Bestiary),
                ["kills"] = s.TotalKills, ["bossKills"] = s.BossKills, ["prestiges"] = s.Prestiges,
                ["legends"] = s.LegendariesFound, ["carts"] = s.CartsSeen, ["everHired"] = s.HeroesEverHired, ["playTime"] = s.PlayTime, ["runTime"] = s.RunTime,
                ["ending"] = s.EndingReached, ["worldEnd"] = s.WorldEndReached, ["endingTime"] = s.EndingPlayTime,
                ["fastMig"] = s.FastestMigration, ["bestMigGain"] = s.BestMigrationGain, ["fastEnd"] = s.FastestEnding, ["recStage"] = s.RecordStage, ["restarts"] = s.Restarts, ["pups"] = s.PupsRescued,
                ["autoWeights"] = new List<object>(Array.ConvertAll(s.HeroAutoWeights, x => (object)x)),
                ["skillCd"] = new List<object>(Array.ConvertAll(s.SkillCooldown, x => (object)x)),
                ["skillOn"] = new List<object>(Array.ConvertAll(s.SkillActive, x => (object)x)),
                ["legPowers"] = new List<object>(Array.ConvertAll(s.LegendaryPowers, x => (object)(double)x)),
                ["bestLv"] = new List<object>(Array.ConvertAll(s.BestHeroLevels, x => (object)(double)x)),
                ["trophies"] = new List<object>(Array.ConvertAll(s.Trophies, x => (object)(double)x)),
                ["rares"] = s.RaresCaught, ["elites"] = s.ElitesSeen, ["guest1"] = s.FirstGuestCame, ["focusTag"] = s.FocusTag, ["autoLevel"] = s.AutoLevel, ["autoPush"] = s.AutoPush, ["autoMigrate"] = s.AutoMigrate, ["keepRarity"] = s.KeepMinRarity,
                ["lang"] = s.Language, ["numStyle"] = s.NumberStyle,
                ["autoBuild"] = s.AutoBuild, ["autoTalents"] = s.AutoTalents, ["spendOffer"] = s.AutoSpendOffer,
                ["orders"] = s.Orders.ConvertAll(q => (object)new List<object> { (int)q.Kind, q.Param, q.Need, q.Progress, q.Idle }), ["stamps"] = s.OrderStamps, ["orderSwapAt"] = s.OrderSwapAt,
                ["rng"] = s.RngState.ToString(CultureInfo.InvariantCulture),
                ["saved"] = s.LastSaveUnix,
                ["tOk"] = s.TimersSaved, ["tCart"] = s.CartTimer, ["tPup"] = s.PupTimer, ["tRare"] = s.RareTimer, ["tFrenzy"] = s.FrenzyTimer, ["gps"] = s.GoldPerSecEma,
            };
            var sb = new StringBuilder();
            Write(sb, o);
            return sb.ToString();
        }

        /// <summary>
        /// Look before loading: <see cref="Deserialize"/> fills gaps with a new game's values, so "{}" would load as one.
        /// Every save since the first version has a stage, gold and hero levels. Never throws.
        /// </summary>
        public static SaveKind Inspect(string json)
        {
            try
            {
                var o = new Parser(json ?? "").ParseValue() as Dictionary<string, object>;
                if (o == null || !o.TryGetValue("stage", out var st) || !(st is double) || !o.TryGetValue("gold", out var gold) || !(gold is double)
                    || !o.TryGetValue("heroes", out var h) || !(h is List<object> levels) || levels.Count == 0) return SaveKind.Damaged;
                return I(o, "v", 1) > GameState.CurrentVersion ? SaveKind.Newer : SaveKind.Ok;
            }
            catch (Exception) { return SaveKind.Damaged; }
        }

        public static GameState Deserialize(string json)
        {
            var o = new Parser(json ?? "").ParseValue() as Dictionary<string, object>;
            if (o == null) throw new FormatException("Not a save");
            var s = new GameState();
            int savedVersion = I(o, "v", 1); // older saves: items without keywords (read as empty)
            s.Version = Math.Max(savedVersion, GameState.CurrentVersion);
            s.Gold = D(o, "gold"); s.Ore = D(o, "ore"); s.Acorns = D(o, "acorns"); s.Relics = D(o, "relics"); s.TotalAcornsEarned = D(o, "acornsTotal");
            s.RunGoldEarned = D(o, "runGold"); s.LifetimeGold = D(o, "lifeGold");
            s.Stage = Math.Max(1, I(o, "stage", 1)); s.MaxStage = Math.Max(s.Stage, I(o, "maxStage", 1));
            s.BestStageEver = Math.Max(s.MaxStage, I(o, "best", 1)); s.RunStartStage = I(o, "runFrom", 1);
            s.Farming = B(o, "farming"); s.FarmTimer = D(o, "farmTimer"); s.FailStreak = I(o, "failStreak", 0); s.WallStage = I(o, "wallStage", 0); s.WallBestHpFrac = D(o, "wallBest", 1);
            FillInts(o, "heroes", s.HeroLevels);
            if (o.TryGetValue("equipped", out var eq) && eq is List<object> el)
                for (int i = 0; i < el.Count && i < s.Equipped.Length; i++) s.Equipped[i] = el[i] == null ? null : ItemFrom((Dictionary<string, object>)el[i]);
            if (o.TryGetValue("inventory", out var inv) && inv is List<object> il)
                foreach (var x in il) if (x != null) s.Inventory.Add(ItemFrom((Dictionary<string, object>)x));
            if (o.TryGetValue("chestOffer", out var co) && co is List<object> col)
                foreach (var x in col) if (x != null && s.ChestOffer.Count < 6) s.ChestOffer.Add(ItemFrom((Dictionary<string, object>)x));
            if (o.TryGetValue("chests", out var ch) && ch is List<object> chl)
                foreach (var x in chl) if (x is double z && s.ChestZones.Count < 3) s.ChestZones.Add(Math.Max(1, (int)z));
            // up to v5 an heirloom could be waiting for its hero's hire: into the bag, first in line should the bag be full
            if (o.TryGetValue("heirloomPending", out var hp) && hp is Dictionary<string, object> hpd) s.Inventory.Insert(0, ItemFrom(hpd));
            // v3+: the burrow family. Older saves have none: EnsureFamily (in Sanitize) turns the four heroes into members.
            if (o.TryGetValue("members", out var mo) && mo is List<object> ml)
                foreach (var x in ml)
                    if (x is Dictionary<string, object> md && s.Members.Count < 500) s.Members.Add(MemberFrom(md));
            if (o.TryGetValue("nursery", out var nu) && nu is List<object> nul)
                foreach (var x in nul) if (x is double t && s.Nursery.Count < Balance.NurseryMax) s.Nursery.Add(t);
            if (o.TryGetValue("board", out var brd) && brd is List<object> bol)
                foreach (var x in bol) if (x is Dictionary<string, object> brdd && s.Board.Count < Balance.BoardSize) s.Board.Add(MemberFrom(brdd));
            s.BoardRefreshAt = D(o, "boardAt");
            if (o.TryGetValue("party", out var po) && po is List<object> pl)
                for (int i = 0; i < pl.Count && i < s.Party.Length; i++) if (pl[i] is double pid) s.Party[i] = (long)pid;
            s.NextMemberId = Math.Max(1, (long)D(o, "nextMember", 1));
            if (o.TryGetValue("backRow", out var br) && br is List<object> brl)
                for (int i = 0; i < brl.Count && i < s.BackRow.Length; i++) if (brl[i] is bool bb) s.BackRow[i] = bb;
            s.CampOreDug = D(o, "campOre");
            s.ChestKeys = D(o, "chestKeys"); s.ChestsOpened = I(o, "chestsOpened", 0);
            s.NextItemId = (long)D(o, "nextItem", 1);
            FillInts(o, "buildings", s.Buildings); s.ExpeditionTable = I(o, "table", 0);
            FillInts(o, "talents", s.Talents);
            FillInts(o, "traditions", s.Traditions);
            FillInts(o, "hats", s.HeroHats);
            if (o.TryGetValue("ach", out var ach) && ach is List<object> al) foreach (var a in al) if (a is string str) s.Achievements.Add(str);
            if (o.TryGetValue("bestiary", out var bo) && bo is Dictionary<string, object> bd)
                foreach (var kv in bd) if (kv.Value is double bv) s.Bestiary[kv.Key] = bv;
            s.TotalKills = D(o, "kills"); s.BossKills = D(o, "bossKills"); s.Prestiges = I(o, "prestiges", 0);
            s.LegendariesFound = I(o, "legends", 0); s.CartsSeen = I(o, "carts", 0); s.HeroesEverHired = I(o, "everHired", s.Prestiges > 0 ? 0xF : 0); s.PlayTime = D(o, "playTime"); s.RunTime = D(o, "runTime");
            s.EndingReached = B(o, "ending"); s.WorldEndReached = B(o, "worldEnd"); s.EndingPlayTime = D(o, "endingTime");
            s.FastestMigration = D(o, "fastMig"); s.BestMigrationGain = D(o, "bestMigGain");
            s.FastestEnding = D(o, "fastEnd"); s.RecordStage = I(o, "recStage", 0); s.Restarts = I(o, "restarts", 0); s.PupsRescued = I(o, "pups", 0);
            if (o.TryGetValue("autoWeights", out var aw) && aw is List<object> awl)
                for (int i = 0; i < awl.Count && i < s.HeroAutoWeights.Length; i++) s.HeroAutoWeights[i] = (double)awl[i];
            if (o.TryGetValue("skillCd", out var scd) && scd is List<object> scl)
                for (int i = 0; i < scl.Count && i < s.SkillCooldown.Length; i++) if (scl[i] is double d1) s.SkillCooldown[i] = d1;
            if (o.TryGetValue("skillOn", out var son) && son is List<object> sol)
                for (int i = 0; i < sol.Count && i < s.SkillActive.Length; i++) if (sol[i] is double d2) s.SkillActive[i] = d2;
            if (o.TryGetValue("legPowers", out var lp) && lp is List<object> lpl)
                for (int i = 0; i < lpl.Count && i < s.LegendaryPowers.Length; i++) if (lpl[i] is double d) s.LegendaryPowers[i] = (int)d;
            if (o.TryGetValue("bestLv", out var blv) && blv is List<object> bll)
                for (int i = 0; i < bll.Count && i < s.BestHeroLevels.Length; i++) if (bll[i] is double d3) s.BestHeroLevels[i] = (int)d3;
            if (o.TryGetValue("trophies", out var tro) && tro is List<object> trl)
                for (int i = 0; i < trl.Count && i < s.Trophies.Length; i++) { if (trl[i] is double d4) s.Trophies[i] = Math.Max(0, Math.Min(TrophyDef.MaxTier, (int)d4)); }
            else Game.SettleTrophies(s); // an older save: the bosses it has passed have left theirs
            s.FocusTag = I(o, "focusTag", -1);
            s.RaresCaught = I(o, "rares", 0); s.ElitesSeen = I(o, "elites", 0); s.FirstGuestCame = B(o, "guest1", s.Prestiges > 0 && s.Members.Count > HeroDef.Count); // old saves: a family already = no first guest
            s.AutoLevel = B(o, "autoLevel", true); s.AutoPush = B(o, "autoPush", true); s.AutoMigrate = B(o, "autoMigrate", false); s.KeepMinRarity = I(o, "keepRarity", (int)Rarity.Epic);
            s.NumberStyle = I(o, "numStyle", 0);
            s.AutoBuild = B(o, "autoBuild", false); s.AutoTalents = B(o, "autoTalents", false);
            // older saves past the unlock: off, and told once. Switched on, the first two seconds spent everything saved up so far (QA-02)
            s.AutoSpendOffer = B(o, "spendOffer", !o.ContainsKey("autoBuild") && s.Prestiges >= Balance.AutoSpendUnlockPrestiges);
            // regulars' orders (12-25). Older saves have none: the first tick fills the board
            if (o.TryGetValue("orders", out var ord) && ord is List<object> orl)
                foreach (var x in orl)
                    if (x is List<object> q && q.Count >= 5 && q[0] is double qk && q[2] is double qn && q[3] is double qp && q[4] is double qi)
                        s.Orders.Add(new Order { Kind = (OrderKind)(int)qk, Param = q[1] as string, Need = (int)qn, Progress = (int)qp, Idle = qi });
            s.OrderStamps = I(o, "stamps", 0); s.OrderSwapAt = D(o, "orderSwapAt");
            s.Language = o.TryGetValue("lang", out var l) && l is string ls ? ls : "ko";
            if (o.TryGetValue("rng", out var r) && r is string rs && ulong.TryParse(rs, NumberStyles.Integer, CultureInfo.InvariantCulture, out var rv)) s.RngState = rv;
            s.LastSaveUnix = D(o, "saved");
            s.TimersSaved = B(o, "tOk"); s.CartTimer = D(o, "tCart"); s.PupTimer = D(o, "tPup"); s.RareTimer = D(o, "tRare"); s.FrenzyTimer = D(o, "tFrenzy"); s.GoldPerSecEma = D(o, "gps");
            s.Sanitize();
            return s;
        }

        public const string SharePrefix = "RATRPG1:";

        /// <summary>One copy-pasteable line (backup / moving to another PC).</summary>
        public static string ToShareString(GameState s)
        {
            return SharePrefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(Serialize(s)));
        }

        /// <summary>Returns null when the text is not a valid exported save.</summary>
        public static GameState FromShareString(string text)
        {
            try
            {
                text = (text ?? "").Trim();
                if (!text.StartsWith(SharePrefix, StringComparison.Ordinal)) return null;
                string json = Encoding.UTF8.GetString(Convert.FromBase64String(text.Substring(SharePrefix.Length)));
                return Inspect(json) == SaveKind.Ok ? Deserialize(json) : null;
            }
            catch (Exception) { return null; } // any malformed input means "not a save"
        }

        // ------------------------------------------------------------ items

        private static List<object> EquippedToList(Item[] arr)
        {
            var l = new List<object>();
            foreach (var it in arr) l.Add(it == null ? null : ItemTo(it));
            return l;
        }

        private static List<object> ItemsToList(List<Item> items)
        {
            var l = new List<object>();
            foreach (var it in items) l.Add(ItemTo(it));
            return l;
        }

        private static Dictionary<string, object> ItemTo(Item it)
        {
            ItemGen.ReadRolls(it); // v6 writes rolls only: the numbers follow the run's zone
            var aff = new List<object>();
            foreach (var a in it.Affixes) aff.Add(new List<object> { (int)a.Type, a.Roll });
            var d = new Dictionary<string, object>
            {
                ["id"] = (double)it.Id, ["slot"] = (int)it.Slot, ["r"] = (int)it.Rarity,
                ["q"] = it.MainRoll, ["a"] = aff, ["leg"] = (int)it.Legendary, ["n"] = it.NameSeed,
            };
            if (it.Stars > 0) d["st"] = it.Stars;
            if (it.Rerolls > 0) d["rr"] = it.Rerolls;
            if (it.Recruit != null) d["rec"] = MemberTo(it.Recruit);
            if (it.Pinned) d["pin"] = true;
            if (it.Keywords.Count > 0) { var kw = new List<object>(); foreach (var k in it.Keywords) kw.Add((int)k); d["kw"] = kw; }
            return d;
        }

        private static Item ItemFrom(Dictionary<string, object> o)
        {
            var it = new Item
            {
                Id = (long)D(o, "id"), Slot = (ItemSlot)I(o, "slot", 0), Rarity = (Rarity)I(o, "r", 0), Zone = I(o, "z", 1),
                MainPct = D(o, "m"), MainRoll = D(o, "q"), Legendary = (LegendaryEffect)I(o, "leg", 0), NameSeed = I(o, "n", 0),
            };
            it.Stars = I(o, "st", 0); // v7; older gear has none
            bool rolls = o.ContainsKey("q"); // v6: [kind, roll]; before: [kind, value at zone z]
            if (o.TryGetValue("a", out var a) && a is List<object> al)
                foreach (var x in al)
                    if (x is List<object> pair && pair.Count == 2)
                        it.Affixes.Add(new Affix((AffixType)(int)(double)pair[0], rolls ? 0 : (double)pair[1], rolls ? (double)pair[1] : 0));
            it.Rerolls = Math.Max(0, I(o, "rr", 0)); it.Pinned = B(o, "pin");
            if (o.TryGetValue("rec", out var rec) && rec is Dictionary<string, object> recd) it.Recruit = MemberFrom(recd);
            // v2+: keywords. Older saves have none; unknown numbers (a newer build's keyword) are dropped, not crashed on.
            if (o.TryGetValue("kw", out var kwo) && kwo is List<object> kl)
                foreach (var x in kl)
                    if (x is double dk && dk >= 1 && dk < KeywordDef.Count && !it.Keywords.Contains((Keyword)(int)dk) && it.Keywords.Count < 3)
                        it.Keywords.Add((Keyword)(int)dk);
            return it;
        }

        private static Dictionary<string, object> BestiaryTo(Dictionary<string, double> b)
        {
            var d = new Dictionary<string, object>();
            var keys = new List<string>(b.Keys);
            keys.Sort(StringComparer.Ordinal); // stable output
            foreach (var k in keys) d[k] = b[k];
            return d;
        }

        // ------------------------------------------------------------ helpers

        private static List<object> ToList(int[] arr)
        {
            var l = new List<object>();
            foreach (var x in arr) l.Add(x);
            return l;
        }

        private static void FillInts(Dictionary<string, object> o, string k, int[] target)
        {
            if (!o.TryGetValue(k, out var v) || !(v is List<object> l)) return;
            for (int i = 0; i < l.Count && i < target.Length; i++) target[i] = (int)(double)l[i];
        }

        private static Dictionary<string, object> MemberTo(Member m)
        {
            return new Dictionary<string, object>
            {
                ["id"] = (double)m.Id, ["c"] = (int)m.Class, ["n"] = m.NameIndex, ["st"] = m.Stars, ["tr"] = (int)m.Trait,
                ["tag"] = m.Tag.HasValue ? (int)m.Tag.Value : -1, ["lv"] = m.Level, ["look"] = m.Look, ["job"] = (int)m.Job,
            };
        }

        private static Member MemberFrom(Dictionary<string, object> md)
        {
            int tag = I(md, "tag", -1);
            return new Member
            {
                Id = (long)D(md, "id"), Class = (HeroClass)I(md, "c", 0), NameIndex = I(md, "n", -1), Stars = I(md, "st", 3),
                Trait = (MemberTrait)I(md, "tr", 0), Tag = tag >= 0 ? (KeywordTag?)tag : null, Level = I(md, "lv", 0), Look = I(md, "look", 0), Job = (CampJob)I(md, "job", 0),
            };
        }

        private static double D(Dictionary<string, object> o, string k, double def = 0)
        {
            return o.TryGetValue(k, out var v) && v is double d ? d : def;
        }

        private static int I(Dictionary<string, object> o, string k, int def)
        {
            return o.TryGetValue(k, out var v) && v is double d ? (int)d : def;
        }

        private static bool B(Dictionary<string, object> o, string k, bool def = false)
        {
            return o.TryGetValue(k, out var v) && v is bool b ? b : def;
        }

        // ------------------------------------------------------------ writer

        private static void Write(StringBuilder sb, object v)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case string s: WriteString(sb, s); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case double d:
                    if (double.IsNaN(d) || double.IsInfinity(d)) sb.Append("0");
                    else sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                    break;
                case Dictionary<string, object> dict:
                {
                    sb.Append('{');
                    bool first = true;
                    foreach (var kv in dict)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        WriteString(sb, kv.Key);
                        sb.Append(':');
                        Write(sb, kv.Value);
                    }
                    sb.Append('}');
                    break;
                }
                case List<object> list:
                {
                    sb.Append('[');
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        Write(sb, list[i]);
                    }
                    sb.Append(']');
                    break;
                }
                default: throw new ArgumentException("Unsupported type " + v.GetType());
            }
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        // ------------------------------------------------------------ parser

        private sealed class Parser
        {
            private readonly string _s;
            private int _p;
            private int _depth;
            private const int MaxDepth = 256; // a save nests 5 deep; a stack overflow cannot be caught

            public Parser(string s) { _s = s; }

            private void Ws() { while (_p < _s.Length && char.IsWhiteSpace(_s[_p])) _p++; }

            /// <summary>The character here; past the end = a cut-off save.</summary>
            private char Peek() { if (_p >= _s.Length) throw new FormatException("Unexpected end"); return _s[_p]; }

            public object ParseValue()
            {
                Ws();
                char c = Peek();
                if (c == '{' || c == '[')
                {
                    if (++_depth > MaxDepth) throw new FormatException("Nested too deep at " + _p);
                    object v = c == '{' ? (object)ParseObject() : ParseArray();
                    _depth--;
                    return v;
                }
                if (c == '"') return ParseString();
                if (c == 't') { Expect("true"); return true; }
                if (c == 'f') { Expect("false"); return false; }
                if (c == 'n') { Expect("null"); return null; }
                return ParseNumber();
            }

            private void Expect(string w)
            {
                if (string.CompareOrdinal(_s, _p, w, 0, w.Length) != 0) throw new FormatException("Expected " + w + " at " + _p);
                _p += w.Length;
            }

            private Dictionary<string, object> ParseObject()
            {
                var d = new Dictionary<string, object>();
                _p++;
                Ws();
                if (Peek() == '}') { _p++; return d; }
                while (true)
                {
                    Ws();
                    string k = ParseString();
                    Ws();
                    if (Peek() != ':') throw new FormatException("Expected : at " + _p);
                    _p++;
                    d[k] = ParseValue();
                    Ws();
                    if (Peek() == ',') { _p++; continue; }
                    if (Peek() == '}') { _p++; return d; }
                    throw new FormatException("Expected , or } at " + _p);
                }
            }

            private List<object> ParseArray()
            {
                var l = new List<object>();
                _p++;
                Ws();
                if (Peek() == ']') { _p++; return l; }
                while (true)
                {
                    l.Add(ParseValue());
                    Ws();
                    if (Peek() == ',') { _p++; continue; }
                    if (Peek() == ']') { _p++; return l; }
                    throw new FormatException("Expected , or ] at " + _p);
                }
            }

            private string ParseString()
            {
                if (Peek() != '"') throw new FormatException("Expected string at " + _p);
                _p++;
                var sb = new StringBuilder();
                while (Peek() != '"')
                {
                    char c = Peek(); _p++;
                    if (c == '\\')
                    {
                        char e = Peek(); _p++;
                        switch (e)
                        {
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u': if (_p + 4 > _s.Length) throw new FormatException("Unexpected end"); sb.Append((char)Convert.ToInt32(_s.Substring(_p, 4), 16)); _p += 4; break;
                            default: sb.Append(e); break;
                        }
                    }
                    else sb.Append(c);
                }
                _p++;
                return sb.ToString();
            }

            private double ParseNumber()
            {
                int start = _p;
                while (_p < _s.Length && "+-0123456789.eE".IndexOf(_s[_p]) >= 0) _p++;
                return double.Parse(_s.Substring(start, _p - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }
    }
}
