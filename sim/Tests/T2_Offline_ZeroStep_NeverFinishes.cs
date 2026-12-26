// T2-03 (낮음: 게임은 기본값 0.25만 씀, sim 도구·테스트가 dt를 넘길 때만) SimulateOffline(seconds, dt) / BeginOffline 의 dt 가 0·음수·NaN 이면 끝나지 않는다.
// 재현: BeginOffline(60, 0) → StepOffline(1000) 을 몇 번 불러도 false, 시간은 그대로. SimulateOffline(60, 0) 은 무한 루프(그래서 이 테스트는 StepOffline 으로만 본다).
// 원인: CORE-17 이 Tick(dt<=0/NaN) 을 "아무 일도 안 함"으로 바꾼 뒤, StepOffline 의 `_offT += step` 이 0(또는 NaN)만 더한다. NaN 이면 `_offT >= r.Seconds` 가 영영 거짓.
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed2_OfflineZeroStep
    {
        [Test] public static void Offline_AStepOfNoLength_DoesNotSpinForever()
        {
            foreach (double dt in new[] { 0.0, -1.0, double.NaN })
            {
                var g = Kit.Played(15, 120);
                double t0 = g.S.PlayTime;
                g.BeginOffline(60, dt);
                bool done = false;
                for (int i = 0; i < 5 && !done; i++) done = g.StepOffline(1000);   // (SimulateOffline would loop on this for ever)
                A.True(done || g.S.PlayTime > t0, "a tick length of " + dt + ": 5000 steps later nothing was simulated and it is not done");
                g.EndOffline();
            }
        }
    }
}
