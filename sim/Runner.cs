using System;
using System.Collections.Generic;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>A model of a player: how often they look, whether they click carts, how they spend.</summary>
    public sealed class Persona
    {
        public string Name;
        public double CheckInterval;        // seconds between player check-ins while the game runs
        public double CartClickProb;        // chance the player notices and clicks a cart
        public double PupClickProb = -1;    // chance they walk a lost pup home (-1 = same as the cart)
        public double PupProb { get { return PupClickProb >= 0 ? PupClickProb : CartClickProb; } }
        public double OnlineHoursPerDay = 14; // desktop app open (game simulating live)
        public bool RandomPlayer;           // buys random things, prestiges at random-ish times
        public bool UsesSkills = true;      // clicks ready active skills on each check
        public bool SmartSkills;            // watching the fight: saves Rally for boss attempts
        public double[] HeroWeights;        // null = default. 0 weight = never level that hero (ablation)
        public double[] HeroWeightsAfterEnding; // switch to these once the ending is reached (post-ending ablation)
        public AutoPlayer.RosterStrategy Roster = AutoPlayer.RosterStrategy.None; // burrow family (F4)
        public bool NeverVisitsMeta;        // never opens the village or the talent list: ore and acorns are spent only by the game itself (untended_cost)
        public bool Table = true;           // buys the expedition table (F3b)
        public HeroClass? FreeSlotClass;    // experiment: only this class goes to the free slots
        public bool NoGear;                 // ablation: never equip items
        public bool NoGearKeepOre;          // ...but salvage them, so only the fighting value of gear is gone (gearshare)
        public bool NoLoot;                 // ablation: drops and chests bring no gear at all, nor its ore (gearshare)
        public bool ShuffleGear;            // ablation: at each check, deal the equipped items of each slot to random heroes (choice of wearer ignored)
        public bool LogDrops;               // keep every find's time (gearshare table 5)
        public bool NoOrders;               // ablation: the regulars' board stays shut (bots never swap an order by hand)
        public int TraditionPolicy = -1;    // -1 alternate, 0 all A, 1 all B
        public int FocusTag = -1;           // 12-25: the chest tag this player picks on the gear tab (-1 = leaves it on Auto)

        public static Persona Active() { return new Persona { Name = "active", CheckInterval = 60, CartClickProb = 0.8, Roster = AutoPlayer.RosterStrategy.TagMatch }; } // builds on its main tag
        public static Persona Casual() { return new Persona { Name = "casual", CheckInterval = 15 * 60, CartClickProb = 0.15, Roster = AutoPlayer.RosterStrategy.BestStars }; }
        public static Persona Mini() { return new Persona { Name = "mini", CheckInterval = 2 * 3600, CartClickProb = 0.01, UsesSkills = false }; } // mini-mode strip: opens the panel every ~2h
        public static Persona Idle() { return new Persona { Name = "idle", CheckInterval = 3600, CartClickProb = 0.02 }; }
        public static Persona RandomActive() { return new Persona { Name = "random", CheckInterval = 60, CartClickProb = 0.8, RandomPlayer = true }; }
    }

    public sealed class Sample
    {
        public double Time;
        public int Stage, MaxStage, BestStage, Prestiges;
        public double Acorns, Gold, Dps;
    }

    public sealed class RunResult
    {
        public string Name;
        public double Hours;
        public double FirstLevelUpTime = -1;
        public double FirstPrestigeTime = -1;
        public double EndingTime = -1;
        public int Prestiges;
        public int BestStage;
        public int BestZone { get { return Game.ZoneOf(BestStage); } }
        public List<Sample> Samples = new List<Sample>();
        public List<double> MeaningfulTimes = new List<double>();   // only while online
        public int PupsSeen, PupsRescued;
        public List<double> SwapDpsRatio = new List<double>();   // party DPS after / before each roster swap (F4)
        public List<(double t, string key)> NoveltyTimes = new List<(double, string)>(); // first sightings (G: "something new")
        public HashSet<string> NoveltySeen = new HashSet<string>();
        public int MembersAtEnd;
        public List<double> SlotTimes = new List<double>();      // when the 5th / 6th party slot opened (F3b)
        public List<(double t, double share)> FreeSlotShare = new List<(double, double)>(); // per sample: free slots' share of party dps
        public List<(double t, int stage)> RunWalls = new List<(double, int)>(); // furthest stage of each run, at its migration
        public List<(double t, int tier, int count)> TopTag = new List<(double, int, int)>(); // per sample: best tag tier and its count
        public List<(double t, int stage, bool firstEver)> BossKillTimes = new List<(double, int, bool)>(); // every boss kill (online and offline)
        public List<(double t, int[] b)> BuildingSamples = new List<(double, int[])>(); // village levels over time (one per sample)
        public List<double> PrestigeCountTimes = new List<double>(); // time of the n-th migration (index n-1)
        public List<(double t, string kind)> GlanceTimes = new List<(double, string)>(); // online moments worth looking up for (see GlanceKind)
        public List<(double start, double end)> OnlineWindows = new List<(double, double)>();
        public List<double> PrestigeTimes = new List<double>();
        public List<string> RunLog = new List<string>(); // "time zone gain" per migration (diagnostics)
        public List<int> PrestigeZones = new List<int>();
        public List<int> RunMaxStages = new List<int>();
        public List<double> FailTimes = new List<double>();   // max stage reached in each finished run
        public List<double> FrontierBossClockUsed = new List<double>(); // per frontier boss beaten: fraction of the time limit it took
        public List<int> FailStages = new List<int>();               // stage of each failure, parallel to FailTimes
        public int[] WipeBySlot = new int[Balance.StagesPerZone];   // wipes by stage-within-zone (index 0 = the boss stage)
        public List<(double t, int kind)> OrderTimes = new List<(double, int)>(); // regulars' orders filled (12-25)
        public int OrderStamps;
        public int BossFails, Wipes, WipesAtBoss, CartsSeen, CartsClicked, Legendaries;
        public double GearShare;
        public List<(double t, double x, int cls)> GearUpgrades = new List<(double, double, int)>(); // GearUpgraded: when, how much, who
        public List<(double t, int rarity, bool worn)> Drops;   // every find (only when the persona logs them)
        public Action<GameEvent> OnEvent;   // every event, for one-off tools
        public int RoomSlotsPost = -1;      // slots that could still wear something clearly better, five hours after the ending
        public List<Reclimb> Reclimbs = new List<Reclimb>();    // the first minutes of each run, against the run before (gearshare)
        public List<(double t, double[] bySource, double ore, int levels)> OreSamples = new List<(double, double[], double, int)>(); // cumulative ore income by source, held ore, building levels
        public double[] HeroLevelsAtEnd;
        public Dictionary<int, int> RarityDrops = new Dictionary<int, int>();

        public int BestStageAt(double hours)
        {
            int best = 1;
            foreach (var s in Samples) { if (s.Time > hours * 3600) break; best = Math.Max(best, s.BestStage); }
            return best;
        }
    }

    public sealed class Reclimb { public double Time; public int Before; public int At5 = -1, At15 = -1; public int[] Build, Build15; /* keyword pieces worn, sum of synergy tiers: before the move and 15 min after */ }

    public static class Runner
    {
        /// <summary>
        /// "Worth a glance": moments where a person who keeps the window open while working gains by reacting
        /// (cart to click, skill ready to cast by hand, migration/tradition decision, first sighting). null = not one.
        /// </summary>
        public static string GlanceKind(GameEvent e, Game g)
        {
            switch (e.Type)
            {
                case GameEventType.CartAppeared: return "cart";
                case GameEventType.PupAppeared: return "pup";
                case GameEventType.SkillReady: return e.V == 0 && !g.AutoSkillsUnlocked ? "skill" : null; // V=1 unlock / V=2 auto-cast notice are not calls to act
                case GameEventType.PrestigeAvailable: return g.S.AutoMigrate ? null : "migrate";
                case GameEventType.TraditionAvailable: return "tradition";
                case GameEventType.NewSpecies:
                case GameEventType.HeroUnlocked:
                case GameEventType.RelicFound: return "discovery";
            }
            return null;
        }

        public const double GlanceMergeSeconds = 60; // moments this close are handled in one look

        /// <summary>
        /// Gaps between glances inside online windows clipped to [h0,h1] hours (a gap never spans offline time).
        /// Moments within <see cref="GlanceMergeSeconds"/> of the previous one join the same glance.
        /// </summary>
        public static (List<double> gaps, double onlineHours, double longest, Dictionary<string, int> kinds) GlanceStats(RunResult r, double h0, double h1)
        {
            var gaps = new List<double>(); var kinds = new Dictionary<string, int>();
            double online = 0, longest = 0;
            foreach (var w in r.OnlineWindows)
            {
                double a = Math.Max(w.start, h0 * 3600), b = Math.Min(w.end, h1 * 3600);
                if (b <= a) continue;
                online += b - a;
                double prev = a;
                foreach (var x in r.GlanceTimes)
                {
                    if (x.t < a || x.t > b) continue;
                    kinds.TryGetValue(x.kind, out var c); kinds[x.kind] = c + 1;
                    if (prev > a && x.t - prev < GlanceMergeSeconds) continue; // same glance
                    gaps.Add(x.t - prev); longest = Math.Max(longest, x.t - prev);
                    prev = x.t;
                }
                longest = Math.Max(longest, b - prev);
            }
            return (gaps, online / 3600, longest, kinds);
        }

        /// <summary>
        /// "Something I haven't seen": a key per first sighting (new species, biome, hero, skill, system, boss move,
        /// legendary, tier...). Number milestones (awakenings, new zones) are not novelty. null = not one.
        /// </summary>
        public static string NoveltyKey(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.NewSpecies: return "species:" + e.S;
                case GameEventType.BiomeEntered: return "biome:" + e.S;
                case GameEventType.HeroHired: return e.V == 1 ? "hero:" + e.A : null;
                case GameEventType.SkillUnlocked: return "skill:" + e.A + ":" + e.V;
                case GameEventType.ItemDropped:
                    if (e.A != (int)Rarity.Legendary) return null;
                    int c = e.S == null ? -1 : e.S.LastIndexOf(':');
                    return "legendary:" + (c >= 0 ? e.S.Substring(c + 1) : "?"); // a new legendary power
                case GameEventType.GearUpgraded: { int st = int.Parse(e.S.Split(':')[1]); return st >= 2 ? "star:" + st : null; } // the first piece of every star count worn
                case GameEventType.HatUnlocked: return "hat:" + e.A;
                case GameEventType.TrophyGained: return "trophy:" + e.A + ":" + e.V; // a boss trophy, and each better one
                case GameEventType.SlotUnlocked: return "slot:" + e.A; // a new seat in the party
                case GameEventType.EliteAppeared: return "elite:" + e.A; // each zone-boss temperament, the first time it is met
                case GameEventType.RareAppeared: return "rare:" + e.S; // each biome's golden runaway, the first time it steps out
                case GameEventType.SynergyTierUp: return "tier:" + e.A + ":" + e.V;
                case GameEventType.OrderDone: return "order:" + e.S[0]; // the first one filled of each kind
                case GameEventType.RegularTierUp: return "regulars:" + e.A;
                case GameEventType.TraditionAvailable: return "trad:" + e.A; // each tier is a new choice
                case GameEventType.Prestige: case GameEventType.PrestigeAvailable:
                case GameEventType.AutoLevelUnlocked: case GameEventType.AutoMigrateUnlocked: case GameEventType.AutoSpendUnlocked: case GameEventType.RelicFound:
                case GameEventType.ChestOpened: case GameEventType.PupAppeared: case GameEventType.MemberJoined: case GameEventType.BoardRefreshed:
                case GameEventType.BossSummoned: case GameEventType.BossEnraged: case GameEventType.BossSlamWindup: case GameEventType.Ending: case GameEventType.WorldEnd: case GameEventType.VillageAffordable: case GameEventType.TalentUp:
                    return e.Type.ToString(); // the first one only
            }
            return null;
        }

        /// <summary>Longest gap (seconds) between novelties in [0, hours], counting the tail.</summary>
        public static double LongestNoveltyGap(RunResult r, double hours, out double at)
        {
            double prev = 0, best = 0; at = 0;
            foreach (var x in r.NoveltyTimes)
            {
                if (x.t > hours * 3600) break;
                if (x.t - prev > best) { best = x.t - prev; at = prev; }
                prev = x.t;
            }
            if (hours * 3600 - prev > best) { best = hours * 3600 - prev; at = prev; }
            return best;
        }

        public static bool IsMeaningful(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.NewMaxStage:
                case GameEventType.HeroHired:
                case GameEventType.HeroMilestone:
                case GameEventType.SkillUnlocked:
                case GameEventType.Prestige:
                case GameEventType.Achievement:
                case GameEventType.Ending:
                case GameEventType.HeroUnlocked:
                case GameEventType.NewSpecies:
                case GameEventType.WallCloser:
                case GameEventType.RelicFound:
                case GameEventType.SlotUnlocked:
                case GameEventType.GearUpgraded:
                    return true;
                case GameEventType.BuildingUp:
                case GameEventType.TalentUp:
                    return e.S != "auto"; // the teahouse buying by itself is quiet
                case GameEventType.ItemEquipped:
                    return e.V >= (int)Rarity.Rare;
                case GameEventType.ItemDropped:
                    return e.V >= 2; // only toasted for a new legendary power
            }
            return false;
        }

        // 0.2 plays the same game as the real tick (CORE-12). To run the real one pass (double)0.05f, what GameRunner ticks with: 0.05 is not the same number.
        public static RunResult Run(Persona p, double hours, ulong seed, double dt = 0.2, double sampleEvery = 300, Action<Game> watch = null, Action<GameEvent> onEvent = null)
        {
            int bossStage = 0; double bossLeft = 0;
            double buildAt = 0; var build = new int[2];
            AutoPlayer.FreeSlotClass = p.FreeSlotClass;
            var g = Game.NewGame(seed);
            if (p.HeroWeights != null) g.S.HeroAutoWeights = (double[])p.HeroWeights.Clone();
            if (p.FocusTag >= 0) g.SetFocusTag((KeywordTag)p.FocusTag);
            g.RecordCombatEvents = false;
            g.OrdersEnabled = !p.NoOrders;
            g.LootEnabled = !p.NoLoot;
            var rng = new Rng(seed * 7919 + 13);
            var res = new RunResult { Name = p.Name, Hours = hours, OnEvent = onEvent };
            if (p.LogDrops) res.Drops = new List<(double, int, bool)>();
            double end = hours * 3600;
            double nextCheck = 0, nextSample = 0;
            double lastProgressTime = 0;
            int lastMax = 0;
            double dayLen = 24 * 3600, onlineLen = p.OnlineHoursPerDay * 3600;
            double windowStart = 0;
            bool cartHandled = false;
            bool cartWillClick = false;
            bool pupHandled = false, pupWillClick = false;

            while (g.S.PlayTime < end)
            {
                double t = g.S.PlayTime;
                double dayT = t % dayLen;
                if (dayT >= onlineLen)
                {
                    // the computer is off -> offline progress
                    res.OnlineWindows.Add((windowStart, t));
                    double off = dayLen - dayT;
                    double before = g.S.PlayTime;
                    g.SimulateOffline(off);
                    // clock always advances by the real time away (cap only limits simulated progress)
                    double simulated = g.S.PlayTime - before;
                    g.S.PlayTime += off - simulated;
                    Drain(g, res, false, ref lastMax, ref lastProgressTime);
                    windowStart = g.S.PlayTime;
                    nextCheck = g.S.PlayTime; // player looks when they come back
                    continue;
                }

                g.Tick(dt);
                // how much of its clock a frontier boss used (a boss at the run's best stage: the ones that could be a wall)
                if (g.BossSpawned && g.Enemies.Count > 0 && g.S.Stage >= g.S.MaxStage) { bossStage = g.S.Stage; bossLeft = g.BossTimer / g.BossTimeLimitNow; }
                else if (bossStage > 0) { if (g.S.Stage == bossStage + 1) res.FrontierBossClockUsed.Add(1 - bossLeft); bossStage = 0; }
                if (p.NoGear || p.NoGearKeepOre) StripGear(g, p.NoGearKeepOre);
                if (watch != null) watch(g);
                if (g.S.PlayTime >= buildAt && g.S.RunTime > 60) { buildAt = g.S.PlayTime + 60; build = BuildOf(g); }
                if (res.Reclimbs.Count > 0)
                {
                    var rc = res.Reclimbs[res.Reclimbs.Count - 1];
                    if (rc.At5 < 0 && g.S.RunTime >= 300 && g.S.RunTime < 330) rc.At5 = g.S.MaxStage;
                    if (rc.Build == null) rc.Build = build;
                    if (rc.At15 < 0 && g.S.RunTime >= 900 && g.S.RunTime < 930) rc.Build15 = BuildOf(g);
                    if (rc.At15 < 0 && g.S.RunTime >= 900 && g.S.RunTime < 930) rc.At15 = g.S.MaxStage;
                }

                // cart: decide once per appearance whether this player clicks it
                if (g.CartVisible)
                {
                    if (!cartHandled)
                    {
                        cartHandled = true;
                        res.CartsSeen++;
                        cartWillClick = rng.Chance(p.CartClickProb);
                    }
                    if (cartWillClick && g.CartVisibleTimer < Balance.CartVisibleTime - 3) { g.ClickCart(); res.CartsClicked++; }
                }
                else cartHandled = false;
                if (g.PupVisible)
                {
                    if (!pupHandled) { pupHandled = true; res.PupsSeen++; pupWillClick = rng.Chance(p.PupProb); }
                    if (pupWillClick && g.PupVisibleTimer < Balance.PupVisibleTime - 5) { g.ClickPup(); res.PupsRescued++; }
                }
                else pupHandled = false;

                if (p.UsesSkills && p.SmartSkills) AutoPlayer.UseSkillsSmart(g);
                Drain(g, res, true, ref lastMax, ref lastProgressTime);
                if (res.FirstLevelUpTime < 0 && g.S.HeroLevels[0] > 1) res.FirstLevelUpTime = g.S.PlayTime;

                if (g.S.PlayTime >= nextCheck)
                {
                    // everyone plays attentively during the first 15 minutes (onboarding)
                    nextCheck = g.S.PlayTime + (g.S.PlayTime < 900 ? Math.Min(p.CheckInterval, 20) : p.CheckInterval);
                    PlayerTurn(g, p, rng, g.S.PlayTime - lastProgressTime, res);
                    if (p.ShuffleGear) ShuffleGear(g, rng);
                    Drain(g, res, true, ref lastMax, ref lastProgressTime);
                }
                if (g.S.PlayTime >= nextSample)
                {
                    nextSample += sampleEvery;
                    if (res.RoomSlotsPost < 0 && g.S.EndingReached && g.S.PlayTime >= g.S.EndingPlayTime + 5 * 3600) res.RoomSlotsPost = GearFeel.Look(g).Room;
                    res.BuildingSamples.Add((g.S.PlayTime, (int[])g.S.Buildings.Clone()));
                    res.OreSamples.Add((g.S.PlayTime, (double[])g.OreTally.Clone(), g.S.Ore, g.TotalBuildingLevels()));
                    int topC = 0; for (int tg = 0; tg < KeywordDef.TagCount; tg++) topC = Math.Max(topC, g.TagCount((KeywordTag)tg));
                    res.TopTag.Add((g.S.PlayTime, KeywordDef.Tier(topC), topC));
                    { double all = 0, free = 0; for (int i = 0; i < g.PartySlots; i++) if (g.SlotHired(i)) { double d = g.SlotDmg(i) / g.SlotInterval(i); all += d; if (!Game.IsHomeSlot(i)) free += d; } res.FreeSlotShare.Add((g.S.PlayTime, all > 0 ? free / all : 0)); }
                    res.Samples.Add(new Sample
                    {
                        Time = g.S.PlayTime, Stage = g.S.Stage, MaxStage = g.S.MaxStage, BestStage = g.S.BestStageEver,
                        Prestiges = g.S.Prestiges, Acorns = g.S.Acorns, Gold = g.S.Gold, Dps = g.PartyDps(),
                    });
                }
            }
            res.OnlineWindows.Add((windowStart, g.S.PlayTime));
            res.Prestiges = g.S.Prestiges;
            res.BestStage = g.S.BestStageEver;
            res.EndingTime = g.S.EndingReached ? g.S.EndingPlayTime : -1;
            res.Legendaries = g.S.LegendariesFound;
            res.GearShare = GearShare(g);
            res.HeroLevelsAtEnd = new double[g.PartySlots]; for (int i = 0; i < g.PartySlots; i++) res.HeroLevelsAtEnd[i] = g.S.HeroLevels[i];
            res.MembersAtEnd = g.Members.Count;
            res.OrderStamps = g.S.OrderStamps;
            return res;
        }

        /// <summary>Keyword pieces worn (heroes not hired yet included) and the synergy tiers that makes, summed over the tags.</summary>
        public static int[] BuildOf(Game g)
        {
            int pieces = 0; var tags = new int[KeywordDef.TagCount];
            for (int i = 0; i < g.PartySlots; i++)
            {
                if (g.SlotEmpty(i)) continue;
                for (int k = 0; k < 3; k++)
                {
                    var it = g.S.GetEquippedAt(i, (ItemSlot)k);
                    if (it == null || !it.HasKeywords) continue;
                    pieces++;
                    foreach (var kw in it.Keywords) tags[(int)KeywordDef.TagOf(kw)]++;
                }
                var m = g.SlotMember(i); if (m != null && m.Tag.HasValue) tags[(int)m.Tag.Value]++;
            }
            int tiers = 0; foreach (var n in tags) tiers += KeywordDef.Tier(n);
            return new[] { pieces, tiers };
        }

        private static void Drain(Game g, RunResult res, bool online, ref int lastMax, ref double lastProgressTime)
        {
            foreach (var e in g.Events)
            {
                if (online && IsMeaningful(e)) res.MeaningfulTimes.Add(e.Time);
                if (online) { var gk = GlanceKind(e, g); if (gk != null) res.GlanceTimes.Add((e.Time, gk)); }
                if (e.Type == GameEventType.BossKilled) res.BossKillTimes.Add((e.Time, e.A, e.V == 1));
                if (e.Type == GameEventType.OrderDone) res.OrderTimes.Add((e.Time, e.S[0] - '0'));
                { var nk = NoveltyKey(e); if (nk != null && res.NoveltySeen.Add(nk)) res.NoveltyTimes.Add((e.Time, nk)); }
                if (res.OnEvent != null) res.OnEvent(e);
                if (e.Type == GameEventType.GearUpgraded) res.GearUpgrades.Add((e.Time, e.V, e.A));
                if (res.Drops != null && e.Type == GameEventType.ItemDropped) res.Drops.Add((e.Time, e.A, e.V >= 1));
                switch (e.Type)
                {
                    case GameEventType.SlotUnlocked: res.SlotTimes.Add(e.Time); break;
                    case GameEventType.Prestige:
                        res.PrestigeTimes.Add(e.Time);
                        int wall; if (int.TryParse(e.S, out wall)) res.RunWalls.Add((e.Time, wall));
                        res.PrestigeCountTimes.Add(e.Time);
                        res.RunLog.Add($"{e.Time / 60:0}m z{int.Parse(e.S) / Balance.StagesPerZone} +{NumberFormat.Short(e.V)}");
                        res.RunMaxStages.Add(int.Parse(e.S));
                        if (res.FirstPrestigeTime < 0) res.FirstPrestigeTime = e.Time;
                        res.Reclimbs.Add(new Reclimb { Time = e.Time, Before = int.Parse(e.S) });
                        break;
                    // failures only count when the player could see them (not during offline fast-forward)
                    case GameEventType.BossFailed: if (online) { res.BossFails++; res.FailTimes.Add(e.Time); res.FailStages.Add(e.A); } break;
                    case GameEventType.PartyWiped: if (online) { res.Wipes++; res.FailTimes.Add(e.Time); if (e.A % Balance.StagesPerZone == 0) res.WipesAtBoss++; res.WipeBySlot[e.A % Balance.StagesPerZone]++; res.FailStages.Add(e.A); } break;
                    case GameEventType.ItemDropped:
                        res.RarityDrops.TryGetValue(e.A, out var c);
                        res.RarityDrops[e.A] = c + 1;
                        break;
                }
            }
            g.Events.Clear();
            if (g.S.MaxStage > lastMax) { lastMax = g.S.MaxStage; lastProgressTime = g.S.PlayTime; }
            if (g.S.MaxStage < lastMax) { lastMax = g.S.MaxStage; lastProgressTime = g.S.PlayTime; } // after prestige
        }

        private static void ShuffleGear(Game g, Rng rng)
        {
            var hired = new List<HeroClass>();
            for (int h = 0; h < HeroDef.Count; h++) if (g.S.IsHired((HeroClass)h)) hired.Add((HeroClass)h);
            for (int sl = 0; sl < 3; sl++)
            {
                var items = new List<Item>();
                foreach (var h in hired) items.Add(g.S.GetEquipped(h, (ItemSlot)sl));
                for (int i = items.Count - 1; i > 0; i--) { int j = rng.Range(0, i + 1); var t = items[i]; items[i] = items[j]; items[j] = t; }
                for (int i = 0; i < hired.Count; i++) g.S.SetEquipped(hired[i], (ItemSlot)sl, items[i]);
            }
            g.RefreshHeroStats(false);
        }

        private static void StripGear(Game g, bool keepOre = false)
        {
            if (keepOre)
            {
                for (int i = 0; i < g.S.Equipped.Length; i++) if (g.S.Equipped[i] != null) { g.S.Inventory.Add(g.S.Equipped[i]); g.S.Equipped[i] = null; }
                if (g.S.Inventory.Count == 0) return;
                foreach (var it in g.S.Inventory.ToArray()) g.SalvageFromInventory(it);
                g.RefreshHeroStats(false);
                return;
            }
            bool any = g.S.Inventory.Count > 0;
            for (int i = 0; i < g.S.Equipped.Length; i++) if (g.S.Equipped[i] != null) { g.S.Equipped[i] = null; any = true; }
            if (any) { g.S.Inventory.Clear(); g.RefreshHeroStats(false); }
        }

        private static double[] Weights(Game g, Persona p)
        {
            if (p.HeroWeightsAfterEnding == null || !g.S.EndingReached) return p.HeroWeights;
            g.S.HeroAutoWeights = (double[])p.HeroWeightsAfterEnding.Clone(); // the game's own auto-level follows too
            return p.HeroWeightsAfterEnding;
        }

        private static void PlayerTurn(Game g, Persona p, Rng rng, double sinceProgress, RunResult res)
        {
            if (p.UsesSkills && !p.SmartSkills) for (int i = 0; i < GameState.SkillCount; i++) g.UseSkill(i);
            if (p.RandomPlayer)
            {
                // spends on random heroes, random buildings, random talents; prestiges at random-ish points
                for (int k = 0; k < 400; k++)
                {
                    var h = (HeroClass)rng.Range(0, HeroDef.Count);
                    if (!g.LevelUp(h) && rng.Chance(0.3)) break;
                }
                for (int k = 0; k < 20; k++) if (!g.BuyBuilding((BuildingType)rng.Range(0, Enums.BuildingCount))) break;
                if (g.UpgradeTable() || g.PartySlots > HeroDef.Count) AutoPlayer.FillFreeSlots(g, AutoPlayer.RosterStrategy.None, null, rng, null);
                for (int k = 0; k < 20; k++) if (!g.BuyTalent((TalentType)rng.Range(0, Enums.TalentCount))) break;
                for (int t = 0; t < 3; t++) if (g.CanChooseTradition(t)) g.ChooseTradition(t, rng.Range(0, 2));
                if (g.CanPrestige() && sinceProgress > 600 && rng.Chance(0.3)) { g.Prestige(); }
                return;
            }
            if (g.AutoMigrateUnlocked && !p.RandomPlayer) g.S.AutoMigrate = true;
            if (p.Table && !p.NeverVisitsMeta) AutoPlayer.SpendOre(g, true); // before the roster: a new seat is filled on the same visit
            AutoPlayer.ManageRoster(g, p.Roster, rng, (b, a) => { if (b > 0) res.SwapDpsRatio.Add(a / b); });
            AutoPlayer.SpendGold(g, Weights(g, p));
            if (!p.NeverVisitsMeta) AutoPlayer.SpendOre(g, p.Table);
            AutoPlayer.TidyInventory(g);
            AutoPlayer.ChooseTraditions(g, p.TraditionPolicy);
            if (AutoPlayer.ShouldPrestige(g, sinceProgress))
            {
                g.Prestige();
                if (!p.NeverVisitsMeta) { AutoPlayer.SpendAcorns(g); AutoPlayer.SpendOre(g, p.Table); }
                AutoPlayer.SpendGold(g, Weights(g, p));
            }
            else if (!p.NeverVisitsMeta) AutoPlayer.SpendAcorns(g, 0.1);
        }

        /// <summary>Share of the damage multiplier (excluding hero levels) coming from gear, in log space.</summary>
        public static double GearShare(Game g)
        {
            double gear = 0, total = 0; int n = 0;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!g.S.IsHired(h)) continue;
                double gm = 1 + g.GearSum(h, AffixType.DmgPct) / 100.0;
                double tot = gm * g.GlobalDmgMult;
                if (tot <= 1) continue;
                gear += Math.Log(gm); total += Math.Log(tot); n++;
            }
            return total <= 0 ? 0 : gear / total;
        }

        /// <summary>Longest gap between meaningful events within online windows that fall inside [from,to).</summary>
        public static double LongestDeadAir(RunResult r, double from, double to)
        {
            double longest = 0;
            foreach (var w in r.OnlineWindows)
            {
                double ws = Math.Max(w.start, from), we = Math.Min(w.end, to);
                if (we <= ws) continue;
                double prev = ws;
                foreach (var t in r.MeaningfulTimes)
                {
                    if (t < ws) continue;
                    if (t >= we) break;
                    longest = Math.Max(longest, t - prev);
                    prev = t;
                }
                longest = Math.Max(longest, we - prev);
            }
            return longest;
        }

        /// <summary>Count of online stretches longer than `minutes` with no new max stage and no prestige.</summary>
        public static int CountWalls(RunResult r, double minutes, double to)
        {
            // derive from samples: stuck if BestStage/MaxStage unchanged and prestige count unchanged
            int walls = 0; double stuckStart = -1; int lastMax = -1, lastP = -1;
            foreach (var s in r.Samples)
            {
                if (s.Time > to) break;
                if (s.MaxStage != lastMax || s.Prestiges != lastP)
                {
                    lastMax = s.MaxStage; lastP = s.Prestiges; stuckStart = s.Time;
                    continue;
                }
                if (stuckStart >= 0 && s.Time - stuckStart >= minutes * 60 && IsOnline(r, s.Time))
                {
                    walls++;
                    stuckStart = s.Time; // count again only after another full stretch
                }
            }
            return walls;
        }

        private static bool IsOnline(RunResult r, double t)
        {
            foreach (var w in r.OnlineWindows) if (t >= w.start && t < w.end) return true;
            return false;
        }
    }
}
