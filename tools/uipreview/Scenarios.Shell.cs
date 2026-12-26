using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

// The shell around the strip (12-26): where tips go, what the keys do to a popup, notices on short strips and longer than
// a line, one gold figure on the whole screen, a late-game moment.
public static partial class PreviewProgram
{
    /// <summary>
    /// A new game's first minutes over a desktop (T10; the plain shot has a black sky): the three guide bubbles come one at a
    /// time, each beside the thing it is about, go when that was done, and a rebuilt screen (language, text size) keeps them (UI-26).
    /// </summary>
    private static void ShellStart()
    {
        var runner = UnityEngine.Object.FindAnyObjectByType<GameRunner>();
        var s = runner.Game.S;
        var ui = FakeRuntime.All<UiRoot>().First();
        Action<bool, string> want = (ok, what) => { if (!ok) throw new Exception("first minutes: " + what + " (step " + ui.GuideStep + ")"); };
        want(ui.GuideStep == 0, "a new game does not say where to spend the gold");
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920;
        FakeRuntime.Run(0.5f);
        want(ui.GuideStep == 0, "the bubble is lost when the screen is rebuilt");
        GuideAt("DockTab0");
        Shot("desk_clear_1920_first");
        int level = s.HeroLevels[0], best = s.BestStageEver;
        s.HeroLevels[0] = Math.Max(2, level);
        ui.SetPanelOpen(true, 0); FakeRuntime.Run(0.2f);
        want(ui.GuideStep < 0, "a bubble over the open menu");
        ui.SetPanelOpen(false, -1); FakeRuntime.Run(0.2f);
        want(ui.GuideStep == 1, "after the first training nothing points at the signpost");
        foreach (int w in new[] { 1920, 1000 })
        {
            Screen.width = w; FakeRuntime.Run(0.3f);
            GuideAt("GoalRing");
        }
        Shot("desk_clear_1000_guide_sign");
        Screen.width = 1920; FakeRuntime.Run(0.3f);
        Shot("desk_clear_1920_guide_sign");
        var sign = FakeRuntime.All<BattleView>().First().SignRect.gameObject.Components.OfType<TooltipSource>().First();
        sign.OnPointerEnter(null); FakeRuntime.Run(0.1f);
        want(ui.GuideStep != 1, "the bubble stays after the signpost was looked at");
        sign.OnPointerExit(null);
        s.BestStageEver = Math.Max(best, Balance.StagesPerZone + 1); // zone 2
        FakeRuntime.Run(0.2f);
        bool frameless = FakeRuntime.All<Dock>().First().WindowButtonsRect != null;
        want(ui.GuideStep == (frameless ? 2 : -1), "zone 2 does not tell how to move the strip and put it away");
        if (frameless)
        {
            GuideAt("Win0");
            Shot("desk_clear_1920_guide_move");
            typeof(UiRoot).GetField("_guideT", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(ui, 39.9f);
            FakeRuntime.Run(0.3f);
            want(ui.GuideStep < 0, "the last bubble never goes");
        }
        else throw new Exception("first minutes: the preview has no window buttons to point at");
        s.HeroLevels[0] = level; s.BestStageEver = best;
        FakeRuntime.ClearBackground = false;
        Screen.width = 1600;
        ui.SetTransparent(false);
        FakeRuntime.Run(0.3f);
    }

    /// <summary>The bubble is whole on the strip, close to its thing, and covers neither that nor a button.</summary>
    private static void GuideAt(string thing)
    {
        var bubble = Shown("Guide").FirstOrDefault();
        if (bubble == null) throw new Exception("guide: no bubble at " + thing);
        var r = ScreenRect(bubble); var t = ScreenRect(Shown(thing).First());
        var strip = ScreenRect((RectTransform)FakeRuntime.All<BattleView>().First().transform);
        if (r.x < strip.x || r.x + r.width > strip.x + strip.width || r.y + r.height > strip.y + strip.height) throw new Exception("guide: the bubble at " + thing + " leaves the strip: " + R(r));
        float dx = Math.Max(0, Math.Max(t.x - r.x - r.width, r.x - t.x - t.width)), dy = Math.Max(0, Math.Max(t.y - r.y - r.height, r.y - t.y - t.height));
        if (dx > 40 || dy > 40) throw new Exception("guide: the bubble stands " + dx + "," + dy + " px from " + thing);
        foreach (var o in Shown(thing, "Skill0", "Skill1", "Push", "DockTab0", "DockTab3", "Win0", "Win1", "Win2", "Toast")) if (Cross(r, ScreenRect(o))) throw new Exception("guide: the bubble at " + thing + " covers " + o.gameObject.name + " (" + R(r) + " / " + R(ScreenRect(o)) + ")");
    }

    private static void ShellScenarios()
    {
        var g = G;
        var ui = FakeRuntime.All<UiRoot>().First();
        int stageBefore = g.S.Stage;
        string langBefore = Loc.Lang;
        ui.SetPanelOpen(false, -1);
        ui.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1032;
        FakeRuntime.Run(0.3f);
        var wrong = new List<string>();
        Runner.enabled = false; // nothing of the fight's own may come between
        try
        {
            PopupHearsKeys(wrong);
            KeysOfTheStrip(wrong);
            TipsBesideCards(wrong);
            NoticesOnShortStrips(wrong);
            LateMoment(wrong);
        }
        finally { Runner.enabled = true; Loc.Lang = langBefore; }
        OneGoldFigure(wrong);
        FakeRuntime.All<UiRoot>().First().SetPanelOpen(false, -1);
        Screen.width = 1920; Screen.height = 1032;
        g.S.Stage = stageBefore; g.ResetCombat();
        ClearNotices();
        FakeRuntime.Run(0.4f);
        if (wrong.Count > 0) throw new Exception("shell: " + wrong.Count + " wrong\n  " + string.Join("\n  ", wrong.Take(40)));
    }

    private static void Key(string name, string with = null)
    {
        UnityEngine.InputSystem.Keyboard.Pressed.Add(name);
        if (with != null) UnityEngine.InputSystem.Keyboard.Pressed.Add(with);
        FakeRuntime.Run(0.04f);
        UnityEngine.InputSystem.Keyboard.Pressed.Clear();
        FakeRuntime.Run(0.1f);
    }

    private static string R(Rect r) { return r.x.ToString("0") + "," + r.y.ToString("0") + " " + r.width.ToString("0") + "x" + r.height.ToString("0"); }

    private static int Popups() { return FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.name == "Popup"); }

