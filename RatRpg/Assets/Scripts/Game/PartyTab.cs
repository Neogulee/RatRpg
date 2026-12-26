using System;
using System.Linq;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // Stream B3 (roster screens) owns this file: the party tab of the menu window.
    public sealed class PartyTab : ITab
    {
        private sealed class Row
        {
            public int Slot;                 // F3b: party slot (0..3 = the class's home slot, 4.. = free seats of the table)
            public HeroClass H;              // class of whoever stands there (a free seat's changes)
            public Image Seat;               // free seat: the card in this one's place while it is empty or still locked
            public Text SeatText;
            public Button SeatBtn;
            public Text Name, Stats;
            public Button B1, Max, Auto;           // level up, as many as the gold buys, auto-training
            public int Training = -1;             // bottom row as last laid out: 1 = folded into "training by itself"
            public RectTransform Card;
            public float HatScale = 1;
            public bool Tall;
            public Image Portrait;
            public Image Plate;              // concept slice 12-25 [cross:B3]: a pale backdrop in the job's accent colour so dark hair and dresses read on the dark card
            public Image Hat;
            public int HatShown = -2;
            public long MemberShown = -1;   // whose colours the portrait wears (MemberLook)
            public Sprite Face, Happy, Hurt;   // expression portraits
            public float HappyUntil = -1f;
            public int Mood;                   // 0 normal, 1 happy, 2 hurt
            // F1: who is in the slot
            public Text Stars, Trait, Tag, RowTag;
            public Image TraitBox, TagBox, RowBox;
            public Button Swap, RowBtn;           // F3: front/back toggle under the portrait (tall cards)
            public float FlashUntil = -1f;
            public float BadgeX, BadgeY, StatsTop, CardW, CardH, TextX;
            public float RowX;                    // left end of the bottom row's level buttons
            public string BadgeSig;
        }

        private UiRoot _ui;
        private readonly Row[] _rows = new Row[Game.MaxPartySlots];

        private RectTransform _area;
        private Vector2 _laidFor = new Vector2(-1, -1);
        private float _laidScale = -1;
        private Text _head, _tags;          // F1: burrow count and the party's tag counts over the cards
        private RosterPicker _picker;        // F1: the swap list, over the cards while open
        private RosterBoard _board;          // F2: the camp notice board, over the cards while open
        private RosterCamp _camp;            // F3: camp jobs, over the cards while open
        private RosterTable _table;          // F3b: the expedition table, over the cards while open
        private Button _boardBtn, _campBtn, _tableBtn;
        private int _shown = HeroDef.Count;  // cards on the tab: the four classes, all six seats once the table stands
        private bool Slim { get { return _shown > HeroDef.Count; } }
        private const float HeadH = 24, BoardW = 80;
        private bool _compact;

        /// <summary>
        // pale tints of each job's accent colour (keeper yellow, slinger red, herbalist green, embermage orange)
        private static readonly string[] PlateColors = { "f4e6b4", "f2cccc", "d2e8c6", "f4d6b6" };

        /// R4b: one card per hero in a 2x2 grid (a single column when the menu is narrow): portrait, name and level,
        /// stats, the "auto" toggle in the card's corner and one level-up button — hold it to keep levelling, right-click
        /// for as many as the gold allows (was x1 / x10 / max / auto, four buttons per row).
        /// </summary>
        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _area = area;
            _head = UiKit.Text("RosterHead", area, "", 12, TextAnchor.MiddleLeft, UiKit.TextDim);
            _tags = UiKit.Text("PartyTags", area, "", 12, TextAnchor.MiddleRight);
            _tags.raycastTarget = true;
            UiKit.Tooltip(_tags, () => UiKit.Rich(Loc.Get("roster_tags"), UiKit.Accent) + "\n" + Loc.Get("member_tag_hint"));
            _head.raycastTarget = true;
            UiKit.Tooltip(_head, () => _ui.Game.PupsGrowing > 0 ? Loc.F("roster_pups_tip", NumberFormat.Pct(_ui.Game.NextPupGrowth)) : "");
            _boardBtn = UiKit.Button("Board", area, Loc.Get("roster_board"), OpenBoard, 11);
            UiKit.Tooltip(_boardBtn, () => Loc.Get(_ui.Game.BoardUnlocked ? "roster_board_tip" : "roster_board_locked_tip"));
            _campBtn = UiKit.Button("Camp", area, Loc.Get("roster_camp"), OpenCamp, 11);
            UiKit.Tooltip(_campBtn, () => Loc.F("roster_camp_tip", Balance.CampJobMax));
            _tableBtn = UiKit.Button("Table", area, Loc.Get("roster_table"), OpenTable, 11);
            UiKit.Tooltip(_tableBtn, () => UiKit.Rich(Loc.Get("table_name"), UiKit.Accent) + "\n" + Loc.Get("table_desc"));
            RosterKit.Raised(_boardBtn); RosterKit.Raised(_campBtn); RosterKit.Raised(_tableBtn);
            for (int si = 0; si < _rows.Length; si++)
            {
                int slot = si;
                var h = _ui.Game.SlotClass(slot);
                var r = new Row { H = h, Slot = slot };
                var card = UiKit.Image("Hero", area, UiKit.PanelLight).rectTransform;
                r.Card = card;
                r.Plate = UiKit.Image("Plate", card, UiKit.Hex(PlateColors[(int)h]));
                r.Portrait = UiKit.Icon("Portrait", card, "hero_" + HeroDef.Get(h).Key, 1, false);
                r.Face = r.Portrait.sprite;
                r.Happy = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key + "_happy") ?? r.Face;
                r.Hurt = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key + "_hurt") ?? r.Face;
                r.Portrait.raycastTarget = true;
                var pb = r.Portrait.gameObject.AddComponent<Button>();
                pb.targetGraphic = r.Portrait;
                pb.onClick.AddListener(() => CycleHat(slot));
                UiKit.Tooltip(pb, () => Loc.Get("hat_click_hint"));
                r.Hat = HatOverlay(r.Portrait, 1);
                r.Name = UiKit.Text("Name", card, "", 14, TextAnchor.UpperLeft);
                r.Name.raycastTarget = true;
                UiKit.Tooltip(r.Name, () => MemberTip(slot));
                r.Stats = UiKit.Text("Stats", card, "", 12, TextAnchor.UpperLeft, UiKit.TextDim);
                r.B1 = UiKit.Button("B1", card, "", () => _ui.Runner.Act(() => _ui.Game.LevelUpSlot(slot)), 12);
                var hold = r.B1.gameObject.AddComponent<HoldRepeat>();
                hold.Repeat = () => _ui.Runner.Act(() => _ui.Game.LevelUpSlot(slot));
                hold.Right = () => _ui.Runner.Act(() => _ui.Game.LevelUpManySlot(slot, 10000));
                UiKit.Tooltip(r.B1, () => LevelTip(slot));
                r.Max = UiKit.Button("Max", card, "", () => _ui.Runner.Act(() => _ui.Game.LevelUpManySlot(slot, 10000)), 11);
                UiKit.Tooltip(r.Max, () => Loc.F("roster_max_tip", Tips.AffordableSlot(_ui.Game, slot, 10000)));
                r.Auto = UiKit.Button("Auto", card, Loc.Get("auto"), () => _ui.Game.SetSlotAuto(slot, !_ui.Game.SlotAutoOn(slot)), 10);
                UiKit.Tooltip(r.Auto, () => AutoTip(slot));
                RosterKit.Raised(r.B1); RosterKit.Raised(r.Max); RosterKit.Raised(r.Auto);
                // F1: stars, quirk, tag and row of the member in this slot; "swap" opens the burrow list for the class
                r.Stars = UiKit.Text("Stars", card, "", 13, TextAnchor.MiddleLeft);
                r.Stars.raycastTarget = true;
                UiKit.Tooltip(r.Stars, () => { var m = _ui.Game.SlotMember(slot); return m == null ? "" : RosterKit.StarsTip(m.Stars); });
                r.Trait = RosterKit.Chip("Trait", card, out r.TraitBox, () => TraitTip(slot));
                r.Tag = RosterKit.Chip("Tag", card, out r.TagBox, () => { var m = _ui.Game.SlotMember(slot); return m != null && m.Tag.HasValue ? RosterKit.TagTip(m.Tag.Value) : ""; });
                r.RowTag = RosterKit.Chip("Row", card, out r.RowBox, null);
                r.Swap = UiKit.Button("Swap", card, Loc.Get("roster_swap"), () => OpenPicker(slot), 11);
                r.RowBtn = UiKit.Button("RowToggle", card, "", () => _ui.Runner.Act(() => _ui.Game.SetBackRowSlot(slot, !_ui.Game.InBackRowSlot(slot))), 11);
                UiKit.Tooltip(r.RowBtn, () => Loc.Get("roster_row_tip"));
                UiKit.Tooltip(r.Swap, () => Loc.Get(Game.IsHomeSlot(slot) ? "roster_swap_hint" : "roster_swap_free_hint"));
                RosterKit.Raised(r.Swap); RosterKit.Raised(r.RowBtn);
                if (!Game.IsHomeSlot(slot)) BuildSeat(r);
                _rows[slot] = r;
            }
            _shown = ShownNow();
            Layout();
        }

        /// <summary>Is gold being spent on this hero by itself right now? (its card then needs no level-up buttons)</summary>
        private static bool Trains(Game g, int slot)
        {
            return g.AutoLevelUnlocked && g.S.AutoLevel && g.SlotHired(slot) && g.SlotAutoOn(slot);
        }

        private string AutoTip(int slot)
        {
            var g = _ui.Game;
            if (!g.AutoLevelUnlocked) return Loc.Get("auto_locked_hint");
            return Trains(g, slot) ? Loc.Get("roster_training_tip") + "\n" + Tips.SlotLevel(g, slot, 1) : Loc.Get("auto_hint");
        }

        /// <summary>The card's bottom row: level up · as many as the gold buys · auto — or one "training by itself" button (UI-28).</summary>
        private void LayoutLevelRow(Row r, bool training, bool hired)
        {
            int state = training ? 1 : hired ? 2 : 3;
            if (state == r.Training) return;
            r.Training = state;
            r.B1.gameObject.SetActive(!training);
            r.Max.gameObject.SetActive(!training && hired && !Slim); // three to a row: no room (hold or right-click the level button)
            UiKit.SetFontSize(UiKit.Label(r.Auto), training ? 12 : 10);
            if (training) UiKit.Place(r.Auto.GetComponent<RectTransform>(), 0, 0, 1, 0, r.RowX, 8, 8, -40);
            else UiKit.PlaceAt(r.Auto.GetComponent<RectTransform>(), 1, 0, -8, 8, AutoW, 32, 1, 0);
            if (Slim) { if (!training) UiKit.Place(r.B1.GetComponent<RectTransform>(), 0, 0, 1, 0, r.RowX, 8, 8 + AutoW + 4, -40); return; }
            UiKit.PlaceAt(r.Max.GetComponent<RectTransform>(), 1, 0, -(8 + AutoW + 4), 8, MaxW, 32, 1, 0);
            UiKit.Place(r.B1.GetComponent<RectTransform>(), 0, 0, 1, 0, r.RowX, 8, 8 + AutoW + 4 + (hired ? MaxW + 4 : 0), -40); // two lines at 12px
        }

        private const float AutoW = 48, MaxW = 48;

        /// <summary>An empty or locked free seat: what it is and one button (send a rat / go to the table), in the card's place.</summary>
        private void BuildSeat(Row r)
        {
            var bg = UiKit.Image("Seat", _area, UiKit.PanelLight, true);
            r.Seat = bg;
            r.SeatText = UiKit.Text("SeatText", bg.transform, "", 12, TextAnchor.MiddleCenter);
            UiKit.Place(r.SeatText.rectTransform, 0, 0, 1, 1, 8, 44, 8, 4);
            int slot = r.Slot;
            r.SeatBtn = UiKit.Button("SeatButton", bg.transform, "", () => { if (slot < _ui.Game.PartySlots) OpenPicker(slot); else OpenTable(); }, 12);
            UiKit.Place(r.SeatBtn.GetComponent<RectTransform>(), 0, 0, 1, 0, 8, 8, 8, -40);
            RosterKit.Raised(r.SeatBtn);
        }

        /// <summary>Four cards until the table is built, then every seat (the last one says what opens it).</summary>
        private int ShownNow() { return _ui.Game.PartySlots > HeroDef.Count ? Game.MaxPartySlots : HeroDef.Count; }

        private bool SeatVacant(Row r) { return r.Seat != null && (r.Slot >= _ui.Game.PartySlots || _ui.Game.SlotEmpty(r.Slot)); }

        /// <summary>Show the rat's card or, for a seat nobody sits in, its own.</summary>
        private void ShowCard(Row r, bool on)
        {
            on &= r.Slot < _shown;
            bool vacant = SeatVacant(r);
            r.Card.gameObject.SetActive(on && !vacant);
            if (r.Seat != null) r.Seat.gameObject.SetActive(on && vacant);
        }

        private void RefreshSeat(Game g, Row r)
        {
            bool open = r.Slot < g.PartySlots;
            string text, label;
            bool can;
            if (!open)
            {
                text = UiKit.Rich(Loc.F("seat_locked", r.Slot + 1), UiKit.TextDim) + "\n" + Loc.F("seat_opens_at", r.Slot - HeroDef.Count + 1);
                label = Loc.Get("seat_to_table");
                can = true;
            }
            else
            {
                int rest;
                var best = RosterPicker.BestResting(g, r.Slot, out rest);
                text = UiKit.Rich(Loc.F("seat_empty", r.Slot + 1), UiKit.Accent) + "\n" + (rest > 0 ? Loc.F("seat_rest", rest, g.ArrivalLevel(best, r.Slot)) : Loc.Get("seat_nobody"));
                label = Loc.Get("seat_send");
                can = rest > 0;
            }
            UiKit.SetText(r.SeatText, text);
            UiKit.SetButton(r.SeatBtn, label, can);
            r.SeatBtn.GetComponent<Image>().color = !can ? UiKit.BtnOffColor : open ? UiKit.Hex("5f8a43") : g.CanUpgradeTable() ? UiKit.Hex("a07a2e") : UiKit.BtnColor;
            r.Seat.color = CardColor(r);
        }

        private Color CardColor(Row r)
        {
            float fl = r.FlashUntil - Time.unscaledTime;
            return fl > 0 ? Color.Lerp(UiKit.PanelLight, UiKit.Hex("5c4a36"), Mathf.Clamp01(fl / FlashTime)) : UiKit.PanelLight;
        }

        private string LevelTip(int slot)
        {
            var g = _ui.Game;
            string t = Tips.SlotLevel(g, slot, 1);
            int more = Tips.AffordableSlot(g, slot, 10000);
            int L = g.S.HeroLevels[slot];
            if (L > 0) t += "\n" + UiKit.Rich(Loc.F("levelup_more_hint", Loc.F("level", L + System.Math.Max(1, more))), UiKit.TextDim);
            return t;
        }

        /// <summary>Cards fill the tab: 2x2 when wide enough, else one column; the portrait doubles when the card is tall.</summary>
        private void Layout()
        {
            var size = _area.rect.size;
            _laidFor = size;
            _laidScale = RosterKit.CanvasScale(_area);
            int cols = Slim ? (size.x >= 520 ? 3 : 2) : size.x >= 520 ? 2 : 1, rows = (_shown + cols - 1) / cols;
            float gap = 6, cw = (size.x - gap * (cols - 1)) / cols;
            // a short menu (old 300px window): no header, stars ride on the name line, chips live in the name's tooltip
            // (large text on a normal screen is a middle size: it keeps the header, or the board and the jobs could not be opened at all)
            _compact = (size.y - HeadH - gap * (rows - 1)) / rows < 120;
            float head = _compact ? 0 : HeadH;
            float ch = Mathf.Max(96, (size.y - head - gap * (rows - 1)) / rows);
            UiKit.Place(_head.rectTransform, 0, 1, 0.55f, 1, 4, -HeadH, 0, 0);
            UiKit.Place(_tags.rectTransform, 0.45f, 1, 1, 1, 0, -HeadH, 3 * (BoardW + 4) + 4, 0);
            UiKit.PlaceAt(_boardBtn.GetComponent<RectTransform>(), 1, 1, 0, -1, BoardW, HeadH - 3, 1, 1);
            UiKit.PlaceAt(_campBtn.GetComponent<RectTransform>(), 1, 1, -(BoardW + 4), -1, BoardW, HeadH - 3, 1, 1);
            UiKit.PlaceAt(_tableBtn.GetComponent<RectTransform>(), 1, 1, -2 * (BoardW + 4), -1, BoardW, HeadH - 3, 1, 1);
            if (!Covered) ShowCards(true);
            int order = 0;
            foreach (var r in _rows)
            {
                int c = order % cols, row = order / cols;
                order++;
                UiKit.PlaceAt(r.Card, 0, 1, c * (cw + gap), -head - row * (ch + gap), cw, ch, 0, 1);
                if (r.Seat != null) UiKit.PlaceAt(r.Seat.rectTransform, 0, 1, c * (cw + gap), -head - row * (ch + gap), cw, ch, 0, 1);
                bool tall = ch >= 170;
                float k = RosterKit.ArtScale(_area, tall ? 2 : ch >= 130 ? 1.5f : 1); // about 2x in a tall card, always whole screen pixels (UI-22)
                UiKit.PlaceAt(r.Plate.rectTransform, 0, 1, 6, -6, 42 * k + 4, 49 * k + 4, 0, 1);
                UiKit.PlaceAt(r.Portrait.rectTransform, 0, 1, 8, -8, 42 * k, 49 * k, 0, 1);
                ShowHat(r.Hat, r.HatShown, k);
                r.HatScale = k;
                r.Tall = tall;
                r.CardW = cw; r.CardH = ch; // as laid out (the chips are placed from these, not from a rect read back)
                UiKit.SetFontSize(r.Stats, r.Tall ? 12 : 11);
                float side = r.Tall ? 42 * k : Mathf.Max(42 * k, 58); // the column under the portrait: "swap n" fits in it
                float left = 16 + side;
                float nameH = r.Tall ? 40 : 20;
                // swap sits under the portrait (the name keeps the card's width), only while someone of the class rests (RefreshBadges)
                UiKit.PlaceAt(r.Swap.GetComponent<RectTransform>(), 0, 0, 8, 8, side, r.Tall ? 32 : 24, 0, 0);
                // front/back toggle over the swap button where the portrait leaves room (tall cards); else a chip says it
                r.RowBtn.gameObject.SetActive(r.Tall && ch - (8 + 49 * k) >= 8 + 32 + 4 + 22);
                UiKit.Place(r.Name.rectTransform, 0, 1, 1, 1, left, -(nameH + 6), 8, 6);
                // tall card: stars on the level line, the quirk / tag / row chips on a line just over the buttons
                bool ownLine = !r.Tall && !_compact;
                r.BadgeX = left; r.BadgeY = r.Tall ? -26 : -(nameH + 10); r.BadgeSig = null; // placed on the next refresh
                UiKit.Place(r.Stats.rectTransform, 0, 0, 1, 1, left, 44, 8, nameH + (ownLine ? 30 : 4)); // the chip row lifts the bottom (RefreshBadges); pixel font [cross:B1]
                r.StatsTop = nameH + (ownLine ? 30 : 4);
                // bottom row: the level-up button and, beside it, the auto toggle (the name gets the card's full width)
                r.RowX = left;
                r.Training = -1; // placed on the next refresh (LayoutLevelRow)
                if (Slim) LayoutSlim(r, cw, ch);
                else UiKit.SetFontSize(r.Name, 14);
            }
        }

        /// <summary>
        /// Six cards, three to a row (F3b): the portrait at 1x with the row and swap buttons under it, name and level on two
        /// lines beside it, the numbers below. What does not fit is in the name's tooltip.
        /// </summary>
        private void LayoutSlim(Row r, float cw, float ch)
        {
            float k = RosterKit.ArtScale(_area, 1); // whole screen pixels per art pixel
            float pw = 42 * k, left = r.TextX = 16 + pw;
            UiKit.PlaceAt(r.Plate.rectTransform, 0, 1, 6, -6, pw + 4, 49 * k + 4, 0, 1);
            UiKit.PlaceAt(r.Portrait.rectTransform, 0, 1, 8, -8, pw, 49 * k, 0, 1);
            ShowHat(r.Hat, r.HatShown, k);
            r.HatScale = k;
            r.BadgeX = r.RowX = left;
            UiKit.SetFontSize(r.Name, SlimNameSize);
            UiKit.SetFontSize(r.Stats, 11);
            r.StatsTop = 42;
            UiKit.Place(r.Name.rectTransform, 0, 1, 1, 1, left, -42, 4, 6);
            UiKit.Place(r.Stats.rectTransform, 0, 0, 1, 1, left, 44, 4, r.StatsTop);
            UiKit.PlaceAt(r.Swap.GetComponent<RectTransform>(), 0, 0, 8, 8, pw, 32, 0, 0);
            r.RowBtn.gameObject.SetActive(ch >= 8 + 49 * k + 4 + 22 + 4 + 40);
            UiKit.PlaceAt(r.RowBtn.GetComponent<RectTransform>(), 0, 0, 8, 44, pw, 22, 0, 0);
        }

        private const int SlimNameSize = 12;

        /// <summary>Room for words beside the slim portrait, a little under the real width (the widths are estimates).</summary>
        private static float SlimTextW(Row r) { return (r.CardW - r.TextX - 4) * 0.86f; }

        /// <summary>Height a line of numbers takes on a slim card, wrapped (estimated like the chips).</summary>
        private static float SlimLineH(Row r, string line)
        {
            return (float)Math.Ceiling((RosterKit.ChipWidth(line, 11) - 12) / SlimTextW(r)) * 11 * 1.4f;
        }

        /// <summary>The first lines of <paramref name="lines"/> that fit a slim card (long ones wrap and count more).</summary>
        private static string FitLines(Row r, System.Collections.Generic.List<string> lines)
        {
            float room = r.CardH - r.StatsTop - 44, y = 0;
            string t = "";
            foreach (var l in lines)
            {
                foreach (var part in l.Split('\n')) y += SlimLineH(r, part);
                if (t.Length > 0 && y > room) break;
                t += (t.Length > 0 ? "\n" : "") + l;
            }
            return t;
        }

        private static string PartyBuff(Game g, HeroClass h)
        {
            switch (h)
            {
                case HeroClass.Slinger: return Loc.F("buff_slinger", g.SlingerMark.ToString("0.00"));
                case HeroClass.EmberMage: return Loc.F("buff_mage", g.EmberAura.ToString("0.00"));
                case HeroClass.Herbalist: return Loc.F("buff_herb", g.HerbAura.ToString("0.00"), g.HerbHaste.ToString("0.00"));
            }
            return null;
        }

        private void CycleHat(int slot)
        {
            var s = _ui.Game.S;
            s.HeroHats[slot] = Hats.Next(s, s.HeroHats[slot]);
            Sfx.Play("coin", 0.5f);
        }

        /// <summary>A hat image positioned on a hero sprite's head (scale = sprite pixel size).</summary>
        public static Image HatOverlay(Image heroSprite, float scale)
        {
            var hat = UiKit.Image("Hat", heroSprite.transform, Color.white);
            hat.enabled = false;
            return hat;
        }

        /// <summary>A hero frame ("", "_atk", "_happy", "_hurt"); with a cosmetic hat on, the bare-head version (job headwear off). [cross:C]</summary>
        public static Sprite HeroFrame(HeroClass h, string frame, int hatIndex, Member m = null)
        {
            string name = "hero_" + HeroDef.Get(h).Key + frame;
            return (hatIndex >= 0 ? SpriteFactory.Get(name + "_bare", m) : null) ?? SpriteFactory.Get(name, m); // m: that rat's own fur, hair and eyes (MemberLook)
        }

        /// <summary>The face of one burrow rat (lists, the notice board): its class sprite in its own colours.</summary>
        public static Sprite MemberFace(Member m, string frame = "")
        {
            return SpriteFactory.Get("hero_" + HeroDef.Get(m.Class).Key + frame, m);
        }

        public static void ShowHat(Image hat, int hatIndex, float scale)
        {
            if (hatIndex < 0) { hat.enabled = false; return; }
            var sp = SpriteFactory.Get("prop_hat_" + Hats.Keys[hatIndex]);
            hat.sprite = sp;
            hat.enabled = sp != null;
            if (sp == null) return;
            var rt = hat.rectTransform;
            int hw = (int)sp.rect.width, hh = (int)sp.rect.height;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(hw * scale, hh * scale);
            // hat's bottom row sits on sprite row SpriteHeadRow (from the top) of the hero sprite
            rt.anchoredPosition = new Vector2((Hats.SpriteHeadCol - hw / 2) * scale, (Hats.SpriteHeight - Hats.SpriteHeadRow - 1) * scale);
        }

        private static readonly string[] PupLines = { "roster_pups", "roster_pups_short" };
        private readonly int[] _resting = new int[HeroDef.Count]; // resting rats per class, counted once per refresh (UI-29)

        private int CountBench(Game g)
        {
            Array.Clear(_resting, 0, _resting.Length);
            int n = 0;
            var all = g.Members;
            for (int i = 0; i < all.Count; i++)
            {
                if (g.InParty(all[i])) continue;
                _resting[(int)all[i].Class]++;
                n++;
            }
            return n;
        }

        public void Refresh()
        {
            var g = _ui.Game;
            int shown = ShownNow();
            if (shown != _shown || _area.rect.width != _laidFor.x || _area.rect.height != _laidFor.y || RosterKit.CanvasScale(_area) != _laidScale) { _shown = shown; Layout(); }
            int bench = CountBench(g);
            string head = Loc.F("roster_head", g.Members.Count, Balance.MemberCap, bench);
            if (g.PupsGrowing > 0)
            {
                // the long form, else the short one where the header is narrow (large text), else only the tooltip has it
                float room = _area.rect.width - 3 * (BoardW + 4) - 8; // up to the three buttons (the label itself is only as wide as its last text)
                foreach (string key in PupLines)
                {
                    string full = head + "  ·  " + UiKit.Rich(Loc.F(key, g.PupsGrowing, NumberFormat.Pct(g.NextPupGrowth)), UiKit.Good);
                    if (RosterKit.ChipWidth(full, _head.fontSize) - 12 > room) continue;
                    head = full;
                    break;
                }
            }
            UiKit.SetText(_head, head);
            UiKit.SetButton(_boardBtn, g.BoardUnlocked ? Loc.F("roster_board_n", g.Board.Count) : Loc.Get("roster_board"), g.BoardUnlocked);
            _boardBtn.GetComponent<Image>().color = !g.BoardUnlocked ? UiKit.BtnOffColor : RosterNotices.BoardNews ? UiKit.Hex("a07a2e") : UiKit.Hex("6b5a8a"); // new faces: warm until opened
            if (_board != null) _board.Refresh();
            if (_camp != null) _camp.Refresh();
            if (_table != null) _table.Refresh();
            UiKit.SetButton(_tableBtn, Loc.Get("roster_table") + (g.TableUnlocked ? " " + g.TableLevel + "/" + g.TableMaxLevel : ""), true);
            _tableBtn.GetComponent<Image>().color = !g.TableUnlocked ? UiKit.BtnOffColor : g.CanUpgradeTable() ? UiKit.Hex("a07a2e") : UiKit.Hex("6b5a8a"); // enough ore: warm, like the board's news
            int workers = g.JobCount(CampJob.Ore) + g.JobCount(CampJob.Cook) + g.JobCount(CampJob.Scout);
            UiKit.SetButton(_campBtn, workers > 0 ? Loc.F("roster_camp_n", workers) : Loc.Get("roster_camp"), true);
            _campBtn.GetComponent<Image>().color = workers > 0 ? UiKit.Hex("5f7a43") : UiKit.Hex("6b5a8a");
            // just the counts (the tooltip says what they are), nothing when none; colored ◆ + number when the header is tight
            string tags = RosterKit.PartyTags(g, false);
            // the count line takes what it needs, the tags the rest up to the three buttons
            float headRoom = _area.rect.width - 3 * (BoardW + 4) - 8, headW = Mathf.Min(headRoom, RosterKit.ChipWidth(head, _head.fontSize));
            UiKit.Place(_head.rectTransform, 0, 1, 0, 1, 4, -HeadH, -headW, 0);
            UiKit.Place(_tags.rectTransform, 0, 1, 1, 1, headW + 4, -HeadH, 3 * (BoardW + 4) + 4, 0);
            float tagW = headRoom - headW - 4;
            if (RosterKit.ChipWidth(tags, _tags.fontSize) > tagW) tags = RosterKit.PartyTagsShort(g);
            if (RosterKit.ChipWidth(tags, _tags.fontSize) > tagW) tags = "";
            UiKit.SetText(_tags, tags);
            if (_picker != null) _picker.Refresh();
            foreach (var r in _rows)
            {
                if (r.Slot >= _shown) continue;
                if (r.Seat != null) { if (!Covered) ShowCard(r, true); if (SeatVacant(r)) { RefreshSeat(g, r); continue; } }
                if (r.H != g.SlotClass(r.Slot)) { r.H = g.SlotClass(r.Slot); r.MemberShown = -1; }
                int L = g.S.HeroLevels[r.Slot];
                bool unlocked = g.IsHeroUnlocked(r.H);
                var mem = g.SlotMember(r.Slot);
                string name = mem != null ? MemberDef.NameOf(mem) : Loc.HeroName(r.H);
                if (Slim)
                {
                    // level on its own line; five stars where they fit, else "★4"
                    string lv = L > 0 ? Loc.F("level", L) : "";
                    if (lv != "") name += "\n" + UiKit.Rich(lv, UiKit.Accent);
                    if (mem != null && unlocked) name += (lv == "" ? "\n" : "  ") + (RosterKit.ChipWidth(lv + "  ★★★★★", SlimNameSize) - 12 <= r.CardW - r.TextX - 4 ? RosterKit.Stars(mem.Stars) : UiKit.Rich("★" + mem.Stars, UiKit.Accent));
                }
                else if (L > 0) name += (r.Tall ? "\n" : "  ") + UiKit.Rich(Loc.F("level", L), UiKit.Accent); // a tall card: level on its own line (long English names)
                if (Slim) { }
                else if (_compact && mem != null && unlocked) name += "  " + UiKit.Rich("★" + mem.Stars, UiKit.Accent);
                else if (r.Tall && L > 0 && mem != null && unlocked) name += "  " + RosterKit.Stars(mem.Stars); // on the level line: same baseline
                UiKit.SetText(r.Name, name);
                string stats;
                if (!unlocked) stats = Loc.F("locked_zone", HeroDef.Get(r.H).UnlockZone);
                else if (L == 0) stats = Loc.Get("herodesc_" + HeroDef.Get(r.H).Key);
                else
                {
                    int next = (L / Balance.MilestoneEvery + 1) * Balance.MilestoneEvery;
                    string nums = Loc.F("dps", NumberFormat.Short(g.SlotDmg(r.Slot))) + "  " + Loc.F("hp", NumberFormat.Short(g.SlotMaxHp(r.Slot))); // damage and HP share a line (the badge line took one)
                    string buff = PartyBuff(g, r.H);
                    // two of a class: only the higher one's buff counts, the other card says so in grey
                    if (buff != null) buff = g.SlotBuffActive(r.Slot) ? UiKit.Rich(buff, UiKit.Good) : UiKit.Rich(Loc.Get("seat_buff_twice"), UiKit.WithAlpha(UiKit.TextDim, 1));
                    var lines = new System.Collections.Generic.List<string> { nums };
                    if (Slim && RosterKit.ChipWidth(nums, 11) - 12 > (r.CardW - r.TextX - 4) * 0.97f) lines[0] = nums.Replace("  ", "\n"); // too wide: HP under damage, not cut in the middle
                    if (Slim) { if (buff != null) lines.Add(buff); lines.Add(Loc.F("next_milestone", next)); }
                    else { if (r.Tall || buff == null) lines.Add(Loc.F("next_milestone", next)); if (buff != null) lines.Add(buff); }
                    stats = Slim ? FitLines(r, lines) : string.Join("\n", lines.ToArray());
                }
                UiKit.SetText(r.Stats, stats);
                RefreshBadges(g, r, mem, unlocked, stats.Split('\n').Length);
                r.Portrait.color = unlocked ? Color.white : new Color(0.2f, 0.2f, 0.25f, 1);
                r.Plate.color = unlocked ? UiKit.Hex(PlateColors[(int)r.H]) : UiKit.Panel; // not hired yet: no bright plate behind the silhouette
                // a glance at the row says how each hero is doing: hurt below 30% or down, happy after a big moment
                var unit = g.SlotUnit(r.Slot);
                int mood = L <= 0 || unit == null ? 0 : (!unit.Alive || unit.HpFrac < 0.3) ? 2 : Time.unscaledTime < r.HappyUntil ? 1 : 0;
                if (mood != r.Mood) { r.Mood = mood; r.Portrait.sprite = mood == 2 ? r.Hurt : mood == 1 ? r.Happy : r.Face; }
                int hatNow = g.SlotHat(r.Slot);
                var who = mem;
                long whoId = who != null ? who.Id : 0;
                if (hatNow != r.HatShown || whoId != r.MemberShown)
                {
                    r.HatShown = hatNow; r.MemberShown = whoId; ShowHat(r.Hat, hatNow, r.HatScale);
                    r.Face = HeroFrame(r.H, "", hatNow, who); r.Happy = HeroFrame(r.H, "_happy", hatNow, who) ?? r.Face; r.Hurt = HeroFrame(r.H, "_hurt", hatNow, who) ?? r.Face; // [cross:C]
                    r.Portrait.sprite = r.Mood == 2 ? r.Hurt : r.Mood == 1 ? r.Happy : r.Face;
                }

                double cost = g.SlotCost(r.Slot, L);
                string label = L == 0 ? Loc.F("hire", NumberFormat.Short(cost)) : Loc.F("levelup", 1, NumberFormat.Short(cost));
                bool can = unlocked && g.S.Gold >= cost;
                UiKit.SetButton(r.B1, label, can);
                r.B1.GetComponent<Image>().color = can ? UiKit.Hex("5f8a43") : UiKit.BtnColor; // affordable: the one green thing on the card
                int many = L > 0 ? Tips.AffordableSlot(g, r.Slot, 10000) : 0;
                UiKit.SetButton(r.Max, Loc.Get("roster_max") + "\n" + (many > 0 ? "+" + many : "-"), can && many > 0);
                r.Max.GetComponent<Image>().color = can && many > 0 ? UiKit.Hex("5f8a43") : UiKit.BtnColor;
                bool autoOn = g.SlotAutoOn(r.Slot);
                bool training = Trains(g, r.Slot);
                LayoutLevelRow(r, training, L > 0);
                bool autoUnlocked = g.AutoLevelUnlocked;
                UiKit.SetButton(r.Auto, training ? Loc.Get("roster_training") : Loc.Get("auto") + "\n" + (autoUnlocked ? Loc.Get(autoOn ? "on" : "off") : "-"), autoUnlocked);
                r.Auto.GetComponent<Image>().color = training ? UiKit.Hex("4a5f42") : autoUnlocked && autoOn ? UiKit.Hex("6a8f4e") : UiKit.BtnColor; // folded: a calm green, nothing to do here
                // a member just arrived (or got a star): the card glows and fades back
                r.Card.GetComponent<Image>().color = CardColor(r);
            }
        }


        private const float FlashTime = 1.2f;

        /// <summary>Stars text, quirk/tag/row chips laid out left to right (relaid only when their text changes), swap count.</summary>
        private void RefreshBadges(Game g, Row r, Member m, bool unlocked, int statLines)
        {
            bool show = unlocked && m != null && !_compact;
            int same = 0; // resting rats who could take this slot: its class, or anyone for a free seat
            if (m != null) for (int c = 0; c < _resting.Length; c++) if (Game.IsHomeSlot(r.Slot) ? c == r.Slot : g.IsHeroUnlocked((HeroClass)c)) same += _resting[c];
            // the list also trades places with, and rests, whoever sits at the table: a free seat always has it
            bool other = m != null && g.CanUnassignSlot(r.Slot);
            for (int i = HeroDef.Count; i < g.PartySlots && !other; i++) other = g.CanSwapSlots(r.Slot, i) && !g.SlotEmpty(i);
            bool canSwap = (same > 0 || other) && unlocked; // nobody to swap with: no button (it read "↔ 0", UI-28); the row toggle takes its place
            if (r.Swap.gameObject.activeSelf != canSwap) r.Swap.gameObject.SetActive(canSwap);
            if (canSwap) UiKit.SetButton(r.Swap, same > 0 ? Loc.F("roster_swap_n", same) : Loc.Get("roster_swap"), true);
            var swapRt = r.Swap.GetComponent<RectTransform>();
            float under = swapRt.sizeDelta.x; // the column under the portrait
            if (Slim)
            {
                // largest text: the word is wider than the small portrait; the button takes what it needs from the level button's end
                under = r.TextX - 16;
                float w = canSwap ? Mathf.Max(under, RosterKit.ChipWidth(UiKit.Label(r.Swap).text, 11)) : under;
                swapRt.sizeDelta = new Vector2(w, swapRt.sizeDelta.y);
                if (Mathf.Abs(r.RowX - (16 + w)) > 0.1f) { r.RowX = 16 + w; r.Training = -1; }
            }
            r.Swap.GetComponent<Image>().color = UiKit.Hex("6b5a8a");
            UiKit.PlaceAt(r.RowBtn.GetComponent<RectTransform>(), 0, 0, 8, canSwap ? 44 : 8, under, canSwap ? 22 : 32, 0, 0);
            string trait = show && m.Trait != MemberTrait.None ? Loc.Get(MemberDef.TraitLocKey(m.Trait)) : null;
            string tag = show && m.Tag.HasValue ? RosterKit.TagWithInnate(m.Tag.Value) : null; // A13b: the keyword it is born with
            bool toggle = r.RowBtn.gameObject.activeSelf;
            if (toggle)
            {
                bool back = g.InBackRowSlot(r.Slot);
                UiKit.SetButton(r.RowBtn, Slim ? Loc.Get(back ? "seat_row_back" : "seat_row_front") : (back ? "◂ " : "") + Loc.Get(back ? "roster_row_back" : "roster_row_front") + (back ? "" : " ▸"), unlocked);
                r.RowBtn.GetComponent<Image>().color = back ? UiKit.Hex("3f5a74") : UiKit.Hex("6a5a44");
            }
            string row = show && !toggle && g.InBackRowSlot(r.Slot) ? Loc.Get("roster_row_back") : null;
            // in a tall card the badges follow the level text on the name's second line
            string lv = r.Tall && show ? Loc.F("level", g.LevelOf(m)) : "";
            // chips get their own line over the buttons when the stats still fit above it; else they follow the stars
            bool chipRow = r.Tall && (trait != null || tag != null || row != null)
                && r.CardH - r.StatsTop - 46 - ChipRowH >= statLines * r.Stats.fontSize * 1.7f;
            if (Slim)
            {
                // stars ride on the level line; quirk and tag chips only where a line is free over the buttons
                float used = 0;
                foreach (var l in r.Stats.text.Split('\n')) used += SlimLineH(r, l);
                chipRow = (trait != null || tag != null) && r.CardH - r.StatsTop - 46 - ChipRowH >= used;
                if (!chipRow) trait = tag = null;
                else if (tag != null) tag = RosterKit.TagName(m.Tag.Value); // no room for the keyword's name: the tooltip has it
                row = null;
            }
            string sig = _shown + "|" + _compact + "|" + chipRow + "|" + (int)r.CardW + "|" + (show ? m.Stars : 0) + "|" + trait + "|" + tag + "|" + row + "|" + lv.Length;
            if (sig == r.BadgeSig) return;
            r.BadgeSig = sig;
            // a tall card has the stars in the name text (level line); a middle one has them on the badge line
            r.Stars.gameObject.SetActive(show && !r.Tall && !Slim);
            UiKit.SetText(r.Stars, show ? RosterKit.Stars(m.Stars) : "");
            float sw = RosterKit.ChipWidth("★★★★★", r.Name.fontSize) - 8;
            float x = r.BadgeX + (lv.Length > 0 ? RosterKit.ChipWidth(lv, r.Name.fontSize) + sw : 0);
            if (!r.Tall) { UiKit.PlaceAt(r.Stars.rectTransform, 0, 1, x, r.BadgeY, sw, 20, 0, 1); x += sw + 2; }
            float maxX = r.CardW - 8; // a chip that would run past the card stays hidden (the name's tooltip has it all)
            float ay = 1, y = r.BadgeY;
            if (chipRow) { x = r.BadgeX; ay = 0; y = 46; }
            UiKit.Place(r.Stats.rectTransform, 0, 0, 1, 1, r.BadgeX, chipRow ? 46 + ChipRowH : 44, 8, r.StatsTop);
            if (Slim && !chipRow) { r.TraitBox.gameObject.SetActive(false); r.TagBox.gameObject.SetActive(false); r.RowBox.gameObject.SetActive(false); return; }
            x = PlaceChip(r.TraitBox, r.Trait, trait, x, y, ay, maxX);
            x = PlaceChip(r.TagBox, r.Tag, tag, x, y, ay, maxX);
            PlaceChip(r.RowBox, r.RowTag, row, x, y, ay, maxX);
        }

        private const float ChipRowH = 24;

        private static float PlaceChip(Image box, Text label, string text, float x, float y, float anchorY, float maxX)
        {
            float w = text == null ? 0 : RosterKit.ChipWidth(text, label.fontSize);
            if (x + w > maxX) text = null;
            box.gameObject.SetActive(text != null);
            if (text == null) return x;
            UiKit.SetText(label, text);
            UiKit.PlaceAt(box.rectTransform, 0, anchorY, x, y, w, 20, 0, anchorY);
            return x + w + 4;
        }

        /// <summary>Everything about the member in a slot: stars, quirk, tag (the compact card's only place for them).</summary>
        private string MemberTip(int slot)
        {
            var m = _ui.Game.SlotMember(slot);
            if (m == null) return "";
            string t = UiKit.Rich(MemberDef.NameOf(m), UiKit.Accent) + "  " + RosterKit.Stars(m.Stars) + "\n" + RosterKit.StarsTip(m.Stars);
            if (m.Trait != MemberTrait.None) t += "\n" + RosterKit.TraitTip(m);
            if (m.Tag.HasValue) t += "\n" + RosterKit.TagTip(m.Tag.Value);
            if (_ui.Game.SlotHired(slot) && !_ui.Game.SlotBuffActive(slot) && PartyBuff(_ui.Game, m.Class) != null) t += "\n" + UiKit.Rich(Loc.Get("seat_buff_twice_tip"), UiKit.TextDim);
            return t;
        }

        private string TraitTip(int slot)
        {
            var m = _ui.Game.SlotMember(slot);
            return m == null || m.Trait == MemberTrait.None ? "" : RosterKit.TraitTip(m);
        }

        private void OpenPicker(int slot)
        {
            ClosePicker();
            CloseBoard();
            CloseCamp();
            CloseTable();
            ShowCards(false); // the list takes the tab's place (cards would sit, unclickable, under it)
            _picker = new RosterPicker(_ui, _area, slot, ClosePicker);
            _picker.Refresh();
        }

        private void ClosePicker()
        {
            if (_picker == null) return;
            _picker.Close();
            _picker = null;
            ShowCards(true);
        }

        private void ShowCards(bool on)
        {
            foreach (var r in _rows) if (r != null) ShowCard(r, on);
            ShowHeader(on && !_compact);
        }

        private void ShowHeader(bool on)
        {
            _head.gameObject.SetActive(on);
            _tags.gameObject.SetActive(on);
            _boardBtn.gameObject.SetActive(on);
            _campBtn.gameObject.SetActive(on);
            _tableBtn.gameObject.SetActive(on);
        }

        /// <summary>One of the views that take the cards' place is open.</summary>
        private bool Covered { get { return _picker != null || _board != null || _camp != null || _table != null; } }

        private void OpenTable()
        {
            ClosePicker();
            CloseBoard();
            CloseCamp();
            CloseTable();
            ShowCards(false);
            _table = new RosterTable(_ui, _area, CloseTable, OpenPicker);
            _table.Refresh();
        }

        private void CloseTable()
        {
            if (_table == null) return;
            _table.Close();
            _table = null;
            ShowCards(true);
        }

        /// <summary>The expedition table is open (preview checks).</summary>
        public bool TableOpen { get { return _table != null; } }

        private void OpenCamp()
        {
            ClosePicker();
            CloseBoard();
            CloseCamp();
            CloseTable();
            ShowCards(false);
            _camp = new RosterCamp(_ui, _area, CloseCamp);
            _camp.Refresh();
        }

        private void CloseCamp()
        {
            if (_camp == null) return;
            _camp.Close();
            _camp = null;
            ShowCards(true);
        }

        /// <summary>The camp jobs view is open (preview checks).</summary>
        public bool CampOpen { get { return _camp != null; } }

        private void OpenBoard()
        {
            ClosePicker();
            CloseBoard();
            CloseCamp();
            CloseTable();
            RosterNotices.BoardNews = false;
            ShowCards(false);
            _board = new RosterBoard(_ui, _area, CloseBoard);
            _board.Refresh();
        }

        private void CloseBoard()
        {
            if (_board == null) return;
            _board.Close();
            _board = null;
            ShowCards(true);
        }

        /// <summary>The notice board is open (preview checks).</summary>
        public bool BoardOpen { get { return _board != null; } }

        /// <summary>The swap list's class while it is open (preview checks).</summary>
        public HeroClass? PickerClass { get { return _picker == null ? (HeroClass?)null : _ui.Game.SlotClass(_picker.Slot); } }
        /// <summary>The slot the swap list is open for, -1 = closed (preview checks).</summary>
        public int PickerSlot { get { return _picker == null ? -1 : _picker.Slot; } }

        public void OnGameEvent(GameEvent e)
        {
            const float happyFor = 1.5f;
            int at = e.Slot >= 0 ? e.Slot : e.A; // hero events carry the slot (F3b); a merge only says the class
            switch (e.Type)
            {
                case GameEventType.HeroMilestone:
                case GameEventType.HeroHired:
                    if (at >= 0 && at < _rows.Length && _rows[at] != null) _rows[at].HappyUntil = Time.unscaledTime + happyFor;
                    break;
                case GameEventType.BossKilled:
                    foreach (var r in _rows) if (r != null) r.HappyUntil = Time.unscaledTime + happyFor;
                    break;
                case GameEventType.MemberAssigned: // F1: the newcomer smiles in a glowing card; the list closes on the result
                    if (at >= 0 && at < _rows.Length && _rows[at] != null) { _rows[at].HappyUntil = Time.unscaledTime + happyFor; _rows[at].FlashUntil = Time.unscaledTime + FlashTime; }
                    ClosePicker();
                    break;
                case GameEventType.SlotUnlocked: // F3b: a new seat at the table — its empty card glows
                    if (at >= 0 && at < _rows.Length && _rows[at] != null) _rows[at].FlashUntil = Time.unscaledTime + 2 * FlashTime;
                    break;
                case GameEventType.MembersMerged: // F1: a star more — glow, a line saying so, the list stays open for more
                    long who;
                    if (long.TryParse(e.S, out who)) at = _ui.Game.SlotOf(_ui.Game.S.MemberById(who)); // the one that grew may sit at the table
                    if (at >= 0 && at < _rows.Length && _rows[at] != null) { _rows[at].HappyUntil = Time.unscaledTime + happyFor; _rows[at].FlashUntil = Time.unscaledTime + FlashTime; }
                    long mid; var merged = long.TryParse(e.S, out mid) ? _ui.Game.S.MemberById(mid) : null;
                    if (merged != null) _ui.Toast(Loc.F("roster_merged", MemberDef.NameOf(merged), (int)e.V));
                    break;
                case GameEventType.RowChanged: // F1: the card's "back row" chip (F3 adds the toggle)
                    if (at >= 0 && at < _rows.Length && _rows[at] != null) { _rows[at].BadgeSig = null; _rows[at].FlashUntil = Time.unscaledTime + FlashTime * 0.5f; }
                    break;
            }
        }
    }

    // ======================================================================== Village
}
