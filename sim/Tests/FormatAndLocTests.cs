using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>Number formatting edges and the text tables (12-25): suffix ladder, signs, clocks; placeholders and keys.</summary>
    public static class FormatAndLocTests
    {
        private static string Suffix(int tier)
        {
            string[] first = { "", "K", "M", "B", "T" };
            if (tier < first.Length) return first[tier];
            int i = tier - first.Length;
            return ((char)('a' + i / 26)).ToString() + (char)('a' + i % 26);
        }

        [Test] public static void NumberFormat_Short_SuffixLadder_UpToTheLargestDouble()
        {
            // every thousand-step a double can hold has its own suffix, in order: K M B T aa ab ... az ba ... (1e306 = "dt")
            var seen = new HashSet<string>();
            for (int tier = 1; tier <= 102; tier++)
            {
                double unit = Math.Pow(10, 3 * tier);
                string suf = Suffix(tier);
                A.Eq("1.50" + suf, NumberFormat.Short(1.5 * unit), "tier " + tier);
                A.Eq("12.3" + suf, NumberFormat.Short(12.3 * unit), "tier " + tier);
                if (tier < 102) A.Eq("123" + suf, NumberFormat.Short(123 * unit), "tier " + tier);
                A.True(seen.Add(suf), "suffix " + suf + " is used twice");
            }
            A.Eq("1.00K", NumberFormat.Short(1000)); A.Eq("1.00M", NumberFormat.Short(1e6)); A.Eq("1.00B", NumberFormat.Short(1e9)); A.Eq("1.00T", NumberFormat.Short(1e12));
            A.Eq("1.00aa", NumberFormat.Short(1e15)); A.Eq("1.00ab", NumberFormat.Short(1e18)); A.Eq("1.00az", NumberFormat.Short(1e90)); A.Eq("1.00ba", NumberFormat.Short(1e93));
            string max = NumberFormat.Short(double.MaxValue), ceiling = NumberFormat.Short(Game.NumberCeiling);
            A.True(max.EndsWith("dt") && !max.Contains("e") && !max.Contains("E"), "the largest double prints with a suffix: " + max);
            A.Eq("1.00dr", ceiling, "the game's number ceiling (1e300)");
        }

        [Test] public static void NumberFormat_Short_SmallNumbers_Signs_AndNotNumbers()
        {
            A.Eq("0", NumberFormat.Short(0)); A.Eq("0", NumberFormat.Short(double.Epsilon)); A.Eq("0", NumberFormat.Short(0.04));
            A.Eq("0.4", NumberFormat.Short(0.4)); A.Eq("5", NumberFormat.Short(5)); A.Eq("9.9", NumberFormat.Short(9.9)); A.Eq("9.9", NumberFormat.Short(9.94));
            A.Eq("10", NumberFormat.Short(10)); A.Eq("10", NumberFormat.Short(10.9)); A.Eq("99", NumberFormat.Short(99.99));
            // under a thousand the number is cut, not rounded: 999.4, 999.5 and 999.99 are all "999" (never "1000")
            A.Eq("999", NumberFormat.Short(999)); A.Eq("999", NumberFormat.Short(999.4)); A.Eq("999", NumberFormat.Short(999.5)); A.Eq("999", NumberFormat.Short(999.99));
            A.Eq("1.00K", NumberFormat.Short(1000)); A.Eq("1.00K", NumberFormat.Short(1001)); A.Eq("1.23K", NumberFormat.Short(1234)); A.Eq("12.3K", NumberFormat.Short(12345)); A.Eq("123K", NumberFormat.Short(123456));
            A.Eq("-5", NumberFormat.Short(-5)); A.Eq("-999", NumberFormat.Short(-999.9)); A.Eq("-1.50K", NumberFormat.Short(-1500)); A.Eq("-1.00aa", NumberFormat.Short(-1e15));
            A.Eq("0", NumberFormat.Short(-0.0), "minus zero is zero");
            A.Eq("NaN", NumberFormat.Short(double.NaN)); A.Eq("∞", NumberFormat.Short(double.PositiveInfinity)); A.Eq("-∞", NumberFormat.Short(double.NegativeInfinity));
        }

        [Test] public static void NumberFormat_Short_StaysShort_AndTrue_AcrossTheWholeRange()
        {
            // 0.37 decades at a time from 1 to 1e300: at most three digits and a suffix, and what it says is the number to within 1 %
            var shape = new Regex(@"^(\d{1,3})(\.\d{1,2})?([A-Za-z]{0,2})$");
            int n = 0;
            for (double e = 0; e <= 300; e += 0.37, n++)
            {
                double v = Math.Pow(10, e);
                string s = NumberFormat.Short(v);
                var m = shape.Match(s);
                A.True(m.Success && s.Length <= 6, v.ToString("R") + " prints as <" + s + ">");
                if (v < 10) continue;
                double mant = double.Parse(m.Groups[1].Value + m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                int tier = 0;
                while (Suffix(tier) != m.Groups[3].Value) { tier++; A.True(tier < 110, "unknown suffix in <" + s + ">"); }
                double back = mant * Math.Pow(1000, tier);
                A.True(Math.Abs(back - v) <= v * 0.011 + 1, v.ToString("R") + " prints as <" + s + ">, which reads as " + back.ToString("R"));
                A.Eq("-" + s, NumberFormat.Short(-v), "the negative mirrors it");
            }
            A.True(n > 800);
        }

        [Test] public static void NumberFormat_Duration_Clock_Pct_Edges()
        {
            A.Eq("0s", NumberFormat.Duration(0)); A.Eq("0s", NumberFormat.Duration(0.9)); A.Eq("0s", NumberFormat.Duration(-5)); A.Eq("59s", NumberFormat.Duration(59.99));
            A.Eq("1m 00s", NumberFormat.Duration(60)); A.Eq("1m 01s", NumberFormat.Duration(61)); A.Eq("59m 59s", NumberFormat.Duration(3599.5));
            A.Eq("1h 00m", NumberFormat.Duration(3600)); A.Eq("1h 01m", NumberFormat.Duration(3661)); A.Eq("23h 59m", NumberFormat.Duration(86399));
            A.Eq("24h 00m", NumberFormat.Duration(86400)); A.Eq("720h 00m", NumberFormat.Duration(30 * 86400.0));
            A.Eq("0:00", NumberFormat.Clock(0)); A.Eq("0:00", NumberFormat.Clock(-3)); A.Eq("0:01", NumberFormat.Clock(0.01)); A.Eq("0:01", NumberFormat.Clock(1));
            A.Eq("0:59", NumberFormat.Clock(59)); A.Eq("1:00", NumberFormat.Clock(59.5)); A.Eq("1:00", NumberFormat.Clock(60)); A.Eq("1:01", NumberFormat.Clock(60.2));
            A.Eq("10:00", NumberFormat.Clock(600)); A.Eq("60:00", NumberFormat.Clock(3600));
            A.Eq("0%", NumberFormat.Pct(0)); A.Eq("50%", NumberFormat.Pct(0.5)); A.Eq("12.3%", NumberFormat.Pct(0.123)); A.Eq("12.3%", NumberFormat.Pct(0.1234));
            A.Eq("100%", NumberFormat.Pct(1)); A.Eq("250%", NumberFormat.Pct(2.5)); A.Eq("-10%", NumberFormat.Pct(-0.1)); A.Eq("0%", NumberFormat.Pct(0.0004));
            // the clocks of the game itself: every skill cooldown and retry delay reads as a sane clock
            for (int i = 0; i < GameState.SkillCount; i++) A.True(Regex.IsMatch(NumberFormat.Clock(Balance.SkillCooldown[i]), @"^\d{1,2}:\d\d$"));
            A.True(Regex.IsMatch(NumberFormat.Duration(Balance.FarmRetryMaxSeconds), @"^\d+m \d\ds$"));
        }

        private static double Reading(string s)
        {
            var m = Regex.Match(s, @"^(-?)(\d{1,3}(?:\.\d{1,2})?)([A-Za-z]{0,2})$");
            if (!m.Success) throw new AssertFailed("not a short number: <" + s + ">");
            int tier = 0;
            while (Suffix(tier) != m.Groups[3].Value) { tier++; if (tier > 110) throw new AssertFailed("unknown suffix in <" + s + ">"); }
            double v = double.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture) * Math.Pow(1000, tier);
            return m.Groups[1].Value == "-" ? -v : v;
        }

        [Test] public static void NumberFormat_Short_AtEveryRoundStep_ThreeDigits_AndNeverBackwards()
        {
            // CORE-08 fixed "1000K" / "100.0K" / "10.00K". Its neighbours: a hair below and above every step of every unit,
            // on both sides of zero — always three significant digits, and a bigger number never reads smaller.
            var shape = new Regex(@"^-?(\d\.\d\d|\d\d\.\d|\d\d\d)[A-Za-z]{1,2}$");
            int looked = 0;
            for (int tier = 1; tier <= 100; tier += tier < 8 ? 1 : 7)
                foreach (double step in new[] { 1.0, 10.0, 100.0, 1000.0 })
                {
                    double edge = step * Math.Pow(1000, tier), last = 0;
                    var around = new List<double>();
                    for (int k = 2; k <= 15; k++) around.Add(edge * (1 - Math.Pow(10, -k)));
                    around.Add(edge);
                    for (int k = 15; k >= 2; k--) around.Add(edge * (1 + Math.Pow(10, -k)));
                    foreach (double v in new[] { 0.9994, 0.9995, 0.99949, 0.99951, 0.5, 0.05 }) around.Add(edge * v);
                    around.Sort();
                    foreach (double v in around)
                    {
                        string s = NumberFormat.Short(v);
                        A.True(v < 1000 ? Regex.IsMatch(s, @"^\d{1,3}$") : shape.IsMatch(s), v.ToString("R") + " prints as <" + s + ">");
                        double read = Reading(s);
                        A.True(Math.Abs(read - v) <= v * 0.0051, v.ToString("R") + " prints as <" + s + ">: off by more than half a percent");
                        A.True(read >= last, v.ToString("R") + " prints as <" + s + ">, smaller than the number before it (" + last.ToString("R") + ")");
                        last = read;
                        A.Eq("-" + s, NumberFormat.Short(-v));
                        looked++;
                    }
                }
            A.True(looked > 2000);
            // across the whole range in small steps: the reading never goes backwards
            double prev = 0;
            for (double e = 0; e < 300; e += 0.0137)
            {
                double v = Math.Pow(10, e), read = Reading(NumberFormat.Short(v));
                A.True(read >= prev, v.ToString("R") + " reads " + read.ToString("R") + " after " + prev.ToString("R"));
                prev = read;
            }
            // under a thousand the number is cut (999.9 is "999"), and nothing ever prints as minus zero
            foreach (double tiny in new[] { -0.04, -0.049, -1e-9, -double.Epsilon, -0.0 }) A.Eq("0", NumberFormat.Short(tiny));
            A.Eq("-0.1", NumberFormat.Short(-0.05001)); A.Eq("-0.5", NumberFormat.Short(-0.5)); A.Eq("-999", NumberFormat.Short(-999.99)); A.Eq("-1.00K", NumberFormat.Short(-1000));
        }

        // ------------------------------------------------------------------ text tables

        private static SortedSet<int> Holes(string text)
        {
            var set = new SortedSet<int>();
            foreach (Match m in Regex.Matches(text, @"\{(\d+)(?:[:,][^}]*)?\}")) set.Add(int.Parse(m.Groups[1].Value));
            return set;
        }

        [Test] public static void Loc_Placeholders_AgreeBetweenLanguages()
        {
            // a text that uses {1} in one language and not in the other shows the wrong thing (or nothing) in one of them
            var bad = new List<string>();
            int withHoles = 0;
            foreach (var kv in Loc.Entries)
            {
                var ko = Holes(kv.Value[0]); var en = Holes(kv.Value[1]);
                if (ko.Count > 0) withHoles++;
                if (!ko.SetEquals(en)) bad.Add(kv.Key + ": ko {" + string.Join(",", ko) + "} en {" + string.Join(",", en) + "}");
            }
            A.True(withHoles > 100, "texts with placeholders were looked at: " + withHoles);
            A.True(bad.Count == 0, bad.Count + " texts take different arguments in Korean and English:\n    " + string.Join("\n    ", bad));
        }

        [Test] public static void Loc_EveryText_FormatsInBothLanguages()
        {
            string keep = Loc.Lang;
            try
            {
                var args = new object[] { "가", 2, 3.5, "D", 5, "F", 7, "H", 9, "J" };
                foreach (var lang in Loc.Languages)
                {
                    Loc.Lang = lang;
                    foreach (var kv in Loc.Entries)
                    {
                        string raw = Loc.Get(kv.Key);
                        A.True(raw != null && raw.Trim().Length > 0, kv.Key + " is empty in " + lang);
                        string noArgs = Loc.F(kv.Key);           // fewer arguments than holes: the raw text, not an exception
                        A.True(noArgs != null && noArgs.Length > 0, kv.Key + " with no arguments in " + lang);
                        string full = Loc.F(kv.Key, args);
                        A.True(!Regex.IsMatch(full, @"\{\d+(?:[:,][^}]*)?\}"), kv.Key + " (" + lang + ") still shows a placeholder: " + full);
                        int top = -1;
                        foreach (int h in Holes(raw)) top = Math.Max(top, h);
                        A.True(top < args.Length, kv.Key + " asks for argument " + top);
                    }
                }
                // a language the tables do not have falls back to Korean; a key they do not have comes back as itself
                Loc.Lang = "fr";
                A.Eq(Loc.Entries.First(e => e.Key == "tab_party").Value[0], Loc.Get("tab_party"));
                A.Eq("no_such_key_12_25", Loc.Get("no_such_key_12_25")); A.Eq("no_such_key_12_25", Loc.F("no_such_key_12_25", 1, 2)); A.True(!Loc.Has("no_such_key_12_25") && Loc.Has("tab_party"));
            }
            finally { Loc.Lang = keep; }
        }

        [Test] public static void Loc_KeysWrittenInCode_Exist()
        {
            // every Loc.Get("literal") / Loc.F("literal", ...) in the game's scripts names a text that exists; a key built
            // as "prefix_" + x has at least one text with that prefix
            string root = Kit.RepoRoot();
            A.True(root != null, "repo root");
            string scripts = System.IO.Path.Combine(root, "RatRpg", "Assets", "Scripts");
            var literal = new Regex(@"Loc\.(?:Get|F)\(\s*""([^""\\]+)""\s*([,)+])");
            var missing = new List<string>();
            int looked = 0, files = 0;
            var keys = new List<string>();
            foreach (var kv in Loc.Entries) keys.Add(kv.Key);
            foreach (var f in System.IO.Directory.GetFiles(scripts, "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string name = System.IO.Path.GetFileName(f);
                if (name == "PixelArt.cs") continue;
                files++;
                int ln = 0;
                foreach (var line in System.IO.File.ReadAllLines(f))
                {
                    ln++;
                    string code = line.TrimStart();
                    if (code.StartsWith("//")) continue;
                    foreach (Match m in literal.Matches(line))
                    {
                        looked++;
                        string key = m.Groups[1].Value;
                        bool prefix = m.Groups[2].Value == "+";
                        bool ok = prefix ? keys.Exists(k => k.StartsWith(key, StringComparison.Ordinal)) : Loc.Has(key);
                        if (!ok) missing.Add(name + ":" + ln + " " + (prefix ? "prefix " : "") + "\"" + key + "\"");
                    }
                }
            }
            A.True(files > 30 && looked > 300, "the scan saw the scripts: " + files + " files, " + looked + " uses");
            A.True(missing.Count == 0, missing.Count + " text keys used in code do not exist:\n    " + string.Join("\n    ", missing.Take(40)));
        }

        [Test] public static void Loc_GeneratedKeys_ForEveryEnumValue_Exist()
        {
            // keys the code builds from numbers: one text per value, in both languages (a new enum value without its text shows the raw key)
            var need = new List<string>();
            foreach (Keyword k in Enum.GetValues(typeof(Keyword))) if (k != Keyword.None) { need.Add(KeywordDef.LocKey(k)); need.Add(KeywordDef.DescLocKey(k)); }
            for (int t = 0; t < KeywordDef.TagCount; t++) { need.Add(KeywordDef.TagLocKey((KeywordTag)t)); for (int tier = 1; tier <= 3; tier++) need.Add(KeywordDef.TierLocKey((KeywordTag)t, tier)); }
            foreach (MemberTrait t in Enum.GetValues(typeof(MemberTrait))) if (t != MemberTrait.None) { need.Add(MemberDef.TraitLocKey(t)); need.Add(MemberDef.TraitDescLocKey(t)); }
            foreach (EliteAffix a in Enum.GetValues(typeof(EliteAffix))) if (a != EliteAffix.None) { need.Add(EliteDef.LocKey(a)); need.Add(EliteDef.DescLocKey(a)); }
            for (int i = 0; i < TrophyDef.Count; i++) { need.Add(TrophyDef.LocKey(i)); need.Add(TrophyDef.DescLocKey(i)); }
            for (int i = 0; i < HeroDef.Count; i++) { need.Add("hero_" + HeroDef.All[i].Key); need.Add("herodesc_" + HeroDef.All[i].Key); need.Add("class_" + i); }
            foreach (var e in BiomeDef.AllEnemies()) need.Add("enemy_" + e.Key);
            foreach (var b in BiomeDef.All) need.Add("biome_" + b.Key);
            for (int r = 0; r <= 4; r++) need.Add("rarity_" + r);
            for (int s = 0; s <= 2; s++) need.Add("wname_" + s);
            for (int a = 0; a <= 5; a++) need.Add("affix_" + a);
            for (int l = 1; l <= 6; l++) need.Add("leg_" + l);
            for (int lap = 1; lap <= 4; lap++) { need.Add("lap_" + lap); need.Add("lap_land_" + lap); }
            need.Add("item_main_0"); need.Add("item_main_1"); need.Add("elite_name"); need.Add("member_name_fmt"); need.Add("item_zone");
            var missing = need.Where(k => !Loc.Has(k)).ToList();
            A.True(missing.Count == 0, "texts missing for generated keys: " + string.Join(", ", missing));
            // and the helpers that build names never hand back a raw key
            string keep = Loc.Lang;
            try
            {
                foreach (var lang in Loc.Languages)
                {
                    Loc.Lang = lang;
                    foreach (var e in BiomeDef.AllEnemies()) { A.True(!Loc.EnemyName(e.Key).Contains("enemy_"), e.Key); A.True(!Loc.EnemyName("elite:" + e.Key).Contains("_"), "elite " + e.Key + ": " + Loc.EnemyName("elite:" + e.Key)); }
                    foreach (var a in AchievementDef.All) A.True(Loc.AchievementName(a) != a.Id && !Loc.AchievementName(a).Contains("{"), a.Id + " -> " + Loc.AchievementName(a));
                    for (int t = 0; t < KeywordDef.TagCount; t++) for (int tier = 1; tier <= 3; tier++) A.True(!KeywordDef.TierText((KeywordTag)t, tier).Contains("{"), "tier text " + t + "/" + tier);
                    for (int i = 0; i < TrophyDef.Count; i++) for (int tier = 1; tier <= TrophyDef.MaxTier; tier++) A.True(!Game.TrophyEffectText(i, tier).Contains("{") && Game.TrophyEffectText(i, tier).Any(char.IsDigit), "trophy text " + i + "/" + tier);
                    var rng = new Rng(3);
                    for (int i = 0; i < 300; i++)
                    {
                        var it = ItemGen.GenerateKeyworded(rng, rng, i + 1, 1 + i % 80, 3);
                        string name = Loc.ItemName(it), desc = Loc.ItemDescription(it, 1.5);
                        A.True(!name.Contains("rarity_") && !name.Contains("wname_") && !desc.Contains("{") && !desc.Contains("affix_") && !desc.Contains("leg_"), "item text: " + desc);
                    }
                    for (int n = -1; n < MemberDef.NameCount + 3; n++)
                        for (int c = 0; c < HeroDef.Count; c++)
                        {
                            string nm = MemberDef.NameOf(new Member { Class = (HeroClass)c, NameIndex = n });
                            A.True(nm.Length > 1 && !nm.Contains("rat_name_") && !nm.Contains("class_") && !nm.Contains("{"), "member name " + n + "/" + c + ": " + nm);
                        }
                }
            }
            finally { Loc.Lang = keep; }
        }

        [Test] public static void Loc_EnglishIsEnglish_KoreanIsKorean_LineBreaksAgree()
        {
            // set_language_hint names both languages in their own letters, so whoever reads either finds the switch
            var hangul = new Regex("[\uAC00-\uD7A3]");
            var bad = new List<string>();
            int same = 0;
            foreach (var kv in Loc.Entries)
            {
                string ko = kv.Value[0], en = kv.Value[1];
                if (hangul.IsMatch(en) && kv.Key != "set_language_hint") bad.Add(kv.Key + ": the English text has Korean in it: " + en);
                // a Korean text without a single Korean letter is fine only when it is the same sign in both ("x10", "Lv.{0}")
                if (!hangul.IsMatch(ko) && ko != en && Regex.IsMatch(ko, "[A-Za-z]{3,}")) bad.Add(kv.Key + ": the Korean text is not Korean: " + ko);
                if (ko == en) same++;
                if (ko.Split('\n').Length != en.Split('\n').Length) bad.Add(kv.Key + ": " + (ko.Split('\n').Length - 1) + " line breaks in Korean, " + (en.Split('\n').Length - 1) + " in English");
                if (ko.Contains("\r") || en.Contains("\r") || ko.Contains("\t") || en.Contains("\t")) bad.Add(kv.Key + ": a tab or carriage return");
            }
            A.True(bad.Count == 0, string.Join("\n    ", bad));
            A.True(same < 25, "texts that are the same in both languages (signs, not words): " + same);
        }

        [Test] public static void Loc_KoreanParticles_AreResolved_ForEveryTextThatHasOne()
        {
            // "{0}을(를)" picks 을 or 를 from the name before it. With Korean names in every hole no neutral form may be left,
            // and a particle after a plain Latin word would stay neutral on screen for good
            string keep = Loc.Lang;
            try
            {
                Loc.Lang = "ko";
                string[] neutral = { "이(가)", "을(를)", "은(는)", "과(와)", "아(야)" };
                var closed = new object[] { "체린", "도톨", "밤톨", "호둑", "콩알", "찍찍", "솔방울", "버섯", "약초꾼", "불씨" };   // all end on a consonant
                var open = new object[] { "도토", "체리", "모모", "루루", "보리", "수수", "꼬리", "치치", "호두", "누룽지" };          // all end on a vowel
                int with = 0;
                foreach (var kv in Loc.Entries)
                {
                    string raw = kv.Value[0];
                    if (!neutral.Any(n => raw.Contains(n))) continue;
                    with++;
                    foreach (var args in new[] { closed, open })
                    {
                        string text = Loc.F(kv.Key, args);
                        foreach (var n in neutral) A.True(!text.Contains(n), kv.Key + " still shows " + n + ": " + text);
                    }
                }
                A.True(with >= 3, "texts with a particle to pick: " + with);
            }
            finally { Loc.Lang = keep; }
        }

        /// <summary>How many arguments a call passes after the key: commas at the call's own depth, strings and nested calls skipped.</summary>
        private static int ArgsAfterKey(string src, int from)
        {
            int depth = 1, args = 0; char quote = '\0';
            for (int i = from; i < src.Length && depth > 0; i++)
            {
                char c = src[i];
                if (quote != '\0') { if (c == '\\') i++; else if (c == quote) quote = '\0'; }
                else if (c == '"' || c == '\'') quote = c;
                else if (c == '(' || c == '[' || c == '{') depth++;
                else if (c == ')' || c == ']' || c == '}') depth--;
                else if (c == ',' && depth == 1) args++;
            }
            return args;
        }

        [Test] public static void Loc_F_CallSites_PassWhatTheTextTakes()
        {
            // Loc.F("key", a, b) with a text that has {2} shows the raw text, braces and all (string.Format throws, F falls
            // back). Every call with a literal key is counted against the text in both languages.
            string root = Kit.RepoRoot();
            A.True(root != null, "repo root");
            var table = new Dictionary<string, string[]>();
            foreach (var kv in Loc.Entries) table[kv.Key] = kv.Value;
            var call = new Regex(@"Loc\.F\(\s*""([a-z0-9_]+)""");
            var bad = new List<string>();
            int calls = 0;
            foreach (var f in System.IO.Directory.GetFiles(System.IO.Path.Combine(root, "RatRpg", "Assets", "Scripts"), "*.cs", System.IO.SearchOption.AllDirectories))
            {
                if (System.IO.Path.GetFileName(f) == "PixelArt.cs") continue;
                string src = System.IO.File.ReadAllText(f);
                foreach (Match m in call.Matches(src))
                {
                    string[] text;
                    if (!table.TryGetValue(m.Groups[1].Value, out text)) continue; // a missing key is Loc_KeysWrittenInCode_Exist's business
                    calls++;
                    int passed = ArgsAfterKey(src, m.Index + m.Length), need = 0;
                    foreach (var t in text) foreach (int h in Holes(t)) need = Math.Max(need, h + 1);
                    int line = 1;
                    for (int i = 0; i < m.Index; i++) if (src[i] == '\n') line++;
                    if (passed < need) bad.Add(System.IO.Path.GetFileName(f) + ":" + line + " Loc.F(\"" + m.Groups[1].Value + "\") passes " + passed + " of the " + need + " arguments its text takes");
                    else if (passed > need) bad.Add(System.IO.Path.GetFileName(f) + ":" + line + " Loc.F(\"" + m.Groups[1].Value + "\") passes " + passed + " arguments, the text only takes " + need);
                }
            }
            A.True(calls > 120, "call sites looked at: " + calls);
            A.True(bad.Count == 0, bad.Count + " calls do not match their text:\n    " + string.Join("\n    ", bad.Take(30)));
            // the counter itself
            A.Eq(0, ArgsAfterKey("\"k\")", 3)); A.Eq(2, ArgsAfterKey("\"k\", a(1, 2), \"x,y\")", 3)); A.Eq(1, ArgsAfterKey("\"k\", new[] { 1, 2 }[0]) + f(3, 4)", 3));
        }

        /// <summary>The text of a call's first argument, starting right after its opening parenthesis.</summary>
        private static string FirstArg(string src, int from)
        {
            int depth = 1; char quote = '\0';
            for (int i = from; i < src.Length; i++)
            {
                char c = src[i];
                if (quote != '\0') { if (c == '\\') i++; else if (c == quote) quote = '\0'; continue; }
                if (c == '"' || c == '\'') quote = c;
                else if (c == '(' || c == '[' || c == '{') depth++;
                else if (c == ')' || c == ']' || c == '}') { depth--; if (depth == 0) return src.Substring(from, i - from); }
                else if (c == ',' && depth == 1) return src.Substring(from, i - from);
            }
            return src.Substring(from);
        }

        [Test] public static void Loc_KeysChosenByAConditionOrFromATable_Exist()
        {
            // Loc.Get(on ? "a" : "b"), Loc.Get("x_" + n), Loc.Get(Table[i]): the keys a plain-literal scan does not see.
            // Every literal inside the first argument is a key (or, before a "+", the start of one); a table's entries are keys.
            string root = Kit.RepoRoot();
            A.True(root != null, "repo root");
            var keys = new List<string>();
            foreach (var kv in Loc.Entries) keys.Add(kv.Key);
            var call = new Regex(@"Loc\.(?:Get|F)\(");
            var literal = new Regex(@"""([^""\\]*)""");
            var missing = new List<string>();
            int sites = 0, tables = 0;
            foreach (var f in System.IO.Directory.GetFiles(System.IO.Path.Combine(root, "RatRpg", "Assets", "Scripts"), "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string name = System.IO.Path.GetFileName(f);
                if (name == "PixelArt.cs") continue;
                string src = System.IO.File.ReadAllText(f);
                foreach (Match m in call.Matches(src))
                {
                    string arg = FirstArg(src, m.Index + m.Length);
                    if (Regex.IsMatch(arg, @"^\s*""[^""\\]*""\s*$")) continue;       // a plain literal: Loc_KeysWrittenInCode_Exist
                    int line = 1;
                    for (int i = 0; i < m.Index; i++) if (src[i] == '\n') line++;
                    var table = Regex.Match(arg, @"^\s*([A-Za-z_]\w*)\s*\[");
                    if (table.Success)
                    {
                        var init = Regex.Match(src, @"\b" + table.Groups[1].Value + @"\s*=\s*(?:new\s*(?:string\s*)?\[\s*\]\s*)?\{([^}]*)\}");
                        if (!init.Success) continue;
                        tables++;
                        foreach (Match lit in literal.Matches(init.Groups[1].Value))
                            if (!Loc.Has(lit.Groups[1].Value)) missing.Add(name + ":" + line + " table " + table.Groups[1].Value + " names \"" + lit.Groups[1].Value + "\"");
                        continue;
                    }
                    bool any = false;
                    foreach (Match lit in literal.Matches(arg))
                    {
                        string before = arg.Substring(0, lit.Index).TrimEnd(), after = arg.Substring(lit.Index + lit.Length).TrimStart();
                        if (before.EndsWith("+")) continue;                               // the middle or end of a built key
                        any = true;
                        string key = lit.Groups[1].Value;
                        bool ok = after.StartsWith("+") ? keys.Exists(k => k.StartsWith(key, StringComparison.Ordinal)) : Loc.Has(key);
                        if (!ok) missing.Add(name + ":" + line + " " + (after.StartsWith("+") ? "prefix " : "") + "\"" + key + "\" in Loc." + (src[m.Index + 4] == 'G' ? "Get" : "F") + "(" + arg.Trim() + ")");
                    }
                    if (any) sites++;
                }
            }
            A.True(sites >= 10 && tables >= 2, "the scan saw " + sites + " built or chosen keys and " + tables + " tables");
            A.True(missing.Count == 0, missing.Count + " text keys that code can ask for do not exist:\n    " + string.Join("\n    ", missing));
        }

        [Test] public static void Loc_BaseTable_HasNoDuplicateKeys()
        {
            // 12-26 (N-1): Loc.cs fills its table with ["key"] = ... lines, and a second line with the same key silently
            // replaces the first. "skill_unlocked" stood twice, so a hero reaching Lv.10 was announced with the later,
            // stale sentence ("click the button right of the zone title"). The stream files use Add(), which throws on a
            // repeat; the base table can only be checked from its source text.
            string root = Kit.RepoRoot();
            A.True(root != null, "repo root");
            string src = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "RatRpg", "Assets", "Scripts", "Core", "Loc.cs"));
            var seen = new Dictionary<string, int>();
            var twice = new List<string>();
            int line = 0;
            foreach (var text in src.Split('\n'))
            {
                line++;
                var m = Regex.Match(text, @"^\s*\[""([^""]+)""\]\s*=");
                if (!m.Success) continue;
                string key = m.Groups[1].Value;
                int first;
                if (seen.TryGetValue(key, out first)) twice.Add(key + " (lines " + first + " and " + line + ")");
                else seen[key] = line;
            }
            A.True(seen.Count >= 200, "the scan saw only " + seen.Count + " keys of the base table");
            A.True(twice.Count == 0, "Loc.cs defines a key twice (the later line wins silently): " + string.Join(", ", twice));
            foreach (var key in seen.Keys) A.True(Loc.Has(key), key + " is in the source but not in the table");
        }
    }
}
