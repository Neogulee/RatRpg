// TEST-07 (아주 낮음) 돌고 있는 게임을 저장한 글자와, 그것을 불러와 다시 저장한 글자가 다르다(두 필드뿐; 한 번 불러온 뒤로는 안정).
//  - bestLv: 새 게임은 HeroLevels[0]=1 인데 BestHeroLevels[0]=0 으로 저장 → 불러오면 Sanitize가 1로 올림.
//  - failStreak: 실행 중에는 30을 넘을 수 있는데(같은 벽 31번 실패) 불러오면 30으로 자름.
// 기능 영향 없음(재도전 간격은 320초 상한). 세이브 비교(cmp)로 회귀를 볼 때만 걸린다.
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed_SaveIdentity
    {
        [Test] public static void Save_OfARunningGame_IsByteIdenticalAfterALoad()
        {
            var diffs = new SortedDictionary<string, string>();
            foreach (var seed in new ulong[] { 1, 2, 3 })
                for (int variant = 0; variant < 3; variant++)
                {
                    var f = FuzzRun.Start(seed, variant, true);
                    for (int i = 0; i < 900; i++)
                    {
                        f.StepOnce();
                        f.G.Events.Clear();
                        if (i % 4 != 0) continue;
                        string j1 = Kit.Save(f.G), j2 = SaveCodec.Serialize(SaveCodec.Deserialize(j1));
                        if (j1 == j2) continue;
                        var a = SaveRobustnessTests.TopLevel(j1); var b = SaveRobustnessTests.TopLevel(j2);
                        for (int k = 0; k < a.Count && k < b.Count; k++)
                        {
                            string va = j1.Substring(a[k].Value[0], a[k].Value[1] - a[k].Value[0]), vb = j2.Substring(b[k].Value[0], b[k].Value[1] - b[k].Value[0]);
                            if (va != vb && !diffs.ContainsKey(a[k].Key))
                                diffs[a[k].Key] = "\"" + a[k].Key + "\": " + (va.Length > 60 ? va.Substring(0, 60) + "..." : va) + " -> " + (vb.Length > 60 ? vb.Substring(0, 60) + "..." : vb) + "  (seed " + seed + " start " + variant + " step " + f.Step + ", after " + f.Last + ")";
                        }
                    }
                }
            A.True(diffs.Count == 0, "fields a load changes:\n    " + string.Join("\n    ", diffs.Values));
        }
    }
}
