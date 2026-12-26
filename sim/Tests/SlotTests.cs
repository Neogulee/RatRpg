using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RatRpg.Core;

namespace RatRpg.Sim
{
    // F3b: the party is a row of slots; the class API is the class's home slot.
    public static class SlotTests
    {
        internal static Game Mid(ulong seed = 43)
        {
            var g = Game.NewGame(seed);
            g.S.Stage = g.S.MaxStage = g.S.BestStageEver = 9 * Balance.StagesPerZone + 2;
            g.S.HeroLevels[0] = 60; g.S.HeroLevels[1] = 50; g.S.HeroLevels[2] = 40; g.S.HeroLevels[3] = 30;
            g.S.EnsureFamily();
            g.RefreshHeroStats(true);
            return g;
        }

        /// <summary>Cut a save back to version 3: every per-slot array was one entry (or three items) per class.</summary>
        private static string AsV3(string json)
        {
            foreach (var key in new[] { "heroes", "party", "backRow", "hats", "autoWeights", "bestLv" })
                json = Regex.Replace(json, "\"" + key + "\":\\[([^\\]]*)\\]", m => "\"" + key + "\":[" + string.Join(",", m.Groups[1].Value.Split(',').Take(4)) + "]");
            for (int i = 0; i < 6; i++) json = Regex.Replace(json, "(\"equipped\":\\[.*?),null\\],\"inventory\"", "$1],\"inventory\""); // the free slots' six empty places
            return json.Replace("\"v\":" + GameState.CurrentVersion, "\"v\":3");
        }

        [Test] public static void OldSave_V3_KeepsTheFourInTheirSlots()
        {
            var g = Mid();
            var rat = g.AddMember(HeroClass.Slinger, 5, MemberTrait.Brave, KeywordTag.Hunt);
            g.AssignMember(rat);
            g.SetBackRow(HeroClass.Herbalist, true);
            g.S.HeroHats[2] = 1; g.S.HeroAutoWeights[3] = 0; g.S.BestHeroLevels[1] = 77;
            g.S.SetEquipped(HeroClass.EmberMage, ItemSlot.Charm, new Item { Id = 5, Slot = ItemSlot.Charm, Rarity = Rarity.Rare, Zone = 3 });
            g.RefreshHeroStats(false);
            string v3 = AsV3(SaveCodec.Serialize(g.S));
            A.Eq(3, Regex.Match(v3, "\"heroes\":\\[([^\\]]*)\\]").Groups[1].Value.Count(c => c == ','), "four levels in the old save");
            A.True(v3.Contains("\"v\":3"));
            var back = new Game(SaveCodec.Deserialize(v3));
            A.Eq(GameState.CurrentVersion, back.S.Version);
            A.Eq(4, back.PartySlots);
            foreach (HeroClass h in Enum.GetValues(typeof(HeroClass)))
            {
                A.Eq(g.S.HeroLevels[(int)h], back.SlotLevel((int)h));
                A.Eq(g.PartyMember(h).Id, back.SlotMember((int)h).Id);
                A.Near(g.HeroDmg(h), back.HeroDmg(h), g.HeroDmg(h) * 1e-9, "same power");
                A.Near(g.HeroMaxHp(h), back.HeroMaxHp(h), g.HeroMaxHp(h) * 1e-9, "same health");
            }
            A.True(back.InBackRow(HeroClass.Herbalist) && !back.InBackRow(HeroClass.Digger));
            A.Eq(1, back.SlotHat(2)); A.Eq(-1, back.SlotHat(4));
            A.True(!back.SlotAutoOn(3) && back.SlotAutoOn(0) && back.S.HeroAutoWeights[4] > 0);
            A.Eq(77, back.S.BestHeroLevels[1]);
            A.Eq(5L, back.SlotEquipped(3, ItemSlot.Charm).Id);
            for (int s = back.PartySlots; s < Game.MaxPartySlots; s++) A.True(back.SlotEmpty(s) && !back.SlotHired(s) && back.SlotMember(s) == null);
            A.Eq(SaveCodec.Serialize(back.S), SaveCodec.Serialize(SaveCodec.Deserialize(SaveCodec.Serialize(back.S))), "stable from then on");
        }

