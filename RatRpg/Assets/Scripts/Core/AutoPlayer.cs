using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>
    /// Heuristic decision maker. Used by the in-game "auto training" feature and by the balance simulator's bots.
    /// </summary>
    public static class AutoPlayer
    {
        /// <summary>Per class.</summary>
        public static readonly double[] HeroWeights = { 1.0, 1.25, 0.8, 1.1 };

        /// <summary>Auto-training weights per slot: home slots carry their class's weight, free slots 1 (x the class weight of whoever is there).</summary>
        public static double[] DefaultSlotWeights()
        {
            var w = new double[GameState.MaxPartySlots];
            for (int i = 0; i < w.Length; i++) w[i] = i < HeroWeights.Length ? HeroWeights[i] : 1;
            return w;
        }

        /// <summary>Weight of a slot; a per-class array (HeroDef.Count long) applies to free slots by class.</summary>
        public static double SlotWeight(double[] weights, int slot, HeroClass cls)
        {
            if (slot < HeroDef.Count) return weights[slot];
            return slot < weights.Length ? weights[slot] * HeroWeights[(int)cls] : weights[(int)cls];
        }

        /// <summary>Spend gold on hero levels. Returns number of levels bought.</summary>
        public static int SpendGold(Game g, double[] weights = null, int maxBuys = 2000)
        {
            weights = weights ?? HeroWeights;
            int bought = 0;
            for (int iter = 0; iter < maxBuys; iter++)
            {
                int best = -1; double bestScore = double.MaxValue;
                for (int i = 0; i < g.PartySlots; i++)
                {
                    double weight = SlotWeight(weights, i, g.SlotClass(i));
                    if (weight <= 0 || !g.SlotUnlocked(i)) continue;
                    int L = g.S.HeroLevels[i];
                    double cost = g.SlotCost(i, L);
                    if (L == 0) { if (g.S.Gold >= cost) { best = i; bestScore = -1; break; } continue; }
                    double score = cost / weight;
                    // close to a milestone? pull it forward
                    int toMilestone = Balance.MilestoneEvery - L % Balance.MilestoneEvery;
                    if (toMilestone <= 3) score *= 0.5;
                    if (score < bestScore) { bestScore = score; best = i; }
                }
                if (best < 0) break;
                if (!g.LevelUpSlot(best)) break;
                bought++;
            }
            return bought;
        }

        public static readonly double[] BuildingWeights = { 1.0, 1.2, 0.5, 1.0 };

        public static int SpendOre(Game g, bool table = true)
        {
            int n = 0;
            for (int iter = 0; iter < 200; iter++)
            {
                int best = -1; double bestScore = double.MaxValue;
                for (int b = 0; b < Enums.BuildingCount; b++)
                {
                    double c = Game.BuildingCost(g.S.Buildings[b]) / BuildingWeights[b];
                    if (c < bestScore) { bestScore = c; best = b; }
                }
                // the expedition table, once there is someone to seat (F3b). A better deal than any building: save up for it
                if (table && g.TableUnlocked && g.TableLevel < g.TableMaxLevel && g.TableUpgradeCost / Balance.BotTableWeight <= bestScore && g.Bench().Count > 0)
                {
                    if (!g.UpgradeTable()) break;
                    n++; continue;
                }
                if (best < 0 || !g.BuyBuilding((BuildingType)best)) break;
                n++;
            }
            return n;
        }

        private static readonly TalentType[] TalentPriority =
        {
            TalentType.HeadStart, TalentType.SharpTeeth, TalentType.Thrift, TalentType.GoldenWhiskers,
            TalentType.ThickFur, TalentType.LuckyTail, TalentType.CartRegular,
        };

        /// <summary>Spend acorns on talents while keeping most of them as the passive multiplier.</summary>
        public static int SpendAcorns(Game g, double maxFraction = 0.3)
        {
            int n = 0;
            for (int iter = 0; iter < 100; iter++)
            {
                bool any = false;
                foreach (var t in TalentPriority)
                {
                    int lv = g.S.Talents[(int)t];
                    if (lv >= Enums.TalentMaxLevel[(int)t]) continue;
                    double c = Game.TalentCost(t, lv);
                    double limit = maxFraction;
                    if (c > g.S.Acorns * limit) continue;
                    if (g.BuyTalent(t)) { n++; any = true; }
                }
                if (!any) break;
            }
            return n;
        }

        /// <summary>
        /// Recommend migrating: when the pending gain is large relative to what is held,
        /// or progress has stalled and the gain is still meaningful.
        /// </summary>
        public static double PrestigeRatio = 1.0;
        public static double PrestigeStallSeconds = 300;
        public static double PrestigeRateDrop = 0.85;   // migrate once acorns/hour falls below this share of the run's peak (0 = off)
        public static double PrestigeHugeRatio = 1e9; // disabled: early migrations were found to slow progress

        public static bool ShouldPrestige(Game g, double secondsSinceProgress)
        {
            double p = g.PendingAcorns();
            if (p < 1) return false;
            double held = g.S.Acorns + 1;
            if (p >= held * PrestigeHugeRatio + 4) return true;                             // huge gain
            if (secondsSinceProgress > PrestigeStallSeconds && p >= held * PrestigeRatio) return true; // stalled
            if (secondsSinceProgress > 1800) return true;                                  // stuck for long
            // past the run's most efficient point: still creeping forward, but acorns/hour is falling
            if (PrestigeRateDrop > 0 && g.AcornRatePeak > 0 && p >= held * PrestigeRatio && g.AcornRate < g.AcornRatePeak * PrestigeRateDrop) return true;
            return false;
        }

        /// <summary>Policy: -1 = alternate A,B,A ; 0 = always A ; 1 = always B.</summary>
        public static void ChooseTraditions(Game g, int policy = -1)
        {
            if (policy == -2) return; // never choose (ablation)
            for (int t = 0; t < 3; t++)
            {
                if (!g.CanChooseTradition(t)) continue;
                int c = policy >= 0 ? policy : t % 2;
                if (policy >= 100) // ablation: 1xyz digits per tier, 0/1 = choice, 9 = skip that tier
                {
                    int digit = (policy / (int)Math.Pow(10, 2 - t)) % 10;
                    if (digit == 9) continue;
                    c = digit;
                }
                g.ChooseTradition(t, c);
            }
        }

        /// <summary>Equip anything in the inventory that is an upgrade.</summary>
        public static void TidyInventory(Game g)
        {
            var copy = g.S.Inventory.ToArray();
            foreach (var it in copy) g.TryAutoEquip(it);
        }

        // ---------------------------------------------------------------- keyword gear upkeep (bots; chests need no picking since 12-18)

        private static int TagHits(Item it, KeywordTag t)
        {
            int n = 0;
            if (it != null) foreach (var k in it.Keywords) if (KeywordDef.TagOf(k) == t) n++;
            return n;
        }

        // ---------------------------------------------------------------- roster (F4 bots)

        public enum RosterStrategy { None, BestStars, TagMatch, Random }

        /// <summary>
        /// Keep the expedition staffed by strategy (None = never touch). BestStars: most stars per class; TagMatch: a rat
        /// carrying the party's main tag first, then stars; Random: anyone of the class. Also hires cheap board rats,
        /// merges pairs and puts the bench to work (ore first, then cooks, then scouts).
        /// <paramref name="onSwap"/> gets (party DPS before, after) for every swap.
        /// </summary>
        public static int ManageRoster(Game g, RosterStrategy s, Rng rng, Action<double, double> onSwap = null)
        {
            if (s == RosterStrategy.None) { FillFreeSlots(g, s, null, rng, null); return 0; } // even a hands-off player seats someone at a new place
            var want = s == RosterStrategy.TagMatch ? BestRosterTag(g) : null;
            // hire from the notice board when it is cheap (a tag-matcher pays more for its tag)
            for (int i = g.Board.Count - 1; i >= 0; i--)
            {
                var b = g.Board[i];
                double share = want.HasValue && b.Tag == want ? Balance.BotRecruitAcornShareTag : Balance.BotRecruitAcornShare;
                if (g.CanRecruit(i) && b.Stars >= 2 && g.RecruitCost(b) <= g.S.Acorns * share) g.Recruit(i);
            }
            // merge same class + stars pairs on the bench
            for (bool merged = true; merged;)
            {
                merged = false;
                var bench = g.Bench();
                for (int i = 0; i < bench.Count && !merged; i++)
                    for (int j = i + 1; j < bench.Count && !merged; j++)
                        if (g.CanMerge(bench[i], bench[j])) merged = g.Merge(bench[i], bench[j]);
            }
            int swaps = 0;
            var tag = s == RosterStrategy.TagMatch ? want : g.MainTag();
            for (int c = 0; c < HeroDef.Count; c++)
            {
                var cls = (HeroClass)c;
                var cur = g.PartyMember(cls);
                Member pick = cur;
                foreach (var m in g.Members)
                {
                    if (m.Class != cls || g.InParty(m)) continue;
                    if (s == RosterStrategy.Random) { if (rng.Chance(0.1)) pick = m; continue; }
                    if (Better(m, pick, s == RosterStrategy.TagMatch ? tag : null)) pick = m;
                }
                if (pick == cur) continue;
                double before = g.PartyDps();
                if (g.AssignMember(pick)) { swaps++; if (onSwap != null) onSwap(before, g.PartyDps()); }
            }
            swaps += FillFreeSlots(g, s, tag, rng, onSwap);
            // put the bench to work
            foreach (var m in g.Bench())
            {
                if (m.Job != CampJob.None) continue;
                foreach (var j in new[] { CampJob.Ore, CampJob.Cook, CampJob.Scout })
                    if (g.AssignJob(m, j)) break;
            }
            return swaps;
        }

        /// <summary>
        /// Free slots (F3b): seat the bench's best where a place is empty or clearly weaker. None: fill empty places only.
        /// A rat's worth = stars x its class's damage per second x the build-tag bonus (tag-matchers).
        /// </summary>
        public static int FillFreeSlots(Game g, RosterStrategy s, KeywordTag? tag, Rng rng, Action<double, double> onSwap)
        {
            int n = 0;
            for (int slot = HeroDef.Count; slot < g.PartySlots; slot++)
            {
                var cur = g.SlotMember(slot);
                if (cur != null && s == RosterStrategy.None) continue;
                Member pick = null; double best = cur == null ? 0 : FreeSlotWorth(cur, s, tag) * 1.02;
                foreach (var m in g.Bench())
                {
                    if (!g.CanPlace(m, slot)) continue;
                    if (s == RosterStrategy.Random) { if (cur == null || rng.Chance(0.05)) { pick = m; if (cur == null) break; } continue; }
                    double w = FreeSlotWorth(m, s, tag);
                    if (w > best) { best = w; pick = m; }
                }
                if (pick == null) continue;
                double before = g.PartyDps();
                if (g.PlaceMember(pick, slot)) { n++; if (cur != null && onSwap != null) onSwap(before, g.PartyDps()); }
            }
            return n;
        }

        /// <summary>For experiments (`slots` sim): only this class goes to free slots (null = any).</summary>
        [ThreadStatic] public static HeroClass? FreeSlotClass;

        private static double FreeSlotWorth(Member m, RosterStrategy s, KeywordTag? tag)
        {
            var d = HeroDef.Get(m.Class);
            double dps = d.BaseDmg / d.AttackInterval * (m.Class == HeroClass.EmberMage ? 1.8 : 1);
            if (FreeSlotClass.HasValue) dps = m.Class == FreeSlotClass.Value ? 1000 : 1;
            return MemberDef.StarMult(m.Stars) * dps * (s == RosterStrategy.TagMatch && tag.HasValue && m.Tag == tag ? 1 + Balance.BotTagValue : 1);
        }

        /// <summary>The tag worth building: gear keywords on now + one per class that has a rat carrying it.</summary>
        private static KeywordTag? BestRosterTag(Game g)
        {
            int best = -1; double bestScore = 0;
            for (int t = 0; t < KeywordDef.TagCount; t++)
            {
                double sc = 0;
                for (int c = 0; c < HeroDef.Count; c++)
                {
                    if (!g.S.IsHired((HeroClass)c)) continue;
                    for (int f = c == 0 ? HeroDef.Count : g.PartySlots; f < g.PartySlots; f++) // free slots, counted once
                        for (int sl = 0; sl < 3; sl++) { var it = g.S.GetEquippedAt(f, (ItemSlot)sl); if (it != null) foreach (var k in it.Keywords) if ((int)KeywordDef.TagOf(k) == t) sc++; }
                    for (int sl = 0; sl < 3; sl++) { var it = g.S.GetEquipped((HeroClass)c, (ItemSlot)sl); if (it != null) foreach (var k in it.Keywords) if ((int)KeywordDef.TagOf(k) == t) sc++; }
                    foreach (var m in g.Members) if ((int)m.Class == c && m.Tag.HasValue && (int)m.Tag.Value == t) { sc += 1; break; }
                }
                if (sc > bestScore) { bestScore = sc; best = t; }
            }
            return best < 0 ? (KeywordTag?)null : (KeywordTag)best;
        }

        private static bool Better(Member a, Member b, KeywordTag? tag)
        {
            if (tag.HasValue)
            {
                // weigh it like a player: star power, plus a bonus for carrying the build's tag
                double va = MemberDef.StarMult(a.Stars) * (a.Tag == tag ? 1 + Balance.BotTagValue : 1);
                double vb = MemberDef.StarMult(b.Stars) * (b.Tag == tag ? 1 + Balance.BotTagValue : 1);
                if (Math.Abs(va - vb) > 1e-9) return va > vb;
            }
            if (a.Stars != b.Stars) return a.Stars > b.Stars;
            return a.Level > b.Level;
        }

        /// <summary>Mark the best keyword piece as heirloom and refit keyword gear that fell behind, if cheap.</summary>
        public static void KeepFavorites(Game g, KeywordTag? tag)
        {
            Item fav = null; double favVal = -1;
            foreach (var it in g.S.Equipped)
            {
                if (it == null || !it.HasKeywords) continue;
                double v = (tag.HasValue ? TagHits(it, tag.Value) * 1000 : 0) + it.Keywords.Count * 100 + (int)it.Rarity;
                if (v > favVal) { favVal = v; fav = it; }
                if (it.Zone < g.S.Zone - 2 && g.RefitCost(it) <= g.S.Ore * 0.3) g.Refit(it);
            }
            if (fav != null) g.SetHeirloom(fav);
        }

        /// <summary>An attentive player: gold skill whenever it is up, Rally saved for boss attempts.</summary>
        public static void UseSkillsSmart(Game g)
        {
            g.UseSkill(1);
            if (Game.IsBossStage(g.S.Stage) && g.Enemies.Count > 0 && g.TransitionTimer <= 0) g.UseSkill(0);
        }
    }
}
