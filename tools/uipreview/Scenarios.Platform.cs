using System;
using System.Linq;
using System.Reflection;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

/// <summary>Stream E: window behaviour that shows in the fake runtime (the Win32 calls themselves do not run here).</summary>
public static partial class PreviewProgram
{
    private static void PlatformScenarios()
    {
        DragStrip(true);
        DragStrip(false);
        RestoreFrameRate();
        ReapplyWaitsForTheRestore();
        NewerSaveNotice();
        SaveTroubleNotice();
        AudioSettings.Simulate(true); // a headset unplugged: only a log line, but it must not throw
    }

    /// <summary>A re-size asked for while minimized must not be spent on a window without a shape (PLAT-22).</summary>
    private static void ReapplyWaitsForTheRestore()
    {
        int w0 = Screen.width, h0 = Screen.height;
        WindowTools.SimulatedMinimized = true;
        FakeRuntime.Run(0.2f);
        Screen.width = 777; // any size a re-apply would not leave
        Runner.ReapplyWindow();
        FakeRuntime.Run(1.5f);
        if (Screen.width != 777) throw new Exception("re-apply: ran while minimized (" + Screen.width + " wide)");
        WindowTools.SimulatedMinimized = false;
        FakeRuntime.Run(0.2f);
        if (Screen.width == 777) throw new Exception("re-apply: forgotten after the restore");
        Screen.width = w0; Screen.height = h0;
        FakeRuntime.Run(0.4f);
    }

