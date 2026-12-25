using System;
using System.Collections.Generic;
using RatRpg.Core;

namespace RatRpg.Sim
{
    /// <summary>
    /// Property tests (12-25): thousands of random public actions from several seeds and starts, with the state
    /// invariants of <see cref="Kit.Check"/> looked at after every step. A failure names the seed, the start, the step
    /// and the last 40 actions — the run is deterministic, so that is a full reproduction.
    /// </summary>
    public static class PropertyFuzzTests
    {
        private static readonly ulong[] Seeds = { 1, 2, 3, 5, 8, 13 };

        /// <summary>Runs one seed from one start; throws with the way there on the first broken promise.</summary>
        internal static FuzzRun Run(ulong seed, int variant, int steps, bool grants, Func<Game, string> extra = null)
        {
            var f = FuzzRun.Start(seed, variant, grants);
            for (int i = 0; i < steps; i++)
            {
                string err;
                try
                {
                    f.StepOnce();
                    err = Kit.Check(f.G);
                    if (err == null && extra != null) err = extra(f.G);
                }
                catch (Exception e)
                {
                    err = e.GetType().Name + ": " + e.Message + (e is AssertFailed ? "" : "\n" + e.StackTrace);
                }
                if (err != null)
                    throw new AssertFailed("seed " + seed + " start " + variant + (grants ? " (grants)" : "") + " step " + f.Step + ": " + err + "\n  last actions: " + f.Tail());
                f.G.Events.Clear();
            }
            return f;
        }

        [Test] public static void Fuzz_PlayerActionsOnly_KeepTheStateSound()
        {
            // only what a player (or the built-in bots) can do: no hand-outs
            foreach (var seed in Seeds)
                for (int variant = 0; variant < 3; variant++)
                    Run(seed, variant, 900, false);
        }

        [Test] public static void Fuzz_WithHandOuts_ReachesDeepStates_AndStaysSound()
        {
            int reloads = 0, migrations = 0, members = 0, keywordGear = 0;
            foreach (var seed in Seeds)
                for (int variant = 0; variant < 3; variant++)
                {
                    var f = Run(seed, variant, 1500, true);
                    reloads += f.Reloads; migrations += f.Prestiges;
                    members = Math.Max(members, f.G.S.Members.Count);
                    foreach (var it in f.G.S.Equipped) if (it != null && it.HasKeywords) keywordGear++;
                }
            // the run must really have been through the parts it is meant to shake
            A.True(reloads > 100, "saved and loaded mid-run many times: " + reloads);
            A.True(migrations > 5, "migrated: " + migrations);
            A.True(members > HeroDef.Count, "the burrow grew: " + members);
            A.True(keywordGear > 0, "keyword gear was worn at the end of some run");
        }

        [Test] public static void Fuzz_IsDeterministic_ForASeed()
        {
            // the reproduction promise itself: the same seed walks the same path
            var a = Run(21, 2, 600, true);
            var b = Run(21, 2, 600, true);
            A.Eq(a.Tail(), b.Tail(), "action log");
            A.Eq(Kit.Save(a.G), Kit.Save(b.G), "end state");
        }

        [Test] public static void Fuzz_EventsOfARun_AreWellFormed()
        {
            // every event a random run emits: a known type, stamped with the play time of its tick, never in the future
            foreach (var seed in new ulong[] { 4, 9 })
                for (int variant = 0; variant < 3; variant++)
                {
                    var f = FuzzRun.Start(seed, variant, true);
                    f.G.RecordCombatEvents = true;
                    double last = 0;
                    for (int i = 0; i < 700; i++)
                    {
                        f.StepOnce();
                        var g = f.G;
                        foreach (var e in g.Events)
                        {
                            A.True(Enum.IsDefined(typeof(GameEventType), e.Type), "unknown event type " + (int)e.Type);
                            A.True(!double.IsNaN(e.Time) && e.Time <= g.S.PlayTime + 1e-9, e + " stamped " + e.Time + " at play time " + g.S.PlayTime + " (seed " + seed + " step " + f.Step + ")");
                            A.True(e.Time >= last - 1e-9, e + " went back in time: " + e.Time + " after " + last + " (seed " + seed + " step " + f.Step + "; " + f.Tail() + ")");
                            A.True(!double.IsNaN(e.V), e + " carries NaN (seed " + seed + " step " + f.Step + ")");
                            last = e.Time;
                        }
                        g.Events.Clear();
                        if (g.S.PlayTime < last) last = g.S.PlayTime; // a reload continues from the saved clock
                    }
                }
        }

