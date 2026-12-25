// TEST-09 (낮음) NumberFormat.Duration / Clock 에 NaN·∞·아주 큰 값이 오면 "-8s" 같은 쓰레기가 나온다((long)NaN = long.MinValue, x64).
// 지금 호출부는 대부분 유한값이지만 손상 세이브의 boardAt·playTime(1e300은 Num()을 통과)이 그대로 Duration으로 간다(TEST-06 g).
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed_DurationOddInput
    {
        [Test] public static void NumberFormat_Duration_Clock_OddInput_NeverNegativeGarbage()
        {
            foreach (double v in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 1e300, 1e19, -1e300 })
            {
                string d = NumberFormat.Duration(v), c = NumberFormat.Clock(v);
                A.True(!d.Contains("-") && d.Length > 0 && d.Length < 24, "Duration(" + v + ") = " + d);
                A.True(!c.Contains("-") && c.Length > 0 && c.Length < 24, "Clock(" + v + ") = " + c);
            }
        }
    }
}
