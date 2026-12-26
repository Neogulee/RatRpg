// QA-06 (보통) 자유 자리(5·6번째)에 "이번 생에 한 번도 고용한 적 없는 직업"의 식구를 앉히면 HeroesEverHired 비트가 안 켜진다.
// 불러올 때는 RememberHired 가 켜므로, 돌고 있는 게임의 세이브와 불러온 뒤의 세이브가 달라진다(#207 이후 규칙: 글자까지 같아야 함).
// 겉으로는: 앱을 껐다 켰는지에 따라 그 직업의 "처음 합류"(HeroHired V=1)·"고용 가능"(HeroUnlocked) 알림이 나오거나 안 나온다.
// 찾은 방법: FuzzRun + 자리 액션, 시드 100 시작 0 (grants) 걸음 195 — everHired 7 → 15. 시드 60개 × 9000걸음에서 7건, 모두 이 한 종류.
// 원인: Core/Game.Slots.cs Seat() (PlaceMember·SwapSlots 가 부름)와 Core/Game.Actions.cs Prestige() 의 "자유 자리는 레벨 1로 따라온다"가
using System;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class QA_06_FreeSeatEverHired
    {
        [Test] public static void SeatingAClassNeverHired_SavesTheSameAsALoadWould()
        {
            var g = Game.NewGame(5);
            g.RecordCombatEvents = false;
            g.S.Prestiges = 1; g.S.FirstGuestCame = true;            // the table is open after the first migration
            g.S.BestStageEver = 400;                                 // every class has been met: any may sit at a free place
            g.S.Ore = 1e6;
            A.Eq(1, g.S.HeroesEverHired & 0xF, "only the keeper has ever been hired in this save");
            var mage = g.AddMember(HeroClass.EmberMage, 3, MemberTrait.None, null);
            A.True(g.UpgradeTable(), "the table goes up");
            A.True(g.PlaceMember(mage, HeroDef.Count), "the ember mage sits at the fifth place");
            A.True(g.SlotHired(HeroDef.Count), "and fights there");
            string running = Kit.Save(g);
            string loaded = SaveCodec.Serialize(SaveCodec.Deserialize(running));
            A.True(running == loaded, "the running game's save changes by loading it: " + Kit.FirstDiff(running, loaded));
        }
    }
}
