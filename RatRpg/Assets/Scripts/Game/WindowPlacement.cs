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

        /// <summary>Which work-area edge a window is stuck to (remembered per size preset).</summary>
        public enum DockEdge { None = 0, Bottom = 1, Top = 2 }

        /// <summary>Pixels from a work-area edge within which a dragged window sticks to it.</summary>
        public const int SnapDistance = 16;

        /// <summary>Put the window flush against <paramref name="edge"/> of the area, keeping its X (clamped inside).</summary>
        public static WinRect DockTo(WinRect win, WinRect area, DockEdge edge)
        {
            var r = ClampInto(win, area);
            if (edge == DockEdge.Bottom) r.Y = area.Bottom - r.H;
            else if (edge == DockEdge.Top) r.Y = area.Y;
            if (r.Y < area.Y) r.Y = area.Y; // taller than the area: keep the top reachable
            return r;
        }

        /// <summary>Edge the window is flush against (±1 px), or None.</summary>
        public static DockEdge EdgeOf(WinRect win, WinRect area)
        {
            if (Math.Abs(win.Bottom - area.Bottom) <= 1) return DockEdge.Bottom;
            if (Math.Abs(win.Y - area.Y) <= 1) return DockEdge.Top;
            return DockEdge.None;
        }

        /// <summary>
        /// Magnet for a window being dragged: within <paramref name="distance"/> px of the area's bottom/top it sticks to
        /// that edge, and the same for left/right (no dock state, just tidy). Outside the area it is left alone so the
        /// window can still be dragged to another monitor.
        /// </summary>
        public static WinRect Snap(WinRect win, WinRect area, int distance, out DockEdge edge)
        {
            edge = DockEdge.None;
            var r = win;
            if (Math.Abs(r.Bottom - area.Bottom) <= distance) { r.Y = area.Bottom - r.H; edge = DockEdge.Bottom; }
            else if (Math.Abs(r.Y - area.Y) <= distance) { r.Y = area.Y; edge = DockEdge.Top; }
            if (Math.Abs(r.X - area.X) <= distance) r.X = area.X;
            else if (Math.Abs(r.Right - area.Right) <= distance) r.X = area.Right - r.W;
            return r;
        }

        /// <summary>
        /// Is an auto-hidden taskbar possible on this monitor? Only if nothing reserves room on it (work area = whole
        /// monitor); a visible taskbar answers the question without asking Explorer.
        /// </summary>
        public static bool NeedsAutoHideQuery(WinRect work, WinRect full)
        {
            return work.X == full.X && work.Y == full.Y && work.W == full.W && work.H == full.H;
        }

        /// <summary>
        /// Leave a 2 px strip free on an edge where an auto-hidden taskbar lives, so the mouse can still reveal it
        /// even when this window sits there (and is always-on-top).
        /// </summary>
        public static WinRect ReserveAutoHide(WinRect area, bool bottom, bool top)
        {
            const int strip = 2;
            if (bottom) area.H -= strip;
            if (top) { area.Y += strip; area.H -= strip; }
            return area;
        }

        /// <summary>
        /// Frame rate for the window's situation: idle games mostly sit in the background, so render little; the
        /// simulation runs on a fixed step regardless (GameRunner catches up whatever the frame rate).
        /// Under someone's fullscreen game/video → 2 fps, minimized → 10, unfocused → 20, focused → 30.
        /// (Minimized was 2: Windows' "restore" message then waited up to half a second for the next frame, and nothing is
        /// on screen until that frame is drawn — playtest 12-22 P2. A minimized window presents nothing, so 10 is cheap.)
        /// (Unfocused was 10 until the 12-23 playtest: the game is watched beside other work, i.e. mostly unfocused,
        /// and 10 looked choppy; the same run measured 0.4% CPU, so there is room.)
        /// </summary>
        public const int UnfocusedFps = 20, MinimizedFps = 10;
        public static int FrameRate(bool focused, bool minimized, bool otherFullscreen)
        {
            if (otherFullscreen) return 2;
            if (minimized) return MinimizedFps;
            return focused ? 30 : UnfocusedFps;
        }

        // SHQueryUserNotificationState
        public const int ShellBusy = 2, ShellD3DFullscreen = 3, ShellPresentation = 4;

        /// <summary>Monitor-sized windows that belong to Windows itself: desktop, taskbar, Start/search/notifications,
        /// Alt+Tab, task view.</summary>
        public static bool IsShellClass(string c)
        {
            switch (c)
            {
                case "Progman": case "WorkerW": case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd":
                case "Windows.UI.Core.CoreWindow": case "XamlExplorerHostIslandWindow": case "MultitaskingViewFrame":
                case "ForegroundStaging": case "TaskSwitcherWnd": case "ApplicationManager_DesktopShellWindow": return true;
                default: return false;
            }
        }

        /// <summary>
        /// Is the foreground window someone's fullscreen game/video/slideshow on our monitor, i.e. should the strip step back?
        /// (P5: too loose a test made "always on top" come and go.) The shell must say "do not disturb"; a real D3D
        /// fullscreen app then only has to cover the monitor, anything else must match it exactly and have no title bar or
        /// sizing frame (a maximised window hangs 8 px over the edges).
        /// </summary>
        public static bool IsFullscreenApp(int shellState, WinRect fg, WinRect monitor, uint style, string className)
        {
            if (IsShellClass(className)) return false;
            if (shellState == ShellD3DFullscreen)
                return fg.X <= monitor.X && fg.Y <= monitor.Y && fg.Right >= monitor.Right && fg.Bottom >= monitor.Bottom;
            if (shellState != ShellBusy && shellState != ShellPresentation) return false;
            const uint caption = 0x00C00000, thickFrame = 0x00040000;
            if ((style & caption) == caption || (style & thickFrame) != 0) return false;
            return Math.Abs(fg.X - monitor.X) <= 1 && Math.Abs(fg.Y - monitor.Y) <= 1 && Math.Abs(fg.Right - monitor.Right) <= 1 && Math.Abs(fg.Bottom - monitor.Bottom) <= 1;
        }

        /// <summary>Minimum seconds between two taskbar flashes, so a signal that flickers on and off cannot nag.</summary>
        public const float FlashCooldown = 90f;

        /// <summary>
        /// Should a "worth a look" signal (UiRoot.AttentionWanted) blink the taskbar? Only when the player is not looking
        /// (window not focused), not while a fullscreen app is in front, not for the cheese cart (gone in 15 s, a blink
        /// would arrive too late) or a single new chest, and at most once per <see cref="FlashCooldown"/>; the ending always gets through.
        /// </summary>
        public static bool ShouldFlash(string what, bool enabled, bool focused, bool yielding, float sinceLastFlash)
        {
            if (!enabled || focused || yielding) return false;
            if (what == "ending") return true;
            // (chests no longer wait for the player since 2026-12-18, so nothing about them blinks)
            if (what != "migrate" && what != "wall") return false;
            return sinceLastFlash >= FlashCooldown;
        }

        /// <summary>
        /// Full-width strip height: what the drawing asks for, up to the whole work area (user, 2026-12-17: the menu
        /// window must be free to sit anywhere on the screen, not trapped in the bottom half — the window is see-through
        /// and click-through outside what is drawn, so the rest of the desktop stays the desktop), never below the minimum.
        /// </summary>
        public static int StripHeight(int wanted, int workAreaHeight, int min)
        {
            int max = Math.Max(min, workAreaHeight);
            return Math.Min(Math.Max(wanted, min), max);
        }

        // ---- full-width strip with user margins (redesign R3: strip length + position) ------------------------------

        // ---- "full canvas" (user 12-18: the menu must never be trapped by the window size): while the window is see-through
        // it always covers the whole work area, and the strip is a world rectangle inside it, described like the old strip
        // window by left/right margins + edge + height. Client coordinates, origin bottom-left (Unity screen space).

        /// <summary>The world (battlefield strip) inside a full-canvas window of <paramref name="clientW"/> x <paramref name="clientH"/>.</summary>
        public static WinRect WorldInClient(int clientW, int clientH, int left, int right, int height, DockEdge edge, int minWidth, int floatY = 0)
        {
            FitMargins(ref left, ref right, clientW, minWidth);
            int w = Math.Max(1, clientW - left - right);
            int h = Math.Max(1, Math.Min(height, clientH));
            int y = edge == DockEdge.Top ? clientH - h : edge == DockEdge.None ? Math.Max(0, Math.Min(clientH - h, floatY)) : 0;
            return new WinRect(left, y, w, h);
        }

        /// <summary>Within this many px of the work area's top or bottom a dragged world sticks to that edge.</summary>
        public const int StripSnap = 24;

        /// <summary>
        /// A dragged world's height (12-20: it follows the cursor up and down instead of jumping at the screen's middle).
        /// <paramref name="y0"/> = its bottom (from the client's bottom) when the drag began, <paramref name="dy"/> = cursor
        /// movement since then (screen px, down positive). Near the bottom/top it snaps to that edge; elsewhere it floats.
        /// </summary>
        public static DockEdge DragEdge(int y0, int dy, int clientH, int h, out int y)
        {
            int top = Math.Max(0, clientH - h);
            y = Math.Max(0, Math.Min(top, y0 - dy));
            if (y <= StripSnap) { y = 0; return DockEdge.Bottom; }
            if (y >= top - StripSnap) { y = top; return DockEdge.Top; }
            return DockEdge.None;
        }

        /// <summary>Margins that centre a world of <paramref name="width"/> in <paramref name="areaW"/> (bar/compact presets).</summary>
        public static void CenterMargins(int areaW, int width, out int left, out int right)
        {
            int spare = Math.Max(0, areaW - width);
            left = spare / 2;
            right = spare - left;
        }

        /// <summary>Slide the world sideways by <paramref name="dx"/> keeping its width (stops at the ends).</summary>
        public static void ShiftMargins(ref int left, ref int right, int dx)
        {
            dx = Math.Max(-left, Math.Min(right, dx));
            left += dx;
            right -= dx;
        }

        /// <summary>Which edge a world dragged to screen row <paramref name="cursorY"/> (top-left origin) belongs to.</summary>
        public static DockEdge EdgeForCursor(int cursorY, WinRect area)
        {
            return cursorY < area.Y + area.H / 2 ? DockEdge.Top : DockEdge.Bottom;
        }

        /// <summary>
        /// Opaque fallback: the window grows upward by <paramref name="extra"/> while the menu is open, bottom edge (and the
        /// battlefield pixels) fixed; never above the work area's top.
        /// </summary>
        public static WinRect GrowUp(WinRect win, int extra, WinRect area)
        {
            int top = Math.Max(area.Y, win.Y - Math.Max(0, extra));
            return new WinRect(win.X, top, win.W, win.Bottom - top);
        }

        /// <summary>Margins that still leave at least <paramref name="minWidth"/> of strip (shrinks both evenly if not).</summary>
        public static void FitMargins(ref int left, ref int right, int areaWidth, int minWidth)
        {
            left = Math.Max(0, left); right = Math.Max(0, right);
            int room = Math.Max(0, areaWidth - minWidth);
            if (left + right <= room) return;
            if (left + right == 0) return;
            double k = room / (double)(left + right);
            left = (int)(left * k); right = (int)(right * k);
        }

        /// <summary>The strip inside a dock area: margins from the left/right ends, flush to the edge, or (None) floating
        /// <paramref name="floatY"/> px above the area's bottom.</summary>
        public static WinRect StripRect(WinRect area, int left, int right, int height, DockEdge edge, int minWidth, int floatY = 0)
        {
            FitMargins(ref left, ref right, area.W, minWidth);
            int w = Math.Max(1, area.W - left - right);
            var r = new WinRect(area.X + left, 0, w, Math.Min(height, area.H));
            r.Y = edge == DockEdge.Top ? area.Y : area.Bottom - r.H;
            if (edge == DockEdge.None) r.Y = Math.Max(area.Y, r.Y - Math.Max(0, floatY));
            return r;
        }

        /// <summary>
        /// Opaque strip dropped after a drag: what to remember so that it stays there. <paramref name="keepFull"/> = it
        /// had no margins: it stays as wide as the monitor it was dropped on (a sideways slip used to turn into a margin
        /// and a shorter strip, and dropped between the edges it fell back to one). Otherwise it keeps its width, pulled
        /// inside the area. <paramref name="refit"/>: the window is not where/what the result says, place it again.
        /// </summary>
        public static void DropStrip(WinRect win, WinRect area, bool keepFull, out int left, out int right, out DockEdge edge, out int floatY, out bool refit)
        {
            var r = ClampInto(win, area);
            left = keepFull ? 0 : Math.Max(0, r.X - area.X);
            right = keepFull ? 0 : Math.Max(0, area.Right - r.Right);
            edge = EdgeOf(r, area);
            floatY = edge == DockEdge.None ? area.Bottom - r.Bottom : 0;
            refit = win.X != area.X + left || win.W != area.W - left - right || r.Y != win.Y;
        }

        /// <summary>New margin for the end being dragged to <paramref name="cursorX"/> (screen px), keeping the strip
        /// at least <paramref name="minWidth"/> wide.</summary>
        public static int MarginFromCursor(bool leftEnd, int cursorX, WinRect area, int otherMargin, int minWidth)
        {
            int max = Math.Max(0, area.W - otherMargin - minWidth);
            int m = leftEnd ? cursorX - area.X : area.Right - cursorX;
            return Math.Min(Math.Max(m, 0), max);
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
            return DockTo(new WinRect(area.X + (area.W - w) / 2, area.Bottom - h, w, h), area, DockEdge.Bottom);
        }
    }
}
