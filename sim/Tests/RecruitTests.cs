using System;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    // F2: getting rats — pups grow up, chest rat cards, the notice board, a full burrow.
    public static class RecruitTests
    {
        private static Game Migrated(ulong seed = 51)
        {
            var g = Game.NewGame(seed);
            g.S.Prestiges = Balance.RecruitUnlockPrestiges;
            g.S.Acorns = 1000;
            g.S.Stage = g.S.MaxStage = g.S.BestStageEver = 9 * Balance.StagesPerZone + 2;
            g.S.HeroLevels[1] = 30; g.S.HeroLevels[2] = 20;
            g.S.EnsureFamily(); g.RefreshHeroStats(true);
            return g;
        }

        [Test] public static void RescuedPup_GrowsIntoAMember()
        {
            var g = Migrated();
            g.PupVisibleTimer = 10;
            A.True(g.ClickPup());
            A.Eq(1, g.PupsGrowing);
            int before = g.Members.Count;
            g.S.PlayTime += Balance.PupGrowSeconds - 1; g.Tick(0.1); g.Events.Clear();
            A.Eq(before, g.Members.Count, "not yet");
            A.True(g.NextPupGrowth > 0.99);
            g.S.PlayTime += 2; g.Tick(0.1);
            A.Eq(before + 1, g.Members.Count);
            A.True(g.Events.Any(e => e.Type == GameEventType.PupGrown) && g.Events.Any(e => e.Type == GameEventType.MemberJoined));
            var m = g.Members.Last();
            A.True(m.Stars >= 1 && m.Stars <= 4 && m.NameIndex >= 0 && !g.InParty(m), "a young rat on the bench");
            A.Eq(0, g.PupsGrowing);
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(g.Members.Count, back.Members.Count);
        }

        [Test] public static void Nursery_SurvivesSave()
        {
            var g = Migrated();
            g.PupVisibleTimer = 10; g.ClickPup();
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(1, back.Nursery.Count);
            A.Near(g.S.Nursery[0], back.Nursery[0], 1e-9);
        }

        [Test] public static void Board_ThreeDistinctClasses_RecruitWithAcorns_Refresh()
        {
            var g = Migrated();
            g.Tick(0.1);
            A.Eq(Balance.BoardSize, g.Board.Count);
            A.Eq(g.Board.Count, g.Board.Select(m => m.Class).Distinct().Count(), "distinct classes");
            A.True(g.Board.All(m => m.NameIndex >= 0) && g.Board.Select(m => m.NameIndex).Distinct().Count() == g.Board.Count, "named, no repeats");
            var card = g.Board[0];
            double cost = g.RecruitCost(card), acorns = g.S.Acorns;
            var m = g.Recruit(0);
            A.True(m != null && m.Class == card.Class && m.Stars == card.Stars && m.NameIndex == card.NameIndex);
            A.Near(acorns - cost, g.S.Acorns, 1e-9);
            A.Eq(Balance.BoardSize - 1, g.Board.Count);
            g.S.Acorns = 0;
            A.True(!g.CanRecruit(0), "can't afford");
            A.True(g.BoardRefreshIn > 0);
            g.S.PlayTime += Balance.BoardRefreshSeconds + 1; g.Tick(0.1);
            A.Eq(Balance.BoardSize, g.Board.Count, "refreshed");
            A.True(g.Events.Any(e => e.Type == GameEventType.BoardRefreshed));
            var fresh = Game.NewGame(3); fresh.Tick(0.1);
            A.True(!fresh.BoardUnlocked && fresh.Board.Count == 0, "after the first migration");
        }

        [Test] public static void Chest_RatCard_JoinsTheBurrow_NeverAutoPicked()
        {
            int seen = 0;
            for (int seed = 0; seed < 60 && seen < 3; seed++)
            {
                var g = Migrated((ulong)(seed + 100));
                g.GainChest(10); g.OpenChest();
                int i = g.ChestOffer.ToList().FindIndex(c => c.Recruit != null);
                if (i < 0) { A.True(g.ChestOffer.All(c => c.HasKeywords)); continue; }
                seen++;
                A.True(g.BestCard(g.ChestOffer) != i, "the auto-open takes gear");
                int n = g.Members.Count; double ore = g.S.Ore;
                A.True(g.PickChest(i));
                A.Eq(n + 1, g.Members.Count);
                A.True(g.S.Ore > ore, "the gear cards became ore");
                A.True(g.Events.Any(e => e.Type == GameEventType.ChestOpened && e.S == "-1"));
            }
            A.True(seen >= 3, "rat cards show up (~20%)");
        }

        [Test] public static void FullBurrow_NewcomersBecomeAcorns_ReleaseMakesRoom()
        {
            var g = Migrated();
            while (g.Members.Count < Balance.MemberCap) g.AddMember(HeroClass.Digger, 1, MemberTrait.None, null);
            A.True(g.BurrowFull);
            g.Tick(0.1);
            double a = g.S.Acorns;
            A.True(g.Recruit(0) == null && !g.CanRecruit(0), "no room");
            g.PupVisibleTimer = 10; g.ClickPup();
            g.S.PlayTime += Balance.PupGrowSeconds + 1; g.Events.Clear(); g.Tick(0.1);
            A.True(g.Events.Any(e => e.Type == GameEventType.BurrowFull) && g.S.Acorns > a);
            A.Eq(Balance.MemberCap, g.Members.Count);
            A.True(!g.ReleaseMember(g.PartyMember(HeroClass.Digger)), "party stays");
            A.True(g.ReleaseMember(g.Bench()[0]));
            A.True(!g.BurrowFull);
        }
    }
}
