using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

// What a playtest screenshot showed on 12-25 (a late save on a 1312 px strip): the skill notice, the damage numbers, and
// the ground marching past. Each is staged here on purpose, pictured, and measured.
public static partial class PreviewProgram
{
    private static void Want(bool ok, string what) { if (!ok) throw new Exception("strip: " + what); }

    private static Rect ScreenRect(RectTransform rt)
    {
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
    }

    private static bool Cross(Rect a, Rect b, float slack = 0.6f)
    {
        return Math.Min(a.x + a.width, b.x + b.width) - Math.Max(a.x, b.x) > slack && Math.Min(a.y + a.height, b.y + b.height) - Math.Max(a.y, b.y) > slack;
    }

    private static List<RectTransform> Shown(params string[] names)
    {
        return FakeRuntime.All<RectTransform>().Where(r => names.Contains(r.gameObject.name)).ToList();
    }

    private static void StripMoments()
    {
        var g = G;
        var ui = FakeRuntime.All<UiRoot>().First();
        int stageBefore = g.S.Stage;
        string langBefore = Loc.Lang;
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        MarchTogether();
        MenuStandsOnItsOwn();
        FrameGarbage();
        Screen.width = 1312; Screen.height = 1032;
        foreach (string lang in new[] { "ko", "en" })
        {
            Loc.Lang = lang;
            SkillNotice(lang);
        }
        Loc.Lang = langBefore;
        DamageNumbers();
        g.S.Stage = stageBefore; g.ResetCombat();
        ClearNotices();
        FakeRuntime.Run(0.4f);
    }

    /// <summary>Everything that belongs to the ground moves as far as the ground (playtest 12-22: trees and rocks stood still).</summary>
    private static void MarchTogether()
    {
        var g = G;
        Screen.width = 1920; Screen.height = 1032;
        g.S.Stage = 4; g.ResetCombat();
        g.TransitionTimer = 0;
        FakeRuntime.Run(0.5f);
        Func<string, RectTransform> layer = n => FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == n);
        // nothing that grows or lies on the ground may be outside the sliding layer
        foreach (var im in FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Prop" && i.sprite != null))
        {
            string s = im.sprite.name;
            if (s.Contains("deco_") || s.Contains("tree") || s.Contains("bush")) Want(im.transform.parent.gameObject.name == "Scenery", s + " is fixed to the screen, not to the ground");
        }
        var follow = new[] { layer("GroundEdgeLayer"), layer("GroundTiles"), layer("Scenery") };
        var snail = FakeRuntime.All<RectTransform>().FirstOrDefault(r => r.gameObject.name == "Critter_snail");
        float zoom = FakeRuntime.All<BattleView>().First().Zoom, art = 3f * zoom;
        var moved = new float[follow.Length];
        var last = follow.Select(r => r.anchoredPosition.x).ToArray();
        float snailBefore = snail != null ? snail.anchoredPosition.x : 0, snailMoved = 0;
        for (int k = 0; k < 60; k++) // two seconds: every layer wraps round at least once
        {
            g.TransitionTimer = Balance.StageTransitionTime;
            FakeRuntime.Run(1f / 30f);
            for (int i = 0; i < follow.Length; i++)
            {
                float d = last[i] - follow[i].anchoredPosition.x;
                last[i] = follow[i].anchoredPosition.x;
                float turn = 16 * art; // every layer's pattern repeats in whole ground tiles of 16 art pixels
                d = ((d % turn) + turn) % turn;
                if (d > turn - 0.05f) d = 0;
                moved[i] += d;
            }
            if (snail != null) { float d = snailBefore - snail.anchoredPosition.x; snailBefore = snail.anchoredPosition.x; if (d > -50) snailMoved += d; }
        }
        Want(moved[0] > 60 * art, "the ground did not march (" + moved[0] + ")");
        for (int i = 1; i < moved.Length; i++) Want(Math.Abs(moved[i] - moved[0]) < 0.01f, follow[i].gameObject.name + " moved " + moved[i] + ", the ground " + moved[0]);
        if (snail != null) Want(Math.Abs(snailMoved * zoom - moved[0]) < 8 * art, "the snail moved " + snailMoved * zoom + ", the ground under it " + moved[0]);
        g.TransitionTimer = 0;
    }

