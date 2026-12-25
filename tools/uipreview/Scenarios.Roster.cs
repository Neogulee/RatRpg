using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

/// <summary>Checks and shots of stream B3 (roster screens, notes/ui-roster.md). Called once from Main after the UI tour; add your scenarios here.</summary>
public static partial class PreviewProgram
{
    private static void RosterScenarios()
    {
        // the burrow as it was: everything here is put back at the end so later scenarios see the usual game
        var s = G.S;
        var members0 = s.Members.Select(m => m.Clone()).ToList();
        var party0 = (long[])s.Party.Clone();
        var levels0 = (int[])s.HeroLevels.Clone();
        var back0 = (bool[])s.BackRow.Clone();
        long next0 = s.NextMemberId;
        var board0 = s.Board.Select(m => m.Clone()).ToList();
        var nursery0 = s.Nursery.ToList();
        double acorns0 = s.Acorns, boardAt0 = s.BoardRefreshAt;
        int prest0 = s.Prestiges;
        // keyword gear off for the tour: chests put it on by themselves since 12-19 (notes/game-feel.md 5), and the
        // header's tag counts below are about the members' own tags
        var equipped0 = (Item[])s.Equipped.Clone();
        for (int i = 0; i < s.Equipped.Length; i++) if (s.Equipped[i] != null && s.Equipped[i].HasKeywords) s.Equipped[i] = null;
        G.RefreshHeroStats(false);
        int w0 = Screen.width, h0 = Screen.height;
        double keys0 = s.ChestKeys;
        var ui = FakeRuntime.All<UiRoot>().First();
        bool clear0 = UiRoot.Transparent, bg0 = FakeRuntime.ClearBackground;
        string lang0 = Loc.Lang;
        try
        {
            ui.SetTransparent(true);
            FakeRuntime.ClearBackground = true;
            Screen.width = 1920; Screen.height = 1080 - 48; // the menu window of the full-height transparent mode
            // The fight stands still for the tour. It used to run on behind the menu, and what it did depended on the seed: a boss
            // chest with a rat in it joined while the hire was being counted, a burst of its notices kept the merge line waiting.
            // The one hand-made step (RosterTick) can't open a chest either.
            RosterHoldFight(true);
            s.ChestKeys = -1000;
            RosterCalm();
            RosterParty();
            RosterRecruit();
            RosterCampAndRows();
            RosterLevelRow();
            RosterTextSizes();
            RosterRefreshCost();
        }
        finally
        {
            RosterHoldFight(false);
            s.ChestKeys = keys0;
            Runner.SetLanguage(lang0);
            s.Members.Clear(); s.Members.AddRange(members0);
            Array.Copy(party0, s.Party, party0.Length);
            Array.Copy(levels0, s.HeroLevels, levels0.Length);
            Array.Copy(back0, s.BackRow, back0.Length);
            s.NextMemberId = next0;
            s.Board.Clear(); s.Board.AddRange(board0);
            s.Nursery.Clear(); s.Nursery.AddRange(nursery0);
            s.Acorns = acorns0; s.BoardRefreshAt = boardAt0; s.Prestiges = prest0;
            Array.Copy(equipped0, s.Equipped, equipped0.Length);
            RosterNotices.BoardNews = false;
            G.RefreshHeroStats(false);
            ui = FakeRuntime.All<UiRoot>().First();
            ui.SetTransparent(clear0);
            FakeRuntime.ClearBackground = bg0;
            Screen.width = w0; Screen.height = h0;
            FakeRuntime.Run(0.3f);
        }
    }

