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

}