    /// <summary>
    /// A menu the user never moved opens beside the strip while there is room; once open it stands on the screen: the strip
    /// is dragged up, down and under it without moving or resizing it (user 12-26), and a dropped menu stays where it was put.
    /// </summary>
    private static void MenuStandsOnItsOwn()
    {
        float k = UiRoot.TextScales[1], W = 1920 / k, H = 1032 / k, strip = UiRoot.BattleH / k;
        foreach (float at in new[] { 0f, 150f, 366f, 732f }) // strip's bottom edge in px: docked, floating, no room on either side, at the top
        {
            float s0 = at / k, s1 = s0 + strip;
            var m = UiRoot.MenuHome(W, H, s0, s1);
            string when = "menu opened with the strip at " + at;
            Want(m.y >= 0 && m.y + m.height <= H, when + " leaves the screen: " + m);
            if (H - s1 - 12 >= UiRoot.MenuMinH || s0 - 12 >= UiRoot.MenuMinH) Want(m.y >= s1 || m.y + m.height <= s0, when + " lies on the strip: " + m);
        }

        string[] keys = { "strip_edge", "strip_y", "strip_margin_l", "strip_margin_r", "menu_dropped", "menu_left", "menu_top" };
        foreach (var key in keys) PlayerPrefs.DeleteKey(key);
        var ui = FakeRuntime.All<UiRoot>().First();
        bool runnerClear = ui.Runner.Transparent;
        ui.Runner.Transparent = true;
        Screen.width = 1920; Screen.height = 1032;
        FakeRuntime.Run(0.4f);
        ui = FakeRuntime.All<UiRoot>().First();
        Want(ui.Runner.FullCanvas, "no full canvas to drag the strip in");
        Func<Rect> menu = () => ScreenRect(FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Menu"));
        Func<Rect> battle = () => ScreenRect((RectTransform)FakeRuntime.All<BattleView>().First().transform);
        Func<Rect, Rect, bool> same = (a, b) => Math.Abs(a.x - b.x) < 0.01f && Math.Abs(a.y - b.y) < 0.01f && Math.Abs(a.width - b.width) < 0.01f && Math.Abs(a.height - b.height) < 0.01f;
        Action<string> dragStripAbout = what =>
        {
            var m0 = menu(); var b0 = battle();
            var handle = FakeRuntime.All<WindowDragHandle>().First();
            WindowTools.SimulatedCursorX = 900; WindowTools.SimulatedCursorY = 1000;
            handle.OnPointerDown(null);
            bool crossed = false;
            for (int up = 50; up <= 700; up += 50)
            {
                WindowTools.SimulatedCursorY = 1000 - up;
                handle.OnDrag(null);
                FakeRuntime.Run(1f / 30f);
                Want(same(menu(), m0), what + ": the menu moved with the strip " + up + " px up: " + m0 + " -> " + menu());
                crossed |= Cross(menu(), battle());
            }
            WindowTools.SimulatedCursorY = 1000 - 350;
            handle.OnDrag(null);
            handle.OnPointerUp(null);
            FakeRuntime.Run(0.2f);
            Want(crossed && Math.Abs(battle().y - b0.y - 350) < 1.5f, what + ": the strip was not dragged under the menu, it is at " + battle());
            Want(same(menu(), m0), what + ": the menu moved when the strip was let go: " + m0 + " -> " + menu());
        };
        Action dockStrip = () => { foreach (var key in keys.Take(4)) PlayerPrefs.DeleteKey(key); FakeRuntime.Run(0.2f); };

        ui.SetPanelOpen(true, 2);
        FakeRuntime.Run(0.2f);
        Want(!Cross(menu(), battle()), "a menu opens over the strip: " + menu() + " / " + battle());
        dragStripAbout("a menu where it opened");
        Shot("desk_clear_1920_strip_under_menu");
        dockStrip();

        // dropped by the user: it may lie on the strip, and is there again after closing, wherever the strip went meanwhile
        var bar = FakeRuntime.All<MenuDrag>().First();
        var home = menu();
        bar.OnPointerDown(null);
        bar.OnDrag(new UnityEngine.EventSystems.PointerEventData(null) { delta = new Vector2(-150, -200) });
        FakeRuntime.Run(0.1f);
        var dropped = menu();
        Want(Math.Abs(dropped.x - (home.x - 150)) < 1.5f && Math.Abs(dropped.y - (home.y - 200)) < 1.5f, "the menu does not follow its title bar onto the strip: " + home + " -> " + dropped);
        dragStripAbout("a dropped menu");
        ui.SetPanelOpen(false, -1);
        FakeRuntime.Run(0.1f);
        dockStrip();
        ui.SetPanelOpen(true, 2);
        FakeRuntime.Run(0.1f);
        var again = menu();
        Want(Math.Abs(again.x - dropped.x) < 1.5f && Math.Abs(again.y - dropped.y) < 1.5f && Math.Abs(again.height - dropped.height) < 1.5f, "a dropped menu came back elsewhere: " + dropped + " -> " + again);

        ui.SetPanelOpen(false, -1);
        foreach (var key in keys) PlayerPrefs.DeleteKey(key);
        ui.Runner.Transparent = runnerClear;
        FakeRuntime.Run(0.3f);
    }

    /// <summary>A quiet fight must not leave much garbage a frame (12-25: 1.7 KB, a collection every few minutes for a game that sits there all day).</summary>
    private static void FrameGarbage()
    {
        G.TransitionTimer = 0;
        FakeRuntime.Run(1f);
        var battle = FakeRuntime.All<BattleView>().First();
        var update = (Action)Delegate.CreateDelegate(typeof(Action), battle, typeof(BattleView).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance));
        update();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 300; i++) update();
        double each = (GC.GetAllocatedBytesForCurrentThread() - before) / 300.0;
        Console.WriteLine("[preview] garbage per BattleView.Update: " + each.ToString("0") + " B");
        Want(each < 900, "BattleView.Update leaves " + each.ToString("0") + " bytes a frame");
    }

    private static void SkillNotice(string lang)
    {
        var g = G;
        var ui = FakeRuntime.All<UiRoot>().First();
        g.S.Stage = 4; g.ResetCombat();
        g.FrenzyTimer = 0;
        g.CartVisibleTimer = 0; g.CartTimer = Balance.CartIntervalMax; g.RareTimer = 600; // nothing passes through by chance (the cart rolls in front of everything)
        ClearNotices();
        FakeRuntime.Run(3f); // an earlier remark goes away
        // the fight stands still from here: only the notices staged below may come (CI seed 24576: the party's 1000th kill,
        // an achievement line, fell into this half second). Whatever still waits its turn goes first.
        Runner.enabled = false;
        for (int calm = 0, k = 0; calm < 3 && k < 60; k++) { calm = Shown("Toast").Count == 0 ? calm + 1 : 0; ClearNotices(); FakeRuntime.Run(0.1f); }
        // the late-game look of the screenshot
        g.S.SkillActive[0] = Balance.SkillDuration[0];
        Fire(new GameEvent { Type = GameEventType.SkillUsed, A = 0, V = Balance.SkillDuration[0] });
        FakeRuntime.Run(0.5f);
        Shot("desk_clear_1312_skill_" + lang);
        Want(Shown("Toast").Count == 0, "a skill still writes a line in the corner");
        var first = CheckSkillBubble(lang + " horn");
        // the other skill, a lone notice and then a full column of them: no box changes size with their number
        g.S.SkillActive[0] = 0;
        Fire(new GameEvent { Type = GameEventType.SkillUsed, A = 1, V = Balance.SkillDuration[1] });
        g.FrenzyTimer = 20;
        ui.Toast(Loc.F("skill_unlocked_icon", Loc.Get("skill_1")), 9f);
        FakeRuntime.Run(2.9f);
        var second = CheckSkillBubble(lang + " cheese");
        Want(Math.Abs(first.width - second.width) < 0.01f && Math.Abs(first.height - second.height) < 0.01f, "the skill bubble changes size: " + first.width + "x" + first.height + " -> " + second.width + "x" + second.height);
        float lone = CheckPills(lang + " one notice");
        Shot("desk_clear_1312_skill_notice_" + lang);
        ui.Toast(Loc.Get("push_off"), 9f); ui.Toast(Loc.Get("tab_party"), 9f);
        FakeRuntime.Run(1.0f);
        Want(Math.Abs(CheckPills(lang + " more notices") - lone) < 0.01f, "a notice's height depends on how many there are");
        CheckSkillBubble(lang + " with a full column");
        Shot("desk_clear_1312_skill_full_" + lang);
        g.FrenzyTimer = 0; g.S.SkillActive[1] = 0;
        ClearNotices();
        FakeRuntime.Run(3f);
        Runner.enabled = true;
        Want(Shown("SkillBubble").Count == 0, "the skill bubble stays");
    }

    private static Rect CheckSkillBubble(string when)
    {
        var bubble = Shown("SkillBubble").FirstOrDefault();
        Want(bubble != null, when + ": no bubble over the skill icon");
        var r = ScreenRect(bubble);
        var t = bubble.GetComponentInChildren<UnityEngine.UI.Text>();
        Want(FakeRuntime.TextWidth(t) <= r.width - 10 && r.width < FakeRuntime.TextWidth(t) + 60, when + ": the bubble does not fit its words (" + FakeRuntime.TextWidth(t) + " in " + r.width + ")");
        foreach (var o in Shown("Skill0", "Skill1", "Push", "Toast", "Bubble", "GoalRing", "BossBar", "DockArt")) Want(!Cross(r, ScreenRect(o)), when + ": the skill bubble covers " + o.gameObject.name + " " + r + " / " + ScreenRect(o));
        var strip = ScreenRect((RectTransform)FakeRuntime.All<BattleView>().First().transform);
        Want(r.x >= strip.x && r.x + r.width <= strip.x + strip.width && r.y + r.height <= strip.y + strip.height, when + ": the skill bubble leaves the strip");
        return r;
    }

    /// <summary>Notices are as big as their words (Unity stretched a lone one over the whole column) and cover nothing. Returns their height.</summary>
    private static float CheckPills(string when)
    {
        var pills = Shown("Toast");
        Want(pills.Count > 0, when + ": no notice");
        foreach (var p in pills)
        {
            var r = ScreenRect(p);
            var t = p.GetComponentInChildren<UnityEngine.UI.Text>();
            Want(r.width <= FakeRuntime.TextWidth(t) + 24 && r.height <= 32, when + ": a notice of " + r.width + "x" + r.height + " around " + FakeRuntime.TextWidth(t) + " px of words");
            foreach (var o in Shown("Skill0", "Skill1", "Push", "Bubble", "SkillBubble")) Want(!Cross(r, ScreenRect(o)), when + ": a notice covers " + o.gameObject.name);
        }
        return ScreenRect(pills[0]).height;
    }

    /// <summary>Four late-game heroes hitting three enemies many times a second: no number may cover another.</summary>
    private static void DamageNumbers()
    {
        var g = G;
        int zone = Enumerable.Range(1, Balance.FinalZone).First(z => BiomeDef.ForZone(z).Key == "catcastle");
        g.S.Stage = (zone - 1) * Balance.StagesPerZone + 4; g.ResetCombat();
        g.RareTimer = 600;
        for (int k = 0; k < 80 && g.Enemies.Count(u => u.Alive) < 3; k++) { foreach (var u in g.Enemies) u.Hp = u.MaxHp = 1e300; FakeRuntime.Run(0.1f); }
        var foes = g.Enemies.Where(u => u.Alive).ToList();
        Want(foes.Count >= 2, "no crowd to hit");
        double[] hits = { 1.19e22, 9.35e21, 3.56e21, 9.72e20, 7.13e21, 1.56e23 }; // the screenshot's sizes
        var rng = new System.Random(5);
        FakeRuntime.Run(1f);
        int most = 0;
        for (int k = 0; k < 75; k++)
        {
            foreach (var u in g.Enemies) { u.Hp = u.MaxHp = k % 25 < 12 ? 1e300 : 2e22; }
            foreach (var h in g.Heroes) if (h.Hp < h.MaxHp) h.Hp = h.MaxHp;
            for (int hero = 0; hero < 4; hero++)
                if (rng.Next(6) == 0) Fire(new GameEvent { Type = GameEventType.HeroAttack, A = hero, V = hits[rng.Next(hits.Length)], S = foes[rng.Next(foes.Count)].SpawnId.ToString() });
            FakeRuntime.Run(1f / 30f);
            var nums = FakeRuntime.All<UnityEngine.UI.Text>().Where(t => t.gameObject.name == "Float" && t.color.a > 0.02f).ToList();
            most = Math.Max(most, nums.Count);
            float zoom = FakeRuntime.All<BattleView>().First().Zoom;
            var boxes = nums.Select(t =>
            {
                var r = ScreenRect(t.rectTransform);
                float size = t.rectTransform.localScale.x * zoom, w = FakeRuntime.TextWidth(t) * size, h = 12f * size;
                return new Rect(r.x + r.width / 2 - w / 2, r.y + r.height / 2 - h / 2, w, h);
            }).ToList();
            for (int i = 0; i < boxes.Count; i++)
                for (int j = i + 1; j < boxes.Count; j++)
                    Want(!Cross(boxes[i], boxes[j]), "frame " + k + ": the numbers " + nums[i].text + " and " + nums[j].text + " cover each other");
            if (k == 40) Shot("desk_clear_1312_damage");
        }
        Want(most >= 3 && most <= 2 * foes.Count + 4, "numbers on screen at once: " + most);
    }
}