    /// <summary>Ctrl+arrows step the zoom and say so; 1 and 2 are for the fight only while nothing is open (UI-24).</summary>
    private static void KeysOfTheStrip(List<string> wrong)
    {
        var ui = FakeRuntime.All<UiRoot>().First();
        int zoom = BattleView.WorldZoom, best = G.S.BestStageEver;
        ui.SetPanelOpen(false, -1);
        foreach (string key in new[] { "up", "down", "equals", "minus" }) { Key(key); if (BattleView.WorldZoom != zoom) { wrong.Add("the bare key " + key + " changes the zoom"); BattleView.WorldZoom = zoom; } }
        CalmNotices();
        Key("up", "ctrl");
        if (BattleView.WorldZoom != zoom + 1) wrong.Add("Ctrl+↑ does not step the zoom");
        FakeRuntime.Run(0.5f);
        string said = Loc.F("zoom_now", BattleView.WorldZoom + "x");
        if (!Shown("Toast").Any(p => PillText(p) == said)) wrong.Add("the new zoom is not said");
        Screen.width = 1000; FakeRuntime.Run(0.3f); CalmNotices();
        Key("up", "ctrl"); FakeRuntime.Run(0.5f);
        if (!Shown("Toast").Any(p => PillText(p) == Loc.F("zoom_now_less", BattleView.WorldZoom + "x", "4x"))) wrong.Add("a zoom the strip has no room for is not explained");
        Screen.width = 1920;
        BattleView.WorldZoom = zoom;
        G.S.BestStageEver = Math.Max(best, 60 * Balance.StagesPerZone);
        Action ready = () => { for (int i = 0; i < 2; i++) { G.S.SkillCooldown[i] = 0; G.S.SkillActive[i] = 0; } };
        ready(); ui.SetPanelOpen(true, 0); FakeRuntime.Run(0.1f); Key("digit1");
        if (G.S.SkillActive[0] > 0) wrong.Add("1 fires a skill behind the open menu");
        ready(); ui.SetPanelOpen(false, -1); FakeRuntime.Run(0.1f); Key("digit1");
        if (G.S.SkillActive[0] <= 0) wrong.Add("1 no longer fires the skill");
        ready(); G.S.BestStageEver = best;
        CalmNotices();
    }

