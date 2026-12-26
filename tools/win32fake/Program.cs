using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using RatRpg.Unity;
using UnityEngine;

/// <summary>
/// The Windows branch of the window code (WindowTools, GameRunner's policies) against a fake user32 (win32.c): size and place,
/// minimize, always on top, stepping back for fullscreen apps, dragging, a hung Explorer. It shows what the game asks of
/// Windows and when - not what a real Windows makes of it (notes/real-unity-checklist.md stays).
/// Run: tools/win32fake/run.sh
/// </summary>
public static unsafe class Win32Fake
{
    [StructLayout(LayoutKind.Sequential)]
    private struct R { public int L, T, Ri, B; public override string ToString() { return L + "," + T + " " + (Ri - L) + "x" + (B - T); } }

    [StructLayout(LayoutKind.Sequential)]
    private struct State // struct State in win32.c
    {
        public R Game, Other, Monitor, Work;
        public int GameStyle, GameEx, OtherStyle, OtherEx, GameZ, OtherZ, Foreground, Iconic, CursorX, CursorY, KeyLeft, KeyAlt;
        public int ShellState, AutoHide, ShellHangMs, Moves, AppBar, ShellAsked, Styles, MainThreadShellCalls;
        public fixed char OtherClass[64];
    }

    private static State* W;
    private static GameRunner Runner;
    private const int GAME = 100, OTHER = 200, Topmost = 8, ClickThrough = 0x20;
    private static int _failed;

    private static R Rect(int x, int y, int w, int h) { return new R { L = x, T = y, Ri = x + w, B = y + h }; }
    private static bool Same(R a, R b) { return a.L == b.L && a.T == b.T && a.Ri == b.Ri && a.B == b.B; }

