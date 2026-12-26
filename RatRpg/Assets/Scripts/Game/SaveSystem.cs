using System;
using RatRpg.Core;
using UnityEngine;

namespace RatRpg.Unity
{
    public static class SaveSystem
    {
        private static SaveFiles _files;
        private static SaveFiles Files
        {
            get
            {
                if (_files == null) _files = new SaveFiles(Application.persistentDataPath) { Warn = m => Debug.LogWarning(m) };
                return _files;
            }
        }

        /// <summary>How the last <see cref="Load"/> went (null on first launch). Recovered = an older backup was used.</summary>
        public static SaveFiles.LoadResult LastLoad { get; private set; }

        /// <summary>A newer build's save is in the folder; this build left it alone and keeps its own files beside it.</summary>
        public static bool NewerKept { get { return Files.NewerKept; } }

        public static double NowUnix() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0; }

        /// <summary>Newest readable save: save.json, else the newest of the 3 rotating backups. Null on first launch.</summary>
        public static GameState Load()
        {
            GameState state = null;
            LastLoad = Files.Load(
                text => (state = SaveCodec.Inspect(text) == SaveKind.Ok ? SaveCodec.Deserialize(text) : null) != null,
                text => SaveCodec.Inspect(text) == SaveKind.Newer, "v" + GameState.CurrentVersion);
            if (LastLoad == null) return null;
            if (LastLoad.Recovered) Debug.LogWarning("Save recovered from " + System.IO.Path.GetFileName(LastLoad.Path));
            return state;
        }

        private static SaveWriter _writer;
        private static SaveWriter Writer { get { return _writer ?? (_writer = new SaveWriter(Files)); } }

        /// <summary>Snapshot the game now (0.1 ms) and write the file on a worker thread, so a busy disk cannot freeze the
        /// strip. <paramref name="now"/>: be on disk before returning (quitting, a loaded save).</summary>
        public static void Save(Game g, bool now = false)
        {
            try
            {
                g.SyncRngToState();
                g.S.LastSaveUnix = NowUnix();
                Writer.Request(SaveCodec.Serialize(g.S));
                if (now && !Writer.Flush(3000)) Debug.LogWarning("save: the disk did not answer within 3 s");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save failed: " + e.Message);
            }
        }

        /// <summary>Saves that failed since the last good one (0 = the disk is fine, or nothing was saved yet).</summary>
        public static int FailuresInARow { get { return _writer == null ? 0 : _writer.FailuresInARow; } }

        /// <summary>Save as a single copy-pasteable line (backup or moving to another PC).</summary>
        public static string Export(Game g)
        {
            g.SyncRngToState();
            g.S.LastSaveUnix = NowUnix();
            return SaveCodec.ToShareString(g.S);
        }

        /// <summary>Parse an exported line; returns null if it is not a valid save.</summary>
        public static GameState Import(string text)
        {
            try { return SaveCodec.FromShareString(text); }
            catch (Exception) { return null; }
        }

        /// <param name="keepCopy">Keep the save as save.before-reset.json (worth it once there is progress to lose).</param>
        public static void Delete(bool keepCopy = false) { Writer.DeleteAll(keepCopy); }
    }
}
