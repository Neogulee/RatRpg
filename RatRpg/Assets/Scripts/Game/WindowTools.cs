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
        /// <summary>
        /// Bar 1280x300 (default) / Compact 1000x280 / FullWidth = the monitor's work-area width x 300, docked on the
        /// taskbar edge (the target "desktop strip" form factor; replaced the old 1280x640 "Large", same saved value 2).
        /// </summary>
        public enum SizePreset { Bar = 0, Compact = 1, FullWidth = 2 }

        /// <summary>Smallest window the user may drag it down to; the layout is designed for 1280x300.</summary>
        public const int MinWidth = 640, MinHeight = 200;

        /// <summary>Apply the preset's size, or the size the user last dragged this preset to (resizable build).</summary>
        /// <summary>
        /// Height of the full-width strip in screen pixels. The drawing side (B) knows it: logical height x zoom, with
        /// room above the ground for popups when transparent. B sets these; until then 320 (transparent: ground +
        /// air for popups) and 180 (opaque fallback: ground only, no sky).
        /// </summary>
        public static Func<int> StripHeight = () => 320;
        public static Func<int> OpaqueStripHeight = () => 180;

        /// <summary>Full-canvas mode (see-through): height of the world strip inside the whole-work-area window, and the
        /// world width of the bar/compact presets. B sets these from its zoom (300 x zoom etc.).</summary>
        public static Func<int> WorldHeight = () => 300;
        public static Func<SizePreset, int> PresetWorldWidth = p => p == SizePreset.Compact ? 1000 : 1280;

        /// <summary>Opaque fallback: how much the window grows upward while the menu is open (B: popup height x zoom).</summary>
        public static Func<int> MenuHeight = () => 330;

        /// <summary>Apply the preset's size, or the size the user last dragged this preset to (resizable build).
        /// <paramref name="opaqueStrip"/>: transparency is off or failed, so the full-width strip uses the low height.</summary>
        public static void ApplySize(SizePreset preset, bool opaqueStrip, int stripMargins = 0, bool fullCanvas = false)
        {
#if !UNITY_EDITOR
            int sw = Screen.currentResolution.width, sh = Screen.currentResolution.height;
            if (fullCanvas)
            {
                // see-through: the window is the whole work area whatever the preset; the preset sizes the world inside
                Screen.SetResolution(DockAreaWidth(sw), DockAreaHeight(sh - 80), FullScreenMode.Windowed);
                return;
            }
            int w, h;
            switch (preset)
            {
                case SizePreset.Compact: w = 1000; h = 280; break;
                case SizePreset.FullWidth:
                    // width follows the monitor and height follows the drawing: never the user's drag
                    w = Math.Max(MinWidth, DockAreaWidth(sw) - Math.Max(0, stripMargins));
                    h = WindowPlacement.StripHeight(opaqueStrip ? OpaqueStripHeight() : StripHeight(), DockAreaHeight(sh - 80), MinHeight);
                    Screen.SetResolution(w, h, FullScreenMode.Windowed);
                    return;
                default: w = 1280; h = 300; break;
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
            if (preset == SizePreset.FullWidth) return;    // sized by the monitor and the drawing, not by the user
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

        [DllImport("shell32.dll")] private static extern IntPtr SHAppBarMessage(uint msg, ref APPBARDATA data);
        [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS margins);
        [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint colorKey, byte alpha, uint flags);
        [DllImport("user32.dll")] private static extern bool ScreenToClient(IntPtr hWnd, ref POINT p);
        [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("user32.dll")] private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint affinity);
        [DllImport("ntdll.dll")] private static extern int RtlGetVersion(ref OSVERSIONINFOW info);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OSVERSIONINFOW
        {
            public int dwOSVersionInfoSize, dwMajorVersion, dwMinorVersion, dwBuildNumber, dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szCSDVersion;
        }
        private const uint MONITOR_DEFAULTTONULL = 0, WDA_NONE = 0, WDA_EXCLUDEFROMCAPTURE = 0x11;
        [DllImport("user32.dll")] private static extern bool FlashWindowEx(ref FLASHWINFO info);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern int RegSetKeyValueW(IntPtr hKey, string subKey, string valueName, uint type, string data, uint bytes);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern int RegDeleteKeyValueW(IntPtr hKey, string subKey, string valueName);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern int RegGetValueW(IntPtr hKey, string subKey, string valueName, uint flags, IntPtr type, System.Text.StringBuilder data, ref uint bytes);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern uint GetModuleFileNameW(IntPtr module, System.Text.StringBuilder name, uint size);

        [StructLayout(LayoutKind.Sequential)]
        private struct FLASHWINFO { public uint cbSize; public IntPtr hwnd; public uint dwFlags; public uint uCount; public uint dwTimeout; }
        private const uint FLASHW_TRAY = 0x2;

        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS { public int Left, Right, Top, Bottom; }
        private const uint WS_EX_LAYERED = 0x00080000, WS_EX_TRANSPARENT = 0x00000020, LWA_ALPHA = 0x2;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint uCallbackMessage; public uint uEdge; public RECT rc; public IntPtr lParam; }
        private const uint ABM_GETAUTOHIDEBAREX = 0x0000000B, ABE_TOP = 1, ABE_BOTTOM = 3;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

        private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010;
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const int GWL_STYLE = -16, GWL_EXSTYLE = -20;
        private const uint WS_POPUP = 0x80000000, WS_CAPTION = 0x00C00000, WS_THICKFRAME = 0x00040000,
            WS_SYSMENU = 0x00080000, WS_MINIMIZEBOX = 0x00020000, WS_MAXIMIZEBOX = 0x00010000;
        private const int VK_LBUTTON = 0x01, VK_MENU = 0x12;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1), HWND_NOTOPMOST = new IntPtr(-2);
        private static IntPtr _hwnd;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowExW(IntPtr parent, IntPtr after, string className, string title);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentProcessId();

        /// <summary>
        /// This game's main window. GetActiveWindow() only works while the game has focus, which it often does not
        /// at startup (started with Windows, or the player clicked elsewhere during the splash) — then every window
        /// feature silently did nothing. So: our process's top-level "UnityWndClass" window, found without callbacks.
        /// </summary>
        private static IntPtr Handle
        {
            get
            {
                if (_hwnd != IntPtr.Zero && IsWindow(_hwnd)) return _hwnd;
                _hwnd = FindOwnWindow();
                return _hwnd;
            }
        }

        private static bool IsOurs(IntPtr h, uint pid)
        {
            uint owner;
            return h != IntPtr.Zero && GetWindowThreadProcessId(h, out owner) != 0 && owner == pid;
        }

        private static IntPtr FindOwnWindow()
        {
            try
            {
                uint pid = GetCurrentProcessId();
                var active = GetActiveWindow();
                if (IsOurs(active, pid)) return active;
                IntPtr h = IntPtr.Zero;
                for (int guard = 0; guard < 4096; guard++)
                {
                    h = FindWindowExW(IntPtr.Zero, h, "UnityWndClass", null);
                    if (h == IntPtr.Zero) break;
                    if (IsOurs(h, pid)) return h;
                }
            }
            catch (Exception e) { Debug.LogWarning("Window lookup failed: " + e.Message); }
            return IntPtr.Zero; // not created yet: try again next call
        }

        private static WinRect ToWin(RECT r) { return new WinRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top); }

        public static void SetAlwaysOnTop(bool on)
        {
            try { SetWindowPos(Handle, on ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE); }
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

        /// <summary>Work area (screen minus taskbar) and full rect of the monitor nearest to <paramref name="r"/>;
        /// Windows picks one even if r is off every screen.</summary>
        private static bool TryMonitor(WinRect r, out WinRect work, out WinRect full)
        {
            work = full = default(WinRect);
            var rr = new RECT { Left = r.X, Top = r.Y, Right = r.Right, Bottom = r.Bottom };
            IntPtr mon = MonitorFromRect(ref rr, MONITOR_DEFAULTTONEAREST);
            if (mon == IntPtr.Zero) return false;
            var info = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (!GetMonitorInfo(mon, ref info)) return false;
            work = ToWin(info.rcWork);
            full = ToWin(info.rcMonitor);
            return work.W > 0 && work.H > 0;
        }

        private static bool AutoHideBarOn(WinRect monitor, uint edge)
        {
            var d = new APPBARDATA
            {
                cbSize = Marshal.SizeOf(typeof(APPBARDATA)), uEdge = edge,
                rc = new RECT { Left = monitor.X, Top = monitor.Y, Right = monitor.Right, Bottom = monitor.Bottom },
            };
            return SHAppBarMessage(ABM_GETAUTOHIDEBAREX, ref d) != IntPtr.Zero;
        }

        /// <summary>Area a window may dock in: the work area (taskbar excluded wherever it is), minus a 2 px strip on
        /// an edge with an auto-hidden taskbar so it can still pop up.</summary>
        private static bool TryDockArea(WinRect r, out WinRect area)
        {
            WinRect full;
            if (!TryMonitor(r, out area, out full)) return false;
            if (!WindowPlacement.NeedsAutoHideQuery(area, full)) return true;
            var bars = AutoHideBars(full);
            if (bars != null) area = WindowPlacement.ReserveAutoHide(area, bars.Bottom, bars.Top);
            return true;
        }

        // ---- questions to the shell (PLAT-01): never on the main thread. SHAppBarMessage sends a message to Explorer's
        // taskbar and waits for the answer without a time limit: while Explorer hangs, so would the game ("not responding"
        // for a minute, then fine again, nothing in the log - playtest P0, suspected). One pool thread at a time asks; the
        // game reads the last answer.
        private sealed class HiddenBars { public WinRect Monitor; public bool Bottom, Top; public int Tick; }
        private static volatile HiddenBars _bars;
        private static int _barsBusy, _stateBusy;
        private static volatile int _shellState; // last SHQueryUserNotificationState answer (0 = none yet)

        private static void AskShell(string what, System.Threading.WaitCallback ask, Action done)
        {
            System.Threading.ThreadPool.QueueUserWorkItem(o =>
            {
                var t = System.Diagnostics.Stopwatch.StartNew();
                try { ask(o); }
                catch (Exception) { } // shell call unavailable: keep the last answer
                finally { done(); }
                if (t.ElapsedMilliseconds > 200) Debug.LogWarning("[hitch] " + GameRunner.Clock() + " shell call " + what + " took " + t.ElapsedMilliseconds + "ms (on a worker thread: the game went on)");
            });
        }

        /// <summary>Auto-hidden taskbars on this monitor: the last answer (null = not known yet), refreshed every 10 s. A
        /// late answer changes the dock area by 2 px, which KeepDocked notices like any other change.</summary>
        private static HiddenBars AutoHideBars(WinRect monitor)
        {
            var b = _bars;
            bool same = b != null && WindowPlacement.NeedsAutoHideQuery(b.Monitor, monitor); // equal rectangles
            if ((!same || unchecked(Environment.TickCount - b.Tick) > 10000) && System.Threading.Interlocked.CompareExchange(ref _barsBusy, 1, 0) == 0)
                AskShell("taskbar", _ => _bars = new HiddenBars
                {
                    Monitor = monitor, Bottom = AutoHideBarOn(monitor, ABE_BOTTOM), Top = AutoHideBarOn(monitor, ABE_TOP), Tick = Environment.TickCount,
                }, () => System.Threading.Interlocked.Exchange(ref _barsBusy, 0));
            return same ? b : null;
        }

        private static int ShellState()
        {
            if (System.Threading.Interlocked.CompareExchange(ref _stateBusy, 1, 0) == 0)
                AskShell("notification state", _ => { int st; _shellState = SHQueryUserNotificationState(out st) == 0 ? st : 0; },
                    () => System.Threading.Interlocked.Exchange(ref _stateBusy, 0));
            return _shellState;
        }

        [DllImport("user32.dll")] private static extern void DisableProcessWindowsGhosting();

        /// <summary>
        /// If the game ever hangs for 5 s, Windows covers its window with a grey copy that takes every click - ours spans
        /// the whole desktop. Without the copy the window stays as it was, see-through and click-through (PLAT-07).
        /// </summary>
        public static void NoGhostWindow()
        {
            try { DisableProcessWindowsGhosting(); } catch (Exception) { }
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
                if (!TryDockArea(win, out area)) return;
                MoveTo(WindowPlacement.DockBottom(Mathf.Max(w, win.W), Mathf.Max(h, win.H), area));
                _lastDockArea = area;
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
            WinRect area;
            PlayerPrefs.SetInt(k + "edge", TryDockArea(win, out area) ? (int)WindowPlacement.EdgeOf(win, area) : 0);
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
                if (!TryDockArea(saved, out area)) return false;
                var edge = (WindowPlacement.DockEdge)PlayerPrefs.GetInt(k + "edge", 0);
                // docked last time: stick to the same edge of today's work area (taskbar moved, resolution changed...)
                var target = edge != WindowPlacement.DockEdge.None ? WindowPlacement.DockTo(saved, area, edge) : WindowPlacement.ClampInto(saved, area);
                _lastDockArea = area;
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
        /// <summary>Width of the dock area (work area) of the monitor the window is on.</summary>
        private static int DockAreaWidth(int fallback)
        {
            try
            {
                WinRect win, area;
                if (TryGetWindowRect(out win) && TryDockArea(win, out area)) return area.W;
            }
            catch (Exception) { }
            return fallback;
        }

        private static int DockAreaHeight(int fallback)
        {
            try
            {
                WinRect win, area;
                if (TryGetWindowRect(out win) && TryDockArea(win, out area)) return area.H;
            }
            catch (Exception) { }
            return fallback;
        }

        private const int SW_MINIMIZE = 6;
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int cmd);

        /// <summary>Minimize to the taskbar (for the frameless window's own button).</summary>
        public static void Minimize()
        {
            try { ShowWindow(Handle, SW_MINIMIZE); }
            catch (Exception e) { Debug.LogWarning("Minimize failed: " + e.Message); }
        }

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
            WinRect win = default(WinRect);
            POINT p;
            if (!GetCursorPos(out p)) return;
            // full canvas: only the world inside moves, so the window's own rectangle does not matter
            _contentDrag = DragsContent != null && DragsContent();
            if (!_contentDrag && !TryGetWindowRect(out win)) return;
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
            if (_contentDrag)
            {
                // full canvas: the window stays put, the world slides inside it (GameRunner)
                if (ContentDrag != null) ContentDrag(p.X - _dragCursor0.X, p.Y - _dragCursor0.Y);
                return;
            }
            var target = new WinRect(_dragWin0.X + p.X - _dragCursor0.X, _dragWin0.Y + p.Y - _dragCursor0.Y, _dragWin0.W, _dragWin0.H);
            WinRect area;
            if (TryDockArea(target, out area))
            {
                WindowPlacement.DockEdge edge;
                target = WindowPlacement.Snap(target, area, WindowPlacement.SnapDistance, out edge);
                _lastDockArea = area;
            }
            MoveTo(target);
        }

        private static WinRect _lastDockArea;
        private static bool _contentDrag;

        /// <summary>
        /// Call every couple of seconds. If this preset is docked and the dock area changed under it (taskbar moved or
        /// auto-hide toggled, resolution or scaling changed, window sent to another monitor with Win+Shift+Arrow),
        /// stick it to the same edge again. Only reacts to area changes, so it never fights the user. True if moved.
        /// </summary>
        /// <param name="follow">The window's shape comes from the area itself (full canvas, full-width strip): report every
        /// area change so the caller re-applies; no remembered edge needed (those keep theirs under other keys).</param>
        public static bool KeepDocked(SizePreset preset, out bool areaChanged, bool follow = false)
        {
            areaChanged = false;
            try
            {
                if (_dragging) return false;
                var edge = (WindowPlacement.DockEdge)PlayerPrefs.GetInt(PosKey(preset) + "edge", 0);
                WinRect win, area;
                if (!TryGetWindowRect(out win) || !TryDockArea(win, out area)) return false;
                bool changed = area.X != _lastDockArea.X || area.Y != _lastDockArea.Y || area.W != _lastDockArea.W || area.H != _lastDockArea.H;
                _lastDockArea = area;
                if (follow) { areaChanged = changed; return false; }
                areaChanged = changed && edge != WindowPlacement.DockEdge.None;
                if (!areaChanged) return false;
                var target = WindowPlacement.DockTo(win, area, edge);
                if (target.X == win.X && target.Y == win.Y) return false;
                MoveTo(target);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("KeepDocked failed: " + e.Message); return false; }
        }

        /// <summary>Stop moving. Returns true if a drag was in progress (caller remembers the new position).</summary>
        public static bool EndDrag()
        {
            bool was = _dragging;
            _dragging = false;
            return was;
        }

        public static bool IsDragging { get { return _dragging; } }

        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
        private const int SM_SWAPBUTTON = 23, VK_RBUTTON = 0x02;

        /// <summary>The main mouse button is down. GetAsyncKeyState knows physical buttons only: with "switch primary and
        /// secondary buttons" on, the main one is the right one (else a drag ended on the frame after it began).</summary>
        public static bool LeftButtonHeld
        {
            get
            {
                try { return (GetAsyncKeyState(GetSystemMetrics(SM_SWAPBUTTON) != 0 ? VK_RBUTTON : VK_LBUTTON) & 0x8000) != 0; }
                catch (Exception) { return false; }
            }
        }

        /// <summary>The game is the foreground window (for the [drag] log).</summary>
        public static bool IsForeground { get { try { return GetForegroundWindow() == Handle; } catch (Exception) { return false; } } }

        /// <summary>Clicks currently go to the window behind.</summary>
        public static bool IsClickThrough { get { return _transparent && _clickThrough; } }

        /// <summary>
        /// Escape hatch that needs no UI: hold Alt and drag anywhere in the (focused) window. Call once per frame.
        /// Returns true on the frame a drag ends.
        /// </summary>
        public static bool TickAltDrag()
        {
            try
            {
                bool lmb = LeftButtonHeld;
                if (_dragging) { if (lmb) { Drag(); return false; } return EndDrag(); }
                if (!lmb || (GetAsyncKeyState(VK_MENU) & 0x8000) == 0 || GetForegroundWindow() != Handle) return false;
                // see-through: only over something drawn (the window spans the whole work area; Alt+drag in another
                // app's empty-looking spot must stay that app's)
                if (_transparent && _clickThrough) return false;
                int cx, cy;
                if (!TryCursorClient(out cx, out cy)) return false;
                BeginDrag();
            }
            catch (Exception e) { Debug.LogWarning("Alt-drag failed: " + e.Message); }
            return false;
        }
        // ---- transparent window (E3) ------------------------------------------------------------------------------
        private static bool _transparent, _clickThrough;
        private static int _hitErrors;

        /// <summary>How often click-through flipped (cursor crossing drawn/empty areas) — for the [perf] line.</summary>
        public static int ClickThroughToggles;

        /// <summary>The cursor in the game's client area, Unity screen pixels (bottom-left origin). False if outside.</summary>
        public static bool TryCursorClient(out int x, out int y)
        {
            x = y = -1;
            try
            {
                var h = Handle;
                POINT p;
                RECT c;
                if (h == IntPtr.Zero || !GetCursorPos(out p) || !ScreenToClient(h, ref p) || !GetClientRect(h, out c)) return false;
                if (p.X < 0 || p.Y < 0 || p.X >= c.Right || p.Y >= c.Bottom) return false;
                x = p.X; y = c.Bottom - 1 - p.Y;
                return true;
            }
            catch (Exception) { return false; }
        }

        /// <summary>See-through mode is on (clicks are being decided per point).</summary>
        public static bool IsTransparent { get { return _transparent; } }

        /// <summary>
        /// Let the desktop show through wherever the game draws alpha 0 (camera clear + B's transparent drawing).
        /// Needs the D3D11 bit-blt swapchain that BuildScript selects. False if it cannot work here (caller falls back
        /// to the opaque window).
        /// </summary>
        public static bool SetTransparentWindow(bool on)
        {
            try
            {
                var h = Handle;
                if (h == IntPtr.Zero) return false;
                if (on && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Direct3D11)
                {
                    Debug.LogWarning("Transparent window needs Direct3D11, running on " + SystemInfo.graphicsDeviceType);
                    return false;
                }
                var m = on ? new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 } : new MARGINS();
                int hr = DwmExtendFrameIntoClientArea(h, ref m);
                if (hr != 0) { Debug.LogWarning("DwmExtendFrameIntoClientArea failed 0x" + hr.ToString("X8")); if (on) return false; }
                uint ex = (uint)GetWindowLongPtr(h, GWL_EXSTYLE).ToInt64();
                // layered stays on for the whole transparent session (alpha 255 = fully visible); only TRANSPARENT toggles
                uint want = on ? ex | WS_EX_LAYERED : ex & ~(WS_EX_LAYERED | WS_EX_TRANSPARENT);
                if (want != ex) SetWindowLongPtr(h, GWL_EXSTYLE, new IntPtr(unchecked((int)want)));
                if (on) SetLayeredWindowAttributes(h, 0, 255, LWA_ALPHA);
                _transparent = on;
                _clickThrough = false;
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Transparent window failed: " + e.Message); return false; }
        }

        /// <summary>
        /// Once per frame in transparent mode: mouse over something the game reacts to (asked through
        /// <paramref name="isInteractive"/>, Unity screen pixels, bottom-left origin) → the window takes the click;
        /// over empty desktop → clicks go to the window behind. Never flips while a button is held (drags, clicks in flight).
        /// </summary>
        public static void TickClickThrough(Func<Vector2, bool> isInteractive)
        {
            if (!_transparent) return;
            try
            {
                var h = Handle;
                if (_dragging || LeftButtonHeld) return;
                POINT p;
                if (!GetCursorPos(out p) || !ScreenToClient(h, ref p)) return;
                RECT c;
                if (!GetClientRect(h, out c)) return;
                bool inside = p.X >= 0 && p.Y >= 0 && p.X < c.Right && p.Y < c.Bottom;
                if (!inside) return;
                bool through;
                try { through = !isInteractive(new Vector2(p.X, c.Bottom - 1 - p.Y)); }
                catch (Exception e)
                {
                    // an error in the game's own answer: let the click through (the window covers the whole desktop; taking
                    // every click from it would be the worse mistake) and ask again next frame
                    through = true;
                    if (_hitErrors++ % 1000 == 0) Debug.LogWarning("Click test failed, passing clicks through: " + e);
                }
                if (through == _clickThrough) return;
                uint ex = (uint)GetWindowLongPtr(h, GWL_EXSTYLE).ToInt64();
                ex = through ? ex | WS_EX_TRANSPARENT | WS_EX_LAYERED : ex & ~WS_EX_TRANSPARENT;
                SetWindowLongPtr(h, GWL_EXSTYLE, new IntPtr(unchecked((int)ex)));
                _clickThrough = through;
                ClickThroughToggles++;
            }
            catch (Exception e) { Debug.LogWarning("Click-through failed: " + e.Message); _transparent = false; }
        }
        // ---- stepping aside for other work (E4) ----------------------------------------------------------------------
        /// <summary>The foreground window last judged - class, rectangle, style, shell state - for the log: what made the
        /// strip step back.</summary>
        public static string LastFullscreenClass = "";

        /// <summary>
        /// Another app is fullscreen (game, video, slideshow) on the monitor this window is on: the shell's own "don't
        /// disturb" state plus a look at the foreground window (WindowPlacement.IsFullscreenApp).
        /// </summary>
        public static bool OtherAppFullscreen()
        {
            try
            {
                int state = ShellState();
                if (state != WindowPlacement.ShellBusy && state != WindowPlacement.ShellD3DFullscreen && state != WindowPlacement.ShellPresentation) return false;
                var fg = GetForegroundWindow();
                if (fg == IntPtr.Zero || fg == Handle || IsOurs(fg, GetCurrentProcessId())) return false;
                RECT fr, wr;
                WinRect work, full;
                // our own rectangle even while minimized or maximized: MonitorFromRect copes with any
                if (!GetWindowRect(fg, out fr) || !GetWindowRect(Handle, out wr) || !TryMonitor(ToWin(wr), out work, out full)) return false;
                string cls = ClassOf(fg);
                uint style = (uint)GetWindowLongPtr(fg, GWL_STYLE).ToInt64();
                if (!WindowPlacement.IsFullscreenApp(state, ToWin(fr), full, style, cls)) return false;
                LastFullscreenClass = cls + ", " + ToWin(fr) + ", style 0x" + style.ToString("X8") + ", shell state " + state;
                _fullscreenApp = fg;
                return true;
            }
            catch (Exception) { return false; }
        }

        private static IntPtr _fullscreenApp;

        /// <summary>Step back for the fullscreen app: right behind it. "Not topmost" alone puts a window above all ordinary
        /// ones, so the strip stayed over the video until the player clicked it.</summary>
        public static void StepBehindFullscreenApp()
        {
            SetAlwaysOnTop(false);
            try
            {
                if (_fullscreenApp != IntPtr.Zero && IsWindow(_fullscreenApp))
                    SetWindowPos(Handle, _fullscreenApp, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
            catch (Exception e) { Debug.LogWarning("Step back failed: " + e.Message); }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(IntPtr hWnd, System.Text.StringBuilder name, int max);

        private static readonly System.Text.StringBuilder _cls = new System.Text.StringBuilder(64);
        private static string ClassOf(IntPtr h) { _cls.Length = 0; GetClassNameW(h, _cls, _cls.Capacity); return _cls.ToString(); }

        public static bool IsMinimized()
        {
            try { var h = Handle; return h != IntPtr.Zero && IsIconic(h); }
            catch (Exception) { return false; }
        }
        /// <summary>
        /// Blink the taskbar button a few times; Windows then leaves it highlighted until the window is activated.
        /// No-op if this window is in front.
        /// </summary>
        public static void FlashTaskbar()
        {
            try
            {
                var h = Handle;
                if (h == IntPtr.Zero || GetForegroundWindow() == h) return;
                var info = new FLASHWINFO { cbSize = (uint)Marshal.SizeOf(typeof(FLASHWINFO)), hwnd = h, dwFlags = FLASHW_TRAY, uCount = 3, dwTimeout = 0 };
                FlashWindowEx(ref info);
            }
            catch (Exception e) { Debug.LogWarning("Flash failed: " + e.Message); }
        }
        // ---- start with Windows (E6): HKCU\...\Run, per user, no admin rights -----------------------------------------
        private static readonly IntPtr HKEY_CURRENT_USER = new IntPtr(unchecked((int)0x80000001));
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValue = "Burrow Brigade";
        private const uint REG_SZ = 1, RRF_RT_REG_SZ = 0x2;

        public static bool SupportsAutoStart { get { return true; } }

        /// <summary>Command line Windows runs at sign-in: this exe, quoted.</summary>
        private static string AutoStartCommand()
        {
            var sb = new System.Text.StringBuilder(1024);
            uint n = GetModuleFileNameW(IntPtr.Zero, sb, (uint)sb.Capacity);
            return n == 0 ? null : "\"" + sb.ToString() + "\"";
        }

        private static string ReadRunValue()
        {
            uint bytes = 2048;
            var sb = new System.Text.StringBuilder((int)bytes / 2);
            return RegGetValueW(HKEY_CURRENT_USER, RunKey, RunValue, RRF_RT_REG_SZ, IntPtr.Zero, sb, ref bytes) == 0 ? sb.ToString() : null;
        }

        /// <summary>On = start this game when the user signs in to Windows (default off).</summary>
        public static bool AutoStart
        {
            get { try { return ReadRunValue() != null; } catch (Exception) { return false; } }
            set
            {
                try
                {
                    int rc;
                    if (value)
                    {
                        string cmd = AutoStartCommand();
                        if (cmd == null) return;
                        rc = RegSetKeyValueW(HKEY_CURRENT_USER, RunKey, RunValue, REG_SZ, cmd, (uint)((cmd.Length + 1) * 2));
                    }
                    else rc = RegDeleteKeyValueW(HKEY_CURRENT_USER, RunKey, RunValue);
                    if (rc != 0 && !(rc == 2 && !value)) Debug.LogWarning("AutoStart registry write failed: " + rc); // 2 = already absent
                }
                catch (Exception e) { Debug.LogWarning("AutoStart failed: " + e.Message); }
            }
        }

        /// <summary>The game folder moved (unzipped a newer build elsewhere): point the Run entry at this exe.</summary>
        public static void RepairAutoStart()
        {
            try
            {
                string have = ReadRunValue(), want = AutoStartCommand();
                if (have != null && want != null && !string.Equals(have, want, StringComparison.OrdinalIgnoreCase)) AutoStart = true;
            }
            catch (Exception) { }
        }
        // ---- opaque fallback: grow upward while the menu is open --------------------------------------------------
        private static bool _grown;
        private static WinRect _beforeGrow;

        /// <summary>Grow the window upward by <paramref name="extra"/> px keeping its bottom edge (and the battlefield
        /// pixels) where they are. Unity follows the new client size (resizable player).</summary>
        public static bool GrowUp(int extra)
        {
            try
            {
                WinRect win, area;
                if (_grown || !TryGetWindowRect(out win) || !TryDockArea(win, out area)) return false;
                var r = WindowPlacement.GrowUp(win, extra, area);
                if (r.H == win.H) return false;
                _beforeGrow = win;
                _grown = true;
                SetWindowPos(Handle, IntPtr.Zero, r.X, r.Y, r.W, r.H, SWP_NOZORDER | SWP_NOACTIVATE);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("GrowUp failed: " + e.Message); return false; }
        }

        /// <summary>Back to the size before <see cref="GrowUp"/> (menu closed).</summary>
        public static bool UnGrow()
        {
            if (!_grown) return false;
            _grown = false;
            try
            {
                WinRect win;
                if (!TryGetWindowRect(out win)) return false;
                // keep the current bottom (the strip may have been docked again meanwhile)
                SetWindowPos(Handle, IntPtr.Zero, win.X, win.Bottom - _beforeGrow.H, _beforeGrow.W, _beforeGrow.H, SWP_NOZORDER | SWP_NOACTIVATE);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("UnGrow failed: " + e.Message); return false; }
        }

        public static bool IsGrown { get { return _grown; } }

        // ---- staying nearby (redesign R3) ------------------------------------------------------------------------

        /// <summary>Put the full-width strip at its margins on the given edge of the monitor it is on (size already set).</summary>
        public static void PlaceStrip(int left, int right, WindowPlacement.DockEdge edge, int floatY = 0)
        {
            try
            {
                WinRect win, area;
                if (!TryGetWindowRect(out win) || !TryDockArea(win, out area)) return;
                MoveTo(WindowPlacement.StripRect(area, left, right, win.H, edge, MinWidth, floatY));
                _lastDockArea = area;
            }
            catch (Exception e) { Debug.LogWarning("PlaceStrip failed: " + e.Message); }
        }

        /// <summary>The opaque strip as it sits now, in the terms it is remembered by (see WindowPlacement.DropStrip).</summary>
        public static bool TryStripDrop(bool keepFull, out int left, out int right, out WindowPlacement.DockEdge edge, out int floatY, out bool refit)
        {
            left = right = floatY = 0; edge = WindowPlacement.DockEdge.Bottom; refit = false;
            WinRect win, area;
            if (!TryGetWindowRect(out win) || !TryDockArea(win, out area)) return false;
            WindowPlacement.DropStrip(win, area, keepFull, out left, out right, out edge, out floatY, out refit);
            return true;
        }

        /// <summary>The margin a dragged strip end would get at the cursor now (for a live guide and on release).</summary>
        public static bool TryMarginAtCursor(bool leftEnd, int otherMargin, out int margin)
        {
            margin = 0;
            WinRect win, area;
            POINT p;
            if (!GetCursorPos(out p) || !TryGetWindowRect(out win) || !TryDockArea(win, out area)) return false;
            margin = WindowPlacement.MarginFromCursor(leftEnd, p.X, area, otherMargin, MinWidth);
            return true;
        }

        /// <summary>
        /// Move the window to the next monitor: the one to the right, else below, else wrap to the leftmost/topmost.
        /// Probing points next to the current monitor avoids EnumDisplayMonitors' callback. False with one monitor.
        /// </summary>
        public static bool MoveToNextMonitor()
        {
            try
            {
                WinRect win, work, full;
                if (!TryGetWindowRect(out win) || !TryMonitor(win, out work, out full)) return false;
                int cy = full.Y + full.H / 2, cx = full.X + full.W / 2;
                IntPtr next = MonitorFromPoint(new POINT { X = full.Right + 1, Y = cy }, MONITOR_DEFAULTTONULL);
                if (next == IntPtr.Zero) next = MonitorFromPoint(new POINT { X = cx, Y = full.Bottom + 1 }, MONITOR_DEFAULTTONULL);
                if (next == IntPtr.Zero)
                {
                    // wrap: walk left (then up) monitor by monitor to the first one
                    var at = full;
                    for (int guard = 0; guard < 16; guard++)
                    {
                        IntPtr m = MonitorFromPoint(new POINT { X = at.X - 1, Y = at.Y + at.H / 2 }, MONITOR_DEFAULTTONULL);
                        if (m == IntPtr.Zero) m = MonitorFromPoint(new POINT { X = at.X + at.W / 2, Y = at.Y - 1 }, MONITOR_DEFAULTTONULL);
                        if (m == IntPtr.Zero) break;
                        var info = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
                        if (!GetMonitorInfo(m, ref info)) break;
                        at = ToWin(info.rcMonitor);
                        next = m;
                    }
                }
                if (next == IntPtr.Zero) return false;
                var ni = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
                if (!GetMonitorInfo(next, ref ni)) return false;
                var target = ToWin(ni.rcWork);
                if (target.X == work.X && target.Y == work.Y) return false;
                MoveTo(WindowPlacement.DockTo(new WinRect(target.X, target.Bottom - win.H, win.W, win.H), target, WindowPlacement.DockEdge.Bottom));
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Next monitor failed: " + e.Message); return false; }
        }

        private static int _osBuild = -1;
        private static int OsBuild
        {
            get
            {
                if (_osBuild < 0)
                {
                    try
                    {
                        var v = new OSVERSIONINFOW { dwOSVersionInfoSize = Marshal.SizeOf(typeof(OSVERSIONINFOW)) };
                        _osBuild = RtlGetVersion(ref v) == 0 && v.dwMajorVersion >= 10 ? v.dwBuildNumber : 0;
                    }
                    catch (Exception) { _osBuild = 0; }
                }
                return _osBuild;
            }
        }

        /// <summary>Windows 10 2004 (build 19041) or later; older builds would paint a black box instead of hiding.</summary>
        public static bool SupportsCaptureHide { get { return OsBuild >= 19041; } }

        /// <summary>Hide from screenshots, recordings and screen sharing (still visible on your own screen).</summary>
        public static bool SetHideFromCapture(bool on)
        {
            if (on && !SupportsCaptureHide) return false;
            try { return SetWindowDisplayAffinity(Handle, on ? WDA_EXCLUDEFROMCAPTURE : WDA_NONE); }
            catch (Exception e) { Debug.LogWarning("Capture hide failed: " + e.Message); return false; }
        }
        private const uint WS_EX_TOPMOST = 0x00000008;

        /// <summary>After <see cref="EnsureTopmost"/>: null = the strip was on top (or minimized); else it had lost that, and
        /// this window class was in front ("" = none or our own). For the log (playtest P5).</summary>
        public static string TopmostLostTo;

        /// <summary>
        /// Always-on-top guard (called about once a second): if our window lost TOPMOST, put it back — but only while
        /// a normal app is in front. When the foreground is itself topmost (Start menu, tray flyouts, another pinned
        /// tool) we leave the order alone so those stay above us. True if it re-applied.
        /// </summary>
        public static bool EnsureTopmost()
        {
            try
            {
                var h = Handle;
                TopmostLostTo = null;
                if (h == IntPtr.Zero || IsIconic(h)) return false;
                if (((uint)GetWindowLongPtr(h, GWL_EXSTYLE).ToInt64() & WS_EX_TOPMOST) != 0) return false;
                var fg = GetForegroundWindow();
                bool other = fg != IntPtr.Zero && fg != h;
                TopmostLostTo = other ? ClassOf(fg) : "";
                if (other && ((uint)GetWindowLongPtr(fg, GWL_EXSTYLE).ToInt64() & WS_EX_TOPMOST) != 0) return false;
                SetAlwaysOnTop(true);
                return true;
            }
            catch (Exception) { return false; }
        }
#else
        public static string TopmostLostTo;
        public static bool EnsureTopmost() { return false; }
        public static void NoGhostWindow() { }
        public static bool GrowUp(int extra) { return false; }
        public static bool UnGrow() { return false; }
        public static bool IsGrown { get { return false; } }
        public static void PlaceStrip(int left, int right, WindowPlacement.DockEdge edge, int floatY = 0) { }
        public static bool TryStripDrop(bool keepFull, out int left, out int right, out WindowPlacement.DockEdge edge, out int floatY, out bool refit)
        { left = right = floatY = 0; edge = WindowPlacement.DockEdge.Bottom; refit = false; return false; }
        public static bool TryMarginAtCursor(bool leftEnd, int otherMargin, out int margin) { margin = 0; return false; }
        public static bool MoveToNextMonitor() { return false; }
        public static bool SupportsCaptureHide { get { return false; } }
        public static bool SetHideFromCapture(bool on) { return !on; }
        public static bool SupportsAutoStart { get { return false; } }
        public static bool AutoStart { get { return false; } set { } }
        public static void RepairAutoStart() { }
        public static void FlashTaskbar() { }
        public static string LastFullscreenClass = "";
        public static bool OtherAppFullscreen() { return false; }
        public static void StepBehindFullscreenApp() { }
        public static bool LeftButtonHeld { get { return false; } }
        public static bool SimulatedMinimized; // tests: the restore path
        public static bool IsMinimized() { return SimulatedMinimized; }
        /// <summary>Not a Windows player (editor, fake preview runtime): nothing to do at window level, so it "works" —
        /// the drawing decides what shows (shipping is Windows-only). Tests set this false to exercise the fallback.</summary>
        public static bool SimulatedTransparencySupport = true;
        public static bool SetTransparentWindow(bool on) { return !on || SimulatedTransparencySupport; }
        public static void TickClickThrough(Func<Vector2, bool> isInteractive) { }
        public static int ClickThroughToggles;
        public static bool TryCursorClient(out int x, out int y) { x = y = -1; return false; }
        public static bool IsTransparent { get { return false; } }
        public static void SetBorderless(bool on) { }
        // no window to move here, but the full-canvas world does move: tests set the cursor and send pointer events
        public static int SimulatedCursorX, SimulatedCursorY; // screen px, y down
        private static bool _dragging;
        private static int _dragX0, _dragY0;
        public static void BeginDrag() { _dragging = true; _dragX0 = SimulatedCursorX; _dragY0 = SimulatedCursorY; }
        public static void Drag()
        {
            if (_dragging && DragsContent != null && DragsContent() && ContentDrag != null) ContentDrag(SimulatedCursorX - _dragX0, SimulatedCursorY - _dragY0);
        }
        public static bool EndDrag() { bool was = _dragging; _dragging = false; return was; }
        public static bool IsDragging { get { return _dragging; } }
        public static bool TickAltDrag() { return false; }
        public static bool KeepDocked(SizePreset preset, out bool areaChanged, bool follow = false) { areaChanged = false; return false; }
        private static int DockAreaWidth(int fallback) { return fallback; }
        private static int DockAreaHeight(int fallback) { return fallback; }
        public static void Minimize() { }
        public static void SetAlwaysOnTop(bool on) { }
        public static void DockBottom(int w, int h) { }
        public static bool TryGetWindowRect(out WinRect rect) { rect = default(WinRect); return false; }
        public static void RememberPosition(SizePreset preset) { }
        public static bool RestorePosition(SizePreset preset) { return false; }
#endif

        /// <summary>Set by GameRunner: true while drags should slide the world inside a full-canvas window instead of
        /// moving the window; <see cref="ContentDrag"/> gets (dx, dy) since drag start in screen px (dy down positive).</summary>
        public static Func<bool> DragsContent;
        public static Action<int, int> ContentDrag;

        /// <summary>Quit (for the frameless window's own close button); saving happens in GameRunner.OnApplicationQuit.</summary>
        public static void Close()
        {
#if UNITY_EDITOR
            Debug.Log("WindowTools.Close (ignored in the editor)");
#else
            Application.Quit();
#endif
        }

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
