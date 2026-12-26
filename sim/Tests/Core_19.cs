// CORE-19: when the last hero fell and another enemy was due to strike in the same tick, TickEnemies returned before looking
// for a wipe, so the wipe came a tick or two late (4 % of wipes at the real tick, 14-15 % at the report's and the offline one).
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core19Tests
    {
        [Test] public static void PartyWipe_IsSettledInTheTickTheLastHeroFalls()
        {
            foreach (double dt in new[] { (double)0.05f, 0.2, 0.25 })
            {
                int wipes = 0;
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    var s = new GameState { RngState = seed };
                    s.Prestiges = 6; s.Acorns = 5000; s.Stage = 395; s.MaxStage = 395; s.BestStageEver = 400; s.AutoLevel = false;
                    s.HeroLevels = new[] { 700, 700, 700, 700, 0, 0 }; s.PlayTime = 72000; s.RunTime = 600;
                    var g = new Game(s) { RecordCombatEvents = false, LootEnabled = false }; // the party stays at this wall
                    bool down = false; // everyone lay there at the end of the last tick: that wipe has been settled
                    for (int i = 0; i < (int)(20 * 60 / dt); i++)
                    {
                        g.Tick(dt);
                        bool wiped = Kit.Count(g, GameEventType.PartyWiped) > 0;
                        g.Events.Clear();
                        bool alive = false;
                        for (int h = 0; h < g.PartySlots; h++) if (g.S.IsHiredAt(h) && g.Heroes[h].Alive) alive = true;
                        if (wiped) wipes++;
                        A.True(alive || down || wiped, "tick " + dt + " seed " + seed + " #" + i + ": everyone is down and no wipe was called");
                        down = !alive;
                    }
                }
                A.True(wipes > 50, "tick " + dt + ": the party was wiped often enough to tell: " + wipes);
            }
        }
    }
}
