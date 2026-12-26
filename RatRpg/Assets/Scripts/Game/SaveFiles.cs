using System;
using System.IO;
using System.Text;
using System.Threading;

namespace RatRpg.Unity
{
    /// <summary>
    /// Save files on disk, without UnityEngine (so it can be tested outside Unity).
    /// <c>save.json</c> is written atomically (temp file, then swap). Before the swap the previous save is rotated into
    /// <c>save.bak1.json</c> → <c>bak2</c> → <c>bak3</c>, at most once per <see cref="BackupEvery"/> so the three backups
    /// span a useful stretch of time instead of the last minute of autosaves. Loading falls back through the backups.
    /// If a newer build's save is found, none of those files is touched any more: this build keeps its own set beside them
    /// (<c>save.v4.json</c>, <c>save.v4.bak1.json</c> …), so neither build loses anything (PLAT-23).
    /// </summary>
    public sealed class SaveFiles
    {
        public const int BackupCount = 3;
        public static readonly TimeSpan BackupEvery = TimeSpan.FromMinutes(10);

        public readonly string Dir;
        public Action<string> Warn = delegate { };
        /// <summary>Clock for rotation decisions (tests replace it).</summary>
        public Func<DateTime> UtcNow = () => DateTime.UtcNow;

        public SaveFiles(string dir) { Dir = dir; }

        private string _stem = "save"; // "save.v4" once a newer build's save was found
        public string MainPath { get { return Path.Combine(Dir, _stem + ".json"); } }
        public string TempPath { get { return MainPath + ".tmp"; } }
        public string BackupPath(int i) { return Path.Combine(Dir, _stem + ".bak" + i + ".json"); }
        /// <summary>Single backup written by builds before rotation existed; still read as a last resort.</summary>
        public string LegacyBackupPath { get { return Path.Combine(Dir, _stem + ".bak.json"); } }
        public string CorruptPath { get { return Path.Combine(Dir, _stem + ".corrupt.json"); } }
        /// <summary>The save as it was at the last data reset, never read by the game: a wrong click can be undone by hand
        /// (quit, rename it to save.json).</summary>
        public string BeforeResetPath { get { return Path.Combine(Dir, _stem + ".before-reset.json"); } }
        /// <summary>The last <see cref="Load"/> met a newer build's save and left it alone (also when nothing here was readable
        /// and Load returned null).</summary>
        public bool NewerKept { get; private set; }

        /// <summary>Where a load came from.</summary>
        public sealed class LoadResult
        {
            public string Text;
            public string Path;
            /// <summary>True when save.json was missing or unreadable and an older copy was used.</summary>
            public bool Recovered;
            /// <summary>save.json existed but could not be parsed (it is kept as save.corrupt.json).</summary>
            public bool MainWasCorrupt;
            /// <summary>A newer build's save is here and was left alone; this build saves to its own files.</summary>
            public bool NewerKept;
        }

        /// <summary>
        /// Return the newest save that <paramref name="parse"/> accepts (it returns false or throws for a bad file).
        /// Null if there is no usable save at all (first launch). <paramref name="isNewer"/> spots a newer build's save (must
        /// not throw); <paramref name="ownTag"/> names this build's own files in that case.
        /// </summary>
        public LoadResult Load(Func<string, bool> parse, Func<string, bool> isNewer = null, string ownTag = null)
        {
            _stem = "save";
            NewerKept = false;
            var shared = Candidates();
            if (isNewer == null || !NewerComesFirst(shared, parse, isNewer)) return LoadFrom(shared, parse);
            _stem = "save." + ownTag;
            NewerKept = true;
            Warn("save: a newer version's save is here; it stays as it is, this version uses " + Path.GetFileName(MainPath));
            var r = LoadFrom(Candidates(), parse);
            if (r == null)
            {
                // first time: go on from the newest shared file this build can read (a backup from before the update)
                foreach (var p in shared)
                {
                    string text;
                    if (TryRead(p, parse, out text)) { r = new LoadResult { Text = text, Path = p, Recovered = true }; break; }
                }
            }
            if (r != null) r.NewerKept = true;
            return r;
        }

        private static bool TryRead(string path, Func<string, bool> parse, out string text)
        {
            text = null;
            try { return File.Exists(path) && !string.IsNullOrWhiteSpace(text = File.ReadAllText(path, Encoding.UTF8)) && parse(text); }
            catch (Exception) { return false; }
        }

