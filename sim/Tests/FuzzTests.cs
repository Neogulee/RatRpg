using System;
using System.Text.RegularExpressions;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class FuzzTests
    {
        /// <summary>Corrupted saves must either be rejected or load into a game that keeps running.</summary>
        [Test] public static void CorruptedSaves_NeverCrashTheGame()
        {
            var g = Game.NewGame(77);
            g.RecordCombatEvents = false;
            for (int i = 0; i < 20000; i++) { g.Tick(0.1); if (i % 50 == 0) AutoPlayer.SpendGold(g); g.Events.Clear(); }
            // lists a young game leaves empty: a mutation can only hit what is there
            g.S.Board.Add(new Member { Class = HeroClass.Slinger, Stars = 2, NameIndex = 3, Trait = MemberTrait.Lucky, Tag = KeywordTag.Hunt });
            g.S.HeirloomPending = ItemGen.Generate(new Rng(5), g.S.NextItemId++, 1, 0, false); g.S.HeirloomHero = 1;
            g.S.ChestOffer.Add(ItemGen.Generate(new Rng(6), g.S.NextItemId++, 1, 0, false));
            g.S.Nursery.Add(g.S.PlayTime);
            g.SyncRngToState();
            string json = SaveCodec.Serialize(g.S);
            var rng = new Rng(1);
            var numbers = new Regex(@"-?\d+(\.\d+)?(E[+-]?\d+)?");
            string[] evil = { "-1", "0", "1e308", "-1e308", "999999", "2147483647", "-2147483648", "3.5", "1e-300", "-5", "99" };
            int loaded = 0;
            for (int trial = 0; trial < 300; trial++)
            {
                string mutated = numbers.Replace(json, m => rng.Chance(0.08) ? evil[rng.Range(0, evil.Length)] : m.Value);
                if (rng.Chance(0.2)) mutated = mutated.Substring(0, rng.Range(1, mutated.Length)); // truncated file
                var st = SaveCodec.FromShareString(SaveCodec.SharePrefix + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(mutated)));
                if (st == null) continue;
                loaded++;
                try
                {
                    var game = new Game(st);
                    game.RecordCombatEvents = true;
                    for (int t = 0; t < 200; t++) { game.Tick(0.1); game.Events.Clear(); }
                    AutoPlayer.SpendGold(game);
                    game.SimulateOffline(120);
                    game.S.Acorns = Math.Max(game.S.Acorns, 1e6); game.S.Prestiges = Math.Max(game.S.Prestiges, 1);
                    game.Recruit(0); game.Prestige();
                    for (int t = 0; t < 50; t++) game.Tick(0.1);
                    SaveCodec.Serialize(game.S);
                    Loc.ItemName(ItemGen.Generate(game.Rng, 1, Math.Max(1, game.S.Zone), 0, false));
                }
                catch (Exception e)
                {
                    throw new AssertFailed("trial " + trial + " crashed: " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
                }
            }
            A.True(loaded > 50, "most mutated saves still load: " + loaded);
        }
    }
}
