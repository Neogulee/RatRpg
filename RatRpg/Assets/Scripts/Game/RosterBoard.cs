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
            for (int i = 0; i < g.Board.Count; i++) sig = RosterKit.Sig(RosterKit.Sig(sig, g.Board[i]), (int)g.Board[i].Class);
            if (sig != _builtFor) { _builtFor = sig; Build(g); }
            foreach (var kv in _hire)
            {
                int i = kv.Value;
                if (i >= g.Board.Count) continue;
                bool can = g.CanRecruit(i);
                string why = g.BurrowFull ? Loc.Get("roster_board_no_room") : can ? Loc.Get("roster_board_hire") : Loc.Get("roster_board_short");
                UiKit.SetButton(kv.Key, why + "\n" + UiKit.Rich(Loc.F("roster_board_cost", NumberFormat.Short(g.RecruitCost(g.Board[i]))), can ? UiKit.TextColor : UiKit.BadText), can);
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
                float k = RosterKit.ArtScale(_cards, tall ? 2 : 1); // whole screen pixels (UI-22)
                var face = UiKit.Icon("Face", card, "hero_" + HeroDef.Get(m.Class).Key, k, false);
                face.sprite = PartyTab.MemberFace(m) ?? face.sprite; // this rat's own fur, hair and eyes (MemberLook)
                if (tall) UiKit.PlaceAt(face.rectTransform, 0.5f, 1, 0, -8, 42 * k, 49 * k, 0.5f, 1);
                else UiKit.PlaceAt(face.rectTransform, 0, 1, 8, -8, 42 * k, 49 * k, 0, 1);
                float top = tall ? 8 + 49 * k + 4 : 8, left = tall ? 8 : 16 + 42 * k;
                var anchor = tall ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
                var name = UiKit.Text("Name", card, MemberDef.NameOf(m) + "\n" + RosterKit.Stars(m.Stars), 14, anchor);
                UiKit.Place(name.rectTransform, 0, 1, 1, 1, left, -(top + 42), 8, top);
                string info = RosterKit.TraitName(m);
                if (m.Trait != MemberTrait.None) info += UiKit.Rich("  " + Loc.Get(MemberDef.TraitDescLocKey(m.Trait)), UiKit.TextDim);
                if (m.Tag.HasValue) info += "\n" + RosterKit.TagWithInnate(m.Tag.Value);
                var sub = UiKit.Text("Info", card, info, 12, anchor);
                UiKit.Place(sub.rectTransform, 0, 0, 1, 1, left, 52, 8, top + 46);
                var hire = UiKit.Button("Hire", card, "", null, 12);
                int idx = i;
                hire.onClick.AddListener(() => _ui.Runner.Act(() => g.Recruit(idx)));
                UiKit.Place(hire.GetComponent<RectTransform>(), 0, 0, 1, 0, left, 8, 8, -46);
                _hire.Add(new KeyValuePair<Button, int>(hire, i));
            }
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

        private void Update()
        {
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