    private static void Check(string what, bool ok, string saw)
    {
        Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what + (ok ? "" : ": " + saw));
        if (!ok) _failed++;
    }

    /// <summary>Game time at 20 fps; a moment of real time per frame lets the shell questions on worker threads finish.</summary>
    private static double Run(float seconds, Action eachFrame = null)
    {
        double worst = 0;
        for (int i = 0; i < (int)(seconds * 20); i++)
        {
            if (eachFrame != null) eachFrame();
            if (W->Iconic == 0) { Screen.width = W->Game.Ri - W->Game.L; Screen.height = W->Game.B - W->Game.T; }
            var t = Stopwatch.StartNew();
            FakeRuntime.Frame(0.05f);
            worst = Math.Max(worst, t.Elapsed.TotalMilliseconds);
            Thread.Sleep(1);
        }
        return worst;
    }

    private static void Front(string cls, R at, uint style, int ex, int shell)
    {
        W->Other = at; W->OtherStyle = unchecked((int)style); W->OtherEx = ex; W->ShellState = shell;
        for (int i = 0; i <= cls.Length; i++) W->OtherClass[i] = i < cls.Length ? cls[i] : '\0';
        W->Foreground = OTHER;
        W->OtherZ = W->GameZ + 1;
    }

    private static bool OnTop { get { return (W->GameEx & Topmost) != 0; } }
    /// <summary>What the eye sees: the topmost band is above the rest, inside a band the later one is in front.</summary>
    private static bool GameCovers { get { bool ot = (W->OtherEx & Topmost) != 0; return OnTop != ot ? OnTop : W->GameZ > W->OtherZ; } }

    public static int Main(string[] args)
    {
        IntPtr lib = NativeLibrary.Load(args[0]);
        NativeLibrary.SetDllImportResolver(typeof(GameRunner).Assembly, (name, asm, path) => name == "libc" ? IntPtr.Zero : lib);
        W = (State*)((delegate* unmanaged<IntPtr>)NativeLibrary.GetExport(lib, "fake_state"))();
        W->Monitor = Rect(0, 0, 1920, 1080);
        W->Work = Rect(0, 0, 1920, 1032);
        W->Game = Rect(300, 200, 1280, 300);
        W->ShellState = 5;
        W->GameStyle = 0x14CF0000; // an ordinary framed window
        W->Foreground = GAME;
        Screen.Resized = (w, h) => { if (W->Iconic == 0) { W->Game.Ri = W->Game.L + w; W->Game.B = W->Game.T + h; } };
        System.IO.Directory.CreateDirectory(FakeRuntime.DataPath);
        AppDomain.CurrentDomain.ProcessExit += (_, __) => { try { System.IO.Directory.Delete(FakeRuntime.DataPath, true); } catch (Exception) { } };

        Console.WriteLine("start");
        typeof(Bootstrap).GetMethod("Init", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        Runner = UnityEngine.Object.FindAnyObjectByType<GameRunner>();
        Run(2f);
        Check("the window is the work area", Same(W->Game, W->Work), W->Game.ToString());
        Check("frameless and on top", (W->GameStyle & 0x00C00000) == 0 && OnTop, W->GameStyle.ToString("X8") + " ex " + W->GameEx.ToString("X"));

        FullscreenApp();
        LostTopmost();
        Clicks();
        SoftEdges();
        Minimized();
        Dock();
        SeeThroughSwitch();
        DragWithExplorerHung();

        foreach (var e in FakeRuntime.Exceptions) Check("no exceptions", false, e);
        Console.WriteLine(_failed == 0 ? "win32fake: all passed" : "win32fake: " + _failed + " FAILED");
        return _failed == 0 ? 0 : 1;
    }

    private static readonly R Desktop = Rect(100, 100, 800, 600);
    private const uint Framed = 0x14CF0000, Popup = 0x94000000;

    /// <summary>P5: a fullscreen game or video comes and goes, and changes the resolution on the way.</summary>
    private static void FullscreenApp()
    {
        Console.WriteLine("fullscreen app");
        Front("Notepad", Desktop, Framed, 0, 5);
        Run(5f);
        Check("an ordinary app in front: the strip stays over it", GameCovers, "covered");
        Front("SomeGame", W->Monitor, Popup, 0, 3);
        Run(6f);
        Check("a fullscreen app: the strip is behind it", Runner.Yielding && !GameCovers, "yielding " + Runner.Yielding + ", covers " + GameCovers);
        W->Monitor = Rect(0, 0, 1600, 900); W->Work = Rect(0, 0, 1600, 852); W->Other = W->Monitor;
        Run(6f);
        Check("it changes the resolution: still behind it", !GameCovers, "the strip came over the game");
        W->Monitor = Rect(0, 0, 1920, 1080); W->Work = Rect(0, 0, 1920, 1032);
        Front("Notepad", Desktop, Framed, 0, 5);
        Run(3f);
        Check("it ends: over the ordinary app within 3 s", !Runner.Yielding && GameCovers, "yielding " + Runner.Yielding + ", covers " + GameCovers);
        Run(25f);
        Check("and the size of the screen again", Same(W->Game, W->Work), W->Game.ToString());
    }

    private static void LostTopmost()
    {
        Console.WriteLine("always on top is lost");
        Front("Notepad", Desktop, Framed, 0, 5);
        W->GameEx &= ~Topmost;
        Run(1.5f);
        Check("taken back within 1.5 s", OnTop, "not");
        Front("PinnedPlayer", Desktop, Framed, Topmost, 5);
        W->GameEx &= ~Topmost;
        Run(3f);
        Check("left alone while a pinned window is in front", !OnTop, "fought it");
        Front("Notepad", Desktop, Framed, 0, 5);
        Run(1.5f);
        Check("taken back after it", OnTop, "not");
        W->Foreground = GAME;
        Run(35f); // let the guards' windows run out
    }

    private static void Clicks()
    {
        Console.WriteLine("clicks");
        // no back buffer here: decide by the silhouette, as when reading pixels fails
        typeof(PixelHit).GetField("_failed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(PixelHit.Current, true);
        W->CursorX = 960; W->CursorY = 300;
        Run(0.2f);
        Check("over the empty desktop: they pass through", (W->GameEx & ClickThrough) != 0, "the game takes them");
        W->CursorY = W->Work.B - 5;
        Run(0.2f);
        Check("over the ground: the game takes them", (W->GameEx & ClickThrough) == 0, "they pass through");
    }

    /// <summary>The see-through material reaches hidden UI too, and the once-a-second pass leaves next to no garbage (PLAT-09).</summary>
    private static void SoftEdges()
    {
        Console.WriteLine("see-through material");
        int all = 0, plain = 0;
        foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None)) { all++; if (g.material == g.defaultMaterial) plain++; }
        Check("on every graphic, hidden ones included", all > 100 && plain == 0, plain + " of " + all + " without");
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10; i++) TransparentUi.Apply(true);
        Console.WriteLine("        " + all + " graphics, " + (GC.GetAllocatedBytesForCurrentThread() - before) / 10 + " bytes a pass (most of it this fake's own bookkeeping)");
    }

    private static void Minimized()
    {
        Console.WriteLine("minimized");
        W->Iconic = 1;
        Run(1f);
        Runner.ReapplyWindow();
        W->Work = Rect(0, 0, 1920, 1000); // the taskbar grew meanwhile
        Run(3f);
        W->Iconic = 0;
        Run(0.5f);
        Check("half a second after the restore it fits the new work area", Same(W->Game, W->Work), W->Game + " instead of " + W->Work);
        // the size it was asked to take while minimized, with nothing else changed
        W->Iconic = 1;
        Run(1f);
        W->Game = Rect(0, 0, 1280, 700);
        Runner.ReapplyWindow();
        Run(1f);
        W->Iconic = 0;
        Run(0.5f);
        Check("a re-size asked for while minimized is done after the restore", Same(W->Game, W->Work), W->Game + " instead of " + W->Work);
        Run(25f);
    }

    /// <summary>PLAT-22: a laptop goes into its dock, the work area changes six times in twelve seconds.</summary>
    private static void Dock()
    {
        Console.WriteLine("docking station");
        for (int i = 0; i < 6; i++) { W->Work = Rect(0, 0, 1920, 1040 - i * 4); Run(2.1f); }
        W->Work = Rect(0, 0, 1920, 1032);
        float waited = 0;
        while (waited < 90 && !Same(W->Game, W->Work)) { Run(0.5f); waited += 0.5f; }
        Check("settled within 15 s of the last change", waited <= 15, waited + " s");
        Run(65f);
    }

    /// <summary>P3: see-through off and on several times in a row.</summary>
    private static void SeeThroughSwitch()
    {
        Console.WriteLine("see-through switch");
        for (int i = 0; i < 6; i++) { Runner.Transparent = i % 2 == 1; Run(0.6f); }
        Check("on again: the whole work area", Runner.FullCanvas && Same(W->Game, W->Work), W->Game.ToString());
        Runner.Transparent = false;
        Run(0.6f);
        Check("off: a strip, on the taskbar", W->Game.B == W->Work.B && W->Game.B - W->Game.T < 400, W->Game.ToString());
    }

    /// <summary>PLAT-21/PLAT-01: dragging the opaque window with an auto-hidden taskbar while Explorer does not answer.</summary>
    private static void DragWithExplorerHung()
    {
        Console.WriteLine("dragging while Explorer hangs");
        W->AutoHide = 1;
        W->Work = W->Monitor;
        Run(3f);
        W->ShellHangMs = 1500;
        Run(11f); // the last answers are old: the next look asks again
        int asked = W->AppBar, x = W->Game.L, y = W->Game.T;
        W->CursorX = 700; W->CursorY = W->Game.T + 100;
        WindowTools.BeginDrag();
        W->KeyLeft = 1;
        double worst = Run(3f, () => { W->CursorX += 2; W->CursorY -= 5; });
        W->KeyLeft = 0;
        Run(0.2f);
        Check("the window followed", y - W->Game.T >= 250, x + "," + y + " -> " + W->Game);
        Check("Explorer was asked at most twice in 60 frames", W->AppBar - asked <= 2, (W->AppBar - asked) + " times");
        Check("no frame waited for it", worst < 700, worst.ToString("0") + " ms");
        Check("never asked on the main thread", W->MainThreadShellCalls == 0, W->MainThreadShellCalls + " times");
        W->ShellHangMs = 0;
        Thread.Sleep(1600);
    }
}
