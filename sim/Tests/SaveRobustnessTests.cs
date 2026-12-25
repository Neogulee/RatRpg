using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// Saves that went wrong (12-25): cut short, bits flipped, empty, huge, written by a newer build, or with a field of
    /// the wrong type. The promise: <see cref="SaveCodec.FromShareString"/> answers null or a state, never an exception;
    /// <see cref="SaveCodec.Deserialize"/> throws (the save files fall back to a backup) or answers a state; and a state
    /// that was accepted can be played — ticked, spent on, migrated, saved again.
    /// </summary>
    public static class SaveRobustnessTests
    {
        // ------------------------------------------------------------------ a little JSON surgery (the writer is compact: no spaces)

        /// <summary>Index just past the JSON value that starts at <paramref name="p"/>.</summary>
        internal static int SkipValue(string s, int p)
        {
            char c = s[p];
            if (c == '"')
            {
                p++;
                while (s[p] != '"') { if (s[p] == '\\') p++; p++; }
                return p + 1;
            }
            if (c == '{' || c == '[')
            {
                int depth = 0;
                for (; p < s.Length; p++)
                {
                    char d = s[p];
                    if (d == '"') { p = SkipValue(s, p) - 1; continue; }
                    if (d == '{' || d == '[') depth++;
                    else if (d == '}' || d == ']') { depth--; if (depth == 0) return p + 1; }
                }
                return s.Length;
            }
            while (p < s.Length && ",}]".IndexOf(s[p]) < 0) p++;
            return p;
        }

        /// <summary>The top-level keys of a save with where their values start and end.</summary>
        internal static List<KeyValuePair<string, int[]>> TopLevel(string json)
        {
            var l = new List<KeyValuePair<string, int[]>>();
            int p = 1;
            while (p < json.Length && json[p] != '}')
            {
                if (json[p] == ',') p++;
                int ke = SkipValue(json, p);
                string key = json.Substring(p + 1, ke - p - 2);
                int vs = ke + 1, ve = SkipValue(json, vs);
                l.Add(new KeyValuePair<string, int[]>(key, new[] { vs, ve }));
                p = ve;
            }
            return l;
        }

        /// <summary>The save with one top-level value replaced.</summary>
        internal static string With(string json, string key, string value)
        {
            foreach (var kv in TopLevel(json))
                if (kv.Key == key) return json.Substring(0, kv.Value[0]) + value + json.Substring(kv.Value[1]);
            throw new AssertFailed("save has no key " + key);
        }

        /// <summary>A save with something in every corner: gear, a bag, a waiting heirloom, a family with jobs, a board, a pup.</summary>
        internal static Game RichGame()
        {
            var g = Kit.Mighty(5, 95, 200, 500);
            g.S.Prestiges = 3;
            for (int i = 0; i < 14; i++) g.GainChest(g.S.Zone);
            g.AddMember(HeroClass.Slinger, 2, MemberTrait.Diligent, KeywordTag.Ember);
            g.AddMember(HeroClass.Slinger, 2, MemberTrait.Timid, null);
            g.AddMember(HeroClass.Herbalist, 4, MemberTrait.Glutton, KeywordTag.Cheese);
            var bench = g.Bench();
            g.AssignJob(bench[0], CampJob.Ore);
            g.AssignJob(bench[1], CampJob.Cook);
            for (int t = 0; t < 300; t++) g.Tick(0.1);
            g.PupVisibleTimer = 5; g.ClickPup();
            // an heirloom worn by someone other than the keeper: it waits for that hero's hire after the migration
            Item keep = null;
            for (int h = 1; h < HeroDef.Count && keep == null; h++)
                for (int sl = 0; sl < 3 && keep == null; sl++) keep = g.S.GetEquipped((HeroClass)h, (ItemSlot)sl);
            if (keep != null) g.SetHeirloom(keep);
            g.S.RunGoldEarned = 1e13;
            g.Prestige();
            for (int i = 0; i < 8; i++) g.GainChest(1);
            g.Events.Clear();
            return g;
        }

        /// <summary>Play an accepted state through everything a session does. Throws if any of it throws.</summary>
        internal static Game Exercise(GameState st)
        {
            var g = new Game(st);
            g.RecordCombatEvents = true;
            for (int t = 0; t < 60; t++) g.Tick(0.1);
            g.S.Gold = Math.Max(g.S.Gold, 1e12); g.S.Acorns += 1e6; g.S.Ore += 1e6;
            AutoPlayer.SpendGold(g, null, 60); AutoPlayer.SpendOre(g); AutoPlayer.SpendAcorns(g);
            for (int i = 0; i < 4; i++) g.Recruit(0);
            foreach (var m in new List<Member>(g.Members))
            {
                g.AssignMember(m);
                MemberDef.NameOf(m); MemberLook.Suffix(m); MemberLook.FurOf(m); MemberLook.HairOf(m); MemberLook.EyesOf(m);
            }
            foreach (var m in g.Bench()) g.AssignJob(m, CampJob.Cook);
            var items = new List<Item>(g.S.Inventory);
            foreach (var it in g.S.Equipped) if (it != null) items.Add(it);
            foreach (var it in items) { Loc.ItemName(it); Loc.ItemDescription(it, g.ForgeMult); g.RefitCost(it); g.RerollCost(it); g.Reroll(it, 0); }
            if (items.Count > 0) g.SetHeirloom(items[0]);
            g.GainChest(g.S.Zone);
            for (int t = 0; t < 120; t++) g.Tick(0.1);
            g.SimulateOffline(30);
            Goals.Describe(g); Goals.Flags(g);
            // a migration, and the first hires of the new run (where a waiting heirloom is put back on)
            g.S.MaxStage = Math.Max(g.S.MaxStage, Balance.PrestigeMinZone * Balance.StagesPerZone);
            g.S.BestStageEver = Math.Max(g.S.BestStageEver, g.S.MaxStage);
            g.S.RunGoldEarned = Math.Max(g.S.RunGoldEarned, 1e14);
            g.Prestige();
            g.S.Gold = Math.Max(g.S.Gold, 1e12);
            for (int h = 0; h < HeroDef.Count; h++) g.LevelUp((HeroClass)h);
            for (int t = 0; t < 60; t++) g.Tick(0.1);
            A.True(!double.IsNaN(g.S.Gold) && !double.IsNaN(g.PartyDps()) && g.S.Stage >= 1 && g.S.Stage <= GameState.MaxStageAllowed, "numbers after playing an accepted save");
            SaveCodec.Deserialize(Kit.Save(g));
            return g;
        }

        private static string FirstFrame(Exception e)
        {
            string st = e.StackTrace ?? "";
            int i = st.IndexOf('\n');
            return (i < 0 ? st : st.Substring(0, i)).Trim();
        }

        // ------------------------------------------------------------------ tests

        [Test] public static void Save_RichState_RoundTrips_FieldByField()
        {
            // the text is the same after a load (already tested) — here: so is what the game reads out of it
            var g = RichGame();
            var s = g.S;
            A.True(s.HeirloomPending != null && s.HeirloomHero >= 1, "the rich save has a waiting heirloom");
            A.True(s.Board.Count > 0 && s.Nursery.Count == 1 && s.Members.Count > HeroDef.Count, "board, pup and family present");
            string json = Kit.Save(g);
            var b = SaveCodec.Deserialize(json);
            A.Eq(json, SaveCodec.Serialize(b));
            A.Eq(s.Members.Count, b.Members.Count); A.Eq(s.Board.Count, b.Board.Count); A.Eq(s.Inventory.Count, b.Inventory.Count);
            for (int i = 0; i < s.Members.Count; i++)
            {
                var m = s.Members[i]; var n = b.Members[i];
                A.True(m.Id == n.Id && m.Class == n.Class && m.Stars == n.Stars && m.Trait == n.Trait && m.Tag == n.Tag && m.Job == n.Job && m.NameIndex == n.NameIndex && m.Look == n.Look && m.Level == n.Level, "member " + m.Id);
            }
            for (int i = 0; i < HeroDef.Count; i++) { A.Eq(s.Party[i], b.Party[i]); A.Eq(s.BackRow[i], b.BackRow[i]); }
            A.Eq(s.HeirloomPending.Id, b.HeirloomPending.Id); A.Eq(s.HeirloomHero, b.HeirloomHero); A.True(b.HeirloomPending.Heirloom);
            A.Eq(s.Nursery[0], b.Nursery[0]); A.Eq(s.BoardRefreshAt, b.BoardRefreshAt);
            A.Eq(s.RngState, b.RngState); A.Eq(s.NextItemId, b.NextItemId); A.Eq(s.NextMemberId, b.NextMemberId);
            // and the loaded game is as strong as the saved one
            var g2 = new Game(b);
            A.Near(g.PartyDps(), g2.PartyDps(), g.PartyDps() * 1e-12, "party dps after a load");
            A.Near(g.PartyEhp(), g2.PartyEhp(), g.PartyEhp() * 1e-12, "party hp after a load");
            for (int t = 0; t < KeywordDef.TagCount; t++) A.Eq(g.TagCount((KeywordTag)t), g2.TagCount((KeywordTag)t), "tag " + t);
            A.Eq(null, Kit.Check(g2));
        }

        [Test] public static void Save_CutAnywhere_IsRejected_NeverHalfLoaded()
        {
            string json = Kit.Save(RichGame());
            for (int len = 0; len < json.Length; len += len < 300 ? 1 : 11)
            {
                string cut = json.Substring(0, len);
                bool threw = false;
                try { SaveCodec.Deserialize(cut); } catch (Exception) { threw = true; }
                A.True(threw, "a save cut at " + len + " of " + json.Length + " loaded as if it were whole");
                A.True(SaveCodec.FromShareString(Kit.Share(cut)) == null, "share line of a save cut at " + len);
            }
            // the share line itself cut short (a paste that lost its tail)
            string line = SaveCodec.ToShareString(RichGame().S);
            for (int len = 0; len < line.Length; len += len < 40 ? 1 : 97)
            {
                GameState st = SaveCodec.FromShareString(line.Substring(0, len));
                A.True(st == null, "a share line cut at " + len + " of " + line.Length + " was accepted");
            }
        }

        [Test] public static void Save_FlippedBits_AreRejectedOrPlayable()
        {
            var bytes = Encoding.UTF8.GetBytes(Kit.Save(RichGame()));
            var rng = new Rng(99);
            int loaded = 0, rejected = 0;
            for (int trial = 0; trial < 1200; trial++)
            {
                var copy = (byte[])bytes.Clone();
                int flips = rng.Range(1, 4);
                for (int k = 0; k < flips; k++) copy[rng.Range(0, copy.Length)] ^= (byte)(1 << rng.Range(0, 8));
                GameState st;
                try { st = SaveCodec.FromShareString(SaveCodec.SharePrefix + Convert.ToBase64String(copy)); }
                catch (Exception e) { throw new AssertFailed("trial " + trial + ": FromShareString let " + e.GetType().Name + " out"); }
                if (st == null) { rejected++; continue; }
                loaded++;
                try
                {
                    var g = new Game(st);
                    for (int t = 0; t < 40; t++) g.Tick(0.1);
                    AutoPlayer.SpendGold(g);
                    foreach (var m in g.Members) { MemberDef.NameOf(m); MemberLook.Suffix(m); }
                    SaveCodec.Deserialize(Kit.Save(g));
                }
                catch (Exception e) { throw new AssertFailed("trial " + trial + ": accepted, then " + e.GetType().Name + " " + e.Message + " at " + FirstFrame(e)); }
            }
            A.True(loaded > 100 && rejected > 100, "both outcomes were seen: " + loaded + " loaded, " + rejected + " rejected");
        }

        [Test] public static void Save_EmptyAlienOrHugeText_IsRejectedWithoutFuss()
        {
            var cpu = System.Diagnostics.Process.GetCurrentProcess();
            var before = cpu.TotalProcessorTime;
            string[] notSaves =
            {
                "", " ", "\n\t", "\0\0\0\0\0\0\0\0", "null", "0", "-", "1e", "[]", "[1,2,3]", "\"save\"", "true", "{", "}", "{\"gold\":}", "{\"gold\" 1}", "{\"gold\":1",
                "{gold:1}", "{'gold':1}", "{\"a\":\"\\u12\"}", "{\"a\":\"unterminated}", new string('A', 2000000), new string('9', 1000000), new string(' ', 500000),
                "{\"heroes\":[\"one\",2,3,4]}", "{\"inventory\":[7]}", "{\"equipped\":[[]]}", "{\"autoWeights\":[null]}",
            };
            foreach (var text in notSaves)
            {
                string shown = text.Length > 30 ? text.Substring(0, 30) + "... (" + text.Length + " chars)" : text;
                bool threw = false;
                try { SaveCodec.Deserialize(text); } catch (Exception) { threw = true; }
                A.True(threw, "Deserialize accepted <" + shown + ">");
                A.True(SaveCodec.FromShareString(Kit.Share(text)) == null, "FromShareString accepted <" + shown + ">");
                A.True(SaveCodec.FromShareString(text) == null, "FromShareString accepted raw <" + shown + ">");
            }
            A.True(SaveCodec.FromShareString(null) == null);
            A.True(SaveCodec.FromShareString(SaveCodec.SharePrefix) == null, "a bare prefix");
            A.True(SaveCodec.FromShareString(SaveCodec.SharePrefix + SaveCodec.SharePrefix + "e30=") == null, "the prefix twice");
            A.True(SaveCodec.FromShareString("ratrpg1:e30=") == null, "the prefix is case sensitive");
            // valid JSON objects with absurd sizes load into something bounded
            var sb = new StringBuilder("{\"lang\":\"").Append('x', 1000000).Append("\",\"ach\":[");
            for (int i = 0; i < 20000; i++) sb.Append(i > 0 ? "," : "").Append("\"zone_2\"");
            sb.Append("],\"inventory\":[");
            for (int i = 0; i < 20000; i++) sb.Append(i > 0 ? "," : "").Append("{\"id\":").Append(i + 1).Append(",\"slot\":0,\"r\":4,\"z\":5,\"m\":10,\"a\":[],\"leg\":1,\"n\":1}");
            sb.Append("],\"nursery\":[");
            for (int i = 0; i < 5000; i++) sb.Append(i > 0 ? "," : "").Append("1");
            sb.Append("]}");
            var big = SaveCodec.Deserialize(sb.ToString());
            A.Eq("ko", big.Language);
            A.True(big.Inventory.Count <= Balance.InventoryCap, "bag capped: " + big.Inventory.Count);
            A.True(big.Nursery.Count <= Balance.NurseryMax, "nursery capped: " + big.Nursery.Count);
            var g = new Game(big);
            for (int t = 0; t < 50; t++) g.Tick(0.1);
            double used = (cpu.TotalProcessorTime - before).TotalSeconds;
            A.True(used < 5, "rejecting junk took " + used.ToString("0.0") + " s of cpu");
        }

        [Test] public static void Save_ShareLine_SurvivesHowPeoplePasteIt()
        {
            var g = Kit.Played(12, 300);
            string json = Kit.Save(g), line = SaveCodec.ToShareString(g.S);
            string b64 = line.Substring(SaveCodec.SharePrefix.Length);
            // leading/trailing blanks and line breaks around it; a chat client that wrapped the long line
            string wrapped = SaveCodec.SharePrefix + string.Join("\r\n", Enumerable.Range(0, (b64.Length + 75) / 76).Select(i => b64.Substring(i * 76, Math.Min(76, b64.Length - i * 76))));
            foreach (var form in new[] { line, "  " + line + "  ", "\r\n" + line + "\r\n", "\t" + line, wrapped })
            {
                var st = SaveCodec.FromShareString(form);
                A.True(st != null, "a pasted line was rejected: <" + form.Substring(0, 24).Replace("\r", "\\r").Replace("\n", "\\n") + "...>");
                A.Eq(json, SaveCodec.Serialize(st));
            }
            // not the line: quoted, a sentence around it, one character lost in the middle
            A.True(SaveCodec.FromShareString("\"" + line + "\"") == null, "quoted");
            A.True(SaveCodec.FromShareString("my save: " + line) == null, "text before the prefix");
            A.True(SaveCodec.FromShareString(line.Remove(line.Length / 2, 1)) == null, "a character lost in the middle");
            A.True(!line.Contains(" ") && !line.Contains("\n") && line.Length < 200000, "one line, of a size a clipboard takes: " + line.Length);
        }

        [Test] public static void Save_FromANewerBuild_LoadsWhatItKnows()
        {
            // today's rule (there is no refusal path): a save with a higher version number and unknown fields loads, the
            // version number is kept for the next save, unknown fields are dropped, unknown keywords and hats do not crash
            var g = Kit.Played(14, 600);
            string json = Kit.Save(g);
            string future = With(json, "v", "99");
            future = future.Substring(0, future.Length - 1) + ",\"somethingNew\":{\"deep\":[1,2,{\"x\":null}]},\"gold2\":1e999}";
            future = With(future, "hats", "[250,-9,3,0]");
            future = With(future, "talents", "[1,2,3,4,5,6,7,8,9,10,11,12]");
            future = With(future, "buildings", "[1,2,3,4,5,6,7]");
            future = With(future, "traditions", "[5,-7,1,0,0]");
            future = With(future, "trophies", "[9,9,9,9,9,9,9]");
            var st = SaveCodec.Deserialize(future);
            A.Eq(99, st.Version);
            A.Eq(g.S.Gold, st.Gold); A.Eq(g.S.Stage, st.Stage);
            A.True(st.HeroHats.All(h => h >= -1 && h < Hats.Keys.Length), "hats clamped");
            A.Eq(Enums.TalentCount, st.Talents.Length); A.Eq(Enums.BuildingCount, st.Buildings.Length);
            A.True(st.Traditions.All(t => t >= -1 && t <= 1) && st.Trophies.All(t => t >= 0 && t <= TrophyDef.MaxTier), "traditions and trophies clamped");
            string again = SaveCodec.Serialize(st);
            A.True(again.StartsWith("{\"v\":99,"), "the newer version number is kept: " + again.Substring(0, 12));
            A.True(!again.Contains("somethingNew"), "unknown fields are not carried");
            Exercise(st);
            // an item from a newer build: unknown keyword numbers, rarity, slot, legendary power, option types
            string item = "{\"id\":77,\"slot\":9,\"r\":12,\"z\":99999,\"m\":1e308,\"a\":[[44,5],[3,1e308],[2,-4]],\"leg\":31,\"n\":-8,\"kw\":[1,1,400,-2,18,17,16,15],\"rr\":-3}";
            var odd = SaveCodec.Deserialize(With(With(json, "inventory", "[" + item + "]"), "equipped", "[" + item.Replace("77", "78") + ",null,null,null,null,null,null,null,null,null,null,null]"));
            A.Eq(1, odd.Inventory.Count);
            var it = odd.Inventory[0];
            A.True((int)it.Slot <= 2 && (int)it.Rarity <= 4 && (int)it.Legendary <= 6 && it.Zone <= GameState.MaxStageAllowed && it.MainPct <= 1e9 && it.NameSeed >= 0, "item numbers clamped");
            A.True(it.Keywords.Count <= 3 && it.Keywords.All(k => (int)k >= 1 && (int)k < KeywordDef.Count) && it.Keywords.Distinct().Count() == it.Keywords.Count, "keywords filtered");
            A.True(it.Affixes.All(a => (int)a.Type >= 0 && (int)a.Type <= 5 && a.Value >= 0 && !double.IsInfinity(a.Value)), "options clamped");
            A.True(odd.Equipped[0] == null || (int)odd.Equipped[0].Slot == 0, "an item in the wrong slot is taken off");
            Exercise(odd);
        }

        /// <summary>Top-level fields whose wrong-typed or absurd values are known to get past Sanitize (see reports/an-test.md, TEST ids). Empty = none.</summary>
        internal static readonly string[] KnownSoftSpots = { };

        [Test] public static void Save_AnyFieldOfTheWrongType_IsRejectedOrPlayable()
        {
            string json = Kit.Save(RichGame());
            string[] wrong =
            {
                "null", "\"x\"", "[]", "{}", "true", "-1", "1e999", "-1e999", "0.5", "[null]", "{\"a\":1}",
                "[1e308,-1e308,1e308,-1e308,1e308,-1e308]", "[-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1]", "[{}]", "[{},{},{},{},{}]",
            };
            var bad = new List<string>();
            int accepted = 0, rejected = 0;
            foreach (var kv in TopLevel(json))
            {
                if (Array.IndexOf(KnownSoftSpots, kv.Key) >= 0) continue;
                foreach (var w in wrong)
                {
                    string mutated = json.Substring(0, kv.Value[0]) + w + json.Substring(kv.Value[1]);
                    string where = "\"" + kv.Key + "\":" + w;
                    GameState st;
                    try { st = SaveCodec.FromShareString(Kit.Share(mutated)); }
                    catch (Exception e) { bad.Add(where + " -> FromShareString let " + e.GetType().Name + " out"); continue; }
                    if (st == null) { rejected++; continue; }
                    accepted++;
                    try { Exercise(st); }
                    catch (Exception e) { bad.Add(where + " -> accepted, then " + e.GetType().Name + ": " + e.Message + " " + FirstFrame(e)); }
                }
            }
            A.True(bad.Count == 0, bad.Count + " mutations broke the game:\n    " + string.Join("\n    ", bad.Take(30)));
            A.True(accepted > 200 && rejected > 5, "both outcomes were seen: " + accepted + " accepted, " + rejected + " rejected");
        }

        [Test] public static void Save_NestedFieldsWithAbsurdNumbers_ArePlayable()
        {
            // every number inside the members, the bag and the worn gear replaced, one save per absurd value
            string json = Kit.Save(RichGame());
            var number = new System.Text.RegularExpressions.Regex(@"(?<=[:\[,])-?\d+(\.\d+)?(E[+-]?\d+)?(?=[,\]}])");
            var bad = new List<string>();
            foreach (var key in new[] { "members", "inventory", "equipped", "party", "nursery", "heroes", "bestLv", "legPowers", "skillCd", "skillOn", "autoWeights", "bestiary" })
            {
                if (Array.IndexOf(KnownSoftSpots, key) >= 0) continue;
                int[] span = null;
                foreach (var kv in TopLevel(json)) if (kv.Key == key) span = kv.Value;
                A.True(span != null, "save has " + key);
                string value = json.Substring(span[0], span[1] - span[0]);
                foreach (var evil in new[] { "-1", "0", "7", "99", "1e308", "-1e308", "2147483647", "-2147483648", "9007199254740993", "0.5", "1e-300" })
                {
                    string mutated = json.Substring(0, span[0]) + number.Replace(value, evil) + json.Substring(span[1]);
                    string where = "every number in \"" + key + "\" = " + evil;
                    GameState st;
                    try { st = SaveCodec.FromShareString(Kit.Share(mutated)); }
                    catch (Exception e) { bad.Add(where + " -> FromShareString let " + e.GetType().Name + " out"); continue; }
                    if (st == null) continue;
                    try { Exercise(st); }
                    catch (Exception e) { bad.Add(where + " -> accepted, then " + e.GetType().Name + ": " + e.Message + " " + FirstFrame(e)); }
                }
            }
            A.True(bad.Count == 0, bad.Count + " mutations broke the game:\n    " + string.Join("\n    ", bad.Take(30)));
        }

        [Test] public static void Save_ModestNesting_ParsesOnASmallStack()
        {
            // real saves nest 4 deep; 200 levels of an unknown field must still be fine on a 256 KB thread stack
            string deep = "{\"x\":" + new string('[', 200) + new string(']', 200) + ",\"gold\":5}";
            GameState st = null; Exception err = null;
            var th = new System.Threading.Thread(() => { try { st = SaveCodec.Deserialize(deep); } catch (Exception e) { err = e; } }, 256 * 1024);
            th.Start(); th.Join();
            A.True(err == null && st != null && st.Gold == 5, "200 nested arrays: " + (err == null ? "no state" : err.GetType().Name));
        }

        [Test] public static void Sanitize_IsIdempotent_AndSerializeDoesNotDrift()
        {
            // sanitizing twice changes nothing; ten save/load generations of a played game stay byte-identical
            var g = RichGame();
            string j = Kit.Save(g);
            var st = SaveCodec.Deserialize(j);
            st.Sanitize(); st.Sanitize();
            A.Eq(j, SaveCodec.Serialize(st), "after two more Sanitize calls");
            string cur = j;
            for (int gen = 0; gen < 10; gen++) cur = SaveCodec.Serialize(SaveCodec.Deserialize(cur));
            A.Eq(j, cur, "ten generations");
        }

        [Test] public static void Save_ExtremeButLegalNumbers_SurviveExactly()
        {
            var g = Game.NewGame(1);
            var s = g.S;
            s.Gold = 1e300; s.LifetimeGold = 1e300; s.RunGoldEarned = 9.87654321e299; s.Ore = 1.2345678901234567e200; s.Acorns = 4.9e-324; s.TotalAcornsEarned = 0.1 + 0.2;
            s.PlayTime = 123456789.123456789; s.RunTime = 1e-9; s.RngState = ulong.MaxValue; s.NextItemId = 9007199254740991; s.LastSaveUnix = 1798166400.123;
            var b = SaveCodec.Deserialize(SaveCodec.Serialize(s));
            A.Eq(s.Gold, b.Gold); A.Eq(s.LifetimeGold, b.LifetimeGold); A.Eq(s.RunGoldEarned, b.RunGoldEarned); A.Eq(s.Ore, b.Ore); A.Eq(s.Acorns, b.Acorns);
            A.Eq(s.TotalAcornsEarned, b.TotalAcornsEarned); A.Eq(s.PlayTime, b.PlayTime); A.Eq(s.RunTime, b.RunTime); A.Eq(s.RngState, b.RngState);
            A.Eq(s.NextItemId, b.NextItemId); A.Eq(s.LastSaveUnix, b.LastSaveUnix);
            // what Serialize may never write: NaN and infinities become 0, and the text stays loadable
            s.Gold = double.NaN; s.Ore = double.PositiveInfinity; s.Acorns = double.NegativeInfinity;
            var c = SaveCodec.Deserialize(SaveCodec.Serialize(s));
            A.Eq(0.0, c.Gold); A.Eq(0.0, c.Ore); A.Eq(0.0, c.Acorns);
        }
    }
}
