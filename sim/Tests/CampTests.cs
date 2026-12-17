using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    // F3: rows, camp jobs, merging.
    public static class CampTests
    {
        private static Game Party()
        {
            var g = Game.NewGame(61);
            g.RecordCombatEvents = true;
            g.S.Stage = g.S.MaxStage = g.S.BestStageEver = 9 * Balance.StagesPerZone + 2;
            g.S.HeroLevels[0] = 40; g.S.HeroLevels[1] = 40; g.S.HeroLevels[2] = 40; g.S.HeroLevels[3] = 40;
            g.S.EnsureFamily(); g.RefreshHeroStats(true); g.ResetCombat();
            g.SpawnedThisStage = Balance.KillsPerStage; g.KillsThisStage = -1000;
            return g;
        }

        private static List<int> HurtClasses(Game g, double secs)
        {
            var u = new Unit { Key = "beetle", SpriteKey = "beetle", Hp = 1e12, MaxHp = 1e12, Atk = 1, Interval = 0.5, Cooldown = 0.5, SpawnId = 999 };
            g.Enemies.Add(u);
            var hit = new List<int>();
            for (double t = 0; t < secs; t += 0.05) { g.Tick(0.05); hit.AddRange(g.Events.Where(e => e.Type == GameEventType.HeroHurt).Select(e => e.A)); g.Events.Clear(); }
            return hit;
        }

        [Test] public static void Rows_FrontFirst_DefaultIsTodaysOrder()
        {
            var g = Party();
            A.True(Enumerable.Range(0, 4).All(i => !g.InBackRow((HeroClass)i)), "everyone front by default");
            A.True(HurtClasses(g, 3).All(c => c == (int)HeroClass.Digger), "the digger taunts");
            var b = Party();
            b.SetBackRow(HeroClass.Digger, true); b.SetBackRow(HeroClass.Herbalist, true);
            A.True(b.Events.Any(e => e.Type == GameEventType.RowChanged));
            var hits = HurtClasses(b, 3);
            A.True(hits.Count > 0 && hits.All(c => c == (int)HeroClass.Slinger), "front row (slinger) is hit first; a back-row digger doesn't taunt");
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(b.S));
            A.True(back.BackRow[0] && back.BackRow[2] && !back.BackRow[1]);
        }

        [Test] public static void Rows_BackRowTakesLess_DiggerHitsSofter()
        {
            var g = Party();
            var u = g.Heroes[(int)HeroClass.Slinger];
            var lessField = typeof(Game).GetMethod("RowHurtMult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            A.Eq(1.0, (double)lessField.Invoke(g, new object[] { u }));
            g.SetBackRow(HeroClass.Slinger, true);
            A.Near(1 - Balance.BackRowHurtCut, (double)lessField.Invoke(g, new object[] { u }), 1e-9);
            var timid = g.AddMember(HeroClass.Slinger, 3, MemberTrait.Timid, null); timid.Level = 40; g.AssignMember(timid);
            A.Near((1 - Balance.BackRowHurtCut) * (1 - Balance.TraitTimidBackCut) / (1 - Balance.TraitTimidCut), (double)lessField.Invoke(g, new object[] { u }), 1e-9);
            var dmgField = typeof(Game).GetMethod("RowDmgMult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            g.SetBackRow(HeroClass.Digger, true);
            A.Near(1 - Balance.BackRowMeleeCut, (double)dmgField.Invoke(g, new object[] { g.Heroes[0] }), 1e-9);
            A.Eq(1.0, (double)dmgField.Invoke(g, new object[] { u }), "ranged don't mind");
        }

        [Test] public static void CampJobs_OreCookScout_OnlyBench_Capped()
        {
            var g = Party();
            var a = g.AddMember(HeroClass.Digger, 3, MemberTrait.None, null);
            var b = g.AddMember(HeroClass.Slinger, 3, MemberTrait.Diligent, null);
            var c = g.AddMember(HeroClass.Herbalist, 5, MemberTrait.None, null);
            A.True(!g.AssignJob(g.PartyMember(HeroClass.Digger), CampJob.Ore), "expedition rats don't work the camp");
            A.True(g.AssignJob(a, CampJob.Ore) && g.AssignJob(b, CampJob.Ore));
            A.True(!g.AssignJob(c, CampJob.Ore), "two miners max");
            A.Near((1 + 1 + Balance.TraitDiligentJob) * Balance.CampOrePerHour * (1 + 0.15 * (g.S.Zone - 1)), g.CampOrePerHour, 1e-9);
            double ore = g.S.Ore;
            g.Tick(36); // 1% of an hour
            A.Near(ore + g.CampOrePerHour * 0.01, g.S.Ore, g.CampOrePerHour * 1e-3 + 1e-6);
            double hp = g.HeroMaxHp(HeroClass.Digger);
            A.True(g.AssignJob(c, CampJob.Cook));
            A.Near(hp * (1 + MemberDef.StarMult(5) * Balance.CampCookHpPct), g.HeroMaxHp(HeroClass.Digger), hp * 1e-9);
            A.True(g.AssignJob(a, CampJob.Scout));
            A.Near(MemberDef.StarMult(3) * Balance.CampScoutLuck, g.CampScoutLuck, 1e-9);
            g.AssignMember(a);
            A.Eq(CampJob.None, a.Job, "joining the expedition ends the job");
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(CampJob.Cook, back.Members.First(m => m.Id == c.Id).Job);
        }

        [Test] public static void Merge_SameClassSameStars_OneMoreStar()
        {
            var g = Party();
            var a = g.AddMember(HeroClass.Slinger, 2, MemberTrait.None, null);
            var b = g.AddMember(HeroClass.Slinger, 2, MemberTrait.Lucky, KeywordTag.Hunt);
            var c = g.AddMember(HeroClass.Digger, 2, MemberTrait.None, null);
            A.True(!g.CanMerge(a, c), "same class only");
            int n = g.Members.Count;
            A.True(g.Merge(a, b));
            A.Eq(3, a.Stars); A.Eq(n - 1, g.Members.Count);
            A.Eq(MemberTrait.Lucky, a.Trait, "takes the other's quirk if it had none"); A.Eq(KeywordTag.Hunt, a.Tag.Value);
            var founder = g.PartyMember(HeroClass.Slinger); // 3 stars, on the expedition
            A.True(g.Merge(a, founder));
            A.True(g.InParty(founder) && founder.Stars == 4 && !g.Members.Contains(a), "the expedition rat stays");
            var five = g.AddMember(HeroClass.Herbalist, 5, MemberTrait.None, null);
            var five2 = g.AddMember(HeroClass.Herbalist, 5, MemberTrait.None, null);
            A.True(!g.CanMerge(five, five2), "5 stars is the top");
        }

        [Test] public static void DefaultRows_NoJobs_FightExactlyAsBefore()
        {
            // F3 must not change a game that doesn't use it (the balance report checks the same)
            var a = Game.NewGame(71); var b = Game.NewGame(71);
            b.S.BackRow[0] = false; // explicit default
            for (int i = 0; i < 20000; i++) { a.Tick(0.1); b.Tick(0.1); a.Events.Clear(); b.Events.Clear(); }
            A.Eq(a.S.TotalKills, b.S.TotalKills);
        }
    }
}
