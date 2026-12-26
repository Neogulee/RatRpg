using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class BalanceReport
    {
        public sealed class MetricResult
        {
            public Target T;
            public double Value;
            public bool InRange { get { return !double.IsNaN(Value) && Value >= T.Min && Value <= T.Max; } }
            public bool Pass { get { return T.Info || InRange; } }
        }

        public static List<string> LastFailed = new List<string>();
        public static bool Silent;

        public static int Run(bool quick, bool noGate)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            ulong[] seeds = quick ? new ulong[] { 42 } : new ulong[] { 42, 7, 1234, 99, 2024 };
            double longH = 60;

            var jobs = new List<(string key, Persona p, double hours, ulong seed)>();
            ulong[] ablationSeeds = quick ? new ulong[] { 42, 7 } : new ulong[] { 42, 7, 1234, 99, 2024, 31337 };
            foreach (var s in seeds)
            {
                jobs.Add(("active", Persona.Active(), longH, s));
                jobs.Add(("casual", Persona.Casual(), longH, s));
                jobs.Add(("idle", Persona.Idle(), longH, s));
                jobs.Add(("mini", Persona.Mini(), 20, s));
            }
            // first-hour gates (first migration, early dead air) sit near their caps: judge them on many short runs, not 5 seeds
            for (int i = 0; i < (quick ? 4 : 24); i++) jobs.Add(("early", Persona.Active(), 1.5, (ulong)(5000 + i)));
            // burrow family (F4): roster strategies on an active player, 16h (rats take hours to gather)
            for (int i = 0; i < (quick ? 3 : 48); i++)
            {
                ulong sd = (ulong)(2500 + i);
                foreach (var st in new[] { AutoPlayer.RosterStrategy.None, AutoPlayer.RosterStrategy.BestStars, AutoPlayer.RosterStrategy.TagMatch })
                {
                    var p = Persona.Active(); p.Roster = st; p.Name = "roster" + st;
                    jobs.Add(("roster" + st, p, 16, sd));
                }
            }
            // expedition table (F3b): the same tag-matching player without it (its pair is rosterTagMatch, same seeds)
            for (int i = 0; i < (quick ? 3 : 24); i++) { var p = Persona.Active(); p.Table = false; p.Name = "noTable"; jobs.Add(("noTable", p, 16, (ulong)(2500 + i))); }
            // skills: small early effect, so many short paired runs (5 seeds gave the sign of the noise)
            for (int i = 0; i < (quick ? 4 : 24); i++)
            {
                jobs.Add(("skillOn", Persona.Active(), 2, (ulong)(1000 + i)));
                jobs.Add(("skillOff", new Persona { Name = "skillOff", CheckInterval = 60, CartClickProb = 0.8, UsesSkills = false }, 2, (ulong)(1000 + i)));
            }
            // housekeeping (DES-01): paired runs with and without ever opening the village / talent screens
            for (int i = 0; i < (quick ? 4 : 24); i++)
            {
                var p = Persona.Active(); p.NeverVisitsMeta = true; p.Name = "untended";
                jobs.Add(("tended", Persona.Active(), 8, (ulong)(6000 + i)));
                jobs.Add(("untended", p, 8, (ulong)(6000 + i)));
            }
            foreach (var s in ablationSeeds)
            {
                jobs.Add(("active6", Persona.Active(), 6, s));
                jobs.Add(("random", Persona.RandomActive(), 6, s));
                jobs.Add(("tradA", new Persona { Name = "tradA", CheckInterval = 60, CartClickProb = 0.8, TraditionPolicy = 0 }, 12, s));
                jobs.Add(("tradB", new Persona { Name = "tradB", CheckInterval = 60, CartClickProb = 0.8, TraditionPolicy = 1 }, 12, s));
                jobs.Add(("tradNone", new Persona { Name = "tradNone", CheckInterval = 60, CartClickProb = 0.8, TraditionPolicy = -2 }, 12, s));
                jobs.Add(("nocart", new Persona { Name = "nocart", CheckInterval = 60, CartClickProb = 0, PupClickProb = 0.8 }, 6, s));
                jobs.Add(("noorders", new Persona { Name = "noorders", CheckInterval = 60, CartClickProb = 0.8, Roster = AutoPlayer.RosterStrategy.TagMatch, NoOrders = true }, 6, s));
                jobs.Add(("nopup", new Persona { Name = "nopup", CheckInterval = 60, CartClickProb = 0.8, PupClickProb = 0 }, 6, s));
                jobs.Add(("nogear", new Persona { Name = "nogear", CheckInterval = 60, CartClickProb = 0.8, NoGear = true }, 6, s));
                for (int h = 0; h < HeroDef.Count; h++)
                {
                    var w = (double[])AutoPlayer.HeroWeights.Clone();
                    w[h] = 0;
                    jobs.Add(("no_hero_" + h, new Persona { Name = "no_hero_" + h, CheckInterval = 60, CartClickProb = 0.8, HeroWeights = w }, 6, s));
                }
            }
            var results = new RunResult[jobs.Count];
            Parallel.For(0, jobs.Count, i =>
            {
                var j = jobs[i];
                results[i] = Runner.Run(j.p, j.hours, j.seed);
            });
            var by = new Dictionary<string, List<RunResult>>();
            for (int i = 0; i < jobs.Count; i++)
            {
                if (!by.TryGetValue(jobs[i].key, out var l)) by[jobs[i].key] = l = new List<RunResult>();
                l.Add(results[i]);
            }

            double Med(IEnumerable<double> xs)
            {
                var a = xs.OrderBy(x => x).ToArray();
                if (a.Length == 0) return double.NaN;
                return a.Length % 2 == 1 ? a[a.Length / 2] : (a[a.Length / 2 - 1] + a[a.Length / 2]) / 2;
            }
            double EndH(RunResult r) { return r.EndingTime < 0 ? double.PositiveInfinity : r.EndingTime / 3600; }
            double StageAt(string k, double h) { return Med(by[k].Select(r => (double)r.BestStageAt(h))); }
            // robust 3~6h progress measure for comparisons (mean over seeds and over hourly checkpoints)
            double Prog(string k) { return by[k].Average(r => (r.BestStageAt(3) + r.BestStageAt(4) + r.BestStageAt(5) + r.BestStageAt(6)) / 4.0); }

            var values = new Dictionary<string, double>();
            values["first_upgrade_s"] = Med(by["active"].Select(r => r.FirstLevelUpTime));
            {
                // how deep each run gets before it migrates (2h+), for the roster comparisons (F4)
                double Wall(string k) { return by[k].Average(r => { var w = r.RunWalls.Where(x => x.t >= 2 * 3600).ToList(); return w.Count > 0 ? w.Average(x => (double)x.stage) : 0; }); }
                double rBase = Wall("rosterNone"), rStars = Wall("rosterBestStars") - rBase, rTag = Wall("rosterTagMatch") - rBase;
                values["roster_tag_vs_stars"] = rStars <= 0 ? (rTag >= rStars ? 9 : 0) : rTag / rStars;
                var swaps = by["rosterBestStars"].Concat(by["rosterTagMatch"]).SelectMany(r => r.SwapDpsRatio).OrderBy(x => x).ToList();
                values["swap_dps_p10"] = swaps.Count == 0 ? 1 : swaps[swaps.Count / 10];
            }
            {
                var off = by["noTable"]; var on = by["rosterTagMatch"].Take(off.Count).ToList(); // both lists run in seed order
                double Prog16(List<RunResult> l) { return l.Average(r => (r.BestStageAt(6) + r.BestStageAt(8) + r.BestStageAt(12) + r.BestStageAt(16)) / 4.0); }
                double Village(List<RunResult> l) { return l.Average(r => (double)r.BuildingSamples.Last(x => x.t <= 12 * 3600).b.Sum()); }
                values["table_value_pct"] = (Prog16(on) / Prog16(off) - 1) * 100;
                values["table_village_keep"] = Village(on) / Village(off);
                values["table_slot6_h"] = Med(on.Select(r => r.SlotTimes.Count > 1 ? r.SlotTimes[1] / 3600 : double.PositiveInfinity));
            }
            {
                var ng = new List<double>();
                foreach (var r in by["active"]) ng.Add(Runner.LongestNoveltyGap(r, 3, out _) / 60);
                values["novelty_gap_min"] = Med(ng);
                // 12-25: the same over twenty hours — the ending comes at five or six, and what turns up after it?
                values["novelty_gap_20h_min"] = Med(by["active"].Select(r => Runner.LongestNoveltyGap(r, 20, out _) / 60));
            }
            values["first_prestige_min"] = Med(by["early"].Select(r => r.FirstPrestigeTime < 0 ? double.PositiveInfinity : r.FirstPrestigeTime / 60));
            values["ending_active_h"] = Med(by["active"].Select(EndH));
            values["ending_casual_h"] = Med(by["casual"].Select(EndH));
            values["ending_idle_h"] = Med(by["idle"].Select(EndH));
            values["ending_idle_vs_active"] = values["ending_idle_h"] / values["ending_active_h"];
            values["deadair_early_min"] = Med(by["early"].Select(r => Runner.LongestDeadAir(r, 0, 3600) / 60));
            {
                double n = 0, h = 0;
                foreach (var r in by["active"]) { var st = Runner.GlanceStats(r, 0.5, 6); n += st.gaps.Count; h += st.onlineHours; }
                values["glance_rate_h"] = h > 0 ? n / h : 0;
                values["glance_quiet_min"] = Med(by["casual"].Select(r => Runner.GlanceStats(r, 0.5, 6).longest / 60));
            }
            values["deadair_mid_min"] = Med(by["active"].Select(r => Runner.LongestDeadAir(r, 3600, 36000) / 60));
            values["walls_active"] = Med(by["active"].Select(r => (double)Runner.CountWalls(r, 15, 36000)));
            values["strategy_gap"] = Prog("active6") / Prog("random");
            values["idle_vs_active"] = StageAt("idle", 20) / StageAt("active", 20);
            values["mini_vs_active"] = StageAt("mini", 20) / StageAt("active", 20);
            double baseStage = Prog("active6");
            double minImpact = double.MaxValue;
            var classImpact = new double[HeroDef.Count];
            for (int h = 0; h < HeroDef.Count; h++)
            {
                classImpact[h] = (1 - Prog("no_hero_" + h) / baseStage) * 100;
                minImpact = Math.Min(minImpact, classImpact[h]);
            }
            values["class_min_impact"] = minImpact;
            values["gear_impact"] = (1 - Prog("nogear") / baseStage) * 100;
            // gear as moments (gear-share-plan): upgrades that move the party's sheet, how often and how long without one
            double UpgradesPerHour(string k, Func<RunResult, (double a, double b)> band) { return Med(by[k].Where(r => r.EndingTime > 0).Select(r => { var (a, b) = band(r); return b <= a ? double.NaN : r.GearUpgrades.Count(x => x.t >= a && x.t < b) * 3600 / (b - a); }).Where(x => !double.IsNaN(x))); }
            values["gear_upgrades_h"] = UpgradesPerHour("active", r => (3 * 3600, r.EndingTime));
            values["gear_upgrades_idle_h"] = UpgradesPerHour("idle", r => (3 * 3600, r.EndingTime));
            values["gear_upgrades_post_h"] = UpgradesPerHour("active", r => (r.EndingTime, r.EndingTime + 36000));
            values["gear_drought_h"] = Med(by["casual"].Where(r => r.EndingTime > 3600).Select(r => GearFeel.Drought(r, 3600, r.EndingTime)));
            values["gear_room_slots"] = Med(by["active"].Where(r => r.RoomSlotsPost >= 0).Select(r => (double)r.RoomSlotsPost));
            values["cart_value"] = (Prog("active6") / Prog("nocart") - 1) * 100;
            values["pup_value"] = (Prog("active6") / Prog("nopup") - 1) * 100;
            values["order_value"] = (Prog("active6") / Prog("noorders") - 1) * 100;
            {
                double n = 0, h = 0;
                foreach (var r in by["active"]) { n += r.OrderTimes.Count(x => x.t >= 1800 && x.t <= 6 * 3600); h += 5.5; }
                values["order_rate_h"] = n / h;
            }
            // skills are cast by hand only until auto-cast unlocks (6th migration, ~3h): after that "noskill" casts too, so measure the hand-cast window
            double ProgEarly(string k) { return by[k].Average(r => (r.BestStageAt(0.5) + r.BestStageAt(1) + r.BestStageAt(1.5) + r.BestStageAt(2)) / 4.0); }
            values["skill_value"] = (ProgEarly("skillOn") / ProgEarly("skillOff") - 1) * 100;
            double Prog48(string k) { return by[k].Average(r => (r.BestStageAt(4) + r.BestStageAt(8)) / 2.0); }
            values["untended_cost"] = (1 - Prog48("untended") / Prog48("tended")) * 100;
            values["run_length_min"] = Med(by["active"].SelectMany(r =>
            {
                var ts = new List<double> { 0 };
                ts.AddRange(r.PrestigeTimes.Where(t => t <= 36000));
                return ts.Zip(ts.Skip(1), (a, b) => (b - a) / 60);
            }));
            values["prestige_payoff"] = Med(by["active"].Select(r =>
            {
                int better = 0, n = 0, best = 0;
                for (int i = 0; i < r.RunMaxStages.Count && r.PrestigeTimes[i] <= 36000; i++)
                {
                    if (i > 0) { n++; if (r.RunMaxStages[i] > best) better++; }
                    best = Math.Max(best, r.RunMaxStages[i]);
                }
                return n == 0 ? 0 : better / (double)n;
            }));
            values["early_events"] = Med(by["active"].Select(r => (double)r.MeaningfulTimes.Count(t => t <= 300)));
            values["reclimb_fraction"] = Med(by["active"].Select(r =>
            {
                var ss = r.Samples.Where(x => x.Time <= 36000 && x.Time > 0).ToList();
                return ss.Count == 0 ? 0 : ss.Count(x => x.MaxStage < 0.5 * x.BestStage) / (double)ss.Count;
            }));
            double ZoneGap(RunResult r)
            {
                double end = r.EndingTime > 0 ? r.EndingTime : r.Hours * 3600;
                double last = 0, gap = 0; int bz = 1;
                foreach (var x in r.Samples)
                {
                    if (x.Time > end) break;
                    int z = Game.ZoneOf(x.BestStage);
                    if (z > bz) { gap = Math.Max(gap, x.Time - last); last = x.Time; bz = z; }
                }
                return Math.Max(gap, end - last) / 3600;
            }
            values["zone_gap_active_h"] = Med(by["active"].Select(ZoneGap));
            values["zone_gap_casual_h"] = Med(by["casual"].Select(ZoneGap));
            values["boss_wall_share"] = Med(by["active"].Select(r => (r.BossFails + r.WipesAtBoss) / (double)Math.Max(1, r.BossFails + r.Wipes)));
            values["fails_per_hour"] = Med(by["active"].Select(r =>
            {
                double online = r.OnlineWindows.Sum(w => Math.Max(0, Math.Min(w.end, 36000) - w.start)) / 3600;
                return online <= 0 ? 0 : r.FailTimes.Count(t => t <= 36000) / online;
            }));
            {
                var ends = by["active"].Select(EndH).Where(x => !double.IsInfinity(x)).ToList();
                values["ending_spread"] = ends.Count < 2 ? 1.0 : ends.Max() / ends.Min();
            }
            var biomeHours = new List<double[]>();
            foreach (var r in by["active"])
            {
                int nb = BiomeDef.All.Length, zpb = BiomeDef.ZonesPerBiome;
                var firstReach = new double[nb + 1];
                for (int b = 0; b <= nb; b++) firstReach[b] = -1;
                foreach (var x in r.Samples)
                {
                    int z = Game.ZoneOf(x.BestStage);
                    for (int b = 0; b <= nb; b++) if (firstReach[b] < 0 && z >= b * zpb + 1) firstReach[b] = x.Time;
                }
                if (r.EndingTime > 0) firstReach[nb] = r.EndingTime;
                var d = new double[nb];
                for (int b = 0; b < nb; b++) d[b] = firstReach[b + 1] < 0 ? double.NaN : (firstReach[b + 1] - firstReach[b]) / 3600;
                biomeHours.Add(d);
            }
            var biomeMed = Enumerable.Range(0, BiomeDef.All.Length).Select(b => Med(biomeHours.Select(d => d[b]).Where(x => !double.IsNaN(x)))).ToArray();
            values["biome_wall"] = biomeMed.Max() / Med(biomeMed);
            {
                double ProgLate(string k) { return by[k].Average(r => (r.BestStageAt(8) + r.BestStageAt(10) + r.BestStageAt(12)) / 3.0); }
                values["tradition_balance"] = ProgLate("tradA") / ProgLate("tradB");
                double ProgMid(string k) { return by[k].Average(r => (r.BestStageAt(3) + r.BestStageAt(4) + r.BestStageAt(5) + r.BestStageAt(6)) / 4.0); }
                values["tradition_value"] = (ProgMid("tradA") + ProgMid("tradB")) / 2 / ProgMid("tradNone");
            }
            values["gear_share"] = Med(by["active"].Select(r => GearShareAt(r)));
            values["post_ending_zones"] = Med(by["active"].Select(r =>
            {
                if (r.EndingTime < 0) return 0.0;
                double t = Math.Min(r.Hours, r.EndingTime / 3600 + 10);
                return Game.ZoneOf(r.BestStageAt(t)) - Balance.FinalZone;
            }));

            var metrics = FunTargets.All.Select(t => new MetricResult { T = t, Value = values.TryGetValue(t.Id, out var v) ? v : double.NaN }).ToList();
            int fails = metrics.Count(m => !m.Pass);
            LastFailed = metrics.Where(m => !m.Pass).Select(m => m.T.Id + "=" + m.Value.ToString("0.##")).ToList();
            if (Silent) return fails;

            // ------------------------------------------------ write report
            string outDir = FindReportsDir();
            Directory.CreateDirectory(outDir);
            var md = new StringBuilder();
            md.AppendLine("# 밸런스 / 재미 리포트");
            md.AppendLine();
            md.AppendLine($"- 생성: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC, 시드 {seeds.Length}개 중앙값, {(quick ? "quick" : "full")} 모드, {sw.Elapsed.TotalSeconds:0.0}s");
            int gated = metrics.Count(m => !m.T.Info);
            md.AppendLine($"- 결과: **{gated - fails}/{gated} 통과** (참고 지표 {metrics.Count - gated}개는 게이트 제외: 시드 간 혼돈이 효과보다 큼)");
            md.AppendLine();
            md.AppendLine("| 지표 | 값 | 목표 | 판정 |");
            md.AppendLine("|---|---|---|---|");
            foreach (var m in metrics)
                md.AppendLine($"| {m.T.Label} | {Fmt(m.Value, m.T.Unit)} | {Fmt(m.T.Min, m.T.Unit)} ~ {Fmt(m.T.Max, m.T.Unit)} | {(m.T.Info ? (m.InRange ? "ℹ️ 참고(범위 안)" : "ℹ️ 참고(범위 밖)") : m.Pass ? "✅" : "❌")} |");
            md.AppendLine();
            md.AppendLine("## 성향별 진행 (중앙값, 최고 지역)");
            md.AppendLine();
            md.AppendLine("| 성향 | 첫 이주 | 엔딩 | 1h | 2h | 5h | 10h | 20h | 40h | 이주 횟수 | 전멸 | 보스 실패 |");
            md.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var k in new[] { "active", "casual", "idle", "random" })
            {
                var rs = by[k];
                string Z(double h) { return h > rs[0].Hours ? "-" : Game.ZoneOf((int)StageAt(k, h)).ToString(); }
                md.AppendLine($"| {k} | {NumberFormat.Duration(Med(rs.Select(r => r.FirstPrestigeTime)))} | {(double.IsInfinity(Med(rs.Select(EndH))) ? "-" : Med(rs.Select(EndH)).ToString("0.0") + "h")} | {Z(1)} | {Z(2)} | {Z(5)} | {Z(10)} | {Z(20)} | {Z(40)} | {Med(rs.Select(r => (double)r.Prestiges))} | {Med(rs.Select(r => (double)r.Wipes))} | {Med(rs.Select(r => (double)r.BossFails))} |");
            }
            md.AppendLine();
            md.AppendLine("## 바이옴별 첫 돌파 시간 (적극형, 중앙값)");
            md.AppendLine();
            for (int b = 0; b < BiomeDef.All.Length; b++) md.AppendLine($"- {BiomeDef.All[b].Key}: {biomeMed[b]:0.00}h");
            md.AppendLine();
            md.AppendLine("## 단골 주문: 종류별 완료 (시간당, 0.5~6시간, 시드 평균)");
            md.AppendLine();
            md.AppendLine("| 성향 | 종 사냥 | 우두머리 | 황금 손님 | 수레 | 각성 | 합계 | 도장 @끝 |");
            md.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var k in new[] { "active", "casual", "idle", "mini" })
            {
                var per = Enumerable.Range(0, Order.KindCount).Select(o => by[k].Average(r => r.OrderTimes.Count(x => x.kind == o && x.t >= 1800 && x.t <= 6 * 3600) / 5.5)).ToArray();
                md.AppendLine($"| {k} | {string.Join(" | ", per.Select(x => x.ToString("0.00")))} | {per.Sum():0.00} | {by[k].Average(r => (double)r.OrderStamps):0} ({by[k][0].Hours:0}h) |");
            }
            md.AppendLine();
            md.AppendLine("## 영웅별 기여도 (해당 영웅을 키우지 않았을 때 3~6시간 평균 진행 감소)");
            md.AppendLine();
            for (int h = 0; h < HeroDef.Count; h++) md.AppendLine($"- {HeroDef.All[h].Key}: {classImpact[h]:0.0}%");
            md.AppendLine();
            var drops = new Dictionary<int, double>();
            foreach (var r in by["active"]) foreach (var kv in r.RarityDrops) { drops.TryGetValue(kv.Key, out var c); drops[kv.Key] = c + kv.Value; }
            double totalDrops = drops.Values.Sum();
            md.AppendLine("## 장비 드랍 분포 (적극형, 전체 시드)");
            md.AppendLine();
            foreach (var kv in drops.OrderBy(k => k.Key)) md.AppendLine($"- {(Rarity)kv.Key}: {kv.Value} ({kv.Value / totalDrops * 100:0.0}%)");
            File.WriteAllText(Path.Combine(outDir, "latest.md"), md.ToString());

            var json = new StringBuilder();
            json.Append("{\"pass\":").Append(fails == 0 ? "true" : "false").Append(",\"metrics\":{");
            json.Append(string.Join(",", metrics.Select(m => "\"" + m.T.Id + "\":{\"value\":" + JsonNum(m.Value) + ",\"min\":" + JsonNum(m.T.Min) + ",\"max\":" + JsonNum(m.T.Max) + ",\"pass\":" + (m.Pass ? "true" : "false") + "}")));
            json.Append("}}");
            File.WriteAllText(Path.Combine(outDir, "latest.json"), json.ToString());

            Console.WriteLine(md.ToString());
            Console.WriteLine($"report written to {outDir}");
            if (fails > 0 && !noGate)
            {
                Console.WriteLine($"BALANCE GATE: {fails} metric(s) out of range");
                return 1;
            }
            return 0;
        }

        private static double GearShareAt(RunResult r) { return r.GearShare; }

        private static string FindReportsDir()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, "RatRpg")) && Directory.Exists(Path.Combine(dir.FullName, "sim")))
                    return Path.Combine(dir.FullName, "reports");
                dir = dir.Parent;
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "reports");
        }

        private static string JsonNum(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "null";
            return v.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private static string Fmt(double v, string unit)
        {
            if (double.IsNaN(v)) return "n/a";
            if (double.IsInfinity(v)) return "미도달";
            switch (unit)
            {
                case "s": return v.ToString("0") + "초";
                case "min": return v.ToString("0.0") + "분";
                case "h": return v.ToString("0.0") + "시간";
                case "%": return v.ToString("0.0") + "%";
                case "count": return v.ToString("0");
                default: return v.ToString("0.00");
            }
        }
    }
}
