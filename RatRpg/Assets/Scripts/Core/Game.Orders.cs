using System;
using System.Collections.Generic;
using System.Globalization;

namespace RatRpg.Core
{
    /// <summary>What a regular asks for (12-25). Append only: the number is saved.</summary>
    public enum OrderKind { Hunt = 0, Bosses = 1, Golden = 2, Carts = 3, Awaken = 4 }

    /// <summary>One order on the regulars' board.</summary>
    public sealed class Order
    {
        public const int KindCount = 5;

        public OrderKind Kind;
        public string Param;     // Hunt: the species key
        public int Need = 1;
        public int Progress;
        public double Idle;      // seconds since it last moved while it could have (see Balance.OrderStaleSeconds)

        public bool Full { get { return Progress >= Need; } }

        public static bool Valid(Order o)
        {
            if (o == null || (int)o.Kind < 0 || (int)o.Kind >= KindCount) return false;
            return o.Kind != OrderKind.Hunt || (o.Param != null && BiomeDef.IsKnownEnemy(o.Param));
        }

        /// <summary>"Slug 120" / "Beat 10 bosses": the order in words.</summary>
        public string Text()
        {
            return Kind == OrderKind.Hunt ? Loc.F("order_0", Loc.EnemyName(Param), Need) : Loc.F("order_" + (int)Kind, Need);
        }

        /// <summary>What it pays, in words (amount as given by <see cref="Game.OrderPay"/>).</summary>
        public string PayText(double amount)
        {
            string key = Kind == OrderKind.Hunt ? "order_pay_ore" : Kind == OrderKind.Bosses || Kind == OrderKind.Awaken ? "order_pay_keys" : "order_pay_gold";
            return Loc.F(key, NumberFormat.Short(amount));
        }

        /// <summary>The OrderDone event's S: enough to tell the story after the board has moved on.</summary>
        public string EventText(double amount)
        {
            return (int)Kind + ":" + Param + ":" + Need.ToString(CultureInfo.InvariantCulture) + ":" + amount.ToString("R", CultureInfo.InvariantCulture);
        }

