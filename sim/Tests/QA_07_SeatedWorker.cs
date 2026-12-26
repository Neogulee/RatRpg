// QA-07 (낮음, 손댄·손상 세이브만) 세이브에서 "가게 일을 하는 식구"가 원정 자리에 적혀 있으면, 불러온 뒤에도 일을 계속한다(싸우면서 광석도 캠).
// 정상 경로(Seat)는 자리에 앉을 때 일을 뗀다. main 의 고향 자리 4칸도 같은 구멍이 있고, 통합에서 자유 자리 5·6으로 넓어졌다.
using System;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class QA_07_SeatedWorker
    {
        [Test] public static void DamagedSave_ARatAtTheTable_IsNotAlsoAtWork()
        {
            var g = Kit.Veteran(3);
            g.S.Ore = 1e6;
            var worker = g.AddMember(HeroClass.Slinger, 3, MemberTrait.None, null);
            A.True(g.UpgradeTable(), "the table goes up");
            A.True(g.AssignJob(worker, CampJob.Ore), "the newcomer digs ore");
            string json = Kit.Save(g);
            // a hand-edited save: the worker is written into the fifth place without the job being taken off
            string edited = json.Replace("\"party\":[1,2,3,4,0,0]", "\"party\":[1,2,3,4," + worker.Id + ",0]").Replace("\"heroes\":[1,0,0,0,0,0]", "\"heroes\":[1,0,0,0,7,0]");
            A.True(edited != json, "the party line was found and edited");
            var re = new Game(SaveCodec.Deserialize(edited));
            A.Eq(worker.Id, re.S.Party[HeroDef.Count], "the worker sits at the fifth place");
            A.Eq(null, Kit.Check(re));
        }
    }
}
