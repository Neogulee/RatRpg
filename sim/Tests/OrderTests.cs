using System;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    // The regulars' order board (Game.Orders.cs).
    public static class OrderTests
    {
        private static Game AtZone(int zone, ulong seed = 71)
        {
            var g = Game.NewGame(seed);
            g.S.Stage = g.S.MaxStage = g.S.BestStageEver = (zone - 1) * Balance.StagesPerZone + 2;
            for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 60;
            g.S.AutoLevel = false;
            g.S.EnsureFamily(); g.RefreshHeroStats(true); g.ResetCombat();
            return g;
        }

        private static void Put(Game g, int slot, OrderKind k, int need, string species = null)
        {
            g.S.Orders[slot] = new Order { Kind = k, Need = need, Param = species };
        }

        [Test] public static void Orders_OpenAtZone6_ThreeDistinctKinds()
        {
            var g = AtZone(5);
            g.Tick(0.05);
            A.Eq(0, g.S.Orders.Count, "closed before zone 6");
            for (ulong s = 1; s <= 20; s++)
            {
                g = AtZone(6, s);
                g.Tick(0.05);
                A.Eq(3, g.S.Orders.Count);
                A.Eq(3, g.S.Orders.Select(o => o.Kind).Distinct().Count(), "never two of a kind");
                A.Eq(3, g.Events.Count(e => e.Type == GameEventType.OrderPosted));
                A.True(g.S.Orders.All(o => o.Need > 0 && o.Progress == 0 && Order.Valid(o)));
            }
        }

        [Test] public static void Orders_FillFromPlay_PayOnce_AndRepost()
        {
            Balance.OreChancePerKill = 0; Balance.ItemDropChance = 0; Balance.BossItemDropChance = 0; // the only ore is the order's
            var g = AtZone(6);
            g.Tick(0.05);
            string species = BiomeDef.ForZone(6).Enemies[0].Key;
            Put(g, 0, OrderKind.Hunt, 3, species); Put(g, 1, OrderKind.Golden, 99); Put(g, 2, OrderKind.Carts, 99);
            double seen0; g.S.Bestiary.TryGetValue(species, out seen0);
            double ore0 = g.S.Ore;
            g.Events.Clear();
            for (int i = 0; i < 20000 && !g.Events.Any(e => e.Type == GameEventType.OrderDone); i++) g.Tick(0.05);
            A.Eq(1, g.Events.Count(e => e.Type == GameEventType.OrderDone), "paid once");
            A.True(g.S.Bestiary[species] - seen0 >= 3, "filled by real kills");
            A.Eq(1, g.S.OrderStamps);
            double want = Math.Round(Balance.OrderOreBase * (1 + Balance.OrderOrePerZone * (g.S.Zone - 1)));
            A.Near(want, g.S.Ore - ore0, 1e-9, "ore by the formula");
            A.True(g.S.Orders[0].Kind != OrderKind.Hunt, "another kind took the slot");
            A.Eq(0, g.S.Orders[0].Progress, "nothing carried over");
            double amount;
            var told = Order.FromEvent(g.Events.First(e => e.Type == GameEventType.OrderDone).S, out amount);
            A.True(told != null && told.Kind == OrderKind.Hunt && told.Param == species && told.Need == 3);
            A.Near(want, amount, 1e-9);
        }

        [Test] public static void Orders_StampsMakeTiers_GoldAndGuest()
        {
            var g = AtZone(6);
            g.Tick(0.05);
            Put(g, 0, OrderKind.Bosses, 5); Put(g, 1, OrderKind.Golden, 99); Put(g, 2, OrderKind.Carts, 99);
            g.S.OrderStamps = Balance.OrderStampsPerTier - 1;
            A.Eq(0, g.RegularTier);
            double gold0 = g.GoldMult; int rats0 = g.Members.Count;
            g.S.Orders[0].Progress = 5;
            g.Events.Clear();
            g.Tick(0.05);
            A.Eq(1, g.RegularTier);
            A.Near(1 + Balance.RegularGoldBonus, g.GoldMult / gold0, 1e-9);
            A.Eq(rats0 + 1, g.Members.Count, "a regular moved in");
            A.True(g.Members.Last().Stars >= 3);
            A.Eq(1, g.Events.Count(e => e.Type == GameEventType.RegularTierUp && e.A == 1 && e.V == 1));
        }

        [Test] public static void Orders_Swap_HasCooldown()
        {
            var g = AtZone(6);
            A.True(!g.CanSwapOrder, "nothing to swap yet");
            g.Tick(0.05);
            var before = g.S.Orders[1].Kind;
            g.S.Orders[1].Progress = 1;
            A.True(g.SwapOrder(1));
            A.True(g.S.Orders[1].Kind != before && g.S.Orders[1].Progress == 0);
            A.Eq(3, g.S.Orders.Select(o => o.Kind).Distinct().Count());
            A.True(!g.CanSwapOrder && !g.SwapOrder(0), "one swap per half hour");
            g.S.PlayTime += Balance.OrderSwapSeconds - 1;
            A.True(!g.CanSwapOrder);
            g.S.PlayTime += 2;
            A.True(g.CanSwapOrder);
        }

        [Test] public static void Orders_OwnDice_FightUnchanged()
        {
            Balance.OrderGoldSeconds = 0; Balance.OrderKeys = 0; Balance.OrderOreBase = 0; Balance.RegularGoldBonus = 0; Balance.RegularGuestTiers = new int[0];
            Balance.OrderHuntNeeds = new[] { 10 }; Balance.OrderAwakenNeeds = new[] { 2 }; // many orders in half an hour
            Func<int, Game> play = firstZone =>
            {
                Balance.OrderFirstZone = firstZone;
                var g = AtZone(8, 4711);
                for (int i = 0; i < 30 * 60 * 10; i++)
                {
                    g.Tick(0.1);
                    if (g.CartVisible) g.ClickCart();
                    if (i % 100 == 0) AutoPlayer.SpendGold(g);
                }
                return g;
            };
            var on = play(6); var off = play(100000);
            A.True(on.S.OrderStamps >= 3, "orders were filled: " + on.S.OrderStamps);
            A.Eq(0, off.S.OrderStamps);
            A.Eq(off.S.BestStageEver, on.S.BestStageEver);
            A.Eq(off.S.LifetimeGold, on.S.LifetimeGold);
            A.Eq(off.Rng.State, on.Rng.State);
        }

        [Test] public static void Orders_SaveRoundTrip_OldSaveStartsEmpty_SanitizeClamps()
        {
            var g = AtZone(6);
            g.Tick(0.05);
            Put(g, 0, OrderKind.Hunt, 60, "slug"); g.S.Orders[0].Param = BiomeDef.All[0].Enemies[0].Key; g.S.Orders[0].Progress = 7;
            Put(g, 1, OrderKind.Golden, 2); Put(g, 2, OrderKind.Carts, 3);
            g.S.OrderStamps = 13; g.S.OrderSwapAt = g.S.PlayTime + 100;
            var b = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(3, b.Orders.Count);
            A.Eq(OrderKind.Hunt, b.Orders[0].Kind); A.Eq(g.S.Orders[0].Param, b.Orders[0].Param); A.Eq(60, b.Orders[0].Need); A.Eq(7, b.Orders[0].Progress);
            A.Eq(13, b.OrderStamps); A.Near(g.S.OrderSwapAt, b.OrderSwapAt, 1e-9);

            // a save from before the board: nothing there, and the first tick fills it
            string json = SaveCodec.Serialize(g.S).Replace("\"orders\"", "\"x1\"").Replace("\"stamps\"", "\"x2\"").Replace("\"orderSwapAt\"", "\"x3\"");
            var old = SaveCodec.Deserialize(json);
            A.Eq(0, old.Orders.Count); A.Eq(0, old.OrderStamps); A.Eq(0.0, old.OrderSwapAt);
            var og = new Game(old); og.Tick(0.05);
            A.Eq(3, og.S.Orders.Count);

            // damage
            var s = g.S;
            s.Orders.Clear();
            s.Orders.Add(new Order { Kind = OrderKind.Hunt, Param = "no_such_rat", Need = 5 });
            s.Orders.Add(new Order { Kind = (OrderKind)77, Need = 5 });
            s.Orders.Add(null);
            s.Orders.Add(new Order { Kind = OrderKind.Bosses, Need = -4, Progress = 900, Idle = double.NaN });
            s.Orders.Add(new Order { Kind = OrderKind.Bosses, Need = 5 });
            s.OrderStamps = -3; s.OrderSwapAt = 1e18;
            s.Sanitize();
            A.Eq(1, s.Orders.Count, "unknown species, kinds, doubles and holes are dropped");
            A.Eq(1, s.Orders[0].Need); A.Eq(1, s.Orders[0].Progress); A.Eq(0.0, s.Orders[0].Idle);
            A.Eq(0, s.OrderStamps); A.True(s.OrderSwapAt <= s.PlayTime + Balance.OrderSwapSeconds);
        }

        [Test] public static void Orders_ThatNeverMove_AreReplaced()
        {
            var g = AtZone(6);
            g.Tick(0.05);
            Put(g, 0, OrderKind.Hunt, 60, BiomeDef.ForZone(20).Enemies[0].Key); // lives in another biome
            Put(g, 1, OrderKind.Golden, 99); Put(g, 2, OrderKind.Carts, 99);
            g.S.Orders[0].Idle = Balance.OrderStaleSeconds - 1;
            for (int i = 0; i < 30; i++) g.Tick(0.05);
            A.True(g.S.Orders[0].Kind != OrderKind.Hunt, "a new order by itself");
            A.Eq(0, g.S.OrderStamps, "but no stamp for it");
        }
    }
}
