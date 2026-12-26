using System;
using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Stream B3 (F2): the camp notice board over the party tab. Up to three rats of different classes looking for a
    /// burrow, each a card (face, name, stars, quirk, tag and the keyword it is born with), hired with acorns; the time
    /// until new faces; a line when the burrow is full (release a resting rat from a swap list to make room).
    /// </summary>
    public sealed class RosterBoard
    {
        private readonly UiRoot _ui;
        private readonly RectTransform _root, _cards;
        private readonly Text _title, _timer, _note;
        private ulong _builtFor;
        private readonly List<KeyValuePair<Button, int>> _hire = new List<KeyValuePair<Button, int>>();

        public RosterBoard(UiRoot ui, RectTransform area, Action onClose)
        {
            _ui = ui;
            var bg = UiKit.Image("RosterBoard", area, UiKit.Panel, true);
            _root = bg.rectTransform;
            UiKit.Place(_root, 0, 0, 1, 1);
            _title = UiKit.Text("Title", _root, Loc.Get("roster_board_title"), 14, TextAnchor.MiddleLeft, UiKit.Accent);
            UiKit.Place(_title.rectTransform, 0, 1, 0.5f, 1, 10, -34, 0, 4);
            _timer = UiKit.Text("Timer", _root, "", 12, TextAnchor.MiddleRight, UiKit.TextDim);
            UiKit.Place(_timer.rectTransform, 0.4f, 1, 1, 1, 0, -34, 112, 4);
            var close = UiKit.Button("Close", _root, Loc.Get("roster_close"), onClose, 12);
            UiKit.PlaceAt(close.GetComponent<RectTransform>(), 1, 1, -6, -5, 96, 26, 1, 1);
            _cards = UiKit.Rect("Cards", _root);
            UiKit.Place(_cards, 0, 0, 1, 1, 6, 34, 6, 40);
            _note = UiKit.Text("Note", _root, "", 12, TextAnchor.MiddleCenter, UiKit.TextDim);
            UiKit.Place(_note.rectTransform, 0, 0, 1, 0, 10, 4, 10, -30);
        }

        public void Close() { UnityEngine.Object.Destroy(_root.gameObject); }

        public void Refresh()
        {
            var g = _ui.Game;
            UiKit.SetText(_timer, Loc.F("roster_board_next", NumberFormat.Duration(g.BoardRefreshIn)));
            string note = g.BurrowFull ? UiKit.Rich(Loc.F("roster_board_full", g.Members.Count, Balance.MemberCap), UiKit.BadText) : Loc.F("roster_board_acorns", NumberFormat.Short(g.S.Acorns));
            UiKit.SetText(_note, note);
            // rebuild when the offer changes; the hire buttons follow the acorns every frame
            ulong sig = RosterKit.Sig(RosterKit.Sig(RosterKit.Sig(RosterKit.SigStart, Loc.Lang.GetHashCode() + (long)(RosterKit.CanvasScale(_cards) * 1000) * 7919), (long)(_cards.rect.width * 16)), (long)(_cards.rect.height * 16));
            foreach (var m in g.Members) sig = RosterKit.Sig(sig, (int)m.Class * 64 + m.Stars * 8 + (g.InParty(m) ? 1 : 0)); // the "who we have" lines
            for (int i = 0; i < g.Board.Count; i++) sig = RosterKit.Sig(RosterKit.Sig(sig, g.Board[i]), (int)g.Board[i].Class);
            if (sig != _builtFor) { _builtFor = sig; Build(g); }
            foreach (var kv in _hire)
            {
                int i = kv.Value;
                if (i >= g.Board.Count) continue;
                bool can = g.CanRecruit(i);
                string why = g.BurrowFull ? Loc.Get("roster_board_no_room") : can ? Loc.Get("roster_board_hire") : Loc.Get("roster_board_short");
                double cost = g.RecruitCost(g.Board[i]);
                string price = Loc.F("roster_board_cost", NumberFormat.Short(cost));
                if (cost > g.S.Acorns) price += " · " + Loc.F("roster_table_short", NumberFormat.Short(cost - g.S.Acorns)); // how many more, not only the price
                UiKit.SetButton(kv.Key, why + "\n" + UiKit.Rich(price, can ? UiKit.TextColor : UiKit.BadText), can);
                kv.Key.GetComponent<Image>().color = can ? UiKit.Hex("5f8a43") : UiKit.BtnOffColor;
            }
        }

        private void Build(Game g)
        {
            UiKit.Clear(_cards);
            _hire.Clear();
            if (g.Board.Count == 0)
            {
                var t = UiKit.Text("Empty", _cards, Loc.Get("roster_board_empty"), 13, TextAnchor.MiddleCenter, UiKit.TextDim);
                UiKit.Place(t.rectTransform, 0, 0, 1, 1);
                return;
            }
            var size = _cards.rect.size;
            int n = g.Board.Count;
            int cols = size.x >= 540 ? n : 1; // side by side when there is room, else a column
            float gap = 6, cw = (size.x - gap * (cols - 1)) / cols, ch = cols == 1 ? Math.Max(110, (size.y - gap * (n - 1)) / n) : size.y;
            for (int i = 0; i < n; i++)
            {
                var m = g.Board[i];
                var card = UiKit.Image("BoardCard", _cards, UiKit.PanelLight, true).rectTransform;
                UiKit.PlaceAt(card, 0, 1, (cols == 1 ? 0 : i * (cw + gap)), -(cols == 1 ? i * (ch + gap) : 0), cw, ch, 0, 1);
                var mm = m;
                UiKit.Tooltip(card.GetComponent<Image>(), () => Tip(mm));
                bool tall = cols > 1 && ch >= 230;
                var lines = About(g, m);
                var now = g.SlotMember((int)m.Class); // About's last line but one, when somebody has the job
                // the rat first (concept, 12-26): as big as whole screen pixels allow while its words keep their lines
                const float nameH = 40, hireH = 48, lineU = 15; // units: name and stars, the button under the words, one line of words
                const float chipH = 23;
                float words = 4 + nameH + 2 + chipH + lineU * 3 + hireH, k = tall ? RosterKit.FitScale(_cards, cw - 24, ch - 4 - 2 - words) : RosterKit.FitScale(_cards, cw * 0.4f, ch - 12);
                if (tall && k < 2) { words = 4 + nameH + 2 + chipH + lineU * 1.5f + hireH; k = RosterKit.FitScale(_cards, cw - 24, ch - 4 - 2 - words); } // a low card (2x text): one line of words less rather than a tiny rat
                float pw = RosterKit.FaceW * k, ph = RosterKit.FaceH * k;
                float plateH = !tall ? ch - 8 : Mathf.Max(ph + 2, ch - 4 - words);
                var plate = UiKit.Image("Plate", card, PartyTab.PlateColor(m.Class)).rectTransform;
                UiKit.PlaceAt(plate, 0, 1, 4, -4, tall ? cw - 8 : pw + 4, plateH, 0, 1);
                var floor = UiKit.Image("Floor", plate, new Color(0, 0, 0, 0.10f)).rectTransform;
                UiKit.Place(floor, 0, 0, 1, 0, 0, 0, 0, -7 * k);
                var face = UiKit.Icon("Face", plate, "hero_" + HeroDef.Get(m.Class).Key, k, false);
                face.sprite = PartyTab.MemberFace(m) ?? face.sprite; // this rat's own fur, hair and eyes (MemberLook)
                UiKit.PlaceAt(face.rectTransform, tall ? 0.5f : 0, 0, tall ? 0 : 2, 2, pw, ph, tall ? 0.5f : 0, 0);
                float top = tall ? 4 + plateH + 4 : 6, left = tall ? 8 : 16 + pw;
                var anchor = tall ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
                var name = UiKit.Text("Name", card, MemberDef.NameOf(m) + "\n" + RosterKit.Stars(m.Stars), 14, anchor);
                if (!RosterKit.Fits(name, MemberDef.NameOf(m), cw - left - 8)) UiKit.SetFontSize(name, 12);
                UiKit.Place(name.rectTransform, 0, 1, 1, 1, left, -(top + nameH), 8, top);
                var sub = UiKit.Text("Info", card, "", 12, anchor);
                float chips = PlaceChips(card, m, left, cw - left - 8, top + nameH + 2, tall) ? chipH : 0;
                float room = ch - top - nameH - 2 - chips - hireH, lineH = sub.fontSize * 1.25f;
                UiKit.Place(sub.rectTransform, 0, 0, 1, 1, left, hireH, 8, top + nameH + 2 + chips);
                // short of lines: who has the job now goes first, then the quirk's description (both are in the tooltip or the cards);
                // what hiring changes always stays
                Func<int> need = () => { int c = 0; foreach (var l in lines) c += Math.Max(1, (int)Math.Ceiling((RosterKit.ChipWidth(l, sub.fontSize) - 12) / ((cw - left - 8) * 1.04f))); return c; };
                if (need() * lineH > room + 2) { int at = lines.Count - 2; if (now != null) lines.RemoveAt(at); }
                if (need() * lineH > room + 2) lines[lines.Count - 1] = AfterHire(g, m, true);
                if (need() * lineH > room + 2 && lines.Count > 1) lines.RemoveAt(0);
                string info = string.Join("\n", lines.ToArray());
                UiKit.SetText(sub, info);
                var hire = UiKit.Button("Hire", card, "", null, 12);
                int idx = i;
                hire.onClick.AddListener(() => _ui.Runner.Act(() => g.Recruit(idx)));
                UiKit.Place(hire.GetComponent<RectTransform>(), 0, 0, 1, 0, left, 8, 8, -46);
                _hire.Add(new KeyValuePair<Button, int>(hire, i));
            }
        }

        /// <summary>Quirk (icon and name) and tag as chips in a row, like on the party's cards. False = the rat has neither.</summary>
        private static bool PlaceChips(RectTransform card, Member m, float left, float width, float y, bool centred)
        {
            string trait = m.Trait == MemberTrait.None ? null : Loc.Get(MemberDef.TraitLocKey(m.Trait)), tag = m.Tag.HasValue ? RosterKit.TagWithInnate(m.Tag.Value) : null;
            if (trait == null && tag == null) return false;
            Image tb = null, gb = null;
            float tw = 0, gw = 0;
            if (trait != null)
            {
                var t = RosterKit.Chip("Trait", card, out tb, () => RosterKit.TraitTip(m));
                var icon = UiKit.Icon("Quirk", tb.transform, "icon_trait_1", 1, false);
                RosterKit.SetQuirk(icon, m.Trait);
                tw = RosterKit.FitChip(tb, t, icon, trait, true);
            }
            if (tag != null)
            {
                var g = RosterKit.Chip("Tag", card, out gb, () => RosterKit.TagTip(m.Tag.Value));
                gw = RosterKit.FitChip(gb, g, null, tag, false);
                if (tw + (tw > 0 ? 4 : 0) + gw > width) gw = RosterKit.FitChip(gb, g, null, RosterKit.TagName(m.Tag.Value), false);
            }
            float x = left + (centred ? Mathf.Max(0, (width - tw - gw - (tw > 0 && gw > 0 ? 4 : 0)) / 2) : 0);
            if (tb != null) { UiKit.PlaceAt(tb.rectTransform, 0, 1, x, -y, tw, 20, 0, 1); x += tw + 4; }
            if (gb != null) UiKit.PlaceAt(gb.rectTransform, 0, 1, x, -y, gw, 20, 0, 1);
            return true;
        }

        /// <summary>What to weigh before hiring: what the quirk does, who of the class goes on the expedition now, how many rest and whether two could merge.</summary>
        private static List<string> About(Game g, Member m)
        {
            var lines = new List<string>();
            lines.Add(m.Trait == MemberTrait.None ? UiKit.Rich(RosterKit.TraitName(m), UiKit.TextDim) : Loc.Get(MemberDef.TraitDescLocKey(m.Trait)));
            string cls = Loc.Get("class_" + (int)m.Class);
            var now = g.SlotMember((int)m.Class);
            if (now != null) lines.Add(UiKit.Rich(Loc.F("roster_board_now", cls), UiKit.TextDim) + " " + RosterKit.Stars(now.Stars));
            lines.Add(AfterHire(g, m, false));
            return lines;
        }

        /// <summary>What hiring changes: how many of the class rest, and whether two could merge (short: without the class's name, the card has it).</summary>
        private static string AfterHire(Game g, Member m, bool brief)
        {
            int rest = 0;
            bool twin = false;
            foreach (var o in g.Members)
            {
                if (o.Class != m.Class) continue;
                if (!g.InParty(o)) rest++;
                if (o.Stars == m.Stars && m.Stars < MemberDef.MaxStars) twin = true;
            }
            string line = brief ? Loc.F("roster_board_after_s", rest, rest + 1) : Loc.F("roster_board_after", Loc.Get("class_" + (int)m.Class), rest, rest + 1);
            return UiKit.Rich(line, UiKit.TextDim) + (twin ? UiKit.Rich(" · " + Loc.Get("roster_board_twin"), UiKit.Good) : "");
        }

        private static string Tip(Member m)
        {
            string t = RosterKit.StarsTip(m.Stars);
            if (m.Trait != MemberTrait.None) t += "\n" + RosterKit.TraitTip(m);
            if (m.Tag.HasValue) t += "\n" + RosterKit.TagTip(m.Tag.Value);
            return t;
        }
    }

    /// <summary>
    /// Stream B3 (F2): small notices about the burrow while the menu is closed — a rat joined (or a pup grew up), new
    /// faces on the notice board, the burrow was full. Lives on the UiRoot object (survives rebuilds).
    /// </summary>
    public sealed class RosterNotices : MonoBehaviour
    {
        private UiRoot _ui;
        private readonly List<long> _joined = new List<long>();
        private readonly HashSet<long> _pups = new HashSet<long>();
        /// <summary>The notice board got new rats since the player last opened it (the tab's board button glows).</summary>
        public static bool BoardNews;

        public void Init(UiRoot ui)
        {
            _ui = ui;
            ui.Runner.OnEvent += OnEvent;
            ui.Runner.OnReset += OnReset;
        }

        private void OnDestroy()
        {
            if (_ui == null || _ui.Runner == null) return;
            _ui.Runner.OnEvent -= OnEvent;
            _ui.Runner.OnReset -= OnReset;
        }

        /// <summary>Another game was loaded or a new one started: the news and the names waiting belong to the old one.</summary>
        private void OnReset()
        {
            BoardNews = false;
            _joined.Clear();
            _pups.Clear();
        }

        private void OnEvent(GameEvent e)
        {
            long id;
            switch (e.Type)
            {
                case GameEventType.MemberJoined: // wait for the frame's end: a grown pup also sends PupGrown right after
                    if (long.TryParse(e.S, out id)) _joined.Add(id);
                    break;
                case GameEventType.PupGrown:
                    if (long.TryParse(e.S, out id)) _pups.Add(id);
                    break;
                case GameEventType.BoardRefreshed:
                    BoardNews = true;
                    if (!UiRoot.QuietToasts) _ui.Toast(Loc.F("roster_toast_board", e.A)); // routine: hidden with "fewer notifications"
                    break;
                case GameEventType.SlotUnlocked: // F3b: one more seat at the table; the party tab's dot stays until somebody sits there
                    _ui.Toast(UiKit.Rich(Loc.Get("slot_opened"), UiKit.Accent), 6f);
                    break;
                case GameEventType.BurrowFull:
                    _ui.Toast(UiKit.Rich(Loc.F("roster_toast_full", NumberFormat.Short(e.V)), UiKit.Accent), 6f);
                    break;
            }
        }

        private float _pruneAt;
        private const float PruneEvery = 30;

        /// <summary>Forget the pictures of looks no rat of the teahouse or the board wears (UI-35): at most those looks and a few on their way out stay.</summary>
        private void PruneLooks()
        {
            if (Time.unscaledTime < _pruneAt) return;
            _pruneAt = Time.unscaledTime + PruneEvery;
            var s = _ui.Game.S;
            if (SpriteFactory.LookCount <= Balance.BoardSize) return;
            var worn = new HashSet<string>();
            foreach (var m in s.Members) worn.Add(MemberLook.Suffix(m));
            foreach (var m in s.Board) worn.Add(MemberLook.Suffix(m));
            SpriteFactory.PruneLooks(worn);
        }

        private void Update()
        {
            PruneLooks();
            if (_joined.Count == 0) return;
            var g = _ui.Game;
            foreach (var id in _joined)
            {
                var m = g.S.MemberById(id);
                if (m == null) continue;
                string who = MemberDef.NameOf(m) + " " + UiKit.Rich("★" + m.Stars, UiKit.Accent);
                _ui.Toast(Loc.F(_pups.Contains(id) ? "roster_toast_pup" : "roster_toast_join", who), 5f); // a new rat is rare: shown even with fewer notifications
            }
            _joined.Clear();
            _pups.Clear();
        }
    }
}