        [Test] public static void ClassApi_IsTheHomeSlot()
        {
            var g = Mid();
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var h = (HeroClass)i;
                A.Eq(h, g.SlotClass(i)); A.True(g.Heroes[i] == g.SlotUnit(i) && g.Heroes[i].Slot == i);
                A.True(g.SlotDmg(i) == g.HeroDmg(h) && g.SlotMaxHp(i) == g.HeroMaxHp(h) && g.SlotInterval(i) == g.HeroInterval(h));
                A.True(g.SlotCost(i, 10) == g.CostOf(h, 10) && g.SlotLevelCostN(i, 5) == g.LevelCostN(h, 5));
                A.True(g.SlotBuffActive(i) && g.LeadSlot(h) == i);
            }
            var slinger = g.AddMember(HeroClass.Slinger, 4, MemberTrait.None, null);
            A.True(!g.CanPlace(slinger, 0) && !g.PlaceMember(slinger, 0), "a home slot takes its own class only");
            A.True(!g.UnassignSlot(1), "and is never empty");
            A.True(!g.CanPlace(slinger, -1) && !g.CanPlace(slinger, 99) && !g.CanPlace(null, 1));
            A.True(g.PlaceMember(slinger, 1) && g.SlotOf(slinger) == 1);
        }

        [Test] public static void HeroEvents_CarryTheSlot()
        {
            A.Eq(-1, new GameEvent().Slot, "a bare event is about nobody");
            var g = Mid();
            g.Events.Clear(); g.S.Gold = 1e30;
            g.LevelUpSlot(2); g.SetBackRowSlot(1, true);
            for (int i = 0; i < 100; i++) g.Tick(0.2);
            foreach (var t in new[] { GameEventType.LevelUp, GameEventType.RowChanged, GameEventType.HeroAttack })
            {
                var evs = g.Events.Where(e => e.Type == t).ToList();
                A.True(evs.Count > 0, t + " fired");
                A.True(evs.All(e => e.Slot >= 0 && e.A == (int)g.SlotClass(e.Slot)), t + ": A = class, Slot = slot");
            }
            A.True(g.Events.Where(e => e.Type == GameEventType.EnemyKilled).All(e => e.Slot == -1));
        }

        [Test] public static void StripOrder_FrontRowFirst_ThenSlotNumber()
        {
            var g = Mid();
            A.Eq("0,1,2,3", string.Join(",", g.StripOrder()));
            g.SetBackRowSlot(0, true); g.SetBackRowSlot(2, true);
            A.Eq("1,3,0,2", string.Join(",", g.StripOrder()));
            g.S.HeroLevels[3] = 0; g.RefreshHeroStats(false);
            A.Eq("1,0,2", string.Join(",", g.StripOrder()), "not hired: not on the strip");
        }

        // ------------------------------------------------------------------ step 2: the expedition table

        private static Game WithTable(int level)
        {
            var g = Mid();
            g.S.Prestiges = 1; g.S.Ore = 1e9;
            for (int i = 0; i < level; i++) A.True(g.UpgradeTable());
            return g;
        }

