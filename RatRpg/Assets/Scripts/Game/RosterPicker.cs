using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Stream B3 (F1): the swap list over the party tab. Opened from a slot card's "swap" button: who is in the slot now,
    /// then every resting rat of that class (best first) with "send" (and the level it arrives at, and how the party's tag
    /// counts change) and "merge" when two of the same stars can become one.
    /// </summary>
    public sealed class RosterPicker
    {
        private readonly UiRoot _ui;
        private readonly int _slot;
        private readonly RectTransform _root;
        private readonly Text _title;
        private readonly RectTransform _list;
        private ulong _builtFor;
        private const float ButtonsW = 336; // release + merge + send, right of the words

        public int Slot { get { return _slot; } }
        public bool Open { get { return _root != null; } }

        public RosterPicker(UiRoot ui, RectTransform area, int slot, Action onClose)
        {
            _ui = ui;
            _slot = slot;
            var bg = UiKit.Image("RosterPicker", area, UiKit.Panel, true); // blocks the cards under it
            _root = bg.rectTransform;
            UiKit.Place(_root, 0, 0, 1, 1);
            _title = UiKit.Text("Title", _root, "", 14, TextAnchor.MiddleLeft, UiKit.Accent);
            UiKit.Place(_title.rectTransform, 0, 1, 1, 1, 10, -34, 120, 4);
            var close = UiKit.Button("Close", _root, Loc.Get("roster_close"), onClose, 12);
            UiKit.PlaceAt(close.GetComponent<RectTransform>(), 1, 1, -6, -5, 96, 26, 1, 1);
            ScrollRect sr;
            _list = UiKit.ScrollList("List", _root, out sr, 4);
            UiKit.Place((RectTransform)sr.transform, 0, 0, 1, 1, 6, 6, 6, 38);
        }

        public void Close()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }

        /// <summary>
        /// Who can take this slot, best first (stars, then level, then oldest): resting rats — of the class for a home slot, of any
        /// class for a free seat (F3b) — then those already on the expedition who can trade places with it.
        /// </summary>
        public static List<Member> Candidates(Game g, int slot)
        {
            return g.S.Members.Where(m => g.CanPlace(m, slot)).OrderBy(m => g.SlotOf(m) < 0 ? 0 : 1).ThenByDescending(m => m.Stars).ThenByDescending(m => m.Level).ThenBy(m => m.Id).ToList();
        }

        /// <summary>Is there a resting rat who could take this slot?</summary>
        public static bool AnyResting(Game g, int slot) { int n; return BestResting(g, slot, out n) != null; }

        /// <summary>The resting rat the list would show first (most stars, then level, then oldest) and how many could go; no list built.</summary>
        public static Member BestResting(Game g, int slot, out int count)
        {
            Member best = null;
            count = 0;
            for (int i = 0; i < g.Members.Count; i++)
            {
                var m = g.Members[i];
                if (g.SlotOf(m) >= 0 || !g.CanPlace(m, slot)) continue;
                count++;
                if (best == null || m.Stars > best.Stars || (m.Stars == best.Stars && (m.Level > best.Level || (m.Level == best.Level && m.Id < best.Id)))) best = m;
            }
            return best;
        }

        public void Refresh()
        {
            var g = _ui.Game;
            UiKit.SetText(_title, Game.IsHomeSlot(_slot) ? Loc.F("roster_pick_title", Loc.Get("class_" + _slot)) : Loc.F("seat_pick_title", _slot + 1));
            var cur = g.SlotMember(_slot);
            // rebuild only when what the rows show changes (gold ticking does not touch this list)
            ulong sig = RosterKit.Sig(RosterKit.Sig(RosterKit.SigStart, Loc.Lang.GetHashCode() + (long)(RosterKit.CanvasScale(_root) * 1000) * 7919), (int)_root.rect.width);
            if (cur != null) sig = RosterKit.Sig(RosterKit.Sig(sig, cur), g.LevelOf(cur));
            for (int i = 0; i < g.Members.Count; i++)
            {
                var m = g.Members[i];
                if (!g.CanPlace(m, _slot)) continue;
                sig = RosterKit.Sig(RosterKit.Sig(RosterKit.Sig(RosterKit.Sig(sig, m), g.LevelOf(m)), g.ArrivalLevel(m, _slot)), g.SlotOf(m));
            }
            for (int i = 0; i < KeywordDef.TagCount; i++) sig = RosterKit.Sig(sig, g.BuildTagCount((KeywordTag)i));
            if (sig == _builtFor) return;
            _builtFor = sig;
            var cands = Candidates(g, _slot);
            UiKit.Clear(_list);
            if (cur != null) MemberRow(g, cur, cur, true);
            if (cands.Count == 0)
            {
                var row = UiKit.Row("Empty", _list, 52, UiKit.WithAlpha(UiKit.Bg, 0f));
                var t = UiKit.Text("T", row, Game.IsHomeSlot(_slot) ? Loc.F("roster_pick_empty", Loc.Get("class_" + _slot)) : Loc.Get("seat_nobody"), 12, TextAnchor.MiddleCenter, UiKit.TextDim);
                UiKit.Place(t.rectTransform, 0, 0, 1, 1, 8, 2, 8, 2);
                return;
            }
            foreach (var m in cands) MemberRow(g, m, cur, false);
        }

        private void MemberRow(Game g, Member m, Member cur, bool isCur)
        {
            // a narrow list (large text): the words take the full width and the buttons drop to a line of their own
            float left = 16 + RosterKit.FaceW * RosterKit.FaceScale(_root); // right of the face
            bool narrow = _root.rect.width - 12 - left - ButtonsW < 230;
            float rowH = narrow && !isCur ? 124 : 72, textRight = narrow ? 8 : ButtonsW;
            var row = UiKit.Row(isCur ? "Current" : "Candidate", _list, rowH, isCur ? UiKit.WithAlpha(UiKit.Bg, 0.6f) : UiKit.PanelLight);
            row.GetComponent<Image>().raycastTarget = true;
            var mm = m;
            UiKit.Tooltip(row.GetComponent<Image>(), () => RowTip(mm));
            var face = UiKit.Icon("Face", row, "hero_" + HeroDef.Get(m.Class).Key, 1, false);
            face.sprite = PartyTab.MemberFace(m) ?? face.sprite; // this rat's own fur, hair and eyes (MemberLook)
            RosterKit.PlaceFace(face, 8, 72);
            string lv = g.LevelOf(m) > 0 ? Loc.F("level", g.LevelOf(m)) : Loc.Get("roster_rookie");
            var name = UiKit.Text("Name", row, "", 14, TextAnchor.LowerLeft);
            float textW = _root.rect.width - 12 - 4 - left - (isCur ? narrow ? 120 : 172 : textRight);
            RosterKit.NameLine(name, 14, textW, m, lv);
            UiKit.Place(name.rectTransform, 0, 1, 1, 1, left, -28, isCur ? narrow ? 120 : 172 : textRight, 4);
            string line = RosterKit.TraitName(m);
            if (m.Tag.HasValue) line += "  ·  " + RosterKit.TagWithInnate(m.Tag.Value);
            string delta = isCur || g.SlotOf(m) >= 0 ? null : TagDelta(g, m, cur);
            var sub = UiKit.Text("Sub", row, "", 12, TextAnchor.UpperLeft, UiKit.TextDim);
            float quirk = RosterKit.RowQuirk(row, m, left, 30 + sub.fontSize * 0.65f);
            textW -= quirk;
            if (m.Tag.HasValue && !RosterKit.Fits(sub, line, textW)) line = RosterKit.TraitName(m) + "  ·  " + RosterKit.TagName(m.Tag.Value); // the keyword's name is in the tooltip
            if (delta != null) line += "\n" + delta;
            UiKit.SetText(sub, line);
            UiKit.Place(sub.rectTransform, 0, 1, 1, 1, left + quirk, -70, isCur ? narrow ? 120 : 172 : textRight, 30); // two lines: quirk · tag, then the tag change
            if (isCur)
            {
                var on = UiKit.Text("OnTrip", row, Loc.Get("roster_on_trip"), 12, TextAnchor.MiddleCenter, UiKit.Accent);
                bool free = g.CanUnassignSlot(_slot);
                UiKit.PlaceAt(on.rectTransform, 1, 0.5f, free ? -88 : -8, 0, free ? 76 : 156, 40, 1, 0.5f);
                if (!free) return;
                // a free seat may stand empty: its rat can go back to rest
                var off = UiKit.Button("Unseat", row, Loc.Get("seat_rest_btn"), () => _ui.Runner.Act(() => g.UnassignSlot(_slot)), 12);
                UiKit.Tooltip(off, () => Loc.Get("seat_rest_tip"));
                UiKit.PlaceAt(off.GetComponent<RectTransform>(), 1, 0.5f, -8, 0, 76, 44, 1, 0.5f);
                return;
            }
            int from = g.SlotOf(m);
            if (from >= 0)
            {
                var trade = UiKit.Button("Trade", row, Loc.Get("seat_trade") + "\n" + UiKit.Rich(Loc.F("seat_no", from + 1), UiKit.TextDim), () => _ui.Runner.Act(() => g.PlaceMember(mm, _slot)), 12);
                trade.GetComponent<Image>().color = UiKit.Hex("6b5a8a");
                UiKit.Tooltip(trade, () => Loc.Get("seat_trade_tip"));
                UiKit.PlaceAt(trade.GetComponent<RectTransform>(), 1, 0, -8, narrow ? 8 : (rowH - 44) / 2f, 156, 44, 1, 0);
                return;
            }
            var send = UiKit.Button("Send", row, Loc.Get("roster_send") + "\n" + UiKit.Rich(Loc.F("roster_arrive", g.ArrivalLevel(m, _slot)), UiKit.TextDim), () => _ui.Runner.Act(() => g.PlaceMember(mm, _slot)), 12);
            send.GetComponent<Image>().color = UiKit.Hex("5f8a43");
            UiKit.Tooltip(send, () => Loc.Get(Game.IsHomeSlot(_slot) ? "roster_swap_hint" : "roster_swap_free_hint"));
            float by = narrow ? 8 : (rowH - 44) / 2f; // buttons: vertically centred, or on the bottom line
            UiKit.PlaceAt(send.GetComponent<RectTransform>(), 1, 0, -8, by, 156, 44, 1, 0);
            // F2: send a resting rat away for good (makes room in a full burrow), after a confirmation
            var rel = UiKit.Button("Release", row, Loc.Get("roster_release"), () => _ui.ShowPopup(Loc.Get("roster_release_title"),
                Loc.F("roster_release_body", MemberDef.NameOf(mm) + "  " + RosterKit.Stars(mm.Stars)), Loc.Get("roster_release"), () => g.ReleaseMember(mm), Loc.Get("cancel"), null), 11);
            rel.GetComponent<Image>().color = UiKit.BtnOffColor;
            UiKit.PlaceAt(rel.GetComponent<RectTransform>(), 1, 0, -254, by, 76, 44, 1, 0);
            if (cur != null && g.CanMerge(cur, m)) // same class only
            {
                var cc = cur;
                var merge = UiKit.Button("Merge", row, Loc.Get("roster_merge") + "\n" + UiKit.Rich("★+1", UiKit.Accent), () => _ui.Runner.Act(() => g.Merge(cc, mm)), 12);
                UiKit.Tooltip(merge, () => Loc.Get("roster_merge_hint"));
                UiKit.PlaceAt(merge.GetComponent<RectTransform>(), 1, 0, -170, by, 76, 44, 1, 0);
            }
        }

        /// <summary>"◆돌 1→2 · ◆불씨 2→1": how sending this rat would move the build's tag counts, the ones in the tab's header (null if no change).</summary>
        public static string TagDelta(Game g, Member incoming, Member outgoing)
        {
            KeywordTag? a = incoming.Tag, b = outgoing == null ? null : outgoing.Tag;
            if (a == b) return null;
            var parts = new List<string>();
            if (a.HasValue) { int n = g.BuildTagCount(a.Value); parts.Add(Loc.F("roster_tag_delta", RosterKit.TagName(a.Value), n, n + 1)); }
            if (b.HasValue) { int n = g.BuildTagCount(b.Value); parts.Add(Loc.F("roster_tag_delta", RosterKit.TagName(b.Value), n, Math.Max(0, n - 1))); }
            return "(" + string.Join(" · ", parts.ToArray()) + ")";
        }

        private static string RowTip(Member m)
        {
            string t = RosterKit.StarsTip(m.Stars);
            if (m.Trait != MemberTrait.None) t += "\n" + RosterKit.TraitTip(m);
            if (m.Tag.HasValue) t += "\n" + RosterKit.TagTip(m.Tag.Value);
            return t;
        }
    }
}
