using System;
using System.Globalization;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            string cmd = args.Length > 0 ? args[0] : "test";
            bool quick = args.Contains("--quick");
            // Balance overrides: Name=value (what-if experiments without editing Balance.cs)
            foreach (var a in args)
            {
                int eq = a.IndexOf('=');
                if (eq <= 0 || a.StartsWith("-")) continue;
                var f = typeof(Balance).GetField(a.Substring(0, eq)) ?? typeof(AutoPlayer).GetField(a.Substring(0, eq));
                if (f == null) { Console.WriteLine("unknown balance field " + a); return 2; }
                if (f.DeclaringType == typeof(AutoPlayer)) { f.SetValue(null, double.Parse(a.Substring(eq + 1), CultureInfo.InvariantCulture)); continue; }
                var v = a.Substring(eq + 1);
                if (f.FieldType == typeof(int)) f.SetValue(null, int.Parse(v));
                else if (f.FieldType == typeof(int[])) f.SetValue(null, v.Split(',').Select(int.Parse).ToArray());       // SpeciesJoinZones=0,3,6,9
                else if (f.FieldType == typeof(double[])) f.SetValue(null, v.Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray());
                else f.SetValue(null, double.Parse(v, CultureInfo.InvariantCulture));
            }
            args = args.Where(a => a.IndexOf('=') <= 0).ToArray();
            switch (cmd)
            {
                case "test": return TestRunner.RunAll();
                case "balance": return BalanceReport.Run(quick, args.Contains("--no-gate"));
                case "explore": return Explore(args.Length > 1 ? args[1] : "active", args.Length > 2 ? double.Parse(args[2]) : 10);
                case "ablate":
                {
                    int h = int.Parse(args[1]);
                    foreach (var w0 in new[] { false, true })
                    {
                        var p = Persona.Active();
                        if (w0) { p.HeroWeights = (double[])AutoPlayer.HeroWeights.Clone(); p.HeroWeights[h] = 0; }
                        var r = Runner.Run(p, 5, 42);
                        Console.WriteLine($"ablate={w0} best={r.BestStage} wipes={r.Wipes} bossF={r.BossFails} P={r.Prestiges} levels={string.Join(",", r.HeroLevelsAtEnd)}");
                    }
                    return 0;
                }
                case "story":
                {
                    // a readable "what a player sees" log of the first hours, in Korean
                    Loc.Lang = "ko";
                    double hours = args.Length > 1 ? double.Parse(args[1]) : 3;
                    double fromH = args.Length > 2 ? double.Parse(args[2]) : 0; // only log from this hour on
                    var g = Game.NewGame(42);
                    g.RecordCombatEvents = false;
                    double next = 0, lastProg = 0; int lastMax = 0;
                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine(fromH > 0 ? "# 플레이 일지 (적극형 봇, " + fromH + "~" + hours + "시간)" : "# 플레이 일지 (적극형 봇, 처음 " + hours + "시간)");
                    sb.AppendLine();
                    sb.AppendLine("시뮬레이터가 1분마다 확인하는 플레이어처럼 플레이하며 화면에 뜨는 주요 알림을 시간순으로 기록한 것. `dotnet run -- story 3`로 재생성.");
                    sb.AppendLine();
                    sb.AppendLine("| 시간 | 일어난 일 | 상황 |");
                    sb.AppendLine("|---|---|---|");
                    int lines = 0;
                    while (g.S.PlayTime < hours * 3600 && lines < 600)
                    {
                        g.Tick(0.1);
                        if (g.S.MaxStage != lastMax) { lastMax = g.S.MaxStage; lastProg = g.S.PlayTime; }
                        if (g.S.PlayTime >= next)
                        {
                            next += 60; AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); AutoPlayer.TidyInventory(g); AutoPlayer.ChooseTraditions(g);
                            if (AutoPlayer.ShouldPrestige(g, g.S.PlayTime - lastProg)) { g.Prestige(); AutoPlayer.SpendAcorns(g); lastMax = 0; lastProg = g.S.PlayTime; }
                        }
                        if (g.CartVisible && g.CartVisibleTimer < 10) g.ClickCart();
                        foreach (var e in g.Events)
                        {
                            string text = null;
                            switch (e.Type)
                            {
                                case GameEventType.HeroHired: if (e.V >= 1) text = Loc.F("hero_joined", Loc.HeroName((HeroClass)e.A)); break;
                                case GameEventType.HeroMilestone: if (e.S == "first" && Game.AwakeningIsNews((int)e.V)) text = Loc.F("milestone", Loc.HeroName((HeroClass)e.A), (int)e.V); break;
                                case GameEventType.NewZone:
                                    if (e.V >= 1 && BiomeDef.Lap(e.A) >= 1 && (e.A - 1) % Balance.FinalZone == 0) text = Loc.Get("lap_tip_" + Math.Min(4, BiomeDef.Lap(e.A)));
                                    else if (e.V >= 1) text = Loc.F("new_zone", Loc.BiomeTitle(e.A) + " " + e.A);
                                    break;
                                case GameEventType.BiomeEntered: if (e.V >= 1 && Loc.Has("biome_tip_" + e.S)) text = Loc.Get("biome_tip_" + e.S); break;
                                case GameEventType.BossFailed: text = e.V > 0 ? Loc.F("boss_failed_left", NumberFormat.Pct(e.V)) : Loc.Get("boss_failed"); break;
                                case GameEventType.WallCloser: text = Loc.F("wall_closer", NumberFormat.Pct(e.V)); break;
                                case GameEventType.Prestige: text = Loc.F("migrated", NumberFormat.Short(e.V)); break;
                                case GameEventType.PrestigeAvailable: if (e.A < 2) text = Loc.Get("tip_prestige"); break;
                                case GameEventType.AutoLevelUnlocked: text = Loc.Get("tip_auto"); break;
                                case GameEventType.TraditionChosen: text = Loc.F("trad_chosen", Loc.Get("trad_" + e.A + "_" + (int)e.V)); break;
                                case GameEventType.ItemDropped: if (e.V >= 2) { var p2 = e.S.Split(':'); text = Loc.F("legend_drop", Loc.HeroName((HeroClass)int.Parse(p2[0])), Loc.Get("leg_" + p2[1]).Split(':')[0]); } break;
                                case GameEventType.HatUnlocked: text = Loc.F("hat_unlocked", Loc.Get("hat_" + e.S)); break;
                                case GameEventType.BossKilled: if (e.V >= 1 && BiomeDef.IsNamedBossZone(Game.ZoneOf(e.A))) text = Loc.F("boss_down", Loc.EnemyName(e.S)); break;
                                case GameEventType.Ending: text = Loc.Get("ending_title"); break;
                                // 12-25: what the later additions say on screen
                                case GameEventType.RareAppeared: text = Loc.F("rare_appeared", Loc.EnemyName(e.S)); break;
                                case GameEventType.RareCaught: text = Loc.F("rare_caught", Loc.EnemyName(e.S), NumberFormat.Short(e.V), (int)Balance.RareChestKeys); break;
                                case GameEventType.RareEscaped: text = Loc.F("rare_escaped", Loc.EnemyName(e.S)); break;
                                case GameEventType.EliteAppeared: if (e.V >= 1) text = Loc.F("elite_new", Loc.Get(EliteDef.LocKey((EliteAffix)e.A)), Loc.Get(EliteDef.DescLocKey((EliteAffix)e.A))); break;
                                case GameEventType.TrophyGained: text = Loc.F("trophy_gained", Loc.Get(TrophyDef.LocKey(e.A)), TrophyDef.Roman((int)e.V), Game.TrophyEffectText(e.A, (int)e.V)); break;
                            }
                            if (text == null || e.Time < fromH * 3600) continue;
                            sb.AppendLine($"| {NumberFormat.Duration(e.Time)} | {text.Replace("|", "/")} | 지역 {g.S.Zone}, 영웅 Lv {string.Join("/", g.S.HeroLevels.Take(g.PartySlots))} |");
                            lines++;
                        }
                        g.Events.Clear();
                    }
                    System.IO.File.WriteAllText(fromH > 0 ? "../reports/story_mid.md" : "../reports/story.md", sb.ToString());
                    Console.WriteLine("wrote " + (fromH > 0 ? "../reports/story_mid.md" : "../reports/story.md") + " (" + lines + " lines)");
                    return 0;
                }
                case "timeline":
                {
                    double mins = args.Length > 1 ? double.Parse(args[1]) : 40;
                    var g = Game.NewGame(42);
                    g.RecordCombatEvents = false;
                    double next = 0;
                    while (g.S.PlayTime < mins * 60)
                    {
                        g.Tick(0.1);
                        if (g.S.PlayTime >= next) { next += 20; AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); if (AutoPlayer.ShouldPrestige(g, 9999) && g.S.MaxZone >= 8) { g.Prestige(); AutoPlayer.SpendAcorns(g); } }
                        if (g.CartVisible && g.CartVisibleTimer < 10) g.ClickCart();
                        foreach (var e in g.Events)
                        {
                            if (e.Type == GameEventType.NewMaxStage && e.A % 5 != 0) continue;
                            if (e.Type == GameEventType.ItemEquipped && e.V < 2) continue;
                            if (e.Type == GameEventType.ItemDropped && e.A < 3) continue;
                            if (e.Type == GameEventType.CartAppeared || e.Type == GameEventType.CartMissed) continue;
                            Console.WriteLine($"{NumberFormat.Duration(e.Time),8}  {e.Type,-18} A={e.A} V={NumberFormat.Short(e.V)} {e.S}  | stage {g.S.Stage} gold {NumberFormat.Short(g.S.Gold)} lv {string.Join("/", g.S.HeroLevels.Take(g.PartySlots))}");
                        }
                        g.Events.Clear();
                    }
                    return 0;
                }
                case "debugstart":
                {
                    var g = Game.NewGame(42);
                    g.RecordCombatEvents = true;
                    while (g.S.PlayTime < 40)
                    {
                        g.Tick(0.1);
                        foreach (var e in g.Events)
                            if (e.Type == GameEventType.HeroHurt || e.Type == GameEventType.PartyWiped || e.Type == GameEventType.StageCleared)
                                Console.WriteLine($"{g.S.PlayTime:0.0} {e.Type} dmg={e.V:0.0} hp={g.Heroes[0].Hp:0.0}/{g.Heroes[0].MaxHp:0} stage={g.S.Stage} enemies={g.Enemies.Count} lv={g.S.HeroLevels[0]}");
                        g.Events.Clear();
                    }
                    return 0;
                }
                case "wipes":
                {
                    var g = Game.NewGame(42);
                    g.RecordCombatEvents = false;
                    double next = 0, lastProgress = 0; int lastMax = 0;
                    int atMax = 0, below = 0, early = 0, total = 0; var streaks = new int[10];
                    double sinceP = 0;
                    while (g.S.PlayTime < 6 * 3600)
                    {
                        g.Tick(0.2);
                        if (g.S.MaxStage != lastMax) { lastMax = g.S.MaxStage; lastProgress = g.S.PlayTime; }
                        if (g.S.PlayTime >= next) { next += 60; AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); AutoPlayer.TidyInventory(g); if (AutoPlayer.ShouldPrestige(g, g.S.PlayTime - lastProgress)) { g.Prestige(); AutoPlayer.SpendAcorns(g); lastMax = 0; } }
                        foreach (var e in g.Events)
                        {
                            if (e.Type != GameEventType.PartyWiped && e.Type != GameEventType.BossFailed) continue;
                            total++;
                            if (e.A >= g.S.MaxStage) atMax++; else below++;
                            if (g.S.RunTime < 600) early++;
                            streaks[Math.Min(9, g.S.FailStreak)]++;
                        }
                        g.Events.Clear();
                    }
                    Console.WriteLine($"fails={total} atMax={atMax} belowMax={below} first10minOfRun={early} streaks={string.Join(",", streaks)}");
                    return 0;
                }
                case "sensitivity":
                {
                    string[] names = { "EnemyHpGrowth", "EnemyAtkGrowth", "GoldGrowth", "HeroCostGrowth", "MilestoneDmgMult", "MilestoneHpMult",
                        "BossHpMult", "BossAtkMult", "BossTimeLimit", "AcornExponent", "AcornDmgBonus", "ItemDropChance", "ItemMainPerZonePct",
                        "KillsPerStage", "FarmRetrySeconds", "TalentDmgPerLevel", "SlingerMarkPerMilestone", "EmberAuraPerMilestone", "HerbAuraPerMilestone", "HerbHastePerMilestone" };
                    BalanceReport.Silent = true;
                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine("# 밸런스 민감도 (각 값을 ±10% 바꿨을 때 벗어나는 지표)");
                    sb.AppendLine();
                    sb.AppendLine("| 값 | -10% | +10% |");
                    sb.AppendLine("|---|---|---|");
                    foreach (var n in names)
                    {
                        var f = typeof(Balance).GetField(n);
                        object orig = f.GetValue(null);
                        string[] res = new string[2];
                        for (int k = 0; k < 2; k++)
                        {
                            double factor = k == 0 ? 0.9 : 1.1;
                            if (f.FieldType == typeof(int)) f.SetValue(null, (int)Math.Max(1, Math.Round((int)orig * factor)));
                            else
                            {
                                double v = (double)orig;
                                // growth rates: perturb the rate part (1.216 -> 1.216 +-10% of 0.216)
                                double nv = n.EndsWith("Growth") ? 1 + (v - 1) * factor : v * factor;
                                f.SetValue(null, nv);
                            }
                            BalanceReport.Run(true, true);
                            res[k] = BalanceReport.LastFailed.Count == 0 ? "OK" : string.Join(", ", BalanceReport.LastFailed);
                            f.SetValue(null, orig);
                        }
                        sb.AppendLine($"| {n} | {res[0]} | {res[1]} |");
                        Console.WriteLine($"{n,-26} -10%: {res[0]}\n{"",-26} +10%: {res[1]}");
                    }
                    System.IO.File.WriteAllText("../reports/sensitivity.md", sb.ToString());
                    return 0;
                }
                case "tradcheck":
                {
                    foreach (int pol in new[] { 0, 1, -2 })
                    {
                        var r = Runner.Run(new Persona { Name = "t", CheckInterval = 60, Crafts = true, CartClickProb = 0.8, TraditionPolicy = pol }, 6, 42);
                        Console.WriteLine($"policy {pol}: stage@3h {r.BestStageAt(3)} @6h {r.BestStageAt(6)} prestiges {r.Prestiges} firstP {r.FirstPrestigeTime / 60:0}m P-times {string.Join(",", r.PrestigeTimes.Take(10).Select(t => (t / 60).ToString("0")))}");
                    }
                    return 0;
                }
                case "longrun":
                {
                    double hours = args.Length > 1 ? double.Parse(args[1]) : 300;
                    var r = Runner.Run(Persona.Casual(), hours, 5, 0.25, 3600);
                    foreach (var smp in r.Samples.Where((x, i) => i % 24 == 0))
                        Console.WriteLine($"t={smp.Time / 3600,6:0}h best zone {Game.ZoneOf(smp.BestStage),4} gold {smp.Gold:0.00e0} acorns {smp.Acorns:0.00e0} dps {smp.Dps:0.00e0}");
                    var last = r.Samples.Last();
                    bool finite = r.Samples.All(x => !double.IsNaN(x.Dps) && !double.IsInfinity(x.Dps) && !double.IsInfinity(x.Gold) && !double.IsInfinity(x.Acorns));
                    Console.WriteLine("all finite: " + finite);
                    return finite ? 0 : 1;
                }
                case "summary": return Summary(args.Length > 1 ? double.Parse(args[1]) : 40);
                case "tradvalue":
                {
                    // best zone at 6h for each tradition policy over many seeds (median) — tells effect from chaos
                    int n = args.Length > 1 ? int.Parse(args[1]) : 12;
                    var pols = args.Length > 2 ? Array.ConvertAll(args[2].Split(','), int.Parse) : new[] { -2, 0, 1 };
                    foreach (int pol in pols)
                    {
                        var zs = new System.Collections.Generic.List<double>();
                        var extra = new System.Collections.Generic.List<double>(); var wipes = new System.Collections.Generic.List<double>(); var bf = new System.Collections.Generic.List<double>();
                        System.Threading.Tasks.Parallel.For(0, n, i =>
                        {
                            var p = new Persona { Name = "t", CheckInterval = 60, Crafts = true, CartClickProb = 0.8, TraditionPolicy = pol };
                            var r = Runner.Run(p, 6, (ulong)(500 + i));
                            lock (zs) { zs.Add(r.BestStageAt(6) / (double)Balance.StagesPerZone); extra.Add(r.Prestiges); wipes.Add(r.Wipes); bf.Add(r.BossFails); }
                        });
                        zs.Sort();
                        extra.Sort(); wipes.Sort(); bf.Sort();
                        Console.WriteLine($"policy {pol,2}: zone@6h median {zs[n / 2]:0.0}  migrations {extra[n / 2]} wipes {wipes[n / 2]} bossFails {bf[n / 2]}  [{string.Join(" ", zs.ConvertAll(z => z.ToString("0")))}]");
                    }
                    return 0;
                }
                case "runs":
                {
                    // per-migration log for one seed: when, how deep, how many acorns
                    var p = new Persona { Name = "t", CheckInterval = 60, Crafts = true, CartClickProb = 0.8, TraditionPolicy = args.Length > 1 ? int.Parse(args[1]) : -1 };
                    var r = Runner.Run(p, 6, args.Length > 2 ? ulong.Parse(args[2]) : 500);
                    Console.WriteLine(string.Join(" | ", r.RunLog));
                    return 0;
                }
                case "deadtime":
                {
                    // 12-25: how much of the time is each hero lying on the ground? (all play, and only while the party pushes its best stage)
                    int n = args.Length > 1 ? int.Parse(args[1]) : 6;
                    double hoursD = args.Length > 2 ? double.Parse(args[2]) : 8;
                    var dead = new double[HeroDef.Count]; var hired = new double[HeroDef.Count];
                    var deadF = new double[HeroDef.Count]; var hiredF = new double[HeroDef.Count];
                    var lkD = new object();
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        var g = Game.NewGame((ulong)(9100 + i));
                        g.RecordCombatEvents = false;
                        double next = 0, lastProgress = 0; int lastMax = 0;
                        var d = new double[HeroDef.Count]; var h = new double[HeroDef.Count]; var dF = new double[HeroDef.Count]; var hF = new double[HeroDef.Count];
                        while (g.S.PlayTime < hoursD * 3600)
                        {
                            g.Tick(0.2);
                            if (g.S.MaxStage != lastMax) { lastMax = g.S.MaxStage; lastProgress = g.S.PlayTime; }
                            if (g.S.PlayTime >= next) { next += 60; AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); AutoPlayer.TidyInventory(g); if (AutoPlayer.ShouldPrestige(g, g.S.PlayTime - lastProgress)) { g.Prestige(); AutoPlayer.SpendAcorns(g); lastMax = 0; } }
                            g.Events.Clear();
                            bool frontier = g.S.Stage >= g.S.MaxStage - 1 && g.S.PlayTime - lastProgress > 20; // pushing a stage it has not cleared for a while
                            for (int k = 0; k < HeroDef.Count; k++)
                            {
                                if (!g.S.IsHired((HeroClass)k)) continue;
                                h[k] += 0.2; if (!g.Heroes[k].Alive) d[k] += 0.2;
                                if (frontier) { hF[k] += 0.2; if (!g.Heroes[k].Alive) dF[k] += 0.2; }
                            }
                        }
                        lock (lkD) for (int k = 0; k < HeroDef.Count; k++) { dead[k] += d[k]; hired[k] += h[k]; deadF[k] += dF[k]; hiredF[k] += hF[k]; }
                    });
                    for (int k = 0; k < HeroDef.Count; k++)
                        Console.WriteLine($"{(HeroClass)k,-10} down {dead[k] / Math.Max(1, hired[k]):P0} of all play, {deadF[k] / Math.Max(1, hiredF[k]):P0} while stuck at the front ({hiredF[k] / Math.Max(1, hired[k]):P0} of play is there)");
                    return 0;
                }
                case "wallprobe":
                {
                    // 12-25: at each failure, how lopsided is the fight? seconds for the party to kill one regular enemy of that stage,
                    // and how many hits from one such enemy the sturdiest / frailest hired hero can take.
                    var g = Game.NewGame(args.Length > 1 ? ulong.Parse(args[1]) : 42);
                    g.RecordCombatEvents = false;
                    double hoursP = args.Length > 2 ? double.Parse(args[2]) : 6;
                    double next = 0, lastProgress = 0; int lastMax = 0;
                    var ttk = new System.Collections.Generic.List<double>(); var hitsMax = new System.Collections.Generic.List<double>(); var hitsMin = new System.Collections.Generic.List<double>(); var bossSec = new System.Collections.Generic.List<double>();
                    while (g.S.PlayTime < hoursP * 3600)
                    {
                        g.Tick(0.2);
                        if (g.S.MaxStage != lastMax) { lastMax = g.S.MaxStage; lastProgress = g.S.PlayTime; }
                        if (g.S.PlayTime >= next) { next += 60; AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); AutoPlayer.TidyInventory(g); if (AutoPlayer.ShouldPrestige(g, g.S.PlayTime - lastProgress)) { g.Prestige(); AutoPlayer.SpendAcorns(g); lastMax = 0; } }
                        foreach (var e in g.Events)
                        {
                            if (e.Type != GameEventType.PartyWiped && e.Type != GameEventType.BossFailed) continue;
                            double dps = g.PartyDps(), hp = Game.EnemyHp(e.A), atk = Game.EnemyAtk(e.A);
                            double hi = 0, lo = double.MaxValue;
                            for (int i = 0; i < HeroDef.Count; i++)
                                if (g.S.IsHired((HeroClass)i)) { double m = g.HeroMaxHp((HeroClass)i); hi = Math.Max(hi, m); lo = Math.Min(lo, m); }
                            ttk.Add(hp / dps); hitsMax.Add(hi / atk); hitsMin.Add(lo / atk);
                            if (ttk.Count % 8 == 1)
                            {
                                var sbp = new System.Text.StringBuilder($"  t={g.S.PlayTime / 3600:0.0}h stage {e.A} {e.Type}: ");
                                for (int i = 0; i < HeroDef.Count; i++)
                                    if (g.S.IsHired((HeroClass)i)) sbp.Append($"{(HeroClass)i} L{g.S.HeroLevels[i]} hp×{g.HeroMaxHp((HeroClass)i) / atk:0.0} dmg{g.HeroDmg((HeroClass)i) / g.HeroInterval((HeroClass)i) / dps:P0} | ");
                                Console.WriteLine(sbp.ToString());
                            }
                            int bossStage = (e.A + Balance.StagesPerZone - 1) / Balance.StagesPerZone * Balance.StagesPerZone;
                            bossSec.Add(Game.EnemyHp(bossStage) * Game.BossHpMultAt(Game.ZoneOf(bossStage)) / dps);
                        }
                        g.Events.Clear();
                    }
                    Func<System.Collections.Generic.List<double>, string> q = l => { l.Sort(); return l.Count == 0 ? "-" : $"{l[l.Count / 4]:0.00} / {l[l.Count / 2]:0.00} / {l[l.Count * 3 / 4]:0.00}"; };
                    Console.WriteLine($"at {ttk.Count} failures (quartiles 25/50/75):");
                    Console.WriteLine($"  seconds of sheet dps to kill one regular enemy   {q(ttk)}");
                    Console.WriteLine($"  seconds of sheet dps to kill that zone's boss     {q(bossSec)}");
                    Console.WriteLine($"  hits the sturdiest hero takes from one enemy      {q(hitsMax)}");
                    Console.WriteLine($"  hits the frailest hero takes from one enemy       {q(hitsMin)}");
                    return 0;
                }
                case "walls":
                {
                    // 12-25: what stops a run — the boss's clock, the boss killing the party, or regular enemies?
                    int n = args.Length > 1 ? int.Parse(args[1]) : 8;
                    double hours = args.Length > 2 ? double.Parse(args[2]) : 10;
                    double timeouts = 0, bossWipes = 0, fieldWipes = 0;
                    var slots = new double[Balance.StagesPerZone];
                    var byAffix = new double[EliteDef.Count + 2]; var killsByAffix = new double[EliteDef.Count + 2]; // [0] none, [1..6], [7] named
                    double[] segEdge = { 0, 2, 5, 10, 20, 40, 1e9 }; var segBoss = new double[6]; var segAll = new double[6];
                    var clock = new System.Collections.Generic.List<double>();
                    var gapsFirst = new System.Collections.Generic.List<double>(); var gapsOther = new System.Collections.Generic.List<double>();   // seconds between back-to-back failures at one stage
                    var lk = new object();
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        var r = Runner.Run(Persona.Active(), hours, (ulong)(5200 + i));
                        lock (lk) { timeouts += r.BossFails; bossWipes += r.WipesAtBoss; fieldWipes += r.Wipes - r.WipesAtBoss; for (int k = 0; k < slots.Length; k++) slots[k] += r.WipeBySlot[k];
                            clock.AddRange(r.FrontierBossClockUsed);
                            for (int k = 0; k < r.FailTimes.Count; k++)
                                if (r.FailStages[k] % Balance.StagesPerZone == 0)
                                {
                                    int fz = Game.ZoneOf(r.FailStages[k]);
                                    byAffix[BiomeDef.IsNamedBossZone(fz) ? EliteDef.Count + 1 : (int)EliteDef.ForZone(fz)]++;
                                }
                            foreach (var bk in r.BossKillTimes)
                                if (bk.firstEver || true)
                                {
                                    int kz = Game.ZoneOf(bk.stage);
                                    killsByAffix[BiomeDef.IsNamedBossZone(kz) ? EliteDef.Count + 1 : (int)EliteDef.ForZone(kz)]++;
                                }
                            for (int k = 0; k < r.FailTimes.Count; k++)
                                for (int sgi = 0; sgi < 6; sgi++)
                                    if (r.FailTimes[k] >= segEdge[sgi] * 3600 && r.FailTimes[k] < segEdge[sgi + 1] * 3600) { segAll[sgi]++; if (r.FailStages[k] % Balance.StagesPerZone == 0) segBoss[sgi]++; }
                            for (int k = 1; k < r.FailTimes.Count; k++)
                                if (r.FailStages[k] == r.FailStages[k - 1])
                                    (r.FailStages[k] % Balance.StagesPerZone == 1 ? gapsFirst : gapsOther).Add(r.FailTimes[k] - r.FailTimes[k - 1]);
                        }
                    });
                    double all = Math.Max(1, timeouts + bossWipes + fieldWipes);
                    Console.WriteLine($"per run-hour: boss clock ran out {timeouts / n / hours:0.0} ({timeouts / all:P0}), wiped by a boss {bossWipes / n / hours:0.0} ({bossWipes / all:P0}), wiped by regular enemies {fieldWipes / n / hours:0.0} ({fieldWipes / all:P0})");
                    var sb = new System.Text.StringBuilder("wipes by stage within the zone (1..9, then the boss stage): ");
                    for (int k = 1; k <= slots.Length; k++) sb.Append($"{slots[k % slots.Length] / Math.Max(1, bossWipes + fieldWipes):P0} ");
                    Console.WriteLine(sb.ToString());
                    gapsFirst.Sort(); gapsOther.Sort();
                    Func<System.Collections.Generic.List<double>, string> med = l => l.Count == 0 ? "-" : $"{l[l.Count / 2]:0} s (n={l.Count})";
                    var af = new System.Text.StringBuilder("boss failures per 100 boss kills, by temperament: ");
                    for (int a = 0; a < byAffix.Length; a++)
                        af.Append($"{(a == 0 ? "plain" : a == EliteDef.Count + 1 ? "named" : ((EliteAffix)a).ToString())} {100 * byAffix[a] / Math.Max(1, killsByAffix[a]):0.0} (n={byAffix[a]})  ");
                    Console.WriteLine(af.ToString());
                    var sg = new System.Text.StringBuilder("share of failures at a boss, by play time: ");
                    for (int sgi = 0; sgi < 6; sgi++) if (segAll[sgi] > 0) sg.Append($"{segEdge[sgi]}-{(segEdge[sgi + 1] > 1e8 ? "" : segEdge[sgi + 1].ToString())}h {segBoss[sgi] / segAll[sgi]:P0} (n={segAll[sgi]})  ");
                    Console.WriteLine(sg.ToString());
                    clock.Sort();
                    if (clock.Count > 0) Console.WriteLine($"frontier bosses beaten: share of the clock used — median {clock[clock.Count / 2]:P0}, 90th pct {clock[clock.Count * 9 / 10]:P0}, over half the clock {clock.Count(c => c > 0.5) / (double)clock.Count:P0} (n={clock.Count})");
                    Console.WriteLine($"median gap between repeat failures at one stage: a zone's first stage {med(gapsFirst)}, any other stage {med(gapsOther)}");
                    return 0;
                }
                case "failrate":
                {
                    // failures per online hour, before vs after the ending (active persona, several seeds)
                    int n = args.Length > 1 ? int.Parse(args[1]) : 6;
                    double pre = 0, post = 0, preH = 0, postH = 0;
                    var lk = new object();
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        var r = Runner.Run(Persona.Active(), 40, (ulong)(700 + i));
                        double end = r.EndingTime < 0 ? 40 * 3600 : r.EndingTime;
                        double a = 0, b = 0;
                        foreach (var t in r.FailTimes) if (t < end) a++; else b++;
                        lock (lk) { pre += a; post += b; preH += end / 3600; postH += 40 - end / 3600; }
                    });
                    Console.WriteLine($"failures/h before ending {pre / preH:0.0}, after {post / Math.Max(1, postH):0.0} (wall-clock incl. offline)");
                    return 0;
                }
                case "gearcheck":
                {
                    // does choosing gear matter? (a) progress when the wearer of each item is random,
                    // (b) how often a hero already wears 2-3 items from one biome (would a biome set bonus be a choice or a freebie?)
                    int n = args.Length > 1 ? int.Parse(args[1]) : 6;
                    double hours = args.Length > 2 ? double.Parse(args[2]) : 6;
                    foreach (var mode in new[] { "normal", "shuffle", "nogear" })
                    {
                        var zs = new System.Collections.Generic.List<double>();
                        var same = new int[4];
                        System.Threading.Tasks.Parallel.For(0, n, i =>
                        {
                            var p = Persona.Active();
                            p.ShuffleGear = mode == "shuffle"; p.NoGear = mode == "nogear";
                            var r = Runner.Run(p, hours, (ulong)(700 + i));
                            lock (zs) { zs.Add(r.BestStageAt(hours) / (double)Balance.StagesPerZone); foreach (var c in r.SameBiomeMax) same[c]++; }
                        });
                        zs.Sort();
                        int tot = same[0] + same[1] + same[2] + same[3];
                        Console.WriteLine($"{mode,-8} zone@{hours}h median {zs[n / 2]:0.0}  (min {zs[0]:0.0} max {zs[n - 1]:0.0})" +
                            (mode == "nogear" ? "" : $"  same-biome items per hero: 3={100.0 * same[3] / tot:0}% 2={100.0 * same[2] / tot:0}% 1={100.0 * same[1] / tot:0}% 0={100.0 * same[0] / tot:0}%"));
                    }
                    return 0;
                }
                case "gearshare": return GearShareTool.Run(args);
                case "skillvalue":
                {
                    // progress gain from active skills (3~6h average best stage, like the report's skill_value) for how they are cast
                    int n = args.Length > 1 ? int.Parse(args[1]) : 10;
                    double h0 = args.Length > 2 ? double.Parse(args[2]) : 3, h1 = args.Length > 3 ? double.Parse(args[3]) : 6;
                    var modes = new[] { "none", "dumb", "smart" };
                    var prog = new double[modes.Length][];
                    for (int m = 0; m < modes.Length; m++)
                    {
                        prog[m] = new double[n];
                        int mm = m;
                        System.Threading.Tasks.Parallel.For(0, n, i =>
                        {
                            var p = Persona.Active();
                            p.UsesSkills = mm > 0; p.SmartSkills = mm == 2;
                            var r = Runner.Run(p, h1, (ulong)(1000 + i));
                            double sum = 0; int k = 0;
                            for (int q = 0; q <= 3; q++) { sum += r.BestStageAt(h0 + (h1 - h0) * q / 3); k++; }
                            prog[mm][i] = sum / k;
                        });
                    }
                    for (int m = 1; m < modes.Length; m++)
                        Console.WriteLine($"{modes[m],-6} vs none: {(prog[m].Average() / prog[0].Average() - 1) * 100:+0.0;-0.0}%  (paired seeds better: {Enumerable.Range(0, n).Count(i => prog[m][i] > prog[0][i])}/{n})");
                    return 0;
                }
                case "novelty":
                {
                    // longest stretch without anything new (no awakenings/new zones), first H hours; and one seed's timeline
                    string who = args.Length > 1 ? args[1] : "active";
                    int n = args.Length > 2 ? int.Parse(args[2]) : 12;
                    double hours = args.Length > 3 ? double.Parse(args[3]) : 3;
                    var gaps = new double[n]; var ats = new double[n]; var lists = new System.Collections.Generic.List<(double t, string key)>[n];
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        var p = who == "casual" ? Persona.Casual() : who == "idle" ? Persona.Idle() : Persona.Active();
                        var r = Runner.Run(p, hours, (ulong)(3100 + i));
                        gaps[i] = Runner.LongestNoveltyGap(r, hours, out ats[i]) / 60; lists[i] = r.NoveltyTimes;
                    });
                    for (int i = 0; i < n; i++) Console.WriteLine($"seed {3100 + i}: longest {gaps[i],5:0.0} min from {ats[i] / 60,5:0.0}m  ({lists[i].Count(x => x.t <= hours * 3600)} novelties)");
                    var sorted = gaps.OrderBy(x => x).ToArray();
                    Console.WriteLine($"median {sorted[n / 2]:0.0} min, max {sorted[n - 1]:0.0}");
                    Console.WriteLine("seed 3100 timeline: " + string.Join("  ", lists[0].Where(x => x.t <= hours * 3600).Select(x => $"{x.t / 60:0}m {x.key}")));
                    return 0;
                }
                case "roster":
                {
                    // burrow family bots (F4): run walls 2h+, 3~6h progress, members, swap DPS drop
                    int n = args.Length > 1 ? int.Parse(args[1]) : 12;
                    double hours = args.Length > 2 ? double.Parse(args[2]) : 8;
                    var rows = new[] { AutoPlayer.RosterStrategy.None, AutoPlayer.RosterStrategy.BestStars, AutoPlayer.RosterStrategy.TagMatch, AutoPlayer.RosterStrategy.Random };
                    double baseWall = 0;
                    foreach (var st in rows)
                    {
                        var walls = new double[n]; var prog = new double[n]; var mem = new double[n];
                        var ratios = new System.Collections.Generic.List<double>();
                        System.Threading.Tasks.Parallel.For(0, n, i =>
                        {
                            var p = Persona.Active(); p.Roster = st;
                            var r = Runner.Run(p, hours, (ulong)(2500 + i));
                            var w = r.RunWalls.Where(x => x.t >= 2 * 3600).ToList();
                            walls[i] = w.Count > 0 ? w.Average(x => (double)x.stage) : 0;
                            prog[i] = (r.BestStageAt(hours / 2) + r.BestStageAt(hours)) / 2;
                            mem[i] = r.MembersAtEnd;
                            lock (ratios) ratios.AddRange(r.SwapDpsRatio);
                        });
                        ratios.Sort();
                        double wl = walls.Average();
                        if (st == AutoPlayer.RosterStrategy.None) baseWall = wl;
                        string drop = ratios.Count == 0 ? "-" : $"median {ratios[ratios.Count / 2]:0.00} p10 {ratios[ratios.Count / 10]:0.00} worst {ratios[0]:0.00} (n {ratios.Count})";
                        Console.WriteLine($"{st,-10} runWall {wl,6:0.0} ({wl - baseWall:+0.0;-0.0})  prog {prog.Average(),6:0.0}  members {mem.Average(),4:0.0}  swap DPS after/before {drop}");
                    }
                    return 0;
                }
                case "tags":
                {
                    // 12-25 focus tag: does the chest tag a player picks matter, and is one tag simply the best?
                    // rows: Auto (follows the party) then each tag; progress = mean of best stage at H/2 and H; wall = mean stage where runs got stuck after 2 h
                    int n = args.Length > 1 ? int.Parse(args[1]) : 12;
                    double hours = args.Length > 2 ? double.Parse(args[2]) : 8;
                    double baseProg = 0;
                    int only = args.Length > 3 ? int.Parse(args[3]) : -2; // one tag's row (plus Auto): tags 12 8 4
                    for (int tag = -1; tag < KeywordDef.TagCount; tag++)
                    {
                        if (only > -2 && tag >= 0 && tag != only) continue;
                        var prog = new double[n]; var walls = new double[n];
                        System.Threading.Tasks.Parallel.For(0, n, i =>
                        {
                            var p = Persona.Active(); p.FocusTag = tag;
                            var r = Runner.Run(p, hours, (ulong)(4100 + i));
                            prog[i] = (r.BestStageAt(hours / 2) + r.BestStageAt(hours)) / 2.0;
                            var w = r.RunWalls.Where(x => x.t >= 2 * 3600).ToList();
                            walls[i] = w.Count > 0 ? w.Average(x => (double)x.stage) : 0;
                        });
                        if (tag < 0) baseProg = prog.Average();
                        Console.WriteLine($"{(tag < 0 ? "Auto" : ((KeywordTag)tag).ToString()),-9} prog {prog.Average(),6:0.0} ({(prog.Average() / baseProg - 1) * 100:+0.0;-0.0}%)  runWall {walls.Average(),6:0.0}");
                    }
                    return 0;
                }
                case "bosskills":
                {
                    // how often bosses fall (to size the chest economy): per hour, all / first-time-ever / new-best-this-run
                    string who = args.Length > 1 ? args[1] : "active";
                    int n = args.Length > 2 ? int.Parse(args[2]) : 6;
                    double[] edges = { 0, 1, 2, 4, 6, 10, 20 };
                    var all = new double[edges.Length - 1]; var first = new double[edges.Length - 1];
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        var p = who == "casual" ? Persona.Casual() : who == "idle" ? Persona.Idle() : Persona.Active();
                        var r = Runner.Run(p, edges[edges.Length - 1], (ulong)(300 + i));
                        lock (all)
                            foreach (var b in r.BossKillTimes)
                                for (int j = 0; j < edges.Length - 1; j++)
                                    if (b.t >= edges[j] * 3600 && b.t < edges[j + 1] * 3600) { all[j]++; if (b.firstEver) first[j]++; }
                    });
                    Console.WriteLine($"{who}: boss kills per hour (mean of {n})");
                    for (int j = 0; j < edges.Length - 1; j++)
                    {
                        double h = (edges[j + 1] - edges[j]) * n;
                        Console.WriteLine($"  {edges[j],4}-{edges[j + 1],-4}h  all {all[j] / h,6:0.0}   first-ever {first[j] / h,5:0.0}");
                    }
                    return 0;
                }
                case "village":
                {
                    // village building levels over play time (median over seeds), to pick the camp art stage thresholds
                    string who = args.Length > 1 ? args[1] : "casual";
                    int n = args.Length > 2 ? int.Parse(args[2]) : 8;
                    double[] hs = { 0.5, 1, 2, 4, 8, 16, 40, 100 };
                    var lv = new int[Enums.BuildingCount, hs.Length, n];
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        var p = who == "active" ? Persona.Active() : who == "idle" ? Persona.Idle() : who == "mini" ? Persona.Mini() : Persona.Casual();
                        var r = Runner.Run(p, hs[hs.Length - 1], (ulong)(600 + i), 0.25, 600);
                        for (int j = 0; j < hs.Length; j++)
                        {
                            var smp = r.BuildingSamples.LastOrDefault(x => x.t <= hs[j] * 3600);
                            for (int b = 0; b < Enums.BuildingCount; b++) lv[b, j, i] = smp.b == null ? 0 : smp.b[b];
                        }
                    });
                    Console.WriteLine($"{who}: building level (median of {n})   " + string.Join("", hs.Select(h => $"{h + "h",6}")));
                    for (int b = 0; b < Enums.BuildingCount; b++)
                    {
                        var row = new System.Text.StringBuilder($"{(BuildingType)b,-14}");
                        for (int j = 0; j < hs.Length; j++) { var c = new int[n]; for (int i = 0; i < n; i++) c[i] = lv[b, j, i]; Array.Sort(c); row.Append($"{c[n / 2],6}"); }
                        Console.WriteLine(row);
                    }
                    return 0;
                }
                case "slots":
                {
                    // F3b: what the expedition table's free slots are worth. slots N H [active|casual|idle]: no table / bot's pick / one class only
                    int n = args.Length > 1 ? int.Parse(args[1]) : 12;
                    double H = args.Length > 2 ? double.Parse(args[2]) : 12;
                    string who = args.Length > 3 && !args[3].Contains('=') ? args[3] : "active";
                    Persona P() { return who == "casual" ? Persona.Casual() : who == "idle" ? Persona.Idle() : Persona.Active(); }
                    var kinds = new (string name, Action<Persona> set)[]
                    {
                        ("none", p => p.Table = false), ("bot", p => { }),
                        ("digger", p => p.FreeSlotClass = HeroClass.Digger), ("slinger", p => p.FreeSlotClass = HeroClass.Slinger),
                        ("herbalist", p => p.FreeSlotClass = HeroClass.Herbalist), ("embermage", p => p.FreeSlotClass = HeroClass.EmberMage),
                    };
                    var rs = new RunResult[kinds.Length, n];
                    System.Threading.Tasks.Parallel.For(0, kinds.Length * n, i => { var p = P(); kinds[i / n].set(p); rs[i / n, i % n] = Runner.Run(p, H, (ulong)(7000 + i % n)); });
                    double Med(System.Collections.Generic.IEnumerable<double> xs) { var a = xs.OrderBy(x => x).ToArray(); return a.Length == 0 ? double.NaN : a[a.Length / 2]; }
                    double[] hs = new[] { 2.0, 3, 4, 6, 8, 12, 16, 24, 40 }.Where(h => h <= H).ToArray();
                    Console.WriteLine($"{who}, {n} seeds, {H}h. mean best stage at " + string.Join("/", hs) + "h; median slot times and ending; other buildings' levels and free slots' dps share at the end");
                    for (int k = 0; k < kinds.Length; k++)
                    {
                        var row = Enumerable.Range(0, n).Select(i => rs[k, i]).ToArray();
                        Console.WriteLine($"{kinds[k].name,-10} {string.Join(" ", hs.Select(h => $"{row.Average(r => (double)r.BestStageAt(h)),6:0.0}"))}  slot5 {Med(row.Select(r => r.SlotTimes.Count > 0 ? r.SlotTimes[0] / 3600 : 999)):0.0}h slot6 {Med(row.Select(r => r.SlotTimes.Count > 1 ? r.SlotTimes[1] / 3600 : 999)):0.0}h  ending {Med(row.Select(r => r.EndingTime < 0 ? 999 : r.EndingTime / 3600)):0.0}h  bld {row.Average(r => (double)r.BuildingSamples.Last().b.Sum()):0.0}  share {row.Average(r => r.FreeSlotShare.Last().share) * 100:0}%");
                    }
                    return 0;
                }
                case "pupvalue":
                {
                    // lost pup: progress gain from rescuing (paired seeds), pups per online hour, acorns per rescue
                    int n = args.Length > 1 ? int.Parse(args[1]) : 12;
                    double h0 = args.Length > 2 ? double.Parse(args[2]) : 3, h1 = args.Length > 3 ? double.Parse(args[3]) : 6;
                    var on = new double[n]; var off = new double[n]; int seen = 0, saved = 0; double onlineH = 0;
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        var a = Runner.Run(Persona.Active(), h1, (ulong)(900 + i));
                        var pb = Persona.Active(); pb.PupClickProb = 0;
                        var b = Runner.Run(pb, h1, (ulong)(900 + i));
                        double P(RunResult r) { double s2 = 0; for (int q = 0; q <= 3; q++) s2 += r.BestStageAt(h0 + (h1 - h0) * q / 3); return s2 / 4; }
                        on[i] = P(a); off[i] = P(b);
                        lock (on) { seen += a.PupsSeen; saved += a.PupsRescued; onlineH += a.OnlineWindows.Sum(w => Math.Min(w.end, h1 * 3600) - w.start) / 3600; }
                    });
                    Console.WriteLine($"rescue vs ignore {h0}~{h1}h: {(on.Average() / off.Average() - 1) * 100:+0.0;-0.0}%  (paired better {Enumerable.Range(0, n).Count(i => on[i] > off[i])}/{n}), pups seen {seen / onlineH:0.0}/h, rescued {saved}");
                    return 0;
                }
                case "orders":
                {
                    // 12-25 regulars' orders: filled per hour by kind and by stretch of the game, and the ending with / without the board (paired seeds)
                    string who = args.Length > 1 ? args[1] : "active";
                    int n = args.Length > 2 ? int.Parse(args[2]) : 12;
                    double[] cut = { 0, 40.0 / 60, 2, 4, 8, 12 };
                    Persona P() { return who == "casual" ? Persona.Casual() : who == "idle" ? Persona.Idle() : who == "mini" ? Persona.Mini() : Persona.Active(); }
                    var on = new RunResult[n]; var off = new RunResult[n];
                    System.Threading.Tasks.Parallel.For(0, n * 2, i =>
                    {
                        var p = P(); p.NoOrders = i % 2 == 1;
                        var r = Runner.Run(p, cut[cut.Length - 1], (ulong)(500 + i / 2));
                        if (i % 2 == 1) off[i / 2] = r; else on[i / 2] = r;
                    });
                    Console.WriteLine($"{who}: orders filled per hour (mean of {n})   hunt  bosses  golden  carts  awaken   all");
                    for (int c = 0; c + 1 < cut.Length; c++)
                    {
                        var k = new double[Order.KindCount];
                        foreach (var r in on) foreach (var x in r.OrderTimes) if (x.t >= cut[c] * 3600 && x.t < cut[c + 1] * 3600) k[x.kind] += 1 / (cut[c + 1] - cut[c]) / n;
                        Console.WriteLine($"  {cut[c],4:0.0} ~ {cut[c + 1],4:0.0}h                          " + string.Join("", k.Select(x => $"{x,8:0.00}")) + $"{k.Sum(),8:0.00}");
                    }
                    double Mid(System.Collections.Generic.IEnumerable<double> xs) { var a = xs.OrderBy(x => x).ToArray(); return a[a.Length / 2]; }
                    double End(RunResult r) { return r.EndingTime < 0 ? 99 : r.EndingTime / 3600; }
                    double Avg(RunResult r) { return (r.BestStageAt(3) + r.BestStageAt(4) + r.BestStageAt(5) + r.BestStageAt(6)) / 4.0; }
                    Console.WriteLine($"ending (median) {Mid(on.Select(End)):0.00}h with, {Mid(off.Select(End)):0.00}h without; 3~6h progress {(on.Average(Avg) / off.Average(Avg) - 1) * 100:+0.0;-0.0}% (paired better {Enumerable.Range(0, n).Count(i => Avg(on[i]) > Avg(off[i]))}/{n})");
                    Console.WriteLine($"first order filled {Mid(on.Select(r => r.OrderTimes.Count > 0 ? r.OrderTimes[0].t / 60 : 999)):0}min; stamps at {cut[cut.Length - 1]}h {Mid(on.Select(r => (double)r.OrderStamps)):0}");
                    return 0;
                }
                case "handsoff":
                {
                    // how much does not touching the game cost? progress vs active, and when automation unlocks per persona
                    int n = args.Length > 1 ? int.Parse(args[1]) : 6;
                    double[] hs = { 2, 4, 6, 10, 20, 40 };
                    var names = new[] { "active", "casual", "idle", "mini" };
                    var zone = new double[names.Length, hs.Length];
                    var unlockSkill = new double[names.Length][]; var unlockMig = new double[names.Length][];
                    for (int k = 0; k < names.Length; k++)
                    {
                        unlockSkill[k] = new double[n]; unlockMig[k] = new double[n];
                        var z = new double[hs.Length, n]; int kk = k;
                        System.Threading.Tasks.Parallel.For(0, n, i =>
                        {
                            var p = kk == 0 ? Persona.Active() : kk == 1 ? Persona.Casual() : kk == 2 ? Persona.Idle() : Persona.Mini();
                            var r = Runner.Run(p, hs[hs.Length - 1], (ulong)(400 + i));
                            for (int j = 0; j < hs.Length; j++) z[j, i] = r.BestStageAt(hs[j]);
                            double At(int c) { return r.PrestigeCountTimes.Count >= c ? r.PrestigeCountTimes[c - 1] / 3600 : double.PositiveInfinity; }
                            unlockSkill[kk][i] = At(Balance.AutoSkillUnlockPrestiges); unlockMig[kk][i] = At(Balance.AutoMigrateUnlockPrestiges);
                        });
                        for (int j = 0; j < hs.Length; j++) { var col = new double[n]; for (int i = 0; i < n; i++) col[i] = z[j, i]; Array.Sort(col); zone[k, j] = col[n / 2]; }
                        Array.Sort(unlockSkill[k]); Array.Sort(unlockMig[k]);
                    }
                    Console.WriteLine("best stage / active (median of " + n + " seeds)");
                    Console.WriteLine("persona  " + string.Join("", hs.Select(h => $"{h + "h",8}")) + "   autoSkill@  autoMig@");
                    for (int k = 0; k < names.Length; k++)
                        Console.WriteLine($"{names[k],-8} " + string.Join("", Enumerable.Range(0, hs.Length).Select(j => $"{zone[k, j] / zone[0, j],8:0.00}")) +
                            $"   {unlockSkill[k][n / 2],8:0.0}h  {unlockMig[k][n / 2],7:0.0}h");
                    return 0;
                }
                case "glance":
                {
                    // rhythm of "worth a glance" moments while the window is open: rate, gaps, what they are
                    string who = args.Length > 1 ? args[1] : "active";
                    int n = args.Length > 2 ? int.Parse(args[2]) : 8;
                    double h0 = args.Length > 3 ? double.Parse(args[3]) : 0.5, h1 = args.Length > 4 ? double.Parse(args[4]) : 6;
                    var gaps = new System.Collections.Generic.List<double>();
                    var kinds = new System.Collections.Generic.Dictionary<string, int>();
                    double onlineH = 0; var longest = new double[n];
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        var p = who == "casual" ? Persona.Casual() : who == "idle" ? Persona.Idle() : Persona.Active();
                        var r = Runner.Run(p, h1, (ulong)(200 + i));
                        var st = Runner.GlanceStats(r, h0, h1);
                        lock (gaps) { gaps.AddRange(st.gaps); onlineH += st.onlineHours; longest[i] = st.longest; foreach (var kv in st.kinds) { kinds.TryGetValue(kv.Key, out var c); kinds[kv.Key] = c + kv.Value; } }
                    });
                    gaps.Sort(); Array.Sort(longest);
                    double Q(double q) { return gaps.Count == 0 ? 0 : gaps[Math.Min(gaps.Count - 1, (int)(q * gaps.Count))] / 60; }
                    Console.WriteLine($"{who} {h0}~{h1}h, {n} seeds, online {onlineH:0.0}h: {gaps.Count / onlineH:0.0} glances/h (moments within {Runner.GlanceMergeSeconds:0}s merged)");
                    Console.WriteLine($"gap minutes p10 {Q(0.1):0.0}  median {Q(0.5):0.0}  p90 {Q(0.9):0.0}  <2min {100.0 * gaps.Count(x => x < 120) / Math.Max(1, gaps.Count):0}%  longest/seed median {longest[n / 2] / 60:0.0}");
                    Console.WriteLine("kinds: " + string.Join("  ", kinds.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value / onlineH:0.0}/h")));
                    return 0;
                }
                case "deadair":
                {
                    // where the longest quiet stretch of the first hour sits (active persona): start minute, length, stage then
                    int n = args.Length > 1 ? int.Parse(args[1]) : 12;
                    var seeds = new System.Collections.Generic.List<ulong> { 42, 7, 1234, 99, 2024 };
                    for (int i = 0; seeds.Count < n; i++) seeds.Add((ulong)(3000 + i));
                    var lines = new string[seeds.Count]; var lens = new double[seeds.Count];
                    System.Threading.Tasks.Parallel.For(0, seeds.Count, i =>
                    {
                        var r = Runner.Run(Persona.Active(), 1, seeds[i], 0.2, 10);
                        double prev = 0, best = 0, at = 0;
                        foreach (var t in r.MeaningfulTimes) { if (t >= 3600) break; if (t - prev > best) { best = t - prev; at = prev; } prev = t; }
                        if (3600 - prev > best) { best = 3600 - prev; at = prev; }
                        var smp = r.Samples.LastOrDefault(x => x.Time <= at) ?? r.Samples[0];
                        lens[i] = best;
                        lines[i] = $"seed {seeds[i],5}: {best / 60,4:0.0} min from {at / 60,5:0.0}m  stage {smp.Stage} (zone {Game.ZoneOf(smp.Stage)}) best {smp.BestStage} migrations {smp.Prestiges}";
                    });
                    foreach (var l in lines) Console.WriteLine(l);
                    Array.Sort(lens);
                    Console.WriteLine($"median {lens[lens.Length / 2] / 60:0.0} min, max {lens[lens.Length - 1] / 60:0.0} min");
                    return 0;
                }
                case "finalstretch":
                {
                    // last lap (zones 241..300): casual player, when does each biome of the final lap start, and is the world's end reachable?
                    int n = args.Length > 1 ? int.Parse(args[1]) : 6;
                    double hours = args.Length > 2 ? double.Parse(args[2]) : 480;
                    int[] marks = args.Length > 3 ? Array.ConvertAll(args[3].Split(','), int.Parse) : new[] { 181, 241, 253, 265, 277, 289, 300 };
                    var at = new double[marks.Length][];
                    for (int m = 0; m < marks.Length; m++) at[m] = new double[n];
                    var wipes = new double[n];
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        var who = args.Length > 4 ? args[4] : "casual";
                        var r = Runner.Run(who == "active" ? Persona.Active() : who == "idle" ? Persona.Idle() : Persona.Casual(), hours, (ulong)(5 + i * 11), 0.25, who == "active" ? 120 : 1800);
                        for (int m = 0; m < marks.Length; m++)
                        {
                            var hit = r.Samples.FirstOrDefault(x => Game.ZoneOf(x.BestStage) >= marks[m]);
                            at[m][i] = hit == null ? double.PositiveInfinity : hit.Time / (hours <= 72 ? 3600.0 : 86400.0);
                        }
                        wipes[i] = r.Wipes;
                    });
                    for (int m = 0; m < marks.Length; m++)
                    {
                        Array.Sort(at[m]);
                        Console.WriteLine($"zone {marks[m],3}: {(hours <= 72 ? "hour" : "day")} median {Fmt(at[m][n / 2])}  [{string.Join(" ", at[m].Select(Fmt))}]");
                    }
                    Array.Sort(wipes);
                    Console.WriteLine($"wipes median {wipes[n / 2]}");
                    return 0;
                    string Fmt(double d) { return double.IsInfinity(d) ? "-" : d.ToString("0.0"); }
                }
                case "lapablate":
                {
                    // does each hero matter after the ending (laps add armor/venom/wards/flanking)? zone at H hours without that hero's levels
                    int n = args.Length > 1 ? int.Parse(args[1]) : 6;
                    double hours = args.Length > 2 ? double.Parse(args[2]) : 30;
                    for (int h = -1; h < HeroDef.Count; h++)
                    {
                        var zs = new System.Collections.Generic.List<double>();
                        int hh = h;
                        System.Threading.Tasks.Parallel.For(0, n, i =>
                        {
                            var p = Persona.Active();
                            if (hh >= 0)
                            {
                                p.HeroWeights = (double[])AutoPlayer.HeroWeights.Clone();
                                // only stop investing after the ending: before that, the game is the same for everyone
                                p.HeroWeightsAfterEnding = p.HeroWeights; p.HeroWeights = null;
                                p.HeroWeightsAfterEnding[hh] = 0;
                            }
                            var r = Runner.Run(p, hours, (ulong)(900 + i));
                            lock (zs) zs.Add(r.BestStageAt(hours) / (double)Balance.StagesPerZone);
                        });
                        zs.Sort();
                        Console.WriteLine($"{(h < 0 ? "all heroes" : "no " + HeroDef.All[h].Key + " after ending"),-28} zone@{hours}h median {zs[n / 2]:0}");
                    }
                    return 0;
                }
                case "endings":
                {
                    // ending time per seed for a persona: tells real shifts from seed chaos
                    string pn = args.Length > 1 ? args[1] : "idle";
                    int n = args.Length > 2 ? int.Parse(args[2]) : 12;
                    var times = new System.Collections.Generic.List<double>();
                    System.Threading.Tasks.Parallel.For(0, n, i =>
                    {
                        Persona p = pn == "casual" ? Persona.Casual() : pn == "idle" ? Persona.Idle() : Persona.Active();
                        var r = Runner.Run(p, 40, (ulong)(1000 + i));
                        lock (times) times.Add(r.EndingTime < 0 ? 40 * 3600 : r.EndingTime);
                    });
                    times.Sort();
                    Console.WriteLine(pn + " endings (h): " + string.Join(" ", times.ConvertAll(t => (t / 3600).ToString("0.0"))) + "  median " + (times[n / 2] / 3600).ToString("0.0"));
                    return 0;
                }
                default:
                    Console.WriteLine("usage: test | balance [--quick] [--no-gate] | explore <persona> <hours>");
                    return 2;
            }
        }

        private static int Summary(double hours)
        {
            foreach (var p in new[] { Persona.Active(), Persona.Casual(), Persona.Idle(), Persona.RandomActive() })
            {
                var r = Runner.Run(p, hours, 42);
                Console.WriteLine($"{p.Name,-7} P1={NumberFormat.Duration(r.FirstPrestigeTime),8} end={(r.EndingTime < 0 ? "-" : NumberFormat.Duration(r.EndingTime)),8} " +
                    $"z@2h={Game.ZoneOf(r.BestStageAt(2)),3} z@5h={Game.ZoneOf(r.BestStageAt(5)),3} z@10h={Game.ZoneOf(r.BestStageAt(10)),3} z@20h={Game.ZoneOf(r.BestStageAt(20)),3} z@end={r.BestZone,3} " +
                    $"P={r.Prestiges,3} wipe={r.Wipes,4} bossF={r.BossFails,3} gear={r.GearShare:0.00} dead1h={NumberFormat.Duration(Runner.LongestDeadAir(r, 0, 3600))} dead10h={NumberFormat.Duration(Runner.LongestDeadAir(r, 3600, 36000))} walls={Runner.CountWalls(r, 15, 36000)}");
            }
            return 0;
        }

        private static int Explore(string persona, double hours)
        {
            Persona p = persona == "casual" ? Persona.Casual() : persona == "idle" ? Persona.Idle() : persona == "random" ? Persona.RandomActive() : Persona.Active();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var r = Runner.Run(p, hours, 42);
            Console.WriteLine($"{p.Name}: {hours}h simulated in {sw.Elapsed.TotalSeconds:0.0}s");
            Console.WriteLine($"first levelup {r.FirstLevelUpTime:0.0}s, first prestige {NumberFormat.Duration(r.FirstPrestigeTime)}, ending {(r.EndingTime < 0 ? "-" : NumberFormat.Duration(r.EndingTime))}");
            Console.WriteLine($"best zone {r.BestZone} (stage {r.BestStage}), prestiges {r.Prestiges}, bossFails {r.BossFails}, wipes {r.Wipes}, legend {r.Legendaries}, gearShare {r.GearShare:0.00}");
            Console.WriteLine($"carts {r.CartsClicked}/{r.CartsSeen}; hero levels {string.Join(",", r.HeroLevelsAtEnd)}");
            Console.WriteLine($"deadair 0-1h {NumberFormat.Duration(Runner.LongestDeadAir(r, 0, 3600))}, 1-10h {NumberFormat.Duration(Runner.LongestDeadAir(r, 3600, 36000))}, walls15 {Runner.CountWalls(r, 15, hours * 3600)}");
            for (int i = 0; i < r.PrestigeTimes.Count && i < 40; i++)
                Console.WriteLine($"  prestige #{i + 1} at {NumberFormat.Duration(r.PrestigeTimes[i])}");
            int step = Math.Max(1, r.Samples.Count / 40);
            for (int i = 0; i < r.Samples.Count; i += step)
            {
                var s = r.Samples[i];
                Console.WriteLine($"  t={NumberFormat.Duration(s.Time),9} stage={s.Stage,4} max={s.MaxStage,4} best={s.BestStage,4} P={s.Prestiges,2} acorns={NumberFormat.Short(s.Acorns),7} dps={NumberFormat.Short(s.Dps)}");
            }
            return 0;
        }
    }
}
