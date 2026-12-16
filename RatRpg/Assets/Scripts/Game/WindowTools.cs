using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace RatRpg.Unity
{
    /// <summary>
    /// Desktop window helpers. Window size works everywhere; "always on top", docking to the bottom of the screen and
    /// remembering the window position (per size preset, in PlayerPrefs) use Win32 and are no-ops elsewhere and in the editor.
    /// </summary>
    public static class WindowTools
    {
        public enum SizePreset { Bar = 0, Compact = 1, Large = 2 }

        /// <summary>Smallest window the user may drag it down to; the layout is designed for 1280x300.</summary>
        public const int MinWidth = 640, MinHeight = 200;

        /// <summary>Apply the preset's size, or the size the user last dragged this preset to (resizable build).</summary>
        public static void ApplySize(SizePreset preset)
        {
#if !UNITY_EDITOR
            int sw = Screen.currentResolution.width, sh = Screen.currentResolution.height;
            int w, h;
            switch (preset)
            {
                case SizePreset.Compact: w = 1000; h = 280; break;
                case SizePreset.Large: w = 1280; h = 640; break;
                default: w = Mathf.Min(sw, 1600); h = 300; break;
            }
            string k = SizeKey(preset);
            if (PlayerPrefs.GetInt(k + "ok", 0) == 1)
            {
                w = PlayerPrefs.GetInt(k + "w", w);
                h = PlayerPrefs.GetInt(k + "h", h);
            }
            // a smaller monitor than last time: shrink to fit (the title bar and taskbar need ~80 px)
            WindowPlacement.ClampSize(ref w, ref h, sw, sh - 80, MinWidth, MinHeight);
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
#endif
        }

        /// <summary>Remember the current client size for this preset if the user changed it from the preset default.</summary>
        public static void RememberSize(SizePreset preset)
        {
#if !UNITY_EDITOR
            int w = Screen.width, h = Screen.height;
            if (w < MinWidth / 2 || h < MinHeight / 2) return; // minimized or mid-change
            var res = Screen.currentResolution;
            if (w >= res.width && h >= res.height) return; // Alt+Enter fullscreen: not a window size
            string k = SizeKey(preset);
            PlayerPrefs.SetInt(k + "w", w);
            PlayerPrefs.SetInt(k + "h", h);
            PlayerPrefs.SetInt(k + "ok", 1);
#endif
        }

        private static string SizeKey(SizePreset preset) { return "window_size_" + (int)preset + "_"; }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromRect(ref RECT rect, uint flags);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int index, IntPtr value);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);
        [DllImport("user32.dll")] private static extern bool AdjustWindowRectEx(ref RECT rect, uint style, bool menu, uint exStyle);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

        private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010, SWP_SHOWWINDOW = 0x0040;
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const int GWL_STYLE = -16, GWL_EXSTYLE = -20;
        private const uint WS_POPUP = 0x80000000, WS_CAPTION = 0x00C00000, WS_THICKFRAME = 0x00040000,
            WS_SYSMENU = 0x00080000, WS_MINIMIZEBOX = 0x00020000, WS_MAXIMIZEBOX = 0x00010000;
        private const int VK_LBUTTON = 0x01, VK_MENU = 0x12;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1), HWND_NOTOPMOST = new IntPtr(-2);
        private static IntPtr _hwnd;

        private static IntPtr Handle
        {
            get
            {
                if (_hwnd == IntPtr.Zero) _hwnd = GetActiveWindow();
                return _hwnd;
            }
        }

        private static WinRect ToWin(RECT r) { return new WinRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top); }

        public static void SetAlwaysOnTop(bool on)
        {
            try { SetWindowPos(Handle, on ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW); }
            catch (Exception e) { Debug.LogWarning("AlwaysOnTop failed: " + e.Message); }
        }

        /// <summary>Current outer window rectangle; false when unknown, minimized or maximized.</summary>
        public static bool TryGetWindowRect(out WinRect rect)
        {
            rect = default(WinRect);
            try
            {
                var h = Handle;
                if (h == IntPtr.Zero || IsIconic(h) || IsZoomed(h)) return false;
                RECT r;
                if (!GetWindowRect(h, out r)) return false;
                rect = ToWin(r);
                return WindowPlacement.IsPlausible(rect);
            }
            catch (Exception e) { Debug.LogWarning("GetWindowRect failed: " + e.Message); return false; }
        }

        /// <summary>Work area (screen minus taskbar) of the monitor nearest to <paramref name="r"/>; Windows picks it even if r is off every screen.</summary>
        private static bool TryWorkArea(WinRect r, out WinRect area)
        {
            area = default(WinRect);
            var rr = new RECT { Left = r.X, Top = r.Y, Right = r.Right, Bottom = r.Bottom };
            IntPtr mon = MonitorFromRect(ref rr, MONITOR_DEFAULTTONEAREST);
            if (mon == IntPtr.Zero) return false;
            var info = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (!GetMonitorInfo(mon, ref info)) return false;
            area = ToWin(info.rcWork);
            return area.W > 0 && area.H > 0;
        }

        private static void MoveTo(WinRect r)
        {
            SetWindowPos(Handle, IntPtr.Zero, r.X, r.Y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
        }

        /// <summary>Put the window at the bottom centre of the monitor it is on.</summary>
        public static void DockBottom(int w, int h)
        {
            try
            {
                WinRect win;
                if (!TryGetWindowRect(out win)) return;
                WinRect area;
                if (!TryWorkArea(win, out area)) return;
                MoveTo(WindowPlacement.DockBottom(Mathf.Max(w, win.W), Mathf.Max(h, win.H), area));
            }
            catch (Exception e) { Debug.LogWarning("Dock failed: " + e.Message); }
        }

        /// <summary>Remember where the window is for this size preset (call before quitting / changing preset).</summary>
        public static void RememberPosition(SizePreset preset)
        {
            WinRect win;
            if (!TryGetWindowRect(out win)) return;
            string k = PosKey(preset);
            PlayerPrefs.SetInt(k + "x", win.X);
            PlayerPrefs.SetInt(k + "y", win.Y);
            PlayerPrefs.SetInt(k + "ok", 1);
        }

        /// <summary>
        /// Move the window back to its remembered spot for this preset, pulled onto the nearest monitor if that spot is
        /// no longer visible (monitor unplugged, resolution or scaling changed). False if nothing was remembered.
        /// </summary>
        public static bool RestorePosition(SizePreset preset)
        {
            string k = PosKey(preset);
            if (PlayerPrefs.GetInt(k + "ok", 0) != 1) return false;
            try
            {
                WinRect win;
                if (!TryGetWindowRect(out win)) return false;
                var saved = new WinRect(PlayerPrefs.GetInt(k + "x", win.X), PlayerPrefs.GetInt(k + "y", win.Y), win.W, win.H);
                WinRect area;
                if (!TryWorkArea(saved, out area)) return false;
                var target = WindowPlacement.ClampInto(saved, area);
                if (target.X != saved.X || target.Y != saved.Y)
                    Debug.Log("Window position " + saved + " was off-screen; moved into " + area);
                MoveTo(target);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Restore position failed: " + e.Message); return false; }
        }
        /// <summary>
        /// Remove (or restore) the title bar and frame. The client area keeps its size and screen position, so the
        /// game does not jump or resize. The taskbar button stays (the window is still a normal top-level window).
        /// WS_SYSMENU|WS_MINIMIZEBOX are kept so clicking the taskbar button still minimizes/restores it.
        /// </summary>
        public static void SetBorderless(bool on)
        {
            try
            {
                var h = Handle;
                if (h == IntPtr.Zero || IsIconic(h) || IsZoomed(h)) return;
                uint style = (uint)GetWindowLongPtr(h, GWL_STYLE).ToInt64();
                uint ex = (uint)GetWindowLongPtr(h, GWL_EXSTYLE).ToInt64();
                uint want = on
                    ? (style & ~(WS_CAPTION | WS_THICKFRAME | WS_MAXIMIZEBOX)) | WS_POPUP | WS_SYSMENU | WS_MINIMIZEBOX
                    : (style & ~WS_POPUP) | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX | WS_THICKFRAME;
                if (want == style) return;

                RECT client;
                if (!GetClientRect(h, out client)) return;
                var origin = new POINT();
                if (!ClientToScreen(h, ref origin)) return;
                // outer rect that gives the same client rect under the new style
                var outer = new RECT { Left = origin.X, Top = origin.Y, Right = origin.X + client.Right, Bottom = origin.Y + client.Bottom };
                if (!AdjustWindowRectEx(ref outer, want, false, ex)) return;

                SetWindowLongPtr(h, GWL_STYLE, new IntPtr(unchecked((int)want)));
                SetWindowPos(h, IntPtr.Zero, outer.Left, outer.Top, outer.Right - outer.Left, outer.Bottom - outer.Top,
                    SWP_FRAMECHANGED | SWP_NOZORDER | SWP_NOACTIVATE);
            }
            catch (Exception e) { Debug.LogWarning("Borderless failed: " + e.Message); }
        }

        // ---- moving a borderless window: by a drag the UI forwards (BeginDrag/Drag/EndDrag), or Alt+drag anywhere
        private static bool _dragging;
        private static POINT _dragCursor0;
        private static WinRect _dragWin0;

        /// <summary>Start moving the window with the mouse (call on pointer-down on an empty part of the game).</summary>
        public static void BeginDrag()
        {
            WinRect win;
            POINT p;
            if (!TryGetWindowRect(out win) || !GetCursorPos(out p)) return;
            _dragging = true;
            _dragCursor0 = p;
            _dragWin0 = win;
        }

        /// <summary>Follow the cursor (call every drag event / frame while held). Uses the screen cursor, not UI deltas,
        /// so it stays exact while the window moves under the pointer.</summary>
        public static void Drag()
        {
            POINT p;
            if (!_dragging || !GetCursorPos(out p)) return;
            MoveTo(new WinRect(_dragWin0.X + p.X - _dragCursor0.X, _dragWin0.Y + p.Y - _dragCursor0.Y, _dragWin0.W, _dragWin0.H));
        }

        /// <summary>Stop moving. Returns true if a drag was in progress (caller remembers the new position).</summary>
        public static bool EndDrag()
        {
            bool was = _dragging;
            _dragging = false;
            return was;
        }

        public static bool IsDragging { get { return _dragging; } }

        /// <summary>
        /// Escape hatch that needs no UI: hold Alt and drag anywhere in the (focused) window. Call once per frame.
        /// Returns true on the frame a drag ends.
        /// </summary>
        public static bool TickAltDrag()
        {
            try
            {
                bool lmb = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
                if (_dragging) { if (lmb) { Drag(); return false; } return EndDrag(); }
                if (!lmb || (GetAsyncKeyState(VK_MENU) & 0x8000) == 0 || GetForegroundWindow() != Handle) return false;
                WinRect win;
                POINT p;
                if (!TryGetWindowRect(out win) || !GetCursorPos(out p)) return false;
                if (p.X < win.X || p.Y < win.Y || p.X >= win.Right || p.Y >= win.Bottom) return false;
                BeginDrag();
            }
            catch (Exception e) { Debug.LogWarning("Alt-drag failed: " + e.Message); }
            return false;
        }
#else
        public static void SetBorderless(bool on) { }
        public static void BeginDrag() { }
        public static void Drag() { }
        public static bool EndDrag() { return false; }
        public static bool IsDragging { get { return false; } }
        public static bool TickAltDrag() { return false; }
        public static void SetAlwaysOnTop(bool on) { }
        public static void DockBottom(int w, int h) { }
        public static bool TryGetWindowRect(out WinRect rect) { rect = default(WinRect); return false; }
        public static void RememberPosition(SizePreset preset) { }
        public static bool RestorePosition(SizePreset preset) { return false; }
#endif

        private static string PosKey(SizePreset preset) { return "window_pos_" + (int)preset + "_"; }

        public static bool SupportsAlwaysOnTop
        {
            get
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }
    }
}
