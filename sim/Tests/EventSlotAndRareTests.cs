using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// Event contracts added on 12-25: hero events name their party slot (F3b), a golden runaway always ends with one
    /// outcome however it leaves the field (CORE-13), notices come once when they become true — also after a load
    /// (CORE-14) — and the save guard (PLAT-23) agrees with what the loader accepts.
    /// </summary>
    public static class EventSlotAndRareTests
    {
        private static readonly GameEventType[] HeroEvents =
        {
            GameEventType.HeroHired, GameEventType.LevelUp, GameEventType.HeroMilestone, GameEventType.SkillUnlocked, GameEventType.HeroAttack,
            GameEventType.HeroHealed, GameEventType.HeroHurt, GameEventType.HeroPoisoned, GameEventType.HeroRevived, GameEventType.ItemEquipped,
            GameEventType.RowChanged, GameEventType.MemberAssigned,
        };

        [Test] public static void Events_AboutAHero_NameTheirSlot_AllOthersNameNone()
        {
            // A stays the rat's class (what the views used before slots); Slot is where it stands. Everything that is not
            // about one rat carries no slot, so a view can tell the two apart without a list of its own.
            var seen = new HashSet<GameEventType>();
            foreach (var seed in new ulong[] { 3, 12 })
            {
                var f = FuzzRun.Start(seed, 1, true);
                f.G.RecordCombatEvents = true;
                for (int i = 0; i < 900; i++)
                {
                    f.StepOnce();
                    var g = f.G;
                    foreach (var e in g.Events)
                    {
                        seen.Add(e.Type);
                        string where = e + " (seed " + seed + " step " + f.Step + ")";
                        if (Array.IndexOf(HeroEvents, e.Type) >= 0)
                        {
                            A.True(e.Slot >= 0 && e.Slot < g.PartySlots, where + " has slot " + e.Slot);
                            A.True(e.A >= 0 && e.A < HeroDef.Count, where + " has class " + e.A);
                        }
                        else if (e.Type == GameEventType.HeirloomReturned) A.True(e.Slot >= -1 && e.Slot < g.PartySlots && (e.Slot >= 0 || e.A == -1), where + " slot " + e.Slot);
                        else if (e.Type == GameEventType.ItemDropped) A.True(e.Slot >= -1 && e.Slot < g.PartySlots && e.S != null && e.S.Contains(":"), where + " slot " + e.Slot + " S " + e.S);
                        else if (e.Type == GameEventType.SlotUnlocked) A.True(e.Slot == e.A && e.Slot >= HeroDef.Count && e.Slot < Game.MaxPartySlots, where + " slot " + e.Slot); // about the seat itself (F3b)
                        else A.Eq(-1, e.Slot, where + " is not about one rat, yet names slot");
                    }
                    g.Events.Clear();
                }
            }
            foreach (var t in new[] { GameEventType.LevelUp, GameEventType.HeroAttack, GameEventType.HeroHurt, GameEventType.ItemEquipped, GameEventType.ItemDropped, GameEventType.MemberAssigned, GameEventType.RowChanged })
                A.True(seen.Contains(t), "the runs produced " + t);
            // while nobody swaps, the slot's rat is the class the event names (a quiet session: no roster actions)
            var q = Kit.Played(21, 600, true);
            q.Events.Clear();
            for (int i = 0; i < 1200; i++)
            {
                q.Tick(0.1);
                foreach (var e in q.Events)
                    if (Array.IndexOf(HeroEvents, e.Type) >= 0) A.Eq((int)q.SlotClass(e.Slot), e.A, e + ": A is the class of the rat in slot " + e.Slot);
                q.Events.Clear();
            }
            // a bare event (the views and tests build them) names no slot
            A.Eq(-1, new GameEvent { Type = GameEventType.Ending }.Slot);
            A.Eq(3, new GameEvent { Slot = 3 }.Slot);
        }

        private enum Exit { Wait, Wipe, Migrate, Reset, Offline, OfflineSlices }

        [Test] public static void GoldenRunaway_OneOutcome_HoweverItLeavesTheField()
        {
            // caught or timed out, a wipe under it, a migration, the field reset, the player going away (in one go or in
            // slices): after RareAppeared exactly one of RareCaught / RareEscaped, naming the same creature
            var rng = new Rng(77);
            int rounds = 0, caught = 0, escaped = 0;
            foreach (Exit exit in Enum.GetValues(typeof(Exit)))
                for (int round = 0; round < 5; round++)
                {
                    rounds++;
                    bool weak = exit == Exit.Wipe || round % 2 == 1; // a strong party catches it, a weak one watches it go
                    var g = weak ? Kit.Mighty((ulong)(100 + rounds), 62 + round, 5) : Kit.Mighty((ulong)(100 + rounds), 62 + round, 400);
                    g.S.AutoLevel = false;
                    g.RareTimer = 0; g.SpawnTimer = 0;
                    var appeared = new List<GameEvent>(); var outcomes = new List<GameEvent>();
                    Action collect = () =>
                    {
                        foreach (var e in g.Events)
                        {
                            if (e.Type == GameEventType.RareAppeared) appeared.Add(e);
                            if (e.Type == GameEventType.RareCaught || e.Type == GameEventType.RareEscaped) outcomes.Add(e);
                        }
                        g.Events.Clear();
                    };
                    for (int i = 0; i < 60 && appeared.Count == 0; i++) { g.Tick(0.1); collect(); }
                    A.Eq(1, appeared.Count, exit + " round " + round + ": a runaway stepped out");
                    int wait = rng.Range(0, 30);
                    for (int i = 0; i < wait && g.RareOnField; i++) { g.Tick(0.1); collect(); }
                    if (g.RareOnField)
                    {
                        if (exit == Exit.Wipe) { var brute = Kit.Foe(g, 1e30, 1e30, 0.2); brute.Cooldown = 0.05; }
                        else if (exit == Exit.Migrate) { g.S.RunGoldEarned = 1e13; g.S.MaxStage = Math.Max(g.S.MaxStage, 90); g.S.BestStageEver = Math.Max(g.S.BestStageEver, 90); A.True(g.Prestige()); }
                        else if (exit == Exit.Reset) g.ResetCombat();
                        else if (exit == Exit.Offline) g.SimulateOffline(120);
                        else if (exit == Exit.OfflineSlices) { g.BeginOffline(120); while (!g.StepOffline(3)) collect(); g.EndOffline(); }
                        collect();
                    }
                    for (int i = 0; i < 400 && g.RareOnField; i++) { g.Tick(0.1); collect(); }
                    A.True(!g.RareOnField, exit + " round " + round + ": the runaway is off the field");
                    A.True(appeared.Count >= 1 && outcomes.Count == appeared.Count, exit + " round " + round + " (" + (weak ? "weak" : "strong") + " party): " + appeared.Count + " stepped out, " + outcomes.Count + " outcomes");
                    A.Eq(appeared[0].S, outcomes[0].S, exit + ": the outcome names the creature that stepped out");
                    A.True(outcomes[0].Time >= appeared[0].Time, "the outcome comes after");
                    foreach (var o in outcomes) { if (o.Type == GameEventType.RareCaught) { caught++; A.True(o.V > 0, "a catch pays gold"); } else escaped++; }
                    A.Eq(null, Kit.Check(g));
                }
            A.True(caught >= 3 && escaped >= 8, "both endings were seen: " + caught + " caught, " + escaped + " got away");
        }

        [Test] public static void Notices_ComeOnce_WhenTheyBecomeTrue_AlsoAfterALoad()
        {
            // CORE-14 made a load quiet about what was already true. What becomes true after the load still gets said, once.
            Func<Game, int, GameEventType, int> count = (g, ticks, type) =>
            {
                int n = 0;
                for (int i = 0; i < ticks; i++) { g.Tick(0.1); n += Kit.Count(g, type); g.Events.Clear(); }
                return n;
            };
            // migration hint: not possible at the load, possible later
            var a = Kit.Mighty(3, 72, 300); // a zone short of where migrating opens
            a.S.AutoLevel = false;
            A.True(!a.CanPrestige(), "not deep enough yet");
            var a2 = new Game(SaveCodec.Deserialize(Kit.Save(a)));
            A.Eq(0, count(a2, 60, GameEventType.PrestigeAvailable), "nothing to say yet");
            a2.S.MaxStage = Math.Max(a2.S.MaxStage, 90); a2.S.BestStageEver = Math.Max(a2.S.BestStageEver, 90); a2.S.RunGoldEarned = 1e12;
            A.Eq(1, count(a2, 100, GameEventType.PrestigeAvailable), "said once when it becomes possible after a load");
            var a3 = new Game(SaveCodec.Deserialize(Kit.Save(a2)));
            A.Eq(0, count(a3, 100, GameEventType.PrestigeAvailable), "and not again after the next load");
            // ...but a new run gets its own hint
            A.True(a3.Prestige());
            a3.S.MaxStage = Math.Max(a3.S.MaxStage, 90); a3.S.BestStageEver = Math.Max(a3.S.BestStageEver, 90); a3.S.RunGoldEarned = 1e12;
            A.Eq(1, count(a3, 100, GameEventType.PrestigeAvailable), "the next run's hint, once");

            // village hint: no ore at the load, ore later; and never once something is built
            var v = Game.NewGame(4);
            var v2 = new Game(SaveCodec.Deserialize(Kit.Save(v)));
            A.Eq(0, count(v2, 60, GameEventType.VillageAffordable));
            v2.S.Ore = Game.BuildingCost(0);
            A.Eq(1, count(v2, 60, GameEventType.VillageAffordable), "said once when the first building becomes affordable");
            var v3 = new Game(SaveCodec.Deserialize(Kit.Save(v2)));
            A.Eq(0, count(v3, 60, GameEventType.VillageAffordable), "not again after a load with the ore still in hand");
            A.True(v3.BuyBuilding(BuildingType.Forge));
            v3.S.Ore = 1e9;
            A.Eq(0, count(new Game(SaveCodec.Deserialize(Kit.Save(v3))), 60, GameEventType.VillageAffordable), "never once the village has begun");

            // traditions: the tier that was open at the load stays quiet, the tier that opens later is offered once
            var t = Kit.Mighty(5, 92, 300);
            t.S.AutoLevel = false;
            t.S.Prestiges = Balance.TraditionUnlockPrestiges[0];
            var t2 = new Game(SaveCodec.Deserialize(Kit.Save(t)));
            A.Eq(0, count(t2, 60, GameEventType.TraditionAvailable), "open at the load: said before");
            while (t2.S.Prestiges < Balance.TraditionUnlockPrestiges[1])
            {
                t2.S.MaxStage = Math.Max(t2.S.MaxStage, 90); t2.S.BestStageEver = Math.Max(t2.S.BestStageEver, 90); t2.S.RunGoldEarned = 1e12;
                A.True(t2.Prestige());
                t2.S.AutoMigrate = false;
            }
            var offered = new List<int>();
            for (int i = 0; i < 60; i++) { t2.Tick(0.1); foreach (var e in t2.Events) if (e.Type == GameEventType.TraditionAvailable) offered.Add(e.A); t2.Events.Clear(); }
            A.True(offered.Count == 1 && offered[0] == 1, "the second tier is offered once when it opens: [" + string.Join(",", offered) + "]");
            A.Eq(0, count(new Game(SaveCodec.Deserialize(Kit.Save(t2))), 60, GameEventType.TraditionAvailable), "and both stay quiet after a load");
        }

        [Test] public static void SaveGuard_AgreesWithTheLoader_OnEverythingThrownAtIt()
        {
            // Inspect is asked before every load and import (PLAT-23). It never throws, calls the game's own saves Ok at any
            // moment of a run, and whatever the import accepts, it called Ok.
            var bytes = System.Text.Encoding.UTF8.GetBytes(Kit.Save(SaveRobustnessTests.RichGame()));
            string json = System.Text.Encoding.UTF8.GetString(bytes);
            A.Eq(SaveKind.Ok, SaveCodec.Inspect(json));
            var rng = new Rng(31);
            int ok = 0, damaged = 0, imported = 0;
            for (int trial = 0; trial < 500; trial++)
            {
                var copy = (byte[])bytes.Clone();
                int flips = rng.Range(1, 4);
                for (int k = 0; k < flips; k++) copy[rng.Range(0, copy.Length)] ^= (byte)(1 << rng.Range(0, 8));
                string text = System.Text.Encoding.UTF8.GetString(copy);
                SaveKind kind;
                try { kind = SaveCodec.Inspect(text); }
                catch (Exception e) { throw new AssertFailed("trial " + trial + ": Inspect let " + e.GetType().Name + " out"); }
                if (kind == SaveKind.Ok) ok++; else if (kind == SaveKind.Damaged) damaged++;
                var st = SaveCodec.FromShareString(Kit.Share(text));
                if (st != null) { imported++; A.Eq(SaveKind.Ok, kind, "trial " + trial + ": the import took a save the guard did not call Ok"); }
                if (kind == SaveKind.Damaged) A.True(st == null, "trial " + trial + ": the import took a save the guard calls damaged");
            }
            A.True(ok > 20 && damaged > 20 && imported > 20, "both kinds were seen: " + ok + " ok, " + damaged + " damaged, " + imported + " imported");
            // cut anywhere: damaged, never an exception
            for (int len = 0; len < json.Length; len += len < 200 ? 1 : 13) A.Eq(SaveKind.Damaged, SaveCodec.Inspect(json.Substring(0, len)), "cut at " + len);
            foreach (var junk in new[] { null, "", " ", "null", "[]", "{}", "{\"stage\":1}", "{\"stage\":1,\"gold\":2}", "{\"stage\":1,\"gold\":2,\"heroes\":[]}", "{\"stage\":\"1\",\"gold\":2,\"heroes\":[1]}", new string('[', 100000), "{\"stage\":1,\"gold\":2,\"heroes\":[1],\"x\":" + new string('[', 5000) + new string(']', 5000) + "}" })
                A.Eq(SaveKind.Damaged, SaveCodec.Inspect(junk), "junk <" + (junk == null ? "null" : junk.Length > 40 ? junk.Substring(0, 40) + "..." : junk) + ">");
            // the least a save is: a stage, gold and the hero levels — an old save with nothing else is still a save
            A.Eq(SaveKind.Ok, SaveCodec.Inspect("{\"stage\":7,\"gold\":12.5,\"heroes\":[3]}"));
            A.True(SaveCodec.FromShareString(Kit.Share("{\"stage\":7,\"gold\":12.5,\"heroes\":[3]}")).Stage == 7);
            // a newer build's save: told apart by its version alone, refused by the import, and the version is what decides
            string newer = SaveRobustnessTests.With(json, "v", (GameState.CurrentVersion + 1).ToString());
            A.Eq(SaveKind.Newer, SaveCodec.Inspect(newer));
            A.True(SaveCodec.FromShareString(Kit.Share(newer)) == null, "a newer save is not imported");
            A.Eq(SaveKind.Ok, SaveCodec.Inspect(SaveRobustnessTests.With(json, "v", GameState.CurrentVersion.ToString())));
            A.Eq(SaveKind.Ok, SaveCodec.Inspect(SaveRobustnessTests.With(json, "v", "1")));
            A.Eq(SaveKind.Ok, SaveCodec.Inspect(SaveRobustnessTests.With(json, "v", "\"9\"")), "a version that is not a number is an old save's missing one");
            A.Eq(GameState.CurrentVersion, SaveCodec.Deserialize(SaveRobustnessTests.With(json, "v", "1")).Version);
        }
    }
}
