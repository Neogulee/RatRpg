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
        private readonly HeroClass _class;
        private readonly RectTransform _root;
        private readonly Text _title;
        private readonly RectTransform _list;
        private ulong _builtFor;
        private const float ButtonsW = 336; // release + merge + send, right of the words

        public HeroClass Class { get { return _class; } }
        public bool Open { get { return _root != null; } }

        public RosterPicker(UiRoot ui, RectTransform area, HeroClass cls, Action onClose)
        {
            _ui = ui;
            _class = cls;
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

        /// <summary>Resting rats of the class, best first (stars, then level, then oldest).</summary>
        public static List<Member> Candidates(Game g, HeroClass cls)
        {
            return g.Bench().Where(m => m.Class == cls).OrderByDescending(m => m.Stars).ThenByDescending(m => m.Level).ThenBy(m => m.Id).ToList();
        }

        public void Refresh()
        {
            var g = _ui.Game;
            UiKit.SetText(_title, Loc.F("roster_pick_title", Loc.Get("class_" + (int)_class)));
            var cur = g.PartyMember(_class);
            // rebuild only when what the rows show changes (gold ticking does not touch this list)
            ulong sig = RosterKit.Sig(RosterKit.Sig(RosterKit.SigStart, Loc.Lang.GetHashCode() + (long)(RosterKit.CanvasScale(_root) * 1000) * 7919), (int)_root.rect.width);
            if (cur != null) sig = RosterKit.Sig(RosterKit.Sig(sig, cur), g.LevelOf(cur));
            for (int i = 0; i < g.Members.Count; i++)
            {
                var m = g.Members[i];
                if (m.Class != _class || g.InParty(m)) continue;
                sig = RosterKit.Sig(RosterKit.Sig(RosterKit.Sig(sig, m), m.Level), g.ArrivalLevel(m));
            }
            for (int i = 0; i < KeywordDef.TagCount; i++) sig = RosterKit.Sig(sig, g.TagCount((KeywordTag)i));
            if (sig == _builtFor) return;
            _builtFor = sig;
            var cands = Candidates(g, _class);
            UiKit.Clear(_list);
            if (cur != null) MemberRow(g, cur, cur, true);
            if (cands.Count == 0)
            {
                var row = UiKit.Row("Empty", _list, 52, UiKit.WithAlpha(UiKit.Bg, 0f));
                var t = UiKit.Text("T", row, Loc.F("roster_pick_empty", Loc.Get("class_" + (int)_class)), 12, TextAnchor.MiddleCenter, UiKit.TextDim);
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
            var name = UiKit.Text("Name", row, MemberDef.NameOf(m) + "  " + RosterKit.Stars(m.Stars) + "  " + UiKit.Rich(lv, UiKit.TextDim), 14, TextAnchor.LowerLeft);
            UiKit.Place(name.rectTransform, 0, 1, 1, 1, left, -28, isCur ? narrow ? 120 : 172 : textRight, 4);
            string line = RosterKit.TraitName(m);
            if (m.Tag.HasValue) line += "  ·  " + RosterKit.TagWithInnate(m.Tag.Value);
            string delta = isCur ? null : TagDelta(g, m, cur);
            if (delta != null) line += "\n" + delta;
            var sub = UiKit.Text("Sub", row, line, 12, TextAnchor.UpperLeft, UiKit.TextDim);
            UiKit.Place(sub.rectTransform, 0, 1, 1, 1, left, -70, isCur ? narrow ? 120 : 172 : textRight, 30); // two lines: quirk · tag, then the tag change
            if (isCur)
            {
                var on = UiKit.Text("OnTrip", row, Loc.Get("roster_on_trip"), 12, TextAnchor.MiddleCenter, UiKit.Accent);
                UiKit.PlaceAt(on.rectTransform, 1, 0.5f, -8, 0, 156, 40, 1, 0.5f);
                return;
            }
            var send = UiKit.Button("Send", row, Loc.Get("roster_send") + "\n" + UiKit.Rich(Loc.F("roster_arrive", g.ArrivalLevel(m)), UiKit.TextDim), () => _ui.Runner.Act(() => g.AssignMember(mm)), 12);
            send.GetComponent<Image>().color = UiKit.Hex("5f8a43");
            UiKit.Tooltip(send, () => Loc.Get("roster_swap_hint"));
            float by = narrow ? 8 : (rowH - 44) / 2f; // buttons: vertically centred, or on the bottom line
            UiKit.PlaceAt(send.GetComponent<RectTransform>(), 1, 0, -8, by, 156, 44, 1, 0);
            // F2: send a resting rat away for good (makes room in a full burrow), after a confirmation
            var rel = UiKit.Button("Release", row, Loc.Get("roster_release"), () => _ui.ShowPopup(Loc.Get("roster_release_title"),
                Loc.F("roster_release_body", MemberDef.NameOf(mm) + "  " + RosterKit.Stars(mm.Stars)), Loc.Get("roster_release"), () => g.ReleaseMember(mm), Loc.Get("cancel"), null), 11);
            rel.GetComponent<Image>().color = UiKit.BtnOffColor;
            UiKit.PlaceAt(rel.GetComponent<RectTransform>(), 1, 0, -254, by, 76, 44, 1, 0);
            if (cur != null && g.CanMerge(cur, m))
            {
                var cc = cur;
                var merge = UiKit.Button("Merge", row, Loc.Get("roster_merge") + "\n" + UiKit.Rich("★+1", UiKit.Accent), () => _ui.Runner.Act(() => g.Merge(cc, mm)), 12);
                UiKit.Tooltip(merge, () => Loc.Get("roster_merge_hint"));
                UiKit.PlaceAt(merge.GetComponent<RectTransform>(), 1, 0, -170, by, 76, 44, 1, 0);
            }
        }

        /// <summary>"◆돌 1→2 · ◆불씨 2→1": how sending this rat would move the party's tag counts (null if no change).</summary>
        public static string TagDelta(Game g, Member incoming, Member outgoing)
        {
            KeywordTag? a = incoming.Tag, b = outgoing == null ? null : outgoing.Tag;
            if (a == b) return null;
            var parts = new List<string>();
            if (a.HasValue) { int n = g.TagCount(a.Value); parts.Add(Loc.F("roster_tag_delta", RosterKit.TagName(a.Value), n, n + 1)); }
            if (b.HasValue) { int n = g.TagCount(b.Value); parts.Add(Loc.F("roster_tag_delta", RosterKit.TagName(b.Value), n, Math.Max(0, n - 1))); }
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
