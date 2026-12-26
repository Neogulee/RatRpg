using System;
using System.Collections.Generic;
using System.Text;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// The gear page as pictures (G4): a card per hero with a face and three item tiles, the bag as a grid of tiles, and on
    /// the right the picked item's card — numbers, keywords, what each hero would gain — with the upkeep a player comes
    /// here to do (L3): reroll one option. Nothing here waits for the player.
    /// </summary>
    public sealed class GearTab : ITab
    {
        private const float SideWide = 244f, SideNarrow = 224f, TileGap = 4f;

        private UiRoot _ui;
        private RectTransform _area, _list, _scroll, _side, _detail;
        private string _signature, _detailSignature;
        private float _laidW = -1;
        private Item _selected;
        private long _flashId;          // the tile (and card) that lights up after an event
        private int _flashAffix = -1;

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _area = area;
            ScrollRect sr;
            _list = UiKit.ScrollList("List", area, out sr, 2);
            _scroll = (RectTransform)sr.transform;
            _detail = UiKit.ScrollList("Detail", area, out sr, 3);
            _side = (RectTransform)sr.transform;
            _side.GetComponent<Image>().color = UiKit.PanelLight;
            ScrollThumb.Add(_scroll);
            ScrollThumb.Add(_side);
            Layout();
        }

        private float SideW { get { return _area.rect.width >= 600 ? SideWide : SideNarrow; } }
        private float ListW { get { return _laidW - SideW - 6 - 6; } } // minus the gap, the viewport's edge and the list's padding

        private void Layout()
        {
            _laidW = _area.rect.width;
            UiKit.Place(_scroll, 0, 0, 1, 1, 0, 0, SideW + 6, 0);
            UiKit.Place(_side, 1, 0, 1, 1, -SideW, 0, 0, 0);
            _signature = _detailSignature = null;
        }

        /// <summary>The largest whole-pixel art scale at which <paramref name="artPx"/> pixels fit in <paramref name="room"/> units (2 at most).</summary>
        private static float Fit(Transform t, float artPx, float room)
        {
            float k = UiKit.CanvasScaleOf != null ? UiKit.CanvasScaleOf(t) : 1f;
            if (k <= 0) k = 1;
            return Mathf.Max(1, (int)(Mathf.Min(2f, room / artPx) * k + 0.01f)) / k;
        }

        /// <summary>What a tile shows of an item. Not its zone: that moves for all gear at once (the detail card watches it).</summary>
        private static string Mark(Item it) { return it == null ? "0" : it.Id + ":" + it.Rerolls + (it.Pinned ? "p" : ""); }

        private string Signature()
        {
            var s = _ui.Game.S;
            var sb = new StringBuilder();
            foreach (var it in s.Equipped) sb.Append(Mark(it)).Append(',');
            sb.Append('|');
            foreach (var it in s.Inventory) sb.Append(Mark(it)).Append(',');
            sb.Append('f').Append(s.FocusTag).Append(s.ChestsOpened > 0 ? 'c' : '-').Append('s').Append(_selected == null ? 0 : _selected.Id);
            sb.Append('k').Append(s.KeepMinRarity).Append('z').Append(ItemGen.StarCap(s.Zone)).Append(s.EndingReached ? 'e' : '-');
            for (int i = 0; i < s.PartySlots; i++) sb.Append(s.IsHiredAt(i) ? 'h' : '-').Append(s.Party[i]);
            return sb.ToString();
        }

        /// <summary>What the detail card shows besides the item itself: the zone, what the ore can pay, the forge.</summary>
        private string DetailSignature(string list)
        {
            var g = _ui.Game;
            if (_selected == null) return list;
            return list + '|' + g.S.GearZone + (g.S.Ore >= g.RerollCost(_selected)) + g.ForgeMult;
        }

        public void Refresh()
        {
            if (Mathf.Abs(_area.rect.width - _laidW) > 0.5f) Layout();
            if (_selected != null && Owner(_ui.Game, _selected) == -2) _selected = null; // salvaged, or swapped away
            var sig = Signature();
            if (sig != _signature) { _signature = sig; RebuildList(); }
            var dsig = DetailSignature(sig);
            if (dsig != _detailSignature) { _detailSignature = dsig; ShowDetail(); }
            _flashId = 0; // lit once; a later rebuild does not light it again
            _flashAffix = -1;
        }

        /// <summary>The party slot an item is worn in, -1 = in the bag, -2 = gone.</summary>
        private static int Owner(Game g, Item it)
        {
            for (int i = 0; i < g.S.Equipped.Length; i++) if (g.S.Equipped[i] == it) return i / 3;
            return g.S.Inventory.Contains(it) ? -1 : -2;
        }

        /// <summary>Who stands in a party slot ("지킴이 도토"), or the seat's own line when nobody does.</summary>
        public static string SlotName(Game g, int slot)
        {
            var m = g.SlotMember(slot);
            return m != null ? MemberDef.NameOf(m) : Game.IsHomeSlot(slot) ? Loc.HeroName((HeroClass)slot) : Loc.F("seat_empty", slot + 1);
        }

        /// <summary>The rat's own name ("도토", "Doto"): two of a class can be in the party.</summary>
        public static string ShortName(Game g, int slot)
        {
            var w = SlotName(g, slot).Split(' ');
            return Loc.Lang == "ko" ? w[w.Length - 1] : w[0];
        }

        // ------------------------------------------------------------------ left: heroes and bag

        private void RebuildList()
        {
            UiKit.Clear(_list);
            var g = _ui.Game;
            SynergyStrip(g);
            FocusRow(g);
            StarsHere(g);
            HeroCards(g);
            // a full bag says what happens next: the rule would otherwise only show as pieces that vanish (12-26)
            bool full = g.S.Inventory.Count >= Balance.InventoryCap;
            var head = UiKit.Row("StashHead", _list, 18, UiKit.WithAlpha(UiKit.Bg, 0f));
            var ht = UiKit.Text("T", head, UiKit.Rich(Loc.F("inventory", g.S.Inventory.Count, Balance.InventoryCap), full ? UiKit.Accent : UiKit.TextColor) + "   " +
                UiKit.Rich(full ? Loc.Get("stash_full") : Loc.F("keep_rarity", Loc.Get("rarity_" + g.S.KeepMinRarity)), UiKit.TextDim), 11);
            UiKit.Place(ht.rectTransform, 0, 0, 1, 1, 6, 0, 0, 0);
            ht.raycastTarget = true;
            UiKit.Tooltip(ht, () => Loc.F("stash_tip", Loc.Get("rarity_" + _ui.Game.S.KeepMinRarity)));
            Bag(g);
        }

        /// <summary>
        /// Two cards to a row: a rat's face and name, and the three slots as tiles — everyone on the expedition, free seats
        /// too. Gear nobody wears yet (right after a migration: the heroes come back one by one) follows, faint, under a line
        /// saying it waits; it used to look lost.
        /// </summary>
        private void HeroCards(Game g)
        {
            var here = new List<int>();
            var waits = new List<int>();
            for (int i = 0; i < g.PartySlots; i++)
                if (g.SlotHired(i)) here.Add(i);
                else if (g.SlotEquipped(i, ItemSlot.Weapon) != null || g.SlotEquipped(i, ItemSlot.Armor) != null || g.SlotEquipped(i, ItemSlot.Charm) != null) waits.Add(i);
            Cards(g, here, false);
            if (waits.Count == 0) return;
            var line = UiKit.Row("WaitHead", _list, 18, UiKit.WithAlpha(UiKit.Bg, 0f));
            var t = UiKit.Text("T", line, Loc.Get("gear_waiting"), 11, TextAnchor.MiddleLeft, UiKit.TextDim);
            UiKit.Place(t.rectTransform, 0, 0, 1, 1, 6, 0, 0, 0);
            Cards(g, waits, true);
        }

        private const int FaceW = 26, FaceH = 26; // the head cut out of the hero sprite

        private void Cards(Game g, List<int> slots, bool waiting)
        {
            float cardW = (ListW - TileGap) / 2;
            float px = Fit(_list, FaceW + 3 * 24, cardW - 16), tile = 24 * px, cardH = 18 + tile + 6;
            RectTransform row = null;
            for (int n = 0; n < slots.Count; n++)
            {
                int slot = slots[n];
                if (n % 2 == 0) row = UiKit.Row("Heroes", _list, cardH, UiKit.WithAlpha(UiKit.Bg, 0f));
                var card = UiKit.Image(waiting ? "Waiting" : "Hero", row, waiting ? UiKit.WithAlpha(UiKit.PanelLight, 0.45f) : UiKit.PanelLight).rectTransform;
                UiKit.Place(card, n % 2 * 0.5f, 0, n % 2 * 0.5f + 0.5f, 1, n % 2 == 0 ? 0 : TileGap / 2, 0, n % 2 == 0 ? TileGap / 2 : 0, 0);
                var name = UiKit.Text("Name", card, SlotName(g, slot), 11, TextAnchor.MiddleLeft, waiting ? UiKit.TextDim : UiKit.TextColor);
                UiKit.Place(name.rectTransform, 0, 1, 1, 1, 6, -18, 4, 0);
                var body = UiKit.Rect("Body", card);
                UiKit.Place(body, 0, 0, 1, 1);
                if (waiting) body.gameObject.AddComponent<CanvasGroup>().alpha = 0.7f;
                if (!g.SlotEmpty(slot)) Face(body, g.SlotClass(slot), g.SlotMember(slot), px, 3, 3);
                for (int s = 0; s < 3; s++)
                    TileButton(waiting ? "WaitSlot" : "Slot", body, g.SlotEquipped(slot, (ItemSlot)s), (ItemSlot)s, px, FaceW * px + 6 + s * (tile + 3), 3, false);
            }
        }

        /// <summary>A rat's head in its own colours, cut out of its sprite by a mask (a cut sprite would lose its hair style).</summary>
        private static void Face(Transform parent, HeroClass h, Member m, float px, float x, float y)
        {
            var hole = UiKit.Rect("Face", parent);
            UiKit.PlaceAt(hole, 0, 0, x, y, FaceW * px, FaceH * px, 0, 0);
            hole.gameObject.AddComponent<RectMask2D>();
            var img = UiKit.Image("Pic", hole, Color.white);
            img.sprite = m != null ? PartyTab.MemberFace(m) : SpriteFactory.Get("hero_" + HeroDef.Get(h).Key);
            if (img.sprite == null) { img.enabled = false; return; }
            UiKit.PlaceAt(img.rectTransform, 0, 1, -8 * px, 4 * px, img.sprite.rect.width * px, img.sprite.rect.height * px, 0, 1);
        }

        /// <summary>The bag: every place it has, filled ones as tiles; ▲ = someone would gain by wearing it.</summary>
        private void Bag(Game g)
        {
            float px = Fit(_list, 8 * 24, ListW - 8 * TileGap), tile = 24 * px;
            int perRow = Mathf.Max(1, (int)((ListW + TileGap) / (tile + TileGap)));
            RectTransform row = null;
            _next = g.NextToMelt();
            for (int n = 0; n < Balance.InventoryCap; n++)
            {
                if (n % perRow == 0) row = UiKit.Row("Bag", _list, tile + 2, UiKit.WithAlpha(UiKit.Bg, 0f));
                float x = n % perRow * (tile + TileGap) + 2;
                if (n < g.S.Inventory.Count) TileButton("Item", row, g.S.Inventory[n], g.S.Inventory[n].Slot, px, x, 1, true);
                else UiKit.PlaceAt(UiKit.Image("Free", row, UiKit.WithAlpha(UiKit.Bg, 0.55f)).rectTransform, 0, 0, x + px, 1 + px, tile - 2 * px, tile - 2 * px, 0, 0);
            }
        }

        private Item _next; // a full bag: the piece that makes room for the next better one

        private void TileButton(string name, Transform parent, Item it, ItemSlot slot, float px, float x, float y, bool inBag)
        {
            var g = _ui.Game;
            float size = 24 * px;
            bool picked = it != null && it == _selected;
            var b = UiKit.Button(name, parent, "", () => { if (it != _selected) _detail.anchoredPosition = Vector2.zero; _selected = it; Refresh(); }, 10, picked ? UiKit.Accent : UiKit.WithAlpha(UiKit.Bg, 0.55f));
            UiKit.PlaceAt((RectTransform)b.transform, 0, 0, x, y, size, size, 0, 0);
            if (picked) UiKit.Place(UiKit.Image("PickedInside", b.transform, UiKit.Panel).rectTransform, 0, 0, 1, 1, 2 * px, 2 * px, 2 * px, 2 * px);
            Tile(b.transform, it, slot, px);
            if (it == null) { UiKit.Tooltip(b, () => Loc.F("gear_slot_empty", Loc.Get("slot_" + (int)slot))); return; }
            if (inBag && Gain(g, it, BestFor(g, it)) > 0)
            {
                var up = UiKit.Image("Up", b.transform, UiKit.Bg); // a dark corner: the arrow reads on any picture (a pin's corner; the bag has no pins)
                float side = UpSide(b.transform);
                UiKit.PlaceAt(up.rectTransform, 0, 0, px, px, side, side, 0, 0);
                var ut = UiKit.Text("T", up.transform, "▲", side < 14 ? 7 : 11, TextAnchor.MiddleCenter, UiKit.Good);
                UiKit.Place(ut.rectTransform, 0, 0, 1, 1, -1, -1, -1, -1);
            }
            bool goes = inBag && it == _next;
            if (goes)
            {
                // an ore lump in the free corner: this is what it will turn into
                var mark = UiKit.Image("NextToMelt", b.transform, UiKit.Bg);
                var lump = LootArt.Pic("Lump", mark.transform, "icon_ore", LootArt.Snap(mark.transform, 1));
                UiKit.PlaceAt(mark.rectTransform, 0, 1, px, -px, lump.rectTransform.sizeDelta.x + 2, lump.rectTransform.sizeDelta.y + 2, 0, 1);
                UiKit.PlaceAt(lump.rectTransform, 0.5f, 0.5f, 0, 0, lump.rectTransform.sizeDelta.x, lump.rectTransform.sizeDelta.y);
            }
            if (it.Pinned)
            {
                var pin = UiKit.Image("Pinned", b.transform, UiKit.Bg); // same dark corner: put on by hand, stays
                var art = LootArt.Pic("Pin", pin.transform, "icon_pin", LootArt.Snap(pin.transform, 1));
                UiKit.PlaceAt(pin.rectTransform, 0, 0, px, px, art.rectTransform.sizeDelta.x + 2, art.rectTransform.sizeDelta.y + 2, 0, 0);
                UiKit.PlaceAt(art.rectTransform, 0.5f, 0.5f, 0, 0, art.rectTransform.sizeDelta.x, art.rectTransform.sizeDelta.y);
            }
            if (it.Id == _flashId) TileFlash.On(b.transform);
            UiKit.Tooltip(b, () => Describe(it, _ui.Game.ForgeMult) + (it.Pinned ? "\n" + UiKit.Rich(Loc.Get("gear_pinned"), UiKit.Accent) : "") + (goes ? "\n" + UiKit.Rich(Loc.F("next_to_melt", NumberFormat.Short(_ui.Game.SalvageValue(it))), UiKit.Accent) : ""));
        }

        /// <summary>The item's name without its rarity word ("약초 지팡이"): the tile's frame colour already says the rarity.</summary>
        public static string BaseName(Item it)
        {
            var names = Loc.Get("wname_" + (int)it.Slot).Split('|');
            return names[it.NameSeed % names.Length];
        }

        /// <summary>An item tile filling <paramref name="parent"/> at <paramref name="px"/> units per art pixel: the rarity frame, the
        /// item's own picture, a gold sheen and its first keyword's tag badge. Empty = the slot's shape, dim.</summary>
        public static void Tile(Transform parent, Item it, ItemSlot slot, float px)
        {
            float size = 24 * px;
            var icon = UiKit.Image("Part", parent, it == null ? new Color(1, 1, 1, 0.45f) : Color.white);
            icon.sprite = SpriteFactory.Get(it != null ? LootArt.ItemIcon(it) : LootArt.SlotIcon(slot) + "_24");
            UiKit.PlaceAt(icon.rectTransform, 0.5f, 0.5f, 0, 0, size, size);
            var frame = UiKit.Image("Tile", parent, it == null ? new Color(1, 1, 1, 0.35f) : Color.white);
            frame.sprite = SpriteFactory.Get("frame_item_" + (it == null ? 0 : (int)it.Rarity));
            UiKit.PlaceAt(frame.rectTransform, 0.5f, 0.5f, 0, 0, size, size);
            if (it == null) return;
            if (!it.HasKeywords) { StarChip(parent, it.Stars, px); return; }
            var sheen = UiKit.Image("Keyword", parent, Color.white);
            sheen.sprite = SpriteFactory.Get("frame_item_keyword");
            UiKit.PlaceAt(sheen.rectTransform, 0.5f, 0.5f, 0, 0, size, size);
            var badge = LootArt.Pic("Tag", parent, LootArt.TagIcon(KeywordDef.TagOf(it.Keywords[0])), LootArt.Snap(parent, 1));
            UiKit.PlaceAt(badge.rectTransform, 1, 1, 1, 1, badge.rectTransform.sizeDelta.x, badge.rectTransform.sizeDelta.y, 1, 1);
            StarChip(parent, it.Stars, px); // over the sheen's corner glint
        }

        // ---- how well a piece rolled: with gear kept for good this is all that sets two pieces of a rarity apart (12-26)

        /// <summary>A roll's place between the worst (0) and the best (1) there is.</summary>
        public static float RollOf(double roll, bool main)
        {
            double lo = main ? Balance.ItemMainRollMin : Balance.AffixRollMin, hi = main ? Balance.ItemMainRollMax : Balance.AffixRollMax;
            return hi <= lo ? 1 : Mathf.Clamp01((float)((roll - lo) / (hi - lo)));
        }

        /// <summary>The whole piece: its main number and its options, averaged.</summary>
        public static float Quality(Item it)
        {
            float sum = 0; int n = 0;
            if (it.Slot != ItemSlot.Charm) { sum += RollOf(it.MainRoll, true); n++; }
            foreach (var a in it.Affixes) { sum += RollOf(a.Roll, false); n++; }
            return n == 0 ? 0 : sum / n;
        }

        /// <summary>0..4 for a word and a colour: poor, so-so, fair, good, superb.</summary>
        public static int Grade(float q) { return Mathf.Clamp((int)(q * 5), 0, 4); }
        public static readonly Color[] RollColors = { UiKit.Hex("a398a8"), UiKit.TextDim, UiKit.TextColor, UiKit.Good, UiKit.Accent };

        /// <summary>A thin bar filled as far as the roll went, in the roll's colour.</summary>
        private static void RollBar(Transform parent, float q, float left, float right, float y, float h)
        {
            var track = UiKit.Image("Roll", parent, UiKit.WithAlpha(UiKit.Bg, 0.9f));
            UiKit.Place(track.rectTransform, 0, 0, 1, 0, left, y, right, -(y + h));
            var fill = UiKit.Image("RollFill", track.transform, RollColors[Grade(q)]);
            UiKit.Place(fill.rectTransform, 0, 0, Mathf.Max(0.04f, q), 1);
        }

        // ---- stars of gear (12-27): how deep it was found. A rat's stars are a row of gold ones, one to five; a piece's are one
        // pale blue star with its number, in the tile's bottom right corner, so the two are never read as the same thing
        public static readonly Color StarColor = UiKit.Hex("a6ecff");
        /// <summary>"★3" in the gear stars' colour; nothing for a piece without.</summary>
        public static string StarMark(int stars) { return stars > 0 ? UiKit.Rich("★" + stars, StarColor) : ""; }

        /// <summary>The ▲ corner: smaller where the text is large, so the stars in the other corner keep their room.</summary>
        private static float UpSide(Transform t) { return RosterKit.CanvasScale(t) > 1.8f ? 10f : 14f; }

        private static void StarChip(Transform tile, int stars, float px)
        {
            if (stars <= 0) return;
            bool small = 24 * px < 24; // a tile this small has room for the number only
            var chip = UiKit.Image("Stars", tile, UiKit.Bg);
            var t = UiKit.Text("StarsN", chip.transform, small ? stars.ToString() : "★" + stars, RosterKit.CanvasScale(tile) < 1.4f ? 10 : 7, TextAnchor.MiddleCenter, StarColor); // about 10 screen px, sharp
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Place(t.rectTransform, 0, 0, 1, 1);
            if (RosterKit.TextWidth(t.text, t.font, t.fontSize) + 3 > 23 * px - UpSide(tile)) t.text = stars.ToString(); // two figures: the other corner has its own mark
            UiKit.PlaceAt(chip.rectTransform, 1, 0, -px, px, RosterKit.TextWidth(t.text, t.font, t.fontSize) + 3, t.fontSize + 2, 1, 0);
        }

        /// <summary>
        /// The picked piece's stars at a glance: one lit star each, dim ones up to the most found where the party is now, and
        /// what they multiply; the words under it say the range. Too many for the row: the number.
        /// </summary>
        private void StarRows(Item it)
        {
            var g = _ui.Game;
            int lo = ItemGen.StarFloor(g.S.Zone), cap = ItemGen.StarCap(g.S.Zone), all = Math.Max(cap, it.Stars);
            string mult = Loc.F("gear_stars_mult", ItemGen.StarsMult(it.Stars).ToString(it.Stars > 9 ? "0" : "0.#", System.Globalization.CultureInfo.InvariantCulture));
            string row = UiKit.Rich(new string('★', it.Stars), StarColor) + UiKit.Rich(new string('☆', all - it.Stars), UiKit.TextDim);
            string few = UiKit.Rich("★ " + it.Stars, StarColor) + (cap > it.Stars ? UiKit.Rich(" / " + cap, UiKit.TextDim) : "");
            var r = UiKit.Row("StarRow", _detail, 20, UiKit.WithAlpha(UiKit.Bg, 0f));
            r.GetComponent<Image>().raycastTarget = true;
            UiKit.Tooltip(r, () => UiKit.Rich(Loc.F("gear_stars", it.Stars, mult.Substring(mult.LastIndexOf('×') + 1)), StarColor) + "\n" + Loc.Get("gear_stars_tip"));
            var m = UiKit.Text("Mult", r, mult, 12, TextAnchor.MiddleRight, it.Stars > 0 ? UiKit.TextColor : UiKit.TextDim);
            float mw = RosterKit.TextWidth(mult, m.font, m.fontSize) + 4;
            UiKit.Place(m.rectTransform, 1, 0, 1, 1, -(mw + 6), 0, 6, 0);
            var t = UiKit.Text("T", r, "", 12);
            float w = DetailW - 6 - mw - 12;
            UiKit.PlaceAt(t.rectTransform, 0, 0.5f, 6, 0, w, 20, 0, 0.5f);
            OneLine(t, w, 12, row, few);
            var here = UiKit.Row("StarsFound", _detail, 16, UiKit.WithAlpha(UiKit.Bg, 0f));
            var ht = UiKit.Text("T", here, "", 11, TextAnchor.MiddleLeft, UiKit.TextDim);
            UiKit.Place(ht.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
            OneLine(ht, DetailW - 12, 11, Loc.F("gear_stars_here", lo, cap));
        }

        /// <summary>Over the cards: the stars found where the party is, and how deep the next one is — why to push on.</summary>
        private void StarsHere(Game g)
        {
            int zone = g.S.Zone, cap = ItemGen.StarCap(zone), next = (cap + 1 - Balance.StarCapBase) * Balance.StarZonesPerCap + 1;
            string here = Loc.F("gear_stars_zone", ItemGen.StarFloor(zone), cap);
            string then = next > Balance.WorldEndZone ? "" : !g.S.EndingReached && next > Balance.FinalZone ? Loc.F("gear_stars_after", cap + 1) : Loc.F("gear_stars_next", next, cap + 1);
            var row = UiKit.Row("StarsHere", _list, 18, UiKit.WithAlpha(UiKit.Bg, 0f));
            var t = UiKit.Text("T", row, "", 11, TextAnchor.MiddleLeft, UiKit.TextDim);
            UiKit.Place(t.rectTransform, 0, 0, 1, 1, 6, 0, 4, 0);
            string full = UiKit.Rich(here, StarColor) + (then.Length > 0 ? "  ·  " + then : "");
            OneLine(t, ListW - 10, 11, full, UiKit.Rich(here, StarColor));
            t.raycastTarget = true;
            UiKit.Tooltip(t, () => Loc.Get("gear_stars_tip"));
        }

        /// <summary>The whole item in words, keywords included (the hover text).</summary>
        public static string Describe(Item it, double forgeMult)
        {
            var sb = new StringBuilder(Loc.ItemDescription(it, forgeMult));
            if (it.Stars > 0) sb.Append('\n').Append(UiKit.Rich(Loc.F("gear_stars", it.Stars, ItemGen.StarsMult(it.Stars).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)), StarColor));
            int q = Grade(Quality(it));
            sb.Append('\n').Append(Loc.Get("roll")).Append(' ').Append(UiKit.Rich(Loc.Get("roll_" + q), RollColors[q]));
            foreach (var k in it.Keywords)
                sb.Append('\n').Append(UiKit.Rich(Loc.Get(KeywordDef.LocKey(k)) + " [" + Loc.Get(KeywordDef.TagLocKey(KeywordDef.TagOf(k))) + "]", UiKit.Accent)).Append(" — ").Append(Loc.Get(KeywordDef.DescLocKey(k)));
            return sb.ToString();
        }

        /// <summary>
        /// The party's build at a glance (12-19, chests fill it by themselves now): each tag the party has, its count and
        /// three pips for the tiers; hover = what each tier does. Nothing yet = one dim line saying where keywords come from.
        /// </summary>
        private void SynergyStrip(Game g)
        {
            var row = UiKit.Row("Synergy", _list, 26, UiKit.WithAlpha(UiKit.Bg, 0f));
            var tags = new List<KeywordTag>();
            for (int t = 0; t < KeywordDef.TagCount; t++) if (g.BuildTagCount((KeywordTag)t) > 0) tags.Add((KeywordTag)t);
            tags.Sort((a, b) => g.BuildTagCount(b).CompareTo(g.BuildTagCount(a)));
            if (tags.Count == 0)
            {
                var none = UiKit.Text("None", row, Loc.Get("gear_synergy_none"), 11, TextAnchor.MiddleLeft, UiKit.TextDim);
                UiKit.Place(none.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
                return;
            }
            float x = 4;
            foreach (var tag in tags)
            {
                var tg = tag;
                // the build as it stands, waiting gear included; what of it does not fight yet is faint (QA2-01)
                int n = g.BuildTagCount(tag), tier = g.TagTier(tag), built = g.BuildTagTier(tag);
                bool waits = g.TagCount(tag) < n;
                var chip = UiKit.Image("TagChip", row, tier > 0 ? UiKit.WithAlpha(UiKit.Good, 0.18f) : UiKit.WithAlpha(UiKit.Bg, 0.5f));
                float w = 24 + 4 + LootArt.Width(Loc.Get(KeywordDef.TagLocKey(tag)) + " " + n, 11) + 6 + 3 * 7 + 6;
                UiKit.PlaceAt(chip.rectTransform, 0, 0.5f, x, 0, w, 22, 0, 0.5f);
                var icon = UiKit.Image("Icon", chip.transform, Color.white);
                icon.sprite = SpriteFactory.Get(LootArt.TagIcon(tag));
                icon.raycastTarget = false;
                float ip = 12 * LootArt.Snap(icon.transform, 1.4f);
                UiKit.PlaceAt(icon.rectTransform, 0, 0.5f, 12, 0, ip, ip);
                var lt = UiKit.Text("Count", chip.transform, Loc.Get(KeywordDef.TagLocKey(tag)) + " " + UiKit.Rich(n.ToString(), waits ? UiKit.TextDim : UiKit.Accent), 11, TextAnchor.MiddleLeft, waits && tier == 0 ? UiKit.TextDim : UiKit.TextColor);
                UiKit.Place(lt.rectTransform, 0, 0, 1, 1, 25, 0, 3 * 7 + 6, 0);
                for (int p = 0; p < 3; p++)
                {
                    var pip = UiKit.Image(p >= tier && p < built ? "PipWaits" : "Pip", chip.transform, p < tier ? UiKit.Good : p < built ? UiKit.WithAlpha(UiKit.Good, 0.45f) : UiKit.WithAlpha(UiKit.TextDim, 0.45f));
                    pip.raycastTarget = false;
                    UiKit.PlaceAt(pip.rectTransform, 1, 0.5f, -(6 + (2 - p) * 7), 0, 5, 5, 1, 0.5f);
                }
                UiKit.Tooltip(chip, () => SynergyTip(_ui.Game, tg));
                x += w + 4;
            }
        }

        /// <summary>
        /// 12-25: "Chest tag: [Auto] (six tag badges)" — the build is the player's to steer (a visit here, not a pick the
        /// game holds out). Shown once chests or keywords exist. The chosen one is lit; Auto follows the party's main tag.
        /// </summary>
        private void FocusRow(Game g)
        {
            bool any = g.S.ChestsOpened > 0 || g.S.FocusTag >= 0;
            for (int t = 0; t < KeywordDef.TagCount && !any; t++) any = g.BuildTagCount((KeywordTag)t) > 0;
            if (!any) return;
            var row = UiKit.Row("Focus", _list, 26, UiKit.WithAlpha(UiKit.Bg, 0f));
            string label = Loc.Get("gear_focus");
            var lt = UiKit.Text("Label", row, label, 11, TextAnchor.MiddleLeft, UiKit.TextDim);
            float x = 6, lw = LootArt.Width(label, 11) + 6;
            UiKit.PlaceAt(lt.rectTransform, 0, 0.5f, x, 0, lw, 22, 0, 0.5f);
            x += lw;
            string auto = Loc.Get("gear_focus_auto");
            float aw = LootArt.Width(auto, 11) + 14;
            bool isAuto = !g.FocusTag.HasValue;
            var ab = UiKit.Button("FocusAuto", row, auto, () => { _ui.Game.SetFocusTag(null); _signature = null; }, 11, isAuto ? UiKit.WithAlpha(UiKit.Good, 0.45f) : UiKit.WithAlpha(UiKit.Bg, 0.5f));
            UiKit.PlaceAt((RectTransform)ab.transform, 0, 0.5f, x, 0, aw, 22, 0, 0.5f);
            UiKit.Tooltip(ab.targetGraphic, () => Loc.Get("gear_focus_auto_tip") + "\n" + Loc.Get("gear_auto_rule"));
            x += aw + 4;
            for (int t = 0; t < KeywordDef.TagCount; t++)
            {
                var tag = (KeywordTag)t;
                bool on = g.FocusTag.HasValue && g.FocusTag.Value == tag;
                var b = UiKit.Button("Focus_" + LootArt.TagKeys[t], row, "", () => { _ui.Game.SetFocusTag(tag); _signature = null; }, 11, on ? UiKit.WithAlpha(UiKit.Good, 0.45f) : UiKit.WithAlpha(UiKit.Bg, 0.5f));
                UiKit.PlaceAt((RectTransform)b.transform, 0, 0.5f, x, 0, 24, 22, 0, 0.5f);
                var icon = UiKit.Image("Icon", b.transform, on || isAuto && g.MainTag() == tag ? Color.white : new Color(1, 1, 1, 0.8f));
                icon.sprite = SpriteFactory.Get(LootArt.TagIcon(tag));
                icon.raycastTarget = false;
                float ip = 12 * LootArt.Snap(icon.transform, 1.4f);
                UiKit.PlaceAt(icon.rectTransform, 0.5f, 0.5f, 0, 0, ip, ip);
                UiKit.Tooltip(b.targetGraphic, () => Loc.F("gear_focus_tip", Loc.Get(KeywordDef.TagLocKey(tag))) + "\n" + Loc.Get("gear_auto_rule") + "\n\n" + SynergyTip(_ui.Game, tag));
                x += 24 + 3;
            }
        }

        /// <summary>The detail column with nothing selected: every tag the party has, with its tiers (12-19).</summary>
        public static string BuildSummary(Game g)
        {
            var sb = new StringBuilder();
            for (int t = 0; t < KeywordDef.TagCount; t++)
            {
                if (g.BuildTagCount((KeywordTag)t) == 0) continue;
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append(SynergyTip(g, (KeywordTag)t));
            }
            return sb.Length > 0 ? sb.ToString() : UiKit.Rich(Loc.Get("gear_synergy_none"), UiKit.TextDim);
        }

        /// <summary>"Ember 3 — ★ 2: Burns x1.5 / 4: … (1 more) / 6: …"</summary>
        public static string SynergyTip(Game g, KeywordTag tag)
        {
            int n = g.BuildTagCount(tag), live = g.TagCount(tag);
            var sb = new StringBuilder(UiKit.Rich(Loc.Get(KeywordDef.TagLocKey(tag)) + " " + n, UiKit.Accent));
            if (live < n) sb.Append("  ").Append(UiKit.Rich(Loc.F("gear_synergy_waits", n - live), UiKit.TextDim)); // right after a migration
            for (int tier = 1; tier <= 3; tier++)
            {
                int need = Balance.SynergyThresholds[tier - 1];
                string line = KeywordDef.TierText(tag, tier);
                sb.Append('\n').Append(live >= need ? UiKit.Rich("★ " + line, UiKit.Good) : n >= need ? UiKit.Rich("★ " + line + "  " + Loc.Get("gear_synergy_soon"), UiKit.TextDim) : UiKit.Rich("☆ " + line + "  " + Loc.F("gear_synergy_more", need - n), UiKit.TextDim));
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ right: the picked item

        private float DetailW { get { return SideW - 4; } }

        /// <summary>A text row as tall as its words need.</summary>
        private Text Words(string text, float left = 6, Color? color = null)
        {
            const int size = 12;
            float h = LootArt.Lines(text, size, DetailW - left - 6) * LootArt.LineH(size) + 3;
            var row = UiKit.Row("Line", _detail, h, UiKit.WithAlpha(UiKit.Bg, 0f));
            var t = UiKit.Text("T", row, text, size, TextAnchor.UpperLeft, color);
            UiKit.Place(t.rectTransform, 0, 0, 1, 1, left, 0, 6, 1);
            return t;
        }

        private Button Wide(string name, string label, Action act, Color color, Func<string> tip, bool usable = true)
        {
            var row = UiKit.Row(name + "Row", _detail, 26, UiKit.WithAlpha(UiKit.Bg, 0f));
            var b = UiKit.Button(name, row, label, act, 12, color);
            UiKit.Place((RectTransform)b.transform, 0, 0, 1, 1, 4, 0, 4, 0);
            UiKit.SetButton(b, label, usable);
            if (tip != null) UiKit.Tooltip(b, tip);
            return b;
        }

        private void ShowDetail()
        {
            var g = _ui.Game;
            UiKit.Clear(_detail);
            var it = _selected;
            if (it == null)
            {
                Words(BuildSummary(g)); // nothing picked: the party's build (what each tag does, what is next)
                Words(Loc.Get("gear_pick_hint"), 6, UiKit.TextDim);
                return;
            }
            int owner = Owner(g, it);

            // the item: big picture, name, where it is
            float px = Fit(_detail, 24, 48), tile = 24 * px;
            var head = UiKit.Row("ItemHead", _detail, tile + 10, UiKit.WithAlpha(UiKit.Bg, 0f));
            var pic = UiKit.Image("Big", head, UiKit.WithAlpha(UiKit.Bg, 0.55f));
            UiKit.PlaceAt(pic.rectTransform, 0, 0.5f, 6, 0, tile, tile, 0, 0.5f);
            Tile(pic.transform, it, it.Slot, px);
            if (it.Id == _flashId && _flashAffix < 0) TileFlash.On(pic.transform);
            var title = UiKit.Text("Name", head, UiKit.Rich(Loc.ItemName(it), UiKit.RarityColors[(int)it.Rarity]) + "\n" +
                UiKit.Rich(owner < 0 ? Loc.Get("gear_in_bag") : Loc.F(g.SlotHired(owner) ? "gear_worn_by" : "gear_waits_for", g.SlotEmpty(owner) ? SlotName(g, owner) : ShortName(g, owner)), UiKit.TextDim), 12, TextAnchor.MiddleLeft);
            UiKit.Place(title.rectTransform, 0, 0, 1, 1, tile + 14, 0, 4, 0);

            if (it.Pinned)
            {
                Words(Loc.Get("gear_pinned"), 6, UiKit.Accent);
                Wide("Unpin", Loc.Get("gear_unpin"), () => { it.Pinned = false; Sfx.Play("card", 0.7f); Refresh(); }, UiKit.BtnColor, () => Loc.Get("gear_unpin_tip"));
            }
            // how well it rolled as a whole, in a word and a bar; what the numbers follow is on hover
            float all = Quality(it);
            var qr = UiKit.Row("Quality", _detail, 20, UiKit.WithAlpha(UiKit.Bg, 0f));
            string word = Loc.Get("roll_" + Grade(all));
            var qt = UiKit.Text("T", qr, Loc.Get("roll") + " " + UiKit.Rich(word, RollColors[Grade(all)]), 12);
            float qw = LootArt.Width(Loc.Get("roll") + " " + word, 12) + 10;
            UiKit.PlaceAt(qt.rectTransform, 0, 0.5f, 6, 0, qw, 18, 0, 0.5f);
            RollBar(qr, all, 6 + qw, 6, 7, 6);
            qr.GetComponent<Image>().raycastTarget = true;
            UiKit.Tooltip(qr, () => Loc.Get("roll_tip") + "\n" + Loc.F("gear_follows_zone", _ui.Game.S.GearZone));
            StarRows(it);
            // numbers, each with how far its roll went, each option with its reroll
            if (it.Slot != ItemSlot.Charm)
            {
                var mr = UiKit.Row("Main", _detail, 24, UiKit.WithAlpha(UiKit.Bg, 0.3f));
                var mt = UiKit.Text("T", mr, Loc.F("item_main_" + (int)it.Slot, Num(it.MainPct * g.ForgeMult, 0)), 12);
                UiKit.Place(mt.rectTransform, 0, 0, 1, 1, 6, 6, 6, 0);
                RollBar(mr, RollOf(it.MainRoll, true), 6, 100, 2, 3);
            }
            double rc = g.RerollCost(it);
            for (int i = 0; i < it.Affixes.Count; i++)
            {
                int ix = i;
                var a = it.Affixes[i];
                bool forged = a.Type == AffixType.DmgPct || a.Type == AffixType.HpPct || a.Type == AffixType.GoldPct;
                var row = UiKit.Row("Affix", _detail, 24, UiKit.WithAlpha(UiKit.Bg, 0.3f));
                string says = Loc.F("affix_" + (int)a.Type, Num(forged ? a.Value * g.ForgeMult : a.Value, 1));
                var t = UiKit.Text("T", row, says, 12);
                OneLine(t, DetailW - 104, 12, says);
                UiKit.Place(t.rectTransform, 0, 0, 1, 1, 6, 6, 96, 0);
                RollBar(row, RollOf(a.Roll, false), 6, 100, 2, 3);
                var b = UiKit.Button("Reroll", row, Loc.F("gear_reroll", NumberFormat.Short(rc)), () => _ui.Runner.Act(() => g.Reroll(it, ix)), 11);
                UiKit.Place((RectTransform)b.transform, 1, 0, 1, 1, -94, 1, 4, 1);
                OreLabel(b);
                OneLine(UiKit.Label(b), 94 - 4 - 20, 11, UiKit.Label(b).text, NumberFormat.Short(rc)); // from 1000 on the word has no room: the ore and the price stay (QA2-12)
                b.interactable = g.CanReroll(it, i);
                UiKit.Tooltip(b, () => Loc.F("gear_reroll_tip", NumberFormat.Short(_ui.Game.RerollCost(it)), NumberFormat.Short(_ui.Game.S.Ore)));
                if (it.Id == _flashId && _flashAffix == i) TileFlash.On(row);
            }
            if (it.Legendary != LegendaryEffect.None) Words("★ " + Loc.Get("leg_" + (int)it.Legendary), 6, UiKit.RarityColors[4]);
            foreach (var k in it.Keywords)
            {
                var t = Words(UiKit.Rich(Loc.Get(KeywordDef.LocKey(k)), UiKit.Accent) + " " + Loc.Get(KeywordDef.DescLocKey(k)), 26);
                var badge = LootArt.Pic("Tag", t.transform.parent, LootArt.TagIcon(KeywordDef.TagOf(k)), LootArt.Snap(t.transform, 1));
                UiKit.PlaceAt(badge.rectTransform, 0, 1, 7, -2, badge.rectTransform.sizeDelta.x, badge.rectTransform.sizeDelta.y, 0, 1);
            }

            // from the bag: what changes, and a button per hero with the power it would gain
            if (owner < 0)
            {
                Words(CompareLine(g, it));
                RectTransform row = null;
                int n = 0;
                int best = BestFor(g, it);
                for (int i = 0; i < g.PartySlots; i++)
                {
                    int slot = i;
                    if (!g.SlotHired(i)) continue;
                    if (n % 2 == 0) row = UiKit.Row("EquipRow", _detail, 26, UiKit.WithAlpha(UiKit.Bg, 0f));
                    // only which way it goes: the score is priced at the furthest zone ever, not in this page's numbers (those
                    // are in the line above and on hover). The one auto-equip would pick is lit
                    double gain = Gain(g, it, i);
                    string by = gain > 0 ? UiKit.Rich("▲", UiKit.Good) : gain < 0 ? UiKit.Rich("▼", UiKit.BadText) : UiKit.Rich("=", UiKit.TextDim);
                    string label = ShortName(g, i) + " " + by;
                    var b = UiKit.Button("Equip", row, label, () => { _ui.Runner.Act(() => g.EquipSlot(slot, it)); Refresh(); }, 12);
                    OneLine(UiKit.Label(b), DetailW / 2 - 5.5f - 4, 12, label);
                    if (i == best && gain > 0) b.GetComponent<Image>().color = UiKit.Hex("4f6b45");
                    UiKit.Place((RectTransform)b.transform, n % 2 * 0.5f, 0, n % 2 * 0.5f + 0.5f, 1, n % 2 == 0 ? 4 : 1.5f, 0, n % 2 == 0 ? 1.5f : 4, 0);
                    UiKit.Tooltip(b, () => Loc.F("gear_equip_tip", ShortName(_ui.Game, slot)) + "\n" + Loc.Get("gear_auto_rule") + "\n" + CompareLine(_ui.Game, it, slot));
                    n++;
                }
            }

            if (owner < 0) Wide("Salvage", Loc.F("salvage", NumberFormat.Short(g.SalvageValue(it))), () => _ui.Runner.Act(() => g.SalvageFromInventory(it)), UiKit.Hex("7a4a4a"), null);
        }

        /// <summary>
        /// Keeps a label on one line: its size, else a smaller one, else the next wording the same way (measured with the
        /// face it really gets, <see cref="RosterKit.TextWidth"/>).
        /// </summary>
        public static void OneLine(Text t, float width, int size, params string[] wordings)
        {
            foreach (var says in wordings)
                foreach (int s in new[] { size, 9 })
                {
                    UiKit.SetFontSize(t, s);
                    UiKit.SetText(t, says);
                    if (RosterKit.Fits(t, says, width)) return;
                }
        }

        /// <summary>A stat on the page: whole digits while they can be read, shortened from 100,000 on (stars multiply).</summary>
        private static string Num(double v, int digits)
        {
            return v >= 1e5 ? NumberFormat.Short(v) : Math.Round(v, digits).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>An ore lump before a price at the right end of a button.</summary>
        private static void OreLabel(Button b)
        {
            var ic = LootArt.Pic("Ore", b.transform, "icon_ore", LootArt.Snap(b.transform, 1));
            UiKit.PlaceAt(ic.rectTransform, 0, 0.5f, 4, 0, ic.rectTransform.sizeDelta.x, ic.rectTransform.sizeDelta.y, 0, 0.5f);
            UiKit.Place(UiKit.Label(b).rectTransform, 0, 0, 1, 1, 18, 0, 2, 0);
        }

        /// <summary>Stat totals by <see cref="AffixType"/>, as the description shows them (forge applied, main stat folded into damage/HP).</summary>
        public static double[] Stats(Item it, double forgeMult)
        {
            var v = new double[6];
            if (it == null) return v;
            if (it.Slot == ItemSlot.Weapon) v[(int)AffixType.DmgPct] += it.MainPct * forgeMult;
            if (it.Slot == ItemSlot.Armor) v[(int)AffixType.HpPct] += it.MainPct * forgeMult;
            foreach (var a in it.Affixes)
            {
                bool forged = a.Type == AffixType.DmgPct || a.Type == AffixType.HpPct || a.Type == AffixType.GoldPct;
                v[(int)a.Type] += forged ? a.Value * forgeMult : a.Value;
            }
            return v;
        }

        /// <summary>Auto-equip's own score (its sign and order are for screens, its size is not: Game.SlotGain) the rat in party slot <paramref name="slot"/> would gain by wearing the item.</summary>
        public static double Gain(Game g, Item it, int slot)
        {
            return slot < 0 ? 0 : g.SlotGain(slot, it);
        }

        /// <summary>The party slot this item helps most (as auto-equip sees it), or -1 if nobody is hired.</summary>
        public static int BestFor(Game g, Item it)
        {
            int best = -1; double most = double.NegativeInfinity;
            for (int i = 0; i < g.PartySlots; i++)
            {
                if (!g.SlotHired(i)) continue;
                double d = Gain(g, it, i);
                if (d > most) { most = d; best = i; }
            }
            return best;
        }

        public static string CompareLine(Game g, Item it) { return CompareLine(g, it, BestFor(g, it)); }

        /// <summary>"vs Pip's Sling: Damage ▲12%  Crit ▼2%" — what changes if the rat in that slot swaps this in.</summary>
        public static string CompareLine(Game g, Item it, int slot)
        {
            if (slot < 0) return "";
            var cur = g.SlotEquipped(slot, it.Slot);
            var a = Stats(it, g.ForgeMult);
            var b = Stats(cur, g.ForgeMult);
            var parts = new List<string>();
            for (int k = 0; k < a.Length; k++)
            {
                double d = Math.Round(a[k] - b[k], 1);
                if (Math.Abs(d) < 0.05) continue;
                string unit = k == (int)AffixType.LifeSteal ? "" : "%";
                parts.Add(UiKit.Rich(Loc.Get("cmp_stat_" + k) + (d > 0 ? " ▲" : " ▼") + Num(Math.Abs(d), 1) + unit, d > 0 ? UiKit.Good : UiKit.BadText));
            }
            if (cur != null && cur.Legendary != LegendaryEffect.None && it.Legendary != cur.Legendary)
                parts.Add(UiKit.Rich(Loc.Get("cmp_lose_legend"), UiKit.BadText));
            if (parts.Count == 0) parts.Add(UiKit.Rich(Loc.Get("cmp_same"), UiKit.TextDim));
            string heroName = ShortName(g, slot);
            string vs = cur == null ? Loc.F("cmp_vs_empty", heroName) : Loc.F("cmp_vs", heroName);
            return UiKit.Rich(vs, UiKit.TextDim) + " " + string.Join("  ", parts);
        }

        // ------------------------------------------------------------------ events

        /// <summary>The thing that just changed lights up: a new piece on a hero, a rerolled option.</summary>
        public void OnGameEvent(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.ItemEquipped:
                case GameEventType.ItemRerolled:
                    long id;
                    if (!_area.gameObject.activeInHierarchy) return; // the menu is closed
                    if (!long.TryParse(e.S, out id)) return;
                    _flashId = id;
                    _flashAffix = e.Type == GameEventType.ItemRerolled ? e.A : -1;
                    _signature = _detailSignature = null;
                    // auto-equip can come in bursts: those wait for the page's own refresh, a pressed button answers at once
                    if (e.Type != GameEventType.ItemEquipped) Refresh();
                    break;
            }
        }
    }

    /// <summary>A white glint over a tile or row that fades out in half a second.</summary>
    public sealed class TileFlash : MonoBehaviour
    {
        private const float Life = 0.5f;
        private Image _img;
        private float _t;

        public static void On(Transform over)
        {
            var img = UiKit.Image("Flash", over, new Color(1f, 0.95f, 0.7f, 0.8f));
            UiKit.Place(img.rectTransform, 0, 0, 1, 1);
            img.gameObject.AddComponent<TileFlash>()._img = img;
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_t >= Life) { Destroy(gameObject); return; }
            _img.color = new Color(1f, 0.95f, 0.7f, 0.8f * (1 - _t / Life));
        }
    }
}
