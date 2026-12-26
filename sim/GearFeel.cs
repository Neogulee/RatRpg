using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// What gear feels like over time (notes/analysis-1226/gear-share-plan.md): `gearshare` tables 5-9. A meaningful upgrade is
    /// one auto-equip, hand-me-downs included, that lifts the party's damage or hp by Balance.GearUpgradeNotice (GearUpgraded).
    /// </summary>
    public static class GearFeel
    {
        private const double Big = 1.5;
        private static readonly double[] Bands = { 0, 0.5, 1, 2, 3, 5, 8, 12, 20 };
        private const double Hours = 20;

        public sealed class Snap { public int Worn, Legend, Kw, Room, TopStars, Tier, Tags; public double MedRoom, Rarity, Stars; }
        private sealed class One { public RunResult R; public double AllLegend = -1, FirstLegend = -1, AllEpic = -1; public Snap[] At = new Snap[4]; }

        // the only places here that know about stars
        private static int StarsOf(Item it) { return it.Stars; }
        private static double TopStarMult(int bestZone) { return ItemGen.StarsMult(ItemGen.StarCap(bestZone)); }
        private static double StarMultOf(Item it) { return ItemGen.StarsMult(it.Stars); }

        /// <summary>The best this slot could find (top rarity, stars and roll at the best zone so far) over what it wears now.</summary>
        private static double RoomIn(Item it, int bestZone)
        {
            double top = Balance.RarityStatMult[Balance.RarityStatMult.Length - 1] * TopStarMult(bestZone), mine = Balance.RarityStatMult[(int)it.Rarity] * StarMultOf(it);
            if (it.Slot != ItemSlot.Charm) return top * Balance.ItemMainRollMax / Math.Max(1e-9, mine * it.MainRoll);
            var pct = it.Affixes.Where(a => a.Type == AffixType.DmgPct || a.Type == AffixType.HpPct || a.Type == AffixType.GoldPct).ToList(); // a charm has no main stat
            return top * Balance.AffixRollMax / Math.Max(1e-9, mine * (pct.Count == 0 ? 1 : pct.Average(a => a.Roll)));
        }

        /// <summary>What the hired party wears right now.</summary>
        public static Snap Look(Game g)
        {
            var worn = new List<Item>();
            for (int i = 0; i < g.PartySlots; i++) if (g.S.IsHiredAt(i)) for (int k = 0; k < 3; k++) { var it = g.S.GetEquippedAt(i, (ItemSlot)k); if (it != null) worn.Add(it); }
            int zone = Game.ZoneOf(g.S.BestStageEver);
            var rooms = worn.Select(x => RoomIn(x, zone)).OrderBy(x => x).ToList();
            var s = new Snap { Worn = worn.Count };
            for (int t = 0; t < KeywordDef.TagCount; t++) { int tier = g.TagTier((KeywordTag)t); s.Tier = Math.Max(s.Tier, tier); if (tier > 0) s.Tags++; }
            if (worn.Count == 0) return s;
            s.Legend = worn.Count(x => x.Rarity == Rarity.Legendary); s.Kw = worn.Count(x => x.HasKeywords); s.Room = rooms.Count(x => x >= 1.25); s.MedRoom = rooms[rooms.Count / 2];
            s.Rarity = worn.Average(x => (int)x.Rarity); s.Stars = worn.Average(x => StarsOf(x)); s.TopStars = worn.Max(x => StarsOf(x));
            return s;
        }

        /// <summary>Longest stretch (hours) without a meaningful upgrade between two times (seconds), the tail included.</summary>
        public static double Drought(RunResult r, double from, double to)
        {
            double prev = from, best = 0;
            foreach (var u in r.GearUpgrades) { if (u.t < from || u.t > to) continue; best = Math.Max(best, u.t - prev); prev = u.t; }
            return Math.Max(best, to - prev) / 3600;
        }

        private static One RunOne(string who, ulong seed)
        {
            var o = new One(); double next = 0;
            var p = GearShareTool.P(who); p.LogDrops = true;
            o.R = Runner.Run(p, Hours, seed, 0.2, 300, g =>
            {
                double t = g.S.PlayTime;
                if (o.At[2] == null && g.S.EndingReached) o.At[2] = Look(g);
                if (t < next) return;
                next = t + 60;
                if (o.AllLegend < 0)
                {
                    int slots = 0, epic = 0, leg = 0;
                    for (int i = 0; i < g.PartySlots; i++) if (g.S.IsHiredAt(i)) for (int k = 0; k < 3; k++) { var it = g.S.GetEquippedAt(i, (ItemSlot)k); slots++; if (it == null) continue; if (it.Rarity >= Rarity.Epic) epic++; if (it.Rarity == Rarity.Legendary) leg++; }
                    if (leg > 0 && o.FirstLegend < 0) o.FirstLegend = t;
                    if (slots >= 12 && epic == slots && o.AllEpic < 0) o.AllEpic = t;
                    if (slots >= 12 && leg == slots) o.AllLegend = t;
                }
                if (o.At[0] == null && t >= 2 * 3600) o.At[0] = Look(g);
                if (o.At[1] == null && t >= 5 * 3600) o.At[1] = Look(g);
                if (o.At[3] == null && g.S.EndingReached && t >= g.S.EndingPlayTime + 5 * 3600) o.At[3] = Look(g);
            });
            return o;
        }

        private static double Med(IEnumerable<double> xs) { return GearShareTool.Med(xs); }
        private static string H(double v) { return double.IsNaN(v) ? "-" : v.ToString("0.0") + "h"; }

        public static void Moments(int n, string only, Action<string> L)
        {
            var who = new[] { "active", "casual", "idle" };
            var all = new Dictionary<string, One[]>();
            foreach (var w in who) { var rs = new One[n]; Parallel.For(0, n, i => rs[i] = RunOne(w, (ulong)(3000 + i))); all[w] = rs; }
            if (only.Contains("5"))
            {
                L("## 5. 업그레이드 순간 (시간당, 시드 평균)");
                L($"- 의미 있는 업그레이드 = 자동 장착 한 번(물려 입기 포함)에 파티 피해 또는 체력(장부) ×{Balance.GearUpgradeNotice:0.00} 이상, 큰 것 = ×{Big:0.0} 이상. {Hours:0}h까지.");
                L("");
                L("| 봇 | 구간 | 드랍 | 그중 전설 | 드랍을 바로 장착 | 의미 있는 업그레이드 | 큰 것 | 크기(중앙) | 지킴이·투석꾼 몫 |");
                L("|---|---|---|---|---|---|---|---|---|");
                foreach (var w in who)
                {
                    var rows = new List<(string name, Func<RunResult, (double a, double b)> band)>();
                    for (int k = 0; k + 1 < Bands.Length; k++) { double a = Bands[k] * 3600, b = Bands[k + 1] * 3600; rows.Add(($"{Bands[k]:0.#}~{Bands[k + 1]:0.#}h", _ => (a, b))); }
                    rows.Add(("3h~엔딩", r => r.EndingTime > 0 ? (3 * 3600, r.EndingTime) : (0, 0)));
                    rows.Add(("엔딩 전 2h", r => r.EndingTime > 0 ? (Math.Max(0, r.EndingTime - 7200), r.EndingTime) : (0, 0)));
                    rows.Add(("엔딩 뒤 0~5h", r => r.EndingTime > 0 && r.EndingTime + 5 * 3600 <= Hours * 3600 ? (r.EndingTime, r.EndingTime + 5 * 3600) : (0, 0)));
                    rows.Add(("엔딩 뒤 5~10h", r => r.EndingTime > 0 && r.EndingTime + 10 * 3600 <= Hours * 3600 ? (r.EndingTime + 5 * 3600, r.EndingTime + 10 * 3600) : (0, 0)));
                    foreach (var row in rows)
                    {
                        var v = new List<double[]>(); var ups = new List<(double t, double x, int cls)>();
                        foreach (var o in all[w])
                        {
                            var (a, b) = row.band(o.R); if (b <= a) continue;
                            double h = (b - a) / 3600;
                            var d = o.R.Drops.Where(x => x.t >= a && x.t < b).ToList(); var u = o.R.GearUpgrades.Where(x => x.t >= a && x.t < b).ToList();
                            ups.AddRange(u);
                            v.Add(new[] { d.Count / h, d.Count(x => x.rarity == (int)Rarity.Legendary) / h, d.Count(x => x.worn) / h, u.Count / h, u.Count(x => x.x >= Big) / h });
                        }
                        if (v.Count == 0) continue;
                        double A(int k) { return v.Average(x => x[k]); }
                        L($"| {w} | {row.name} | {A(0):0} | {A(1):0.0} | {A(2):0.0} | {A(3):0.00} | {A(4):0.00} | {(ups.Count == 0 ? "-" : "×" + Med(ups.Select(x => x.x)).ToString("0.00"))} | {(ups.Count == 0 ? "-" : (100.0 * ups.Count(x => x.cls <= 1) / ups.Count).ToString("0") + "%")} |");
                    }
                }
                L("");
            }
            if (only.Contains("6"))
            {
                L("## 6. 차는 시각과 가뭄");
                L("");
                L("| 봇 | 엔딩 | 첫 전설 착용 | 전 칸 영웅 이상 | 전 칸 전설 | 가장 긴 가뭄 1h~엔딩 | 〃 엔딩 뒤 10h | 엔딩 뒤 10h 업그레이드 수 |");
                L("|---|---|---|---|---|---|---|---|");
                foreach (var w in who)
                {
                    var rs = all[w];
                    string T(Func<One, double> f) { var v = rs.Select(f).ToList(); int hit = v.Count(x => x >= 0); return hit * 2 < v.Count ? $"{Hours:0}h 안에 없음({hit}/{v.Count})" : H(Med(v.Select(x => x < 0 ? Hours * 3600 : x)) / 3600) + (hit < v.Count ? $"({hit}/{v.Count})" : ""); }
                    var ended = rs.Where(o => o.R.EndingTime > 3600).Select(o => o.R).ToList(); var post = ended.Where(r => r.EndingTime + 36000 <= Hours * 3600).ToList();
                    L($"| {w} | {T(o => o.R.EndingTime)} | {T(o => o.FirstLegend)} | {T(o => o.AllEpic)} | {T(o => o.AllLegend)} | {H(Med(ended.Select(r => Drought(r, 3600, r.EndingTime))))} | {H(Med(post.Select(r => Drought(r, r.EndingTime, r.EndingTime + 36000))))} | {(post.Count == 0 ? "-" : Med(post.Select(r => (double)r.GearUpgrades.Count(u => u.t >= r.EndingTime && u.t < r.EndingTime + 36000))).ToString("0"))} |");
                }
                L("");
            }
            if (only.Contains("7"))
            {
                L("## 7. 남은 여지와 빌드 (입은 장비)");
                L("- 여지 = 지금 평생 최고 지역에서 나올 수 있는 최고 ÷ 입은 것. 여지 있는 칸 = ×1.25 이상 남은 칸.");
                L("");
                L("| 봇 | 시점 | 착용 | 전설 | 평균 등급 | 키워드 장비 | 켜진 태그 | 최고 단계 | 여지 있는 칸 | 여지 중앙 | 평균 별 | 최고 별 |");
                L("|---|---|---|---|---|---|---|---|---|---|---|---|");
                string[] pts = { "2h", "5h", "엔딩", "엔딩+5h" };
                foreach (var w in who)
                    for (int k = 0; k < pts.Length; k++)
                    {
                        var s = all[w].Select(o => o.At[k]).Where(x => x != null).ToList();
                        if (s.Count == 0) continue;
                        L($"| {w} | {pts[k]} | {Med(s.Select(x => (double)x.Worn)):0} | {Med(s.Select(x => (double)x.Legend)):0} | {s.Average(x => x.Rarity):0.00} | {s.Average(x => x.Kw):0.0} | {s.Average(x => x.Tags):0.0} | {s.Average(x => x.Tier):0.0} | {Med(s.Select(x => (double)x.Room)):0} | ×{Med(s.Select(x => x.MedRoom)):0.00} | {s.Average(x => x.Stars):0.0} | {s.Average(x => x.TopStars):0.0} |");
                    }
                L("");
            }
        }

        // ------------------------------------------------------------------ 8. forced builds on a frozen party

        /// <summary>Strip every keyword, then give the first <paramref name="count"/> worn pieces one keyword of the tag each.</summary>
        private static Action<GameState> Force(int tag, int count)
        {
            return s =>
            {
                var pool = tag < 0 ? null : KeywordDef.OfTag((KeywordTag)tag); int given = 0;
                for (int i = 0; i < s.Equipped.Length; i++)
                {
                    var it = s.Equipped[i]; if (it == null) continue;
                    it.Keywords.Clear();
                    if (pool != null && given < count && s.HeroLevels[i / 3] > 0) it.Keywords.Add(pool[given++ % pool.Count]);
                }
            };
        }

        public static void ForcedBuilds(int n, Action<string> L)
        {
            L("## 8. 빌드 몫 (적극형, 훈련을 멈춘 같은 파티의 벽, 스테이지, 키워드를 전부 지운 것 대비, 시드 평균)");
            L("- 강제 빌드 = 입은 장비의 키워드를 지우고 앞 칸부터 N개에 그 태그 키워드를 하나씩. 전설 능력은 그대로. 시드 흔들림 ±2.");
            L("");
            int[] pts = { 1, 2, 4 }, counts = { 2, 4, 6 }; string[] names = { "2h", "5h", "엔딩" };
            var saves = new string[n][];
            Parallel.For(0, n, i => saves[i] = GearShareTool.Checkpoints("active", (ulong)(3000 + i)));
            L("| 시점 | 입은 그대로 | 전설 능력(− 숫자만) | " + string.Join(" | ", Enumerable.Range(0, KeywordDef.TagCount).SelectMany(t => counts.Select(c => (KeywordTag)t + " " + c))) + " |");
            L("|---|---|---|" + string.Concat(Enumerable.Repeat("---|", KeywordDef.TagCount * counts.Length)));
            for (int pi = 0; pi < pts.Length; pi++)
            {
                int k = pts[pi], w = 2 + KeywordDef.TagCount * counts.Length;
                var got = new double[n][];
                Parallel.For(0, n, i =>
                {
                    if (saves[i][k] == null) return;
                    double bare = GearShareTool.Wall(saves[i][k], GearShareTool.Wear.All, Force(-1, 0));
                    var v = new double[w];
                    v[0] = GearShareTool.Wall(saves[i][k], GearShareTool.Wear.All) - bare;
                    v[1] = bare - GearShareTool.Wall(saves[i][k], GearShareTool.Wear.NumbersOnly);
                    for (int t = 0; t < KeywordDef.TagCount; t++) for (int c = 0; c < counts.Length; c++) v[2 + t * counts.Length + c] = GearShareTool.Wall(saves[i][k], GearShareTool.Wear.All, Force(t, counts[c])) - bare;
                    got[i] = v;
                });
                var ok = got.Where(x => x != null).ToList();
                if (ok.Count > 0) L($"| {names[pi]} | " + string.Join(" | ", Enumerable.Range(0, w).Select(j => ok.Average(x => x[j]).ToString("+0.0;-0.0;0"))) + " |");
            }
            L("");
        }

        // ------------------------------------------------------------------ 9. bots that pick a tag

        public static void TagBots(int n, Action<string> L)
        {
            L("## 9. 주력 태그를 고른 봇 / 자동 / 칸별로 섞어 입는 봇 (적극형 12h, 시드 4100~)");
            L("");
            L("| 봇 | 6h·12h 최고 스테이지 평균 | 자동 대비 | 엔딩(중앙) | 5h 최고 단계 | 12h 최고 단계 |");
            L("|---|---|---|---|---|---|");
            var rows = new List<(string name, Action<Persona> set)> { ("자동(손 안 댐)", p => { }) };
            string[] tags = { "불씨", "치즈", "돌", "떼", "사냥", "보물" };
            for (int t = 0; t < tags.Length; t++) { int tt = t; rows.Add(("주력 " + tags[t], p => p.FocusTag = tt)); }
            rows.Add(("섞어 입음", p => p.ShuffleGear = true));
            double basis = 0;
            foreach (var row in rows)
            {
                var rs = new RunResult[n];
                Parallel.For(0, n, i => { var p = Persona.Active(); row.set(p); rs[i] = Runner.Run(p, 12, (ulong)(4100 + i)); });
                double prog = rs.Average(r => (r.BestStageAt(6) + r.BestStageAt(12)) / 2.0); if (basis == 0) basis = prog;
                double Tier(double a, double b) { return rs.Average(r => r.TopTag.Where(x => x.t >= a * 3600 && x.t <= b * 3600).Select(x => (double)x.tier).DefaultIfEmpty(0).Average()); }
                L($"| {row.name} | {prog:0} | {(prog / basis - 1) * 100:+0.0;-0.0;0}% | {Med(rs.Select(r => r.EndingTime < 0 ? 12 : r.EndingTime / 3600)):0.0}h | {Tier(4.5, 5.5):0.0} | {Tier(11, 12):0.0} |");
            }
            L("");
        }
    }
}
