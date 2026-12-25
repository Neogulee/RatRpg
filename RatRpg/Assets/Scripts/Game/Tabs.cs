using System;
using System.Collections.Generic;
using System.Text;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // ======================================================================== Gear

    public sealed class GearTab : ITab
    {
        private UiRoot _ui;
        private RectTransform _list;
        private Text _detail;
        private RectTransform _actions;
        private string _signature;
        private Item _selected;
        private bool _selectedInStash;

        private RectTransform _area, _scroll, _detailBg;
        private bool _side;
        private readonly List<RectTransform> _actionRts = new List<RectTransform>();
        private float _laidW = -1;
        private const float SideW = 250f;

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _area = area;
            ScrollRect sr;
            _list = UiKit.ScrollList("List", area, out sr, 2);
            _scroll = (RectTransform)sr.transform;
            var detailBg = UiKit.Image("Detail", area, UiKit.PanelLight);
            _detailBg = detailBg.rectTransform;
            _detail = UiKit.Text("Text", detailBg.transform, "", 11, TextAnchor.UpperLeft);
            UiKit.Place(_detail.rectTransform, 0, 0, 1, 1, 6, 28, 6, 4);
            _actions = UiKit.Rect("Actions", detailBg.transform);
            UiKit.Place(_actions, 0, 0, 1, 0, 4, 3, 4, -25);
            Layout();
        }

        /// <summary>A wide menu (R4b) puts the item details in a column on the right, full height; a narrow one under the list.</summary>
        private void Layout()
        {
            float w = _area.rect.width;
            _laidW = w;
            _side = w >= 600;
            if (_side)
            {
                UiKit.Place(_scroll, 0, 0, 1, 1, 0, 0, SideW + 6, 0);
                UiKit.Place(_detailBg, 1, 0, 1, 1, -SideW, 0, 0, 0);
                UiKit.SetFontSize(_detail, 12);
            }
            else
            {
                UiKit.Place(_scroll, 0, 0, 1, 1, 0, 98, 0, 0);
                UiKit.Place(_detailBg, 0, 0, 1, 0, 0, 0, 0, -94);
                UiKit.SetFontSize(_detail, 11);
            }
        }

        private string Signature()
        {
            var sb = new StringBuilder();
            foreach (var it in _ui.Game.S.Equipped) sb.Append(it == null ? 0 : it.Id).Append(',');
            sb.Append('|');
            foreach (var it in _ui.Game.S.Inventory) sb.Append(it.Id).Append(',');
            sb.Append('f').Append(_ui.Game.S.FocusTag).Append(_ui.Game.S.ChestsOpened > 0 ? 'c' : '-');
            for (int i = 0; i < HeroDef.Count; i++) sb.Append(_ui.Game.S.IsHired((HeroClass)i) ? 'h' : '-');
            return sb.ToString();
        }

        public void Refresh()
        {
            if (Mathf.Abs(_area.rect.width - _laidW) > 0.5f) { Layout(); ArrangeActions(); }
            var sig = Signature();
            if (sig != _signature)
            {
                _signature = sig;
                RebuildList();
                ShowDetail();
            }
        }

        private void RebuildList()
        {
            UiKit.Clear(_list);
            var g = _ui.Game;
            SynergyStrip(g);
            FocusRow(g);
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!g.S.IsHired(h)) continue;
                var row = UiKit.Row("Hero", _list, 42, UiKit.PanelLight);
                var name = UiKit.Text("Name", row, Loc.HeroName(h), 11);
                UiKit.Place(name.rectTransform, 0, 0, 0.25f, 1, 6, 0, 0, 0);
                for (int s = 0; s < 3; s++)
                {
                    var it = g.S.GetEquipped(h, (ItemSlot)s);
                    var item = it;
                    // the slot as a tile: rarity frame, the part's icon, keyword sheen and tag badge, the name beside it (12-19)
                    var b = UiKit.Button("Slot", row, "", () => Select(item, false), 10, UiKit.WithAlpha(UiKit.Bg, 0f));
                    UiKit.Place(b.GetComponent<RectTransform>(), 0.25f + s * 0.25f, 0, 0.25f + (s + 1) * 0.25f, 1, 2, 2, 2, 2);
                    Tile(b.transform, it, (ItemSlot)s, 34, 3);
                    var nt = UiKit.Text("ItemName", b.transform, it == null ? UiKit.Rich(Loc.Get("slot_" + s), UiKit.TextDim)
                        : UiKit.Rich(BaseName(it), UiKit.RarityColors[(int)it.Rarity]), 10, TextAnchor.MiddleLeft); // the frame says the rarity
                    UiKit.Place(nt.rectTransform, 0, 0, 1, 1, 34 + 8, 0, 2, 0);
                    nt.horizontalOverflow = HorizontalWrapMode.Wrap;
                    if (it != null) UiKit.Tooltip(b, () => UiKit.Rich(Loc.ItemDescription(item, _ui.Game.ForgeMult), UiKit.TextColor));
                }
            }
            var head = UiKit.Row("StashHead", _list, 18, UiKit.WithAlpha(UiKit.Bg, 0f));
            var ht = UiKit.Text("T", head, Loc.F("inventory", g.S.Inventory.Count, Balance.InventoryCap) + "   " +
                UiKit.Rich(Loc.F("keep_rarity", Loc.Get("rarity_" + g.S.KeepMinRarity)), UiKit.TextDim), 11);
            UiKit.Place(ht.rectTransform, 0, 0, 1, 1, 6, 0, 0, 0);
            foreach (var it in g.S.Inventory)
            {
                var item = it;
                var row = UiKit.Row("Item", _list, 26, UiKit.Panel);
                var b = UiKit.Button("Item", row, UiKit.Rich(Loc.ItemName(it), UiKit.RarityColors[(int)it.Rarity]) + "  " +
                    UiKit.Rich(Loc.F("item_zone", it.Zone), UiKit.TextDim), () => Select(item, true), 11);
                UiKit.Place(b.GetComponent<RectTransform>(), 0, 0, 1, 1);
                var lab = UiKit.Label(b);
                lab.alignment = TextAnchor.MiddleLeft;
                UiKit.Place(lab.rectTransform, 0, 0, 1, 1, 30, 0, 4, 0);
                Tile(b.transform, it, it.Slot, 22, 2);
            }
        }

        /// <summary>The item's name without its rarity word ("약초 지팡이"): the tile's frame colour already says the rarity.</summary>
        public static string BaseName(Item it)
        {
            var names = Loc.Get("wname_" + (int)it.Slot).Split('|');
            return names[it.NameSeed % names.Length];
        }

        /// <summary>
        /// An item tile at the left of <paramref name="parent"/>, vertically centred: the rarity frame (C's frame_item_N),
        /// the slot's icon inside, a gold sheen if it has keywords and the badge of its first keyword's tag. Empty = a dim frame.
        /// </summary>
        public static void Tile(Transform parent, Item it, ItemSlot slot, float size, float left)
        {
            var frame = UiKit.Image("Tile", parent, it == null ? new Color(1, 1, 1, 0.35f) : Color.white);
            frame.raycastTarget = false;
            frame.sprite = SpriteFactory.Get("frame_item_" + (it == null ? 0 : (int)it.Rarity));
            UiKit.PlaceAt(frame.rectTransform, 0, 0.5f, left, 0, size, size, 0, 0.5f);
            var icon = UiKit.Image("Part", frame.transform, it == null ? new Color(1, 1, 1, 0.4f) : Color.white);
            icon.raycastTarget = false;
            icon.sprite = SpriteFactory.Get(it != null ? LootArt.ItemIcon(it) : LootArt.SlotIcon(slot) + "_24"); // the item's own picture; an empty slot shows the part
            UiKit.Place(icon.rectTransform, 0, 0, 1, 1, size * 0.17f, size * 0.17f, size * 0.17f, size * 0.17f);
            if (it == null || !it.HasKeywords) return;
            var sheen = UiKit.Image("Keyword", frame.transform, Color.white);
            sheen.raycastTarget = false;
            sheen.sprite = SpriteFactory.Get("frame_item_keyword");
            UiKit.Place(sheen.rectTransform, 0, 0, 1, 1);
            var badge = UiKit.Image("Tag", frame.transform, Color.white);
            badge.raycastTarget = false;
            badge.sprite = SpriteFactory.Get(LootArt.TagIcon(KeywordDef.TagOf(it.Keywords[0])));
            float bs = Mathf.Round(size * 0.45f);
            UiKit.PlaceAt(badge.rectTransform, 1, 1, 3, 3, bs, bs, 1, 1);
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
                UiKit.PlaceAt(icon.rectTransform, 0, 0.5f, 3, 0, 18, 18, 0, 0.5f);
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
                UiKit.PlaceAt(icon.rectTransform, 0.5f, 0.5f, 0, 0, 18, 18, 0.5f, 0.5f);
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

        private void Select(Item it, bool inStash)
        {
            _selected = it;
            _selectedInStash = inStash;
            ShowDetail();
        }

        private void ShowDetail()
        {
            var g = _ui.Game;
            UiKit.Clear(_actions);
            _actionRts.Clear();
            if (_selected == null || (_selectedInStash && !g.S.Inventory.Contains(_selected)))
            {
                _selected = null;
                UiKit.SetText(_detail, BuildSummary(g)); // nothing picked: the party's build (what each tag does, what is next)
                return;
            }
            string desc = UiKit.Rich(Loc.ItemDescription(_selected, g.ForgeMult), UiKit.TextColor);
            if (_selectedInStash) desc += "\n" + CompareLine(g, _selected);
            UiKit.SetText(_detail, desc);
            if (!_selectedInStash) return;
            var it = _selected;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!g.S.IsHired(h)) continue;
                var cur = g.S.GetEquipped(h, it.Slot);
                double delta = it.Score(h) - (cur == null ? 0 : cur.Score(h));
                string arrow = delta >= 0 ? UiKit.Rich("▲", UiKit.Good) : UiKit.Rich("▼", UiKit.BadText);
                string shortName = Loc.HeroName(h).Split(' ')[Loc.HeroName(h).Split(' ').Length - 1];
                _actionRts.Add(UiKit.Button("Equip", _actions, arrow + shortName, () => { _ui.Runner.Act(() => g.Equip(h, it)); _selected = null; }, 10).GetComponent<RectTransform>());
            }
            _actionRts.Add(UiKit.Button("Salvage", _actions, Loc.F("salvage", ItemGen.SalvageValue(it)), () => { _ui.Runner.Act(() => g.SalvageFromInventory(it)); _selected = null; }, 10, UiKit.Hex("7a4a4a")).GetComponent<RectTransform>());
            ArrangeActions();
        }

        /// <summary>Side column: equip buttons two to a row, salvage across the bottom; under the list: one row.</summary>
        private void ArrangeActions()
        {
            int n = _actionRts.Count;
            if (!_side || n == 0)
            {
                UiKit.Place(_actions, 0, 0, 1, 0, 4, 3, 4, -25);
                UiKit.Place(_detail.rectTransform, 0, 0, 1, 1, 6, 28, 6, 4);
                for (int i = 0; i < n; i++) UiKit.Place(_actionRts[i], i / (float)n, 0, (i + 1) / (float)n, 1, i == 0 ? 0 : 1.5f, 0, i == n - 1 ? 0 : 1.5f, 0); // one row
                return;
            }
            int equips = n - 1, rows = (equips + 1) / 2 + 1;
            float rh = 26;
            UiKit.Place(_actions, 0, 0, 1, 0, 4, 4, 4, -(rows * rh));
            UiKit.Place(_detail.rectTransform, 0, 0, 1, 1, 6, rows * rh + 8, 6, 4);
            for (int i = 0; i < n; i++)
            {
                var rt = _actionRts[i];
                if (i == n - 1) UiKit.Place(rt, 0, 0, 1, 0, 0, 0, 0, -(rh - 3));
                else
                {
                    int r = rows - 1 - i / 2, c = i % 2;
                    UiKit.Place(rt, c * 0.5f, 0, c * 0.5f + 0.5f, 0, c == 0 ? 0 : 1.5f, r * rh, c == 0 ? 1.5f : 0, -(r * rh + rh - 3));
                }
            }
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

        /// <summary>The hero this item helps most (same score as the equip arrows), or -1 if nobody is hired.</summary>
        public static int BestFor(Game g, Item it)
        {
            int best = -1; double bestDelta = double.NegativeInfinity;
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                if (!g.S.IsHired(h)) continue;
                var cur = g.S.GetEquipped(h, it.Slot);
                double d = it.Score(h) - (cur == null ? 0 : cur.Score(h));
                if (d > bestDelta) { bestDelta = d; best = i; }
            }
            return best;
        }

        /// <summary>"vs Pip's Sling: Damage ▲12%  Crit ▼2%" — what changes if the best-fit hero swaps this in.</summary>
        public static string CompareLine(Game g, Item it)
        {
            int hero = BestFor(g, it);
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
            string heroName = Loc.HeroName(h).Split(' ')[Loc.HeroName(h).Split(' ').Length - 1];
            string vs = cur == null ? Loc.F("cmp_vs_empty", heroName) : Loc.F("cmp_vs", heroName);
            return UiKit.Rich(vs, UiKit.TextDim) + " " + string.Join("  ", parts);
        }

        public void OnGameEvent(GameEvent e) { }
    }

    // ======================================================================== Migrate (prestige + talents)

    public sealed class MigrateTab : ITab
    {
        private UiRoot _ui;
        private Text _info;
        private Button _migrate;
        private Button _autoMigrate, _autoTalents;
        private readonly Text[] _tText = new Text[Enums.TalentCount];
        private readonly Text[] _tradText = new Text[3];
        private readonly Button[,] _tradBtn = new Button[3, 2];
        private readonly Button[] _tBtn = new Button[Enums.TalentCount];

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            ScrollRect sr;
            var list = UiKit.ScrollList("List", area, out sr);
            UiKit.Place((RectTransform)sr.transform, 0, 0, 1, 1);

            var top = UiKit.Row("Top", list, 136, UiKit.PanelLight); // the big button on the left, the two switches stacked beside it
            _info = UiKit.Text("Info", top, "", 11, TextAnchor.UpperLeft);
            UiKit.Place(_info.rectTransform, 0, 0, 1, 1, 8, 72, 8, 4);
            _migrate = UiKit.Button("Migrate", top, "", AskMigrate, 13, UiKit.Hex("8a6a2e"));
            UiKit.Place(_migrate.GetComponent<RectTransform>(), 0, 0, 0.62f, 0, 8, 5, 4, -68);
            _autoMigrate = UiKit.Button("AutoMigrate", top, "", () => _ui.Game.S.AutoMigrate = !_ui.Game.S.AutoMigrate, 10);
            UiKit.Place(_autoMigrate.GetComponent<RectTransform>(), 0.62f, 0, 1, 0, 4, 38, 8, -68);
            _autoTalents = UiKit.Button("AutoTalents", top, "", () => _ui.Game.S.AutoTalents = !_ui.Game.S.AutoTalents, 10);
            UiKit.Place(_autoTalents.GetComponent<RectTransform>(), 0.62f, 0, 1, 0, 4, 5, 8, -35);

            var th = UiKit.Row("TradHead", list, 18, UiKit.WithAlpha(UiKit.Bg, 0f));
            var tht = UiKit.Text("T", th, Loc.Get("trad_title"), 11, TextAnchor.MiddleLeft, UiKit.Accent);
            UiKit.Place(tht.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
            for (int tier = 0; tier < 3; tier++)
            {
                int tt = tier;
                var row = UiKit.Row("Tradition", list, 40, UiKit.PanelLight);
                _tradText[tier] = UiKit.Text("Lock", row, "", 11, TextAnchor.MiddleCenter, UiKit.TextDim);
                UiKit.Place(_tradText[tier].rectTransform, 0, 0, 1, 1);
                for (int c = 0; c < 2; c++)
                {
                    int cc = c;
                    var b = UiKit.Button("Choice", row, "", () => AskTradition(tt, cc), 10);
                    UiKit.Place(b.GetComponent<RectTransform>(), c * 0.5f, 0, c * 0.5f + 0.5f, 1, 3, 3, 3, 3);
                    _tradBtn[tier, c] = b;
                    UiKit.Tooltip(b, () => Tips.Tradition(_ui.Game, tt, cc));
                }
            }

            var hint = UiKit.Row("Hint", list, 20, UiKit.WithAlpha(UiKit.Bg, 0f));
            var ht = UiKit.Text("T", hint, Loc.Get("talent_hint"), 10, TextAnchor.MiddleLeft, UiKit.TextDim);
            UiKit.Place(ht.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);

            for (int i = 0; i < Enums.TalentCount; i++)
            {
                int t = i;
                var row = UiKit.Row("Talent", list, 36, UiKit.PanelLight);
                _tText[i] = UiKit.Text("T", row, "", 11, TextAnchor.MiddleLeft);
                UiKit.Place(_tText[i].rectTransform, 0, 0, 1, 1, 8, 0, 112, 0);
                _tBtn[i] = UiKit.Button("Buy", row, "", () => _ui.Runner.Act(() => _ui.Game.BuyTalent((TalentType)t)), 11);
                UiKit.Tooltip(_tBtn[i], () => Tips.Talent(_ui.Game, (TalentType)t));
                UiKit.PlaceAt(_tBtn[i].GetComponent<RectTransform>(), 1, 0.5f, -6, 0, 100, 28, 1, 0.5f);
            }
        }

        private void AskTradition(int tier, int choice)
        {
            var g = _ui.Game;
            if (!g.CanChooseTradition(tier)) return;
            string key = "trad_" + tier + "_" + choice;
            _ui.ShowPopup(Loc.Get("trad_title"), Loc.Get(key) + "\n" + Loc.Get("trad" + "d_" + tier + "_" + choice), Loc.Get("ok"), () => g.ChooseTradition(tier, choice), Loc.Get("cancel"), null);
        }

        private void AskMigrate()
        {
            var g = _ui.Game;
            if (!g.CanPrestige()) return;
            double before = Game.AcornDamageMult(g.S.Acorns), after = Game.AcornDamageMult(g.S.Acorns + g.PendingAcorns());
            _ui.ShowPopup(Loc.Get("migrate_title"), Loc.F("migrate_confirm", NumberFormat.Short(g.PendingAcorns()))
                + "\n" + UiKit.Rich(Loc.F("migrate_gain", NumberFormat.Short(before), NumberFormat.Short(after), NumberFormat.Short(after / before)), UiKit.Good)
                + "\n\n" + Loc.Get("migrate_desc"),
                Loc.Get("ok"), () => g.Prestige(), Loc.Get("cancel"), null);
        }

        public void Refresh()
        {
            var g = _ui.Game;
            double pending = g.PendingAcorns();
            var sb = new StringBuilder();
            sb.Append(UiKit.Rich(Loc.Get("migrate_title"), UiKit.Accent)).Append('\n');
            double mult = 1 + Balance.AcornDmgBonus * g.S.Acorns;
            sb.Append(Loc.F("acorn_bonus", Math.Round(Balance.AcornDmgBonus * 100), NumberFormat.Short(mult))).Append('\n');
            if (g.S.Relics > 0) sb.Append(UiKit.Rich(Loc.F("relic_line", g.S.Relics, NumberFormat.Short(g.RelicPower)), UiKit.RarityColors[4])).Append('\n');
            if (g.S.MaxZone < Balance.PrestigeMinZone) sb.Append(UiKit.Rich(Loc.F("migrate_need", Balance.PrestigeMinZone), UiKit.TextDim));
            else if (pending >= 1)
                // same rule the auto-migrate uses: past the run's peak acorn efficiency, or stalled
                if (AutoPlayer.ShouldPrestige(g, g.SecondsSinceProgress)) sb.Append(UiKit.Rich(Loc.Get("migrate_advice_good"), UiKit.Good));
                else if (pending >= g.S.Acorns + 1) sb.Append(UiKit.Rich(Loc.Get("migrate_advice_ok"), UiKit.Accent));
                else sb.Append(UiKit.Rich(Loc.Get("migrate_advice_wait"), UiKit.TextDim));
            UiKit.SetText(_info, sb.ToString());
            UiKit.SetButton(_migrate, Loc.F("migrate_btn", NumberFormat.Short(pending)), pending >= 1);
            bool amUnlocked = g.AutoMigrateUnlocked;
            UiKit.SetButton(_autoMigrate, amUnlocked ? Loc.F("auto_migrate", Loc.Get(g.S.AutoMigrate ? "on" : "off")) : Loc.F("auto_migrate_locked", Balance.AutoMigrateUnlockPrestiges), amUnlocked);
            bool asUnlocked = g.AutoSpendUnlocked;
            UiKit.SetButton(_autoTalents, asUnlocked ? Loc.F("auto_talents", Loc.Get(g.S.AutoTalents ? "on" : "off")) : Loc.F("auto_talents_locked", Balance.AutoSpendUnlockPrestiges), asUnlocked);
            _autoTalents.GetComponent<Image>().color = g.AutoTalentsOn ? UiKit.Hex("6a8f4e") : UiKit.BtnColor;
            _autoMigrate.GetComponent<Image>().color = amUnlocked && g.S.AutoMigrate ? UiKit.Hex("6a8f4e") : UiKit.BtnColor;

            for (int tier = 0; tier < 3; tier++)
            {
                bool unlocked = g.TraditionUnlocked(tier);
                int chosen = g.S.Traditions[tier];
                UiKit.SetText(_tradText[tier], unlocked ? "" : Loc.F("trad_locked", Balance.TraditionUnlockPrestiges[tier]));
                for (int c = 0; c < 2; c++)
                {
                    var b = _tradBtn[tier, c];
                    if (b.gameObject.activeSelf != unlocked) b.gameObject.SetActive(unlocked);
                    if (!unlocked) continue;
                    string label = Loc.Get("trad_" + tier + "_" + c) + "\n" + UiKit.Rich(Loc.Get("tradd_" + tier + "_" + c), UiKit.TextDim);
                    UiKit.SetButton(b, label, chosen < 0);
                    b.GetComponent<Image>().color = chosen == c ? UiKit.Hex("6a8f4e") : chosen >= 0 ? UiKit.BtnOffColor : UiKit.BtnColor;
                }
            }

            for (int i = 0; i < Enums.TalentCount; i++)
            {
                var t = (TalentType)i;
                int lv = g.S.Talents[i];
                string desc = t == TalentType.HeadStart
                    ? Loc.F("talentdesc_4", g.HeadStartStages(lv))
                    : Loc.Get("talentdesc_" + i);
                if (t == TalentType.SharpTeeth) desc += VillageTab.NextGain(Balance.TalentDmgPerLevel, lv);
                else if (t == TalentType.GoldenWhiskers) desc += VillageTab.NextGain(Balance.TalentGoldPerLevel, lv);
                else if (t == TalentType.ThickFur) desc += VillageTab.NextGain(Balance.TalentHpPerLevel, lv);
                UiKit.SetText(_tText[i], Loc.Get("talent_" + i) + " " + UiKit.Rich(Loc.F("level", lv), UiKit.Accent) + "\n" + UiKit.Rich(desc, UiKit.TextDim));
                bool maxed = lv >= Enums.TalentMaxLevel[i];
                UiKit.SetButton(_tBtn[i], maxed ? Loc.Get("talent_max") : Loc.F("talent_buy", NumberFormat.Short(Game.TalentCost(t, lv))), !maxed && g.CanBuyTalent(t));
            }
        }

        public void OnGameEvent(GameEvent e) { }
    }

    // ======================================================================== Records

    public sealed class RecordsTab : ITab
    {
        private UiRoot _ui;
        private Text _stats;
        private Text _recTitle, _recLeft, _recRight;
        private RectTransform _list;
        private int _achCount = -1;
        private const int FixedRows = 2; // stats + personal records survive the list rebuild

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            ScrollRect sr;
            _list = UiKit.ScrollList("List", area, out sr, 1);
            UiKit.Place((RectTransform)sr.transform, 0, 0, 1, 1);
            var top = UiKit.Row("Stats", _list, 84, UiKit.PanelLight);
            _stats = UiKit.Text("T", top, "", 11, TextAnchor.UpperLeft);
            UiKit.Place(_stats.rectTransform, 0, 0, 1, 1, 8, 4, 8, 4);
            // personal records: something to beat after a restart. Two columns so it fits the compact window too
            var rec = UiKit.Row("Records", _list, 50, UiKit.Panel); // two lines of the 12px pixel font [cross:B1]
            _recTitle = UiKit.Text("Title", rec, "", 11, TextAnchor.UpperLeft, UiKit.Accent);
            UiKit.Place(_recTitle.rectTransform, 0, 1, 1, 1, 8, -17, 8, 3);
            _recLeft = UiKit.Text("L", rec, "", 11, TextAnchor.UpperLeft);
            UiKit.Place(_recLeft.rectTransform, 0, 0, 0.5f, 1, 8, 2, 4, 17);
            _recRight = UiKit.Text("R", rec, "", 11, TextAnchor.UpperLeft);
            UiKit.Place(_recRight.rectTransform, 0.5f, 0, 1, 1, 4, 2, 8, 17);
        }

        /// <summary>"—" until there is something to show, so an empty record reads as a goal, not a zero.</summary>
        private static string RecordLine(string key, bool has, string value)
        {
            return Loc.Get(key) + ": " + (has ? value : UiKit.Rich(Loc.Get("rec_none"), UiKit.TextDim));
        }

        public void Refresh()
        {
            var g = _ui.Game;
            var s = g.S;
            var sb = new StringBuilder();
            sb.Append(Loc.Get("stat_playtime")).Append(": ").Append(NumberFormat.Duration(s.PlayTime)).Append("    ");
            sb.Append(Loc.Get("stat_best")).Append(": ").Append(Game.ZoneOf(s.BestStageEver)).Append('\n');
            sb.Append(Loc.Get("stat_kills")).Append(": ").Append(NumberFormat.Short(s.TotalKills)).Append("    ");
            sb.Append(Loc.Get("stat_bosses")).Append(": ").Append(NumberFormat.Short(s.BossKills)).Append('\n');
            sb.Append(Loc.Get("stat_prestiges")).Append(": ").Append(s.Prestiges).Append("    ");
            sb.Append(Loc.Get("stat_legends")).Append(": ").Append(s.LegendariesFound).Append("  (")
              .Append(Loc.F("stat_legcodex", s.LegendaryCodexCount(), HeroDef.Count * GameState.LegendaryPowerKinds)).Append(")\n");
            sb.Append(Loc.F("stat_achievements", s.Achievements.Count, AchievementDef.All.Length, Math.Round(Balance.AchievementGoldBonus * 100 * s.Achievements.Count)));
            if (s.PupsRescued > 0) sb.Append("    ").Append(Loc.F("stat_pups", s.PupsRescued));
            if (s.RaresCaught > 0) sb.Append("    ").Append(Loc.F("stat_rares", s.RaresCaught));
            if (s.ElitesSeen != 0) sb.Append("    ").Append(Loc.F("stat_elites", g.ElitesSeenCount, EliteDef.Count));
            UiKit.SetText(_stats, sb.ToString());
            // records survive a data reset (A): the title says how many restarts they span
            UiKit.SetText(_recTitle, Loc.Get("rec_title") + (s.Restarts > 0 ? "  " + UiKit.Rich(Loc.F("rec_restarts", s.Restarts), UiKit.TextDim) : ""));
            UiKit.SetText(_recLeft,
                RecordLine("rec_ending", s.FastestEnding > 0, NumberFormat.Duration(s.FastestEnding)) + "\n" +
                RecordLine("rec_fastest", s.FastestMigration > 0, NumberFormat.Duration(s.FastestMigration)));
            UiKit.SetText(_recRight,
                RecordLine("rec_gain", s.BestMigrationGain > 0, "x" + NumberFormat.Short(s.BestMigrationGain)) + "\n" +
                Loc.Get("rec_lap") + ": " + Loc.Get("rec_lap_" + Math.Max(0, Math.Min(4, s.BestLap))));

            int trophySum = 0; for (int i = 0; i < TrophyDef.Count; i++) trophySum += s.Trophies[i];
            int stamp = s.Achievements.Count + s.Bestiary.Count * 1000 + trophySum * 1000000 + Game.ZoneOf(s.BestStageEver) / BiomeDef.ZonesPerBiome * 100000000;
            if (_achCount == stamp) return;
            _achCount = stamp;
            for (int i = _list.childCount - 1; i >= FixedRows; i--) UnityEngine.Object.Destroy(_list.GetChild(i).gameObject);

            // boss trophies (12-25): five keepsakes, the tier under each; hover for what it does and where the next one waits
            {
                int nt, ntier, nzone;
                g.NextTrophy(out nt, out ntier, out nzone);
                string next = nzone > 0 ? Loc.F("trophy_next", nzone, TrophyBossName(nt, ntier)) : Loc.Get("trophy_all");
                var thead = UiKit.Row("TrophyHead", _list, 18, UiKit.WithAlpha(UiKit.Bg, 0f));
                var tt = UiKit.Text("T", thead, Loc.F("trophy_title", g.TrophyCount, TrophyDef.Count) + "   " + UiKit.Rich(next, UiKit.TextDim), 11, TextAnchor.MiddleLeft, UiKit.Accent);
                UiKit.Place(tt.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
                var trow = UiKit.Row("Trophies", _list, 44, UiKit.Panel);
                for (int i = 0; i < TrophyDef.Count; i++)
                {
                    int tier = s.Trophies[i], idx = i;
                    var ic = UiKit.Icon("Trophy", trow, TrophyDef.IconKey(i), 2);
                    UiKit.PlaceAt(ic.rectTransform, 0, 0, 30 + i * 56, 14, 24, 24, 0.5f, 0);
                    ic.color = tier > 0 ? Color.white : new Color(0, 0, 0, 0.5f);
                    ic.raycastTarget = true;
                    UiKit.Tooltip(ic, () => TrophyTip(_ui.Game, idx));
                    var lbl = UiKit.Text("N", trow, tier > 0 ? TrophyDef.Roman(tier) : Loc.Get("bestiary_unknown"), 9, TextAnchor.LowerCenter, tier > 0 ? UiKit.Accent : UiKit.TextDim);
                    UiKit.PlaceAt(lbl.rectTransform, 0, 0, 30 + i * 56, 0, 56, 12, 0.5f, 0);
                }
            }
            // bestiary: a row of portraits, unknown ones as silhouettes
            var head = UiKit.Row("BestiaryHead", _list, 18, UiKit.WithAlpha(UiKit.Bg, 0f));
            var htxt = UiKit.Text("T", head, Loc.F("bestiary_title", s.Bestiary.Count, BiomeDef.EnemyKindCount, Math.Round(Balance.BestiaryGoldBonus * 100 * s.Bestiary.Count)), 11, TextAnchor.MiddleLeft, UiKit.Accent);
            UiKit.Place(htxt.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
            RectTransform strip = null;
            int n = 0, perRow = BiomeDef.KindsPerBiome; // a row per biome: its regulars, the boss, the golden runaway (12-25)
            foreach (var def in BiomeDef.AllEnemies())
            {
                if (n % perRow == 0) strip = UiKit.Row("Bestiary", _list, 52, UiKit.Panel); // 36px enemies need the room [cross:C]
                double kills;
                bool known = s.Bestiary.TryGetValue(def.Key, out kills);
                var ic = UiKit.Icon("E", strip, "enemy_" + def.SpriteKey, 1); // 36px enemies: 1x keeps the old 2x footprint [cross:C]
                UiKit.PlaceAt(ic.rectTransform, 0, 0, 24 + (n % perRow) * 46, 12, 42, 37, 0.5f, 0); // native size, above the count
                ic.color = known ? Color.white : new Color(0, 0, 0, 0.55f);
                if (known)
                {
                    // hover a known species: its name, kills and a line of lore (unknown ones keep their mystery)
                    ic.raycastTarget = true;
                    var d = def;
                    UiKit.Tooltip(ic, () => Tips.Species(_ui.Game, d));
                }
                var lbl = UiKit.Text("N", strip, known ? NumberFormat.Short(kills) : Loc.Get("bestiary_unknown"), 9, TextAnchor.LowerCenter, UiKit.TextDim);
                UiKit.PlaceAt(lbl.rectTransform, 0, 0, 24 + (n % perRow) * 46, 0, 46, 12, 0.5f, 0);
                n++;
            }
            foreach (var a in AchievementDef.All)
            {
                bool done = s.Achievements.Contains(a.Id);
                var row = UiKit.Row("Ach", _list, 18, done ? UiKit.PanelLight : UiKit.Panel);
                var t = UiKit.Text("T", row, (done ? "★ " : "☆ ") + Loc.AchievementFull(a), 11, TextAnchor.MiddleLeft, done ? UiKit.Accent : UiKit.TextDim);
                UiKit.Place(t.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
            }
        }

        /// <summary>"Ancient Toad Chief": the boss that holds a trophy's tier (later laps wear their lap's name).</summary>
        public static string TrophyBossName(int trophy, int tier)
        {
            string name = Loc.EnemyName(BiomeDef.All[trophy].Boss.Key);
            return tier > 1 ? Loc.F("lap_" + Math.Min(4, tier - 1), name) : name;
        }

        /// <summary>Name and tier, what it does now, and where the next tier waits.</summary>
        public static string TrophyTip(Game g, int trophy)
        {
            int tier = g.TrophyTier(trophy);
            var sb = new StringBuilder(UiKit.Rich(Loc.Get(TrophyDef.LocKey(trophy)) + (tier > 0 ? " " + TrophyDef.Roman(tier) : ""), UiKit.Accent));
            if (tier > 0) sb.Append('\n').Append(Game.TrophyEffectText(trophy, tier));
            else sb.Append('\n').Append(UiKit.Rich(Loc.F("trophy_locked", TrophyDef.ZoneOf(trophy, 1), TrophyBossName(trophy, 1)), UiKit.TextDim));
            if (tier > 0 && tier < TrophyDef.MaxTier && TrophyDef.ZoneOf(trophy, tier + 1) <= Balance.WorldEndZone)
                sb.Append('\n').Append(UiKit.Rich(Loc.F("trophy_better", TrophyDef.ZoneOf(trophy, tier + 1), TrophyDef.Roman(tier + 1), Game.TrophyEffectText(trophy, tier + 1)), UiKit.TextDim));
            return sb.ToString();
        }

        public void OnGameEvent(GameEvent e) { }
    }

    // ======================================================================== Settings

    public sealed class SettingsTab : ITab
    {
        private UiRoot _ui;
        private Button _text, _zoom, _lang, _top, _size, _keep, _vol, _scale, _music, _quiet, _bgMusic, _bgSfx, _frame, _clear, _flash, _autostart, _ambience, _strip, _capture;
        private static readonly int[] StripPercents = { 100, 80, 60, 40 };

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            ScrollRect sr;
            var list = UiKit.ScrollList("List", area, out sr);
            UiKit.Place((RectTransform)sr.transform, 0, 0, 1, 1);
            // grouped with small headings (B4); window options from the platform stream (E1~E6) go under "window"
            Section(list, "set_sec_window");
            _size = Option(list, () => _ui.Runner.WindowPreset = (WindowTools.SizePreset)(((int)_ui.Runner.WindowPreset + 1) % 3));
            _top = Option(list, () => _ui.Runner.AlwaysOnTop = !_ui.Runner.AlwaysOnTop);
            // the platform's window switches (E): frame, see-through, taskbar flash, start with Windows; hints on hover
            _frame = Option(list, () => { _ui.Runner.Borderless = !_ui.Runner.Borderless; _ui.RefreshWindowChrome(); });
            UiKit.Tooltip(_frame, () => Loc.Get("settings_window_frame_hint"));
            _clear = Option(list, () => _ui.Runner.Transparent = !_ui.Runner.Transparent); // rebuilds the UI (this tab too)
            UiKit.Tooltip(_clear, () => Loc.Get("set_transparent_hint"));
            _flash = Option(list, () => _ui.Runner.FlashTaskbar = !_ui.Runner.FlashTaskbar);
            UiKit.Tooltip(_flash, () => Loc.Get("settings_flash_hint"));
            if (WindowTools.SupportsAutoStart)
            {
                _autostart = Option(list, () => WindowTools.AutoStart = !WindowTools.AutoStart);
                UiKit.Tooltip(_autostart, () => Loc.Get("settings_autostart_hint"));
            }
            // 12-25 playtest P4: strip length, next monitor, hide from screen sharing had code (E R3) but no button
            _strip = Option(list, () =>
            {
                int next = StripPercents[(Array.IndexOf(StripPercents, StripPercent()) + 1) % StripPercents.Length];
                int m = Mathf.RoundToInt(Screen.width * (100 - next) / 200f); // centred; drag the strip sideways to move it
                _ui.Runner.SetStripMargins(m, m);
            });
            UiKit.Tooltip(_strip, () => Loc.Get("settings_strip_length_hint"));
            var monitor = Option(list, () => { if (!_ui.Runner.NextMonitor()) _ui.Toast(Loc.Get("settings_one_monitor")); });
            UiKit.SetButton(monitor, Loc.Get("settings_next_monitor"), true);
            if (WindowTools.SupportsCaptureHide)
            {
                _capture = Option(list, () => _ui.Runner.HideFromCapture = !_ui.Runner.HideFromCapture);
                UiKit.Tooltip(_capture, () => Loc.Get("settings_hide_capture_hint"));
            }
            // sound while working in another window (D): same / quieter / off
            _bgMusic = Option(list, () => Music.BackgroundMode = Music.BackgroundMode + 1);
            _bgSfx = Option(list, () => Sfx.BackgroundMode = Sfx.BackgroundMode + 1);
            Section(list, "set_sec_sound");
            _quiet = Option(list, () => UiRoot.QuietToasts = !UiRoot.QuietToasts);
            _vol = Option(list, () => { Sfx.Volume = Sfx.Volume >= 0.95f ? 0f : Sfx.Volume + 0.1f; Sfx.Play("coin"); });
            _music = Option(list, () => Music.Volume = Music.Volume >= 0.95f ? 0f : Music.Volume + 0.1f);
            _ambience = Option(list, () => Ambience.Volume = Ambience.Volume >= 0.95f ? 0f : Ambience.Volume + 0.1f); // playtest 12-23: it could not be turned down
            UiKit.Tooltip(_ambience, () => Loc.Get("set_ambience_hint"));
            Section(list, "set_sec_display");
            _text = Option(list, () => _ui.TextSizeIndex = (_ui.TextSizeIndex + 1) % UiRoot.TextScales.Length); // user 12-18: first in "display"
            UiKit.Tooltip(_text, () => Loc.Get("set_textsize_hint"));
            _lang = Option(list, () => _ui.Runner.SetLanguage(Loc.Lang == "ko" ? "en" : "ko"));
            _scale = Option(list, () => _ui.UiScaleIndex = (_ui.UiScaleIndex + 1) % UiRoot.UiScales.Length);
            _zoom = Option(list, () => BattleView.WorldZoom = BattleView.WorldZoom >= BattleView.MaxZoom ? BattleView.MinZoom : BattleView.WorldZoom + 1);
            UiKit.Tooltip(_zoom, () => Loc.Get("set_worldzoom_hint"));
            Section(list, "set_sec_game");
            _keep = Option(list, () =>
            {
                var s = _ui.Game.S;
                s.KeepMinRarity = s.KeepMinRarity >= (int)Rarity.Legendary ? (int)Rarity.Uncommon : s.KeepMinRarity + 1;
            });
            var help = Option(list, () => ShowHelp(1));
            UiKit.SetButton(help, Loc.Get("set_help"), true);
            help.GetComponent<Image>().color = UiKit.Hex("4e6a8f");
            Section(list, "set_sec_data");
            var export = Option(list, () =>
            {
                GUIUtility.systemCopyBuffer = SaveSystem.Export(_ui.Game);
                _ui.Toast(Loc.Get("save_exported"));
            });
            UiKit.SetButton(export, Loc.Get("set_export"), true);
            var import = Option(list, () =>
            {
                var st = SaveSystem.Import(GUIUtility.systemCopyBuffer);
                if (st == null) { _ui.Toast(UiKit.Rich(Loc.Get("save_import_bad"), UiKit.BadText)); return; }
                _ui.ShowPopup(Loc.Get("set_import"), Loc.F("save_import_confirm", Game.ZoneOf(st.BestStageEver), NumberFormat.Duration(st.PlayTime)),
                    Loc.Get("ok"), () => _ui.Runner.LoadState(st), Loc.Get("cancel"), null);
            });
            UiKit.SetButton(import, Loc.Get("set_import"), true);
            var reset = Option(list, () => _ui.ShowPopup(Loc.Get("set_reset"), Loc.Get("set_reset_confirm"), Loc.Get("ok"), () => _ui.Runner.ResetSave(), Loc.Get("cancel"), null));
            UiKit.SetButton(reset, Loc.Get("set_reset"), true);
            reset.GetComponent<Image>().color = UiKit.Hex("7a4a4a");
            // which build this is, for bug reports (E)
            var ver = UiKit.Row("Version", list, 20, UiKit.WithAlpha(UiKit.Bg, 0f));
            var vt = UiKit.Text("T", ver, Loc.F("set_version", Application.version), 10, TextAnchor.MiddleCenter, UiKit.TextDim);
            UiKit.Place(vt.rectTransform, 0, 0, 1, 1);
        }

        private void ShowHelp(int page)
        {
            bool last = page >= 5;
            _ui.ShowPopup(Loc.Get("help_" + page + "_t"), Loc.Get("help_" + page),
                last ? Loc.Get("ok") : Loc.Get("help_next"), last ? (Action)null : () => ShowHelp(page + 1),
                last ? null : Loc.Get("close"), null);
        }

        /// <summary>The strip's length as the nearest of the offered percents (margins are kept in screen pixels).</summary>
        private int StripPercent()
        {
            float w = Mathf.Max(1, Screen.width);
            float p = 100f * (1f - (_ui.Runner.StripMarginLeft + _ui.Runner.StripMarginRight) / w);
            int best = StripPercents[0];
            foreach (int s in StripPercents) if (Mathf.Abs(s - p) < Mathf.Abs(best - p)) best = s;
            return best;
        }

        private static void Section(RectTransform list, string key)
        {
            var row = UiKit.Row("Section", list, 20, UiKit.WithAlpha(UiKit.Bg, 0f));
            var t = UiKit.Text("T", row, Loc.Get(key), 11, TextAnchor.LowerLeft, UiKit.Accent);
            UiKit.Place(t.rectTransform, 0, 0, 1, 1, 6, 1, 4, 0);
        }

        private Button Option(RectTransform list, Action a)
        {
            var row = UiKit.Row("Opt", list, 32, UiKit.WithAlpha(UiKit.Bg, 0f));
            var b = UiKit.Button("B", row, "", a, 12);
            UiKit.Place(b.GetComponent<RectTransform>(), 0, 0, 1, 1, 4, 2, 4, 2);
            return b;
        }

        public void Refresh()
        {
            UiKit.SetButton(_lang, Loc.Get("set_language"), true);
            string size = _ui.Runner.WindowPreset == WindowTools.SizePreset.Bar ? Loc.Get("size_bar") : _ui.Runner.WindowPreset == WindowTools.SizePreset.Compact ? Loc.Get("size_compact") : Loc.Get("size_fullwidth");
            string OnOff(bool v) { return Loc.Get(v ? "on" : "off"); }
            UiKit.SetButton(_frame, Loc.Get("settings_window_frame") + ": " + OnOff(!_ui.Runner.Borderless), true);
            UiKit.SetButton(_clear, Loc.F("set_transparent", OnOff(_ui.Runner.Transparent)), true); // reread: falls back to off if unsupported
            UiKit.SetButton(_flash, Loc.Get("settings_flash") + ": " + OnOff(_ui.Runner.FlashTaskbar), true);
            if (_autostart != null) UiKit.SetButton(_autostart, Loc.Get("settings_autostart") + ": " + OnOff(WindowTools.AutoStart), true);
            UiKit.SetButton(_size, Loc.F("set_size", size), true);
            UiKit.SetButton(_top, Loc.F("set_ontop", Loc.Get(_ui.Runner.AlwaysOnTop ? "on" : "off")), WindowTools.SupportsAlwaysOnTop);
            UiKit.SetButton(_text, Loc.F("set_textsize", Loc.Get("textsize_" + _ui.TextSizeIndex)), true);
            int uz = UiRoot.UiScales[_ui.UiScaleIndex];
            UiKit.SetButton(_scale, Loc.F("set_uizoom", uz == 0 ? Loc.F("zoom_auto", _ui.UiZoom) : uz + "x"), true);
            UiKit.SetButton(_zoom, Loc.F("set_worldzoom", BattleView.WorldZoom + "x"), true);
            UiKit.SetButton(_vol, Loc.F("set_volume", Mathf.RoundToInt(Sfx.Volume * 10)), true);
            UiKit.SetButton(_music, Loc.F("set_music", Mathf.RoundToInt(Music.Volume * 10)), true);
            UiKit.SetButton(_ambience, Loc.F("set_ambience", Mathf.RoundToInt(Ambience.Volume * 10)), true);
            UiKit.SetButton(_strip, Loc.F("set_strip_length", StripPercent()), true);
            if (_capture != null) UiKit.SetButton(_capture, Loc.Get("settings_hide_capture") + ": " + OnOff(_ui.Runner.HideFromCapture), true);
            UiKit.SetButton(_quiet, Loc.Get(UiRoot.QuietToasts ? "set_toasts_quiet" : "set_toasts_all"), true);
            UiKit.SetButton(_bgMusic, Loc.F("set_bg_music", Loc.Get("bgmode_" + Music.BackgroundMode)), true);
            UiKit.SetButton(_bgSfx, Loc.F("set_bg_sfx", Loc.Get("bgmode_" + Sfx.BackgroundMode)), true);
            UiKit.SetButton(_keep, Loc.F("set_keep", Loc.Get("rarity_" + _ui.Game.S.KeepMinRarity)), true);
        }

        public void OnGameEvent(GameEvent e) { }
    }

    // ======================================================================== Hover help

    /// <summary>Tooltip texts: what the row does not already say (before → after, the hidden cost, what is still missing).</summary>
    public static class Tips
    {
        private static string X(double m) { return "x" + m.ToString(m >= 100 ? "0" : "0.00", System.Globalization.CultureInfo.InvariantCulture); }

        private static string Missing(double have, double cost, string currencyKey)
        {
            string line = Loc.F("tip_cost", NumberFormat.Short(cost), Loc.Get(currencyKey), NumberFormat.Short(have));
            if (have < cost) line += "  " + UiKit.Rich(Loc.F("tip_short", NumberFormat.Short(cost - have)), UiKit.BadText);
            return line;
        }

        public static string Talent(Game g, TalentType t)
        {
            int lv = g.S.Talents[(int)t];
            var sb = new StringBuilder();
            sb.Append(UiKit.Rich(Loc.Get("talent_" + (int)t) + "  " + Loc.F("level", lv) + " → " + Loc.F("level", lv + 1), UiKit.Accent));
            if (lv >= Enums.TalentMaxLevel[(int)t]) return UiKit.Rich(Loc.Get("talent_" + (int)t), UiKit.Accent) + "\n" + Loc.Get("talent_max");
            double cost = Game.TalentCost(t, lv);
            // spent acorns stop counting toward the held-acorn damage bonus: show the net effect, not just the gain
            double acornLoss = Game.AcornDamageMult(Math.Max(0, g.S.Acorns - cost)) / Game.AcornDamageMult(g.S.Acorns);
            double gain = 1;
            string stat = null;
            if (t == TalentType.SharpTeeth) { gain = (1 + Balance.TalentDmgPerLevel * (lv + 1)) / (1 + Balance.TalentDmgPerLevel * lv); stat = "dmg"; }
            else if (t == TalentType.GoldenWhiskers) { gain = (1 + Balance.TalentGoldPerLevel * (lv + 1)) / (1 + Balance.TalentGoldPerLevel * lv); stat = "gold"; }
            else if (t == TalentType.ThickFur) { gain = (1 + Balance.TalentHpPerLevel * (lv + 1)) / (1 + Balance.TalentHpPerLevel * lv); stat = "hp"; }
            if (stat == "dmg")
            {
                double net = gain * acornLoss;
                sb.Append('\n').Append(Loc.F("tip_talent_net", X(gain), X(acornLoss), UiKit.Rich(X(net), net >= 1 ? UiKit.Good : UiKit.BadText)));
            }
            else
            {
                if (stat != null) sb.Append('\n').Append(UiKit.Rich(Loc.F("tip_gain_" + stat, X(gain)), UiKit.Good));
                if (acornLoss < 0.9995) sb.Append('\n').Append(UiKit.Rich(Loc.F("tip_talent_cost", X(acornLoss)), UiKit.BadText));
            }
            sb.Append('\n').Append(Missing(g.S.Acorns, cost, "cur_acorn"));
            return sb.ToString();
        }

        public static string Building(Game g, BuildingType b)
        {
            int lv = g.S.Buildings[(int)b];
            var sb = new StringBuilder();
            sb.Append(UiKit.Rich(Loc.Get("bld_" + (int)b) + "  " + Loc.F("level", lv) + " → " + Loc.F("level", lv + 1), UiKit.Accent)).Append('\n');
            string now, next;
            switch (b)
            {
                case BuildingType.Forge: now = Loc.F("blddesc_0", Math.Round(Balance.ForgePerLevel * lv * 100)); next = Loc.F("blddesc_0", Math.Round(Balance.ForgePerLevel * (lv + 1) * 100)); break;
                case BuildingType.TrainingHall: now = Loc.F("blddesc_1", Math.Round(Balance.TrainingPerLevel * lv * 100)); next = Loc.F("blddesc_1", Math.Round(Balance.TrainingPerLevel * (lv + 1) * 100)); break;
                case BuildingType.Granary:
                    now = Loc.F("blddesc_2", (Balance.BaseOfflineCapHours + Balance.GranaryHoursPerLevel * lv).ToString("0"));
                    next = Loc.F("blddesc_2", (Balance.BaseOfflineCapHours + Balance.GranaryHoursPerLevel * (lv + 1)).ToString("0")); break;
                default: now = Loc.F("blddesc_3", Math.Round(Balance.TreasuryPerLevel * lv * 100)); next = Loc.F("blddesc_3", Math.Round(Balance.TreasuryPerLevel * (lv + 1) * 100)); break;
            }
            sb.Append(now).Append("  →  ").Append(UiKit.Rich(next, UiKit.Good)).Append('\n');
            sb.Append(Missing(g.S.Ore, Game.BuildingCost(lv), "cur_ore"));
            return sb.ToString();
        }

        /// <summary>Levels of this hero that the current gold buys (geometric costs), capped.</summary>
        public static int Affordable(Game g, HeroClass h, int cap)
        {
            double c0 = g.CostOf(h, g.S.HeroLevels[(int)h]), r = Balance.HeroCostGrowth;
            if (c0 <= 0 || g.S.Gold < c0) return 0;
            int n = (int)Math.Floor(Math.Log(1 + g.S.Gold * (r - 1) / c0) / Math.Log(r));
            while (n > 0 && g.LevelCostN(h, n) > g.S.Gold) n--; // float safety
            return Math.Min(n, cap);
        }

        private static string Eta(Game g, double missing)
        {
            if (missing <= 0 || g.GoldPerSecEma <= 0) return "";
            double sec = missing / g.GoldPerSecEma;
            return sec > 24 * 3600 ? "" : "  " + UiKit.Rich(Loc.F("tip_eta", NumberFormat.Duration(sec)), UiKit.TextDim);
        }

        /// <summary>Hire / level-up buttons. n = 1, 10, or 0 for "max".</summary>
        public static string HeroLevel(Game g, HeroClass h, int n)
        {
            int L = g.S.HeroLevels[(int)h];
            var sb = new StringBuilder();
            if (L == 0)
            {
                if (n != 1) return null;
                double hire = g.CostOf(h, 0);
                sb.Append(UiKit.Rich(Loc.HeroName(h), UiKit.Accent)).Append('\n').Append(Loc.Get("herodesc_" + HeroDef.Get(h).Key)).Append('\n');
                sb.Append(Missing(g.S.Gold, hire, "cur_gold")).Append(Eta(g, hire - g.S.Gold));
                return sb.ToString();
            }
            int buy = n > 0 ? n : Math.Max(1, Affordable(g, h, 10000));
            double cost = g.LevelCostN(h, buy);
            double gain = Game.BaseHeroDmg(h, L + buy) / Game.BaseHeroDmg(h, L);
            sb.Append(UiKit.Rich(Loc.HeroName(h) + "  " + Loc.F("level", L) + " → " + Loc.F("level", L + buy), UiKit.Accent));
            sb.Append('\n').Append(Loc.F("tip_hero_gain", X(gain)));
            int next = (L / Balance.MilestoneEvery + 1) * Balance.MilestoneEvery;
            if (L + buy < next)
            {
                // the awakening is where the big jump is: say how far it is
                double toNext = g.LevelCostN(h, next - L);
                sb.Append('\n').Append(UiKit.Rich(Loc.F("tip_hero_awaken", next, next - L, NumberFormat.Short(toNext), X(Balance.MilestoneDmgMult)), UiKit.Good)).Append(Eta(g, toNext - g.S.Gold));
            }
            else sb.Append("  ").Append(UiKit.Rich(Loc.F("tip_hero_awakens", X(Balance.MilestoneDmgMult)), UiKit.Good));
            sb.Append('\n').Append(Missing(g.S.Gold, cost, "cur_gold")).Append(Eta(g, cost - g.S.Gold));
            return sb.ToString();
        }

        public static string Species(Game g, EnemyDef def)
        {
            double kills;
            g.S.Bestiary.TryGetValue(def.Key, out kills);
            string head = UiKit.Rich(Loc.EnemyName(def.Key), UiKit.Accent) + "  " + UiKit.Rich(Loc.F("tip_kills", NumberFormat.Short(kills)), UiKit.TextDim);
            return Loc.Has("enemylore_" + def.Key) ? head + "\n" + Loc.Get("enemylore_" + def.Key) : head;
        }

        public static string Tradition(Game g, int tier, int choice)
        {
            string head = UiKit.Rich(Loc.Get("trad_" + tier + "_" + choice), UiKit.Accent) + "\n" + Loc.Get("tradd_" + tier + "_" + choice);
            int chosen = g.S.Traditions[tier];
            if (chosen == choice) return head + "\n" + UiKit.Rich(Loc.Get("tip_trad_chosen"), UiKit.Good);
            if (chosen >= 0) return head + "\n" + UiKit.Rich(Loc.Get("tip_trad_other"), UiKit.TextDim);
            return head + "\n" + UiKit.Rich(Loc.Get("tip_trad_permanent"), UiKit.BadText);
        }
    }
}
