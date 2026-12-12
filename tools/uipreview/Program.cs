using System;
using System.IO;
using System.Linq;
using System.Reflection;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

/// <summary>Scripted UI session: boots the game, plays, clicks through every tab, and saves draw lists.</summary>
public static class PreviewProgram
{
    private static string _out;
    private static int _shots;

    public static int Main(string[] args)
    {
        _out = args.Length > 0 ? args[0] : "preview_out";
        Directory.CreateDirectory(_out);
        if (Directory.Exists(FakeRuntime.DataPath)) Directory.Delete(FakeRuntime.DataPath, true);
        Directory.CreateDirectory(FakeRuntime.DataPath);
        Screen.width = 1600; Screen.height = 300;

        // what Unity does at startup
        typeof(Bootstrap).GetMethod("Init", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        FakeRuntime.Run(3);
        Shot("01_first_seconds");

        var runner = UnityEngine.Object.FindAnyObjectByType<GameRunner>();
        var g = runner.Game;
        // play ~25 minutes quickly (the UI keeps running every few seconds of game time)
        for (int minute = 0; minute < 25; minute++)
        {
            for (int i = 0; i < 1200; i++) { g.Tick(0.05); }
            g.Events.Clear();
            AutoPlayer.SpendGold(g);
            FakeRuntime.Run(0.5f);
        }
        FakeRuntime.Run(2);
        Shot("02_party_after_25min");

        string[] tabs = { "tab_gear", "tab_village", "tab_migrate", "tab_records", "tab_settings" };
        for (int i = 0; i < tabs.Length; i++)
        {
            FakeRuntime.Click(Loc.Get(tabs[i]));
            FakeRuntime.Run(0.5f);
            Shot("0" + (3 + i) + "_" + tabs[i]);
        }

        // gear tab with an item selected
        FakeRuntime.Click(Loc.Get("tab_gear"));
        FakeRuntime.Run(0.3f);
        var stashItem = FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.name == "Item");
        if (stashItem != null) { stashItem.onClick.Invoke(); FakeRuntime.Run(0.3f); Shot("08_gear_selected"); }

        // migrate, then show the confirmation popup
        while (!g.CanPrestige()) { for (int i = 0; i < 1200; i++) g.Tick(0.05); g.Events.Clear(); AutoPlayer.SpendGold(g); if (g.S.PlayTime > 4 * 3600) break; }
        FakeRuntime.Click(Loc.Get("tab_migrate"));
        FakeRuntime.Run(0.5f);
        FakeRuntime.Click(Loc.F("migrate_btn", NumberFormat.Short(g.PendingAcorns())).Split('(')[0].Trim());
        FakeRuntime.Run(0.3f);
        Shot("09_migrate_popup");
        FakeRuntime.Click(Loc.Get("ok"));
        FakeRuntime.Run(2);
        Shot("10_after_migration");

        // English + large window
        FakeRuntime.Click(Loc.Get("tab_settings"));
        FakeRuntime.Run(0.3f);
        FakeRuntime.Click(Loc.Get("set_language"));
        FakeRuntime.Run(0.5f);
        FakeRuntime.Click("Party");
        FakeRuntime.Run(0.5f);
        Shot("11_english_party");
        Screen.width = 1280; Screen.height = 640;
        FakeRuntime.Run(1);
        Shot("12_large_window");
        Screen.width = 1000; Screen.height = 280;
        FakeRuntime.Run(1);
        Shot("13_compact_window");

        // offline popup on next launch
        Console.WriteLine($"[preview] {_shots} shots, {FakeRuntime.Exceptions.Count} exceptions, {Debug.Errors.Count} logged errors, sfx plays {AudioSource.Plays}");
        return FakeRuntime.Exceptions.Count + Debug.Errors.Count == 0 ? 0 : 1;
    }

    private static void Shot(string name)
    {
        File.WriteAllText(Path.Combine(_out, name + ".json"), FakeRuntime.DrawList());
        _shots++;
    }
}
