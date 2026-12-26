using System;
using System.IO;
using RatRpg.Core;
using RatRpg.Unity;

namespace RatRpg.Sim
{
    // PLAT-23: a file that parses but is no save ("{}") must not start a new game over the backups, and a save written by
    // a newer build is left exactly as it is.
    public static class SaveGuardTests
    {
        private static void InTemp(Action<SaveFiles, string> body)
        {
            string dir = Path.Combine(Path.GetTempPath(), "ratrpg-guard-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try { body(new SaveFiles(dir), dir); }
            finally { Directory.Delete(dir, true); }
        }

        private static string Json(double gold)
        {
            var g = Game.NewGame(1); g.S.Gold = gold; g.SyncRngToState();
            return SaveCodec.Serialize(g.S);
        }
        private static string Newer(double gold) { return Json(gold).Replace("{\"v\":" + GameState.CurrentVersion + ",", "{\"v\":" + (GameState.CurrentVersion + 1) + ",\"future\":[1],"); }

        /// <summary>What SaveSystem.Load does.</summary>
        private static GameState Load(SaveFiles f, out SaveFiles.LoadResult r)
        {
            GameState st = null;
            r = f.Load(text => { st = SaveCodec.Inspect(text) == SaveKind.Ok ? SaveCodec.Deserialize(text) : null; return st != null; },
                text => SaveCodec.Inspect(text) == SaveKind.Newer, "v" + GameState.CurrentVersion);
            return r == null ? null : st;
        }

        [Test] public static void Inspect_TellsASaveFromSomethingElse()
        {
            A.Eq(SaveKind.Ok, SaveCodec.Inspect(Json(5)));
            A.Eq(SaveKind.Ok, SaveCodec.Inspect("{\"stage\":3,\"gold\":1,\"heroes\":[1,0,0,0]}"), "the least an old save has");
            A.Eq(SaveKind.Newer, SaveCodec.Inspect(Newer(5)));
            foreach (var t in new[] { null, "", "{}", "[]", "null", "{broken", "{\"Stage\":\"x\"}", "{\"stage\":\"x\",\"gold\":1,\"heroes\":[1]}", "{\"v\":4}", "{\"v\":9999}", "{\"stage\":3,\"gold\":1,\"heroes\":[]}" })
                A.Eq(SaveKind.Damaged, SaveCodec.Inspect(t), "<" + t + ">");
        }

        [Test] public static void ShareLine_OfNoSaveOrANewerOne_IsRefused()
        {
            A.True(SaveCodec.FromShareString(Kit.Share("{}")) == null, "{}");
            // taken in, it would be saved with the newer number and refused at the next start
            A.True(SaveCodec.FromShareString(Kit.Share(Newer(5))) == null, "newer");
            A.Eq(5.0, SaveCodec.FromShareString(Kit.Share(Json(5))).Gold);
        }

        [Test] public static void EmptyObjectInTheSaveFile_FallsBackToTheBackup()
        {
            InTemp((f, dir) =>
            {
                File.WriteAllText(f.MainPath, "{}");
                File.WriteAllText(f.BackupPath(1), Json(77));
                SaveFiles.LoadResult r;
                var st = Load(f, out r);
                A.True(st != null && r.Recovered && r.MainWasCorrupt, "the backup is used");
                A.Eq(77.0, st.Gold);
                A.Eq("{}", File.ReadAllText(f.CorruptPath));
            });
        }

        [Test] public static void NewerSave_IsReported_EvenWhenNothingElseIsReadable()
        {
            InTemp((f, dir) =>
            {
                A.True(!f.NewerKept);
                File.WriteAllText(f.MainPath, Newer(1000));
                SaveFiles.LoadResult r;
                A.True(Load(f, out r) == null && r == null, "a new game");
                A.True(f.NewerKept, "and the player can be told why");
                A.True(f.Write(Json(5)));
                Load(f, out r);
                A.True(f.NewerKept && r.NewerKept, "still so at the next start");
            });
            InTemp((f, dir) =>
            {
                File.WriteAllText(f.MainPath, Json(5));
                SaveFiles.LoadResult r; Load(f, out r);
                A.True(!f.NewerKept);
            });
        }

        [Test] public static void NewerSave_IsLeftAlone_AndTheOldBuildKeepsItsOwn()
        {
            InTemp((f, dir) =>
            {
                string main = Path.Combine(dir, "save.json"), bak = Path.Combine(dir, "save.bak1.json");
                File.WriteAllText(main, Newer(1000));
                File.WriteAllText(bak, Json(77)); // from before the update
                SaveFiles.LoadResult r;
                var st = Load(f, out r);
                A.True(r.NewerKept && r.Recovered, "goes on from the newest save it can read");
                A.Eq(77.0, st.Gold);
                var now = DateTime.UtcNow;
                for (int i = 0; i < 5; i++) { f.UtcNow = () => now; A.True(f.Write(Json(100 + i))); now = now.AddHours(1); }
                A.Eq(Newer(1000), File.ReadAllText(main), "the newer save, byte for byte");
                A.Eq(Json(77), File.ReadAllText(bak), "its backups too");
                // the old build again: its own progress is still there
                st = Load(new SaveFiles(dir), out r);
                A.Eq(104.0, st.Gold); A.True(r.NewerKept && !r.Recovered);
                // a data reset removes only its own files
                var again = new SaveFiles(dir); Load(again, out r); again.DeleteAll();
                A.True(File.Exists(main) && File.Exists(bak) && Directory.GetFiles(dir).Length == 2, "files left: " + string.Join(",", Directory.GetFiles(dir)));
            });
        }

        [Test] public static void NewerSave_WithNothingElse_StartsFreshBesideIt()
        {
            InTemp((f, dir) =>
            {
                File.WriteAllText(f.MainPath, Newer(1000));
                SaveFiles.LoadResult r;
                A.True(Load(f, out r) == null && r == null, "nothing this build can read");
                A.True(f.Write(Json(3)));
                A.Eq(Newer(1000), File.ReadAllText(Path.Combine(dir, "save.json")));
                A.Eq(3.0, Load(new SaveFiles(dir), out r).Gold);
            });
        }

        [Test] public static void NewerBackup_BehindABrokenSave_IsNotRotatedAway()
        {
            InTemp((f, dir) =>
            {
                File.WriteAllText(f.MainPath, "{}");
                File.WriteAllText(f.BackupPath(1), Newer(1000));
                File.WriteAllText(f.BackupPath(2), Json(77));
                string bak1 = f.BackupPath(1);
                SaveFiles.LoadResult r;
                A.Eq(77.0, Load(f, out r).Gold);
                A.True(f.Write(Json(78)));
                A.Eq(Newer(1000), File.ReadAllText(bak1));
            });
        }
    }
}
