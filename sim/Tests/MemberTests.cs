using System;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    // F1: the burrow family — members, the founders conversion, swapping, stars, quirks, tags.
    public static class MemberTests
    {
        private static Game Mid()
        {
            var g = Game.NewGame(41);
            g.S.Stage = g.S.MaxStage = g.S.BestStageEver = 9 * Balance.StagesPerZone + 2;
            g.S.HeroLevels[0] = 60; g.S.HeroLevels[1] = 50; g.S.HeroLevels[2] = 40; g.S.HeroLevels[3] = 0;
            g.S.EnsureFamily();
            g.RefreshHeroStats(true);
            return g;
        }

        [Test] public static void NewGame_HasTheFoundingFour()
        {
            var g = Game.NewGame(1);
            A.Eq(HeroDef.Count, g.Members.Count);
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var m = g.PartyMember((HeroClass)i);
                A.True(m != null && (int)m.Class == i && m.Stars == 3 && m.Trait == MemberTrait.None && !m.Tag.HasValue && m.NameIndex == -1);
                A.Eq(Loc.HeroName((HeroClass)i), MemberDef.NameOf(m));
            }
            A.Eq(0, g.Bench().Count);
        }

        [Test] public static void OldSave_BecomesFourMembers_WithTheirLevels()
        {
            var g = Mid();
            string json = SaveCodec.Serialize(g.S);
            // strip the family to look like a v2 save
            string v2 = System.Text.RegularExpressions.Regex.Replace(json, "\"members\":\\[.*?\\],", "");
            v2 = System.Text.RegularExpressions.Regex.Replace(v2, "\"party\":\\[.*?\\],", "");
            v2 = System.Text.RegularExpressions.Regex.Replace(v2, "\"nextMember\":[0-9.]+,?", "");
            v2 = v2.Replace("\"v\":" + GameState.CurrentVersion, "\"v\":2");
            A.True(!v2.Contains("\"members\"") && !v2.Contains("\"party\""), "stripped");
            var old = SaveCodec.Deserialize(v2);
            A.Eq(GameState.CurrentVersion, old.Version);
            A.Eq(4, old.Members.Count);
            var og = new Game(old);
            A.Eq(60, og.LevelOf(og.PartyMember(HeroClass.Digger)));
            A.Eq(40, og.LevelOf(og.PartyMember(HeroClass.Herbalist)));
            A.True(old.Members.All(m => m.Stars == 3 && m.Trait == MemberTrait.None && !m.Tag.HasValue));
            A.Near(g.HeroDmg(HeroClass.Slinger), og.HeroDmg(HeroClass.Slinger), 1e-9, "same power after conversion");
        }

        [Test] public static void Roundtrip_KeepsMembersAndParty()
        {
            var g = Mid();
            var m = g.AddMember(HeroClass.Slinger, 4, MemberTrait.Nimble, KeywordTag.Swarm);
            var back = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(g.S)));
            A.Eq(5, back.Members.Count);
            var bm = back.Members.First(x => x.Id == m.Id);
            A.True(bm.Class == HeroClass.Slinger && bm.Stars == 4 && bm.Trait == MemberTrait.Nimble && bm.Tag == KeywordTag.Swarm && bm.NameIndex == m.NameIndex);
            A.True(!back.InParty(bm));
            A.Eq(50, back.LevelOf(back.PartyMember(HeroClass.Slinger)));
        }

        [Test] public static void Swap_MovesLevels_WithCatchUp_AndBack()
        {
            var g = Mid();
            var founder = g.PartyMember(HeroClass.Slinger);
            var rookie = g.AddMember(HeroClass.Slinger, 3, MemberTrait.None, null);
            A.True(g.Events.Any(e => e.Type == GameEventType.MemberJoined));
            int catchUp = (int)Math.Floor(50 * Balance.MemberCatchUpFrac);
            A.Eq(catchUp, g.ArrivalLevel(rookie), "preview");
            A.True(g.AssignMember(rookie));
            A.True(g.InParty(rookie) && !g.InParty(founder));
            A.Eq(50, founder.Level, "the founder keeps her level on the bench");
            A.Eq(catchUp, g.LevelOf(rookie), "catch-up: most of the slot's level");
            g.S.HeroLevels[(int)HeroClass.Slinger] += 5; // trains a bit
            A.True(g.AssignMember(founder));
            A.Eq(Math.Max(50, (int)Math.Floor((catchUp + 5) * Balance.MemberCatchUpFrac)), g.LevelOf(founder));
            A.Eq(catchUp + 5, rookie.Level);
            A.True(!g.AssignMember(founder), "already there");
            // an unhired class slot stays unhired (no free hire by swapping)
            var mage = g.AddMember(HeroClass.EmberMage, 5, MemberTrait.None, null);
            A.True(g.AssignMember(mage));
            A.Eq(0, g.LevelOf(mage));
            A.True(!g.S.IsHired(HeroClass.EmberMage));
        }

        [Test] public static void TagSpecialist_And_RosterBots()
        {
            var g = Mid();
            var it = new Item { Id = 77, Slot = ItemSlot.Charm, Rarity = Rarity.Rare, Zone = 1 }; it.Keywords.Add(Keyword.HuntBoss);
            g.S.SetEquipped(HeroClass.Digger, ItemSlot.Charm, it); g.RefreshHeroStats(false);
            var kw = typeof(Game).GetMethod("Kw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            double plain = (double)kw.Invoke(g, new object[] { g.Heroes[0], Keyword.HuntBoss });
            var hunter = g.AddMember(HeroClass.Digger, 3, MemberTrait.None, KeywordTag.Hunt); hunter.Level = 60;
            g.AssignMember(hunter);
            double spec = (double)kw.Invoke(g, new object[] { g.Heroes[0], Keyword.HuntBoss });
            A.True(spec > plain * Balance.MemberTagSpecialist * 0.99, "a hunt rat wields hunt keywords x" + Balance.MemberTagSpecialist + " (and its tag adds to the count)");
            // bots: best stars takes the 5-star; none touches nothing
            var b = Mid();
            var star5 = b.AddMember(HeroClass.Slinger, 5, MemberTrait.None, null);
            A.Eq(0, AutoPlayer.ManageRoster(b, AutoPlayer.RosterStrategy.None, new Rng(1)));
            A.True(!b.InParty(star5));
            double ratio = 0;
            A.True(AutoPlayer.ManageRoster(b, AutoPlayer.RosterStrategy.BestStars, new Rng(1), (x, y) => ratio = y / x) >= 1);
            A.True(b.InParty(star5) && ratio > 1, "stronger after the swap: " + ratio);
            A.True(b.Bench().All(m => m.Job != CampJob.None) || b.Bench().Count > 3 * Balance.CampJobMax, "bench put to work");
        }

        [Test] public static void Stars_Traits_Tags_DoSomething()
        {
            var g = Mid();
            double dmg = g.HeroDmg(HeroClass.Digger), hp = g.HeroMaxHp(HeroClass.Digger), iv = g.HeroInterval(HeroClass.Digger);
            double cost = g.CostOf(HeroClass.Digger, 60);
            var star5 = g.AddMember(HeroClass.Digger, 5, MemberTrait.Stubborn, KeywordTag.Stone);
            star5.Level = 60;
            g.AssignMember(star5);
            A.Near(dmg * MemberDef.StarMult(5), g.HeroDmg(HeroClass.Digger), dmg * 1e-9);
            A.Near(hp * MemberDef.StarMult(5) * (1 + Balance.TraitStubbornHp), g.HeroMaxHp(HeroClass.Digger), hp * 1e-9);
            A.Eq(1, g.TagCount(KeywordTag.Stone), "member tag counts toward synergy");
            var quick = g.AddMember(HeroClass.Digger, 3, MemberTrait.Nimble, null); quick.Level = 60; g.AssignMember(quick);
            A.Near(iv / (1 + Balance.TraitNimbleSpeed), g.HeroInterval(HeroClass.Digger), 1e-9);
            A.Eq(0, g.TagCount(KeywordTag.Stone), "tag leaves with the member");
            var cur = g.AddMember(HeroClass.Digger, 3, MemberTrait.Curious, null); cur.Level = 60; g.AssignMember(cur);
            A.Near(cost * (1 - Balance.TraitCuriousDiscount), g.CostOf(HeroClass.Digger, 60), cost * 1e-9);
            A.True(MemberDef.StarMult(3) == 1 && MemberDef.StarMult(1) < 1 && MemberDef.StarMult(5) > 1);
            for (int t = 0; t < MemberDef.TraitCount; t++)
            {
                A.True(Loc.Get(MemberDef.TraitLocKey((MemberTrait)t)) != MemberDef.TraitLocKey((MemberTrait)t));
                A.True(Loc.Get(MemberDef.TraitDescLocKey((MemberTrait)t)) != MemberDef.TraitDescLocKey((MemberTrait)t));
            }
        }

        [Test] public static void Names_AreUnique_AndMigrationResetsEveryone()
        {
            var g = Mid();
            for (int i = 0; i < 10; i++) g.AddMember((HeroClass)(i % 4), 2, MemberTrait.None, null);
            var named = g.Members.Where(m => m.NameIndex >= 0).Select(m => m.NameIndex).ToList();
            A.Eq(named.Count, named.Distinct().Count());
            A.True(g.Members.Where(m => m.NameIndex >= 0).All(m => !MemberDef.NameOf(m).StartsWith("#")));
            var bench = g.Bench()[0]; bench.Level = 33;
            g.S.MaxStage = Balance.PrestigeMinZone * Balance.StagesPerZone + 1; g.S.RunGoldEarned = 1e30;
            A.True(g.Prestige());
            A.Eq(0, bench.Level, "bench rats start the new burrow fresh too");
            A.Eq(1, g.LevelOf(g.PartyMember(HeroClass.Digger)));
        }
    }
}
