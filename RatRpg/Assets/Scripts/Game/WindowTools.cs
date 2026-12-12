using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace RatRpg.Unity
{
    /// <summary>
    /// Desktop window helpers. Window size works everywhere; "always on top" and docking to the
    /// bottom of the screen use Win32 and are no-ops on other platforms and in the editor.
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
        [DllImport("user32.dll")] private static extern bool SystemParametersInfo(uint action, uint param, ref RECT rect, uint winIni);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOACTIVATE = 0x0010, SWP_SHOWWINDOW = 0x0040;
        private const uint SPI_GETWORKAREA = 0x0030;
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

        public static void SetAlwaysOnTop(bool on)
        {
            try { SetWindowPos(Handle, on ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW); }
            catch (Exception e) { Debug.LogWarning("AlwaysOnTop failed: " + e.Message); }
        }

        public static void DockBottom(int w, int h)
        {
            try
            {
                var area = new RECT();
                if (!SystemParametersInfo(SPI_GETWORKAREA, 0, ref area, 0)) return;
                RECT win;
                GetWindowRect(Handle, out win);
                int ww = Mathf.Max(w, win.Right - win.Left), wh = Mathf.Max(h, win.Bottom - win.Top);
                int x = area.Left + ((area.Right - area.Left) - ww) / 2;
                int y = area.Bottom - wh;
                SetWindowPos(Handle, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
            }
            catch (Exception e) { Debug.LogWarning("Dock failed: " + e.Message); }
        }
#else
        public static void SetAlwaysOnTop(bool on) { }
        public static void DockBottom(int w, int h) { }
#endif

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
