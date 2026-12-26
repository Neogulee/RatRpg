// T2-02 (낮음: 지금 GameRunner는 RunOffline 첫 줄의 FinishOffline()으로 막고 있음) BeginOffline 을 끝내기 전에 한 번 더 부르면(또는 나눠 돌리는 중에 SimulateOffline) 게임이 영영 오프라인 모드로 남는다.
// 재현: BeginOffline(600) → StepOffline(100) → BeginOffline(300) → 끝까지 → EndOffline() ⇒ Offline == true, RecordCombatEvents == false (수레·아기 쥐·황금 손님이 다시는 안 오고 전투 이벤트가 안 나옴 = 화면에 타격·숫자가 안 뜸).
// 원인: Core/Game.Simulation.cs BeginOffline — `_offPrevOffline = Offline; _offPrevRec = RecordCombatEvents;` 를 이미 오프라인인 상태에서 다시 저장한다(첫 번째 보고서도 버려짐).
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed2_OfflineNested
    {
        [Test] public static void Offline_BegunTwice_DoesNotLeaveTheGameInOfflineMode()
        {
            var g = Kit.Played(15, 300, true);
            g.BeginOffline(600);
            g.StepOffline(100);
            g.BeginOffline(300);              // a second absence before the first was ended (the machine slept again mid catch-up)
            while (!g.StepOffline(1000)) { }
            g.EndOffline();
            A.True(!g.OfflineRunning, "nothing is running");
            A.True(!g.Offline, "the game is back online (carts, pups and runaways come again)");
            A.True(g.RecordCombatEvents, "combat events are recorded again");
            // the same through the one-go call while a sliced one is under way
            var h = Kit.Played(16, 300, true);
            h.BeginOffline(600);
            h.StepOffline(100);
            h.SimulateOffline(60);
            if (h.OfflineRunning) { while (!h.StepOffline(1000)) { } h.EndOffline(); }
            A.True(!h.Offline && h.RecordCombatEvents && !h.OfflineRunning, "after SimulateOffline inside a sliced absence: offline " + h.Offline + ", recording " + h.RecordCombatEvents);
        }
    }
}
