// T2-01 (낮음~중: 돌아왔을 때 보고서 숫자) 오프라인 나눠 돌리기에서 조각 사이에 이벤트 목록을 비우면, 조각의 첫 틱에 일어난 이주가 보고서에서 빠진다.
// 재현: 이주 7회 베테랑(자동 이주 켬) 세이브, 2.5시간 자리 비움. 한 번에 돌리면 이주 3회(틱 8352·19176·33440). 각 이주 틱 바로 앞에서 조각을 끊고 Events.Clear() → 보고서 Migrations 0, Acorns 0(상태는 같음).
//   GameRunner.TickOffline 은 실제로 조각(1000틱)마다 KeepNotable()에서 Game.Events.Clear() 를 부른다 → 조각 경계에 걸린 이주(약 1/1000)는 "돌아왔어요" 창의 이주 횟수·도토리·레벨 합계에서 빠진다.
// 원인: Core/Game.Simulation.cs StepOffline — `_offFirstEvent`(지난번까지 본 이벤트 수)를 목록 색인으로 쓴다. 호출자가 목록을 비우면 색인이 새 목록 길이보다 커서
//   `for (; _offFirstEvent < Events.Count; ...)` 가 안 돌고, 바로 아래 `if (_offFirstEvent > Events.Count) _offFirstEvent = Events.Count;` 가 그 틱의 이벤트를 "이미 본 것"으로 넘긴다.
//   PlatformTests.Offline_InSlices_EqualsOneGo 는 목록을 비우지만 그 시나리오(새 게임 40분)는 자동 이주가 없어 못 잡았다.
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed2_OfflineSliceReport
    {
        private static string VeteranSave(ulong seed)
        {
            var g = Kit.Veteran(seed);
            for (int i = 0; i < 6000; i++) { g.Tick(0.1); g.Events.Clear(); }
            return Kit.Save(g);
        }

        [Test] public static void Offline_Slices_WithTheEventListEmptiedBetween_CountEveryMigration()
        {
            string save = VeteranSave(5);
            const double away = 2.5 * 3600;
            // where the veteran migrates: the number of each tick that ends with one more migration
            var probe = new Game(SaveCodec.Deserialize(save));
            var at = new List<int>();
            int tick = 0, p = probe.S.Prestiges;
            probe.BeginOffline(away);
            bool done = false;
            while (!done) { done = probe.StepOffline(1); tick++; if (probe.S.Prestiges != p) { at.Add(tick); p = probe.S.Prestiges; } }
            var whole = probe.EndOffline();
            A.True(at.Count >= 1 && whole.Migrations == at.Count, "the veteran migrated while away: " + at.Count + " (report " + whole.Migrations + ")");
            // the runner's way (GameRunner.TickOffline): a slice, keep the notable events, empty the list, the next slice.
            // Here a slice ends right before each migration, so the migration is the first thing the next slice sees.
            var g = new Game(SaveCodec.Deserialize(save));
            g.BeginOffline(away);
            int stepped = 0;
            foreach (int t in at)
            {
                if (t - 1 > stepped) { g.StepOffline(t - 1 - stepped); stepped = t - 1; }
                g.Events.Clear();
            }
            while (!g.StepOffline(1000)) g.Events.Clear();
            var r = g.EndOffline();
            A.Eq(Kit.Save(probe), Kit.Save(g), "the state does not depend on the slicing");
            A.Eq(whole.Migrations, r.Migrations, "migrations in the welcome-back report (ticks " + string.Join(",", at) + ")");
            A.Eq(whole.Acorns, r.Acorns, "acorns in the welcome-back report");
            A.Eq(whole.LevelsGained, r.LevelsGained, "levels in the welcome-back report");
        }

        [Test] public static void Offline_RunnerSlices_AfterASleepMidSession_CountEveryMigration()
        {
            // exactly what GameRunner does (slices of 1000 ticks, the list emptied after each), in the one situation where a
            // migration can fall on a slice's first tick today: the machine slept in the middle of a session, 1.75 s into
            // the 2 s bookkeeping period. Found by a sweep: 1 of 72 such runs (183 migrations) lost one; none of 72 runs
            // that began right after a load did (there migrations fall on ticks 8k, slices begin on ticks 1000k + 1).
            var v = Kit.Veteran(1);
            for (int i = 0; i < 6000; i++) { v.Tick(0.1); v.Events.Clear(); }
            string save = Kit.Save(v);
            var a = new Game(SaveCodec.Deserialize(save)); var b = new Game(SaveCodec.Deserialize(save));
            for (int i = 0; i < 35; i++) { a.Tick(0.05); b.Tick(0.05); a.Events.Clear(); b.Events.Clear(); }
            var ra = a.SimulateOffline(3 * 3600);
            b.BeginOffline(3 * 3600);
            while (!b.StepOffline(1000)) b.Events.Clear();
            var rb = b.EndOffline();
            A.Eq(Kit.Save(a), Kit.Save(b), "the state does not depend on the slicing");
            A.Eq(ra.Migrations, rb.Migrations, "migrations in the welcome-back report");
            A.Eq(ra.Acorns, rb.Acorns, "acorns in the welcome-back report");
        }
    }
}