        [Test] public static void Table_OpensTwoSeats_ForOre_AfterTheFirstMigration()
        {
            var g = Mid(); g.S.Ore = 1e9;
            A.True(!g.UpgradeTable(), "not before the first migration");
            g.S.Prestiges = 1; g.S.Ore = Balance.TableCost[0] - 1;
            A.True(!g.CanUpgradeTable());
            g.S.Ore = Balance.TableCost[0]; g.Events.Clear();
            A.True(g.UpgradeTable());
            A.Eq(0.0, g.S.Ore); A.Eq(5, g.PartySlots);
            var e = g.Events.Single(x => x.Type == GameEventType.SlotUnlocked);
            A.True(e.A == 4 && e.Slot == 4 && e.V == 1);
            A.True(g.SlotEmpty(4) && !g.SlotHired(4) && !g.SlotUnlocked(4) && !g.LevelUpSlot(4), "an empty seat trains nobody");
            g.S.Ore = 1e9;
            A.True(g.UpgradeTable()); A.True(!g.UpgradeTable() && g.TableUpgradeCost == 0, "two at most"); A.Eq(6, g.PartySlots);
            foreach (var k in new[] { "table_name", "table_desc", "table_max", "slot_opened" }) A.True(Loc.Has(k));
        }

        [Test] public static void FreeSeats_TakeAnyClass_Twice_WithACatchUpLevel()
        {
            var g = WithTable(2);
            var a = g.AddMember(HeroClass.Digger, 3, MemberTrait.None, null);
            var b = g.AddMember(HeroClass.Digger, 3, MemberTrait.None, null);
            int avg = (60 + 50 + 40 + 30) / 4, join = (int)Math.Floor(avg * Balance.EmptySlotJoinFrac);
            A.Eq(join, g.ArrivalLevel(a, 4), "preview for an empty seat");
            a.Job = CampJob.Ore;
            double dps = g.PartyDps();
            A.True(g.PlaceMember(a, 4) && g.PlaceMember(b, 5));
            A.Eq(join, g.SlotLevel(4)); A.Eq(CampJob.None, a.Job);
            A.True(g.SlotClass(4) == HeroClass.Digger && g.SlotClass(5) == HeroClass.Digger, "three diggers");
            A.True(g.Heroes[4].Alive && g.Heroes[4].Hp == g.Heroes[4].MaxHp && g.PartyDps() > dps);
            A.Eq(6, g.StripOrder().Count);
            // same price for every class in a free seat
            var mage = g.AddMember(HeroClass.EmberMage, 3, MemberTrait.None, null);
            double c = g.SlotCost(4, 10); g.PlaceMember(mage, 4);
            A.Near(c, g.SlotCost(4, 10), c * 1e-9); A.Eq(join, g.SlotLevel(4), "a swap keeps the seat's level");
            A.Eq(join, a.Level); A.True(!g.InParty(a));
            // out and back: the level comes along, the gear goes to someone else or the bag
            var charm = new Item { Id = 900, Slot = ItemSlot.Charm, Rarity = Rarity.Rare, Zone = 3 };
            g.EquipSlot(4, charm);
            g.Events.Clear();
            A.True(g.UnassignSlot(4) && g.SlotEmpty(4) && !g.InParty(mage) && mage.Level == join);
            A.True(g.Events.Any(e => e.Type == GameEventType.MemberAssigned && e.Slot == 4 && e.V == 0));
            A.True(g.SlotEquipped(4, ItemSlot.Charm) == null && (g.S.Inventory.Contains(charm) || g.S.Equipped.Contains(charm)));
            A.Eq(5, g.StripOrder().Count);
        }

        [Test] public static void ClassBuffs_CountOnce_FromTheHighestLevel()
        {
            var g = WithTable(1);
            double mark = g.SlingerMark;
            var s = g.AddMember(HeroClass.Slinger, 3, MemberTrait.None, null);
            g.PlaceMember(s, 4);
            A.True(g.SlotLevel(4) < 50); A.Near(mark, g.SlingerMark, 1e-12, "a lower one adds nothing");
            A.True(g.SlotBuffActive(1) && !g.SlotBuffActive(4));
            g.S.HeroLevels[4] = 100; g.RefreshHeroStats(false);
            A.True(g.SlingerMark > mark && g.SlotBuffActive(4) && !g.SlotBuffActive(1));
        }

