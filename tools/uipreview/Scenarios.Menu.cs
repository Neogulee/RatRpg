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
        MenuPages();
        SettingsWhole();
        GoldAgrees();
        SettingsRows();
        GearUpkeep();
        GearStays();
        GearStars();
        TextSizeLive();
        EmptyPlots();
        TabDots();
        Housekeeping();
        OrderBoard();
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
            Shot("desk_clear_1920_house_unlocked_" + lang);
            FakeRuntime.Run(9f);
            RunnerEvent(new GameEvent { Type = GameEventType.AutoSpendUnlocked, V = 1 });
            FakeRuntime.Run(0.4f);
            ExpectOnScreen(Loc.Get("auto_spend_offer"), "housekeeping offer to an older save");
            Shot("desk_clear_1920_house_offer_" + lang);
        }
        FakeRuntime.Run(61f);
        RunnerEvent(new GameEvent { Type = GameEventType.AutoSpent, A = 7, V = 3 });
        FakeRuntime.Run(0.4f);
        ExpectOnScreen(Loc.F("auto_spent", 7, 3), "housekeeping line");
        Shot("desk_clear_1920_house_spent");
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

    // 12-25 regulars' orders: three slips on the village tab that fill by themselves, the stamp card, one swap per half hour;
    // both languages, every text size, a short window, and the board before it opens
    private static void OrderBoard()
    {
        var g = G;
        int w0 = Screen.width, h0 = Screen.height, size0 = MenuUi.TextSizeIndex;
        bool clear0 = UiRoot.Transparent, bg0 = FakeRuntime.ClearBackground;
        string lang0 = g.S.Language;
        var orders0 = g.S.Orders.ToList(); int stamps0 = g.S.OrderStamps; double swap0 = g.S.OrderSwapAt; int best0 = g.S.BestStageEver;
        Runner.enabled = false; // the fight waits: the numbers on the slips are the ones set here
        MenuUi.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1080 - 48;

        Action<OrderKind, int, int, string, OrderKind, int, int, OrderKind, int, int> put = (k0, n0, p0, sp, k1, n1, p1, k2, n2, p2) =>
        {
            g.S.Orders.Clear();
            g.S.Orders.Add(new Order { Kind = k0, Need = n0, Progress = p0, Param = sp });
            g.S.Orders.Add(new Order { Kind = k1, Need = n1, Progress = p1 });
            g.S.Orders.Add(new Order { Kind = k2, Need = n2, Progress = p2 });
        };
        string longest = BiomeDef.All.SelectMany(b => b.Enemies).OrderByDescending(e => Loc.EnemyName(e.Key).Length).First().Key;
        put(OrderKind.Hunt, 120, 73, longest, OrderKind.Bosses, 10, 4, OrderKind.Golden, 3, 1);
        g.S.OrderStamps = 27; g.S.OrderSwapAt = 0;
        MenuUi.SetPanelOpen(true, 2);
        FakeRuntime.Run(0.5f);
        ExpectOnScreen(Loc.Get("orders_title"), "order board on the village tab");
        ExpectText(g.S.Orders[0].Text(), "hunt order");
        ExpectText("73/120", "order progress");
        ExpectText(Loc.F("stamps", 7, Balance.OrderStampsPerTier), "stamp card");
        ExpectText(Loc.F("regular_line", 2, OrderCard.Pct(2)), "regulars' tier");
        Shot("desk_clear_1920_orders");

        // swap one by hand: another kind on that slip, the button rests for half an hour
        var swaps = FakeRuntime.All<Button>().Where(b => b.gameObject.activeInHierarchy && b.gameObject.name == "OrderSwap").ToList();
        if (swaps.Count != 3) throw new Exception("expected 3 swap buttons, saw " + swaps.Count);
        swaps[0].onClick.Invoke();
        FakeRuntime.Run(0.5f);
        if (g.S.Orders[0].Kind == OrderKind.Hunt || g.CanSwapOrder) throw new Exception("the swap button did not trade the order");
        if (swaps.Any(b => b.interactable)) throw new Exception("a second swap is still offered");
        swaps[0].gameObject.Components.OfType<TooltipSource>().First().OnPointerEnter(null);
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.F("order_swap_wait", NumberFormat.Clock(g.OrderSwapIn)), "when the next swap is");
        FakeRuntime.Unhover();

        // the news: an order filled, a full card with a guest
        put(OrderKind.Carts, 5, 2, null, OrderKind.Awaken, 40, 31, OrderKind.Golden, 3, 1);
        RunnerEvent(new GameEvent { Type = GameEventType.OrderDone, A = 0, V = 28, S = new Order { Kind = OrderKind.Hunt, Param = longest, Need = 200 }.EventText(1234) });
        RunnerEvent(new GameEvent { Type = GameEventType.RegularTierUp, A = 3, V = 1 });
        FakeRuntime.Run(0.5f);
        ExpectOnScreen(Loc.F("order_done", "", "").Split('!')[0], "order toast");
        ExpectOnScreen(Loc.F("regular_tier", 3, OrderCard.Pct(3)), "regulars' tier toast");
        Shot("desk_clear_1920_orders_done");
        FakeRuntime.Run(5f);

        // text sizes x languages
        foreach (var lang in new[] { "ko", "en" })
        {
            g.S.Language = lang; Loc.Lang = lang;
            put(OrderKind.Hunt, 200, 173, longest, OrderKind.Golden, 3, 1, OrderKind.Carts, 5, 2);
            for (int size = 0; size < 4; size++)
            {
                MenuUi.TextSizeIndex = size;
                MenuUi.SetPanelOpen(false, -1); FakeRuntime.Run(0.2f);
                MenuUi.SetPanelOpen(true, 3); FakeRuntime.Run(0.2f); MenuUi.SetPanelOpen(true, 2); // built again in this language
                FakeRuntime.Run(0.5f);
                ExpectText("173/200", "orders at text size " + size + " " + lang);
                Shot("desk_clear_1920_orders_" + lang + "_" + size);
            }
        }
        MenuUi.TextSizeIndex = size0;
        // a short window: one-line slips, the buildings keep their room
        MenuUi.SetTransparent(false); FakeRuntime.ClearBackground = false;
        Screen.width = 1000; Screen.height = 280;
        FakeRuntime.Run(0.5f);
        ExpectText("173/200", "orders in the compact window");
        Shot("04b_orders_compact_en");
        g.S.Language = lang0; Loc.Lang = lang0;
        // before zone 6: the board says when it opens
        Screen.width = 1600; Screen.height = 300;
        g.S.BestStageEver = 12;
        MenuUi.SetPanelOpen(true, 3); FakeRuntime.Run(0.2f); MenuUi.SetPanelOpen(true, 2);
        FakeRuntime.Run(0.5f);
        ExpectText(Loc.F("orders_locked", Balance.OrderFirstZone), "locked board line");
        Shot("04c_orders_locked");

        g.S.BestStageEver = best0; g.S.OrderStamps = stamps0; g.S.OrderSwapAt = swap0;
        g.S.Orders.Clear(); g.S.Orders.AddRange(orders0);
        MenuUi.SetPanelOpen(false, -1);
        MenuUi.SetTransparent(clear0);
        FakeRuntime.ClearBackground = bg0;
        Screen.width = w0; Screen.height = h0;
        Runner.enabled = true;
        FakeRuntime.Run(0.3f);
    }

    /// <summary>Deliver an event the way the game does (GameRunner.OnEvent: every listener, not only UiRoot).</summary>
    private static void RunnerEvent(GameEvent e)
    {
        var f = typeof(GameRunner).GetField("OnEvent", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var d = f.GetValue(Runner) as Action<GameEvent>;
        if (d != null) d(e);
    }

    // ------------------------------------------------------------------ the menu window on a desktop (12-25)

    /// <summary>Run a check in the see-through 1920 window with the simulation still, then put window, gear, text size and language back.</summary>
    private static void OnDesk(Action body)
    {
        var g = G;
        int w0 = Screen.width, h0 = Screen.height, size0 = MenuUi.TextSizeIndex;
        bool clear0 = UiRoot.Transparent, bg0 = FakeRuntime.ClearBackground, run0 = Runner.enabled, open0 = UiRoot.PanelOpen;
        string lang0 = Loc.Lang;
        var worn = g.S.Equipped.Select(i => i == null ? null : i.Clone()).ToArray();
        var bag = g.S.Inventory.Select(i => i.Clone()).ToList();
        double ore = g.S.Ore; int prestiges = g.S.Prestiges;
        MenuUi.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1080 - 48;
        FakeRuntime.Run(5f); // old toasts leave
        Runner.enabled = false;
        body();
        Array.Copy(worn, g.S.Equipped, worn.Length);
        g.S.Inventory.Clear(); g.S.Inventory.AddRange(bag);
        g.S.Ore = ore; g.S.Prestiges = prestiges;
        g.RefreshHeroStats(true);
        g.Events.Clear();
        MenuUi.TextSizeIndex = size0;
        if (Loc.Lang != lang0) Runner.SetLanguage(lang0);
        Runner.enabled = run0;
        MenuUi.SetTransparent(clear0);
        FakeRuntime.ClearBackground = bg0;
        Screen.width = w0; Screen.height = h0;
        MenuUi.SetPanelOpen(open0, 0);
        FakeRuntime.Run(0.3f);
    }

    private static void OpenTab(int tab)
    {
        MenuUi.SetPanelOpen(true, tab == 0 ? 1 : 0); // away and back: a fresh page
        MenuUi.SetPanelOpen(true, tab);
        FakeRuntime.Run(0.5f);
    }

    /// <summary>
    /// Every page of the menu in both languages and all four text sizes (render.py finds words that leave their box).
    /// The everyday run keeps the two ends; PREVIEW_MENU_SWEEP=1 draws all of them.
    /// </summary>
    private static void MenuPages()
    {
        bool all = Environment.GetEnvironmentVariable("PREVIEW_MENU_SWEEP") == "1";
        string[] names = { "party", "gear", "village", "migrate", "records", "settings" };
        OnDesk(() =>
        {
            foreach (var lang in new[] { "ko", "en" })
            {
                if (Loc.Lang != lang) Runner.SetLanguage(lang);
                for (int size = 0; size < UiRoot.TextScales.Length; size++)
                {
                    if (!all && !(lang == "ko" && size == 1) && !(lang == "en" && size == 3)) continue;
                    MenuUi.TextSizeIndex = size;
                    FakeRuntime.Run(0.3f);
                    for (int tab = 1; tab < names.Length; tab++)
                    {
                        OpenTab(tab);
                        WholePixels(names[tab] + " " + lang + " " + size);
                        Shot("desk_clear_1920_menu_" + names[tab] + "_" + lang + "_" + size);
                    }
                }
            }
        });
    }

    /// <summary>
    /// User 12-26: the settings ended in half a button. With the rows only Windows has, in every language and text size:
    /// the whole page shows at once; in a short opaque window it scrolls, and scrolled down the last button is whole.
    /// </summary>
    private static void SettingsWhole()
    {
        SettingsTab.ShowWindowsRows = true;
        OnDesk(() =>
        {
            foreach (var lang in new[] { "ko", "en" })
            {
                if (Loc.Lang != lang) Runner.SetLanguage(lang);
                for (int size = 0; size < UiRoot.TextScales.Length; size++)
                {
                    MenuUi.TextSizeIndex = size;
                    FakeRuntime.Run(0.3f);
                    OpenTab(5);
                    var list = FakeRuntime.All<ScrollRect>().First(r => r.gameObject.name == "List");
                    var view = list.viewport.WorldRect;
                    foreach (var b in FakeRuntime.All<Button>().Where(b => b.gameObject.name == "B" || b.gameObject.name.StartsWith("Do_")))
                    {
                        var r = ((RectTransform)b.transform).WorldRect;
                        if (r.y < view.y - 0.1f || r.y + r.height > view.y + view.height + 0.1f) throw new Exception("settings " + lang + " text " + size + ": " + FakeRuntime.ButtonText(b) + " is cut");
                    }
                    if (FakeRuntime.All<Image>().Any(i => i.gameObject.name == "ScrollThumb" && i.enabled)) throw new Exception("settings " + lang + " text " + size + ": a scroll bar on a page that fits");
                    Shot("desk_clear_1920_settings_whole_" + lang + "_" + size);
                }
            }
            MenuUi.TextSizeIndex = 1;
            MenuUi.SetTransparent(false);
            FakeRuntime.ClearBackground = false;
            Screen.width = 1280; Screen.height = 300;
            FakeRuntime.Run(0.3f);
            OpenTab(5);
            if (!FakeRuntime.All<Image>().Any(i => i.gameObject.name == "ScrollThumb" && i.enabled)) throw new Exception("a page longer than the window shows no scroll bar");
            var sr = FakeRuntime.All<ScrollRect>().First(r => r.gameObject.name == "List");
            sr.content.anchoredPosition = new Vector2(0, sr.content.rect.height - sr.viewport.rect.height);
            FakeRuntime.Run(0.3f);
            var last = ((RectTransform)Named("Do_set_reset").transform).WorldRect;
            if (last.y < sr.viewport.WorldRect.y - 0.1f) throw new Exception("scrolled to the end, the last settings button is still cut");
            Shot("07b_settings_short_end");
        });
        SettingsTab.ShowWindowsRows = false;
    }

    /// <summary>User 12-26: 23.2ab in the menu and 144ab on the dock at once. Whatever the gold does, the two say the same in every frame.</summary>
    private static void GoldAgrees()
    {
        OnDesk(() =>
        {
            var g = G; double gold0 = g.S.Gold;
            OpenTab(5);
            var sign = FakeRuntime.All<Text>().First(t => t.gameObject.name == "Gold" && t.transform.parent.gameObject.name == "Dock");
            var line = FakeRuntime.All<Text>().First(t => t.gameObject.name == "Value" && t.transform.parent.gameObject.name == "Resources" && t.text.Contains(Loc.Get("per_sec")));
            var said = new HashSet<string>();
            for (int i = 0; i < 90; i++)
            {
                g.S.Gold = 1e6 * (1 + i * 7 % 31); // up and down between reads, as auto-training does
                FakeRuntime.Run(0.034f);
                if (!line.text.StartsWith(sign.text + "<")) throw new Exception("menu gold " + line.text + " / dock gold " + sign.text);
                said.Add(sign.text);
            }
            if (said.Count < 5) throw new Exception("the gold on screen hardly moved: " + said.Count + " figures in 3 s");
            g.S.Gold = gold0;
        });
    }

    private static Button Named(string name, int n = 0)
    {
        var b = FakeRuntime.All<Button>().Where(x => x.gameObject.name == name).Skip(n).FirstOrDefault();
        if (b == null) throw new Exception("no button named " + name + " #" + n);
        return b;
    }

    /// <summary>The settings row whose name is this (its own label, before the value).</summary>
    private static Button Row(string key)
    {
        string name = Prefix(key).Split(new[] { ": " }, StringSplitOptions.None)[0];
        var b = FakeRuntime.All<Button>().FirstOrDefault(x => x.gameObject.name == "B" && x.GetComponentInChildren<Text>().text == name);
        if (b == null) throw new Exception("no settings row named " + name);
        return b;
    }

    private static void Press(Component row, string child)
    {
        FakeRuntime.All<Button>().First(b => b.gameObject.name == child && Under(b.transform, row.transform)).onClick.Invoke();
        FakeRuntime.Run(0.1f);
    }

    private static bool Under(Transform t, Transform top)
    {
        for (; t != null; t = t.parent) if (t == top) return true;
        return false;
    }

    // settings: name left, state right; switches flip, arrows step both ways and volumes stop at the ends; what acts is a
    // wooden button and never reads like a value; the sound rows sit together and every row explains itself
    private static void SettingsRows()
    {
        OnDesk(() =>
        {
            OpenTab(5);
            var flash = Row("settings_flash");
            bool was = Runner.FlashTaskbar;
            flash.onClick.Invoke(); FakeRuntime.Run(0.1f);
            if (Runner.FlashTaskbar == was) throw new Exception("the taskbar flash row did not flip");
            ExpectButton(Loc.Get("settings_flash") + ": " + Loc.Get(was ? "off" : "on"), "flash row's state");
            flash.onClick.Invoke(); FakeRuntime.Run(0.1f);

            float v0 = Music.Volume;
            Music.Volume = 0.1f; FakeRuntime.Run(0.3f);
            Press(Row("set_music"), "Less");
            if (Mathf.RoundToInt(Music.Volume * 10) != 0) throw new Exception("music ◀ did not go down");
            var less = FakeRuntime.All<Button>().First(b => b.gameObject.name == "Less" && Under(b.transform, Row("set_music").transform));
            if (less.interactable) throw new Exception("music ◀ should stop at 0");
            Press(Row("set_music"), "More");
            if (Mathf.RoundToInt(Music.Volume * 10) != 1) throw new Exception("music ▶ did not go up");
            Music.Volume = v0;

            bool boss = Music.BossLayerOn, rests = Music.Rests;
            Row("set_boss_music").onClick.Invoke(); Row("set_music_rests").onClick.Invoke(); FakeRuntime.Run(0.1f);
            if (Music.BossLayerOn == boss || Music.Rests == rests) throw new Exception("boss drums / music breaks rows did not flip");
            Music.BossLayerOn = boss; Music.Rests = rests;

            int size = MenuUi.TextSizeIndex;
            Press(Row("set_textsize"), "More"); Press(Row("set_textsize"), "Less");
            if (MenuUi.TextSizeIndex != size) throw new Exception("text size ▶◀ did not come back");
            if (FakeRuntime.ButtonText(Named("Do_settings_next_monitor")).Contains(":")) throw new Exception("next monitor reads like a value");
            // the background-sound rows belong to the sound group (the left column), not the window's
            if (Row("set_bg_music").GetComponent<RectTransform>().WorldRect.x > Row("settings_flash").GetComponent<RectTransform>().WorldRect.x - 100) throw new Exception("background music is not in the sound column");
            // one row for the strip's length, and it says what is really on screen (UI-20)
            if (Runner.FullCanvas)
            {
                var strip = Row("set_strip_length");
                int l0 = Runner.StripMarginLeft, r0 = Runner.StripMarginRight;
                foreach (var dir in new[] { "Less", "Less", "More" })
                {
                    Press(Row("set_strip_length"), dir);
                    FakeRuntime.Run(0.3f);
                    float real = 100f * Runner.WorldRect.W / Screen.width;
                    ExpectButton(Loc.F("set_strip_length", Mathf.RoundToInt(real) + "%"), "strip length as it is");
                }
                Runner.SetStripMargins(200, 440); // dragged by hand: not one of the offered lengths
                FakeRuntime.Run(0.3f);
                ExpectButton(Loc.F("set_strip_length", "67% · 1280px"), "strip length set by hand");
                Runner.SetStripMargins(l0, r0);
                FakeRuntime.Run(0.3f);
                string size0 = Prefix("set_size").Split(':')[0];
                if (FakeRuntime.All<Button>().Any(b => b.gameObject.name == "B" && b.GetComponentInChildren<Text>().text == size0)) throw new Exception("window size and strip length both shown while see-through");
            }
            else throw new Exception("the settings check expects the see-through canvas");
            // number style (DES-03): the row steps it, the whole UI follows
            int ns = G.S.NumberStyle; double gold = G.S.Gold;
            G.S.Gold = 1.59e28;
            Press(Row("set_numstyle"), "More");
            if (NumberFormat.Style != (ns + 1) % 3 || G.S.NumberStyle != NumberFormat.Style) throw new Exception("number style did not step");
            foreach (int style in new[] { 1, 2 })
            {
                G.S.NumberStyle = NumberFormat.Style = style;
                FakeRuntime.Run(0.5f);
                ExpectOnScreen(style == 1 ? "1.59e28" : "1.59양", "gold in style " + style);
                Shot("desk_clear_1920_settings_numbers_" + style);
            }
            G.S.NumberStyle = NumberFormat.Style = ns; G.S.Gold = gold;
            FakeRuntime.Run(0.3f);
            int rows = FakeRuntime.All<Button>().Count(b => b.gameObject.name == "B" || b.gameObject.name.StartsWith("Do_"));
            int tips = FakeRuntime.All<TooltipSource>().Count(t => t.gameObject.name == "B" || t.gameObject.name.StartsWith("Do_"));
            if (rows != tips) throw new Exception("settings rows without help: " + rows + " rows, " + tips + " tips");
            foreach (var t in FakeRuntime.All<TooltipSource>().Where(t => t.gameObject.name == "B")) if (t.Text().Contains("_")) throw new Exception("missing help string " + t.Text());
            Row("set_boss_music").GetComponent<TooltipSource>().OnPointerEnter(null);
            FakeRuntime.Run(0.3f);
            ExpectOnScreen(Loc.Get("set_boss_music_hint"), "boss drums help");
            Shot("desk_clear_1920_settings_help");
            FakeRuntime.Unhover();
            Row("set_worldzoom").GetComponent<TooltipSource>().OnPointerEnter(null);
            FakeRuntime.Run(0.3f);
            ExpectOnScreen(Loc.Get("keys_hint"), "the shortcuts, on the character zoom row");
            Shot("desk_clear_1920_settings_keys");
            FakeRuntime.Unhover();
        });
    }

    // gear upkeep (L3): pick a tile, see its card; reroll, equip — each answers on the tile; the migrate page
    // says that gear comes along
    private static void GearUpkeep()
    {
        var g = G;
        OnDesk(() =>
        {
            var rng = new Rng(99);
            int zone = g.S.Zone;
            var hired = Enumerable.Range(0, HeroDef.Count).Where(i => g.S.IsHired((HeroClass)i)).ToList();
            g.S.Inventory.Clear();
            g.S.Prestiges = Math.Max(1, g.S.Prestiges);
            var old = ItemGen.GenerateKeyworded(rng, rng, g.S.NextItemId++, Math.Max(1, zone - 8), 0, Rarity.Legendary, KeywordTag.Stone, 2);
            old.Slot = ItemSlot.Charm;
            g.S.Inventory.Add(old);
            g.RefreshHeroStats(false); // worth the run's zone, wherever it was found
            for (int i = 0; i < 12; i++) g.S.Inventory.Add(ItemGen.Generate(rng, g.S.NextItemId++, Math.Max(1, zone - i % 4), 0, false, (Rarity)(2 + i % 3)));
            g.S.Ore = 1e9;
            OpenTab(1);
            if (FakeRuntime.All<Button>().Count(b => b.gameObject.name == "Slot") != hired.Count * 3) throw new Exception("hero cards should show three tiles each");
            Named("Item").onClick.Invoke();
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.Get(KeywordDef.DescLocKey(old.Keywords[0])), "keyword text on the item card");
            if (FakeRuntime.All<Button>().Count(b => b.gameObject.name == "Equip") != hired.Count) throw new Exception("one equip button per hero");
            FakeRuntime.HoverNamed("Quality"); FakeRuntime.Run(0.3f);
            ExpectText(Loc.F("gear_follows_zone", g.S.GearZone), "whose zone the numbers are");
            FakeRuntime.Unhover();
            if (Active("Refit") || Active("Heirloom")) throw new Exception("refit and heirloom are gone (12-26)");
            Shot("desk_clear_1920_gear_card");

            var before = old.Affixes[0].Type;
            Named("Reroll").onClick.Invoke();
            FakeRuntime.Run(0.07f);
            if (old.Affixes[0].Type == before || old.Rerolls != 1) throw new Exception("reroll did not change the option");
            if (!Active("Flash")) throw new Exception("nothing lit up after a reroll");
            ExpectButton(Loc.F("gear_reroll", NumberFormat.Short(g.RerollCost(old))), "the next reroll's price");
            g.S.Ore = 0;
            FakeRuntime.Run(0.5f);
            if (Named("Reroll").interactable) throw new Exception("reroll offered without ore");
            g.S.Ore = 1e9;

            FakeRuntime.Run(0.8f);
            if (Active("Flash")) throw new Exception("the glint stayed");
            OpenTab(3);
            ExpectOnScreen(Loc.Get("migrate_along"), "gear comes along, says the migrate page");
            if (FakeRuntime.All<Image>().Count(i => i.gameObject.name == "Kept") != KeepsStrip.Worn(g).Count) throw new Exception("the migrate page does not show every worn piece");
            Shot("desk_clear_1920_migrate_keeps");
            OpenTab(1);
            FakeRuntime.Run(0.3f);

            Named("Item").onClick.Invoke();
            FakeRuntime.Run(0.2f);
            Named("Equip").onClick.Invoke();
            FakeRuntime.Run(0.07f);
            if (g.S.GetEquipped((HeroClass)hired[0], ItemSlot.Charm) != old) throw new Exception("equip button did not equip");
            if (!Active("Flash")) throw new Exception("nothing lit up after equipping");
            ExpectText(Loc.F("gear_worn_by", GearTab.ShortName(g, hired[0])), "who wears it");
        });
    }

    /// <summary>
    /// Gear stays through migrations (12-26), seen: right after one the heroes not yet hired show their gear faint, under a line
    /// saying it waits; free seats have cards and buttons of their own; a pin says why a piece stays and comes off with a
    /// button; the card says how well a piece rolled; the migrate page and its question show what comes along. The longest
    /// names and the fullest card there can be, in Korean and English, at every text size.
    /// </summary>
    private static void GearStays()
    {
        var g = G; var s = g.S;
        // the party as it was: members, seats, levels and rows are not put back by OnDesk
        var members0 = s.Members.ToList(); var party0 = (long[])s.Party.Clone(); var levels0 = (int[])s.HeroLevels.Clone(); int table0 = s.ExpeditionTable;
        int focus0 = s.FocusTag, max0 = s.MaxStage; double run0 = s.RunGoldEarned, acorns0 = s.Acorns;
        OnDesk(() =>
        {
            var rng = new Rng(2026);
            s.ExpeditionTable = GameState.MaxExpeditionTable;
            for (int i = 0; i < HeroDef.Count; i++) if (s.HeroLevels[i] == 0) s.HeroLevels[i] = 5;
            Func<string, int> longest = lang =>
            {
                string was = Loc.Lang; Loc.Lang = lang;
                int best = Enumerable.Range(0, MemberDef.NameCount).OrderByDescending(n => LootArt.Width(Loc.Get(MemberDef.NameLocKey(n)), 12)).First();
                Loc.Lang = was; return best;
            };
            foreach (var lang in new[] { "en", "ko" })
            {
                var m = g.AddMember(HeroClass.EmberMage, 5, MemberTrait.Brave, KeywordTag.Hunt);
                m.NameIndex = longest(lang);
                if (!g.PlaceMember(m, lang == "en" ? 4 : 5)) throw new Exception("could not seat a rat");
            }
            // everyone dressed; the last-but-one card the fullest: legendary weapon, two keywords with the longest words, a mix of rolls
            for (int i = 0; i < g.PartySlots; i++)
                for (int k = 0; k < 3; k++)
                {
                    var it = ItemGen.Generate(rng, s.NextItemId++, s.GearZone, 0, false, (Rarity)((i + k) % 5));
                    if ((int)it.Slot != k) { k--; continue; }
                    s.SetEquippedAt(i, (ItemSlot)k, it);
                }
            var full = ItemGen.GenerateKeyworded(rng, rng, s.NextItemId++, s.GearZone, 0, Rarity.Legendary, KeywordTag.Stone, 2);
            while (full.Slot != ItemSlot.Weapon) full = ItemGen.GenerateKeyworded(rng, rng, s.NextItemId++, s.GearZone, 0, Rarity.Legendary, KeywordTag.Stone, 2);
            var wordy = KeywordDef.All.OrderByDescending(k => Loc.Get(KeywordDef.DescLocKey(k)).Length).Take(2).ToList();
            full.Keywords.Clear(); full.Keywords.AddRange(wordy);
            full.Stars = 4;
            full.MainRoll = Balance.ItemMainRollMax;
            for (int i = 0; i < full.Affixes.Count; i++)
                full.Affixes[i] = new Affix(full.Affixes[i].Type, full.Affixes[i].Value, Balance.AffixRollMin + (Balance.AffixRollMax - Balance.AffixRollMin) * new[] { 0.95, 0.65, 0.3, 0.02 }[i % 4]);
            full.Affixes[0] = new Affix(AffixType.AtkSpeedPct, 38.8, full.Affixes[0].Roll); // the longest option name
            // rerolled until the price has four digits and more, in the number style that writes it longest (QA2-12)
            full.Rerolls = 14;
            int style0 = s.NumberStyle;
            Func<int, int> priceLen = st => { NumberFormat.Style = st; return NumberFormat.Short(g.RerollCost(full)).Length; };
            s.NumberStyle = NumberFormat.Style = new[] { 0, 1, 2 }.OrderByDescending(priceLen).First();
            if (g.RerollCost(full) < 1000) throw new Exception("the check wants a price of four digits: " + g.RerollCost(full));
            if (GearTab.Grade(GearTab.RollOf(Balance.AffixRollMin, false)) != 0 || GearTab.Grade(GearTab.RollOf(Balance.AffixRollMax, false)) != 4) throw new Exception("the worst and the best roll should get the first and the last word");
            s.Inventory.Clear();
            s.Inventory.Add(full);
            var weak = ItemGen.Generate(rng, s.NextItemId++, s.GearZone, 0, false, Rarity.Common);
            weak.Slot = ItemSlot.Charm;
            s.Inventory.Add(weak);
            for (int i = 0; s.Inventory.Count < Balance.InventoryCap; i++) s.Inventory.Add(ItemGen.Generate(rng, s.NextItemId++, s.GearZone, 0, false, (Rarity)(2 + i % 3)));
            s.Ore = 1e9;
            g.RefreshHeroStats(true);

            // six on the expedition: a card each, a button each on an item from the bag; the free seat's rat can wear it
            OpenTab(1);
            if (FakeRuntime.All<Button>().Count(b => b.gameObject.name == "Slot") != 18) throw new Exception("six rats, " + FakeRuntime.All<Button>().Count(b => b.gameObject.name == "Slot") + " tiles");
            ExpectOnScreen(MemberDef.NameOf(g.SlotMember(4)), "the free seat's card");
            ExpectOnScreen(Loc.Get("stash_full"), "what a full stash does");
            if (g.NextToMelt() == null || FakeRuntime.All<Image>().Count(i => i.gameObject.name == "NextToMelt") != 1) throw new Exception("a full stash should mark the one piece that goes next");
            if (!FakeRuntime.HoverNamed("Quality") && Active("Quality")) throw new Exception("no help on the roll");
            Named("Item", 1).onClick.Invoke(); FakeRuntime.Run(0.3f);
            if (FakeRuntime.All<Button>().Count(b => b.gameObject.name == "Equip") != 6) throw new Exception("one equip button per rat on the expedition");
            Named("Equip", 4).onClick.Invoke(); FakeRuntime.Run(0.3f);
            if (s.GetEquippedAt(4, ItemSlot.Charm) != weak) throw new Exception("the free seat's rat did not put it on");
            // worse by the score, put on by hand: pinned, says so, and goes back to automatic
            if (!weak.Pinned || !Active("Pin")) throw new Exception("no pin on a piece put on by hand");
            ExpectOnScreen(Loc.Get("gear_pinned"), "why it stays");
            FakeRuntime.Run(0.8f); // the glint fades
            Shot("desk_clear_1920_gear_pinned");
            Named("Unpin").onClick.Invoke(); FakeRuntime.Run(0.3f);
            if (weak.Pinned || Active("Pin") || Active("Unpin")) throw new Exception("the pin did not come off");
            weak.Pinned = true;

            // the fullest card and everybody's names, every language and text size; the question before leaving with it
            s.MaxStage = Math.Max(max0, 20 * Balance.StagesPerZone); s.RunGoldEarned = 1e30;
            foreach (var lang in new[] { "ko", "en" })
            {
                if (Loc.Lang != lang) Runner.SetLanguage(lang);
                for (int size = 0; size < UiRoot.TextScales.Length; size++)
                {
                    MenuUi.TextSizeIndex = size;
                    FakeRuntime.Run(0.3f);
                    OpenTab(1);
                    FakeRuntime.All<Button>().Where(b => b.gameObject.name == "Item").ElementAt(s.Inventory.IndexOf(full)).onClick.Invoke();
                    FakeRuntime.Run(0.3f);
                    int bars = FakeRuntime.All<Image>().Count(i => i.gameObject.name == "RollFill");
                    if (bars != 2 + full.Affixes.Count) throw new Exception("roll bars: " + bars);
                    Shot("desk_clear_1920_gear_roll_" + lang + "_" + size);
                    OpenTab(3);
                    if (FakeRuntime.All<Image>().Count(i => i.gameObject.name == "Kept") != 18) throw new Exception("the migrate page does not show all 18 pieces");
                    Named("Migrate").onClick.Invoke();
                    FakeRuntime.Run(0.3f);
                    if (FakeRuntime.All<Image>().Count(i => i.gameObject.name == "Kept") != 36) throw new Exception("the question before migrating does not show the gear");
                    ExpectOnScreen(Loc.Get("migrate_leave"), "what stays behind");
                    Shot("desk_clear_1920_migrate_ask_" + lang + "_" + size);
                    FakeRuntime.All<Button>().First(b => b.gameObject.name == "Cancel").onClick.Invoke();
                    FakeRuntime.Run(0.1f);
                }
            }

            s.NumberStyle = NumberFormat.Style = style0;

            // just migrated: one hero back, the others' gear waits, faint; the free seats came along
            var stone = KeywordDef.OfTag(KeywordTag.Stone).Take(2).ToList();
            foreach (int i in new[] { 1, 2 }) { var k = s.GetEquippedAt(i, ItemSlot.Armor).Keywords; k.Clear(); k.AddRange(stone); }
            s.HeroLevels[0] = 1; for (int i = 1; i < HeroDef.Count; i++) s.HeroLevels[i] = 0;
            g.RefreshHeroStats(true);
            // the build stays on the synergy strip, its waiting tiers faint; the fight has none of them yet (QA2-01)
            if (g.BuildTagTier(KeywordTag.Stone) < 2 || g.TagTier(KeywordTag.Stone) != 0) throw new Exception("the check wants a stone build that waits: " + g.BuildTagCount(KeywordTag.Stone) + " / " + g.TagCount(KeywordTag.Stone));
            OpenTab(1);
            if (FakeRuntime.All<Image>().Count(i => i.gameObject.name == "PipWaits") < 2) throw new Exception("waiting tiers are not on the synergy strip");
            ExpectText(Loc.Get(KeywordDef.TagLocKey(KeywordTag.Stone)) + " ", "the waiting build's chip");
            if (!GearTab.SynergyTip(g, KeywordTag.Stone).Contains(Loc.Get("gear_synergy_soon"))) throw new Exception("the tip does not say the tier waits");
            foreach (var lang in new[] { "ko", "en" })
            {
                if (Loc.Lang != lang) Runner.SetLanguage(lang);
                // without the table, as after a first migration: the keeper alone, nine pieces waiting (QA2-13)
                int table = s.ExpeditionTable;
                s.ExpeditionTable = 0; g.RefreshHeroStats(false);
                MenuUi.TextSizeIndex = 1;
                FakeRuntime.Run(0.3f);
                OpenTab(1);
                if (FakeRuntime.All<Button>().Count(b => b.gameObject.name == "Slot") != 3 || FakeRuntime.All<Button>().Count(b => b.gameObject.name == "WaitSlot") != 9) throw new Exception("the keeper alone: three worn, nine waiting");
                Shot("desk_clear_1920_gear_after_migration_" + lang);
                s.ExpeditionTable = table; g.RefreshHeroStats(false);
                foreach (int size in new[] { 1, 3 })
                {
                    MenuUi.TextSizeIndex = size;
                    FakeRuntime.Run(0.3f);
                    OpenTab(1);
                    ExpectOnScreen(Loc.Get("gear_waiting"), "waiting gear's line");
                    int waiting = FakeRuntime.All<Button>().Count(b => b.gameObject.name == "WaitSlot"), worn = FakeRuntime.All<Button>().Count(b => b.gameObject.name == "Slot");
                    if (waiting != 9 || worn != 9) throw new Exception("after a migration: " + worn + " worn and " + waiting + " waiting tiles");
                    Named("WaitSlot").onClick.Invoke(); FakeRuntime.Run(0.3f);
                    ExpectOnScreen(Loc.F("gear_waits_for", GearTab.ShortName(g, 1)), "whom it waits for");
                    Shot("desk_clear_1920_gear_waiting_" + lang + "_" + size);
                }
            }
            s.HeroLevels[1] = 1; g.RefreshHeroStats(false); FakeRuntime.Run(0.3f);
            if (FakeRuntime.All<Button>().Count(b => b.gameObject.name == "WaitSlot") != 6) throw new Exception("a hero came back and its gear still waits");

            s.Members.Clear(); s.Members.AddRange(members0);
            Array.Copy(party0, s.Party, party0.Length); Array.Copy(levels0, s.HeroLevels, levels0.Length);
            s.ExpeditionTable = table0; s.FocusTag = focus0; s.MaxStage = max0; s.RunGoldEarned = run0; s.Acorns = acorns0;
        });
        g.RefreshHeroStats(true);
        g.Events.Clear();
    }

    private static Item Starred(Item it, int stars)
    {
        int zone = it.Zone;
        it.Stars = stars; it.Zone = 0;
        ItemGen.Rescale(it, zone);
        return it;
    }

    /// <summary>
    /// Stars of gear (gear-share-plan 4-6): on the tiles, on the picked piece's card (with the longest words and figures), over
    /// the cards, in the notice of an upgrade (one a minute, the best one; only big ones with "important only"), and the line
    /// for keyword gear a full bag melted.
    /// </summary>
    private static void GearStars()
    {
        var g = G; var s = g.S;
        int stage0 = s.Stage, max0 = s.MaxStage; double end0 = s.EndingPlayTime; bool ended0 = s.EndingReached;
        OnDesk(() =>
        {
            var rng = new Rng(77);
            s.MaxStage = Math.Max(s.MaxStage, 59 * Balance.StagesPerZone); s.Stage = 58 * Balance.StagesPerZone + 1; s.EndingReached = false;
            g.RefreshHeroStats(false);
            int cap = ItemGen.StarCap(s.Zone), lo = ItemGen.StarFloor(s.Zone);
            if (cap != 5 || lo != 2) throw new Exception("the check wants the last land before the ending: stars " + lo + ".." + cap);
            var hired = Enumerable.Range(0, HeroDef.Count).Where(i => g.SlotHired(i)).ToList();
            for (int i = 0; i < hired.Count; i++)
                for (int k = 0; k < 3; k++)
                {
                    var it = ItemGen.Generate(rng, s.NextItemId++, s.GearZone, 0, false, (Rarity)(2 + (i + k) % 3));
                    if ((int)it.Slot != k) { k--; continue; }
                    s.SetEquippedAt(hired[i], (ItemSlot)k, Starred(it, new[] { 0, 2, 5 }[(i + k) % 3]));
                }
            s.Inventory.Clear();
            var pieces = new List<Item>();
            foreach (int n in new[] { 5, 14, 0 }) // a row of stars, more than a row takes, none
            {
                Item it;
                do it = ItemGen.GenerateKeyworded(rng, rng, s.NextItemId++, s.GearZone, 0, Rarity.Legendary, KeywordTag.Stone, 2); while (it.Slot != ItemSlot.Weapon);
                pieces.Add(Starred(it, n)); s.Inventory.Add(it);
            }
            g.RefreshHeroStats(true); g.Events.Clear();
            foreach (var lang in new[] { "ko", "en" })
            {
                if (Loc.Lang != lang) Runner.SetLanguage(lang);
                for (int size = 0; size < UiRoot.TextScales.Length; size++)
                {
                    MenuUi.TextSizeIndex = size;
                    FakeRuntime.Run(0.3f);
                    OpenTab(1);
                    int worn = 0; foreach (var it in s.Equipped) if (it != null && it.Stars > 0) worn++;
                    int chips = FakeRuntime.All<Image>().Count(i => i.gameObject.name == "Stars");
                    if (chips != worn + 2) throw new Exception("star chips: " + chips + " for " + (worn + 2) + " pieces with stars");
                    ExpectOnScreen(Loc.F("gear_stars_zone", lo, cap), "the stars found here");
                    if (size < 3) ExpectText(Loc.F("gear_stars_after", cap + 1), "where the next star is");
                    Named("Item", size == 1 ? 0 : 1).onClick.Invoke();
                    FakeRuntime.Run(0.3f);
                    ExpectOnScreen(Loc.F("gear_stars_here", lo, cap), "the range on the card");
                    if (size == 1) ExpectOnScreen("★★★★★", "a star each");
                    WholePixels("gear stars " + lang + " " + size);
                    Shot("desk_clear_1920_gear_stars_" + lang + "_" + size);
                }
            }
            s.EndingReached = true;
            MenuUi.TextSizeIndex = 1; FakeRuntime.Run(0.3f); OpenTab(1);
            ExpectText(Loc.F("gear_stars_next", 61, cap + 1), "after the ending the zone is named");
            MenuUi.SetPanelOpen(false, -1);

            // the notices, the longest name on the longest rat's seat
            FakeRuntime.Run(200f, 4); // any held line of the tour is old by now
            var best = pieces[1];
            foreach (var lang in new[] { "en", "ko" })
            {
                Runner.SetLanguage(lang);
                best.NameSeed = Enumerable.Range(0, Loc.Get("wname_0").Split('|').Length).OrderByDescending(n => Loc.Get("wname_0").Split('|')[n].Length).First();
                int seat = hired.OrderByDescending(i => GearTab.ShortName(g, i).Length).First();
                var worn = s.GetEquippedAt(seat, ItemSlot.Weapon);
                s.SetEquippedAt(seat, ItemSlot.Weapon, best);
                Func<Item, double, GameEvent> up = (it, v) => new GameEvent { Type = GameEventType.GearUpgraded, A = (int)g.SlotClass(seat), Slot = seat, V = v, S = it.Id + ":" + it.Stars + ":d" };
                FakeRuntime.Run(200f, 4);
                RunnerEvent(up(best, 13.34));
                RunnerEvent(new GameEvent { Type = GameEventType.BagOverflow, A = 4, V = 12345, S = best.Id + ":0:" + best.NameSeed });
                FakeRuntime.Run(0.4f);
                ExpectOnScreen(Loc.F("gear_upgrade_gain", Loc.Get("gear_upgrade_dmg"), NumberFormat.Short(1234)).Split(' ').Last(), "upgrade notice");
                ExpectOnScreen(Loc.F("bag_overflow", "", "").Split(':')[0], "overflow notice");
                Shot("desk_clear_1920_gear_news_" + lang);
                // within the minute: held, then only the best of them; the bag's sums up
                RunnerEvent(up(best, 1.2)); RunnerEvent(up(best, 1.77)); RunnerEvent(up(best, 1.3));
                RunnerEvent(new GameEvent { Type = GameEventType.BagOverflow, A = 2, V = 10, S = "1:1:3" });
                RunnerEvent(new GameEvent { Type = GameEventType.BagOverflow, A = 2, V = 15, S = "2:2:3" });
                FakeRuntime.Run(20f, 10);
                ExpectNoText("+77%", "a second upgrade notice within the minute");
                bool told = false, other = false, sum = false;
                for (int i = 0; i < 400; i++)
                {
                    FakeRuntime.Run(0.5f, 10);
                    foreach (var t in FakeRuntime.All<Text>()) { told |= t.text.Contains("+77%"); other |= t.text.Contains("+20%") || t.text.Contains("+30%"); sum |= t.text.Contains(Loc.F("bag_overflow_n", 2, 25)); }
                }
                if (!told || other || !sum) throw new Exception("held news: best " + told + ", lesser ones " + other + ", bag's sum " + sum);
                // out of a chest: the chest's line says the gain too, not two lines for one thing
                FakeRuntime.Run(70f, 4);
                long next = s.NextItemId; s.NextItemId = best.Id + 1;
                RunnerEvent(up(best, 13.34));
                RunnerEvent(new GameEvent { Type = GameEventType.ChestOpened, V = 1, S = "2" });
                FakeRuntime.Run(0.4f);
                ExpectOnScreen(Loc.Get("chest_title"), "chest line");
                if (FakeRuntime.All<Text>().Count(t => t.text.Contains(NumberFormat.Short(1234) + "%")) != 1) throw new Exception("a chest's upgrade should be told once");
                Shot("desk_clear_1920_gear_news_chest_" + lang);
                s.NextItemId = next;
                s.SetEquippedAt(seat, ItemSlot.Weapon, worn);
            }
            bool quiet0 = UiRoot.QuietToasts;
            UiRoot.QuietToasts = true;
            FakeRuntime.Run(70f, 4);
            s.SetEquippedAt(hired[0], ItemSlot.Weapon, best);
            RunnerEvent(new GameEvent { Type = GameEventType.GearUpgraded, Slot = hired[0], V = 1.4, S = best.Id + ":5:h" });
            FakeRuntime.Run(0.4f);
            ExpectNoText("+40%", "a small upgrade with important only");
            RunnerEvent(new GameEvent { Type = GameEventType.GearUpgraded, Slot = hired[0], V = 1.6, S = best.Id + ":5:h" });
            FakeRuntime.Run(0.4f);
            ExpectOnScreen("+60%", "a big upgrade with important only");
            UiRoot.QuietToasts = quiet0;
            s.Stage = stage0; s.MaxStage = max0; s.EndingReached = ended0; s.EndingPlayTime = end0;
        });
        g.Events.Clear();
    }

    /// <summary>The text size changes with the menu open (the settings row, or a window made smaller): the pictures follow at once.</summary>
    private static void TextSizeLive()
    {
        OnDesk(() =>
        {
            for (int tab = 1; tab < 6; tab++)
                for (int size = 0; size < UiRoot.TextScales.Length; size++)
                {
                    MenuUi.SetPanelOpen(true, tab);
                    MenuUi.TextSizeIndex = size;
                    FakeRuntime.Run(0.3f);
                    WholePixels("tab " + tab + ", text size " + size + " set while open");
                }
        });
    }

    /// <summary>
    /// UI-22 on every shot of this file: a picture in the menu is drawn at whole screen pixels per art pixel, also right after
    /// the text size changed under an open menu.
    /// </summary>
    private static void WholePixels(string shot)
    {
        var menu = FakeRuntime.All<Image>().FirstOrDefault(i => i.gameObject.name == "TabColumn");
        if (menu == null) return;
        var top = menu.transform.parent;
        foreach (var img in FakeRuntime.All<Image>())
        {
            if (!img.enabled || img.sprite == null || img.type != Image.Type.Simple || !Under(img.transform, top)) continue;
            var a = img.sprite.rect; var r = img.rectTransform.WorldRect;
            if (a.width < 2 || a.height < 2) continue;
            float kx = r.width * FakeRuntime.CanvasScale / a.width, ky = r.height * FakeRuntime.CanvasScale / a.height;
            if (kx < 0.99f || Mathf.Abs(kx - Mathf.Round(kx)) > 0.02f || Mathf.Abs(kx - ky) > 0.02f)
                throw new Exception(shot + ": " + img.gameObject.name + " (" + img.sprite.name + ") at x" + kx.ToString("0.00") + " / x" + ky.ToString("0.00"));
        }
    }

    // an empty plot shows what will stand there, faintly; it goes once the building does
    private static void EmptyPlots()
    {
        OnDesk(() =>
        {
            var was = (int[])G.S.Buildings.Clone();
            for (int i = 0; i < was.Length; i++) G.S.Buildings[i] = i < 2 ? 0 : 3;
            OpenTab(2);
            int ghosts = FakeRuntime.All<Image>().Count(i => i.gameObject.name == "Ghost" && i.enabled);
            if (ghosts != 2) throw new Exception("ghost buildings on empty plots: " + ghosts);
            Shot("desk_clear_1920_village_plots");
            Array.Copy(was, G.S.Buildings, was.Length);
        });
    }

    // tabs: the open one stands out; a dot says why on hover, and waiting acorns are no dot while auto-migrate is on
    private static void TabDots()
    {
        OnDesk(() =>
        {
            var g = G;
            OpenTab(5);
            var on = Named("Tab5").GetComponentsInKids<Image>("Band");
            if (!on.enabled || Named("Tab1").GetComponentsInKids<Image>("Band").enabled) throw new Exception("the open tab is not marked");
            float lit = Lum(Named("Tab5")), dark = Lum(Named("Tab1"));
            if ((Math.Max(lit, dark) + 0.05) / (Math.Min(lit, dark) + 0.05) < 1.8) throw new Exception("the open tab looks like the others: " + lit + " / " + dark);

            double cost = Game.BuildingCost(g.S.Buildings[0]);
            g.S.Ore = cost;
            FakeRuntime.Run(0.3f);
            Named("Tab2").GetComponent<TooltipSource>().OnPointerEnter(null);
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.F("badge_building", Loc.Get("bld_0") + " " + NumberFormat.Short(cost)), "why the village has a dot");
            Shot("desk_clear_1920_tab_reason");
            FakeRuntime.Unhover();
            g.S.Ore = 0;
            if (PanelView.BadgeStates(g)[2]) throw new Exception("village dot without ore");

            double run = g.S.RunGoldEarned, acorns = g.S.Acorns; int max = g.S.MaxStage; bool auto = g.S.AutoMigrate; var trad = (int[])g.S.Traditions.Clone();
            g.S.MaxStage = Math.Max(max, 20 * Balance.StagesPerZone); g.S.RunGoldEarned = 1e30; g.S.Acorns = 0; g.S.AutoMigrate = false;
            for (int i = 0; i < 3; i++) g.S.Traditions[i] = 0;
            if (!PanelView.BadgeStates(g)[3]) throw new Exception("no migrate dot with acorns waiting");
            g.S.AutoMigrate = true;
            if (PanelView.BadgeStates(g)[3]) throw new Exception("migrate dot while auto-migrate looks after it: " + PanelView.BadgeReasons(g)[3]);
            g.S.MaxStage = max; g.S.RunGoldEarned = run; g.S.Acorns = acorns; g.S.AutoMigrate = auto; Array.Copy(trad, g.S.Traditions, 3);

            if (!FakeRuntime.HoverNamed("Value")) throw new Exception("the amounts have no help");
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.Get("res_gold_tip").Split('\n')[1], "what gold is for");
            FakeRuntime.Unhover();
        });
    }

    private static float Lum(Component c)
    {
        var img = c.GetComponent<Image>();
        Color v = img.color;
        if (img.sprite != null)
        {
            var px = img.sprite.Texture.Pixels[img.sprite.Texture.Pixels.Length / 2 + img.sprite.Texture.Width / 2]; // its middle
            v = new Color(px.r / 255f, px.g / 255f, px.b / 255f, 1);
        }
        return (float)(0.2126 * Math.Pow(v.r, 2.2) + 0.7152 * Math.Pow(v.g, 2.2) + 0.0722 * Math.Pow(v.b, 2.2));
    }

    private static T GetComponentsInKids<T>(this Component c, string name) where T : Component
    {
        return FakeRuntime.All<T>().First(x => x.gameObject.name == name && Under(x.transform, c.transform));
    }
}
