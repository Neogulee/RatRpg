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

        public static void ApplySize(SizePreset preset)
        {
#if !UNITY_EDITOR
            int sw = Screen.currentResolution.width;
            int w, h;
            switch (preset)
            {
                case SizePreset.Compact: w = 1000; h = 280; break;
                case SizePreset.Large: w = 1280; h = 640; break;
                default: w = Mathf.Min(sw, 1600); h = 300; break;
            }
            w = Mathf.Min(w, sw);
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromRect(ref RECT rect, uint flags);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

        private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010, SWP_SHOWWINDOW = 0x0040;
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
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
#else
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
