using System;
using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Boss chest draft (loot L1, notes/loot.md §3): three cards on a wooden board, pick one. Each card shows the item as a
    /// framed icon with its keyword tag badges, what the keywords do, the numbers, and what picking it does to the party's
    /// tags ("Ember 3→4: burns spread"); the row of heads chooses who wears it (best fit preselected) or the bag.
    /// The cards stay on the table if the pop-up is closed (Game.OpenChest is idempotent), and the next chest opens right
    /// after a pick while more are waiting. Lives on the text-size canvas's pop-up layer (B1's shell, UiRoot.PopupLayer).
    /// </summary>
    public sealed class LootPopup : MonoBehaviour
    {
        public const float BoxW = 800f, BoxH = 470f;
        // canvas units per art pixel, snapped so one art pixel is a whole number of screen pixels at every text size (x1, 5/3, 2, 2.5)
        private static float Px { get { return Snap(2f); } }
        private static float IconPx { get { return Snap(4f); } } // the card's item picture: the reward is a picture, not a word (G4)
        private static float Snap(float px) { return _measureUi == null ? px : LootArt.Snap(_measureUi.PopupLayer, px); }

        private UiRoot _ui;
        private RectTransform _box;
        private int[] _target = new int[0]; // per card: hero index to wear it, -1 = bag
        private string _sig = "";
        private float _laidW = -1, _laidH = -1, _laidScale = -1;

        private static LootPopup _current;
        /// <summary>The open board, if any (null once destroyed, e.g. by a UI rebuild).</summary>
        // ---- measuring: the pixel font (B#38) gives each label the sharp size nearest the asked one, so the card layout
        // measures with the size a label will really get on this canvas (asked 11 is 12 at the normal text size)
        private static readonly Dictionary<int, int> _eff = new Dictionary<int, int>();
        private static float _effScale = -1;
        private static UiRoot _measureUi;
        /// <summary>The font size a label asked at <paramref name="asked"/> really gets on the pop-up canvas.</summary>
        private static int S(int asked)
        {
            if (_measureUi == null || _measureUi.PopupLayer == null) return asked;
            if (Mathf.Abs(_effScale - _measureUi.OverScale) > 0.0001f) { _eff.Clear(); _effScale = _measureUi.OverScale; }
            int v;
            if (_eff.TryGetValue(asked, out v)) return v;
            var t = UiKit.Text("Measure", _measureUi.PopupLayer, "", asked);
            v = Mathf.Max(asked, t.fontSize);
            Destroy(t.gameObject);
            _eff[asked] = v;
            return v;
        }
        private static float LH(int asked) { return LootArt.LineH(S(asked)); }

        public static LootPopup Current { get { return _current ? _current : null; } private set { _current = value; } }
        public Game G { get { return _ui.Game; } }

        /// <summary>Open the oldest chest (or the cards already on the table) and show the pop-up. False if there is nothing to open.</summary>
        public static bool Open(UiRoot ui)
        {
            if (ui == null || ui.Game == null) return false;
            bool any = false;
            ui.Runner.Act(() => any = ui.Game.OpenChest());
            if (!any || ui.Game.ChestOffer.Count == 0) return false;
            if (Current != null) { Current.Rebuild(); return true; }
            // named "Popup": the modal veil every pop-up uses (click-through takes the whole window while one is open)
            var shade = UiKit.Image("Popup", ui.PopupLayer, new Color(0, 0, 0, UiRoot.Transparent ? 0f : 0.45f), true);
            UiKit.Place(shade.rectTransform, 0, 0, 1, 1);
            var close = shade.gameObject.AddComponent<Button>(); // a click beside the board = "later"
            close.targetGraphic = shade;
            var p = shade.gameObject.AddComponent<LootPopup>();
            p._ui = ui;
            close.onClick.AddListener(p.Close);
            Current = p;
            p.Rebuild();
            return true;
        }

        public void Close()
        {
            if (Current == this) Current = null;
            Destroy(gameObject);
        }

        private void OnDestroy() { if (Current == this) Current = null; }

        private void Update()
        {
            if (_ui == null) return;
            if (G.ChestOffer.Count == 0) { Close(); return; } // picked elsewhere (auto-open of an overflowing shelf)
            var area = (RectTransform)_ui.PopupLayer;
            if (Signature() != _sig || Mathf.Abs(area.rect.width - _laidW) > 0.5f || Mathf.Abs(area.rect.height - _laidH) > 0.5f || Mathf.Abs(_ui.OverScale - _laidScale) > 0.001f) Rebuild();
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        private string Signature()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var it in G.ChestOffer) sb.Append(it.Id).Append(',');
            sb.Append(G.ChestsWaiting).Append('|');
            for (int t = 0; t < KeywordDef.TagCount; t++) sb.Append(G.TagCount((KeywordTag)t)).Append(',');
            for (int i = 0; i < HeroDef.Count; i++) sb.Append(G.S.IsHired((HeroClass)i) ? 'h' : '-');
            sb.Append(Loc.Lang);
            return sb.ToString();
        }

        /// <summary>Rebuild the board for the cards on the table (keeps each card's chosen wearer while the cards stay).</summary>
        public void Rebuild()
        {
            _measureUi = _ui;
            var offer = G.ChestOffer;
            string oldIds = _sig.Split('|')[0];
            _sig = Signature();
            if (_sig.Split('|')[0] != oldIds || _target.Length != offer.Count)
            {
                _target = new int[offer.Count];
                for (int i = 0; i < offer.Count; i++) _target[i] = offer[i].Recruit != null ? -1 : DefaultWearer(offer[i]);
            }
            if (_box != null) Destroy(_box.gameObject);
            var area = (RectTransform)_ui.PopupLayer;
            float AW = area.rect.width, AH = area.rect.height;
            _laidW = AW; _laidH = AH; _laidScale = _ui.OverScale;
            float w = (float)Math.Floor(Mathf.Min(BoxW, AW - 16) / 2) * 2, maxH = (float)Math.Floor(Mathf.Min(BoxH, AH - 8) / 2) * 2;
            int n = offer.Count;
            float pad = Mathf.Round(8 * Px + 4), gap = 10;
            float cw = (float)Math.Floor((w - 2 * pad - gap * (n - 1)) / Mathf.Max(1, n));
            // the board is as tall as its fullest card needs (no empty parchment), up to what the window allows; a short
            // window (the opaque fallback) gets compact cards: icon, name, keyword names, the pick button
            bool tall = maxH >= 300;
            float top = tall ? 66 : 30, bottom = tall ? 40 : 8, chrome = top + 4 + bottom + pad;
            var plans = new CardPlan[n];
            float need = 0;
            for (int i = 0; i < n; i++)
            {
                plans[i] = offer[i].Recruit != null ? null : Plan(offer[i], _target[i], cw);
                need = Mathf.Max(need, plans[i] != null ? plans[i].Height(true, true) : MemberHeight(offer[i].Recruit, cw));
            }
            float ch = Mathf.Min(Mathf.Max(need, 200), maxH - chrome);
            bool compact = ch < 200;
            float h = (float)Math.Ceiling((ch + chrome) / 2) * 2;
            // stand just above the battle strip like the menu (in a short window: at the top, over the battle)
            float battleTop = Mathf.Min(Screen.height / Mathf.Max(1, _ui.UiZoom), UiRoot.BattleH) * _ui.UiZoom / Mathf.Max(0.01f, _ui.OverScale);
            float x = Mathf.Round((AW - w) / 2), y = AH >= battleTop + h + 12 ? battleTop + 8 : AH - h - 4;
            _box = UiKit.Rect("ChestBox", transform);
            UiKit.PlaceAt(_box, 0, 0, x, Mathf.Round(y), w, h, 0, 0);
            var hit = UiKit.Image("Hit", _box, new Color(0, 0, 0, 0), true); // clicks on the board stay on the board
            UiKit.Place(hit.rectTransform, 0, 0, 1, 1);
            LootArt.Nine(_box, "ui_frame", 8, Px, UiKit.Panel);
            BuildHeader(tall, w, pad);
            if (tall) BuildFooter(pad, w);

            var main = G.MainTag();
            for (int i = 0; i < n; i++)
            {
                var card = UiKit.Rect("Card" + i, _box);
                UiKit.PlaceAt(card, 0, 1, pad + i * (cw + gap), -top - 4, cw, ch, 0, 1);
                if (offer[i].Recruit != null) BuildMemberCard(card, i, offer[i], cw, ch);
                else if (compact) BuildCompactCard(card, i, offer[i], cw, ch, main);
                else BuildItemCard(card, i, plans[i], cw, ch, main);
            }
        }

        private void BuildHeader(bool tall, float w, float pad)
        {
            if (tall)
            {
                var chest = LootArt.Pic("ChestArt", _box, "chest_" + Mathf.Clamp(G.ChestsWaiting, 0, 2) + "_open", Px);
                UiKit.PlaceAt(chest.rectTransform, 0, 1, pad - 2, -6, 30 * Px, 26 * Px, 0, 1);
            }
            float tx = tall ? pad + 30 * Px + 4 : pad;
            var title = UiKit.Text("Title", _box, Loc.Get("chest_title"), tall ? 18 : 14, TextAnchor.MiddleLeft, LootArt.Ink);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceAt(title.rectTransform, 0, 1, tx, tall ? -14 : -10, 200, 24, 0, 1);
            if (tall)
            {
                string sub = Loc.Get("chest_sub") + (G.ChestsWaiting > 0 ? "  ·  " + Loc.F("chest_left", G.ChestsWaiting) : "");
                var st = UiKit.Text("Sub", _box, sub, 12, TextAnchor.MiddleLeft, LootArt.InkDim);
                st.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.PlaceAt(st.rectTransform, 0, 1, tx, -38, 360, 18, 0, 1);
            }
            var later = LootArt.WoodButton("Later", _box, Loc.Get("chest_later"), Close, 12);
            UiKit.PlaceAt(later.GetComponent<RectTransform>(), 1, 1, -pad, tall ? -14 : -8, 84, 26, 1, 1);
        }

        private void BuildFooter(float pad, float boxW)
        {
            // the party's tags now: badge, count and lit tier pips — what the cards are adding to
            var label = UiKit.Text("TagsLabel", _box, Loc.Get("chest_party_tags"), 12, TextAnchor.MiddleLeft, LootArt.InkDim);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceAt(label.rectTransform, 0, 0, pad, pad + 2, 90, 26, 0, 0);
            float x = pad + 86;
            bool any = false;
            for (int t = 0; t < KeywordDef.TagCount; t++)
            {
                var tag = (KeywordTag)t;
                int n = G.TagCount(tag);
                if (n <= 0) continue;
                any = true;
                string chipText = Loc.Get(KeywordDef.TagLocKey(tag)) + " " + n + " ●●●";
                float chipW = 12 * Px + 8 + LootArt.Width(chipText, S(12)) + 4;
                var chip = UiKit.Rect("Tag" + t, _box);
                UiKit.PlaceAt(chip, 0, 0, x, pad + 2, chipW, 26, 0, 0);
                var ic = LootArt.Pic("Badge", chip, LootArt.TagIcon(tag), Px);
                UiKit.PlaceAt(ic.rectTransform, 0, 0.5f, 0, 0, 12 * Px, 12 * Px, 0, 0.5f);
                int tier = G.TagTier(tag);
                string pips = "";
                for (int k = 1; k <= 3; k++) pips += k <= tier ? "●" : "○";
                var tt = UiKit.Text("N", chip, Loc.Get(KeywordDef.TagLocKey(tag)) + " " + n + " " + UiKit.Rich(pips, LootArt.RarityInk[4]), 12, TextAnchor.MiddleLeft, LootArt.Ink);
                tt.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.Place(tt.rectTransform, 0, 0, 1, 1, 12 * Px + 4, 0, 0, 0);
                UiKit.Tooltip(chip.gameObject.AddComponent<Image>().Also(im => { im.color = new Color(0, 0, 0, 0); im.raycastTarget = true; }), () => TagTip(tag));
                x += chipW + 8;
            }
            if (!any)
            {
                var none = UiKit.Text("NoTags", _box, Loc.Get("chest_no_tags"), 11, TextAnchor.MiddleLeft, LootArt.InkDim);
                none.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.PlaceAt(none.rectTransform, 0, 0, x, pad + 2, 400, 26, 0, 0);
            }
            double ore = 0, most = 0; // what the skipped cards melt into, at least (if the most valuable one is the pick)
            for (int i = 0; i < G.ChestOffer.Count; i++)
            {
                if (G.ChestOffer[i].Recruit != null) continue;
                double v = ItemGen.SalvageValue(G.ChestOffer[i]);
                ore += v; most = Math.Max(most, v);
            }
            var rest = UiKit.Text("Rest", _box, Loc.F("chest_rest_ore", NumberFormat.Short(ore - most)), 11, TextAnchor.MiddleRight, LootArt.InkDim);
            rest.horizontalOverflow = HorizontalWrapMode.Overflow;
            float restW = LootArt.Width(rest.text, S(11)) + 6;
            UiKit.PlaceAt(rest.rectTransform, 1, 0, -pad, pad + 2, restW, 26, 1, 0);
            rest.gameObject.SetActive(x < boxW - pad - restW - 10); // a full tag row wins over the ore note
        }

        private string TagTip(KeywordTag tag)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(UiKit.Rich(Loc.Get(KeywordDef.TagLocKey(tag)) + " " + G.TagCount(tag), UiKit.Accent));
            int tier = G.TagTier(tag);
            for (int k = 1; k <= 3; k++) sb.Append('\n').Append(UiKit.Rich(Loc.Get(KeywordDef.TierLocKey(tag, k)), k <= tier ? UiKit.Good : UiKit.TextDim));
            return sb.ToString();
        }

        // ---------------------------------------------------------------------------------------------- item card

        private int DefaultWearer(Item it)
        {
            int best = GearTab.BestFor(G, it);
            return best; // -1 (nobody hired) = the bag
        }

        /// <summary>What one gear card shows, measured once (line counts at the card's width) and laid out from it.</summary>
        private sealed class CardPlan
        {
            public Item It;
            public string Name, Sub, Legend, Preview, Stats, Cmp;
            public int NameL, LegendL, PreviewL, StatsL, CmpL;
            public readonly List<KeyValuePair<Keyword, int>> Kws = new List<KeyValuePair<Keyword, int>>();
            public float HeadH, KwH;
            public const float P = 10, BtnH = 30, RowH = 32;
            public float LegendH { get { return LegendL > 0 ? LH(11) * LegendL + 2 : 0; } }
            public float PreviewH { get { return PreviewL > 0 ? LH(11) * PreviewL + 8 + 4 : 0; } }
            public float StatsH { get { return StatsL > 0 ? LH(11) * StatsL + 4 : 0; } }
            public float CmpH { get { return LH(11) * CmpL + 4; } }
            public float Bottom(bool cmp) { return P + BtnH + 6 + RowH + 2 + (cmp ? CmpH : 0); }
            /// <summary>Card height with or without the numbers line and the comparison line.</summary>
            public float Height(bool stats, bool cmp) { return P + HeadH + 8 + KwH + LegendH + PreviewH + (stats ? StatsH : 0) + 4 + Bottom(cmp); }
        }

        private CardPlan Plan(Item it, int wearer, float cw)
        {
            var c = new CardPlan { It = it };
            float inner = cw - 2 * CardPlan.P, nw = cw - (CardPlan.P + 24 * IconPx + 8) - CardPlan.P;
            c.Name = Loc.ItemName(it);
            c.NameL = Mathf.Clamp(LootArt.Lines(c.Name, S(14), nw), 1, 3);
            c.Sub = Loc.Get("slot_" + (int)it.Slot) + " · " + Loc.F("item_zone", it.Zone);
            c.HeadH = Mathf.Max(24 * IconPx, LH(14) * c.NameL + LH(11) * 2);
            foreach (var k in it.Keywords)
            {
                int dl = LootArt.Lines(Loc.Get(KeywordDef.DescLocKey(k)), S(11), inner - 12 * Px - 6);
                c.Kws.Add(new KeyValuePair<Keyword, int>(k, dl));
                c.KwH += KeywordH(dl);
            }
            c.Legend = it.Legendary != LegendaryEffect.None ? "★ " + Loc.Get("leg_" + (int)it.Legendary) : null;
            c.LegendL = c.Legend != null ? LootArt.Lines(c.Legend, S(11), inner) : 0;
            c.Preview = TagPreview(it, wearer);
            c.PreviewL = string.IsNullOrEmpty(c.Preview) ? 0 : LootArt.Lines(c.Preview, S(11), inner - 8);
            c.Stats = StatsLine(it);
            c.StatsL = LootArt.Lines(c.Stats, S(11), inner);
            c.Cmp = Compare(it, wearer);
            c.CmpL = Mathf.Clamp(LootArt.Lines(c.Cmp, S(11), inner), 1, 4);
            return c;
        }

        private void BuildItemCard(RectTransform card, int index, CardPlan c, float cw, float ch, KeywordTag? main)
        {
            var it = c.It;
            LootArt.Nine(card, "ui_card", 4, Px, UiKit.PanelLight);
            float p = CardPlan.P, inner = cw - 2 * p;
            BuildCardHead(card, it, c.Name, c.NameL, c.Sub, cw, IconPx);
            Ribbons(card, it, main, TierUp(it, _target[index]));

            // what does not fit goes first: the numbers line, then the comparison line (keywords and the tag preview stay)
            bool stats = c.Height(true, true) <= ch + 0.5f, cmp = c.Height(false, true) <= ch + 0.5f;
            float y = p + c.HeadH + 8; // from the card's top
            foreach (var kv in c.Kws)
            {
                KeywordBlock(card, kv.Key, Loc.Get(KeywordDef.DescLocKey(kv.Key)), p, y, inner, kv.Value);
                y += KeywordH(kv.Value);
            }
            if (c.Legend != null)
            {
                var lt = UiKit.Text("Legend", card, c.Legend, 11, TextAnchor.UpperLeft, LootArt.RarityInk[4]);
                UiKit.PlaceAt(lt.rectTransform, 0, 1, p, -y, inner, LH(11) * c.LegendL, 0, 1);
                y += c.LegendH;
            }
            if (c.PreviewL > 0)
            {
                bool up = TierUp(it, _target[index]);
                float ph = c.PreviewH - 4;
                var bg = UiKit.Image("Preview", card, up ? LootArt.Fresh : LootArt.Highlight);
                UiKit.PlaceAt(bg.rectTransform, 0, 1, p, -y, inner, ph, 0, 1);
                var pt = UiKit.Text("T", bg.transform, c.Preview, 11, TextAnchor.MiddleLeft, LootArt.Ink);
                UiKit.Place(pt.rectTransform, 0, 0, 1, 1, 4, 0, 4, 0);
                y += c.PreviewH;
            }
            if (stats)
            {
                var stT = UiKit.Text("Stats", card, c.Stats, 11, TextAnchor.UpperLeft, LootArt.InkDim);
                UiKit.PlaceAt(stT.rectTransform, 0, 1, p, -y, inner, LH(11) * c.StatsL, 0, 1);
            }

            // bottom up: pick button, the heads row (who wears it), the comparison for that wearer
            float by = p;
            var pick = LootArt.WoodButton("Pick", card, Loc.Get("chest_pick"), () => Pick(index), 14);
            UiKit.PlaceAt(pick.GetComponent<RectTransform>(), 0, 0, p, by, inner, CardPlan.BtnH, 0, 0);
            UiKit.Tooltip(pick, () => PickTip(index));
            by += CardPlan.BtnH + 6;
            WearerRow(card, index, it, p, by, inner, CardPlan.RowH);
            by += CardPlan.RowH + 2;
            if (cmp)
            {
                var ct = UiKit.Text("Compare", card, c.Cmp, 11, TextAnchor.LowerLeft, LootArt.Ink);
                UiKit.PlaceAt(ct.rectTransform, 0, 0, p, by, inner, LH(11) * c.CmpL, 0, 0);
            }
        }

        /// <summary>Framed icon (rarity frame, slot icon, keyword shine) with the name and "slot · zone" beside it.</summary>
        private void BuildCardHead(RectTransform card, Item it, string name, int nameLines, string sub, float cw, float ipx)
        {
            float p = CardPlan.P;
            var icon = UiKit.Rect("Icon", card);
            UiKit.PlaceAt(icon, 0, 1, p, -p, 24 * ipx, 24 * ipx, 0, 1);
            LootArt.Pic("Frame", icon, "frame_item_" + (int)it.Rarity, ipx).rectTransform.Also(r => UiKit.Place(r, 0, 0, 1, 1));
            LootArt.Pic("Slot", icon, LootArt.SlotIcon(it.Slot), ipx).rectTransform.Also(r => UiKit.PlaceAt(r, 0.5f, 0.5f, 0, 0, 12 * ipx, 12 * ipx));
            if (it.HasKeywords) LootArt.Pic("Shine", icon, "frame_item_keyword", ipx).rectTransform.Also(r => UiKit.Place(r, 0, 0, 1, 1));
            float nx = p + 24 * ipx + 8, nw = cw - nx - p;
            var nt = UiKit.Text("Name", card, name, 14, TextAnchor.UpperLeft, LootArt.RarityInk[(int)it.Rarity]);
            UiKit.PlaceAt(nt.rectTransform, 0, 1, nx, -p + 1, nw, LH(14) * nameLines, 0, 1);
            var subT = UiKit.Text("Sub", card, sub, 11, TextAnchor.UpperLeft, LootArt.InkDim);
            UiKit.PlaceAt(subT.rectTransform, 0, 1, nx, -p - LH(14) * nameLines - 1, nw, LH(11) * Mathf.Max(1, LootArt.Lines(sub, S(11), nw)), 0, 1);
        }

        /// <summary>Little flags on the card's top edge: "your build" (main tag) and "new tier!" (this pick lights one).</summary>
        private void Ribbons(RectTransform card, Item it, KeywordTag? main, bool tierUp)
        {
            float x = -8;
            if (main.HasValue && it.Keywords.Exists(k => KeywordDef.TagOf(k) == main.Value)) x = Ribbon(card, Loc.Get("chest_keep_tag"), LootArt.RarityInk[4], x);
            if (tierUp) Ribbon(card, Loc.Get("chest_new_tier"), LootArt.InkGood, x);
        }

        private float Ribbon(RectTransform card, string text, Color color, float right)
        {
            float w = LootArt.Width(text, S(11)) + 14;
            var rib = UiKit.Image("Ribbon", card, color);
            UiKit.PlaceAt(rib.rectTransform, 1, 1, right, 12, w, 16, 1, 1); // sticks up over the edge, clear of the name below
            var rt = UiKit.Text("T", rib.transform, text, 11, TextAnchor.MiddleCenter, LootArt.Cream);
            UiKit.Place(rt.rectTransform, 0, 0, 1, 1);
            return right - w - 4;
        }

        /// <summary>A short window's card: icon, name, the keyword names on one line, the pick button (details on hover).</summary>
        private void BuildCompactCard(RectTransform card, int index, Item it, float cw, float ch, KeywordTag? main)
        {
            LootArt.Nine(card, "ui_card", 4, Px, UiKit.PanelLight);
            float p = CardPlan.P, inner = cw - 2 * p;
            string name = Loc.ItemName(it);
            var names = new List<string>();
            foreach (var k in it.Keywords) names.Add(Loc.Get(KeywordDef.LocKey(k)));
            BuildCardHead(card, it, name, 1, string.Join(", ", names), cw, Px); // no ribbons: they would reach into the title row
            float bh = Mathf.Max(22, Mathf.Min(CardPlan.BtnH, ch - 2 * p - 24 * Px - 4));
            var pick = LootArt.WoodButton("Pick", card, Loc.Get("chest_pick"), () => Pick(index), 13);
            UiKit.PlaceAt(pick.GetComponent<RectTransform>(), 0, 0, p, p, inner, bh, 0, 0);
            UiKit.Tooltip(pick, () => CompactTip(index));
        }

        private string CompactTip(int index)
        {
            if (index >= G.ChestOffer.Count) return null;
            var it = G.ChestOffer[index];
            var sb = new System.Text.StringBuilder();
            foreach (var k in it.Keywords) sb.Append(Loc.Get(KeywordDef.LocKey(k))).Append(": ").Append(Loc.Get(KeywordDef.DescLocKey(k))).Append('\n');
            sb.Append(StripTags(TagPreview(it, _target[index]))).Append('\n').Append(StripTags(Compare(it, _target[index])));
            return sb.ToString().Trim();
        }

        private static float KeywordH(int descLines) { return Mathf.Max(12 * Px, LH(12) + LH(11) * descLines) + 4; }

        private void KeywordBlock(RectTransform card, Keyword k, string desc, float x, float y, float inner, int descLines)
        {
            var tag = KeywordDef.TagOf(k);
            var badge = LootArt.Pic("Badge", card, LootArt.TagIcon(tag), Px);
            UiKit.PlaceAt(badge.rectTransform, 0, 1, x, -y, 12 * Px, 12 * Px, 0, 1);
            badge.raycastTarget = true;
            UiKit.Tooltip(badge, () => TagTip(tag));
            float tx = x + 12 * Px + 6, tw = inner - 12 * Px - 6;
            var name = UiKit.Text("Kw", card, Loc.Get(KeywordDef.LocKey(k)) + "  " + UiKit.Rich(Loc.Get(KeywordDef.TagLocKey(tag)), LootArt.InkDim), 12, TextAnchor.UpperLeft, LootArt.Ink);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceAt(name.rectTransform, 0, 1, tx, -y, tw, LH(12), 0, 1);
            var d = UiKit.Text("Desc", card, desc, 11, TextAnchor.UpperLeft, LootArt.InkDim);
            UiKit.PlaceAt(d.rectTransform, 0, 1, tx, -y - LH(12), tw, LH(11) * descLines, 0, 1);
        }

        private string StatsLine(Item it)
        {
            var parts = new List<string>();
            double fm = G.ForgeMult;
            if (it.Slot != ItemSlot.Charm) parts.Add(Loc.F("item_main_" + (int)it.Slot, Math.Round(it.MainPct * fm)));
            foreach (var a in it.Affixes)
            {
                double v = a.Type == AffixType.DmgPct || a.Type == AffixType.HpPct || a.Type == AffixType.GoldPct ? a.Value * fm : a.Value;
                parts.Add(Loc.F("affix_" + (int)a.Type, Math.Round(v, 1)));
            }
            return string.Join("  ", parts);
        }

        /// <summary>"Ember 3→4 · On: 4: burns spread" for every tag the card carries, if <paramref name="hero"/> wears it.</summary>
        private string TagPreview(Item it, int hero)
        {
            var seen = new List<KeywordTag>();
            var lines = new List<string>();
            foreach (var k in it.Keywords)
            {
                var t = KeywordDef.TagOf(k);
                if (seen.Contains(t)) continue;
                seen.Add(t);
                int now = G.TagCount(t), then = hero >= 0 ? G.TagCountIf(t, (HeroClass)hero, it) : now;
                string line = Loc.F("chest_tag_change", Loc.Get(KeywordDef.TagLocKey(t)), now, then);
                int tierNow = KeywordDef.Tier(now), tierThen = KeywordDef.Tier(then);
                if (tierThen > tierNow) line += "  " + UiKit.Rich(Loc.F("chest_tier_on", Loc.Get(KeywordDef.TierLocKey(t, tierThen))), LootArt.InkGood);
                else if (tierThen < tierNow) line = UiKit.Rich(line, LootArt.InkBad);
                lines.Add(line);
            }
            if (hero < 0 && lines.Count > 0) return UiKit.Rich(Loc.Get("chest_to_bag"), LootArt.InkDim);
            return string.Join("\n", lines);
        }

        private bool TierUp(Item it, int hero)
        {
            if (hero < 0) return false;
            foreach (var k in it.Keywords)
            {
                var t = KeywordDef.TagOf(k);
                if (KeywordDef.Tier(G.TagCountIf(t, (HeroClass)hero, it)) > G.TagTier(t)) return true;
            }
            return false;
        }

        /// <summary>"vs Doto's: Dmg ▲12%  Crit ▼2%" for the chosen wearer (the gear tab's comparison, in parchment ink).</summary>
        private string Compare(Item it, int hero)
        {
            if (hero < 0) return UiKit.Rich(Loc.Get("chest_to_bag"), LootArt.InkDim);
            var h = (HeroClass)hero;
            var cur = G.S.GetEquipped(h, it.Slot);
            var a = GearTab.Stats(it, G.ForgeMult);
            var b = GearTab.Stats(cur, G.ForgeMult);
            var parts = new List<string>();
            for (int k = 0; k < a.Length; k++)
            {
                double d = Math.Round(a[k] - b[k], 1);
                if (Math.Abs(d) < 0.05) continue;
                string unit = k == (int)AffixType.LifeSteal ? "" : "%";
                parts.Add(UiKit.Rich(Loc.Get("cmp_stat_" + k) + (d > 0 ? " ▲" : " ▼") + Math.Abs(d).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + unit, d > 0 ? LootArt.InkGood : LootArt.InkBad));
            }
            if (cur != null && cur.HasKeywords) parts.Add(UiKit.Rich("−" + Loc.Get(KeywordDef.LocKey(cur.Keywords[0])), LootArt.InkBad)); // the keyword it replaces
            if (parts.Count == 0) parts.Add(Loc.Get("cmp_same"));
            string vs = cur == null ? Loc.F("cmp_vs_empty", ShortName(h)) : Loc.F("cmp_vs", ShortName(h));
            return UiKit.Rich(vs, LootArt.InkDim) + " " + string.Join("  ", parts);
        }

        private static string ShortName(HeroClass h)
        {
            var parts = Loc.HeroName(h).Split(' ');
            return parts[parts.Length - 1];
        }

        /// <summary>One head per hired hero (and the bag): who the card goes to.</summary>
        private void WearerRow(RectTransform card, int index, Item it, float x, float y, float inner, float rowH)
        {
            var heroes = new List<int>();
            for (int i = 0; i < HeroDef.Count; i++) if (G.S.IsHired((HeroClass)i)) heroes.Add(i);
            heroes.Add(-1);
            float gap = 4, cw = Mathf.Min(48, (float)Math.Floor((inner - gap * (heroes.Count - 1)) / heroes.Count));
            for (int j = 0; j < heroes.Count; j++)
            {
                int who = heroes[j];
                bool on = _target[index] == who;
                var chip = UiKit.Button("Who" + (who < 0 ? "Bag" : who.ToString()), card, "", () => { _target[index] = who; Rebuild(); }, 10,
                    on ? LootArt.RarityInk[4] : UiKit.WithAlpha(LootArt.InkDim, 0.25f));
                UiKit.PlaceAt(chip.GetComponent<RectTransform>(), 0, 0, x + j * (cw + gap), y, cw, rowH, 0, 0);
                if (who >= 0)
                {
                    // the head: the top of the hero's sprite, whole art pixels
                    var head = LootArt.Pic("Head", chip.transform, LootArt.Crop("hero_" + HeroDef.Get((HeroClass)who).Key, 6, 2, 30, 26), Snap(1));
                    UiKit.PlaceAt(head.rectTransform, 0.5f, 0, 0, 1, 30 * Snap(1), 26 * Snap(1), 0.5f, 0);
                    var hh = (HeroClass)who;
                    UiKit.Tooltip(chip, () => Loc.HeroName(hh) + "\n" + StripTags(Compare(it, (int)hh)));
                }
                else
                {
                    var bag = UiKit.Text("Bag", chip.transform, Loc.Get("chest_bag"), 11, TextAnchor.MiddleCenter, on ? LootArt.Cream : LootArt.Ink);
                    UiKit.Place(bag.rectTransform, 0, 0, 1, 1);
                    UiKit.Tooltip(chip, () => Loc.Get("chest_bag_tip"));
                }
            }
        }

        private static string StripTags(string s) { return System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", ""); }

        private string PickTip(int index)
        {
            if (index >= G.ChestOffer.Count) return null;
            var it = G.ChestOffer[index];
            if (it.Recruit != null) return Loc.Get("chest_member_joins");
            return _target[index] >= 0 ? Loc.HeroName((HeroClass)_target[index]) : Loc.Get("chest_bag_tip");
        }

        // ---------------------------------------------------------------------------------------------- rat card (F2)

        private float MemberHeight(Member m, float cw)
        {
            float inner = cw - 20, y = 10 + 49 * Snap(1) + 8;
            if (m.Trait != MemberTrait.None) y += LH(12) + LH(11) * LootArt.Lines(Loc.Get(MemberDef.TraitDescLocKey(m.Trait)), S(11), inner) + 8;
            if (m.Tag.HasValue) y += Mathf.Max(12 * Px, LH(11) * LootArt.Lines(Loc.F("chest_member_tag", Loc.Get(KeywordDef.TagLocKey(m.Tag.Value))), S(11), inner - 12 * Px - 6)) + 8;
            y += LH(11) * LootArt.Lines(Loc.Get("chest_member_joins"), S(11), inner) + 8;
            return y + 30 + 10;
        }

        private void BuildMemberCard(RectTransform card, int index, Item it, float cw, float ch)
        {
            var m = it.Recruit;
            LootArt.Nine(card, "ui_card", 4, Px, UiKit.PanelLight);
            const float p = 10;
            float inner = cw - 2 * p;
            var face = LootArt.Pic("Face", card, "hero_" + HeroDef.Get(m.Class).Key, Snap(1));
            UiKit.PlaceAt(face.rectTransform, 0, 1, p, -p, 42 * Snap(1), 49 * Snap(1), 0, 1);
            float nx = p + 42 * Snap(1) + 6, nw = cw - nx - p;
            string mname = MemberDef.NameOf(m);
            int nsz = Mathf.Clamp((int)(nw / Mathf.Max(1f, mname.Length * 0.62f)), 10, 14); // a long English name steps down instead of wrapping [cross:B1]
            var nt = UiKit.Text("Name", card, mname, nsz, TextAnchor.UpperLeft, LootArt.Ink);
            UiKit.PlaceAt(nt.rectTransform, 0, 1, nx, -p + 1, nw, LH(14), 0, 1);
            string stars = "";
            for (int s = 0; s < MemberDef.MaxStars; s++) stars += s < m.Stars ? "★" : "☆";
            var st = UiKit.Text("Sub", card, Loc.Get("chest_member_kind") + "  " + UiKit.Rich(stars, LootArt.RarityInk[4]), 12, TextAnchor.UpperLeft, LootArt.InkDim);
            st.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceAt(st.rectTransform, 0, 1, nx, -p - LH(14) - 2, nw, LH(12), 0, 1);
            float y = p + 49 * Snap(1) + 8;
            bool roomy = ch >= 200; // a short window: name and stars only, the rest on hover
            UiKit.Tooltip(face.Also(f => f.raycastTarget = true), () => MemberTip(m));
            if (roomy && m.Trait != MemberTrait.None)
            {
                string trait = Loc.Get(MemberDef.TraitLocKey(m.Trait));
                string td = Loc.Get(MemberDef.TraitDescLocKey(m.Trait));
                int dl = LootArt.Lines(td, S(11), inner);
                var tn = UiKit.Text("Trait", card, trait, 12, TextAnchor.UpperLeft, LootArt.Ink);
                UiKit.PlaceAt(tn.rectTransform, 0, 1, p, -y, inner, LH(12), 0, 1);
                var tdt = UiKit.Text("TraitDesc", card, td, 11, TextAnchor.UpperLeft, LootArt.InkDim);
                UiKit.PlaceAt(tdt.rectTransform, 0, 1, p, -y - LH(12), inner, LH(11) * dl, 0, 1);
                y += LH(12) + LH(11) * dl + 8;
            }
            if (roomy && m.Tag.HasValue)
            {
                var badge = LootArt.Pic("Badge", card, LootArt.TagIcon(m.Tag.Value), Px);
                UiKit.PlaceAt(badge.rectTransform, 0, 1, p, -y, 12 * Px, 12 * Px, 0, 1);
                string tl = Loc.F("chest_member_tag", Loc.Get(KeywordDef.TagLocKey(m.Tag.Value)));
                int l = LootArt.Lines(tl, S(11), inner - 12 * Px - 6);
                var tt = UiKit.Text("Tag", card, tl, 11, TextAnchor.MiddleLeft, LootArt.Ink);
                UiKit.PlaceAt(tt.rectTransform, 0, 1, p + 12 * Px + 6, -y, inner - 12 * Px - 6, Mathf.Max(12 * Px, LH(11) * l), 0, 1);
                y += Mathf.Max(12 * Px, LH(11) * l) + 8;
            }
            string joins = Loc.Get("chest_member_joins");
            int jl = LootArt.Lines(joins, S(11), inner);
            if (y + LH(11) * jl < ch - p - 40)
            {
                var jt = UiKit.Text("Joins", card, joins, 11, TextAnchor.UpperLeft, LootArt.InkDim);
                UiKit.PlaceAt(jt.rectTransform, 0, 1, p, -y, inner, LH(11) * jl, 0, 1);
            }
            var pick = LootArt.WoodButton("Pick", card, Loc.Get("chest_recruit"), () => Pick(index), 14);
            UiKit.PlaceAt(pick.GetComponent<RectTransform>(), 0, 0, p, p, inner, roomy ? 30 : Mathf.Max(22, Mathf.Min(30, ch - 2 * p - 50)), 0, 0);
            if (!roomy) UiKit.Tooltip(pick, () => MemberTip(m));
        }

        private static string MemberTip(Member m)
        {
            var sb = new System.Text.StringBuilder(MemberDef.NameOf(m));
            if (m.Trait != MemberTrait.None) sb.Append('\n').Append(Loc.Get(MemberDef.TraitLocKey(m.Trait))).Append(": ").Append(Loc.Get(MemberDef.TraitDescLocKey(m.Trait)));
            if (m.Tag.HasValue) sb.Append('\n').Append(Loc.F("chest_member_tag", Loc.Get(KeywordDef.TagLocKey(m.Tag.Value))));
            return sb.ToString();
        }

        // ---------------------------------------------------------------------------------------------- picking

        private void Pick(int index)
        {
            if (index >= G.ChestOffer.Count) return;
            var it = G.ChestOffer[index];
            int who = index < _target.Length ? _target[index] : -1;
            HeroClass? on = who >= 0 && it.Recruit == null ? (HeroClass)who : (HeroClass?)null;
            bool ok = false;
            _ui.Runner.Act(() => ok = G.PickChest(index, on));
            if (!ok) return;
            if (it.Recruit != null) _ui.Toast(UiKit.Rich(Loc.F("chest_toast_member", MemberDef.NameOf(it.Recruit)), UiKit.Accent));
            else _ui.Toast(Loc.F("chest_toast_picked", UiKit.Rich(Loc.ItemName(it), UiKit.RarityColors[(int)it.Rarity]), on.HasValue ? ShortName(on.Value) : Loc.Get("chest_bag")));
            // keep drafting while chests are waiting; otherwise the board folds away
            if (G.ChestsWaiting > 0 && Open(_ui)) return;
            Close();
        }
    }

    internal static class LootExt
    {
        public static T Also<T>(this T t, Action<T> a) { a(t); return t; }
    }
}
