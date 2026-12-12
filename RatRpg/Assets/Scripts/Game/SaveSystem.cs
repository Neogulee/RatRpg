using System;
using System.IO;
using RatRpg.Core;
using UnityEngine;

namespace RatRpg.Unity
{
    public static class SaveSystem
    {
        private static string Dir { get { return Application.persistentDataPath; } }
        private static string MainPath { get { return Path.Combine(Dir, "save.json"); } }
        private static string BackupPath { get { return Path.Combine(Dir, "save.bak.json"); } }

        public static double NowUnix() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0; }

        public static GameState Load()
        {
            foreach (var p in new[] { MainPath, BackupPath })
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    var s = SaveCodec.Deserialize(File.ReadAllText(p));
                    if (s != null) return s;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Save load failed for " + p + ": " + e.Message);
                }
            }
            return null;
        }

        public static void Save(Game g)
        {
            try
            {
                g.SyncRngToState();
                g.S.LastSaveUnix = NowUnix();
                string json = SaveCodec.Serialize(g.S);
                Directory.CreateDirectory(Dir);
                string tmp = MainPath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(MainPath)) File.Copy(MainPath, BackupPath, true);
                if (File.Exists(MainPath)) File.Delete(MainPath);
                File.Move(tmp, MainPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save failed: " + e.Message);
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(MainPath)) File.Delete(MainPath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
            }
            catch (Exception e) { Debug.LogWarning("Delete failed: " + e.Message); }
        }
    }
}