        /// <summary>Reads <see cref="EventText"/> back; null if it is something else.</summary>
        public static Order FromEvent(string s, out double amount)
        {
            amount = 0;
            var p = (s ?? "").Split(':');
            int kind, need;
            if (p.Length != 4 || !int.TryParse(p[0], out kind) || !int.TryParse(p[2], out need)
                || !double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out amount)) return null;
            var o = new Order { Kind = (OrderKind)kind, Param = p[1], Need = need, Progress = need };
            return Valid(o) ? o : null;
        }
    }

    // The regulars' order board (12-25). Three orders always hang there; what the brigade does anyway fills them, a full one
    // pays by itself and the next goes up. Nothing to press (the selection rule, notes/README.md) — a visitor may swap one
    // order every half hour. Every order is a stamp; a full card of stamps is a regulars' tier (gold, sometimes a new rat).
    // The board has its own dice (_orderRng): it never moves the fight's.
    public sealed partial class Game
    {
        private readonly Rng _orderRng;
        /// <summary>Off in the simulator's "what are orders worth" runs only.</summary>
        public bool OrdersEnabled = true;

        public bool OrdersUnlocked { get { return OrdersEnabled && ZoneOf(S.BestStageEver) >= Balance.OrderFirstZone; } }
        public int RegularTier { get { return S.OrderStamps / Math.Max(1, Balance.OrderStampsPerTier); } }
        private double RegularGoldMult { get { return 1 + Balance.RegularGoldBonus * RegularTier; } }

        /// <summary>What an order would pay now: ore, chest keys or gold, by its kind.</summary>
        public double OrderPay(OrderKind k)
        {
            switch (k)
            {
                case OrderKind.Hunt: return Math.Round(Balance.OrderOreBase * (1 + Balance.OrderOrePerZone * (S.Zone - 1)));
                case OrderKind.Bosses: case OrderKind.Awaken: return Balance.OrderKeys;
                default: return Math.Max(GoldPerSecEma, GoldPerKill(S.Stage) * 0.5) * Balance.OrderGoldSeconds;
            }
        }

        /// <summary>Something an order may be waiting for happened. Paying waits for the next tick, so this is safe mid-fight.</summary>
        private void OrderProgress(OrderKind kind, string species = null)
        {
            for (int i = 0; i < S.Orders.Count; i++)
            {
                var o = S.Orders[i];
                if (o.Kind != kind || o.Full || (kind == OrderKind.Hunt && o.Param != species)) continue;
                o.Progress++;
                o.Idle = 0;
            }
        }

        private void TickOrders(double dt)
        {
            if (!OrdersUnlocked) return;
            while (S.Orders.Count < Balance.OrderSlots && S.Orders.Count < Order.KindCount) { S.Orders.Add(null); PostOrder(S.Orders.Count - 1, null); }
            for (int i = 0; i < S.Orders.Count; i++)
            {
                var o = S.Orders[i];
                if (o.Full) { PayOrder(i); continue; }
                if (!Offline || (o.Kind != OrderKind.Golden && o.Kind != OrderKind.Carts)) o.Idle += dt; // those two never come while away
                if (o.Idle >= Balance.OrderStaleSeconds) PostOrder(i, o.Kind);
            }
        }

        private void PayOrder(int slot)
        {
            var o = S.Orders[slot];
            double pay = OrderPay(o.Kind);
            int before = RegularTier;
            S.OrderStamps++;
            Emit(GameEventType.OrderDone, slot, S.OrderStamps, o.EventText(pay));
            PostOrder(slot, o.Kind);
            switch (o.Kind)
            {
                case OrderKind.Hunt: GainOre(pay, OreSource.Orders); break;
                case OrderKind.Bosses:
                case OrderKind.Awaken:
                    S.ChestKeys += pay;
                    while (S.ChestKeys >= Balance.ChestKeysNeeded) { S.ChestKeys -= Balance.ChestKeysNeeded; GainChest(S.Zone); }
                    break;
                default: AddGold(pay); break;
            }
            if (RegularTier > before) RegularsTierUp();
        }

        private void RegularsTierUp()
        {
            Member guest = null;
            if (Array.IndexOf(Balance.RegularGuestTiers, RegularTier) >= 0) guest = Join(RollRecruit(Balance.RegularStarWeights)); // no room: acorns, like any newcomer
            Emit(GameEventType.RegularTierUp, RegularTier, guest != null ? 1 : 0);
        }

        /// <summary>A new order in a slot: a kind no other slot has, and not the one that just left.</summary>
        private void PostOrder(int slot, OrderKind? leaving)
        {
            var free = new List<OrderKind>();
            for (int k = 0; k < Order.KindCount; k++)
            {
                bool used = leaving.HasValue && (int)leaving.Value == k;
                for (int i = 0; i < S.Orders.Count; i++) if (i != slot && S.Orders[i] != null && (int)S.Orders[i].Kind == k) used = true;
                if (!used) free.Add((OrderKind)k);
            }
            var o = new Order { Kind = free[_orderRng.Range(0, free.Count)] };
            int[] needs;
            switch (o.Kind)
            {
                case OrderKind.Hunt:
                    needs = Balance.OrderHuntNeeds;
                    var biome = BiomeDef.ForZone(S.Zone);
                    o.Param = biome.Enemies[_orderRng.Range(0, SpeciesOpen(biome, S.Zone))].Key; // one that roams here now
                    break;
                case OrderKind.Bosses: needs = Balance.OrderBossNeeds; break;
                case OrderKind.Golden: needs = Balance.OrderGoldenNeeds; break;
                case OrderKind.Carts: needs = Balance.OrderCartNeeds; break;
                default: needs = Balance.OrderAwakenNeeds; break;
            }
            o.Need = Math.Max(1, (int)Math.Ceiling(_orderRng.Pick(needs) * (S.OrderStamps < Balance.OrderEasyStamps ? Balance.OrderEasyFrac : 1)));
            S.Orders[slot] = o;
            Emit(GameEventType.OrderPosted, slot, o.Need, (int)o.Kind + ":" + o.Param);
        }

        /// <summary>Seconds of play until an order may be swapped by hand again (0 = now).</summary>
        public double OrderSwapIn { get { return Math.Max(0, S.OrderSwapAt - S.PlayTime); } }
        public bool CanSwapOrder { get { return OrdersUnlocked && S.Orders.Count > 0 && OrderSwapIn <= 0; } }

        /// <summary>Trade one order for another kind (progress is lost).</summary>
        public bool SwapOrder(int slot)
        {
            if (!CanSwapOrder || slot < 0 || slot >= S.Orders.Count || S.Orders[slot].Full) return false;
            S.OrderSwapAt = S.PlayTime + Balance.OrderSwapSeconds;
            PostOrder(slot, S.Orders[slot].Kind);
            return true;
        }
    }
}
