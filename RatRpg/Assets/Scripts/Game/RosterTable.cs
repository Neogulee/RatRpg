using System;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Stream B3 (F3b): the expedition table over the party tab — the six seats as they are (who sits there, which stand empty,
    /// which level opens the rest), and one card to build or raise it with ore. An empty open seat is a button: pick who goes.
    /// </summary>
    public sealed class RosterTable
    {
        private readonly UiRoot _ui;
        private readonly RectTransform _root, _seats, _card;
        private readonly Text _level, _info;
        private readonly Button _up;
        private readonly Action<int> _pick;
        private string _builtFor = "";
        private const float CardH = 104;

        public RosterTable(UiRoot ui, RectTransform area, Action onClose, Action<int> onPick)
        {
            _ui = ui;
            _pick = onPick;
            var bg = UiKit.Image("RosterTable", area, UiKit.Panel, true);
            _root = bg.rectTransform;
            UiKit.Place(_root, 0, 0, 1, 1);
            var title = UiKit.Text("Title", _root, Loc.Get("roster_table_title"), 14, TextAnchor.MiddleLeft, UiKit.Accent);
            UiKit.Place(title.rectTransform, 0, 1, 1, 1, 10, -34, 112, 4);
            var close = UiKit.Button("Close", _root, Loc.Get("roster_close"), onClose, 12);
            UiKit.PlaceAt(close.GetComponent<RectTransform>(), 1, 1, -6, -5, 96, 26, 1, 1);
            _seats = UiKit.Rect("Seats", _root);
            UiKit.Place(_seats, 0, 0, 1, 1, 6, CardH + 12, 6, 38);
            _card = UiKit.Image("TableCard", _root, UiKit.PanelLight).rectTransform;
            UiKit.Place(_card, 0, 0, 1, 0, 6, 6, 6, -(6 + CardH));
            _level = UiKit.Text("Level", _card, "", 14, TextAnchor.MiddleLeft);
            UiKit.Place(_level.rectTransform, 0, 1, 1, 1, 10, -28, 10, 6);
            _info = UiKit.Text("Info", _card, "", 12, TextAnchor.UpperLeft, UiKit.TextDim);
            UiKit.Place(_info.rectTransform, 0, 0, 1, 1, 10, 6, ButtonW + 20, 32);
            _up = UiKit.Button("TableUp", _card, "", () => _ui.Runner.Act(() => _ui.Game.UpgradeTable()), 13);
            UiKit.PlaceAt(_up.GetComponent<RectTransform>(), 1, 0, -10, 10, ButtonW, 40, 1, 0);
        }

        private const float ButtonW = 130;

        public void Close() { UnityEngine.Object.Destroy(_root.gameObject); }

        public void Refresh()
        {
            var g = _ui.Game;
            string sig = Loc.Lang + "|" + _seats.rect.width + "x" + _seats.rect.height + "|" + g.PartySlots + g.TableUnlocked;
            for (int i = 0; i < g.PartySlots; i++) { var m = g.SlotMember(i); sig += "|" + (m == null ? 0 : m.Id) + g.SlotHired(i); }
            if (sig != _builtFor) { _builtFor = sig; BuildSeats(g); }

            UiKit.SetText(_level, Loc.Get("table_name") + "  " + UiKit.Rich(Loc.F("roster_table_level", g.TableLevel, g.TableMaxLevel), UiKit.Accent));
            bool max = g.TableLevel >= g.TableMaxLevel;
            string info = Loc.Get("table_desc") + "\n";
            if (!g.TableUnlocked) info += UiKit.Rich(Loc.Get("roster_table_locked"), UiKit.Accent);
            else if (max) info += UiKit.Rich(Loc.Get("table_max"), UiKit.Good);
            else info += UiKit.Rich(Loc.F("roster_table_next", g.PartySlots + 1), UiKit.TextColor);
            if (g.TableUnlocked && !max)
            {
                double cost = g.TableUpgradeCost, have = g.S.Ore;
                info += "\n" + Loc.F("roster_table_cost", NumberFormat.Short(cost), NumberFormat.Short(have));
                if (have < cost) info += "  " + UiKit.Rich(Loc.F("roster_table_short", NumberFormat.Short(cost - have)), UiKit.BadText);
            }
            else info += "\n" + Loc.Get("roster_table_keep");
            UiKit.SetText(_info, info);
            _up.gameObject.SetActive(!max);
            bool can = g.CanUpgradeTable();
            UiKit.SetButton(_up, Loc.Get(g.TableLevel == 0 ? "roster_table_build" : "roster_table_up"), can);
            _up.GetComponent<Image>().color = can ? UiKit.Hex("5f8a43") : UiKit.BtnOffColor;
        }

        /// <summary>Six seats in a row behind the table top.</summary>
        private void BuildSeats(Game g)
        {
            UiKit.Clear(_seats);
            int n = Game.MaxPartySlots;
            var size = _seats.rect.size;
            float gap = 6, w = Mathf.Min(150, (size.x - gap * (n - 1)) / n), x0 = (size.x - w * n - gap * (n - 1)) / 2;
            const float under = 10 + 26; // the plank and the name line
            float k = RosterKit.FitScale(_seats, w - 4, size.y - 8 - under), faceH = RosterKit.FaceH * k, block = 8 + faceH + under; // as big as the seats allow, whole screen pixels
            float top = Mathf.Max(0, (size.y - block) / 2);
            for (int i = 0; i < n; i++)
            {
                int slot = i;
                bool open = i < g.PartySlots, empty = open && g.SlotEmpty(i);
                var m = open ? g.SlotMember(i) : null;
                bool here = open && g.SlotHired(i);
                var b = UiKit.Button("TableSeat", _seats, "", () => _pick(slot), 11, open ? UiKit.PanelLight : UiKit.WithAlpha(UiKit.Bg, 0.55f));
                b.interactable = open && (empty || here);
                var rt = b.GetComponent<RectTransform>();
                UiKit.PlaceAt(rt, 0, 1, x0 + i * (w + gap), -top, w, 8 + faceH, 0, 1);
                if (m != null)
                {
                    var face = UiKit.Icon("Face", rt, "hero_" + HeroDef.Get(m.Class).Key, k, false);
                    face.sprite = PartyTab.MemberFace(m) ?? face.sprite;
                    if (!here) face.color = new Color(0.2f, 0.2f, 0.25f, 1); // not hired yet this run
                    UiKit.PlaceAt(face.rectTransform, 0.5f, 0, 0, 0, RosterKit.FaceW * k, faceH, 0.5f, 0);
                }
                var mark = UiKit.Label(b);
                UiKit.SetText(mark, m != null ? "" : empty ? UiKit.Rich("+", UiKit.Accent) : Loc.F("roster_table_shut", i - HeroDef.Count + 1));
                UiKit.SetFontSize(mark, empty ? 24 : 12);
                if (!open) mark.color = UiKit.TextDim;
                var name = UiKit.Text("SeatName", _seats, m != null ? (here ? Loc.F("level", g.SlotLevel(i)) : Loc.Get("roster_table_unhired")) : empty ? Loc.Get("roster_table_free") : Loc.F("seat_locked", i + 1), 12, TextAnchor.MiddleCenter, m != null || empty ? UiKit.TextColor : UiKit.TextDim);
                UiKit.PlaceAt(name.rectTransform, 0, 1, x0 + i * (w + gap), -(top + 8 + faceH + 12), w, 22, 0, 1);
            }
            // the table top the seats stand behind: a plank with a lighter front edge
            float tw = w * n + gap * (n - 1) + 8;
            var plank = UiKit.Image("Plank", _seats, UiKit.Hex("8a5a34"));
            UiKit.PlaceAt(plank.rectTransform, 0, 1, x0 - 4, -(top + 8 + faceH), tw, 10, 0, 1);
            var edge = UiKit.Image("PlankEdge", _seats, UiKit.Hex("c08a52"));
            UiKit.PlaceAt(edge.rectTransform, 0, 1, x0 - 4, -(top + 8 + faceH), tw, 3, 0, 1);
        }
    }
}