        [Test] public static void Swap_TradesRats_NotGear()
        {
            var g = WithTable(1);
            var home = g.SlotMember(1);
            var s = g.AddMember(HeroClass.Slinger, 5, MemberTrait.None, null); g.PlaceMember(s, 4);
            var charm = new Item { Id = 901, Slot = ItemSlot.Charm, Rarity = Rarity.Rare, Zone = 3 }; g.EquipSlot(1, charm);
            int free = g.SlotLevel(4);
            A.True(g.SwapSlots(1, 4));
            A.True(g.SlotMember(1) == s && g.SlotMember(4) == home && g.SlotLevel(1) == free && g.SlotLevel(4) == 50);
            A.True(g.SlotEquipped(1, ItemSlot.Charm) == charm);
            A.True(!g.CanSwapSlots(0, 4), "a slinger can't take the digger's home slot");
            g.UnassignSlot(4); A.True(!g.CanSwapSlots(1, 4), "a home slot can't stand empty");
        }

        [Test] public static void FreeSeats_SurviveMigration_AndSaves()
        {
            var g = WithTable(2);
            var s = g.AddMember(HeroClass.Slinger, 4, MemberTrait.None, KeywordTag.Hunt); g.PlaceMember(s, 5); // seat 4 stays empty
            g.SetBackRowSlot(5, true); g.S.HeroLevels[5] = 44;
            var back = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(g.S)));
            A.Eq(6, back.PartySlots); A.True(back.SlotEmpty(4) && back.SlotMember(5).Id == s.Id && back.InBackRowSlot(5));
            A.Eq(44, back.SlotLevel(5)); A.Eq(HeroClass.Slinger, back.SlotClass(5));
            A.Near(g.SlotDmg(5), back.SlotDmg(5), g.SlotDmg(5) * 1e-9);
            // a broken save: one rat in two seats, a closed seat with someone in it
            var st = SaveCodec.Deserialize(SaveCodec.Serialize(g.S)); st.Party[4] = s.Id; st.Party[5] = s.Id; st.ExpeditionTable = 1; st.Sanitize();
            A.True(st.Party[4] == s.Id && st.Party[5] == 0 && st.HeroLevels[5] == 0);
            // gear stays with its seat through a migration
            var charm = new Item { Id = 902, Slot = ItemSlot.Charm, Rarity = Rarity.Rare, Zone = 3 }; g.EquipSlot(5, charm);
            g.S.MaxStage = Balance.PrestigeMinZone * Balance.StagesPerZone + 1; g.S.RunGoldEarned = 1e30;
            A.True(g.Prestige());
            A.Eq(6, g.PartySlots); A.True(g.SlotMember(5) == s && g.SlotLevel(5) == 1 && g.Heroes[5].Alive, "sets out at once, like the first digger");
            A.True(g.SlotEquipped(5, ItemSlot.Charm) == charm);
            for (int i = 0; i < 3000; i++) g.Tick(0.2);
            A.True(g.SlotLevel(5) > 1 && g.S.BestHeroLevels[5] >= g.SlotLevel(5), "auto-training reaches the seat");
            A.True(g.Heroes.All(u => !double.IsNaN(u.Hp)));
        }

        [Test] public static void Bots_FillTheSeats()
        {
            var g = WithTable(2);
            var weak = g.AddMember(HeroClass.Slinger, 2, MemberTrait.None, null);
            AutoPlayer.ManageRoster(g, AutoPlayer.RosterStrategy.None, new Rng(1));
            A.True(g.SlotMember(4) == weak && g.SlotEmpty(5), "even hands-off players seat someone");
            var strong = g.AddMember(HeroClass.Slinger, 5, MemberTrait.None, null);
            AutoPlayer.ManageRoster(g, AutoPlayer.RosterStrategy.BestStars, new Rng(1));
            A.True(g.InParty(strong));
        }
    }
}