        /// <summary>Walking the files newest first, is a newer build's save met before one this build can read?</summary>
        private static bool NewerComesFirst(string[] files, Func<string, bool> parse, Func<string, bool> isNewer)
        {
            foreach (var p in files)
            {
                string text;
                if (TryRead(p, isNewer, out text)) return true;
                if (TryRead(p, parse, out text)) return false;
            }
            return false;
        }

        private LoadResult LoadFrom(string[] files, Func<string, bool> parse)
        {
            bool mainBad = false, anyFile = false;
            foreach (var p in files)
            {
                if (!File.Exists(p)) continue;
                anyFile = true;
                string text = null;
                bool ok = false;
                try
                {
                    text = File.ReadAllText(p, Encoding.UTF8);
                    ok = !string.IsNullOrWhiteSpace(text) && parse(text);
                }
                catch (Exception e) { Warn("save: cannot read " + Path.GetFileName(p) + ": " + e.Message); }
                if (ok)
                {
                    if (mainBad) KeepCorrupt();
                    // the temp file is the newest save (crash mid-swap), so using it is not a step back in time
                    bool recovered = p != MainPath && p != TempPath;
                    return new LoadResult { Text = text, Path = p, Recovered = recovered, MainWasCorrupt = mainBad };
                }
                if (p == MainPath) mainBad = true;
                Warn("save: " + Path.GetFileName(p) + " is not a valid save");
            }
            if (anyFile)
            {
                Warn("save: no readable save file; starting fresh");
                if (mainBad) KeepCorrupt(); // the new game is about to overwrite it
            }
            return null;
        }

        private string[] Candidates()
        {
            // the temp file is only ever complete (it is written fully before the swap), so a crash between deleting
            // save.json and renaming the temp leaves the newest good save there
            var list = new string[BackupCount + 3];
            list[0] = MainPath;
            list[1] = TempPath;
            for (int i = 1; i <= BackupCount; i++) list[1 + i] = BackupPath(i);
            list[BackupCount + 2] = LegacyBackupPath;
            return list;
        }

        private void KeepCorrupt()
        {
            // moved, not copied: left in place, the next save would rotate the broken file into the backups
            try
            {
                if (File.Exists(CorruptPath)) File.Delete(CorruptPath);
                File.Move(MainPath, CorruptPath);
            }
            catch (Exception e) { Warn("save: could not keep the corrupt file: " + e.Message); }
        }

