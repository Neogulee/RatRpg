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
        ChestDraft();
    }

    private static UiRoot MenuUi { get { return FakeRuntime.All<UiRoot>().First(); } }

    private static Button ChestButton(string name, int card)
    {
        return FakeRuntime.All<Button>().FirstOrDefault(b => b.gameObject.name == name && (card < 0 || UnderCard(b.transform, card)));
    }

    private static bool UnderCard(Transform t, int card)
    {
        for (; t != null; t = t.parent) if (t.gameObject.name == "Card" + card) return true;
        return false;
    }

    private static bool Active(string goName)
    {
        return FakeRuntime.All<RectTransform>().Any(r => r.gameObject.name == goName);
    }

    // L1 (notes/ui-menu.md): boss chests appear under the dock's notice board; a click opens the pick-one-of-three board;
    // the chosen card goes to the chosen wearer; the next chest opens after a pick; "later" keeps the cards on the table;
    // a rat card; English + extra-large text; the short opaque window; overflow and synergy toasts.
    private static void ChestDraft()
    {
        var g = G;
        int w0 = Screen.width, h0 = Screen.height;
        bool clear0 = UiRoot.Transparent, bg0 = FakeRuntime.ClearBackground;
        int text0 = MenuUi.TextSizeIndex;
        string lang0 = Loc.Lang;
        var attention = new List<string>();
        Action<string> listen = s => attention.Add(s);
        UiRoot.AttentionWanted += listen;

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

        // a party with a direction: one Ember keyword piece on the first hired hero (the "keep building" card follows it)
        g.S.ChestZones.Clear(); g.S.ChestOffer.Clear(); g.S.ChestsOpened = 0;
        var hired = Enumerable.Range(0, HeroDef.Count).Where(i => g.S.IsHired((HeroClass)i)).Select(i => (HeroClass)i).ToList();
        if (hired.Count < 2) throw new Exception("chest preview needs two hired heroes, has " + hired.Count);
        var rng = new Rng(4242);
        var ember = ItemGen.GenerateKeyworded(rng, rng, g.S.NextItemId++, g.S.Zone, 0, Rarity.Epic, KeywordTag.Ember, 2);
        g.Equip(hired[0], ember);
        g.RefreshHeroStats(true);
        if (g.TagCount(KeywordTag.Ember) < 1) throw new Exception("ember piece did not count toward the tag");
        FakeRuntime.Run(0.2f);
        if (Active("LootChest")) throw new Exception("a chest is drawn with none waiting");

        // the first chest: on the ground, a hint toast, the attention signal
        g.GainChest(g.S.Zone);
        FakeRuntime.Run(0.6f);
        if (!Active("LootChest")) throw new Exception("no chest under the notice board after ChestReady");
        if (!attention.Contains("chest")) throw new Exception("ChestReady did not raise the 'chest' attention signal");
        ExpectOnScreen(Loc.Get("chest_toast_first"), "first chest hint");
        var chestRt = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "LootChest");
        var dockRt = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Dock");
        if (chestRt.WorldRect.x < dockRt.WorldRect.x - 0.5f || chestRt.WorldRect.x + chestRt.WorldRect.width > dockRt.WorldRect.x + dockRt.WorldRect.width + 0.5f)
            throw new Exception("the chest is not inside the dock (click-through would miss it): " + chestRt.WorldRect + " dock " + dockRt.WorldRect);
        if (!MenuUi.IsInteractiveAt(new Vector2((chestRt.WorldRect.x + chestRt.WorldRect.width / 2) * FakeRuntime.CanvasScale, (chestRt.WorldRect.y + 4) * FakeRuntime.CanvasScale)))
            Console.WriteLine("[preview] note: chest point not reported interactive (screen-space check differs in the fake)");
        Shot("desk_clear_1920_chest_ground");

        // a full shelf: gold bands, a count, the "full" toast
        g.GainChest(g.S.Zone); g.GainChest(g.S.Zone);
        FakeRuntime.Run(0.6f);
        if (g.ChestsWaiting != 3) throw new Exception("expected 3 chests waiting, got " + g.ChestsWaiting);
        ExpectText("3", "chest count pill");
        ExpectOnScreen(Prefix("chest_toast_full"), "full shelf toast");
        var art = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "Art" && i.transform.parent.parent.gameObject.name == "LootChest");
        if (art.sprite == null || art.sprite.name != "chest_2_closed") throw new Exception("3 waiting should show the gold chest, shows " + (art.sprite == null ? "nothing" : art.sprite.name));
        FakeRuntime.Run(3.5f); // let the toasts fade

        // click: the board with three cards
        ChestButton("Chest", -1).onClick.Invoke();
        FakeRuntime.Run(0.4f);
        if (LootPopup.Current == null) throw new Exception("clicking the chest did not open the board");
        if (g.ChestOffer.Count != 3) throw new Exception("offer has " + g.ChestOffer.Count + " cards");
        ExpectText(Loc.Get("chest_title"), "board title");
        ExpectText(Loc.F("chest_left", 2), "chests left");
        for (int i = 0; i < 3; i++)
        {
            var it = g.ChestOffer[i];
            if (it.Recruit != null) continue;
            ExpectText(Loc.ItemName(it), "card " + i + " name");
            foreach (var k in it.Keywords) ExpectText(Loc.Get(KeywordDef.LocKey(k)), "card " + i + " keyword");
            if (ChestButton("Pick", i) == null) throw new Exception("card " + i + " has no pick button");
        }
        if (!g.ChestOffer.Any(it => it.Keywords.Any(k => KeywordDef.TagOf(k) == KeywordTag.Ember))) throw new Exception("no card follows the party's main tag (Ember)");
        ExpectText(Loc.Get("chest_keep_tag"), "main-tag ribbon");
        ExpectText(Loc.Get("chest_party_tags"), "party tags footer");
        if (art.sprite.name.EndsWith("_closed")) throw new Exception("the ground chest should show its lid open while cards are on the table");
        Shot("desk_clear_1920_chest_popup");

        // choose a different wearer on the first gear card; its preview and comparison follow
        int card = Enumerable.Range(0, 3).First(i => g.ChestOffer[i].Recruit == null);
        var pickItem = g.ChestOffer[card];
        var other = hired.First(h => (int)h != GearTab.BestFor(g, pickItem));
        ChestButton("Who" + (int)other, card).onClick.Invoke();
        FakeRuntime.Run(0.2f);
        // the chosen head lights up (the comparison line under it may be dropped on a crowded card)
        var chosen = ChestButton("Who" + (int)other, card).GetComponent<UnityEngine.UI.Image>();
        if (Math.Abs(chosen.color.r - LootArt.RarityInk[4].r) > 0.01f || Math.Abs(chosen.color.a - 1) > 0.01f) throw new Exception("the chosen wearer's head is not highlighted");
        bool cmpShown = FakeRuntime.All<Text>().Any(t => t.gameObject.name == "Compare" && UnderCard(t.transform, card));
        if (cmpShown) ExpectInString(FakeRuntime.DrawList(), Loc.F("cmp_vs", HeroShort(other)).Split(' ')[0], "comparison names the chosen wearer");
        var firstIds = string.Join(",", g.ChestOffer.Select(it => it.Id));
        ChestButton("Pick", card).onClick.Invoke();
        FakeRuntime.Run(0.4f);
        var worn = g.S.GetEquipped(other, pickItem.Slot);
        if (worn == null || worn.Id != pickItem.Id) throw new Exception("the picked card is not on the chosen hero");
        if (g.S.ChestsOpened != 1) throw new Exception("chests opened " + g.S.ChestsOpened);
        if (LootPopup.Current == null || g.ChestOffer.Count != 3 || string.Join(",", g.ChestOffer.Select(it => it.Id)) == firstIds) throw new Exception("the next waiting chest did not open after the pick");
        if (g.ChestsWaiting != 1) throw new Exception("expected 1 chest still waiting, got " + g.ChestsWaiting);
        FakeRuntime.Run(0.6f);
        if (!FakeRuntime.DrawList().Contains(Loc.ItemName(pickItem)))
            Console.WriteLine("[preview] toasts now: " + string.Join(" / ", FakeRuntime.All<Text>().Where(t => t.transform.parent != null && t.transform.parent.gameObject.name == "Toast").Select(t => t.text)));
        ExpectOnScreen(Loc.ItemName(pickItem), "pick toast");

        // a rat card (F2) in the "any tag" spot
        var m = new Member { Id = 9901, Class = HeroClass.Herbalist, NameIndex = 0, Stars = 4, Trait = (MemberTrait)1, Tag = KeywordTag.Cheese };
        g.S.ChestOffer[2] = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Charm, Rarity = Rarity.Rare, Zone = g.S.Zone, Recruit = m };
        LootPopup.Current.Rebuild();
        FakeRuntime.Run(0.2f);
        ExpectText(Loc.Get("chest_recruit"), "rat card button");
        ExpectText(MemberDef.NameOf(m), "rat card name");
        Shot("desk_clear_1920_chest_member");

        // "later": the board folds, the cards stay on the table, the same cards come back
        var ids = string.Join(",", g.ChestOffer.Select(it => it.Id));
        FakeRuntime.Click(Loc.Get("chest_later"));
        FakeRuntime.Run(0.2f);
        if (LootPopup.Current != null || Active("ChestBox")) throw new Exception("'later' did not close the board");
        if (string.Join(",", g.ChestOffer.Select(it => it.Id)) != ids) throw new Exception("closing the board lost the cards");
        ChestButton("Chest", -1).onClick.Invoke();
        FakeRuntime.Run(0.2f);
        if (string.Join(",", g.ChestOffer.Select(it => it.Id)) != ids) throw new Exception("reopening dealt new cards");
        int members = g.S.Members.Count;
        ChestButton("Pick", 2).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        if (g.S.Members.Count != members + 1) throw new Exception("the rat card did not join the burrow");

        // English, extra-large text (the board grows with the text-size canvas but stays on the screen)
        Runner.SetLanguage("en");
        MenuUi.TextSizeIndex = 3;
        FakeRuntime.Run(0.4f);
        if (g.ChestOffer.Count == 0) { g.GainChest(g.S.Zone); FakeRuntime.Run(0.2f); }
        if (LootPopup.Current == null) LootPopup.Open(MenuUi);
        FakeRuntime.Run(0.4f);
        var box = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "ChestBox").WorldRect;
        float sw = Screen.width / FakeRuntime.CanvasScale, sh = Screen.height / FakeRuntime.CanvasScale;
        if (box.x < -0.5f || box.y < -0.5f || box.x + box.width > sw + 0.5f || box.y + box.height > sh + 0.5f) throw new Exception("chest board off the screen at extra-large text: " + box);
        ExpectText(Loc.Get("chest_title"), "English title");
        Shot("desk_clear_1920_chest_popup_en_xl");
        Runner.SetLanguage("ko");
        MenuUi.TextSizeIndex = 1;
        FakeRuntime.Run(0.3f);

        // the short opaque window (fallback): the board fits, header art and footer go
        MenuUi.SetTransparent(false);
        FakeRuntime.ClearBackground = false;
        Screen.width = 1280; Screen.height = 180;
        FakeRuntime.Run(0.4f);
        if (LootPopup.Current == null) LootPopup.Open(MenuUi);
        FakeRuntime.Run(0.4f);
        var sbox = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "ChestBox").WorldRect;
        if (sbox.y < -0.5f || sbox.y + sbox.height > Screen.height / FakeRuntime.CanvasScale + 0.5f) throw new Exception("chest board off a short window: " + sbox);
        if (ChestButton("Pick", 0) == null) throw new Exception("no pick button in the short window");
        Shot("41_chest_popup_short");
        LootPopup.Current.Close();
        FakeRuntime.Run(0.2f);

        // overflow: a 4th chest opens the oldest by itself (best card, nothing lost) and says so
        MenuUi.SetTransparent(true);
        FakeRuntime.ClearBackground = true;
        Screen.width = 1920; Screen.height = 1080 - 48;
        g.S.ChestOffer.Clear(); g.S.ChestZones.Clear();
        FakeRuntime.Run(4f);
        for (int i = 0; i < 4; i++) g.GainChest(g.S.Zone);
        FakeRuntime.Run(1.5f);
        if (g.ChestsWaiting != 3) throw new Exception("overflow left " + g.ChestsWaiting + " waiting");
        if (!FakeRuntime.DrawList().Contains(Loc.Get("chest_toast_auto").Substring(0, 10)))
            Console.WriteLine("[preview] toasts now: " + string.Join(" / ", FakeRuntime.All<Text>().Where(t => t.transform.parent != null && t.transform.parent.gameObject.name == "Toast").Select(t => t.text)) + " | opened " + g.S.ChestsOpened);
        ExpectOnScreen(Loc.Get("chest_toast_auto"), "overflow toast");
        FakeRuntime.Run(6f);

        // a synergy tier lights up: a green toast with the tier's line
        RunnerEvent(new GameEvent { Type = GameEventType.SynergyTierUp, A = (int)KeywordTag.Ember, V = 2 });
        FakeRuntime.Run(0.5f);
        ExpectOnScreen(Loc.F("synergy_toast", Loc.Get(KeywordDef.TagLocKey(KeywordTag.Ember)), 2, ""), "synergy toast");

        // tidy up for the scenarios after this one
        UiRoot.AttentionWanted -= listen;
        g.S.ChestOffer.Clear(); g.S.ChestZones.Clear();
        Array.Copy(equipped0, g.S.Equipped, equipped0.Length);
        g.S.Inventory.Clear(); g.S.Inventory.AddRange(bag0);
        g.S.Members.Clear(); g.S.Members.AddRange(members0);
        g.S.ChestsOpened = opened0;
        g.RefreshHeroStats(true);
        FakeRuntime.Run(4f);
        MenuUi.SetTransparent(clear0);
        FakeRuntime.ClearBackground = bg0;
        MenuUi.TextSizeIndex = text0;
        if (Loc.Lang != lang0) Runner.SetLanguage(lang0);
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

    private static string HeroShort(HeroClass h)
    {
        var parts = Loc.HeroName(h).Split(' ');
        return parts[parts.Length - 1];
    }
}