    /// <summary>Esc and Enter on popups (UI-23): Esc is "no", Enter only OKs where nothing is at stake, the menu under it stays.</summary>
    private static void PopupHearsKeys(List<string> wrong)
    {
        var ui = FakeRuntime.All<UiRoot>().First();
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.2f);
        int yes = 0, no = 0;
        Action ask = () => { yes = no = 0; ui.ShowPopup("?", "?", "ok", () => yes++, "no", () => no++); FakeRuntime.Run(0.1f); };
        ask(); Key("enter");
        if (Popups() != 1 || yes + no != 0) wrong.Add("Enter answers a question that may cost something");
        Key("escape");
        if (Popups() != 0 || yes != 0 || no != 1) wrong.Add("Esc does not say no to a popup (left " + Popups() + ", yes " + yes + ", no " + no + ")");
        if (!UiRoot.PanelOpen) wrong.Add("Esc on a popup also closed the menu");
        foreach (var kv in new[] { ("save_failing_title", "save_failing_body"), ("save_newer_title", "save_newer_body"), ("save_recovered_title", "save_recovered_body") })
            foreach (string key in new[] { "escape", "enter", "numpadEnter" })
            {
                ui.ShowPopup(Loc.Get(kv.Item1), Loc.Get(kv.Item2), Loc.Get("ok"), null, null, null);
                FakeRuntime.Run(0.1f);
                Key(key);
                if (Popups() != 0) { wrong.Add(key + " does not close the " + kv.Item1 + " popup"); FakeRuntime.Click(Loc.Get("ok")); FakeRuntime.Run(0.1f); }
            }
        // two at once: one key, one popup
        ui.ShowPopup("1", "1", "ok", null, null, null); ui.ShowPopup("2", "2", "ok", null, null, null);
        FakeRuntime.Run(0.1f);
        Key("escape");
        if (Popups() != 1) wrong.Add("one Esc left " + Popups() + " of two popups");
        Key("escape");
        if (!UiRoot.PanelOpen) wrong.Add("the menu closed with the last popup");
        Key("escape");
        if (UiRoot.PanelOpen) wrong.Add("Esc no longer closes the menu");
        foreach (var p in FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Popup").ToList()) UnityEngine.Object.DestroyImmediate(p.gameObject);
        FakeRuntime.Run(0.1f);
    }

