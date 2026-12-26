using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// The regulars' order board on the village tab (12-25): three slips side by side that fill and pay by themselves, and
    /// the stamp card above them. Nothing here needs a click; [Swap] trades one slip every half hour for whoever wants to.
    /// Short windows get one-line slips so the buildings keep their room.
    /// </summary>
    public sealed class OrderCard
    {
        private const float HeadH = 22f, SlipH = 58f, LineH = 20f, Pad = 4f;

        private UiRoot _ui;
        private RectTransform _card, _stampRow;
        private Text _title, _tier;
        private readonly Image[] _stamps = new Image[10];
        private readonly Slip[] _slips = new Slip[3];
        private bool _line, _open;

        private sealed class Slip
        {
            public RectTransform Root;
            public Image Icon, Pay, Fill;
            public Text Text, Count;
            public Button Swap;
            public string Shown; // sprite on the icon now
        }

        /// <summary>Canvas units the card takes, with the gap under it.</summary>
        public float Height { get; private set; }

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _card = UiKit.Image("Orders", area, UiKit.PanelLight).rectTransform;
            _title = UiKit.Text("Title", _card, Loc.Get("orders_title"), 13, TextAnchor.MiddleLeft, UiKit.Accent);
            _tier = UiKit.Text("Tier", _card, "", 11, TextAnchor.MiddleRight, UiKit.TextDim);
            _tier.raycastTarget = true;
            UiKit.Tooltip(_tier, () => Loc.F("regular_tip", Balance.OrderStampsPerTier, Pct(1)));
            _stampRow = UiKit.Rect("Stamps", _card);
            for (int i = 0; i < _stamps.Length; i++)
            {
                _stamps[i] = LootArt.Pic("Stamp", _stampRow, "prop_acorn", 1); // sized in Layout
            }
            for (int i = 0; i < _slips.Length; i++)
            {
                int slot = i;
                var s = _slips[i] = new Slip();
                var bg = UiKit.Image("Slip", _card, UiKit.Panel, true);
                s.Root = bg.rectTransform;
                UiKit.Tooltip(bg, () => Tip(slot));
                s.Icon = UiKit.Image("Icon", s.Root, Color.white);
                s.Text = UiKit.Text("Text", s.Root, "", 12, TextAnchor.MiddleLeft);
                s.Fill = UiKit.Bar("Bar", s.Root, UiKit.Bg, UiKit.Hex("5f8a43"));
                s.Count = UiKit.Text("Count", s.Root, "", 11, TextAnchor.MiddleCenter);
                s.Pay = UiKit.Image("Pay", s.Root, Color.white);
                s.Swap = UiKit.Button("OrderSwap", s.Root, Loc.Get("order_swap"), () => _ui.Runner.Act(() => _ui.Game.SwapOrder(slot)), 11);
                UiKit.Tooltip(s.Swap, () => Loc.Get("order_swap_tip") + (_ui.Game.OrderSwapIn > 0 ? "\n" + UiKit.Rich(Loc.F("order_swap_wait", NumberFormat.Clock(_ui.Game.OrderSwapIn)), UiKit.TextDim) : ""));
            }
        }

        /// <summary>True when the board opened since the last layout (the tab must lay itself out again).</summary>
        public bool NeedsLayout { get { return _open != Open; } }
        private bool Open { get { return _ui.Game.OrdersUnlocked; } }

        public void Layout(Vector2 area, float top)
        {
            _open = Open;
            _line = area.y < 330 || area.x < 520; // short or narrow: one line per slip
            bool stack = area.x < 520;
            float slipH = _line ? LineH : SlipH, h = HeadH + (!_open ? 0 : (stack ? _slips.Length : 1) * (slipH + Pad));
            Height = h + 6;
            UiKit.PlaceAt(_card, 0, 1, 0, -top, area.x, h, 0, 1);
            float stampW = _stamps.Length * 12;
            UiKit.Place(_title.rectTransform, 0, 1, _open ? 0 : 1, 1, 8, -HeadH, _open ? -130 : 8, 0);
            _stampRow.gameObject.SetActive(_open);
            _tier.gameObject.SetActive(_open);
            bool wide = area.x >= 440;
            UiKit.PlaceAt(_stampRow, 0, 1, 134, 0, stampW, HeadH, 0, 1);
            UiKit.Place(_tier.rectTransform, 0, 1, 1, 1, wide ? 134 + stampW + 8 : 134, -HeadH, 8, 0);
            if (!wide) _stampRow.gameObject.SetActive(false);
            float u = LootArt.Snap(_stampRow, 1); // whole screen pixels per art pixel
            for (int i = 0; i < _stamps.Length; i++)
                if (_stamps[i].sprite != null) UiKit.PlaceAt(_stamps[i].rectTransform, 0, 0.5f, i * 12, 0, _stamps[i].sprite.rect.width * u, _stamps[i].sprite.rect.height * u, 0, 0.5f);
            float w = stack ? area.x - 2 * Pad : (area.x - Pad * (_slips.Length + 1)) / _slips.Length;
            for (int i = 0; i < _slips.Length; i++)
            {
                var s = _slips[i];
                s.Root.gameObject.SetActive(_open);
                UiKit.PlaceAt(s.Root, 0, 1, stack ? Pad : Pad + i * (w + Pad), -HeadH - (stack ? i * (slipH + Pad) : 0), w, slipH, 0, 1);
                s.Icon.gameObject.SetActive(!_line); s.Pay.gameObject.SetActive(!_line); s.Swap.gameObject.SetActive(!_line);
                s.Shown = null;
                var bar = (RectTransform)s.Fill.transform.parent;
                if (_line)
                {
                    UiKit.Place(s.Text.rectTransform, 0, 0, 1, 1, 6, 0, 56, 0);
                    UiKit.Place(s.Count.rectTransform, 1, 0, 1, 1, -56, 0, 4, 0);
                    s.Count.alignment = TextAnchor.MiddleRight;
                    UiKit.Place(bar, 0, 0, 1, 0, 0, 0, 0, -2);
                }
                else
                {
                    UiKit.Place(s.Text.rectTransform, 0, 1, 1, 1, 50, -34, 4, 2);
                    UiKit.Place(bar, 0, 0, 1, 0, 50, 5, 82, -21);
                    UiKit.Place(s.Count.rectTransform, 0, 0, 1, 0, 50, 5, 82, -21);
                    s.Count.alignment = TextAnchor.MiddleCenter;
                    UiKit.Place(s.Swap.GetComponent<RectTransform>(), 1, 0, 1, 0, -50, 4, 4, -22);
                }
            }
        }

        public void Refresh()
        {
            var g = _ui.Game;
            if (!_open) { UiKit.SetText(_title, Loc.Get("orders_title") + "   " + UiKit.Rich(Loc.F("orders_locked", Balance.OrderFirstZone), UiKit.TextDim)); return; }
            UiKit.SetText(_title, Loc.Get("orders_title"));
            int per = Mathf.Max(1, Balance.OrderStampsPerTier), have = g.S.OrderStamps % per;
            for (int i = 0; i < _stamps.Length; i++) _stamps[i].color = i < have ? Color.white : new Color(0, 0, 0, 0.45f);
            UiKit.SetText(_tier, Loc.F("stamps", have, per) + (g.RegularTier > 0 ? "  ·  " + Loc.F("regular_line", g.RegularTier, Pct(g.RegularTier)) : ""));
            for (int i = 0; i < _slips.Length; i++)
            {
                var s = _slips[i];
                bool on = i < g.S.Orders.Count;
                if (s.Root.gameObject.activeSelf != on) s.Root.gameObject.SetActive(on);
                if (!on) continue;
                var o = g.S.Orders[i];
                UiKit.SetText(s.Text, o.Text());
                UiKit.SetText(s.Count, o.Progress + "/" + o.Need);
                UiKit.SetFill(s.Fill, o.Progress / (float)o.Need);
                if (s.Swap.interactable != g.CanSwapOrder) s.Swap.interactable = g.CanSwapOrder;
                string key = IconKey(g, o);
                if (_line || key == s.Shown) continue;
                s.Shown = key;
                Fit(s.Icon, key, 25, 29, 42);
                Fit(s.Pay, PayIcon(o.Kind), 0, 13, 16);
                UiKit.PlaceAt(s.Pay.rectTransform, 1, 0, -65, 14, s.Pay.rectTransform.sizeDelta.x, s.Pay.rectTransform.sizeDelta.y);
            }
        }

        /// <summary>A sprite centred at (x, y) from the slip's lower left, as big as fits in the box in whole screen pixels.</summary>
        private static void Fit(Image img, string key, float x, float y, float box)
        {
            var sp = SpriteFactory.Get(key);
            img.sprite = sp;
            img.enabled = sp != null;
            if (sp == null) return;
            float c = Mathf.Max(0.01f, UiKit.CanvasScaleOf(img.transform)); // whole screen pixels per art pixel at every text size
            float k = Mathf.Max(1, (int)(box * c / Mathf.Max(sp.rect.width, sp.rect.height))) / c;
            UiKit.PlaceAt(img.rectTransform, 0, 0, x, y, sp.rect.width * k, sp.rect.height * k);
        }

        private static string IconKey(Game g, Order o)
        {
            switch (o.Kind)
            {
                case OrderKind.Hunt: return "enemy_" + o.Param; // the bestiary's portrait (sprite key = species key)
                case OrderKind.Bosses: return "icon_tag_hunt_24";
                case OrderKind.Golden: return "enemy_" + BiomeDef.ForZone(g.S.Zone).Rare.SpriteKey;
                case OrderKind.Carts: return "prop_cart";
                default: return "icon_tag_ember_24"; // a hero lighting up
            }
        }

        private static string PayIcon(OrderKind k)
        {
            return k == OrderKind.Hunt ? "prop_ore" : k == OrderKind.Bosses || k == OrderKind.Awaken ? "chest_0_closed" : "prop_coin";
        }

        private string Tip(int slot)
        {
            var g = _ui.Game;
            if (slot >= g.S.Orders.Count) return "";
            var o = g.S.Orders[slot];
            return UiKit.Rich(o.Text(), UiKit.Accent) + "  " + o.Progress + "/" + o.Need + "\n" + Loc.F("order_tip", o.PayText(g.OrderPay(o.Kind)));
        }

        public static string Pct(int tiers) { return System.Math.Round(Balance.RegularGoldBonus * 100 * tiers).ToString(); }
    }
}
