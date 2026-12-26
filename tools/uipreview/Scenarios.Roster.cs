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
        int prest0 = s.Prestiges, table0 = s.ExpeditionTable;
        double ore0 = s.Ore;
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
            RosterSeats();
            RosterBuildWaits();
            RosterLookCache();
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
            s.Acorns = acorns0; s.BoardRefreshAt = boardAt0; s.Prestiges = prest0; s.Ore = ore0; s.ExpeditionTable = table0;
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
        var undoWorst = RosterWorst();
        Shot("desk_clear_1920_roster_party_en");
        RosterButton("Swap", 0).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        Shot("desk_clear_1920_roster_picker_en");
        FakeRuntime.Click(Loc.Get("roster_close"));
        undoWorst();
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
        undoWorst = RosterWorst();
        Shot("desk_clear_1920_roster_party_xl");
        RosterButton("Swap", 0).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        Shot("desk_clear_1920_roster_picker_xl");
        FakeRuntime.Click(Loc.Get("roster_close"));
        undoWorst();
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
            if ((nm != "Portrait" && nm != "Face" && nm != "Hat" && nm != "Icon" && nm != "Quirk") || im.sprite == null || !im.enabled) continue;
            if (RosterAncestor(im.transform, "Tab") == null) continue; // the menu's content (not the strip, the dock, the tab column)
            float x = im.rectTransform.rect.width * UiKit.CanvasScaleOf(im.transform) / im.sprite.rect.width;
            if (Math.Abs(x - Math.Round(x)) > 0.01f || x < 0.99f) throw new Exception("roster: " + nm + " " + im.sprite.name + " drawn at x" + x.ToString("0.00") + " (" + where + ")");
            n++;
        }
        if (n == 0) throw new Exception("roster: no faces to measure (" + where + ")");
        // a quirk's icon inside its chip or row, in every view (the longest rats all have a quirk)
        var quirks = FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Quirk" && i.enabled && i.gameObject.activeInHierarchy && RosterAncestor(i.transform, "Tab") != null).ToList();
        if (quirks.Count == 0) throw new Exception("roster: no quirk icon (" + where + ")");
        foreach (var q in quirks)
        {
            var a = q.rectTransform.WorldRect; var b = ((RectTransform)q.transform.parent).WorldRect;
            if (a.x < b.x - 0.5f || a.x + a.width > b.x + b.width + 0.5f || a.y < b.y - 0.5f || a.y + a.height > b.y + b.height + 0.5f) throw new Exception("roster: a quirk icon sticks out (" + where + ")");
        }
        // the rat is what a card is about (12-26): never under x2 on a screen this size, and it stands inside its plate
        foreach (var po in FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Portrait"))
        {
            var plate = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "Plate" && i.transform.parent == po.transform.parent);
            var pr = po.rectTransform.WorldRect; var lr = plate.rectTransform.WorldRect;
            if (pr.width / po.sprite.rect.width < 2.99f) throw new Exception("roster: a portrait at only x" + (pr.width / po.sprite.rect.width).ToString("0.0") + " (" + where + ")");
            if (pr.y < lr.y - 0.5f || pr.y + pr.height > lr.y + lr.height + 0.5f) throw new Exception("roster: a portrait stands outside its plate (" + where + ")");
        }
        // a portrait fills its plate (2 units to spare on each side), also after UiKit has refitted what it remembers
        foreach (var po in FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Portrait"))
        {
            var plate = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "Plate" && i.transform.parent == po.transform.parent);
            if (Math.Abs(plate.rectTransform.rect.width - po.rectTransform.rect.width - 4) > 0.5f) throw new Exception("roster: a portrait does not fill its plate (" + where + ")");
        }
    }

    /// <summary>
    /// Every rat in the house and on the board as long as rats get in this language: its class's longest name, the longest quirk,
    /// the longest tag with its keyword, a star short of the top (so two of a class can merge: the longest board line and one more
    /// button). An overflow used to show only when a seed happened to roll a long name (CI 92501, 93401). Call the result to undo.
    /// </summary>
    private static Action RosterWorst(bool fullBoard = false)
    {
        var board = G.S.Board.ToList();
        for (int c = 0; fullBoard && c < HeroDef.Count && G.S.Board.Count < Balance.BoardSize; c++) // three cards are narrower than the two left after a hire
            if (!G.S.Board.Any(m => (int)m.Class == HeroDef.Count - 1 - c)) G.S.Board.Add(new Member { Class = (HeroClass)(HeroDef.Count - 1 - c), Stars = 1, Look = 1234 });
        var all = G.Members.Concat(G.Board).ToList();
        var was = all.Select(m => m.Clone()).ToList();
        Func<string, float> w = t => RosterKit.ChipWidth(t, 12);
        var trait = Enumerable.Range(1, MemberDef.TraitCount - 1).Select(i => (MemberTrait)i).OrderByDescending(t => w(Loc.Get(MemberDef.TraitLocKey(t)) + Loc.Get(MemberDef.TraitDescLocKey(t)))).First();
        var tag = Enumerable.Range(0, KeywordDef.TagCount).Select(i => (KeywordTag)i).OrderByDescending(t => w(RosterKit.TagWithInnate(t))).First();
        foreach (var m in all)
        {
            m.NameIndex = Enumerable.Range(0, MemberDef.NameCount).OrderByDescending(n => w(MemberDef.NameOf(new Member { Class = m.Class, NameIndex = n }))).First();
            m.Trait = trait; m.Tag = tag; m.Stars = MemberDef.MaxStars - 1;
        }
        // the longest damage and HP of the three ways to write numbers ("8888불가사의", "8.89e188"), whatever this seed's game has reached
        int style0 = NumberFormat.Style;
        string longest = "";
        for (NumberFormat.Style = 0; NumberFormat.Style < 3; NumberFormat.Style++)
            for (int e = 3; e < 300; e++)
            {
                string n = NumberFormat.Short(8.888 * Math.Pow(10, e));
                if (RosterKit.TextWidth(n, null, 12) > RosterKit.TextWidth(longest, null, 12)) longest = n;
            }
        NumberFormat.Style = style0;
        PartyTab.StatNumber = v => longest;
        FakeRuntime.Run(0.4f);
        return () =>
        {
            PartyTab.StatNumber = NumberFormat.Short;
            G.S.Board.Clear(); G.S.Board.AddRange(board);
            for (int i = 0; i < all.Count; i++) { all[i].NameIndex = was[i].NameIndex; all[i].Trait = was[i].Trait; all[i].Tag = was[i].Tag; all[i].Stars = was[i].Stars; }
            FakeRuntime.Run(0.4f);
        };
    }

    /// <summary>Every board card says what hiring changes, whatever rat the seed put on it and however long its other lines are.</summary>
    private static void ExpectBoardLines(string where)
    {
        foreach (var m in G.Board)
        {
            int rest = G.Bench().Count(o => o.Class == m.Class);
            string brief = Loc.F("roster_board_after_s", rest, rest + 1);
            if (!FakeRuntime.DrawList().Contains(brief)) ExpectText(Loc.F("roster_board_after", Loc.Get("class_" + (int)m.Class), rest, rest + 1), "what hiring changes, on the card (" + where + ")");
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
                    var undo = RosterWorst(true);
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
                    ExpectBoardLines(at);
                    foreach (var im in FakeRuntime.All<UnityEngine.UI.Image>().Where(x => x.gameObject.name == "Face" && RosterAncestor(x.transform, "BoardCard") != null))
                        if (im.rectTransform.WorldRect.width / im.sprite.rect.width < 2.99f) throw new Exception("roster: a rat on the board at only x" + (im.rectTransform.WorldRect.width / im.sprite.rect.width).ToString("0.0") + " (" + at + ")");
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
                    undo();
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

    /// <summary>Pictures for CI: the longest rats (RosterWorst) at three sizes in English and the largest in Korean. ROSTER_ALL_SIZES=1 takes all of them.</summary>
    private static void RosterSizeShot(string view, string at)
    {
        if (at == "en_t0" || at == "en_t2" || at == "en_t3" || at == "ko_t3" || Environment.GetEnvironmentVariable("ROSTER_ALL_SIZES") == "1") Shot("desk_clear_1920_roster_" + view + "_" + at);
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

    // right after a migration: only the keeper is hired, the others' keyword gear waits in their slots. The header and the swap
    // list count the build, not what fights this moment (it read as if the build had been lost).
    private static void RosterBuildWaits()
    {
        var g = G; var s = g.S;
        RosterHoldFight(true); // auto-training would hire them back at once
        var levels = (int[])s.HeroLevels.Clone(); var worn = (Item[])s.Equipped.Clone();
        foreach (var m in g.Bench()) s.Members.Remove(m);
        for (int i = 0; i < s.Equipped.Length; i++) s.Equipped[i] = null;
        for (int i = 0; i < HeroDef.Count; i++) g.SlotMember(i).Tag = i == 0 ? KeywordTag.Stone : i == 1 ? KeywordTag.Hunt : (KeywordTag?)null;
        var rng = new Rng(5);
        Func<KeywordTag, ItemSlot, Item> gear = (t, part) => { var it = ItemGen.GenerateKeyworded(rng, rng, s.NextItemId++, 5, 0, Rarity.Rare, t); it.Slot = part; it.Keywords.RemoveRange(1, it.Keywords.Count - 1); return it; };
        s.SetEquippedAt(0, ItemSlot.Weapon, gear(KeywordTag.Stone, ItemSlot.Weapon));
        for (int i = 1; i < HeroDef.Count; i++) s.SetEquippedAt(i, ItemSlot.Armor, gear(i == 3 ? KeywordTag.Ember : KeywordTag.Stone, ItemSlot.Armor));
        g.AddMember(HeroClass.Digger, 4, MemberTrait.Brave, KeywordTag.Ember);
        for (int i = 1; i < s.HeroLevels.Length; i++) s.HeroLevels[i] = 0;
        s.HeroLevels[0] = 12;
        g.Events.Clear();
        g.RefreshHeroStats(true);
        var ui = FakeRuntime.All<UiRoot>().First();
        ui.SetPanelOpen(true, 0);
        s.Nursery.Clear(); s.Nursery.Add(s.PlayTime - Balance.PupGrowSeconds * 0.4); s.Nursery.Add(s.PlayTime);
        FakeRuntime.All<PanelView>().First().Select(1); FakeRuntime.All<PanelView>().First().Select(0);
        RosterCalm();
        FakeRuntime.Run(0.4f);
        if (g.BuildTagCount(KeywordTag.Stone) != 4 || g.TagCount(KeywordTag.Stone) != 2 || g.TagCount(KeywordTag.Ember) != 0 || g.BuildTagCount(KeywordTag.Ember) != 1)
            throw new Exception("roster: the check wants a build that waits: stone " + g.TagCount(KeywordTag.Stone) + " of " + g.BuildTagCount(KeywordTag.Stone));
        var head = FakeRuntime.All<UnityEngine.UI.Text>().First(t => t.gameObject.name == "PartyTags" && t.gameObject.activeInHierarchy);
        if (s.Nursery.Count > 0 && head.text == "") throw new Exception("roster: the pups' line pushed the build's tags out of the header");
        s.Nursery.Clear(); // room for the long form
        FakeRuntime.Run(0.4f);
        foreach (var t in new[] { KeywordTag.Stone, KeywordTag.Ember, KeywordTag.Hunt }) ExpectInString(head.text, Loc.Get(KeywordDef.TagLocKey(t)) + " " + g.BuildTagCount(t), "the build's tags in the header right after a migration");
        ExpectInString(head.text, UiKit.Rich("◆", RosterKit.TagColor(KeywordTag.Ember)) + UiKit.Rich(" " + Loc.Get(KeywordDef.TagLocKey(KeywordTag.Ember)) + " 1", UiKit.TextDim), "a waiting tag is dim");
        Shot("desk_clear_1920_roster_build_waits");
        if (!FakeRuntime.HoverNamed("PartyTags")) throw new Exception("roster: the header's tags have no tooltip");
        FakeRuntime.Run(0.3f);
        ExpectText(Loc.F("roster_tags_wait", 2, 2), "how much of a tag waits");
        Shot("desk_clear_1920_roster_build_waits_tip");
        FakeRuntime.Unhover();
        RosterButton("Swap", 0).onClick.Invoke();
        FakeRuntime.Run(0.3f);
        ExpectInString(FakeRuntime.DrawList(), "4→3", "the swap list counts the build (stone 4→3, not 2→1)");
        ExpectInString(FakeRuntime.DrawList(), "1→2", "the swap list counts the build (ember 1→2)");
        Shot("desk_clear_1920_roster_build_waits_picker");
        FakeRuntime.Click(Loc.Get("roster_close"));
        // the last hero back: nothing is dim any more
        Array.Copy(levels, s.HeroLevels, levels.Length);
        g.RefreshHeroStats(true);
        FakeRuntime.Run(0.4f);
        if (RosterKit.TagsWaiting(g) != "" || !RosterKit.PartyTags(g).Contains(RosterKit.TagName(KeywordTag.Stone) + " 4")) throw new Exception("roster: tags still wait with every hero back");
        Array.Copy(worn, s.Equipped, worn.Length);
        g.RefreshHeroStats(true);
        RosterHoldFight(false);
    }

    /// <summary>UI-35: looks nobody wears any more leave the sprite cache (every board refresh brought three for good).</summary>
    private static void RosterLookCache()
    {
        var s = G.S;
        var worn = new HashSet<string>(s.Members.Concat(s.Board).Select(m => MemberLook.Suffix(m)));
        foreach (var m in s.Members) PartyTab.MemberFace(m);
        for (int i = 0; i < 100; i++)
            PartyTab.MemberFace(new Member { Class = (HeroClass)(i % HeroDef.Count), NameIndex = 0, Look = i * 7 + 1 });
        int full = SpriteFactory.LookCount;
        FakeRuntime.Run(65f); // two rounds of RosterNotices' half-minute check
        if (full < 20 || SpriteFactory.LookCount > worn.Count) throw new Exception("roster: " + SpriteFactory.LookCount + " looks kept of " + full + ", " + worn.Count + " worn");
        foreach (var m in s.Members) if (PartyTab.MemberFace(m) == null || PartyTab.MemberFace(m).texture == null) throw new Exception("roster: a rat of the teahouse lost its face");
        Console.WriteLine("[roster] looks in memory: " + full + " -> " + SpriteFactory.LookCount + " (" + worn.Count + " worn)");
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
        double oreWas = s.Ore; s.Ore = 0; // ore for the expedition table is a reason of its own for the dot
        FakeRuntime.Run(0.5f);
        if (RosterBadge(FakeRuntime.All<Dock>().First())) throw new Exception("roster: the dock's dot stays after the news is gone");
        s.Ore = oreWas;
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
        // the offer is the seed's; make the first card the longest one: a twin to merge with, the longest quirk, a tag
        var twin0 = g.Board[0];
        twin0.Stars = g.SlotMember((int)twin0.Class).Stars; twin0.Trait = MemberTrait.Timid; twin0.Tag = KeywordTag.Ember;
        FakeRuntime.Run(0.3f);
        ExpectBoardLines("normal");
        ExpectText(Loc.Get("roster_board_twin"), "two of the same stars can merge, on the card");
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
        var undoBoard = RosterWorst();
        ExpectBoardLines("en");
        Shot("desk_clear_1920_roster_board_en");
        undoBoard();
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
        ExpectText(Loc.Get("roster_job_none"), "a job nobody does says so, not +0.00");
        ExpectText(Loc.Get("roster_job_resting"), "a resting rat says so");
        // the scouts' number is a chance (UI-38): the view's sum must agree with the game's own rolls
        var dice = new Rng(12345);
        int epic = 0, rolls = 200000;
        double luck = g.Luck + Balance.ChestLuck + 0.5;
        for (int i = 0; i < rolls; i++) if (ItemGen.RollRarity(dice, luck, true) >= Rarity.Epic) epic++;
        if (Math.Abs(epic / (double)rolls - RosterCamp.EpicChance(g, 0.5)) > 0.005) throw new Exception("roster: the epic chance shown (" + RosterCamp.EpicChance(g, 0.5) + ") is not the one rolled (" + epic / (double)rolls + ")");
        jobBtn(c, 3).onClick.Invoke(); FakeRuntime.Run(0.3f);
        ExpectText(Loc.F("roster_job_res_3", ((RosterCamp.EpicChance(g, g.CampScoutLuck) - RosterCamp.EpicChance(g, 0)) * 100).ToString("0.0")), "what the scouts bring, with a unit");
        Shot("desk_clear_1920_roster_camp_scout");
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
        var undoCamp = RosterWorst();
        Shot("desk_clear_1920_roster_camp_en");
        undoCamp();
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

    /// <summary>The swap button on one slot's card (cards with nobody to swap with have none, so counting buttons does not find it).</summary>
    private static UnityEngine.UI.Button SwapOf(int slot)
    {
        var row = ((Array)typeof(PartyTab).GetField("_rows", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(RosterTab())).GetValue(slot);
        var b = (UnityEngine.UI.Button)row.GetType().GetField("Swap").GetValue(row);
        if (!b.gameObject.activeInHierarchy) throw new Exception("roster: slot " + slot + "'s card has no swap button");
        return b;
    }

    // F3b: the expedition table (locked / level 1 / 2), the free seats (empty, send, trade places, rest), two of a class,
    // and the strip with six rats at three widths
    private static void RosterSeats()
    {
        var g = G; var s = g.S;
        foreach (var m in g.Bench()) s.Members.Remove(m);
        for (int i = 0; i < s.BackRow.Length; i++) s.BackRow[i] = false;
        s.ExpeditionTable = 0;
        var ui = FakeRuntime.All<UiRoot>().First();
        Action tab = () => { ui.SetPanelOpen(true, 0); var pv = FakeRuntime.All<PanelView>().First(); pv.Select(1); pv.Select(0); FakeRuntime.Run(0.4f); };
        RosterHoldFight(true);
        RosterCalm();
        try
        {
            // before the first migration: the view says when, nothing to press
            s.Prestiges = 0; s.Ore = 5000;
            tab();
            if (SeatCards() != 0) throw new Exception("seats: free seat cards before the table stands");
            RosterButton("Table").onClick.Invoke();
            FakeRuntime.Run(0.3f);
            if (!RosterTab().TableOpen) throw new Exception("seats: the table did not open");
            ExpectText(Loc.Get("roster_table_locked"), "table locked line");
            if (RosterButton("TableUp").interactable) throw new Exception("seats: the table can be built before the first migration");
            Shot("desk_clear_1920_table_locked");

            // after it: cost and what is missing, then enough ore
            s.Prestiges = 1; s.Ore = 372;
            FakeRuntime.Run(0.3f);
            ExpectText(Loc.F("roster_table_short", NumberFormat.Short(g.TableUpgradeCost - 372)), "ore missing for the table");
            if (RosterButton("TableUp").interactable) throw new Exception("seats: the table can be built without the ore");
            Shot("desk_clear_1920_table_short");
            s.Ore = g.TableUpgradeCost * 1.5;
            // rats at rest: a second slinger, a better digger, a herbalist
            var sling2 = g.AddMember(HeroClass.Slinger, 4, MemberTrait.Brave, KeywordTag.Hunt);
            var dig2 = g.AddMember(HeroClass.Digger, 3, MemberTrait.Stubborn, KeywordTag.Stone);
            var herb2 = g.AddMember(HeroClass.Herbalist, 2, MemberTrait.None, null);
            RosterCalm();
            FakeRuntime.Run(0.3f);
            if (!PanelView.BadgeStates(g)[0]) throw new Exception("seats: no dot on the party tab with enough ore for the table");
            RosterButton("TableUp").onClick.Invoke();
            FakeRuntime.Run(0.4f);
            if (g.TableLevel != 1 || g.PartySlots != 5) throw new Exception("seats: build did not open a seat");
            ExpectNotice(Loc.Get("slot_opened"), "seat opened notice");
            ExpectText(Loc.F("roster_table_next", 6), "what the next level opens");
            Shot("desk_clear_1920_table_1");
            FakeRuntime.Click(Loc.Get("roster_close"));
            FakeRuntime.Run(0.3f);
            // six cards: an empty seat with a button and the arrival level, a locked one saying which level opens it
            if (SeatCards() != 2) throw new Exception("seats: expected an empty and a locked seat card, got " + SeatCards());
            ExpectText(Loc.F("seat_empty", 5), "empty seat card");
            ExpectText(Loc.F("seat_rest", 3, g.ArrivalLevel(sling2, 4)), "who rests and the arrival level");
            ExpectText(Loc.F("seat_opens_at", 2), "locked seat card");
            if (!PanelView.BadgeStates(g)[0]) throw new Exception("seats: no dot on the party tab with an empty seat");
            RosterCalm();
            FakeRuntime.Run(2.6f);
            Shot("desk_clear_1920_seats_empty");

            // send: any class is offered; the 4-star slinger joins at 80% of the average
            RosterButton("SeatButton", 0).onClick.Invoke();
            FakeRuntime.Run(0.3f);
            if (RosterTab().PickerSlot != 4) throw new Exception("seats: the list did not open for seat 5");
            int cands = FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.name == "Candidate");
            if (cands != 3) throw new Exception("seats: expected 3 resting rats of any class, got " + cands);
            int arrive = g.ArrivalLevel(sling2, 4);
            ExpectText(Loc.F("roster_arrive", arrive), "arrival level in the list");
            Shot("desk_clear_1920_seats_picker");
            FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Send" && RowOf(b).Contains(MemberDef.NameOf(sling2))).onClick.Invoke();
            FakeRuntime.Run(0.3f);
            if (g.SlotMember(4) != sling2 || g.SlotLevel(4) != arrive) throw new Exception("seats: the rat did not sit down at the promised level");
            if (RosterTab().PickerSlot >= 0 || SeatCards() != 1) throw new Exception("seats: the card did not take the rat");
            // two slingers: the lower one's class effect is greyed out
            if (g.SlotBuffActive(4) || !g.SlotBuffActive(1)) throw new Exception("seats: expected the home slinger to lead");
            ExpectText(Loc.Get("seat_buff_twice"), "second slinger's class effect line");

            // level 2, the last seat
            s.Ore = g.TableUpgradeCost * 1.25;
            FakeRuntime.Run(0.3f);
            RosterButton("SeatButton", 0).onClick.Invoke(); // the locked card leads to the table
            FakeRuntime.Run(0.3f);
            if (!RosterTab().TableOpen) throw new Exception("seats: the locked card does not lead to the table");
            RosterButton("TableUp").onClick.Invoke();
            FakeRuntime.Run(0.4f);
            RosterCalm();
            ExpectText(Loc.Get("table_max"), "every seat is set");
            if (FakeRuntime.All<UnityEngine.UI.Button>().Any(b => b.gameObject.name == "TableUp" && b.gameObject.activeInHierarchy)) throw new Exception("seats: still an upgrade button at the top level");
            Shot("desk_clear_1920_table_2");
            // an empty seat at the table is a button too
            FakeRuntime.All<UnityEngine.UI.Button>().Where(b => b.gameObject.name == "TableSeat").ElementAt(5).onClick.Invoke();
            FakeRuntime.Run(0.3f);
            if (RosterTab().PickerSlot != 5) throw new Exception("seats: an empty seat at the table does not open the list");
            if (!FakeRuntime.All<UnityEngine.UI.Button>().Any(b => b.gameObject.name == "Trade")) throw new Exception("seats: nobody offers to trade places");
            FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Send" && RowOf(b).Contains(MemberDef.NameOf(dig2))).onClick.Invoke();
            FakeRuntime.Run(1.6f);
            if (SeatCards() != 0) throw new Exception("seats: covers left with every seat taken");
            CheckSlimCards("normal");
            Shot("desk_clear_1920_seats_six");

            // trade places from the home slinger's list: levels go along, gear stays
            int lvHome = g.SlotLevel(1), lvSeat = g.SlotLevel(4);
            var home = g.SlotMember(1);
            SwapOf(1).onClick.Invoke();
            FakeRuntime.Run(0.3f);
            Shot("desk_clear_1920_seats_trade");
            RosterButton("Trade").onClick.Invoke();
            FakeRuntime.Run(0.3f);
            if (g.SlotMember(1) != sling2 || g.SlotMember(4) != home || g.SlotLevel(1) != lvSeat || g.SlotLevel(4) != lvHome) throw new Exception("seats: trading places went wrong");
            if (!g.SlotBuffActive(4)) throw new Exception("seats: the higher slinger should lead from the free seat");

            // every text size, both languages at the largest
            int ts0 = ui.TextSizeIndex;
            var undo = RosterWorst();
            for (int ts = 0; ts < UiRoot.TextScales.Length; ts++)
            {
                ui.TextSizeIndex = ts;
                FakeRuntime.Run(0.3f);
                tab();
                FakeRuntime.Run(1.5f);
                CheckSlimCards("text size " + ts);
                Shot("desk_clear_1920_seats_six_text" + ts);
            }
            RosterButton("Table").onClick.Invoke();
            FakeRuntime.Run(0.3f);
            Shot("desk_clear_1920_table_2_xl");
            Runner.SetLanguage("en");
            FakeRuntime.Run(0.4f);
            ui = FakeRuntime.All<UiRoot>().First();
            undo();
            undo = RosterWorst(); // the longest in English are others
            tab();
            CheckSlimCards("English, largest");
            Shot("desk_clear_1920_seats_six_en_xl");
            ui.TextSizeIndex = ts0;
            FakeRuntime.Run(0.3f);
            tab();
            Shot("desk_clear_1920_seats_six_en");
            undo();
            Runner.SetLanguage("ko");
            FakeRuntime.Run(0.4f);
            ui = FakeRuntime.All<UiRoot>().First();
            tab();

            // the strip: six rats in strip order, clear of each other, at three widths; a back row steps behind
            ui.SetPanelOpen(false, 0);
            s.BackRow[2] = true; // the herbalist to the very back
            RosterCalm();
            double rich = s.Acorns;
            s.Acorns = 10; // the board tour's acorns multiply damage by millions: without them somebody stands to be fought in the pictures
            g.RefreshHeroStats(true);
            foreach (int w in new[] { 1920, 1280, 1000 })
            {
                Screen.width = w;
                FakeRuntime.Run(2f);
                CheckStripSix(w);
                foreach (int at in g.StripOrder().Where((x, n) => n % 2 == 1)) // every other rat mid-strike: bars and levels still apart
                    Fire(new GameEvent { Type = GameEventType.HeroAttack, A = (int)g.SlotClass(at), Slot = at, V = 5, S = "" });
                FakeRuntime.Run(0.03f);
                CheckStripSix(w);
                // a lost pup at the end of its walk, and a cart just arriving, keep off the dock's buttons
                var view = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
                double pupT = g.PupVisibleTimer, cartT = g.CartVisibleTimer;
                g.PupVisibleTimer = 0.4; g.CartVisibleTimer = Balance.CartVisibleTime;
                FakeRuntime.Run(0.05f);
                foreach (var rt in new[] { view.PupRect, view.CartRect })
                {
                    if (!rt.gameObject.activeInHierarchy) throw new Exception("strip " + w + ": " + rt.gameObject.name + " is not out");
                    if (rt.WorldRect.x + rt.WorldRect.width > view.DockEdge + 0.5f) throw new Exception("strip " + w + ": " + rt.gameObject.name + " lies over the dock");
                }
                g.PupVisibleTimer = 0; g.CartVisibleTimer = 0;
                FakeRuntime.Run(0.1f);
                RosterHoldFight(false); // the picture with somebody to fight
                for (int k = 0; k < 60 && (k < 10 || g.Enemies.Count(u => u.Alive) < 2); k++) FakeRuntime.Run(0.1f);
                RosterHoldFight(true);
                Shot("desk_clear_" + w + "_strip_six");
            }
            s.Acorns = rich;
            g.RefreshHeroStats(true);
            Screen.width = 1920;
            FakeRuntime.Run(1f);
            // a blow by the rat in seat 5 moves that rat, not the home slinger (the event's class is the same)
            var enemy = g.Enemies.FirstOrDefault();
            Fire(new GameEvent { Type = GameEventType.HeroAttack, A = (int)HeroClass.Slinger, Slot = 4, V = 5, S = enemy == null ? "" : enemy.SpawnId.ToString() });
            float seatX = StripHero("Hero_Seat5").anchoredPosition.x, homeX = StripHero("Hero_Slinger").anchoredPosition.x;
            FakeRuntime.Run(0.05f);
            if (StripHero("Hero_Seat5").anchoredPosition.x <= seatX + 1) throw new Exception("strip: seat 5's blow did not lunge seat 5");
            if (Math.Abs(StripHero("Hero_Slinger").anchoredPosition.x - homeX) > 1) throw new Exception("strip: seat 5's blow lunged the home slinger");

            // back to rest: the seat empties, the strip closes up
            ui.SetPanelOpen(true, 0);
            tab();
            SwapOf(5).onClick.Invoke();
            FakeRuntime.Run(0.3f);
            RosterButton("Unseat").onClick.Invoke();
            FakeRuntime.Run(1.5f);
            if (!g.SlotEmpty(5) || SeatCards() != 1) throw new Exception("seats: rest did not empty the seat");
            if (FakeRuntime.All<RectTransform>().Any(r => r.gameObject.name == "Hero_Seat6" && r.gameObject.activeInHierarchy)) throw new Exception("strip: a resting rat is still drawn");
            FakeRuntime.Run(0.1f);
            if (herb2.Job != CampJob.None) throw new Exception("seats: unexpected job");
        }
        finally
        {
            for (int i = 4; i < Game.MaxPartySlots; i++) { s.Party[i] = 0; s.HeroLevels[i] = 0; }
            s.ExpeditionTable = 0;
            Screen.width = 1920;
            RosterHoldFight(false);
        }
    }

    private static int SeatCards()
    {
        return FakeRuntime.All<UnityEngine.UI.Image>().Count(i => i.gameObject.name == "Seat" && i.gameObject.activeInHierarchy);
    }

    private static RectTransform StripHero(string name)
    {
        return FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == name && r.gameObject.activeInHierarchy);
    }

    /// <summary>Six cards inside the tab, none over another, chips inside their card.</summary>
    private static void CheckSlimCards(string when)
    {
        var cards = FakeRuntime.All<UnityEngine.UI.Image>().Where(i => i.gameObject.name == "Hero" && i.gameObject.activeInHierarchy).Select(i => i.rectTransform).ToList();
        if (cards.Count != 6) throw new Exception("seats (" + when + "): " + cards.Count + " cards");
        var area = ((RectTransform)cards[0].parent).WorldRect;
        for (int i = 0; i < cards.Count; i++)
        {
            var a = cards[i].WorldRect;
            if (a.x < area.x - 0.5f || a.x + a.width > area.x + area.width + 0.5f || a.y < area.y - 0.5f) throw new Exception("seats (" + when + "): a card leaves the tab");
            for (int j = 0; j < i; j++)
            {
                var b = cards[j].WorldRect;
                if (a.x < b.x + b.width - 0.5f && b.x < a.x + a.width - 0.5f && a.y < b.y + b.height - 0.5f && b.y < a.y + a.height - 0.5f) throw new Exception("seats (" + when + "): two cards overlap");
            }
        }
        foreach (var chip in FakeRuntime.All<UnityEngine.UI.Image>().Where(i => (i.gameObject.name == "Trait" || i.gameObject.name == "Tag") && i.gameObject.activeInHierarchy))
        {
            var cardRt = (RectTransform)RosterAncestor(chip.transform, "Hero");
            if (cardRt == null) continue;
            if (chip.rectTransform.WorldRect.x + chip.rectTransform.WorldRect.width > cardRt.WorldRect.x + cardRt.WorldRect.width + 0.5f) throw new Exception("seats (" + when + "): a chip runs past its card");
        }
    }

    /// <summary>Six rats on the strip, foremost first as Game.StripOrder says; hp bars and level texts clear of each other and of the enemies.</summary>
    private static void CheckStripSix(int w)
    {
        var order = G.StripOrder();
        if (order.Count != 6) throw new Exception("strip " + w + ": " + order.Count + " in the strip order");
        float last = float.MaxValue, lastBar = float.MaxValue, lastText = float.MaxValue;
        foreach (int slot in order)
        {
            var root = StripHero(Game.IsHomeSlot(slot) ? "Hero_" + G.SlotClass(slot) : "Hero_Seat" + (slot + 1));
            var bar = FakeRuntime.All<UnityEngine.UI.Image>().First(i => i.gameObject.name == "HpBg" && i.transform.parent == root).rectTransform.WorldRect;
            float x = bar.x + bar.width / 2;
            if (x >= last) throw new Exception("strip " + w + ": slot " + slot + " stands out of order");
            if (bar.x + bar.width > lastBar - 2) throw new Exception("strip " + w + ": hp bars closer than 2px at slot " + slot);
            var lv = FakeRuntime.All<UnityEngine.UI.Text>().First(t => t.gameObject.name == "Lv" && t.transform.parent == root);
            float half = (RosterKit.ChipWidth(lv.text, 11) - 12) / 2; // drawn at its own size whatever the zoom
            var lr = lv.rectTransform.WorldRect; float mid = lr.x + lr.width / 2;
            if (mid + half > lastText - 2) throw new Exception("strip " + w + ": level texts run together at slot " + slot);
            lastText = mid - half;
            if (bar.x < 0) throw new Exception("strip " + w + ": slot " + slot + " stands off the strip");
            last = x; lastBar = bar.x;
        }
    }
}
