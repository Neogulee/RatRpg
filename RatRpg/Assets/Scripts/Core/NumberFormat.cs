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

        /// <summary>How big numbers are written (GameState.NumberStyle): 0 = letters (15.9ae), 1 = scientific (1.59e28),
        /// 2 = Korean units (1.59양; letters while the language is not Korean).</summary>
        public static int Style;

        private static readonly string[] KoreanUnits = { "", "만", "억", "조", "경", "해", "자", "양", "구", "간", "정", "재", "극", "항하사", "아승기", "나유타", "불가사의", "무량대수" }; // each 10^4 times the last

        private static string Scientific(double a) { return a.ToString("0.00e0", CultureInfo.InvariantCulture); }

        private static string Korean(double a)
        {
            if (a >= 1e72) return Scientific(a);
            int unit = Math.Min(KoreanUnits.Length - 1, (int)Math.Floor(Math.Log10(a) / 4));
            double scaled = a / Math.Pow(10, 4 * unit);
            if (scaled < 1 && unit > 0) { unit--; scaled *= 10000; } // Log10 rounded up just below a unit
            if (scaled >= 9999.5 && unit < KoreanUnits.Length - 1) { unit++; scaled /= 10000; }
            string fmt = scaled < 9.995 ? "0.00" : scaled < 99.95 ? "0.0" : "0";
            return scaled.ToString(fmt, CultureInfo.InvariantCulture) + KoreanUnits[unit];
        }

        /// <summary>Short human number: 999, 1.23K, 45.6M, 7.89aa ...</summary>
        public static string Short(double v)
        {
            if (double.IsNaN(v)) return "NaN";
            if (double.IsInfinity(v)) return v > 0 ? "∞" : "-∞";
            bool neg = v < 0;
            double a = Math.Abs(v);
            string s;
            if (a >= 1000 && Style == 1) return (neg ? "-" : "") + Scientific(a);
            if (a >= 1000 && Style == 2 && Loc.Lang == "ko") return (neg ? "-" : "") + Korean(a);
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
                    // the format is picked by what the number rounds to: never "10.00K", "100.0K" or "1000K"
                    // (ToString rounds from 15 digits, so a hair below the edge already goes up)
                    double edge = scaled * (1 + 1e-13);
                    string fmt = edge < 9.995 ? "0.00" : edge < 99.95 ? "0.0" : "0";
                    if (edge >= 999.5) { tier++; scaled /= 1000; fmt = "0.00"; }
                    if (tier >= Suffixes.Length) s = a.ToString("0.00e0", CultureInfo.InvariantCulture);
                    else
                        s = scaled.ToString(fmt, CultureInfo.InvariantCulture) + Suffixes[tier];
                }
            }
            return neg && s != "0" ? "-" + s : s;
        }

        /// <summary>"m:ss" for short countdowns.</summary>
        public static string Clock(double seconds)
        {
            if (double.IsNaN(seconds)) seconds = 0;
            int s = (int)Math.Ceiling(Math.Min(359999, Math.Max(0, seconds)));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        public static string Duration(double seconds)
        {
            if (double.IsNaN(seconds) || seconds < 0) seconds = 0;
            seconds = Math.Min(seconds, 3.6e9);
            long t = (long)seconds;
            long h = t / 3600, m = (t % 3600) / 60, sec = t % 60;
            if (h > 0) return h + "h " + m.ToString("00") + "m";
            if (m > 0) return m + "m " + sec.ToString("00") + "s";
            return sec + "s";
        }

        public static string Pct(double fraction)
        {
            if (double.IsNaN(fraction) || double.IsInfinity(fraction)) return "0%";
            return (fraction * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }
    }
}