    /// <summary>Stop / restart GameRunner's own game steps (its step clock far behind = no step is due). Clicks still act at once.</summary>
    private static void RosterHoldFight(bool hold)
    {
        var acc = typeof(RatRpg.Unity.GameRunner).GetField("_acc", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (acc == null) throw new Exception("roster: GameRunner's step clock (_acc) was renamed");
        acc.SetValue(Runner, hold ? -100000f : 0f);
    }

    /// <summary>No notice on screen or waiting: what comes next is the scenario's own.</summary>
    private static void RosterCalm()
    {
        G.Events.Clear();
        var q = typeof(UiRoot).GetField("_toastQueue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (q == null) throw new Exception("roster: UiRoot's notice queue (_toastQueue) was renamed");
        ((Queue<KeyValuePair<string, float>>)q.GetValue(FakeRuntime.All<UiRoot>().First())).Clear();
        ClearNotices();
    }

    /// <summary>A notice may wait its turn behind three others (UiRoot.ToastMinRead): look for up to 3 seconds.</summary>
    private static void ExpectNotice(string text, string what)
    {
        for (int k = 0; k < 30 && !FakeRuntime.DrawList().Contains(text); k++) FakeRuntime.Run(0.1f);
        ExpectText(text, what);
    }

    private static PartyTab RosterTab()
    {
        return (PartyTab)typeof(PanelView).GetField("_tab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(FakeRuntime.All<PanelView>().First());
    }

    /// <summary>The n-th active button with this object name (cards are built digger, slinger, herbalist, mage).</summary>
    private static UnityEngine.UI.Button RosterButton(string name, int n = 0)
    {
        var b = FakeRuntime.All<UnityEngine.UI.Button>().Where(x => x.gameObject.name == name).Skip(n).FirstOrDefault();
        if (b == null) throw new Exception("roster: no button '" + name + "' #" + n);
        return b;
    }

    // F1: cards by member (stars, quirk, tag, row), the swap list (send / merge, arrival level, tag change), events
    private static void RosterParty()
    {
        var g = G;
        for (int i = 0; i < HeroDef.Count; i++) if (!g.S.IsHired((HeroClass)i)) throw new Exception("roster: expected every class hired by now");
        // start from an empty burrow (pups may have grown up during the tour; put back afterwards), then
        // a few rats in the burrow: two diggers that can merge with the founder (3 stars), one better digger, a slinger
        foreach (var m in g.Bench()) g.S.Members.Remove(m);
        var dig = g.PartyMember(HeroClass.Digger);
        dig.Trait = MemberTrait.Stubborn; dig.Tag = KeywordTag.Stone;
        g.PartyMember(HeroClass.Herbalist).Tag = KeywordTag.Cheese;
        var best = g.AddMember(HeroClass.Digger, 4, MemberTrait.Brave, KeywordTag.Ember);
        var twin = g.AddMember(HeroClass.Digger, 3, MemberTrait.Glutton, null);
        g.AddMember(HeroClass.Digger, 3, MemberTrait.None, KeywordTag.Hunt);
        g.AddMember(HeroClass.Slinger, 2, MemberTrait.Timid, KeywordTag.Swarm);
        g.Events.Clear();
        g.RefreshHeroStats(false);
        var ui = FakeRuntime.All<UiRoot>().First();
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.5f);

        // cards: the burrow line, party tags, each member's name and stars, quirk and tag chips, swap counts
        ExpectText(Loc.F("roster_head", g.Members.Count, Balance.MemberCap, g.Bench().Count), "roster header");
        ExpectText(RosterKit.TagName(KeywordTag.Stone) + " 1", "party tag counts in the header");
        ExpectText(MemberDef.NameOf(dig), "digger card name");
        ExpectText(Loc.Get("trait_7"), "quirk chip on the digger card");
        ExpectText(Loc.Get("tag_2"), "tag chip on the digger card");
        ExpectText(RosterKit.InnateName(KeywordTag.Stone), "the keyword a stone rat is born with, on its chip (A13b)");
        ExpectText("★★★</color><color=", "stars on a card (3 gold, the rest dim)");
        ExpectText(Loc.F("roster_swap_n", 3), "digger swap count");
        ExpectText(Loc.F("roster_swap_n", 1), "slinger swap count");
        Shot("desk_clear_1920_roster_party");

        // hover the tag chip: the "specialist" hint (A's F4)
        if (!FakeRuntime.HoverNamed("Tag")) throw new Exception("roster: no tag chip to hover");
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.Get("member_tag_hint"), "tag chip tooltip");
        ExpectText(Loc.Get(KeywordDef.DescLocKey(KeywordDef.Innate(KeywordTag.Stone))), "innate keyword description in the tag tooltip");
        Shot("desk_clear_1920_roster_tag_tip");
        FakeRuntime.Unhover();
        FakeRuntime.Run(0.2f);

        // swap list for the diggers: who is there now, then the three resting diggers best first
        RosterButton("Swap", 0).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        if (RosterTab().PickerClass != HeroClass.Digger) throw new Exception("roster: swap did not open the digger list");
        ExpectText(Loc.F("roster_pick_title", Loc.Get("class_0")), "swap list title");
        ExpectText(Loc.Get("roster_on_trip"), "current member row");
        int cands = FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.name == "Candidate");
        if (cands != 3) throw new Exception("roster: expected 3 resting diggers in the list, got " + cands);
        int merges = FakeRuntime.All<UnityEngine.UI.Button>().Count(b => b.gameObject.name == "Merge");
        if (merges != 2) throw new Exception("roster: expected 2 merge buttons (the two 3-star diggers), got " + merges);
        ExpectText(Loc.F("roster_arrive", g.ArrivalLevel(best)), "arrival level on the send button");
        ExpectText(Loc.Get("roster_rookie"), "an untrained rat reads 'rookie', not Lv.0");
        ExpectInString(FakeRuntime.DrawList(), "0→1", "tag change preview (ember 0→1)");
        ExpectInString(FakeRuntime.DrawList(), "1→0", "tag change preview (stone 1→0)");
        Shot("desk_clear_1920_roster_picker");
        // the merge button explains itself
        if (!FakeRuntime.Hover(Loc.Get("roster_merge"))) throw new Exception("roster: no merge button to hover");
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.Get("roster_merge_hint").Split('\n')[0], "merge tooltip");
        Shot("desk_clear_1920_roster_merge_tip");
        FakeRuntime.Unhover();

