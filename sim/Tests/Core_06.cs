// CORE-06: the pup / runaway / cart timers and the frenzy are part of the game: a save and a load must not re-roll them.
// Failed before the fix (every load: pup in 600-900 s instead of what was left of 1800-3600 s).
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core06Tests
    {
        [Test] public static void Timers_SurviveSaveAndLoad()
        {
            var s = new GameState { RngState = 7 };
            s.Prestiges = 2; s.Stage = 205; s.MaxStage = 205; s.BestStageEver = 400; s.HeroLevels = new[] { 400, 400, 400, 400, 0, 0 };
            var g = new Game(s); g.RecordCombatEvents = false;
            g.PupTimer = 2345; g.RareTimer = 555; g.CartTimer = 321; g.FrenzyTimer = 17; g.GoldPerSecEma = 6.7e7;
            g.SyncRngToState();
            var re = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(g.S)));
            A.Near(2345, re.PupTimer, 1e-6, "pup timer after a load:");
            A.Near(555, re.RareTimer, 1e-6, "runaway timer after a load:");
            A.Near(321, re.CartTimer, 1e-6, "cart timer after a load:");
            A.Near(17, re.FrenzyTimer, 1e-6, "frenzy left after a load:");
            A.Near(6.7e7, re.GoldPerSecEma, 1e-3, "income average after a load:");
        }

        [Test] public static void Timers_OfAnOldOrEditedSave_StayInRange()
        {
            var old = new Game(SaveCodec.Deserialize("{\"v\":4,\"stage\":205}")); // no clocks in the save: rolled fresh, as before
            A.True(old.PupTimer >= Balance.PupFirstDelayMin && old.CartTimer > 0 && old.RareTimer >= Balance.RareFirstDelayMin, "fresh clocks: " + old.PupTimer + "/" + old.CartTimer + "/" + old.RareTimer);
            var g = new Game(SaveCodec.Deserialize("{\"v\":4,\"tOk\":true,\"tPup\":1e300,\"tCart\":1e300,\"tRare\":1e300,\"tFrenzy\":1e300,\"gps\":-5}"));
            A.Eq(Balance.PupIntervalMax, g.PupTimer); A.Eq(Balance.CartIntervalMax, g.CartTimer); A.Eq(Balance.RareIntervalMax, g.RareTimer); A.Eq(0.0, g.GoldPerSecEma);
            // the longest frenzy the game itself can give fits under the cap
            g.S.Talents[(int)TalentType.CartRegular] = Enums.TalentMaxLevel[(int)TalentType.CartRegular];
            A.Near(Balance.CartFrenzyTime * g.CartValueMult, g.FrenzyTimer, 1e-6, "frenzy cap:");
        }
    }
}
