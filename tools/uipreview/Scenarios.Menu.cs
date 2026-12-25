using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Checks and shots of stream B2 (menu & loot screens, notes/ui-menu.md). Called once from Main after the UI tour; add your scenarios here.</summary>
public static partial class PreviewProgram
{
    private static void MenuScenarios()
    {
        ChestOpens();
        Housekeeping();
    }

    private static UiRoot MenuUi { get { return FakeRuntime.All<UiRoot>().First(); } }

    private static bool Active(string goName)
    {
        return FakeRuntime.All<RectTransform>().Any(r => r.gameObject.name == goName);
    }

    // L1 after 2026-12-19 (no picking, notes/game-feel.md 5): a boss chest opens by itself the moment it is earned; the open
    // chest pops up under the dock's notice board for a few seconds, a toast says what came out and who wears it, nothing
    // to click and nothing left waiting; a synergy tier lighting up gets its green toast.
    private static void ChestOpens()
    {
        var g = G;
        int w0 = Screen.width, h0 = Screen.height;
        bool clear0 = UiRoot.Transparent, bg0 = FakeRuntime.ClearBackground;

        MenuUi.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1080 - 48;
        MenuUi.SetPanelOpen(false, -1);
        FakeRuntime.Run(0.5f);

        // the party as it was, put back at the end (the roster scenarios after this one count the party's tags)
        var equipped0 = (Item[])g.S.Equipped.Clone();
        var bag0 = g.S.Inventory.ToList();
        var members0 = g.S.Members.ToList();
        int opened0 = g.S.ChestsOpened;

        // a party with a direction: one Ember keyword piece on the first hired hero (the chest keeps building it)
        var hired = Enumerable.Range(0, HeroDef.Count).Where(i => g.S.IsHired((HeroClass)i)).Select(i => (HeroClass)i).ToList();
        if (hired.Count < 2) throw new Exception("chest preview needs two hired heroes, has " + hired.Count);
        var rng = new Rng(4242);
        var ember = ItemGen.GenerateKeyworded(rng, rng, g.S.NextItemId++, g.S.Zone, 0, Rarity.Epic, KeywordTag.Ember, 2);
        g.Equip(hired[0], ember);
        g.RefreshHeroStats(true);
        FakeRuntime.Run(0.2f);
        if (Active("LootChest")) throw new Exception("a chest is drawn with none opening");

        g.GainChest(g.S.Zone);
        FakeRuntime.Run(0.6f);
        if (!Active("LootChest")) throw new Exception("no open chest under the notice board after ChestOpened");
        ExpectOnScreen(Loc.Get("chest_title"), "chest toast");
        if (FakeRuntime.All<Button>().Any(b => b.gameObject.name == "Chest")) throw new Exception("the chest can be clicked (nothing to pick any more)");
        Shot("desk_clear_1920_chest_open");
        FakeRuntime.Run(3.5f);
        if (Active("LootChest")) throw new Exception("the open chest stayed on the ground");

        // the gear tab shows the build: an Ember chip (count, tier pips) on the synergy strip, keyword tiles on the heroes
        var ember2 = ItemGen.GenerateKeyworded(rng, rng, g.S.NextItemId++, g.S.Zone, 0, Rarity.Legendary, KeywordTag.Ember, 2);
        ember2.Slot = ItemSlot.Charm;
        g.Equip(hired[1], ember2);
        g.RefreshHeroStats(true);
        MenuUi.SetPanelOpen(true, 1);
        FakeRuntime.Run(0.5f);
        ExpectText(Loc.Get(KeywordDef.TagLocKey(KeywordTag.Ember)) + " ", "Ember chip on the gear tab's synergy strip");
        if (!Active("TagChip")) throw new Exception("no synergy chip on the gear tab");
        if (FakeRuntime.All<RectTransform>().Count(r => r.gameObject.name == "Keyword") < 2) throw new Exception("keyword tiles missing their sheen");
        var chip = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "TagChip");
        string tip = GearTab.SynergyTip(g, KeywordTag.Ember);
        if (!tip.Contains("★")) throw new Exception("Ember tier 1 should be on with 4 keywords: " + tip);
        // 12-25 focus tag: the "Chest tag" row — Auto is lit until the player picks one; the pick steers chests and is lit instead
        ExpectText(Loc.Get("gear_focus"), "chest tag row on the gear tab");
        var focusStone = FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.activeInHierarchy && b.gameObject.name == "Focus_stone");
        if (focusStone == null) throw new Exception("no tag buttons on the chest tag row");
        if (g.FocusTag.HasValue) throw new Exception("focus tag should start on Auto");
        focusStone.onClick.Invoke();
        FakeRuntime.Run(0.5f);
        if (g.FocusTag != KeywordTag.Stone || g.ChestTag() != KeywordTag.Stone) throw new Exception("clicking the stone badge did not set the chest tag");
        Shot("desk_clear_1920_gear_synergy");
        var focusAuto = FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.activeInHierarchy && b.gameObject.name == "FocusAuto");
        focusAuto.onClick.Invoke();
        FakeRuntime.Run(0.5f);
        if (g.FocusTag.HasValue) throw new Exception("Auto did not clear the chest tag");
        MenuUi.SetPanelOpen(false, -1);
        FakeRuntime.Run(0.3f);

        // a synergy tier lights up: a green toast with the tier's line
        RunnerEvent(new GameEvent { Type = GameEventType.SynergyTierUp, A = (int)KeywordTag.Ember, V = 2 });
        FakeRuntime.Run(0.5f);
        ExpectOnScreen(Loc.F("synergy_toast", Loc.Get(KeywordDef.TagLocKey(KeywordTag.Ember)), 2, ""), "synergy toast");

        // tidy up for the scenarios after this one
        Array.Copy(equipped0, g.S.Equipped, equipped0.Length);
        g.S.Inventory.Clear(); g.S.Inventory.AddRange(bag0);
        g.S.Members.Clear(); g.S.Members.AddRange(members0);
        g.S.ChestsOpened = opened0;
        g.RefreshHeroStats(true);
        FakeRuntime.Run(4f);
        MenuUi.SetTransparent(clear0);
        FakeRuntime.ClearBackground = bg0;
        Screen.width = w0; Screen.height = h0;
        FakeRuntime.Run(0.3f);
    }

    // 12-25 housekeeping (DES-01): the auto-build switch on the village tab and the auto-talents switch beside auto-migrate —
    // locked (says when), on, off, clicked like a player would; English (the longer line) at all four text sizes; the notices.
    private static void Housekeeping()
    {
        var g = G; var s = g.S;
        int w0 = Screen.width, h0 = Screen.height;
        bool clear0 = UiRoot.Transparent, bg0 = FakeRuntime.ClearBackground;
        int prest0 = s.Prestiges, size0 = MenuUi.TextSizeIndex; bool build0 = s.AutoBuild, tal0 = s.AutoTalents;
        Runner.enabled = false; // hold the game still: only the screens are looked at
        MenuUi.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1080 - 48;
        string[] names = { "AutoBuild", "AutoTalents" }, keys = { "auto_build", "auto_talents" }, tabs = { "village", "migrate" };
        Func<string, Button> button = n => FakeRuntime.All<Button>().First(b => b.gameObject.activeInHierarchy && b.gameObject.name == n);
        Func<int, bool> isOn = t => t == 0 ? s.AutoBuild : s.AutoTalents;

        for (int t = 0; t < 2; t++)
        {
            s.Prestiges = Balance.AutoSpendUnlockPrestiges - 1; s.AutoBuild = s.AutoTalents = false;
            MenuUi.SetPanelOpen(true, 2 + t);
            FakeRuntime.Run(0.5f);
            ExpectOnScreen(Loc.F(keys[t] + "_locked", Balance.AutoSpendUnlockPrestiges), names[t] + " says when it unlocks");
            if (button(names[t]).interactable) throw new Exception(names[t] + " can be clicked while locked");
            Shot("desk_clear_1920_house_" + tabs[t] + "_locked");
            s.Prestiges = Balance.AutoSpendUnlockPrestiges; s.AutoBuild = s.AutoTalents = true;
            FakeRuntime.Run(0.5f);
            ExpectOnScreen(Loc.F(keys[t], Loc.Get("on")), names[t] + " on");
            Shot("desk_clear_1920_house_" + tabs[t] + "_on");
            button(names[t]).onClick.Invoke();
            FakeRuntime.Run(0.5f);
            if (isOn(t) || !isOn(1 - t)) throw new Exception(names[t] + ": the click should switch off this one only");
            ExpectOnScreen(Loc.F(keys[t], Loc.Get("off")), names[t] + " off");
            Shot("desk_clear_1920_house_" + tabs[t] + "_off");
            button(names[t]).onClick.Invoke();
            if (!isOn(t)) throw new Exception(names[t] + " did not switch back on");
        }

        Runner.SetLanguage("en");
        s.Prestiges = Balance.AutoSpendUnlockPrestiges - 1; // the locked line is the longest
        for (int i = 0; i < UiRoot.TextScales.Length; i++)
            for (int t = 0; t < 2; t++)
            {
                MenuUi.TextSizeIndex = i;
                MenuUi.SetPanelOpen(true, 2 + t);
                FakeRuntime.Run(0.5f);
                ExpectOnScreen(Loc.F(keys[t] + "_locked", Balance.AutoSpendUnlockPrestiges), names[t] + " in English, text size " + i);
                Shot("desk_clear_1920_house_" + tabs[t] + "_en_text" + i);
            }
        MenuUi.TextSizeIndex = size0;
        MenuUi.SetPanelOpen(false, -1);

        // the notices: unlocked (long), then at most one small line a minute that sums what was bought meanwhile
        foreach (var lang in new[] { "en", "ko" })
        {
            Runner.SetLanguage(lang);
            FakeRuntime.Run(9f);
            RunnerEvent(new GameEvent { Type = GameEventType.AutoSpendUnlocked });
            FakeRuntime.Run(0.4f);
            ExpectOnScreen(Loc.Get("auto_spend_unlocked"), "housekeeping unlock notice");
            if (lang == "en") Shot("desk_clear_1920_house_notice_en");
        }
        FakeRuntime.Run(61f);
        RunnerEvent(new GameEvent { Type = GameEventType.AutoSpent, A = 7, V = 3 });
        FakeRuntime.Run(0.4f);
        ExpectOnScreen(Loc.F("auto_spent", 7, 3), "housekeeping line");
        Shot("desk_clear_1920_house_notice_ko");
        RunnerEvent(new GameEvent { Type = GameEventType.AutoSpent, A = 11, V = 2 });
        FakeRuntime.Run(8f);
        ExpectNoText(Loc.F("auto_spent", 11, 2), "a second housekeeping line within the minute");
        FakeRuntime.Run(55f);
        RunnerEvent(new GameEvent { Type = GameEventType.AutoSpent, A = 1, V = 0 });
        FakeRuntime.Run(0.4f);
        ExpectText(Loc.F("auto_spent", 12, 2), "the next line sums what was held back");

        s.Prestiges = prest0; s.AutoBuild = build0; s.AutoTalents = tal0;
        Runner.enabled = true;
        FakeRuntime.Run(4f);
        MenuUi.SetTransparent(clear0);
        FakeRuntime.ClearBackground = bg0;
        Screen.width = w0; Screen.height = h0;
        FakeRuntime.Run(0.3f);
    }

    /// <summary>Deliver an event the way the game does (GameRunner.OnEvent: every listener, not only UiRoot).</summary>
    private static void RunnerEvent(GameEvent e)
    {
        var f = typeof(GameRunner).GetField("OnEvent", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var d = f.GetValue(Runner) as Action<GameEvent>;
        if (d != null) d(e);
    }

}
