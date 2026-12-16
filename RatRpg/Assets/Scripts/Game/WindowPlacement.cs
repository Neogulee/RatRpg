using System;

namespace RatRpg.Unity
{
    /// <summary>Screen-space rectangle in pixels (Win32 window coordinates).</summary>
    public struct WinRect
    {
        public int X, Y, W, H;
        public WinRect(int x, int y, int w, int h) { X = x; Y = y; W = w; H = h; }
        public int Right { get { return X + W; } }
        public int Bottom { get { return Y + H; } }
        public override string ToString() { return X + "," + Y + " " + W + "x" + H; }
    }

    /// <summary>
    /// Pure window-placement math (no UnityEngine, so it can be checked outside Unity).
    /// Used to bring a remembered window position back onto a monitor after the monitor layout changed.
    /// </summary>
    public static class WindowPlacement
    {
        /// <summary>Windows parks minimized windows around (-32000, -32000); never remember that.</summary>
        public static bool IsPlausible(WinRect r)
        {
            return r.W > 0 && r.H > 0 && r.X > -30000 && r.Y > -30000;
        }

        /// <summary>Area of the overlap between two rectangles (0 when they do not touch).</summary>
        public static long Overlap(WinRect a, WinRect b)
        {
            long w = Math.Min(a.Right, b.Right) - Math.Max(a.X, b.X);
            long h = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Y, b.Y);
            return w > 0 && h > 0 ? w * h : 0;
        }

        /// <summary>
        /// Move <paramref name="win"/> (keeping its size) so that it lies inside <paramref name="area"/>.
        /// If the window is larger than the area it is aligned to the area's top-left, so the title bar stays reachable.
        /// </summary>
        public static WinRect ClampInto(WinRect win, WinRect area)
        {
            int x = win.X, y = win.Y;
            if (x + win.W > area.Right) x = area.Right - win.W;
            if (y + win.H > area.Bottom) y = area.Bottom - win.H;
            if (x < area.X) x = area.X;
            if (y < area.Y) y = area.Y;
            return new WinRect(x, y, win.W, win.H);
        }

        /// <summary>Index of the work area that overlaps the window most, or the nearest one (by centre) if none overlaps.</summary>
        public static int BestArea(WinRect win, WinRect[] areas)
        {
            if (areas == null || areas.Length == 0) return -1;
            int best = -1;
            long bestOverlap = 0;
            for (int i = 0; i < areas.Length; i++)
            {
                long o = Overlap(win, areas[i]);
                if (o > bestOverlap) { bestOverlap = o; best = i; }
            }
            if (best >= 0) return best;
            long cx = win.X + win.W / 2, cy = win.Y + win.H / 2, bestD = long.MaxValue;
            for (int i = 0; i < areas.Length; i++)
            {
                var a = areas[i];
                long dx = Math.Max(Math.Max(a.X - cx, 0), cx - a.Right);
                long dy = Math.Max(Math.Max(a.Y - cy, 0), cy - a.Bottom);
                long d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Remembered position → where to put the window now, given the current monitors' work areas.</summary>
        public static WinRect Restore(WinRect saved, WinRect[] areas)
        {
            int i = BestArea(saved, areas);
            return i < 0 ? saved : ClampInto(saved, areas[i]);
        }

        /// <summary>Clamp a window size into [min, max] per axis; max wins if the screen is smaller than min.</summary>
        public static void ClampSize(ref int w, ref int h, int maxW, int maxH, int minW, int minH)
        {
            w = Math.Min(Math.Max(w, minW), Math.Max(1, maxW));
            h = Math.Min(Math.Max(h, minH), Math.Max(1, maxH));
        }

        /// <summary>Bottom-centre of a work area (the default spot for the "bar" layout).</summary>
        public static WinRect DockBottom(int w, int h, WinRect area)
        {
            return ClampInto(new WinRect(area.X + (area.W - w) / 2, area.Bottom - h, w, h), area);
        }
    }
}