    /// <summary>No tip in the menu lies over most of the card it explains (UI-39), at every text size, and all stay on the screen.</summary>
    private static void TipsBesideCards(List<string> wrong)
    {
        var ui = FakeRuntime.All<UiRoot>().First();
        int before = ui.TextSizeIndex, looked = 0;
        foreach (int size in new[] { 1, 3 })
        {
            ui.TextSizeIndex = size;
            FakeRuntime.Run(0.3f);
            ui = FakeRuntime.All<UiRoot>().First();
            for (int tab = 0; tab < PanelView.TabCount; tab++)
            {
                ui.SetPanelOpen(true, tab);
                FakeRuntime.Run(0.3f);
                var menuRt = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Menu");
                var menu = ScreenRect(menuRt);
                var seen = new HashSet<string>();
                foreach (var src in FakeRuntime.All<TooltipSource>().Where(t => t.gameObject.activeInHierarchy).ToList())
                {
                    var target = (RectTransform)src.transform;
                    RectTransform card = null, up = target.parent as RectTransform;
                    for (; up != null && up != menuRt; up = up.parent as RectTransform)
                    {
                        var im = up.GetComponent<UnityEngine.UI.Image>();
                        if (card == null && im != null && im.enabled && im.color.a >= 0.1f) card = up;
                    }
                    if (up == null || card == null) continue;
                    var c = ScreenRect(card);
                    if (c.width * c.height >= menu.width * menu.height * 0.5f || c.y < menu.y || c.y + c.height > menu.y + menu.height) continue; // the page, or scrolled out of sight
                    if (!seen.Add(card.gameObject.name + "/" + target.gameObject.name)) continue;
                    src.OnPointerEnter(null);
                    FakeRuntime.Run(0.05f);
                    var tip = Shown("Tooltip").FirstOrDefault();
                    if (tip != null)
                    {
                        looked++;
                        var t = ScreenRect(tip);
                        float w = Math.Min(t.x + t.width, c.x + c.width) - Math.Max(t.x, c.x), h = Math.Min(t.y + t.height, c.y + c.height) - Math.Max(t.y, c.y);
                        float share = w > 0 && h > 0 ? w * h / (c.width * c.height) : 0;
                        string where = "tab " + tab + ", text size " + size + ", " + card.gameObject.name + "/" + target.gameObject.name;
                        if (share > 0.5f) wrong.Add(where + ": its tip covers " + (share * 100).ToString("0") + "% of its own card (" + R(t) + " on " + R(c) + ", screen " + Screen.width + "x" + Screen.height + ")");
                        if (t.x < -0.5f || t.y < -0.5f || t.x + t.width > Screen.width + 0.5f || t.y + t.height > Screen.height + 0.5f) wrong.Add(where + ": its tip leaves the screen " + R(t));
                    }
                    src.OnPointerExit(null);
                }
            }
        }
        Console.WriteLine("[preview] tips looked at: " + looked);
        if (looked < 40) wrong.Add("only " + looked + " tips in the whole menu");
        // the picture: a level-up button at the largest text
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.3f);
        var level = new[] { "B1", "Max", "Auto", "Name" }.Select(n => FakeRuntime.All<TooltipSource>().FirstOrDefault(t => t.gameObject.name == n)).First(t => t != null); // whichever the card shows right now
        level.OnPointerEnter(null);
        FakeRuntime.Run(0.1f);
        Shot("desk_clear_1920_tip_xl");
        level.OnPointerExit(null);
        ui.TextSizeIndex = before;
        FakeRuntime.Run(0.3f);
        FakeRuntime.All<UiRoot>().First().SetPanelOpen(false, -1);
        FakeRuntime.Run(0.2f);
    }

    /// <summary>Three notices on the short strips cover nobody (T4); one longer than the column goes on in a second line (UI-27).</summary>
    private static void NoticesOnShortStrips(List<string> wrong)
    {
        var ui = FakeRuntime.All<UiRoot>().First();
        G.Enemies.Clear();
        Screen.height = 300;
        foreach (int w in new[] { 1000, 1280 })
        {
            Screen.width = w;
            FakeRuntime.Run(0.4f);
            CalmNotices();
            G.S.SkillActive[0] = 5;
            Fire(new GameEvent { Type = GameEventType.SkillUsed, A = 0, V = 30 });
            ui.Toast(Loc.Get("push_off"), 9f); ui.Toast(Loc.F("skill_unlocked_icon", Loc.Get("skill_1")), 9f); ui.Toast(Loc.Get("tab_party"), 9f);
            FakeRuntime.Run(1.2f);
            NoticesClear(w + " px", wrong);
            Shot("desk_clear_" + w + "_notices");
            G.S.SkillActive[0] = 0;
        }
        foreach (string lang in new[] { "ko", "en" })
        {
            Loc.Lang = lang;
            foreach (var text in LongNotices().OrderBy(t => UiRoot.TipTextWidth(t, 12f))) // the longest last, for the picture
            {
                CalmNotices();
                ui.Toast(Loc.Get("tab_party"), 9f); ui.Toast(Loc.Get("tab_gear"), 9f); ui.Toast(text, 9f);
                for (int k = 0; k < 40 && !Shown("Toast").Any(p => PillText(p) == FakeRuntime.StripTags(text)); k++) FakeRuntime.Run(0.1f);
                var pill = Shown("Toast").FirstOrDefault(p => PillText(p) == FakeRuntime.StripTags(text));
                if (pill == null) { wrong.Add("notice never shown: " + text); continue; }
                var t = pill.GetComponentInChildren<UnityEngine.UI.Text>();
                var r = ScreenRect(t.rectTransform);
                int lines = t.horizontalOverflow == HorizontalWrapMode.Wrap ? FakeRuntime.WrappedLines(t, r.width + 0.5f) : 1;
                if (r.width > 421) wrong.Add(lang + ": a notice of " + r.width.ToString("0") + " px in a column of 420: " + PillText(pill));
                if (lines == 1 && FakeRuntime.TextWidth(t) > r.width + 1) wrong.Add(lang + ": a notice runs " + (FakeRuntime.TextWidth(t) - r.width).ToString("0") + " px out of its pill: " + PillText(pill));
                if (lines > 2 || lines * t.fontSize * 1.25f > r.height + 1) wrong.Add(lang + ": a notice of " + lines + " lines in " + r.height + " px: " + PillText(pill));
                NoticesClear(lang + " long", wrong);
            }
            Shot("desk_clear_1280_notice_long_" + lang);
        }
        CalmNotices();
    }

    private static string PillText(RectTransform pill) { return FakeRuntime.StripTags(pill.GetComponentInChildren<UnityEngine.UI.Text>().text); }

    /// <summary>The wordiest notices, with late-game figures (an-ui UI-27 measured them wider than the column).</summary>
    private static IEnumerable<string> LongNotices()
    {
        yield return Loc.Get("auto_migrate_unlocked_on");
        yield return Loc.F("relic_found", 88, "888af");
        yield return Loc.F("rare_caught", Loc.EnemyName("gold_beetle"), "888af", (int)Balance.RareChestKeys);
        yield return Loc.Get("tip_prestige");
        yield return Loc.Get("tip_auto");
        yield return Loc.Get("world_end");
        yield return Loc.F("boss_failed_left", NumberFormat.Pct(0.888));
        yield return Loc.Get("lap_tip_2");
        yield return Loc.F("roster_toast_full", "888af");
        for (int a = 1; a < Enum.GetValues(typeof(EliteAffix)).Length; a++) yield return Loc.F("elite_new", Loc.Get(EliteDef.LocKey((EliteAffix)a)), Loc.Get(EliteDef.DescLocKey((EliteAffix)a)));
    }

    /// <summary>Nothing on its way either.</summary>
    private static void CalmNotices()
    {
        for (int calm = 0, k = 0; calm < 4 && k < 80; k++) { calm = Shown("Toast").Count == 0 ? calm + 1 : 0; ClearNotices(); FakeRuntime.Run(0.1f); }
    }

    private static void NoticesClear(string when, List<string> wrong)
    {
        var strip = ScreenRect((RectTransform)FakeRuntime.All<BattleView>().First().transform);
        var others = Shown("Skill0", "Skill1", "Push", "Bubble", "SkillBubble", "GoalRing", "DockArt");
        others.AddRange(FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Sprite" && i.transform.parent.gameObject.name.StartsWith("Hero_")).Select(i => i.rectTransform));
        foreach (var p in Shown("Toast"))
        {
            var r = ScreenRect(p);
            if (r.y + r.height > strip.y + strip.height + 0.5f || r.x < strip.x) wrong.Add(when + ": a notice leaves the strip " + R(r));
            foreach (var o in others) if (Cross(r, ScreenRect(o))) wrong.Add(when + ": a notice covers " + o.gameObject.name + " (" + PillText(p) + ")");
        }
    }

    /// <summary>A late save on the common 1280 px strip: three foes, "af" figures, a skill just used (T9).</summary>
    private static void LateMoment(List<string> wrong)
    {
        var g = G; var s = g.S;
        Loc.Lang = s.Language;
        Screen.width = 1280; Screen.height = 300;
        var levels = (int[])s.HeroLevels.Clone();
        double gold = s.Gold;
        int best = s.BestStageEver;
        for (int i = 0; i < HeroDef.Count; i++) s.HeroLevels[i] = 800 + 37 * i;
        s.Gold = 1.44e29;
        s.Stage = 37 * Balance.StagesPerZone + 4;
        s.BestStageEver = Math.Max(best, s.Stage); // both skills are there
        g.ResetCombat(); g.TransitionTimer = 0;
        FakeRuntime.Run(0.5f);
        CalmNotices();
        string[] who = BiomeDef.ForZone(38).Enemies.Select(e => e.Key).Take(3).ToArray();
        for (int k = 0; k < 3; k++) g.Enemies.Add(new Unit { Key = who[k % who.Length], SpriteKey = who[k % who.Length], IsMinion = true, Hp = 30 + 30 * k, MaxHp = 100, Interval = 9, Cooldown = 9, SpawnId = 700000001 + k });
        FakeRuntime.Run(0.6f);
        s.SkillActive[0] = Balance.SkillDuration[0]; s.SkillCooldown[1] = Balance.SkillCooldown[1] * 0.6;
        Fire(new GameEvent { Type = GameEventType.SkillUsed, A = 0, V = Balance.SkillDuration[0] });
        foreach (var u in g.Enemies) Fire(new GameEvent { Type = GameEventType.HeroAttack, A = 0, V = u.SpawnId % 2 == 0 ? 11.9e30 : 1.56e30, S = u.SpawnId.ToString() });
        FakeRuntime.Run(0.4f);
        CheckField("late moment", wrong);
        CheckSkillBubble("late moment");
        NoticesClear("late moment", wrong);
        // a skill on its way back still shows what it is: its picture lies over the shade and keeps most of its colour
        var waiting = Shown("Skill1").FirstOrDefault();
        if (waiting == null) wrong.Add("no second skill in the late moment");
        else
        {
            var kids = waiting.Children.OfType<RectTransform>().ToList();
            int shade = kids.FindIndex(r => r.gameObject.name == "Cooldown"), glyph = kids.FindIndex(r => r.gameObject.name == "Icon");
            if (glyph < shade) wrong.Add("the cooldown shade lies over the skill's picture");
            if (waiting.GetComponent<UnityEngine.UI.Button>().colors.disabledColor.a < 1) wrong.Add("a waiting skill button is see-through");
        }
        Shot("desk_clear_1280_late");
        FakeRuntime.Run(0.2f); // the figures on their way out
        Shot("desk_clear_1280_late_fading");
        s.SkillActive[0] = 0; s.SkillCooldown[1] = 0;
        g.Enemies.Clear();
        for (int i = 0; i < levels.Length; i++) s.HeroLevels[i] = levels[i];
        s.Gold = gold; s.BestStageEver = best;
        FakeRuntime.Run(0.5f);
    }

    /// <summary>The dock's gold is the snapshot everyone else can show too (screenshot 12-26: 144ab on the sign, 23.2ab in the menu).</summary>
    private static void OneGoldFigure(List<string> wrong)
    {
        var ui = FakeRuntime.All<UiRoot>().First();
        var sign = FakeRuntime.All<UnityEngine.UI.Text>().First(t => t.gameObject.name == "Gold" && t.transform.parent.gameObject.name == "Dock");
        for (int k = 0; k < 60; k++) { FakeRuntime.Run(0.05f); if (sign.text != ui.GoldShown) { wrong.Add("the dock says " + sign.text + ", the shared figure is " + ui.GoldShown); break; } }
    }
}
