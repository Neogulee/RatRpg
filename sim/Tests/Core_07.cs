// CORE-07: at the end of the world the last boss is farmed forever; only its first fall is a "never beaten before" kill.
// Failed before the fix (every kill has V = 1 and pays 3 chest keys).
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core07Tests
    {
        [Test] public static void WorldEndBoss_IsAFirstKillOnlyOnce() { Farm(true, 0); Farm(false, 1); }

        private static void Farm(bool alreadyBeaten, int expected)
        {
            var s = new GameState { RngState = 5 };
            s.Prestiges = 40; s.EndingReached = true; s.WorldEndReached = alreadyBeaten; s.Relics = 240; s.Acorns = 1e110; s.TotalAcornsEarned = 1e110;
            s.Stage = 3000; s.MaxStage = 3000; s.BestStageEver = 3000;
            s.HeroLevels = new[] { 7800, 7800, 7800, 7800, 0, 0 }; s.AutoMigrate = false; s.AutoLevel = false;
            for (int i = 0; i < 3; i++) s.Traditions[i] = 0;
            s.Talents[(int)TalentType.ThickFur] = 999; s.Talents[(int)TalentType.SharpTeeth] = 999;
            var g = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(s)));
            int kills = 0, first = 0;
            for (int i = 0; i < 20 * 120; i++)
            {
                g.Tick(0.05);
                foreach (var e in g.Events) if (e.Type == GameEventType.BossKilled) { kills++; if (e.V == 1) first++; }
                g.Events.Clear();
            }
            A.True(kills >= 3, "the party beats the last boss again and again (" + kills + ")");
            A.Eq(expected, first, "kills of the last boss (beaten before: " + alreadyBeaten + ") flagged 'never beaten before', of " + kills + ":");
        }
    }
}
