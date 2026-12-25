// TEST-04 (낮음) 캠프 요리사를 방출해도 싸우는 영웅의 최대 체력(Unit.MaxHp)이 그대로다(다음 RefreshHeroStats까지 요리 보너스가 남음).
// 원인: Core/Game.Recruit.cs ReleaseMember 에 RefreshHeroStats(false) 가 없다(AssignJob·Merge·AssignMember에는 있음).
// 무작위 퍼즈(시드 6 × 시작 3 × 1500걸음)에서 캐시가 어긋나는 경로는 이것 하나뿐이었다.
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed_ReleaseCook
    {
        [Test] public static void ReleasingACook_TakesTheBonusAway_AtOnce()
        {
            var g = Kit.Veteran(8);
            var cook = g.AddMember(HeroClass.Herbalist, 3, MemberTrait.None, null);
            double plain = g.Heroes[0].MaxHp;
            A.True(g.AssignJob(cook, CampJob.Cook));
            double with = g.Heroes[0].MaxHp;
            A.True(with > plain, "a cook raises max hp");
            A.True(g.ReleaseMember(cook));
            A.Near(plain, g.HeroMaxHp(HeroClass.Digger), plain * 1e-9, "the rules: no cook, no bonus");
            A.Near(g.HeroMaxHp(HeroClass.Digger), g.Heroes[0].MaxHp, plain * 1e-9, "the fighting keeper has what the rules say");
        }
    }
}