    /// <summary>A disk that refuses the save (PLAT-15): nothing for a failure or two, one popup at the third, no second one while
    /// it goes on, and a line when it works again.</summary>
    private static void SaveTroubleNotice()
    {
        string temp = System.IO.Path.Combine(FakeRuntime.DataPath, "save.json.tmp");
        if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp);
        System.IO.Directory.CreateDirectory(temp); // the file every save starts with cannot be written
        Func<string, int> onScreen = key => FakeRuntime.All<UnityEngine.UI.Text>().Count(t => t.gameObject.activeInHierarchy && t.text.Contains(Loc.Get(key)));
        Action save = () => { SaveSystem.Save(G, true); FakeRuntime.Run(1.2f); };
        string lang0 = Loc.Lang;
        try
        {
            foreach (var lang in new[] { "ko", "en" })
            {
                Loc.Lang = lang;
                save(); save();
                if (SaveSystem.FailuresInARow != 2) throw new Exception("save trouble: expected 2 failures, got " + SaveSystem.FailuresInARow);
                if (onScreen("save_failing_title") != 0) throw new Exception("save trouble: told after two failures");
                save(); save(); save();
                if (onScreen("save_failing_title") != 1) throw new Exception("save trouble: " + onScreen("save_failing_title") + " popups after five failures");
                Shot("21f_save_failing_" + lang);
                FakeRuntime.Click(Loc.Get("ok"));
                save();
                if (onScreen("save_failing_title") != 0) throw new Exception("save trouble: told again while it goes on");
                System.IO.Directory.Delete(temp);
                save();
                if (onScreen("save_failing_over") != 1) throw new Exception("save trouble: no word that saving works again");
                if (lang == "ko") System.IO.Directory.CreateDirectory(temp);
            }
        }
        finally { if (System.IO.Directory.Exists(temp)) System.IO.Directory.Delete(temp); Loc.Lang = lang0; }
        FakeRuntime.Run(9f); // the toast is gone before the next scenario looks
    }

    /// <summary>An old exe finds a newer build's save (PLAT-23): the popup fits in both languages, and is shown once.</summary>
    private static void NewerSaveNotice()
    {
        string old = GameState.CurrentVersion.ToString(), dir = System.IO.Path.Combine(FakeRuntime.DataPath, "newer");
        System.IO.Directory.CreateDirectory(dir);
        string json = SaveCodec.Serialize(G.S).Replace("{\"v\":" + old + ",", "{\"v\":" + (GameState.CurrentVersion + 1) + ",");
        System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "save.json"), json);
        // the real loader on a folder of its own, then the real notice
        var files = typeof(SaveSystem).GetField("_files", BindingFlags.NonPublic | BindingFlags.Static);
        var last = typeof(SaveSystem).GetProperty("LastLoad");
        object files0 = files.GetValue(null), last0 = last.GetValue(null);
        string lang0 = Loc.Lang;
        try
        {
            files.SetValue(null, new SaveFiles(dir));
            if (SaveSystem.Load() != null || !SaveSystem.NewerKept) throw new Exception("newer save: not recognised");
            var show = typeof(GameRunner).GetMethod("ShowSaveNews", BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (var lang in new[] { "ko", "en" })
            {
                Loc.Lang = lang;
                PlayerPrefs.DeleteKey("save_newer_told");
                show.Invoke(Runner, null);
                FakeRuntime.Run(0.3f);
                ExpectText(Loc.Get("save_newer_title"), "newer save popup (" + lang + ")");
                Shot("21e_save_newer_" + lang);
                FakeRuntime.Click(Loc.Get("ok"));
                FakeRuntime.Run(0.2f);
                show.Invoke(Runner, null);
                FakeRuntime.Run(0.2f);
                if (FakeRuntime.All<UnityEngine.UI.Text>().Any(t => t.gameObject.activeInHierarchy && t.text == Loc.Get("save_newer_title"))) throw new Exception("newer save: told twice");
            }
        }
        finally { files.SetValue(null, files0); last.SetValue(null, last0); Loc.Lang = lang0; System.IO.Directory.Delete(dir, true); }
    }

    /// <summary>Hours away are caught up over several frames (CORE-11); quitting in the middle still saves all of it.</summary>
    private static void OfflineInSlices()
    {
        double t0 = G.S.PlayTime;
        Runner.RunOffline(3 * 3600);
        if (!G.OfflineRunning) throw new Exception("offline: three hours should not be done inside one call");
        FakeRuntime.Run(0.05f);
        typeof(GameRunner).GetMethod("OnApplicationQuit", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Runner, null);
        if (G.OfflineRunning || G.S.PlayTime - t0 < 3 * 3600 - 1) throw new Exception("offline: quitting half-way dropped time (" + (G.S.PlayTime - t0) + "s of 10800)");
        var saved = SaveCodec.Deserialize(System.IO.File.ReadAllText(System.IO.Path.Combine(FakeRuntime.DataPath, "save.json")));
        if (Math.Abs(saved.PlayTime - G.S.PlayTime) > 1) throw new Exception("offline: the save on quitting has play time " + saved.PlayTime + ", the game " + G.S.PlayTime);
        FakeRuntime.Click(Loc.Get("ok"));
        FakeRuntime.Run(0.2f);
    }

    /// <summary>Destroyed icons must not pile up in UiKit's registry (playtest P8: the heap grew 4-6 MB every ten minutes).
    /// Called after the 20 minute soak.</summary>
    private static void IconRegistryStaysSmall()
    {
        int alive = FakeRuntime.All<UnityEngine.UI.Image>().Count(), tracked = UiKit.TrackedIcons;
        Console.WriteLine("[preview] icons tracked " + tracked + ", images alive " + alive);
        if (tracked > alive + 300) throw new Exception("UiKit remembers " + tracked + " icons with only " + alive + " images alive: destroyed ones are kept");
    }

    private static WindowDragHandle HandleAt(Vector2 p)
    {
        var go = FakeRuntime.TopRaycast(p);
        for (var t = go != null ? go.transform : null; t != null; t = t.parent)
        {
            var h = t.gameObject.Components.OfType<WindowDragHandle>().FirstOrDefault();
            if (h != null) return h;
        }
        return null;
    }

    /// <summary>
    /// The whole path of a drag (12-22 playtest P1): a press on bare ground must land on a drag handle in both modes (the
    /// handle used to sit on the sky, which see-through mode switches off), and in the full canvas the world must follow.
    /// </summary>
    private static void DragStrip(bool transparent)
    {
        int w0 = Screen.width, h0 = Screen.height;
        bool clear0 = UiRoot.Transparent, open0 = UiRoot.PanelOpen;
        string mode = transparent ? "see-through" : "opaque";
        FakeRuntime.All<UiRoot>().First().SetPanelOpen(false, -1);
        Runner.Transparent = transparent;
        Screen.width = 1920; Screen.height = transparent ? 1032 : 300;
        FakeRuntime.Run(0.4f);
        var world = Runner.WorldRect;
        int grabbed = 0, tried = 0;
        WindowDragHandle handle = null;
        for (int x = world.X + 20; x < world.Right - 20; x += 40, tried++) // the soil under the fighters' feet, end to end
        {
            var h = HandleAt(new Vector2(x, world.Y + 6));
            if (h != null) { grabbed++; handle = h; }
        }
        if (grabbed < tried * 0.8) throw new Exception("drag (" + mode + "): the ground is a drag handle at only " + grabbed + " of " + tried + " points");
        if (!WindowDragHandle.Enabled) throw new Exception("drag (" + mode + "): handles are off in a frameless window");
        if (transparent)
        {
            if (!Runner.FullCanvas) throw new Exception("drag: see-through should be the full canvas");
            if (world.Y != 0) throw new Exception("drag: the strip should start at the bottom, got " + world);
            var battle = (RectTransform)FakeRuntime.All<BattleView>().First().transform;
            float b0 = battle.WorldRect.y * FakeRuntime.CanvasScale;
            WindowTools.SimulatedCursorX = 900; WindowTools.SimulatedCursorY = 1000;
            handle.OnPointerDown(null);
            WindowTools.SimulatedCursorY -= 300;
            handle.OnDrag(null);
            FakeRuntime.Run(0.1f);
            if (Runner.WorldRect.Y != 300) throw new Exception("drag: 300 px up moved the strip to " + Runner.WorldRect);
            float b1 = battle.WorldRect.y * FakeRuntime.CanvasScale;
            if (Math.Abs(b1 - b0 - 300) > 1) throw new Exception("drag: the drawing did not follow the strip (" + b0 + " -> " + b1 + ")");
            // the 20 s autosave landing in the middle of a drag must not disturb it (the next step used to count twice)
            typeof(GameRunner).GetMethod("SaveAll", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Runner, new object[] { false });
            WindowTools.SimulatedCursorY -= 50;
            handle.OnDrag(null);
            FakeRuntime.Run(0.1f);
            if (Runner.WorldRect.Y != 350) throw new Exception("drag: an autosave in mid-drag made the strip jump to " + Runner.WorldRect);
            handle.OnPointerUp(null);
            FakeRuntime.Run(0.1f);
            if (Runner.StripPlace != WindowPlacement.DockEdge.None || Runner.StripY != 350 || Runner.WorldRect.Y != 350) throw new Exception("drag: the drop was not remembered: " + Runner.StripPlace + " " + Runner.StripY + ", " + Runner.WorldRect);
            handle.OnPointerDown(null);
            WindowTools.SimulatedCursorY += 340; // 10 px short of the bottom: it sticks
            handle.OnDrag(null);
            handle.OnPointerUp(null);
            FakeRuntime.Run(0.1f);
            if (Runner.StripPlace != WindowPlacement.DockEdge.Bottom || Runner.WorldRect.Y != 0) throw new Exception("drag: near the bottom the strip should stick to it, got " + Runner.WorldRect);
        }
        Runner.Transparent = clear0;
        Screen.width = w0; Screen.height = h0;
        FakeRuntime.Run(0.4f);
        FakeRuntime.All<UiRoot>().First().SetPanelOpen(open0, open0 ? 0 : -1);
        FakeRuntime.Run(0.3f);
    }

    /// <summary>Back from the taskbar (12-22 playtest P2): full speed on the very first frame, not after the 1 s policy check.</summary>
    private static void RestoreFrameRate()
    {
        WindowTools.SimulatedMinimized = true;
        FakeRuntime.Run(1.2f);
        if (Application.targetFrameRate != WindowPlacement.MinimizedFps) throw new Exception("minimized: expected " + WindowPlacement.MinimizedFps + " fps, got " + Application.targetFrameRate);
        WindowTools.SimulatedMinimized = false;
        FakeRuntime.Run(0.05f); // exactly one frame at 30 fps
        if (Application.targetFrameRate != 30) throw new Exception("restored: still at " + Application.targetFrameRate + " fps on the first frame");
    }
}