        /// <summary>Write <paramref name="text"/> as the new save. Returns false (and warns) on failure.</summary>
        public bool Write(string text)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            long flushed = 0, rotated = 0;
            try
            {
                Directory.CreateDirectory(Dir);
                // an earlier swap stopped half-way: the temp file is the only newest save, and we are about to truncate it
                if (!File.Exists(MainPath) && File.Exists(TempPath)) File.Move(TempPath, MainPath);
                using (var fs = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var bytes = new UTF8Encoding(false).GetBytes(text);
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true); // on disk before the old save goes away
                }
                flushed = clock.ElapsedMilliseconds;
                if (File.Exists(MainPath))
                {
                    // a locked backup (cloud sync, antivirus) must not cost the save itself
                    try { if (RotationDue()) Rotate(); }
                    catch (Exception e) { Warn("save: backup rotation failed: " + e.Message); }
                }
                rotated = clock.ElapsedMilliseconds;
                Swap();
                long all = clock.ElapsedMilliseconds;
                if (all > 250) Warn("save: slow write " + all + "ms (flush " + flushed + ", rotate " + (rotated - flushed) + ", swap " + (all - rotated) + ")");
                return true;
            }
            catch (Exception e)
            {
                Warn("save failed: " + e.Message);
                return false;
            }
        }

        /// <summary>Temp file → save.json in one step (File.Replace), so there is no moment without a save.json. Where the
        /// file system cannot do that: delete, then rename (a crash in between leaves the temp file, which loading reads).</summary>
        private void Swap()
        {
            if (File.Exists(MainPath))
            {
                try { File.Replace(TempPath, MainPath, null); return; }
                catch (Exception e) { if (!File.Exists(TempPath)) throw; Warn("save: atomic replace failed, renaming instead: " + e.Message); }
                File.Delete(MainPath);
            }
            File.Move(TempPath, MainPath);
        }

        /// <summary>Seconds since the last save, never negative: 0 with no save time, or when the clock was set back.</summary>
        public static double AwaySeconds(double nowUnix, double lastSaveUnix)
        {
            double away = nowUnix - lastSaveUnix;
            return lastSaveUnix > 0 && away > 0 ? away : 0;
        }

        /// <summary>True if the newest backup is missing, older than <see cref="BackupEvery"/>, or from the future (the
        /// clock was set back: waiting for it to catch up could mean no backups for months).</summary>
        public bool RotationDue()
        {
            string b1 = BackupPath(1);
            if (!File.Exists(b1)) return true;
            var age = UtcNow() - File.GetLastWriteTimeUtc(b1);
            return age >= BackupEvery || age < -BackupEvery;
        }

        /// <summary>bak2→bak3, bak1→bak2, save.json→bak1 (copy, so save.json stays until the new one replaces it).</summary>
        public void Rotate()
        {
            if (!File.Exists(MainPath)) return;
            for (int i = BackupCount - 1; i >= 1; i--)
            {
                string from = BackupPath(i), to = BackupPath(i + 1);
                if (!File.Exists(from)) continue;
                if (File.Exists(to)) File.Delete(to);
                File.Move(from, to);
            }
            string b1 = BackupPath(1);
            File.Copy(MainPath, b1, true);
            File.SetLastWriteTimeUtc(b1, UtcNow());
            if (File.Exists(LegacyBackupPath)) File.Delete(LegacyBackupPath); // superseded by the rotation
        }

        /// <summary>Remove every save file (data reset).</summary>
        /// <param name="keepCopy">Leave the current save behind as <see cref="BeforeResetPath"/>.</param>
        public void DeleteAll(bool keepCopy = false)
        {
            if (keepCopy)
            {
                try { if (File.Exists(MainPath)) File.Copy(MainPath, BeforeResetPath, true); }
                catch (Exception e) { Warn("save: no copy from before the reset: " + e.Message); }
            }
            var all = new string[BackupCount + 4];
            Candidates().CopyTo(all, 0);
            all[BackupCount + 3] = CorruptPath;
            foreach (var p in all)
            {
                try { if (File.Exists(p)) File.Delete(p); }
                catch (Exception e) { Warn("save: delete failed for " + Path.GetFileName(p) + ": " + e.Message); }
            }
        }
    }

    /// <summary>
    /// Writes saves on one background thread (PLAT-03: flushing to a busy disk took the main thread along, every 20 s and at
    /// every loss of focus). Only the newest request matters: a newer one replaces one that is still waiting.
    /// </summary>
    public sealed class SaveWriter
    {
        private readonly SaveFiles _files;
        private readonly object _disk = new object(); // held while files are touched
        private readonly AutoResetEvent _wake = new AutoResetEvent(false);
        private string _pending;
        private Thread _thread;

        /// <summary>Writes that failed since the last good one.</summary>
        public int FailuresInARow { get { return _failures; } }
        private volatile int _failures;

        public SaveWriter(SaveFiles files) { _files = files; }

        public void Request(string text)
        {
            Interlocked.Exchange(ref _pending, text);
            if (_thread == null) { _thread = new Thread(Loop) { IsBackground = true, Name = "save" }; _thread.Start(); }
            _wake.Set();
        }

        /// <summary>The latest request is on disk when this returns true; false if the disk was still busy with the one
        /// before after <paramref name="timeoutMs"/>, or the write failed.</summary>
        public bool Flush(int timeoutMs)
        {
            if (!Monitor.TryEnter(_disk, timeoutMs)) return false;
            try { WritePending(); return _failures == 0; }
            finally { Monitor.Exit(_disk); }
        }

        /// <summary>Forget what is waiting and remove every save file.</summary>
        public void DeleteAll(bool keepCopy = false)
        {
            lock (_disk) { Interlocked.Exchange(ref _pending, null); _files.DeleteAll(keepCopy); }
        }

        private void Loop()
        {
            while (true) { _wake.WaitOne(); lock (_disk) WritePending(); }
        }

        private void WritePending()
        {
            string text = Interlocked.Exchange(ref _pending, null);
            if (text == null) return;
            _failures = _files.Write(text) ? 0 : _failures + 1;
        }
    }
}
