// CORE-10: fields Sanitize does not look at. Each of these loads today and then throws (or makes numbers infinite).
// Failed before the fix.
using System;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core10Tests
    {
        private static GameState Base()
        {
            var s = new GameState { RngState = 99 };
            s.Prestiges = 6; s.Acorns = 5000; s.Stage = 205; s.MaxStage = 205; s.BestStageEver = 400;
            s.HeroLevels = new[] { 400, 400, 400, 400, 0, 0 }; s.PlayTime = 72000; s.RunTime = 600;
            return s;
        }
        private static GameState Reload(GameState s) { return SaveCodec.Deserialize(SaveCodec.Serialize(s)); }
        private static string Try(Action a) { try { a(); return "ok"; } catch (Exception e) { return e.GetType().Name; } }

        [Test] public static void EditedSave_LegacyChestCardOutOfRange_StillOpens()
        {
            var s = Base(); s.ChestOffer.Add(new Item { Id = 6, Slot = (ItemSlot)7, Rarity = (Rarity)9, Zone = 1, MainPct = 10 });
            A.Eq("ok", Try(() => { var g = new Game(Reload(s)); for (int i = 0; i < 100; i++) g.Tick(0.05); }), "chestOffer item with slot 7 / rarity 9:");
        }

        [Test] public static void EditedSave_HeirloomHeroOutOfRange_DoesNotCrashAMigration()
        {
            var s = Base(); s.HeirloomPending = new Item { Id = 5, Slot = ItemSlot.Weapon, Rarity = Rarity.Epic, Zone = 1, MainPct = 10 }; s.HeirloomHero = 99; s.RunGoldEarned = 1e14;
            A.Eq("ok", Try(() => { var g = new Game(Reload(s)); g.Prestige(); for (int i = 0; i < 100; i++) g.Tick(0.05); }), "heirloomHero 99:");
        }

        [Test] public static void EditedSave_BoardRatOfUnknownClass_CannotBreakTheBurrow()
        {
            var s = Base(); s.Board.Add(new Member { Class = (HeroClass)99, Stars = 2, NameIndex = 3 });
            A.Eq("ok", Try(() => { var g = new Game(Reload(s)); g.Recruit(0); g.Bench(); for (int i = 0; i < 100; i++) g.Tick(0.05); SaveCodec.Serialize(g.S); }), "board rat with class 99:");
        }

        [Test] public static void EditedSave_PendingHeirloomIsSanitized()
        {
            var s = Base(); s.HeirloomPending = new Item { Id = 5, Slot = (ItemSlot)7, Rarity = (Rarity)9, Zone = 1, MainPct = 10 }; s.HeirloomHero = 0;
            var re = Reload(s);
            A.True((int)re.HeirloomPending.Slot <= 2 && (int)re.HeirloomPending.Rarity <= 4, "heirloomPending kept slot " + (int)re.HeirloomPending.Slot + " rarity " + (int)re.HeirloomPending.Rarity);
        }

        [Test] public static void EditedSave_CannotMakeNumbersInfinite()
        {
            var s = Base(); s.Relics = 100000; s.Buildings[(int)BuildingType.Granary] = 10000;
            for (int i = 0; i < 1000; i++) s.Achievements.Add("zone_2");
            var g = new Game(Reload(s));
            A.True(!double.IsInfinity(g.RelicPower), "relic power is infinite (relics kept as " + g.S.Relics + ")");
            A.True(g.OfflineCapSeconds <= 72 * 3600, "offline cap " + g.OfflineCapSeconds / 3600 + " h = " + g.OfflineCapSeconds / 0.25 + " ticks in one frame");
            A.True(g.AchievementCount <= AchievementDef.All.Length, "achievements counted " + g.AchievementCount + " of " + AchievementDef.All.Length + " that exist");
        }

        // since the party has six slots (F3b-1) an odd card or rat no longer throws by itself: check the values too
        [Test] public static void EditedSave_CardsAndBoardRatsComeBackInRange()
        {
            var s = Base();
            s.ChestOffer.Add(new Item { Id = 6, Slot = (ItemSlot)7, Rarity = (Rarity)9, Zone = 1, MainPct = 10 });
            s.Board.Add(new Member { Class = (HeroClass)99, Stars = 2, NameIndex = 3 });
            s.Board.Add(new Member { Class = HeroClass.Slinger, Stars = 77, NameIndex = 4, Trait = (MemberTrait)50, Look = int.MinValue });
            s.HeirloomHero = 99;
            var re = Reload(s);
            A.True((int)re.ChestOffer[0].Slot <= 2 && (int)re.ChestOffer[0].Rarity <= 4, "card slot " + (int)re.ChestOffer[0].Slot + " rarity " + (int)re.ChestOffer[0].Rarity);
            A.True(re.Board.Count == 2 && re.Board[0].Class == HeroClass.Digger, "the rat of no known class becomes one of the first, as in the burrow");
            A.True(re.Board[1].Stars == MemberDef.MaxStars && re.Board[1].Trait == MemberTrait.None && re.Board[1].Look == 0, "the other one is in range");
            A.Eq(-1, re.HeirloomHero);
        }

        [Test] public static void EditedSave_ClocksAndItemIdsStayUsable()
        {
            var s = Base(); s.BoardRefreshAt = 1e300; s.Nursery.Add(1e300); s.NextItemId = 50;
            s.Inventory.Add(new Item { Id = 50, Slot = ItemSlot.Charm, Rarity = Rarity.Epic, Zone = 1 });
            var re = Reload(s);
            A.True(re.BoardRefreshAt <= re.PlayTime + Balance.BoardRefreshSeconds, "the board refreshes at " + re.BoardRefreshAt);
            A.True(re.Nursery[0] <= re.PlayTime, "the pup came home at " + re.Nursery[0]);
            A.Eq(51L, re.NextItemId, "next item id:");
            s.PlayTime = 1e300;
            var g = new Game(Reload(s)); double t = g.S.PlayTime; g.Tick(0.05);
            A.True(g.S.PlayTime > t, "time stands still at " + t);
        }
    }
}
