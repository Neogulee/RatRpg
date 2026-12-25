// CORE-01: a loaded game must not auto-migrate just because it was loaded.
// Failed before the fix (prestiges 6 -> 7 within 5 s of play); passes once Game's constructor sets _lastProgressTime = S.PlayTime.
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core01Tests
    {
        private static GameState MidRun()
        {
            var s = new GameState { RngState = 99 };
            s.Prestiges = 6; s.AutoMigrate = true; s.Acorns = 5000; s.TotalAcornsEarned = 5000;
            s.Stage = 205; s.MaxStage = 205; s.BestStageEver = 400;
            s.HeroLevels = new[] { 400, 400, 400, 400, 0, 0 };
            s.RunGoldEarned = 1.6e7;            // a migration now would bring 4 acorns against 5000 held
            s.PlayTime = 20 * 3600; s.RunTime = 600;
            return s;
        }

        [Test] public static void AutoMigrate_DoesNotFireRightAfterLoad()
        {
            var g = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(MidRun())));
            for (int i = 0; i < 100; i++) g.Tick(0.05);
            A.Eq(6, g.S.Prestiges, "5 s after a load, with 4 acorns to gain against 5000 held:");
        }

        [Test] public static void AutoMigrate_DoesNotFireInTheFirstOfflineSeconds()
        {
            var g = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(MidRun())));
            var rep = g.SimulateOffline(120);
            A.Eq(0, rep.Migrations, "two minutes away:");
        }
    }
}
