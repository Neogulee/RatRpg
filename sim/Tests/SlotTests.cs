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
    }
}
