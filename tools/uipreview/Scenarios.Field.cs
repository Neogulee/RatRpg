using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

// The fight on short strips and at big zooms (UI-37, 12-26): nothing that fights, and no number over it, may lie behind
// the dock. Plus the small things on the strip that only show when measured: hp bars, outlines, the rim, the dock's cells.
public static partial class PreviewProgram
{
    private static readonly string[] Pictured = { "1000wave4", "1000boss4", "1280boss4", "1280wave6", "1920boss6" };

    private static void FieldOnShortStrips()
    {
        var g = G;
        var ui = FakeRuntime.All<UiRoot>().First();
        int stageBefore = g.S.Stage, zoomBefore = BattleView.WorldZoom, heightBefore = Screen.height;
        double frenzyBefore = g.FrenzyTimer;
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        g.CartVisibleTimer = 0; g.PupVisibleTimer = 0; g.FrenzyTimer = 0;
        Screen.height = 300;
        var wrong = new List<string>(); // all of them in one go: every picture is taken before the check speaks up
        long id = 900000000;
        Runner.enabled = false; // the fight stands still: these enemies are ours
        try
        {
            foreach (int w in new[] { 1000, 1280, 1920 })
                foreach (int zoom in new[] { BattleView.DefaultZoom, 5, 6 })
                {
                    Screen.width = w;
                    BattleView.WorldZoom = zoom;
                    foreach (string scene in new[] { "wave", "boss", "giant" })
                    {
                        int zone = scene == "wave" ? 3 : scene == "boss" ? BiomeDef.ZonesPerBiome : Enumerable.Range(1, 200).First(z => EliteDef.ForZone(z) == EliteAffix.Giant);
                        g.S.Stage = scene == "wave" ? (zone - 1) * Balance.StagesPerZone + 4 : zone * Balance.StagesPerZone;
                        g.ResetCombat(); g.TransitionTimer = 0;
                        for (int k = 0; k < 400 && g.Enemies.Count == 0; k++) { g.Tick(0.05); g.Events.Clear(); }
                        var model = g.Enemies[0];
                        g.Enemies.Clear();
                        FakeRuntime.Run(0.6f); // whoever stood there is gone
                        ClearNotices();
                        foreach (var h in g.Heroes) h.Hp = h.MaxHp;
                        if (scene != "wave") { model.Hp = model.MaxHp * 0.45; model.SlamTimer = 99; g.Enemies.Add(model); FakeRuntime.Run(0.1f); }
                        for (int k = 0; k < (scene == "wave" ? 4 : 2); k++)
                            g.Enemies.Add(new Unit { Key = "slug", SpriteKey = "slug", IsMinion = true, Hp = 40 + 15 * k, MaxHp = 100, Interval = 9, Cooldown = 9, SpawnId = ++id });
                        FakeRuntime.Run(0.8f); // they hop down into place
                        string when = w + " px, zoom " + zoom + ", " + scene;
                        CheckField(when, wrong);
                        // a late-game blow on each: the widest number there is, printed big
                        foreach (var u in g.Enemies) Fire(new GameEvent { Type = GameEventType.HeroAttack, A = 0, V = 8.88e44, S = u.SpawnId.ToString() });
                        FakeRuntime.Run(0.05f);
                        CheckField(when + ", hit", wrong);
                        FakeRuntime.Run(0.1f);
                        if (Pictured.Contains(w + scene + zoom)) Shot("desk_clear_" + w + "_field_" + scene + "_x" + zoom);
                        FakeRuntime.Run(1f);
                    }
                }
        }
        finally
        {
            g.Enemies.Clear();
            Runner.enabled = true;
            BattleView.WorldZoom = zoomBefore;
        }
        Screen.width = 1920; Screen.height = heightBefore;
        g.FrenzyTimer = frenzyBefore;
        g.S.Stage = stageBefore; g.ResetCombat();
        FakeRuntime.Run(0.4f);
        ClearNotices();
        if (wrong.Count > 0) throw new Exception("field: " + wrong.Count + " wrong\n  " + string.Join("\n  ", wrong));
    }

    /// <summary>Screen rectangle of a fighter's named piece.</summary>
    private static Rect Part(RectTransform root, string name)
    {
        return ScreenRect(FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == name && i.transform.parent == root).rectTransform);
    }

    private static void CheckField(string when, List<string> wrong)
    {
        var battle = FakeRuntime.All<BattleView>().First();
        var strip = ScreenRect((RectTransform)battle.transform);
        float dock = ScreenRect(Shown("DockArt").First()).x;
        when += " (drawn at " + battle.ZoomInUse + ")";
        foreach (var root in Shown("Enemy"))
        {
            var art = Part(root, "Sprite");
            if (art.x + art.width > dock + 0.5f) wrong.Add(when + ": an enemy lies " + (art.x + art.width - dock).ToString("0") + " px behind the dock");
        }
        foreach (var t in FakeRuntime.All<UnityEngine.UI.Text>().Where(t => t.gameObject.name == "Float" && t.color.a > 0.05f))
        {
            var r = ScreenRect(t.rectTransform);
            float right = r.x + r.width / 2 + FakeRuntime.TextWidth(t) * t.rectTransform.localScale.x * battle.Zoom / 2;
            if (right > dock + 1.5f) wrong.Add(when + ": the number " + t.text + " runs " + (right - dock).ToString("0") + " px behind the dock");
        }
        // making room must not push the party off the other end, nor under the enemies
        float front = 0, first = float.MaxValue;
        foreach (var hero in FakeRuntime.All<RectTransform>().Where(r => r.gameObject.activeInHierarchy && r.gameObject.name.StartsWith("Hero_")))
        {
            var bar = Part(hero, "HpBg");
            if (bar.x < strip.x) wrong.Add(when + ": " + hero.gameObject.name + " stands off the strip");
            front = Math.Max(front, bar.x + bar.width);
        }
        foreach (var root in Shown("Enemy")) { var b = Part(root, "HpBg"); first = Math.Min(first, b.x); }
        if (first < front + 2) wrong.Add(when + ": the party's and the enemies' hp bars run together (" + front + ", " + first + ")");
        if (battle.SignRect == null || ScreenRect(battle.SignRect).x < strip.x - 0.5f) wrong.Add(when + ": the signpost leaves the strip");
    }
}
