using System;
using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// What a migration takes along, as pictures (12-26: gear stays through migrations): "comes along", the stash and the ore
    /// on the left, every piece the party wears as tiles on the right. On the migrate page and in the question before leaving.
    /// </summary>
    public sealed class KeepsStrip
    {
        public const float Height = 64f;
        private const float LabelW = 64f, Gap = 2f;

        private readonly RectTransform _box;
        private readonly bool _parchment;
        private string _drawn;

        public KeepsStrip(RectTransform box, bool parchment) { _box = box; _parchment = parchment; }

        /// <summary>Gear of every open seat, the best first: worn, or waiting for its hero.</summary>
        public static List<Item> Worn(Game g)
        {
            var l = new List<Item>();
            for (int i = 0; i < g.PartySlots; i++)
                for (int k = 0; k < 3; k++) { var it = g.SlotEquipped(i, (ItemSlot)k); if (it != null) l.Add(it); }
            l.Sort((a, b) => a.Rarity != b.Rarity ? b.Rarity.CompareTo(a.Rarity) : a.HasKeywords != b.HasKeywords ? b.HasKeywords.CompareTo(a.HasKeywords) : a.Id.CompareTo(b.Id));
            return l;
        }

        public void Refresh(Game g, float width = 0)
        {
            float w = width > 0 ? width : _box.rect.width;
            var worn = Worn(g);
            var sb = new System.Text.StringBuilder().Append((int)w).Append('/').Append(g.S.Inventory.Count).Append('/').Append(g.MigrationOre());
            foreach (var it in worn) sb.Append(',').Append(it.Id);
            string now = sb.ToString();
            if (w < 1 || now == _drawn) return;
            _drawn = now;
            UiKit.Clear(_box);

            Color title = _parchment ? UiKit.InkText : UiKit.Accent, dim = _parchment ? LootArt.InkDim : UiKit.TextDim, good = _parchment ? LootArt.InkGood : UiKit.Good;
            double ore = g.MigrationOre();
            Line(Loc.Get("migrate_along"), 0, title, 0);
            Line(Loc.F("migrate_stash", g.S.Inventory.Count), 1, dim, 0);
            if (ore > 0)
            {
                var ic = LootArt.Pic("Ore", _box, "icon_ore", LootArt.Snap(_box, 1));
                UiKit.PlaceAt(ic.rectTransform, 0, 1, 6, -(4 + 2 * 18 + 9), ic.rectTransform.sizeDelta.x, ic.rectTransform.sizeDelta.y, 0, 0.5f);
                Line("+" + NumberFormat.Short(ore), 2, good, ic.rectTransform.sizeDelta.x + 3);
            }

            float room = w - LabelW - 8; // inside the well
            var well = UiKit.Image("Worn", _box, _parchment ? UiKit.Bg : UiKit.WithAlpha(UiKit.Bg, 0.55f));
            UiKit.Place(well.rectTransform, 0, 0, 1, 1, LabelW + 4, 0, 4, 0);
            if (worn.Count == 0)
            {
                var none = UiKit.Text("None", well.transform, Loc.Get("migrate_keeps"), 11, TextAnchor.MiddleLeft, UiKit.TextDim);
                UiKit.Place(none.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
                return;
            }
            // two lines of tiles at whole screen pixels, as big as the box takes
            int perRow = Mathf.Max(6, (worn.Count + 1) / 2);
            float px = LootArt.FitScale(_box, 24, 24, (room - 1) / perRow, (Height - 3 * Gap) / 2), tile = 24 * px;
            float gapX = Mathf.Clamp((room - 1 - perRow * tile) / perRow, 0, Gap);
            int rows = (worn.Count + perRow - 1) / perRow;
            float top = (Height - rows * tile - (rows - 1) * Gap) / 2;
            for (int n = 0; n < worn.Count; n++)
            {
                var it = worn[n];
                var spot = UiKit.Image("Kept", well.transform, UiKit.WithAlpha(UiKit.Bg, 0.55f), true);
                UiKit.PlaceAt(spot.rectTransform, 0, 1, 1 + gapX / 2 + n % perRow * (tile + gapX), -(top + n / perRow * (tile + Gap)), tile, tile, 0, 1);
                GearTab.Tile(spot.transform, it, it.Slot, px);
                UiKit.Tooltip(spot, () => GearTab.Describe(it, g.ForgeMult));
            }
        }

        private void Line(string text, int n, Color color, float indent)
        {
            var t = UiKit.Text("Line" + n, _box, text, 11, TextAnchor.MiddleLeft, color);
            UiKit.PlaceAt(t.rectTransform, 0, 1, 6 + indent, -(4 + n * 18), LabelW - 4 - indent, 18, 0, 1);
            GearTab.OneLine(t, LabelW - 5 - indent, 11, text);
            if (n != 2) return;
            t.raycastTarget = true;
            UiKit.Tooltip(t, () => Loc.Get("migrate_ore_tip"));
        }

        private static RectTransform Child(Transform t, string name)
        {
            for (int i = 0; i < t.childCount; i++) if (t.GetChild(i).gameObject.name == name) return t.GetChild(i) as RectTransform;
            return null;
        }

        /// <summary>Puts the strip into the pop-up that was just opened: under the words, the box a little taller.</summary>
        public static void AddToPopup(UiRoot ui)
        {
            var layer = ui.PopupLayer;
            if (layer == null || layer.childCount == 0) return;
            var box = Child(layer.GetChild(layer.childCount - 1), "Box");
            var body = box != null ? Child(box, "Body") : null;
            if (body == null) return;
            const float grow = 48, Wide = 356; // the box has some air under five lines of words already
            box.sizeDelta = new Vector2(box.sizeDelta.x, box.sizeDelta.y + grow);
            body.offsetMin = new Vector2(body.offsetMin.x, body.offsetMin.y + Height + 8); // above the strip
            var row = UiKit.Rect("Keeps", box);
            UiKit.PlaceAt(row, 0.5f, 0, 0, 50, Wide, Height, 0.5f, 0);
            new KeepsStrip(row, box.GetComponent<Image>().sprite != null).Refresh(ui.Game, Wide);
        }
    }
}
