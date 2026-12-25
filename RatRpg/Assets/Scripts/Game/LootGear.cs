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
    /// here to do (L3): refit, reroll one option, mark the heirloom. Nothing here waits for the player.
    /// </summary>
    public sealed class GearTab : ITab
    {
        private const float SideWide = 244f, SideNarrow = 212f, TileGap = 4f;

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

        private static string Mark(Item it) { return it == null ? "0" : it.Id + ":" + it.Zone + ":" + it.Rerolls; }

        private string Signature()
        {
            var s = _ui.Game.S;
            var sb = new StringBuilder();
            foreach (var it in s.Equipped) sb.Append(Mark(it)).Append(',');
            sb.Append('|');
            foreach (var it in s.Inventory) sb.Append(Mark(it)).Append(',');
            sb.Append('f').Append(s.FocusTag).Append(s.ChestsOpened > 0 ? 'c' : '-').Append('h').Append(s.HeirloomId).Append('s').Append(_selected == null ? 0 : _selected.Id);
            sb.Append('k').Append(s.KeepMinRarity);
            for (int i = 0; i < HeroDef.Count; i++) sb.Append(s.IsHired((HeroClass)i) ? 'h' : '-');
            return sb.ToString();
        }

        /// <summary>What the detail card shows besides the item itself: the zone, what the ore can pay, the forge.</summary>
        private string DetailSignature(string list)
        {
            var g = _ui.Game;
            if (_selected == null) return list;
            return list + '|' + g.S.Zone + g.CanRefit(_selected) + (g.S.Ore >= g.RerollCost(_selected)) + g.ForgeMult + HeirloomKnown(g);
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

        /// <summary>The hero wearing an item, -1 = in the bag, -2 = gone.</summary>
        private static int Owner(Game g, Item it)
        {
            for (int i = 0; i < g.S.Equipped.Length; i++) if (g.S.Equipped[i] == it) return i / 3;
            return g.S.Inventory.Contains(it) ? -1 : -2;
        }

        private static string ShortName(HeroClass h) { var w = Loc.HeroName(h).Split(' '); return w[w.Length - 1]; }
        private static bool HeirloomKnown(Game g) { return g.S.Prestiges > 0 || g.S.MaxZone >= Balance.PrestigeMinZone; }

        // ------------------------------------------------------------------ left: heroes and bag

        private void RebuildList()
        {
            UiKit.Clear(_list);
            var g = _ui.Game;
            SynergyStrip(g);
            FocusRow(g);
            HeroCards(g);
            var head = UiKit.Row("StashHead", _list, 18, UiKit.WithAlpha(UiKit.Bg, 0f));
            var ht = UiKit.Text("T", head, Loc.F("inventory", g.S.Inventory.Count, Balance.InventoryCap) + "   " +
                UiKit.Rich(Loc.F("keep_rarity", Loc.Get("rarity_" + g.S.KeepMinRarity)), UiKit.TextDim), 11);
            UiKit.Place(ht.rectTransform, 0, 0, 1, 1, 6, 0, 0, 0);
            Bag(g);
        }

        /// <summary>Two cards to a row: the hero's face and name, and the three slots as tiles.</summary>
        private void HeroCards(Game g)
        {
            var hired = new List<HeroClass>();
            for (int i = 0; i < HeroDef.Count; i++) if (g.S.IsHired((HeroClass)i)) hired.Add((HeroClass)i);
            float cardW = (ListW - TileGap) / 2;
            const int faceW = 26, faceH = 26;
            float px = Fit(_list, faceW + 3 * 24, cardW - 16), tile = 24 * px, cardH = 18 + tile + 6;
            RectTransform row = null;
            for (int n = 0; n < hired.Count; n++)
            {
                var h = hired[n];
                if (n % 2 == 0) row = UiKit.Row("Heroes", _list, cardH, UiKit.WithAlpha(UiKit.Bg, 0f));
                var card = UiKit.Image("Hero", row, UiKit.PanelLight).rectTransform;
                UiKit.Place(card, n % 2 * 0.5f, 0, n % 2 * 0.5f + 0.5f, 1, n % 2 == 0 ? 0 : TileGap / 2, 0, n % 2 == 0 ? TileGap / 2 : 0, 0);
                var name = UiKit.Text("Name", card, Loc.HeroName(h), 11);
                UiKit.Place(name.rectTransform, 0, 1, 1, 1, 6, -18, 4, 0);
                var face = LootArt.Pic("Face", card, LootArt.Crop("hero_" + HeroDef.Get(h).Key, 8, 4, faceW, faceH), px);
                UiKit.PlaceAt(face.rectTransform, 0, 0, 3, 3, faceW * px, faceH * px, 0, 0);
                for (int s = 0; s < 3; s++)
                    TileButton("Slot", card, g.S.GetEquipped(h, (ItemSlot)s), (ItemSlot)s, px, faceW * px + 6 + s * (tile + 3), 3, false);
            }
        }

        /// <summary>The bag: every place it has, filled ones as tiles; ▲ = someone would gain by wearing it.</summary>
        private void Bag(Game g)
        {
            float px = Fit(_list, 8 * 24, ListW - 8 * TileGap), tile = 24 * px;
            int perRow = Mathf.Max(1, (int)((ListW + TileGap) / (tile + TileGap)));
            RectTransform row = null;
            for (int n = 0; n < Balance.InventoryCap; n++)
            {
                if (n % perRow == 0) row = UiKit.Row("Bag", _list, tile + 2, UiKit.WithAlpha(UiKit.Bg, 0f));
                float x = n % perRow * (tile + TileGap) + 2;
                if (n < g.S.Inventory.Count) TileButton("Item", row, g.S.Inventory[n], g.S.Inventory[n].Slot, px, x, 1, true);
                else UiKit.PlaceAt(UiKit.Image("Free", row, UiKit.WithAlpha(UiKit.Bg, 0.55f)).rectTransform, 0, 0, x + px, 1 + px, tile - 2 * px, tile - 2 * px, 0, 0);
            }
        }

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
            if (it.Id == g.S.HeirloomId)
            {
                var mark = LootArt.Pic("HeirloomMark", b.transform, "icon_tab_migrate", LootArt.Snap(b.transform, 1)); // travels with the party
                UiKit.PlaceAt(mark.rectTransform, 0, 0, px, px, mark.rectTransform.sizeDelta.x, mark.rectTransform.sizeDelta.y, 0, 0);
                mark.raycastTarget = false;
            }
            if (inBag && Gain(g, it, BestFor(g, it)) > 0)
            {
                var up = UiKit.Image("Up", b.transform, UiKit.Bg); // a dark corner: the arrow reads on any picture
                UiKit.PlaceAt(up.rectTransform, 1, 0, -px, px, 14, 14, 1, 0);
                var ut = UiKit.Text("T", up.transform, "▲", 11, TextAnchor.MiddleCenter, UiKit.Good);
                UiKit.Place(ut.rectTransform, 0, 0, 1, 1, -2, 0, -2, 0);
            }
            if (it.Id == _flashId) TileFlash.On(b.transform);
            UiKit.Tooltip(b, () => Describe(it, _ui.Game.ForgeMult));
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
            if (it == null || !it.HasKeywords) return;
            var sheen = UiKit.Image("Keyword", parent, Color.white);
            sheen.sprite = SpriteFactory.Get("frame_item_keyword");
            UiKit.PlaceAt(sheen.rectTransform, 0.5f, 0.5f, 0, 0, size, size);
            var badge = LootArt.Pic("Tag", parent, LootArt.TagIcon(KeywordDef.TagOf(it.Keywords[0])), LootArt.Snap(parent, 1));
            UiKit.PlaceAt(badge.rectTransform, 1, 1, 1, 1, badge.rectTransform.sizeDelta.x, badge.rectTransform.sizeDelta.y, 1, 1);
        }

        /// <summary>The whole item in words, keywords included (the hover text).</summary>
        public static string Describe(Item it, double forgeMult)
        {
            var sb = new StringBuilder(Loc.ItemDescription(it, forgeMult));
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
            for (int t = 0; t < KeywordDef.TagCount; t++) if (g.TagCount((KeywordTag)t) > 0) tags.Add((KeywordTag)t);
            tags.Sort((a, b) => g.TagCount(b).CompareTo(g.TagCount(a)));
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
                int n = g.TagCount(tag), tier = g.TagTier(tag);
                var chip = UiKit.Image("TagChip", row, tier > 0 ? UiKit.WithAlpha(UiKit.Good, 0.18f) : UiKit.WithAlpha(UiKit.Bg, 0.5f));
                float w = 24 + 4 + LootArt.Width(Loc.Get(KeywordDef.TagLocKey(tag)) + " " + n, 11) + 6 + 3 * 7 + 6;
                UiKit.PlaceAt(chip.rectTransform, 0, 0.5f, x, 0, w, 22, 0, 0.5f);
                var icon = UiKit.Image("Icon", chip.transform, Color.white);
                icon.sprite = SpriteFactory.Get(LootArt.TagIcon(tag));
                icon.raycastTarget = false;
                float ip = 12 * LootArt.Snap(icon.transform, 1.4f);
                UiKit.PlaceAt(icon.rectTransform, 0, 0.5f, 12, 0, ip, ip);
                var lt = UiKit.Text("Count", chip.transform, Loc.Get(KeywordDef.TagLocKey(tag)) + " " + UiKit.Rich(n.ToString(), UiKit.Accent), 11, TextAnchor.MiddleLeft);
                UiKit.Place(lt.rectTransform, 0, 0, 1, 1, 25, 0, 3 * 7 + 6, 0);
                for (int p = 0; p < 3; p++)
                {
                    var pip = UiKit.Image("Pip", chip.transform, p < tier ? UiKit.Good : UiKit.WithAlpha(UiKit.TextDim, 0.45f));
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
            for (int t = 0; t < KeywordDef.TagCount && !any; t++) any = g.TagCount((KeywordTag)t) > 0;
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
            UiKit.Tooltip(ab.targetGraphic, () => Loc.Get("gear_focus_auto_tip"));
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
                UiKit.Tooltip(b.targetGraphic, () => Loc.F("gear_focus_tip", Loc.Get(KeywordDef.TagLocKey(tag))) + "\n\n" + SynergyTip(_ui.Game, tag));
                x += 24 + 3;
            }
        }

        /// <summary>The detail column with nothing selected: every tag the party has, with its tiers (12-19).</summary>
        public static string BuildSummary(Game g)
        {
            var sb = new StringBuilder();
            for (int t = 0; t < KeywordDef.TagCount; t++)
            {
                if (g.TagCount((KeywordTag)t) == 0) continue;
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append(SynergyTip(g, (KeywordTag)t));
            }
            return sb.Length > 0 ? sb.ToString() : UiKit.Rich(Loc.Get("gear_synergy_none"), UiKit.TextDim);
        }

        /// <summary>"Ember 3 — ★ 2: Burns x1.5 / 4: … (1 more) / 6: …"</summary>
        public static string SynergyTip(Game g, KeywordTag tag)
        {
            int n = g.TagCount(tag);
            var sb = new StringBuilder(UiKit.Rich(Loc.Get(KeywordDef.TagLocKey(tag)) + " " + n, UiKit.Accent));
            for (int tier = 1; tier <= 3; tier++)
            {
                int need = Balance.SynergyThresholds[tier - 1];
                string line = KeywordDef.TierText(tag, tier);
                sb.Append('\n').Append(n >= need ? UiKit.Rich("★ " + line, UiKit.Good) : UiKit.Rich("☆ " + line + "  " + Loc.F("gear_synergy_more", need - n), UiKit.TextDim));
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
                UiKit.Rich(Loc.F("item_zone", it.Zone) + (owner >= 0 ? " · " + Loc.F("gear_worn_by", ShortName((HeroClass)owner)) : ""), UiKit.TextDim), 12, TextAnchor.MiddleLeft);
            UiKit.Place(title.rectTransform, 0, 0, 1, 1, tile + 14, 0, 4, 0);

            // numbers, each option with its reroll
            if (it.Slot != ItemSlot.Charm) Words(Loc.F("item_main_" + (int)it.Slot, Math.Round(it.MainPct * g.ForgeMult)));
            double rc = g.RerollCost(it);
            for (int i = 0; i < it.Affixes.Count; i++)
            {
                int ix = i;
                var a = it.Affixes[i];
                bool forged = a.Type == AffixType.DmgPct || a.Type == AffixType.HpPct || a.Type == AffixType.GoldPct;
                var row = UiKit.Row("Affix", _detail, 22, UiKit.WithAlpha(UiKit.Bg, 0.3f));
                var t = UiKit.Text("T", row, Loc.F("affix_" + (int)a.Type, Math.Round(forged ? a.Value * g.ForgeMult : a.Value, 1)), 12);
                UiKit.Place(t.rectTransform, 0, 0, 1, 1, 6, 0, 96, 0);
                var b = UiKit.Button("Reroll", row, Loc.F("gear_reroll", NumberFormat.Short(rc)), () => _ui.Runner.Act(() => g.Reroll(it, ix)), 11);
                UiKit.Place((RectTransform)b.transform, 1, 0, 1, 1, -94, 1, 4, 1);
                OreLabel(b);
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
                for (int i = 0; i < HeroDef.Count; i++)
                {
                    var h = (HeroClass)i;
                    if (!g.S.IsHired(h)) continue;
                    if (n % 2 == 0) row = UiKit.Row("EquipRow", _detail, 26, UiKit.WithAlpha(UiKit.Bg, 0f));
                    double gain = Math.Round(Gain(g, it, i));
                    string by = gain > 0 ? UiKit.Rich("▲" + NumberFormat.Short(gain), UiKit.Good) : gain < 0 ? UiKit.Rich("▼" + NumberFormat.Short(-gain), UiKit.BadText) : UiKit.Rich("=", UiKit.TextDim);
                    var b = UiKit.Button("Equip", row, ShortName(h) + " " + by, () => { _ui.Runner.Act(() => g.Equip(h, it)); Refresh(); }, 12);
                    UiKit.Place((RectTransform)b.transform, n % 2 * 0.5f, 0, n % 2 * 0.5f + 0.5f, 1, n % 2 == 0 ? 4 : 1.5f, 0, n % 2 == 0 ? 1.5f : 4, 0);
                    UiKit.Tooltip(b, () => Loc.F("gear_equip_tip", ShortName(h)) + "\n" + CompareLine(_ui.Game, it, (int)h));
                    n++;
                }
            }

            // upkeep
            if (it.Zone < g.S.Zone)
                OreLabel(Wide("Refit", Loc.F("gear_refit", g.S.Zone, NumberFormat.Short(g.RefitCost(it))), () => _ui.Runner.Act(() => g.Refit(it)), UiKit.Hex("4e6a8f"),
                    () => Loc.F("gear_refit_tip", it.Zone, _ui.Game.S.Zone) + (it.Heirloom ? "\n" + Loc.Get("gear_refit_heirloom") : ""), g.CanRefit(it)));
            if (HeirloomKnown(g))
            {
                bool on = g.S.HeirloomId == it.Id;
                Wide("Heirloom", Loc.Get(on ? "gear_heirloom_on" : "gear_heirloom_set"), () => { g.SetHeirloom(on ? null : it); Refresh(); }, on ? UiKit.Hex("5f8a43") : UiKit.BtnColor, () =>
                {
                    var now = _ui.Game.Heirloom;
                    return Loc.Get("gear_heirloom_tip") + (now != null && now != it ? "\n" + Loc.F("gear_heirloom_now", BaseName(now)) : "");
                });
            }
            if (owner < 0) Wide("Salvage", Loc.F("salvage", NumberFormat.Short(ItemGen.SalvageValue(it))), () => _ui.Runner.Act(() => g.SalvageFromInventory(it)), UiKit.Hex("7a4a4a"), null);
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

        /// <summary>Power (the auto-equip's own score, about "% stronger") hero <paramref name="hero"/> would gain by wearing the item.</summary>
        public static double Gain(Game g, Item it, int hero)
        {
            if (hero < 0) return 0;
            var h = (HeroClass)hero;
            var cur = g.S.GetEquipped(h, it.Slot);
            return g.EquipScore(it, h) - (cur == null ? 0 : g.EquipScore(cur, h));
        }

        /// <summary>The hero this item helps most (as auto-equip sees it), or -1 if nobody is hired.</summary>
        public static int BestFor(Game g, Item it)
        {
            int best = -1; double most = double.NegativeInfinity;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                if (!g.S.IsHired((HeroClass)i)) continue;
                double d = Gain(g, it, i);
                if (d > most) { most = d; best = i; }
            }
            return best;
        }

        public static string CompareLine(Game g, Item it) { return CompareLine(g, it, BestFor(g, it)); }

        /// <summary>"vs Pip's Sling: Damage ▲12%  Crit ▼2%" — what changes if that hero swaps this in.</summary>
        public static string CompareLine(Game g, Item it, int hero)
        {
            if (hero < 0) return "";
            var h = (HeroClass)hero;
            var cur = g.S.GetEquipped(h, it.Slot);
            var a = Stats(it, g.ForgeMult);
            var b = Stats(cur, g.ForgeMult);
            var parts = new List<string>();
            for (int k = 0; k < a.Length; k++)
            {
                double d = Math.Round(a[k] - b[k], 1);
                if (Math.Abs(d) < 0.05) continue;
                string unit = k == (int)AffixType.LifeSteal ? "" : "%";
                parts.Add(UiKit.Rich(Loc.Get("cmp_stat_" + k) + (d > 0 ? " ▲" : " ▼") + Math.Abs(d).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + unit, d > 0 ? UiKit.Good : UiKit.BadText));
            }
            if (cur != null && cur.Legendary != LegendaryEffect.None && it.Legendary != cur.Legendary)
                parts.Add(UiKit.Rich(Loc.Get("cmp_lose_legend"), UiKit.BadText));
            if (parts.Count == 0) parts.Add(UiKit.Rich(Loc.Get("cmp_same"), UiKit.TextDim));
            string heroName = ShortName(h);
            string vs = cur == null ? Loc.F("cmp_vs_empty", heroName) : Loc.F("cmp_vs", heroName);
            return UiKit.Rich(vs, UiKit.TextDim) + " " + string.Join("  ", parts);
        }

        // ------------------------------------------------------------------ events

        /// <summary>The thing that just changed lights up: a new piece on a hero, a refitted item, a rerolled option, the heirloom back.</summary>
        public void OnGameEvent(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.ItemEquipped:
                case GameEventType.ItemRefit:
                case GameEventType.ItemRerolled:
                case GameEventType.HeirloomReturned:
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
