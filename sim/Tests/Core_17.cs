// CORE-17: odd time values are ignored, not stored. Failed before the fix (PlayTime becomes NaN for good; a negative absence is reported as is).
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core17Tests
    {
        [Test] public static void Tick_IgnoresNaNAndNegative()
        {
            var g = Game.NewGame(1);
            g.Tick(0.05); g.Tick(double.NaN); g.Tick(-5); g.Tick(double.PositiveInfinity); g.Tick(0.05);
            A.Near(0.1, g.S.PlayTime, 1e-9, "only the two real ticks count:");
            A.True(!double.IsNaN(g.S.PlayTime) && !double.IsNaN(g.S.RunTime), "play time after Tick(NaN): " + g.S.PlayTime);
        }

        [Test] public static void SimulateOffline_NeverReportsNegativeOrNaNTime()
        {
            var g = Game.NewGame(1);
            A.Eq(0.0, g.SimulateOffline(-500).Seconds, "seconds simulated for an absence of -500 s:");
            A.Eq(0.0, g.SimulateOffline(double.NaN).Seconds, "seconds simulated for an absence of NaN:");
        }
    }
}
