using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// `gearshare [seeds=8] [out.md] [tables=1234567]`: how much of the game is gear. Tables: (1) party power with and without gear at
    /// checkpoints, split into numbers and powers (keywords, synergies, legendaries), (2) progress of bots that never get gear,
    /// (3) the first minutes after a migration, (4) ore income by source and when the village reaches its levels,
    /// (5) upgrade moments an hour, (6) when gear fills up and the longest droughts, (7) room left and the build; on request (8) forced
    /// builds, (9) bots that pick a build tag (GearFeel.cs).
    /// </summary>
    public static class GearShareTool
    {
        private static readonly string[] Who = { "active", "casual", "idle" };
        internal static Persona P(string w) { return w == "casual" ? Persona.Casual() : w == "idle" ? Persona.Idle() : Persona.Active(); }
        private static readonly string[] Points = { "30분", "2h", "5h", "5h 이주 5분 뒤", "엔딩", "엔딩+5h" };

        internal enum Wear { All, NumbersOnly, None }

        private sealed class Row { public double Dps, Hp; public double StagesAll, StagesNumbers; public int Zone, Worn, Legend, Keyworded; public double Rarity; public int TopTier; public double[] ByClass = new double[HeroDef.Count]; }

        public static int Run(string[] args)
        {
            int n = args.Length > 1 ? int.Parse(args[1]) : 8;
            string only = args.Length > 3 ? args[3] : "1234567"; // which tables (8, 9: ask for them)
            var sb = new StringBuilder();
            void L(string s) { sb.AppendLine(s); Console.WriteLine(s); }
            L("명령: `gearshare " + n + "`, 시드 3000~" + (2999 + n) + ", 값은 시드 중앙값.");
            L("");
            if (only.Contains("1")) Power(n, L);
            if (only.Contains("2")) Progress(n, L);
            if (only.Contains("3")) AfterMigration(n, L);
            if (only.Contains("4")) OreFlow(n, L);
            if (only.IndexOfAny("567".ToCharArray()) >= 0) GearFeel.Moments(n, only, L);
            if (only.Contains("8")) GearFeel.ForcedBuilds(n, L);
            if (only.Contains("9")) GearFeel.TagBots(n, L);
            if (args.Length > 2) File.WriteAllText(args[2], sb.ToString());
            return 0;
        }

        internal static double Med(IEnumerable<double> xs)
        {
            var l = xs.Where(x => !double.IsNaN(x)).OrderBy(x => x).ToList();
            return l.Count == 0 ? double.NaN : l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2;
        }

        // ------------------------------------------------------------------ 1. power

        /// <summary>Saves of the party at each checkpoint: at the end of the run going on then (last minute before the migration), where power is what stops it.</summary>
        internal static string[] Checkpoints(string who, ulong seed)
        {
            var got = new string[Points.Length];
            double[] from = { 1800, 2 * 3600, 5 * 3600 };
            string roll = null; double rollAt = 0; int prestiges = 0; bool after5 = false;
            Runner.Run(P(who), 40, seed, 0.2, 300, g =>
            {
                double t = g.S.PlayTime;
                if (got[5] != null) return;
                bool migrated = g.S.Prestiges != prestiges; prestiges = g.S.Prestiges;
                if (got[0] == null && t >= from[0]) got[0] = SaveCodec.Serialize(g.S);
                if (migrated && roll != null)
                {
                    if (got[1] == null && t >= from[1]) got[1] = roll;
                    if (got[2] == null && t >= from[2]) { got[2] = roll; after5 = true; }
                    if (got[4] != null && got[5] == null && t >= g.S.EndingPlayTime + 5 * 3600) got[5] = roll;
                }
                if (after5 && got[3] == null && g.S.RunTime >= 300) got[3] = SaveCodec.Serialize(g.S);
                if (got[4] == null && g.S.EndingReached) got[4] = SaveCodec.Serialize(g.S);
                if (t >= rollAt || migrated) { rollAt = t + 60; roll = SaveCodec.Serialize(g.S); }
            });
            return got;
        }

        internal static Game Load(string save, Wear wear, Action<GameState> change = null)
        {
            var s = SaveCodec.Deserialize(save);
            s.AutoLevel = s.AutoMigrate = s.AutoBuild = s.AutoTalents = false; s.AutoPush = true; s.FrenzyTimer = 0; s.Farming = false; s.FailStreak = 0;
            for (int i = 0; i < GameState.SkillCount; i++) s.SkillActive[i] = 0;
            s.Inventory.Clear();
            for (int i = 0; i < s.Equipped.Length; i++)
            {
                if (s.Equipped[i] == null) continue;
                if (wear == Wear.None) s.Equipped[i] = null;
                else if (wear == Wear.NumbersOnly) { s.Equipped[i].Keywords.Clear(); s.Equipped[i].Legendary = LegendaryEffect.None; }
            }
            if (change != null) change(s);
            var g = new Game(s, 77) { LootEnabled = false, OrdersEnabled = false, RecordCombatEvents = false };
            return g;
        }

        /// <summary>Furthest stage the frozen party (no training, no new gear) reaches in 25 minutes, starting 60 stages back.</summary>
        internal static double Wall(string save, Wear wear, Action<GameState> change = null)
        {
            var g = Load(save, wear, change);
            g.S.Stage = Math.Max(1, g.S.MaxStage - 60); // MaxStage stays: gear follows the run's best zone
            g.ResetCombat();
            int best = g.S.Stage;
            for (int i = 0; i < 25 * 60 * 5; i++) { g.Tick(0.2); g.Events.Clear(); best = Math.Max(best, g.S.Stage); }
            // boss walls come ten stages apart: count how much of the last one it got through, as stages of enemy hp
            if (g.S.WallStage == best) return best + Math.Max(-10, Math.Log(Math.Max(1e-3, 1 - g.S.WallBestHpFrac)) / Math.Log(Balance.EnemyHpGrowth));
            return best;
        }

        private static Row Measure(string save)
        {
            var all = Load(save, Wear.All); var none = Load(save, Wear.None);
            double wAll = Wall(save, Wear.All), wNum = Wall(save, Wear.NumbersOnly), wNone = Wall(save, Wear.None);
            var worn = new List<Item>();
            for (int i = 0; i < all.PartySlots; i++) if (all.S.IsHiredAt(i)) for (int k = 0; k < 3; k++) { var it = all.S.GetEquippedAt(i, (ItemSlot)k); if (it != null) worn.Add(it); }
            int tier = 0; for (int t = 0; t < KeywordDef.TagCount; t++) tier = Math.Max(tier, all.TagTier((KeywordTag)t));
            var by = new double[HeroDef.Count]; // each class's share of the party's hits (sheet numbers: damage / interval x crit)
            for (int i = 0; i < all.PartySlots; i++) if (all.S.IsHiredAt(i)) by[(int)all.SlotClass(i)] += all.SlotDmg(i) / all.SlotInterval(i) * (1 + all.SlotCrit(i) * (all.CritMult - 1));
            double sum = by.Sum(); for (int c = 0; c < by.Length; c++) by[c] /= sum;
            return new Row
            {
                ByClass = by,
                Dps = all.PartyDps() / none.PartyDps(), Hp = all.PartyEhp() / none.PartyEhp(), StagesAll = wAll - wNone, StagesNumbers = wNum - wNone, Zone = all.S.MaxZone,
                Worn = worn.Count, Legend = worn.Count(x => x.Rarity == Rarity.Legendary), Keyworded = worn.Count(x => x.HasKeywords), Rarity = worn.Count == 0 ? 0 : worn.Average(x => (int)x.Rarity), TopTier = tier,
            };
        }

        private static void Power(int n, Action<string> L)
        {
            L("## 1. 전투력 몫 (같은 파티, 장비 있음 ÷ 없음)");
            L("- 피해·체력 비 = 장비 숫자(기본 수치·일반 옵션)만의 몫. 벽 차이 = 훈련을 멈춘 같은 파티가 25분 안에 닿는 가장 먼 스테이지의 차이(키워드·시너지·전설 능력 포함), 배수 = 적 체력 성장^차이.");
            L("- 2h·5h·엔딩+5h는 그 시각 뒤 첫 이주 직전 1분 안의 파티.");
            L("");
            L("| 봇 | 시점 | 지역 | 피해 비 | 체력 비 | 벽 차이(전체) | 그중 숫자 | 그중 키워드·전설 | 전체 배수 | 착용 | 전설 | 키워드 장비 | 평균 등급 | 최고 시너지 단계 | 타격 몫 지킴이/투석꾼/약초사/불씨 |");
            L("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var who in Who)
            {
                var rows = new Row[n, Points.Length];
                Parallel.For(0, n, i =>
                {
                    var saves = Checkpoints(who, (ulong)(3000 + i));
                    for (int k = 0; k < saves.Length; k++) if (saves[k] != null) rows[i, k] = Measure(saves[k]);
                });
                for (int k = 0; k < Points.Length; k++)
                {
                    var r = Enumerable.Range(0, n).Select(i => rows[i, k]).Where(x => x != null).ToList();
                    if (r.Count == 0) continue;
                    double st = Med(r.Select(x => x.StagesAll)), num = Med(r.Select(x => x.StagesNumbers));
                    L($"| {who} | {Points[k]} | {Med(r.Select(x => (double)x.Zone)):0} | {Med(r.Select(x => x.Dps)):0.0}x | {Med(r.Select(x => x.Hp)):0.0}x | {st:0.0} | {num:0.0} | {Med(r.Select(x => x.StagesAll - x.StagesNumbers)):0.0} | {Math.Pow(Balance.EnemyHpGrowth, st):0.0}x | {Med(r.Select(x => (double)x.Worn)):0} | {Med(r.Select(x => (double)x.Legend)):0} | {Med(r.Select(x => (double)x.Keyworded)):0} | {Med(r.Select(x => x.Rarity)):0.0} | {r.Average(x => x.TopTier):0.0} | {string.Join("/", Enumerable.Range(0, HeroDef.Count).Select(c => (100 * r.Average(x => x.ByClass[c])).ToString("0")))}% |");
                }
            }
            L("");
        }

        // ------------------------------------------------------------------ 2. progress

        private static void Progress(int n, Action<string> L)
        {
            L("## 2. 진행 몫 (장비가 없는 봇)");
            L("- 안 입음 = 줍는 족족 녹임(광석은 받음). 드랍 없음 = 드랍·상자에서 장비가 안 나옴(광석도 없음).");
            L("");
            L("| 봇 | 장비 | 12h 최고 스테이지 | 기본 대비 | 엔딩 |");
            L("|---|---|---|---|---|");
            foreach (var who in Who)
            {
                double baseline = 0;
                foreach (var mode in new[] { "기본", "안 입음", "드랍 없음" })
                {
                    var st = new double[n]; var end = new double[n];
                    Parallel.For(0, n, i =>
                    {
                        var p = P(who); p.NoGearKeepOre = mode == "안 입음"; p.NoLoot = mode == "드랍 없음";
                        var r = Runner.Run(p, 48, (ulong)(3000 + i));
                        st[i] = r.BestStageAt(12); end[i] = r.EndingTime < 0 ? 48 : r.EndingTime / 3600;
                    });
                    double m = Med(st); if (mode == "기본") baseline = m;
                    L($"| {who} | {mode} | {m:0} | {100 * (m / baseline - 1):+0.0;-0.0;0}% | {(Med(end) >= 48 ? "48h 넘음" : Med(end).ToString("0.0") + "h")} |");
                }
            }
            L("");
        }

        // ------------------------------------------------------------------ 3. after a migration

        private static void AfterMigration(int n, Action<string> L)
        {
            L("## 3. 이주 직후 속도 (직전 판 최고 스테이지 대비)");
            L("");
            L("| 봇 | 구간 | 이주 5분 뒤 | 15분 뒤 | 이주 간격 | 첫 이주 | 키워드 장비 이주 전→15분 뒤(평균) | 시너지 단계 합 전→15분 뒤(평균) | 단계가 깎인 이주 |");
            L("|---|---|---|---|---|---|---|---|---|");
            foreach (var who in Who)
            {
                var rs = new RunResult[n];
                Parallel.For(0, n, i => rs[i] = Runner.Run(P(who), 20, (ulong)(3000 + i)));
                foreach (var (a, b) in new[] { (0.0, 5.0), (5.0, 12.0), (12.0, 20.0) })
                {
                    var rc = rs.SelectMany(r => r.Reclimbs).Where(x => x.Time >= a * 3600 && x.Time < b * 3600).ToList();
                    var gaps = new List<double>();
                    foreach (var r in rs) for (int i = 1; i < r.PrestigeTimes.Count; i++) if (r.PrestigeTimes[i] >= a * 3600 && r.PrestigeTimes[i] < b * 3600) gaps.Add((r.PrestigeTimes[i] - r.PrestigeTimes[i - 1]) / 60);
                    var bl = rc.Where(x => x.Build != null && x.Build15 != null).ToList();
                    string kept = bl.Count == 0 ? "- | - | -" : $"{bl.Average(x => x.Build[0]):0.00} → {bl.Average(x => x.Build15[0]):0.00} | {bl.Average(x => x.Build[1]):0.00} → {bl.Average(x => x.Build15[1]):0.00} | {100.0 * bl.Count(x => x.Build15[1] < x.Build[1]) / bl.Count:0}%";
                    L($"| {who} | {a:0}~{b:0}h | {Med(rc.Where(x => x.At5 >= 0).Select(x => 100.0 * x.At5 / x.Before)):0}% | {Med(rc.Where(x => x.At15 >= 0).Select(x => 100.0 * x.At15 / x.Before)):0}% | {Med(gaps):0}분 | {(a == 0 ? Med(rs.Select(r => r.FirstPrestigeTime / 60)).ToString("0.0") + "분" : "")} | {kept} |");
                }
            }
            L("");
        }

        // ------------------------------------------------------------------ 4. ore

        private static void OreFlow(int n, Action<string> L)
        {
            L("## 4. 광석 흐름");
            L("");
            L("| 봇 | 구간 | 시간당 광석 | 처치 | 분해 | 이주 보상(12-26 전에는 녹임) | 캠프 | 주문 |");
            L("|---|---|---|---|---|---|---|---|");
            var lv = new StringBuilder();
            const double every = 60; // fine enough to tell 5 % of an hour
            int[] marks = { 5, 10, 20, 30, 40, 50, 60 };
            foreach (var who in Who)
            {
                var rs = new RunResult[n];
                Parallel.For(0, n, i => rs[i] = Runner.Run(P(who), 20, (ulong)(3000 + i), 0.2, every));
                foreach (var (a, b) in new[] { (0.0, 2.0), (2.0, 5.0), (5.0, 10.0), (10.0, 20.0) })
                {
                    // means, so the parts add up to the total
                    var by = new double[5];
                    foreach (var r in rs)
                    {
                        var s0 = r.OreSamples.Last(x => x.t <= a * 3600 + 1); var s1 = r.OreSamples.Last(x => x.t <= b * 3600 + 1);
                        for (int k = 0; k < 5; k++) by[k] += (s1.bySource[k] - (a == 0 ? 0 : s0.bySource[k])) / (b - a) / n;
                    }
                    double sum = by.Sum();
                    L($"| {who} | {a:0}~{b:0}h | {sum:0} | " + string.Join(" | ", by.Select(x => $"{x:0} ({100 * x / sum:0}%)")) + " |");
                }
                lv.Append($"| {who} | " + string.Join(" | ", marks.Select(m => { var ts = rs.Select(r => { var hit = r.OreSamples.FirstOrDefault(x => x.levels >= m); return hit.bySource == null ? 99 : hit.t / 3600; }).ToList(); double md = Med(ts); return md >= 99 ? "-" : md.ToString("0.00") + "h"; })) + " | " + Med(rs.Select(r => (double)r.OreSamples.Last(x => x.t <= 12 * 3600 + 1).levels)).ToString("0") + " |\n");
            }
            L("");
            L("건물 레벨 합이 닿는 시각(식탁 제외):");
            L("");
            L("| 봇 | " + string.Join(" | ", marks) + " | 12h 레벨 합 |");
            L("|---|" + string.Concat(marks.Select(_ => "---|")) + "---|");
            L(lv.ToString().TrimEnd());
            L("");
        }
    }
}
