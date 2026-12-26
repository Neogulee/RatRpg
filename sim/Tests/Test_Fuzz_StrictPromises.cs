// TEST-01/03/04 를 무작위 퍼즈로 본 것(Kit.StrictErrors): 가보 표시가 가리키는 장비가 없음 / 스폰보다 킬이 많음 / 싸우는 최대 체력이 규칙과 다름.
// main에서 찾은 첫 재현: 가보 — 시드 1 시작 0 걸음 218(+item 뒤 자동 장착), 두 번 죽음 — 시드 2 시작 2 걸음 285(스테이지 96, 스폰 2에 킬 3), 캐시 — 시드 1 시작 0 걸음 1161(release 직후).
// 세 버그를 다 고치면 통과한다. 그때 Kit.StrictErrors의 검사를 Kit.Check로 옮기면 PropertyFuzzTests가 계속 지켜 준다.
// 12-26: 가보가 없어져 "가보가 사라짐" 대신 "장비 수치 = 이번 판 최고 지역 × 굴림"을 지킨다(stale-gear).
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed_StrictFuzz
    {
        [Test] public static void Fuzz_StrictPromises_GearNumbersAndCaches()
        {
            var first = new SortedDictionary<string, string>();
            foreach (var seed in new ulong[] { 1, 2, 3, 5, 8, 13 })
                for (int variant = 0; variant < 3; variant++)
                {
                    var f = FuzzRun.Start(seed, variant, true);
                    string where = "seed " + seed + " start " + variant;
                    var had = new HashSet<string>();   // kinds broken at the last look: a finding is the moment a promise breaks, not every step it stays broken
                    Action<FuzzRun, string> look = (run, when) =>
                    {
                        var now = new HashSet<string>();
                        foreach (var err in Kit.StrictErrors(run.G))
                        {
                            string kind = err.Substring(0, err.IndexOf(':'));
                            now.Add(kind);
                            if (had.Contains(kind)) continue;
                            // a stale number is told apart by what was done just before; the others are one finding each
                            string label = kind.StartsWith("stale") ? kind + " " + when + " " + new string(run.Last.TakeWhile(ch => char.IsLetter(ch) || ch == '+' || ch == '-').ToArray()) + (run.Last.EndsWith("+") ? "+" : "") : kind;
                            if (!first.ContainsKey(label)) first[label] = label + " — " + where + " step " + run.Step + ": " + err + (kind.StartsWith("stale") ? "" : "\n        last actions: " + run.Tail());
                        }
                        had = now;
                    };
                    f.Probe = run => look(run, "right after");
                    for (int i = 0; i < 1500; i++) { f.StepOnce(); look(f, "after the wait following"); f.G.Events.Clear(); }
                }
            A.True(first.Count == 0, first.Count + " kinds of broken promise:\n    " + string.Join("\n    ", first.Values.Take(40)));
        }
    }
}
