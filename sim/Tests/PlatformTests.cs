using System;
using System.IO;
using RatRpg.Core;
using RatRpg.Unity;

namespace RatRpg.Sim
{
    // Stream E: save files on disk and window placement math (Game/ files that do not use UnityEngine).
    public static class PlatformTests
    {
        private static void InTemp(Action<SaveFiles> body)
        {
            string dir = Path.Combine(Path.GetTempPath(), "ratrpg-save-" + Guid.NewGuid().ToString("N"));
            try { body(new SaveFiles(dir)); }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        private static bool Good(string s) { return s.StartsWith("ok"); }

        [Test] public static void Save_ReplacesInOneStep_AndRotatesEveryTenMinutes()
        {
            InTemp(f =>
            {
                var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                f.UtcNow = () => now;
                for (int i = 0; i < 100; i++, now = now.AddMinutes(1)) A.True(f.Write("ok" + i));
                A.Eq("ok99", File.ReadAllText(f.MainPath));
                A.True(!File.Exists(f.TempPath), "no temp file left");
                A.Eq("ok90", File.ReadAllText(f.BackupPath(1))); // the save before the 10-minute mark's write
                A.Eq("ok80", File.ReadAllText(f.BackupPath(2)));
                A.Eq("ok70", File.ReadAllText(f.BackupPath(3)));
            });
        }

        [Test] public static void Save_KilledAtAnyPoint_NewestCompleteSaveSurvives()
        {
            InTemp(f =>
            {
                f.Write("ok1");
                File.WriteAllText(f.TempPath, "o"); // killed while writing the temp file
                A.Eq("ok1", f.Load(Good).Text);
                f.Write("ok2");
                File.Move(f.MainPath, f.TempPath); // killed between delete and rename (file systems without replace)
                var r = f.Load(Good);
                A.Eq("ok2", r.Text);
                A.True(!r.Recovered, "the temp file is the newest save, not a step back");
                // the next save fails half-way (disk full): the only good copy must not be the file it truncated
                using (new FileStream(f.TempPath, FileMode.Open, FileAccess.Read, FileShare.Read)) { }
                A.True(f.Write("ok3"));
                A.Eq("ok3", f.Load(Good).Text);
            });
        }

        [Test] public static void Save_BrokenFile_IsKeptAside_AndNeverEntersTheBackups()
        {
            InTemp(f =>
            {
                var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                f.UtcNow = () => now;
                f.Write("ok1"); f.Write("ok2"); // bak1 = ok1
                File.WriteAllText(f.MainPath, "broken");
                var r = f.Load(Good);
                A.True(r.Recovered && r.MainWasCorrupt);
                A.Eq("ok1", r.Text);
                A.Eq("broken", File.ReadAllText(f.CorruptPath));
                now = now.AddHours(1);
                f.Write("ok3"); now = now.AddHours(1); f.Write("ok4");
                for (int i = 1; i <= SaveFiles.BackupCount; i++) if (File.Exists(f.BackupPath(i))) A.True(Good(File.ReadAllText(f.BackupPath(i))), "bak" + i + " is broken");
            });
            InTemp(f =>
            {
                // nothing readable at all: a new game starts, and the old file is kept for a look
                Directory.CreateDirectory(f.Dir);
                File.WriteAllText(f.MainPath, "broken");
                A.True(f.Load(Good) == null);
                f.Write("ok1");
                A.Eq("broken", File.ReadAllText(f.CorruptPath));
            });
        }

        [Test] public static void Save_BackupTrouble_DoesNotCostTheSave()
        {
            InTemp(f =>
            {
                f.Write("ok1");
                Directory.CreateDirectory(f.BackupPath(1)); // a backup path that cannot be written
                A.True(f.Write("ok2"));
                A.Eq("ok2", File.ReadAllText(f.MainPath));
            });
        }

        [Test] public static void Save_ClockSetBack_KeepsBackingUp_AndGivesNoNegativeTime()
        {
            InTemp(f =>
            {
                var now = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                f.UtcNow = () => now;
                f.Write("ok1"); f.Write("ok2");
                now = now.AddYears(-1);
                A.True(f.RotationDue(), "a backup from the future must not stop the rotation");
                f.Write("ok3");
                A.Eq("ok2", File.ReadAllText(f.BackupPath(1)));
                A.True(!f.RotationDue());
            });
            A.Near(0, SaveFiles.AwaySeconds(1000, 5000), 0);
            A.Near(0, SaveFiles.AwaySeconds(1000, 0), 0);
            A.Near(0, SaveFiles.AwaySeconds(1000, double.NaN), 0);
            A.Near(400, SaveFiles.AwaySeconds(1000, 600), 0);
        }

        [Test] public static void Window_DroppedStrip_StaysWhereItWasDropped()
        {
            var area = new WinRect(0, 0, 1920, 1032);
            int l, r, y; WindowPlacement.DockEdge e; bool refit;
            // full width, slipped 120 px sideways and 400 up: still full width, at that height
            WindowPlacement.DropStrip(new WinRect(120, 452, 1920, 180), area, true, out l, out r, out e, out y, out refit);
            A.True(l == 0 && r == 0 && e == WindowPlacement.DockEdge.None && y == 400 && refit, l + " " + r + " " + e + " " + y + " " + refit);
            var back = WindowPlacement.StripRect(area, l, r, 180, e, 640, y);
            A.True(back.X == 0 && back.Y == 452 && back.W == 1920, back.ToString());
            // a shorter strip pushed off the right end keeps its width
            WindowPlacement.DropStrip(new WinRect(1000, 852, 1200, 180), area, false, out l, out r, out e, out y, out refit);
            A.True(l == 720 && r == 0 && e == WindowPlacement.DockEdge.Bottom && y == 0 && refit, l + " " + r + " " + e + " " + y + " " + refit);
            // dropped cleanly: nothing to re-fit
            WindowPlacement.DropStrip(new WinRect(300, 0, 1200, 180), area, false, out l, out r, out e, out y, out refit);
            A.True(l == 300 && r == 420 && e == WindowPlacement.DockEdge.Top && !refit);
        }

        [Test] public static void Window_AsksExplorerOnlyWhenABarMayHide()
        {
            var full = new WinRect(0, 0, 1920, 1080);
            A.True(!WindowPlacement.NeedsAutoHideQuery(new WinRect(0, 0, 1920, 1032), full), "taskbar at the bottom");
            A.True(!WindowPlacement.NeedsAutoHideQuery(new WinRect(60, 0, 1860, 1080), full), "taskbar on the left");
            A.True(WindowPlacement.NeedsAutoHideQuery(full, full), "auto-hidden, or a second monitor without one");
        }

        [Test] public static void Watchdog_ReportsAt3_10_30_60_AndTellsWhoseFault()
        {
            A.Eq(Watchdog.Verdict.Fine, Watchdog.Judge(2, 1, 0));
            A.Eq(Watchdog.Verdict.MainThreadStuck, Watchdog.Judge(3.2, 1, 0));
            A.Eq(Watchdog.Verdict.Fine, Watchdog.Judge(4.2, 1, 3.2), "once per step");
            A.Eq(Watchdog.Verdict.MainThreadStuck, Watchdog.Judge(10.1, 1, 3.2));
            A.Eq(Watchdog.Verdict.Fine, Watchdog.Judge(100, 1, 60.5));
            A.Eq(Watchdog.Verdict.MainThreadStuck, Watchdog.Judge(120, 1, 60.5));
            A.Eq(Watchdog.Verdict.EverythingStuck, Watchdog.Judge(40, 39, 0), "the PC slept");
        }

        [Test] public static void Watchdog_WritesWhileTheMainThreadIsStuck()
        {
            string dir = Path.Combine(Path.GetTempPath(), "ratrpg-dog-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Watchdog.Phase = "test phase";
            Watchdog.Start(dir);
            try
            {
                string log = Path.Combine(dir, "hitch.log");
                for (int i = 0; i < 80 && !File.Exists(log); i++) System.Threading.Thread.Sleep(100); // no Beat(): "stuck"
                A.True(File.Exists(log) && File.ReadAllText(log).Contains("test phase"), "no line after 3 s without a beat");
            }
            finally { Watchdog.Stop(); System.Threading.Thread.Sleep(1100); Directory.Delete(dir, true); }
        }

        [Test] public static void SaveWriter_NewestWins_FlushIsOnDisk_AndRecoversFromFailure()
        {
            InTemp(f =>
            {
                var w = new SaveWriter(f);
                for (int i = 0; i < 100; i++) w.Request("ok" + i);
                A.True(w.Flush(5000));
                A.Eq("ok99", File.ReadAllText(f.MainPath));
                // without a flush the worker gets there by itself
                w.Request("ok100");
                for (int i = 0; i < 50 && File.ReadAllText(f.MainPath) != "ok100"; i++) System.Threading.Thread.Sleep(20);
                A.True(w.Flush(5000));
                A.Eq("ok100", File.ReadAllText(f.MainPath));
                // the temp path cannot be written: failures are counted, and the next good write clears them
                Directory.CreateDirectory(f.TempPath);
                w.Request("ok101");
                A.True(!w.Flush(5000) || File.ReadAllText(f.MainPath) == "ok100");
                A.True(w.FailuresInARow >= 1);
                A.Eq("ok100", File.ReadAllText(f.MainPath));
                Directory.Delete(f.TempPath);
                w.Request("ok102");
                A.True(w.Flush(5000));
                A.Eq(0, w.FailuresInARow);
                A.Eq("ok102", File.ReadAllText(f.MainPath));
                w.Request("ok103");
                w.DeleteAll();
                System.Threading.Thread.Sleep(50);
                A.True(!File.Exists(f.MainPath), "a waiting save must not come back after a data reset");
            });
        }

        [Test] public static void Window_StepsBackOnlyForFullscreenApps()
        {
            var mon = new WinRect(0, 0, 1920, 1080);
            var other = new WinRect(1920, 0, 1920, 1080);
            const uint popup = 0x90000000, framed = 0x14CF0000;
            A.True(WindowPlacement.IsFullscreenApp(2, mon, mon, popup, "Chrome_WidgetWin_1"), "F11 browser");
            A.True(WindowPlacement.IsFullscreenApp(2, mon, mon, popup, "UnrealWindow"), "borderless game");
            A.True(WindowPlacement.IsFullscreenApp(3, mon, mon, framed, "SomeGame"), "exclusive fullscreen");
            A.True(!WindowPlacement.IsFullscreenApp(2, new WinRect(-8, -8, 1936, 1096), mon, framed, "Notepad"), "maximised over an auto-hidden taskbar");
            A.True(!WindowPlacement.IsFullscreenApp(2, mon, mon, popup, "XamlExplorerHostIslandWindow"), "Alt+Tab");
            A.True(!WindowPlacement.IsFullscreenApp(2, mon, mon, popup, "WorkerW"), "desktop");
            A.True(!WindowPlacement.IsFullscreenApp(2, mon, mon, popup, "Windows.UI.Core.CoreWindow"), "Start menu");
            A.True(!WindowPlacement.IsFullscreenApp(2, other, mon, popup, "vlc"), "fullscreen on the other monitor");
            A.True(!WindowPlacement.IsFullscreenApp(5, mon, mon, popup, "vlc"), "the shell sees nothing special");
        }

        [Test] public static void Guards_SlowToStepBack_QuickToReturn()
        {
            var d = new Debounced(3f, 0.4f);
            A.True(!d.Update(true, 0) && !d.Update(true, 2) && !d.Update(false, 2.5f) && !d.Update(true, 3) && !d.Update(true, 5.5f), "3 s in a row");
            A.True(d.Update(true, 6) && d.Value);
            A.True(!d.Update(false, 7) && d.Update(false, 7.4f) && !d.Value);
        }

        [Test] public static void RateLimit_ShortPauseForABurst_LongForALoop()
        {
            // a laptop put in its dock: six area changes in five seconds, then quiet. Settled 10 s later, not 60
            var r = new RateLimit(4, 20f, 60f, 10f);
            int done = 0;
            for (int i = 0; i < 6; i++) if (r.Allow(i)) done++;
            A.Eq(4, done);
            A.Near(10, r.Pause, 0);
            A.True(r.IsBlocked(13.9f) && !r.IsBlocked(14f));
            A.True(r.Allow(14f), "what was held back gets through right after the pause");
            // a real loop (a change every 2 s for 10 minutes) still ends up at 4 a minute or so
            r = new RateLimit(4, 20f, 60f, 10f);
            done = 0;
            for (float t = 0; t < 600; t += 2f) if (r.Allow(t)) done++;
            A.Near(60, r.Pause, 0);
            A.True(done <= 40, done + " in ten minutes");
            // without the extra argument every pause is the long one, as before
            r = new RateLimit(3, 30f, 60f);
            A.True(r.Allow(0) && r.Allow(1) && r.Allow(2) && !r.Allow(3) && r.IsBlocked(62.9f) && !r.IsBlocked(63f));
        }

        [Test] public static void DataReset_LeavesOneCopy_ThatTheGameNeverReads()
        {
            InTemp(f =>
            {
                f.Write("ok1"); f.Write("ok2");
                var w = new SaveWriter(f);
                w.DeleteAll(true);
                A.Eq("ok2", File.ReadAllText(f.BeforeResetPath));
                A.Eq(1, Directory.GetFiles(f.Dir).Length, "nothing else is left");
                A.True(f.Load(Good) == null, "a reset is a reset");
                f.Write("ok3");
                w.DeleteAll(); // a second reset with nothing worth keeping
                A.Eq("ok2", File.ReadAllText(f.BeforeResetPath));
            });
        }

        [Test] public static void PixelReads_OnlyWhenTheyCanChangeTheAnswer()
        {
            A.True(HitMask.ShouldSample(false, 1, 0, 0.01f), "the cursor moved");
            A.True(!HitMask.ShouldSample(false, 0, 0, 0.05f), "still, and just read");
            A.True(HitMask.ShouldSample(false, 0, 0, 0.1f), "still, but the picture moves");
            A.True(!HitMask.ShouldSample(true, 5, 5, 1f), "a button is held");
        }

        [Test] public static void Offline_InSlices_EqualsOneGo()
        {
            var played = Game.NewGame(77);
            for (int i = 0; i < 40 * 60 * 5; i++) { played.Tick(0.2); if (i % 10 == 0) AutoPlayer.SpendGold(played); }
            played.SyncRngToState();
            string save = SaveCodec.Serialize(played.S);
            var a = new Game(SaveCodec.Deserialize(save));
            var b = new Game(SaveCodec.Deserialize(save));
            var ra = a.SimulateOffline(3 * 3600);
            b.BeginOffline(3 * 3600);
            A.True(b.OfflineRunning && b.Offline);
            int slices = 1;
            while (!b.StepOffline(1000)) { slices++; b.Events.Clear(); } // the runner empties the list between slices
            var rb = b.EndOffline();
            A.True(slices > 40 && !b.OfflineRunning && !b.Offline, "slices " + slices);
            a.SyncRngToState(); b.SyncRngToState();
            A.Eq(SaveCodec.Serialize(a.S), SaveCodec.Serialize(b.S));
            A.True(ra.Gold == rb.Gold && ra.Migrations == rb.Migrations && ra.LevelsGained == rb.LevelsGained && ra.Acorns == rb.Acorns, "the two reports differ");
            foreach (var bad in new[] { -5.0, double.NaN })
            {
                double t = a.S.PlayTime;
                A.Eq(0.0, a.SimulateOffline(bad).Seconds);
                A.Eq(t, a.S.PlayTime);
            }
        }

        [Test] public static void Window_FrameRates()
        {
            A.Eq(30, WindowPlacement.FrameRate(true, false, false));
            A.Eq(20, WindowPlacement.FrameRate(false, false, false));
            A.Eq(10, WindowPlacement.FrameRate(true, true, false), "minimized: the restore message must not wait half a second");
            A.Eq(2, WindowPlacement.FrameRate(false, false, true));
            A.Eq(2, WindowPlacement.FrameRate(false, true, true));
        }
    }
}
