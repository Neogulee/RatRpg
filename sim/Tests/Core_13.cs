// CORE-13: a golden runaway that stepped out always ends with RareCaught or RareEscaped — also when the field is cleared
// under it (party wipe, boss failure, migration). Failed before the fix (14 of 24 vanish without an event at a wall).
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core13Tests
    {
        [Test] public static void Rare_AlwaysEndsWithAnEvent()
        {
            int appeared = 0, ended = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var s = new GameState { RngState = seed };
                s.Prestiges = 6; s.Acorns = 5000; s.Stage = 395; s.MaxStage = 395; s.BestStageEver = 400; s.AutoLevel = false;
                s.HeroLevels = new[] { 700, 700, 700, 700, 0, 0 }; s.PlayTime = 72000; s.RunTime = 600;
                var g = new Game(s); g.RecordCombatEvents = false; g.RareTimer = 1;
                for (int i = 0; i < 20 * 1200; i++)
                {
                    g.Tick(0.05);
                    foreach (var e in g.Events)
                    {
                        if (e.Type == GameEventType.RareAppeared) appeared++;
                        if (e.Type == GameEventType.RareCaught || e.Type == GameEventType.RareEscaped) ended++;
                    }
                    g.Events.Clear();
                }
                if (g.RareOnField) appeared--; // still standing at the end: not over yet
            }
            A.True(appeared > 5, "runaways stepped out (" + appeared + ")");
            A.Eq(appeared, ended, "runaways that ended with an event:");
        }
    }
}
