using System;
using System.Globalization;

namespace RatRpg.Core
{
    public static class NumberFormat
    {
        // "", K, M, B, T, then aa..zz (enough for 1e2000)
        private static readonly string[] Suffixes = BuildSuffixes();

        private static string[] BuildSuffixes()
        {
            var l = new System.Collections.Generic.List<string> { "", "K", "M", "B", "T" };
            for (char a = 'a'; a <= 'z'; a++)
                for (char b = 'a'; b <= 'z'; b++) l.Add(a.ToString() + b);
            return l.ToArray();
        }

        /// <summary>Short human number: 999, 1.23K, 45.6M, 7.89aa ...</summary>
        public static string Short(double v)
        {
            if (double.IsNaN(v)) return "NaN";
            if (double.IsInfinity(v)) return v > 0 ? "∞" : "-∞";
            bool neg = v < 0;
            double a = Math.Abs(v);
            string s;
            if (a < 1000)
            {
                s = a < 10 && a != Math.Floor(a)
                    ? a.ToString("0.#", CultureInfo.InvariantCulture)
                    : Math.Floor(a).ToString("0", CultureInfo.InvariantCulture);
            }
            else
            {
                int tier = (int)Math.Floor(Math.Log10(a) / 3);
                if (tier >= Suffixes.Length)
                {
                    s = a.ToString("0.00e0", CultureInfo.InvariantCulture);
                }
                else
                {
                    double scaled = a / Math.Pow(1000, tier);
                    if (scaled >= 999.995) { tier++; scaled /= 1000; }
                    if (tier >= Suffixes.Length) s = a.ToString("0.00e0", CultureInfo.InvariantCulture);
                    else
                    {
                        string fmt = scaled < 10 ? "0.00" : scaled < 100 ? "0.0" : "0";
                        s = scaled.ToString(fmt, CultureInfo.InvariantCulture) + Suffixes[tier];
                    }
                }
            }
            return neg ? "-" + s : s;
        }

        /// <summary>"m:ss" for short countdowns.</summary>
        public static string Clock(double seconds)
        {
            int s = (int)Math.Ceiling(Math.Max(0, seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        public static string Duration(double seconds)
        {
            if (seconds < 0) seconds = 0;
            long t = (long)seconds;
            long h = t / 3600, m = (t % 3600) / 60, sec = t % 60;
            if (h > 0) return h + "h " + m.ToString("00") + "m";
            if (m > 0) return m + "m " + sec.ToString("00") + "s";
            return sec + "s";
        }

        public static string Pct(double fraction)
        {
            return (fraction * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }
    }
}
