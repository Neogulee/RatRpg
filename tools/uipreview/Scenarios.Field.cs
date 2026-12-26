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
                    FakeRuntime.Run(0.2f);
                    CheckDockCells(w + " px, zoom " + zoom, wrong);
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
            RimsFollow(wrong); // the last picture's fighters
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

    /// <summary>The board's six buttons: big enough to hit, bigger with the building, apart, and pictures in whole steps.</summary>
    private static void CheckDockCells(string when, List<string> wrong)
    {
        float k = FakeRuntime.All<BattleView>().First().ZoomInUse;
        var cells = Enumerable.Range(0, PanelView.TabCount).Select(i => ScreenRect(Shown("DockTab" + i).First())).ToList();
        foreach (var c in cells) if (c.width < Math.Max(24, 8 * k) || c.height < Math.Max(24, 8 * k)) wrong.Add(when + ": a dock button of " + c.width + "x" + c.height + " on a building drawn at " + k);
        foreach (var b in Shown("Win0", "Win1", "Win2", "Skill0", "Skill1", "Push")) { var r = ScreenRect(b); if (r.width < 22 || r.height < 20) wrong.Add(when + ": " + b.gameObject.name + " is only " + R(r)); }
        for (int i = 0; i < cells.Count; i++)
        {
            for (int j = i + 1; j < cells.Count; j++) if (Cross(cells[i], cells[j], 0)) wrong.Add(when + ": dock buttons " + i + " and " + j + " overlap");
            var icon = Shown("Icon").First(r => r.parent.gameObject.name == "DockTab" + i);
            float step = ScreenRect(icon).width / icon.GetComponent<UnityEngine.UI.Image>().sprite.rect.width;
            if (step < 1 || Math.Abs(step - Math.Round(step)) > 0.01f) wrong.Add(when + ": dock picture " + i + " drawn " + step + "x");
        }
    }

    /// <summary>The see-through mode's light rims sit where their fighters are, and are not laid again while nothing changes (UI-31).</summary>
    private static void RimsFollow(List<string> wrong)
    {
        var f = BindingFlags.NonPublic | BindingFlags.Instance;
        var halos = FakeRuntime.All<SpriteHalo>().Where(h => h.gameObject.activeInHierarchy).ToList();
        if (halos.Count < 4) wrong.Add("only " + halos.Count + " rims on the strip");
        int laid = SpriteHalo.Laid, frames = 60;
        for (int k = 0; k < frames; k++)
        {
            FakeRuntime.Run(1f / 30f);
            foreach (var h in halos)
            {
                if (h == null || !h.gameObject.activeInHierarchy) continue;
                var src = (UnityEngine.UI.Image)typeof(SpriteHalo).GetField("_src", f).GetValue(h);
                var right = ((UnityEngine.UI.Image[])typeof(SpriteHalo).GetField("_rim", f).GetValue(h))[0];
                SpriteNow(h); // the order of updates within a frame is not ours: compare after its own turn
                if (right.sprite != src.sprite || Math.Abs(right.color.a - 0.3f * src.color.a) > 0.001f || right.rectTransform.localScale.x != src.rectTransform.localScale.x
                    || Math.Abs(right.rectTransform.anchoredPosition.y - src.rectTransform.anchoredPosition.y) > 0.001f || right.rectTransform.localEulerAngles.z != src.rectTransform.localEulerAngles.z)
                { wrong.Add("a rim does not follow " + (src.sprite != null ? src.sprite.name : "?")); return; }
            }
        }
        int each = SpriteHalo.Laid - laid;
        Console.WriteLine("[preview] rims laid: " + each + " in " + frames + " frames with " + halos.Count + " of them on the strip");
        if (each > halos.Count * frames / 4) wrong.Add("rims are laid again nearly every frame: " + each);
    }

    private static void SpriteNow(SpriteHalo h) { typeof(SpriteHalo).GetMethod("Sync", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(h, null); }
}
