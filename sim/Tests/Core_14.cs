// CORE-14: notices are news once. Failed before the fix (HeroUnlocked again every run; three notices again after every load).
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core14Tests
    {
        private static GameState Veteran()
        {
            var s = new GameState { RngState = 99 };
            s.Prestiges = 6; s.Acorns = 5000; s.BestStageEver = 400; s.HeroesEverHired = 0xF; s.PlayTime = 72000; s.RunTime = 600; s.AutoLevel = false;
            return s;
        }

        [Test] public static void HeroUnlocked_OnlyForHeroesNeverHired()
        {
            var s = Veteran(); s.Stage = 1; s.MaxStage = 1; s.HeroLevels = new[] { 300, 0, 0, 0, 0, 0 };
            var g = new Game(s); g.RecordCombatEvents = false; int n = 0;
            for (int i = 0; i < 20 * 300; i++) { g.Tick(0.05); foreach (var e in g.Events) if (e.Type == GameEventType.HeroUnlocked) n++; g.Events.Clear(); }
            A.True(g.S.Zone >= 5, "the run passed the zones where heroes join (zone " + g.S.Zone + ")");
            A.Eq(0, n, "HeroUnlocked events on a 7th run, for heroes hired many times before:");
        }

        [Test] public static void Notices_DoNotRepeatAfterLoad()
        {
            var s = Veteran(); s.Stage = 205; s.MaxStage = 205; s.HeroLevels = new[] { 400, 400, 400, 400, 0, 0 }; s.RunGoldEarned = 1.6e7; s.Ore = 100;
            var g = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(s))); int n = 0;
            for (int i = 0; i < 100; i++)
            {
                g.Tick(0.05);
                foreach (var e in g.Events) if (e.Type == GameEventType.PrestigeAvailable || e.Type == GameEventType.VillageAffordable || e.Type == GameEventType.TraditionAvailable) n++;
                g.Events.Clear();
            }
            A.Eq(0, n, "'you can migrate / build / choose a tradition' notices in the first 5 s after a load (all were already true when it was saved):");
        }
    }
}
