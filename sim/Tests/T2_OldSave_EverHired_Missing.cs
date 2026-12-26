// T2-04 (아주 낮음: "everHired" 필드가 생기기 전의 첫 판 세이브만) 그런 세이브는 영웅이 일하고 있어도 HeroesEverHired = 0 으로 읽힌다 → 첫 이주 뒤 다시 고용하면 "처음 합류"(HeroHired V=1) 연출이 또 나오고, CORE-14 이후로는 해금 지역에서 HeroUnlocked 도 또 나온다.
// 원인: Core/SaveCodec.cs Deserialize — `I(o, "everHired", s.Prestiges > 0 ? 0xF : 0)`: 이주한 적 없는 옛 세이브는 0.
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed2_EverHired
    {
        [Test] public static void OldSave_WithoutTheEverHiredField_KnowsWhoIsOnTheTeam()
        {
            // "everHired" came later than the first saves; a first-run save from before it has heroes at work and no record
            // of having hired them: after its first migration they would be greeted as never seen
            var st = SaveCodec.Deserialize("{\"stage\":45,\"maxStage\":45,\"best\":45,\"gold\":10,\"heroes\":[30,20,10,0],\"prestiges\":0}");
            A.Eq(0x7, st.HeroesEverHired & 0xF, "heroes at work count as hired before");
            var g = new Game(st);
            g.S.MaxStage = g.S.BestStageEver = 90; g.S.RunGoldEarned = 1e12;
            A.True(g.Prestige());
            g.S.Gold = 1e6; g.Events.Clear();
            A.True(g.LevelUp(HeroClass.Slinger));
            var hired = g.Events.Find(e => e.Type == GameEventType.HeroHired);
            A.Eq(0.0, hired.V, "re-hiring an old friend after the migration is not 'the first time ever'");
        }
    }
}