        [Test] public static void Fuzz_LoadedSaves_PlayOnTheSameWayTwice()
        {
            // any moment of a random run: the save loads, what it loads into saves and loads to the same text again, two
            // loads of it play on identically (ticks + bot spending), and the loaded game is as sound as the saved one
            foreach (var seed in new ulong[] { 6, 7, 11 })
            {
                var f = FuzzRun.Start(seed, (int)(seed % 3), true);
                for (int i = 0; i < 600; i++)
                {
                    f.StepOnce();
                    f.G.Events.Clear();
                    if (i % 40 != 39) continue;
                    string j1 = Kit.Save(f.G);
                    string j2 = SaveCodec.Serialize(SaveCodec.Deserialize(j1));
                    string j3 = SaveCodec.Serialize(SaveCodec.Deserialize(j2));
                    A.True(j2 == j3, "seed " + seed + " step " + f.Step + ": a loaded save changed by another load " + Kit.FirstDiff(j2, j3) + "\n  " + f.Tail());
                    var share = SaveCodec.FromShareString(SaveCodec.ToShareString(f.G.S));
                    A.True(share != null && SaveCodec.Serialize(share) == j2, "seed " + seed + " step " + f.Step + ": the share line does not carry the same save");
                    var a = new Game(SaveCodec.Deserialize(j1)); var b = new Game(SaveCodec.Deserialize(j1));
                    a.RecordCombatEvents = b.RecordCombatEvents = false;
                    for (int t = 0; t < 250; t++)
                    {
                        a.Tick(0.1); b.Tick(0.1);
                        if (t % 50 == 49) { AutoPlayer.SpendGold(a); AutoPlayer.SpendGold(b); }
                        a.Events.Clear(); b.Events.Clear();
                    }
                    string ea = Kit.Save(a), eb = Kit.Save(b);
                    A.True(ea == eb, "seed " + seed + " step " + f.Step + ": two loads of one save diverged " + Kit.FirstDiff(ea, eb));
                    string err = Kit.Check(a);
                    A.True(err == null, "seed " + seed + " step " + f.Step + ": loaded game unsound: " + err + "\n  " + f.Tail());
                }
            }
        }

        [Test] public static void Fuzz_BotsOnly_LongRun_NoHandOuts()
        {
            // the way the game is really played hands-off: 90 minutes of ticks with the bots doing everything they can
            foreach (var seed in new ulong[] { 17, 23 })
            {
                var g = Game.NewGame(seed);
                g.RecordCombatEvents = false;
                var rng = new Rng(seed);
                for (int i = 0; i < 54000; i++)
                {
                    g.Tick(0.1);
                    if (i % 50 == 0)
                    {
                        AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g); AutoPlayer.SpendAcorns(g); AutoPlayer.ChooseTraditions(g);
                        AutoPlayer.ManageRoster(g, AutoPlayer.RosterStrategy.TagMatch, rng); AutoPlayer.KeepFavorites(g, g.MainTag()); AutoPlayer.UseSkillsSmart(g);
                        g.ClickCart(); g.ClickPup();
                        if (AutoPlayer.ShouldPrestige(g, g.SecondsSinceProgress)) g.Prestige();
                        string err = Kit.Check(g);
                        A.True(err == null, "seed " + seed + " at " + g.S.PlayTime.ToString("0") + "s: " + err);
                    }
                    g.Events.Clear();
                }
                A.True(g.S.BestStageEver > 60, "seed " + seed + " got somewhere: stage " + g.S.BestStageEver);
            }
        }
    }
}
