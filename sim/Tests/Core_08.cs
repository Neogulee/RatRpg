// CORE-08: NumberFormat.Short never rounds up into a fourth digit ("1000K", "100.0K", "10.00K").
// Failed before the fix.
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core08Tests
    {
        private static string Digits(string s)
        {
            int k = 0; if (s.StartsWith("-")) s = s.Substring(1);
            while (k < s.Length && (char.IsDigit(s[k]) || s[k] == '.')) k++;
            return s.Substring(0, k);
        }

        [Test] public static void NumberFormat_NeverShowsFourDigitsBeforeASuffix()
        {
            for (int tier = 1; tier <= 99; tier++)
                foreach (var f in new[] { 9.994, 9.995, 9.9999, 99.94, 99.95, 99.999, 999.4, 999.5, 999.994, 999.995, 999.9999, 1.0 })
                {
                    double v = System.Math.Pow(1000, tier) * f;
                    string s = NumberFormat.Short(v), d = Digits(s);
                    A.True(d.Replace(".", "").Length <= 3, v.ToString("R") + " -> \"" + s + "\"");
                }
        }

        [Test] public static void NumberFormat_BoundaryExamples()
        {
            A.Eq("10.0K", NumberFormat.Short(9995));
            A.Eq("100K", NumberFormat.Short(99950));
            A.Eq("1.00M", NumberFormat.Short(999500));
            A.Eq("999K", NumberFormat.Short(999499));
            A.Eq("1.00ab", NumberFormat.Short(9.996e17));
            A.Eq("0", NumberFormat.Short(-0.04));
            A.Eq("0s", NumberFormat.Duration(double.NaN));
            A.Eq("1000000h 00m", NumberFormat.Duration(1e300));
            A.Eq("5999:59", NumberFormat.Clock(1e12));
            A.Eq("0:00", NumberFormat.Clock(double.NaN));
            A.Eq("0%", NumberFormat.Pct(double.NaN));
            A.Eq("-1.00M", NumberFormat.Short(-999500));
        }
    }
}
