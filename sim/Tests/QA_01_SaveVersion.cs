// QA-01 (높음) 통합 브랜치는 세이브에 새 칸 7개(table, orders, stamps, orderSwapAt, autoBuild, autoTalents, numStyle)를 쓰는데
// GameState.CurrentVersion 은 main 과 같은 4 다. 그래서 main(f096345) 빌드는 통합 빌드의 세이브를 SaveKind.Ok 로 읽고(PLAT-23 의
// "더 새 세이브는 건드리지 않는다"가 안 걸림), 다음 저장에서 식탁·5·6번째 자리·주문·도장·살림 스위치를 조용히 지운다.
using System;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class QA_01_SaveVersion
    {
        [Test] public static void SaveWithTableAndOrders_IsNewer_ToABuildThatDoesNotKnowThem()
        {
            // main (f096345) is version 4 and knows none of these keys: a save that carries them must say it is newer
            const int mainVersion = 4;
            var g = Kit.Veteran(3);
            g.S.Ore = 1e6;
            var extra = g.AddMember(HeroClass.Slinger, 3, MemberTrait.None, null);
            A.True(g.UpgradeTable(), "the table goes up");
            A.True(g.PlaceMember(extra, HeroDef.Count), "someone sits at the fifth place");
            for (int i = 0; i < 20; i++) g.Tick(0.1); // the order board fills
            string json = Kit.Save(g);
            A.True(json.Contains("\"table\":1") && json.Contains("\"orders\":[["), "the save carries the table and the orders");
            A.True(g.S.Version > mainVersion,
                "the save carries keys main (v" + mainVersion + ") drops without a word, yet says it is v" + g.S.Version + ": bump GameState.CurrentVersion");
        }
    }
}