        // merge the glutton twin into the founder: 4 stars, a line saying so, the list stays open with two diggers left
        int lv = g.S.HeroLevels[0];
        FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Merge" && RowOf(b).Contains(MemberDef.NameOf(twin))).onClick.Invoke();
        PumpEvents(0.4f);
        if (dig.Stars != 4) throw new Exception("roster: merge did not raise the founder to 4 stars: " + dig.Stars);
        if (g.Members.Contains(twin)) throw new Exception("roster: the merged rat is still in the burrow");
        if (g.S.HeroLevels[0] != lv) throw new Exception("roster: merging moved the slot level");
        ExpectNotice(Loc.F("roster_merged", MemberDef.NameOf(dig), 4), "merge toast");
        if (RosterTab().PickerClass != HeroClass.Digger) throw new Exception("roster: the list closed after a merge");
        if (FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.name == "Candidate") != 2) throw new Exception("roster: list not rebuilt after merge");
        // now 4 stars: only the 4-star ember digger can merge, not the 3-star hunt one
        var mergesNow = FakeRuntime.All<UnityEngine.UI.Button>().Where(b => b.gameObject.name == "Merge").ToList();
        if (mergesNow.Count != 1 || !RowOf(mergesNow[0]).Contains(MemberDef.NameOf(best))) throw new Exception("roster: after the merge only the 4-star rat should be mergeable (" + mergesNow.Count + ")");

        // send the 4-star ember digger: it takes the slot at the slot's level, the founder rests, the card glows, list closes
        FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Send" && RowOf(b).Contains(MemberDef.NameOf(best))).onClick.Invoke();
        PumpEvents(0.2f);
        if (g.PartyMember(HeroClass.Digger) != best) throw new Exception("roster: send did not put the rat in the slot");
        if (g.S.HeroLevels[0] < lv) throw new Exception("roster: the slot lost levels on a swap: " + lv + " -> " + g.S.HeroLevels[0]);
        if (RosterTab().PickerClass != null) throw new Exception("roster: the list stayed open after sending");
        ExpectText(MemberDef.NameOf(best), "new digger on the card");
        ExpectText(Loc.F("roster_swap_n", 2), "founder and the hunt digger now rest");
        var card = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "Hero");
        if (card.color.Equals(UiKit.PanelLight)) throw new Exception("roster: the card does not glow after a swap");
        Shot("desk_clear_1920_roster_sent");
        FakeRuntime.Run(1.5f);
        card = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "Hero");
        if (!card.color.Equals(UiKit.PanelLight)) throw new Exception("roster: the glow does not fade");

        // a back-row slot shows a chip (F3 brings the toggle)
        g.SetBackRow(HeroClass.Herbalist, true);
        PumpEvents(0.4f); // the tab reads the game every 0.2 s
        ExpectText(Loc.Get("roster_row_back"), "back-row chip");

        // a class with nobody resting: the list says where rats come from
        // (its card has no swap button any more, UI-28 — the list runs empty when its last rat leaves while it is open)
        if (RosterCardButton(HeroClass.EmberMage, "Swap") != null) throw new Exception("roster: a swap button with nobody to swap");
        if (FakeRuntime.DrawList().Contains("↔ 0")) throw new Exception("roster: \"↔ 0\" is back");
        var lone = g.Bench().First(m => m.Class == HeroClass.Slinger);
        RosterCardButton(HeroClass.Slinger, "Swap").onClick.Invoke();
        g.S.Members.Remove(lone);
        FakeRuntime.Run(0.3f);
        g.S.Members.Add(lone);
        ExpectText(Loc.F("roster_pick_empty", Loc.Get("class_1")).Split('\n')[0], "empty swap list");
        Shot("desk_clear_1920_roster_empty");
        FakeRuntime.Click(Loc.Get("roster_close"));
        FakeRuntime.Run(0.2f);
        if (RosterTab().PickerClass != null) throw new Exception("roster: close did not close the list");

        // English: longer names ("Squeaks the Digger") and labels must fit the cards and the list
        Runner.SetLanguage("en");
        FakeRuntime.Run(0.4f);
        FakeRuntime.All<PanelView>().First().Select(0);
        FakeRuntime.Run(0.4f);
        Shot("desk_clear_1920_roster_party_en");
        RosterButton("Swap", 0).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        Shot("desk_clear_1920_roster_picker_en");
        FakeRuntime.Click(Loc.Get("roster_close"));
        Runner.SetLanguage("ko");
        FakeRuntime.Run(0.3f);
        // the largest text size, cards and the list (Korean)
        ui = FakeRuntime.All<UiRoot>().First();
        int ts0 = ui.TextSizeIndex;
        ui.TextSizeIndex = UiRoot.TextScales.Length - 1;
        FakeRuntime.Run(0.4f);
        FakeRuntime.All<PanelView>().First().Select(0);
        FakeRuntime.Run(0.3f);
        // chips never run past their card (a hidden one is still in the name's tooltip)
        foreach (var chip in FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Trait" || i.gameObject.name == "Tag" || i.gameObject.name == "Row"))
        {
            var cardRt = (RectTransform)RosterAncestor(chip.transform, "Hero");
            if (cardRt == null) continue; // the battle's enemy trait icons share the name
            var cr = chip.rectTransform.WorldRect; var kr = cardRt.WorldRect;
            if (cr.x + cr.width > kr.x + kr.width + 0.5f) throw new Exception("roster: a chip runs past its card at the largest text size");
        }
        Shot("desk_clear_1920_roster_party_xl");
        RosterButton("Swap", 0).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        Shot("desk_clear_1920_roster_picker_xl");
        FakeRuntime.Click(Loc.Get("roster_close"));
        ui = FakeRuntime.All<UiRoot>().First();
        ui.TextSizeIndex = ts0;
        FakeRuntime.Run(0.3f);
    }

    /// <summary>The "something to do" dot of the party tab (on the menu's tab column or the dock's board).</summary>
    private static bool RosterBadge(object view)
    {
        return ((UnityEngine.UI.Image[])view.GetType().GetField("_badges", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(view))[0].enabled;
    }

    /// <summary>A button on one class's card, or null while it is not shown.</summary>
    private static UnityEngine.UI.Button RosterCardButton(HeroClass h, string name)
    {
        var card = FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Hero").Skip((int)h).First().transform;
        return FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.name == name && b.gameObject.activeInHierarchy && RosterAncestor(b.transform, "Hero") == card);
    }

    // UI-28: a hero that trains by itself has one "training" button; turned off, level up / as many as the gold buys / auto
    private static void RosterLevelRow()
    {
        var g = G; var s = g.S;
        double gold0 = s.Gold;
        var weights0 = (double[])s.HeroAutoWeights.Clone();
        var h = HeroClass.Digger;
        s.HeroAutoWeights[0] = 1;
        FakeRuntime.Run(0.4f);
        ExpectText(Loc.Get("roster_training"), "folded row of a hero that trains by itself");
        if (RosterCardButton(h, "B1") != null || RosterCardButton(h, "Max") != null) throw new Exception("roster: level-up buttons on a hero that trains by itself");
        RosterCardButton(h, "Auto").onClick.Invoke();
        s.Gold = g.LevelCostN(h, 7) * 1.01;
        FakeRuntime.Run(0.4f);
        if (RosterCardButton(h, "B1") == null) throw new Exception("roster: turning auto off did not bring the level-up button back");
        var max = RosterCardButton(h, "Max");
        ExpectInString(UiKit.Label(max).text, "+7", "how many levels the gold buys");
        Shot("desk_clear_1920_roster_level_max");
        int lv = s.HeroLevels[0];
        max.onClick.Invoke();
        FakeRuntime.Run(0.4f);
        if (s.HeroLevels[0] != lv + 7) throw new Exception("roster: max bought " + (s.HeroLevels[0] - lv) + " levels, not 7");
        if (RosterCardButton(h, "Max").interactable) throw new Exception("roster: max is still on with no gold left");
        s.Gold = gold0;
        Array.Copy(weights0, s.HeroAutoWeights, weights0.Length);
        FakeRuntime.Run(0.3f);
    }

    /// <summary>UI-22: every face, portrait, hat and job icon of the roster views is drawn at a whole number of screen pixels per art pixel.</summary>
    private static void ExpectWholeFaces(string where)
    {
        int n = 0;
        foreach (var im in FakeRuntime.All<UnityEngine.UI.Image>())
        {
            string nm = im.gameObject.name;
            if ((nm != "Portrait" && nm != "Face" && nm != "Hat" && nm != "Icon") || im.sprite == null || !im.enabled) continue;
            if (RosterAncestor(im.transform, "Tab") == null) continue; // the menu's content (not the strip, the dock, the tab column)
            float x = im.rectTransform.rect.width * UiKit.CanvasScaleOf(im.transform) / im.sprite.rect.width;
            if (Math.Abs(x - Math.Round(x)) > 0.01f || x < 0.99f) throw new Exception("roster: " + nm + " " + im.sprite.name + " drawn at x" + x.ToString("0.00") + " (" + where + ")");
            n++;
        }
        if (n == 0) throw new Exception("roster: no faces to measure (" + where + ")");
        // a portrait fills its plate (2 units to spare on each side), also after UiKit has refitted what it remembers
        foreach (var po in FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Portrait"))
        {
            var plate = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "Plate" && i.transform.parent == po.transform.parent);
            if (Math.Abs(plate.rectTransform.rect.width - po.rectTransform.rect.width - 4) > 0.5f) throw new Exception("roster: a portrait does not fill its plate (" + where + ")");
        }
    }

    // every text size in both languages: cards, board, jobs and the swap list keep whole-pixel faces; the longest words are pictured
    private static void RosterTextSizes()
    {
        var g = G;
        var ui = FakeRuntime.All<UiRoot>().First();
        int ts0 = ui.TextSizeIndex;
        string lang0 = Loc.Lang;
        double auto0 = g.S.HeroAutoWeights[0], gold0 = g.S.Gold;
        g.S.Nursery.Clear(); g.S.Nursery.Add(g.S.PlayTime - Balance.PupGrowSeconds * 0.4); g.S.Nursery.Add(g.S.PlayTime); // the longest header
        g.S.HeroAutoWeights[0] = 0; // one card with the full level-up row, the others folded
        g.S.Gold = g.LevelCostN(HeroClass.Digger, 120) * 1.01; // "+120": a wide number
        try
        {
            foreach (string lang in new[] { "ko", "en" })
            {
                Runner.SetLanguage(lang);
                for (int t = 0; t < UiRoot.TextScales.Length; t++)
                {
                    ui = FakeRuntime.All<UiRoot>().First();
                    ui.TextSizeIndex = t;
                    FakeRuntime.Run(0.3f);
                    FakeRuntime.All<PanelView>().First().Select(1); // a fresh party tab, nothing open over it
                    FakeRuntime.All<PanelView>().First().Select(0);
                    FakeRuntime.Run(0.4f);
                    string at = lang + "_t" + t;
                    ExpectWholeFaces("cards " + at);
                    // a few hundred labels later UiKit refits its remembered icons: the portraits must keep their size
                    var many = UiKit.Rect("ManyLabels", ui.transform);
                    for (int i = 0; i < 450; i++) UiKit.Text("L", many, "", 12);
                    UnityEngine.Object.DestroyImmediate(many.gameObject);
                    ExpectWholeFaces("cards after 450 labels " + at);
                    if (!FakeRuntime.All<UnityEngine.UI.Image>().Any(i => i.gameObject.name == "Trait" && RosterAncestor(i.transform, "Hero") != null)) throw new Exception("roster: no quirk chip on a freshly opened tab (" + at + ")");
                    RosterSizeShot("party", at);
                    RosterButton("Board").onClick.Invoke();
                    FakeRuntime.Run(0.3f);
                    ExpectWholeFaces("board " + at);
                    RosterSizeShot("board", at);
                    FakeRuntime.Click(Loc.Get("roster_close"));
                    RosterButton("Camp").onClick.Invoke();
                    FakeRuntime.Run(0.3f);
                    ExpectWholeFaces("jobs " + at);
                    RosterSizeShot("camp", at);
                    FakeRuntime.Click(Loc.Get("roster_close"));
                    RosterButton("Swap", 0).onClick.Invoke();
                    FakeRuntime.Run(0.3f);
                    ExpectWholeFaces("swap list " + at);
                    RosterSizeShot("picker", at);
                    FakeRuntime.Click(Loc.Get("roster_close"));
                    FakeRuntime.Run(0.2f);
                }
            }
        }
        finally
        {
            g.S.HeroAutoWeights[0] = auto0; g.S.Gold = gold0;
            FakeRuntime.All<UiRoot>().First().TextSizeIndex = ts0;
            Runner.SetLanguage(lang0);
            FakeRuntime.Run(0.3f);
        }
    }

    /// <summary>Pictures for CI: the smallest and largest text in English (the longest words). ROSTER_ALL_SIZES=1 takes all of them.</summary>
    private static void RosterSizeShot(string view, string at)
    {
        if (at == "en_t0" || at == "en_t3" || Environment.GetEnvironmentVariable("ROSTER_ALL_SIZES") == "1") Shot("desk_clear_1920_roster_" + view + "_" + at);
    }

    /// <summary>UI-29: a refresh of an open list that finds nothing new stays cheap (bytes made per refresh; the burrow full).</summary>
    private static void RosterRefreshCost()
    {
        while (G.Members.Count < Balance.MemberCap) G.AddMember((HeroClass)(G.Members.Count % HeroDef.Count), 2, MemberTrait.Brave, KeywordTag.Stone);
        G.Events.Clear();
        FakeRuntime.All<PanelView>().First().Select(1); FakeRuntime.All<PanelView>().First().Select(0);
        FakeRuntime.Run(0.4f);
        var tab = RosterTab();
        Func<long> bytes = () =>
        {
            tab.Refresh(); tab.Refresh();
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) tab.Refresh();
            return (GC.GetAllocatedBytesForCurrentThread() - b0) / 100;
        };
        long cards = bytes();
        RosterButton("Swap", 0).onClick.Invoke(); FakeRuntime.Run(0.3f);
        long picker = bytes() - cards;
        FakeRuntime.Click(Loc.Get("roster_close")); FakeRuntime.Run(0.2f);
        RosterButton("Camp").onClick.Invoke(); FakeRuntime.Run(0.3f);
        long camp = bytes() - cards;
        FakeRuntime.Click(Loc.Get("roster_close")); FakeRuntime.Run(0.2f);
        Console.WriteLine("[roster] refresh bytes: cards " + cards + ", swap list +" + picker + ", jobs +" + camp);
        if (picker > 1000) throw new Exception("roster: an open swap list makes " + picker + " bytes per refresh with nothing new to show (it rebuilt or sorted: was 4256, now ~130)");
    }

    /// <summary>Let the game's queued events reach every listener the way GameRunner does (UI, sounds, roster notices).</summary>
    private static void PumpEvents(float seconds)
    {
        typeof(RatRpg.Unity.GameRunner).GetMethod("FlushEvents", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(Runner, null);
        FakeRuntime.Run(seconds);
    }

    /// <summary>Step the game a little by hand (the recruit clocks), then deliver what happened.</summary>
    private static void RosterTick()
    {
        G.Tick(0.05);
        PumpEvents(0.1f);
    }

    // F2: pups growing (header), the notice board (locked, new faces, hire, short of acorns, full burrow), release,
    // and the notices: new rat, grown pup, new faces, full burrow
    private static void RosterRecruit()
    {
        var g = G; var s = g.S;
        foreach (var m in g.Bench()) s.Members.Remove(m);
        s.Board.Clear();
        var ui = FakeRuntime.All<UiRoot>().First();
        ui.SetPanelOpen(true, 0);
        FakeRuntime.All<PanelView>().First().Select(0);
        // two pups growing, the oldest 40% along
        s.Nursery.Clear();
        s.Nursery.Add(s.PlayTime - Balance.PupGrowSeconds * 0.4); s.Nursery.Add(s.PlayTime - 60);
        // before the first migration the board is shut
        s.Prestiges = 0;
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.F("roster_pups", 2, NumberFormat.Pct(g.NextPupGrowth)), "pups growing in the header");
        if (RosterButton("Board").interactable) throw new Exception("roster: the board opens before the first migration");
        // after it: new faces arrive (notice + warm button), the board shows three cards
        s.Prestiges = Math.Max(1, Balance.RecruitUnlockPrestiges);
        s.BoardRefreshAt = s.PlayTime;
        s.Acorns = 0;
        RosterTick();
        if (g.Board.Count != Balance.BoardSize) throw new Exception("roster: board did not fill: " + g.Board.Count);
        FakeRuntime.Run(0.6f);
        ExpectNotice(Loc.F("roster_toast_board", g.Board.Count), "new faces notice");
        ExpectText(Loc.F("roster_board_n", g.Board.Count), "board button count");
        if (!RosterNotices.BoardNews) throw new Exception("roster: board news flag not set");
        Shot("desk_clear_1920_roster_pups_board_news");
        // with the menu shut the dock's party icon carries the dot; the tab does once another tab is open (UI-28)
        ui.SetPanelOpen(true, 1);
        FakeRuntime.Run(0.5f);
        if (!RosterBadge(FakeRuntime.All<PanelView>().First())) throw new Exception("roster: no dot on the party tab for new faces");
        ui.SetPanelOpen(false, -1);
        FakeRuntime.Run(0.5f);
        if (!RosterBadge(FakeRuntime.All<Dock>().First())) throw new Exception("roster: no dot on the dock for new faces");
        Shot("desk_clear_1920_roster_dock_news");
        // another game loaded: the old board's news is gone (GameRunner.OnReset reaches the notices)
        var reset = (Delegate)typeof(RatRpg.Unity.GameRunner).GetField("OnReset", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Runner);
        var mine = reset == null ? null : reset.GetInvocationList().FirstOrDefault(d => d.Target is RosterNotices);
        if (mine == null) throw new Exception("roster: the notices do not hear a reset");
        mine.DynamicInvoke();
        if (RosterNotices.BoardNews) throw new Exception("roster: board news survived a reset");
        FakeRuntime.Run(0.5f);
        if (RosterBadge(FakeRuntime.All<Dock>().First())) throw new Exception("roster: the dock's dot stays after the news is gone");
        RosterNotices.BoardNews = true;
        ui.SetPanelOpen(true, 0);
        FakeRuntime.Run(0.3f);
        RosterButton("Board").onClick.Invoke();
        FakeRuntime.Run(0.3f);
        if (!RosterTab().BoardOpen || RosterNotices.BoardNews) throw new Exception("roster: the board did not open / news not cleared");
        if (FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.name == "BoardCard") != g.Board.Count) throw new Exception("roster: board cards != rats on the board");
        ExpectText(Loc.Get("roster_board_short"), "no acorns: hire says so");
        if (FakeRuntime.All<UnityEngine.UI.Button>().Any(b => b.gameObject.name == "Hire" && b.interactable)) throw new Exception("roster: hire clickable with no acorns");
        foreach (var m in g.Board) ExpectText(MemberDef.NameOf(m), "board rat name");
        s.Acorns = 1000;
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.Get("roster_board_hire"), "hire button");
        Shot("desk_clear_1920_roster_board");
        // hire the first: it joins the burrow (notice), the board keeps the other two
        var first = g.Board[0];
        string firstName = MemberDef.NameOf(first);
        int before = g.Members.Count;
        RosterButton("Hire", 0).onClick.Invoke();
        if (g.Members.Count != before + 1) throw new Exception("roster: hire did not add a member (" + before + " -> " + g.Members.Count + ")");
        FakeRuntime.Run(0.8f);
        if (g.Members.Count != before + 1) throw new Exception("roster: someone else joined while the fight was held (" + before + " -> " + g.Members.Count + ")");
        if (s.Acorns >= 1000) throw new Exception("roster: hire was free");
        ExpectInString(FakeRuntime.DrawList(), Loc.F("roster_toast_join", firstName).Substring(0, 4), "new rat notice");
        ExpectNotice(firstName, "new rat named in the notice");
        if (FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.name == "BoardCard") != g.Board.Count) throw new Exception("roster: board not rebuilt after hiring");
        // English board
        Runner.SetLanguage("en");
        FakeRuntime.Run(0.3f);
        FakeRuntime.All<PanelView>().First().Select(0);
        FakeRuntime.Run(0.3f);
        RosterButton("Board").onClick.Invoke();
        FakeRuntime.Run(0.3f);
        Shot("desk_clear_1920_roster_board_en");
        Runner.SetLanguage("ko");
        FakeRuntime.Run(0.3f);
        FakeRuntime.All<PanelView>().First().Select(0);
        FakeRuntime.Run(0.3f);

        // a full burrow: the board says so and hire is off; a grown pup turns into acorns with a notice
        while (g.Members.Count < Balance.MemberCap) g.AddMember(HeroClass.Digger, 1, MemberTrait.None, null);
        g.Events.Clear();
        RosterButton("Board").onClick.Invoke();
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.F("roster_board_full", g.Members.Count, Balance.MemberCap).Substring(0, 8), "full burrow line on the board");
        ExpectText(Loc.Get("roster_board_no_room"), "hire says the burrow is full");
        Shot("desk_clear_1920_roster_board_full");
        FakeRuntime.Click(Loc.Get("roster_close"));
        s.Nursery[0] = s.PlayTime - Balance.PupGrowSeconds - 1;
        RosterTick();
        FakeRuntime.Run(0.6f);
        ExpectNotice(Prefix("roster_toast_full"), "full burrow notice");

        // release a resting digger from the swap list (with a confirmation) to make room
        RosterButton("Swap", 0).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        int n0 = g.Members.Count;
        RosterButton("Release", 0).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.Get("roster_release_title"), "release confirmation");
        Shot("desk_clear_1920_roster_release_popup");
        FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Ok").onClick.Invoke();
        FakeRuntime.Run(0.3f);
        if (g.Members.Count != n0 - 1) throw new Exception("roster: release did not remove the rat");
        FakeRuntime.Click(Loc.Get("roster_close"));

        // a pup grows up into the free spot: "a pup grew up" (not the plain "new rat" line)
        s.Nursery.Clear(); s.Nursery.Add(s.PlayTime - Balance.PupGrowSeconds - 1);
        RosterTick();
        FakeRuntime.Run(0.8f);
        ExpectNotice(Prefix("roster_toast_pup"), "pup grew up notice");
        Shot("desk_clear_1920_roster_pup_grown");
    }

    /// <summary>All text drawn inside the list row that holds this button.</summary>
    private static string RowOf(UnityEngine.UI.Button b)
    {
        var row = RosterAncestor(b.transform, "Candidate");
        return row == null ? "" : string.Join("\n", FakeRuntime.All<UnityEngine.UI.Text>().Where(t => RosterAncestor(t.transform, "Candidate") == row).Select(t => t.text));
    }

    private static Transform RosterAncestor(Transform t, string name)
    {
        for (var p = t; p != null; p = p.parent) if (p.gameObject.name == name) return p;
        return null;
    }

    // F3: front/back toggle on the cards, camp jobs (workers per job, results as numbers, full jobs grey out)
    private static void RosterCampAndRows()
    {
        var g = G; var s = g.S;
        foreach (var m in g.Bench()) s.Members.Remove(m);
        for (int i = 0; i < HeroDef.Count; i++) s.BackRow[i] = false;
        var ui = FakeRuntime.All<UiRoot>().First();
        ui.SetPanelOpen(true, 0);
        FakeRuntime.All<PanelView>().First().Select(0);
        FakeRuntime.Run(0.3f);
        // rows: the digger steps back, the button says so, then forward again
        var toggle = RosterButton("RowToggle", 0);
        ExpectInString(UiKit.Label(toggle).text, Loc.Get("roster_row_front"), "row toggle starts at the front");
        toggle.onClick.Invoke();
        FakeRuntime.Run(0.3f);
        if (!g.InBackRow(HeroClass.Digger)) throw new Exception("roster: row toggle did not move the digger back");
        ExpectInString(UiKit.Label(RosterButton("RowToggle", 0)).text, Loc.Get("roster_row_back"), "row toggle reads back");
        RosterButton("RowToggle", 2).onClick.Invoke(); // the herbalist too
        FakeRuntime.Run(0.3f);
        if (!FakeRuntime.Hover(Loc.Get("roster_row_back"))) throw new Exception("roster: no row toggle to hover");
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.Get("roster_row_tip").Split('\n')[0], "row toggle tooltip");
        Shot("desk_clear_1920_roster_rows");
        FakeRuntime.Unhover();
        RosterButton("RowToggle", 0).onClick.Invoke();
        FakeRuntime.Run(0.2f);
        if (g.InBackRow(HeroClass.Digger)) throw new Exception("roster: row toggle did not bring the digger forward");

        // camp: three resting rats (one diligent); two miners fill the job, the third can't mine but can cook
        var a = g.AddMember(HeroClass.Slinger, 3, MemberTrait.Diligent, null);
        var b = g.AddMember(HeroClass.Digger, 2, MemberTrait.None, KeywordTag.Stone);
        var c = g.AddMember(HeroClass.EmberMage, 4, MemberTrait.Curious, null);
        g.Events.Clear();
        FakeRuntime.Run(0.3f);
        RosterButton("Camp").onClick.Invoke();
        FakeRuntime.Run(0.3f);
        if (!RosterTab().CampOpen) throw new Exception("roster: camp did not open");
        ExpectText(Loc.Get("roster_camp_title"), "camp title");
        if (FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.name == "Worker") != 3) throw new Exception("roster: camp rows != resting rats");
        Func<Member, int, UnityEngine.UI.Button> jobBtn = (m, j) => FakeRuntime.All<UnityEngine.UI.Button>().First(x => x.gameObject.name == "Job" + j && RosterAncestor(x.transform, "Worker") != null
            && FakeRuntime.All<UnityEngine.UI.Text>().Any(t => t.gameObject.name == "Name" && RosterAncestor(t.transform, "Worker") == RosterAncestor(x.transform, "Worker") && t.text.StartsWith(MemberDef.NameOf(m))));
        jobBtn(a, 1).onClick.Invoke(); FakeRuntime.Run(0.6f);
        jobBtn(b, 1).onClick.Invoke(); FakeRuntime.Run(0.6f);
        if (g.JobCount(CampJob.Ore) != 2) throw new Exception("roster: two miners expected, got " + g.JobCount(CampJob.Ore));
        if (jobBtn(c, 1).interactable) throw new Exception("roster: a full job is still clickable for a third rat");
        jobBtn(c, 2).onClick.Invoke(); FakeRuntime.Run(0.3f);
        if (c.Job != CampJob.Cook) throw new Exception("roster: cooking not assigned");
        if (g.CampOrePerHour <= 0 || g.CampCookHp <= 0) throw new Exception("roster: camp jobs bring nothing");
        ExpectText(Loc.F("roster_job_res_1", NumberFormat.Short(g.CampOrePerHour), NumberFormat.Short(g.S.CampOreDug)), "ore per hour shown");
        ExpectText(Loc.F("roster_job_res_2", NumberFormat.Pct(g.CampCookHp)), "cook bonus shown");
        ExpectText(Loc.F("roster_job_count", 2, Balance.CampJobMax), "miners 2/2");
        ExpectText(RosterKit.TraitName(a) + " +50%", "diligent rat stands out");
        Shot("desk_clear_1920_roster_camp");
        // back to rest frees a spot
        jobBtn(b, 0).onClick.Invoke(); FakeRuntime.Run(0.6f);
        if (b.Job != CampJob.None) throw new Exception("roster: rest did not end the job: " + b.Job);
        if (!jobBtn(c, 1).interactable) throw new Exception("roster: resting did not free the mining spot (ore " + g.JobCount(CampJob.Ore) + ", can " + g.CanAssignJob(c, CampJob.Ore) + ")");
        Runner.SetLanguage("en");
        FakeRuntime.Run(0.3f);
        FakeRuntime.All<PanelView>().First().Select(0);
        FakeRuntime.Run(0.3f);
        RosterButton("Camp").onClick.Invoke();
        FakeRuntime.Run(0.3f);
        Shot("desk_clear_1920_roster_camp_en");
        Runner.SetLanguage("ko");
        FakeRuntime.Run(0.3f);
        FakeRuntime.All<PanelView>().First().Select(0);
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.F("roster_camp_n", 2), "camp button counts workers");
        // going on the expedition ends a job
        RosterButton("Swap", 1).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        FakeRuntime.All<UnityEngine.UI.Button>().First(x => x.gameObject.name == "Send" && RowOf(x).Contains(MemberDef.NameOf(a))).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        if (a.Job != CampJob.None) throw new Exception("roster: a miner sent on the expedition kept mining");
        ExpectText(Loc.F("roster_camp_n", 1), "camp count after a worker left");
    }
}
