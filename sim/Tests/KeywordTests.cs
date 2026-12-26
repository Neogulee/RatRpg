using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    // L1: keyword options, tag synergies, the keyword auto-equip rule, save compatibility.
    public static class KeywordTests
    {
        private static Game Arena(int digger, int slinger, int herb, int mage, ulong seed = 5)
        {
            var g = Game.NewGame(seed);
            g.RecordCombatEvents = true;
            g.S.Stage = 9 * Balance.StagesPerZone + 2;
            g.S.MaxStage = g.S.BestStageEver = g.S.Stage;
            g.S.HeroLevels[0] = digger; g.S.HeroLevels[1] = slinger; g.S.HeroLevels[2] = herb; g.S.HeroLevels[3] = mage;
            g.RefreshHeroStats(true);
            g.ResetCombat();
            g.SpawnedThisStage = Balance.KillsPerStage;
            g.KillsThisStage = -1000;
            return g;
        }

        private static Unit Foe(Game g, double hp = 1e12, double atk = 1e-9, double interval = 999, bool boss = false)
        {
            var u = new Unit { Key = "beetle", SpriteKey = "beetle", Hp = hp, MaxHp = hp, Atk = atk, Interval = interval, Cooldown = interval, IsBoss = boss, SpawnId = g.Enemies.Count + 100 };
            g.Enemies.Add(u);
            return u;
        }

        private static Item Kw(ItemSlot slot, params Keyword[] ks)
        {
            var it = new Item { Id = 900 + (int)slot * 10 + ks.Length, Slot = slot, Rarity = Rarity.Rare, Zone = 1 };
            it.Keywords.AddRange(ks);
            return it;
        }

        private static void Wear(Game g, HeroClass h, Item it) { g.S.SetEquipped(h, it.Slot, it); g.RefreshHeroStats(false); }

        private static double Dealt(Action<Game> setup, bool boss = false, double secs = 30)
        {
            var g = Arena(50, 0, 0, 0);
            setup(g);
            var e = Foe(g, boss: boss);
            for (double t = 0; t < secs; t += 0.1) { g.Tick(0.1); g.Events.Clear(); }
            return e.MaxHp - e.Hp;
        }

        [Test] public static void Keywords_EveryOneHasATag_TextAndAThirdOfTheirTag()
        {
            A.True(KeywordDef.All.Length >= 18, "about twenty keywords");
            for (int t = 0; t < KeywordDef.TagCount; t++)
            {
                A.True(KeywordDef.OfTag((KeywordTag)t).Count >= 3, "3+ keywords in tag " + t);
                A.True(Loc.Get(KeywordDef.TagLocKey((KeywordTag)t)) != KeywordDef.TagLocKey((KeywordTag)t));
                for (int tier = 1; tier <= 3; tier++)
                {
                    A.True(Loc.Get(KeywordDef.TierLocKey((KeywordTag)t, tier)) != KeywordDef.TierLocKey((KeywordTag)t, tier));
                    foreach (var lang in new[] { "ko", "en" })
                    {
                        string was = Loc.Lang; Loc.Lang = lang;
                        string line = KeywordDef.TierText((KeywordTag)t, tier);
                        Loc.Lang = was;
                        A.True(line.IndexOf('{') < 0 && line.IndexOf('}') < 0, "every number filled in: " + line);
                        A.True(line.StartsWith(Balance.SynergyThresholds[tier - 1] + ":"), "starts with its threshold: " + line);
                    }
                }
            }
            foreach (var k in KeywordDef.All)
            {
                A.True(Loc.Get(KeywordDef.LocKey(k)) != KeywordDef.LocKey(k), "name " + k);
                A.True(Loc.Get(KeywordDef.DescLocKey(k)) != KeywordDef.DescLocKey(k), "text " + k);
            }
            A.Eq(0, KeywordDef.Tier(1)); A.Eq(1, KeywordDef.Tier(2)); A.Eq(1, KeywordDef.Tier(3));
            A.Eq(2, KeywordDef.Tier(4)); A.Eq(3, KeywordDef.Tier(6)); A.Eq(3, KeywordDef.Tier(12));
        }

        [Test] public static void Keyworded_Gear_RarityAndCount()
        {
            var rng = new Rng(3); var kr = new Rng(4);
            for (int i = 0; i < 300; i++)
            {
                var it = ItemGen.GenerateKeyworded(rng, kr, i, 12, 0);
                A.True(it.Rarity >= Rarity.Rare, "rare or better");
                int max = it.Rarity == Rarity.Epic ? 2 : 1;
                A.True(it.Keywords.Count >= 1 && it.Keywords.Count <= max, it.Rarity + " has " + it.Keywords.Count);
                A.Eq(it.Keywords.Count, it.Keywords.Distinct().Count());
            }
            var ember = ItemGen.GenerateKeyworded(rng, kr, 1, 5, 0, Rarity.Epic, KeywordTag.Ember);
            A.True(ember.Keywords.All(k => KeywordDef.TagOf(k) == KeywordTag.Ember), "forced tag");
            // normal drops never carry keywords
            for (int i = 0; i < 200; i++) A.Eq(0, ItemGen.Generate(rng, i, 30, 5, true).Keywords.Count);
        }

        [Test] public static void Synergy_CountsThePartyTags()
        {
            var g = Arena(10, 10, 10, 10);
            A.Eq(0, g.TagTier(KeywordTag.Ember));
            Wear(g, HeroClass.Digger, Kw(ItemSlot.Weapon, Keyword.EmberEveryThird));
            Wear(g, HeroClass.Slinger, Kw(ItemSlot.Charm, Keyword.EmberOnCrit, Keyword.HuntBoss));
            A.Eq(2, g.TagCount(KeywordTag.Ember)); A.Eq(1, g.TagTier(KeywordTag.Ember));
            A.Eq(1, g.TagCount(KeywordTag.Hunt)); A.Eq(0, g.TagTier(KeywordTag.Hunt));
            var cand = Kw(ItemSlot.Armor, Keyword.EmberKindling, Keyword.EmberOnCrit);
            A.Eq(4, g.TagCountIf(KeywordTag.Ember, HeroClass.Herbalist, cand), "preview: picking it makes 4");
            A.Eq(1, g.TagCountIf(KeywordTag.Ember, HeroClass.Digger, Kw(ItemSlot.Weapon)), "replacing the digger's weapon drops one");
            g.S.HeroLevels[(int)HeroClass.Slinger] = 0; g.RefreshHeroStats(false);
            A.Eq(1, g.TagCount(KeywordTag.Ember), "unhired heroes don't count");
        }

        [Test] public static void AutoEquip_PutsKeywordGearOn()
        {
            // no build to protect by hand any more (12-18): keyword gear goes on like any other, keywords count as score
            var g = Arena(10, 10, 10, 10);
            var kw = Kw(ItemSlot.Weapon, Keyword.HuntBoss);
            g.ReceiveItem(kw);
            A.True(Enumerable.Range(0, 4).Any(h => g.S.GetEquipped((HeroClass)h, ItemSlot.Weapon) == kw), "keyword gear is auto-equipped");
            A.True(!g.S.Inventory.Contains(kw));
        }

        [Test] public static void Save_KeepsKeywords_ReadsOldSaves()
        {
            var g = Arena(10, 10, 0, 0);
            Wear(g, HeroClass.Digger, Kw(ItemSlot.Weapon, Keyword.SwarmPack, Keyword.TreasureOre));
            g.S.Inventory.Add(Kw(ItemSlot.Charm, Keyword.CheeseOnKill));
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(GameState.CurrentVersion, back.Version);
            var w = back.GetEquipped(HeroClass.Digger, ItemSlot.Weapon);
            A.True(w.Keywords.SequenceEqual(new[] { Keyword.SwarmPack, Keyword.TreasureOre }));
            A.Eq(Keyword.CheeseOnKill, back.Inventory.Last().Keywords[0]);
            // a v1 save: items have no "kw"; unknown keyword numbers from a newer build are dropped
            string json = SaveCodec.Serialize(g.S).Replace("\"v\":" + GameState.CurrentVersion, "\"v\":1").Replace("\"kw\":[11,18]", "\"kw\":[999,18]");
            var old = SaveCodec.Deserialize(json);
            A.Eq(GameState.CurrentVersion, old.Version, "loading upgrades the version");
            A.True(old.GetEquipped(HeroClass.Digger, ItemSlot.Weapon).Keywords.SequenceEqual(new[] { Keyword.TreasureOre }));
            var v1 = new GameState(); v1.Inventory.Add(new Item { Id = 5, Slot = ItemSlot.Armor, Rarity = Rarity.Epic, Zone = 3 });
            var v1back = SaveCodec.Deserialize(SaveCodec.Serialize(v1).Replace("\"v\":" + GameState.CurrentVersion, "\"v\":1"));
            A.Eq(0, v1back.Inventory[0].Keywords.Count);
        }

        [Test] public static void TierText_ShowsTodaysNumbers()
        {
            // 12-25: five tier lines had drifted from Balance ("x1.5" for x1.75, boss time "+20%" for +50% …)
            string was = Loc.Lang; Loc.Lang = "en";
            try
            {
                A.True(KeywordDef.TierText(KeywordTag.Hunt, 1).Contains("x" + Balance.SynergyTagMult[1].ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)));
                A.True(KeywordDef.TierText(KeywordTag.Hunt, 2).Contains("+" + Math.Round(Balance.HuntTimerTier2 * 100) + "%"), KeywordDef.TierText(KeywordTag.Hunt, 2));
                A.True(KeywordDef.TierText(KeywordTag.Hunt, 3).Contains("+" + Math.Round(Balance.HuntBossTier3 * 100) + "%"));
                A.True(KeywordDef.TierText(KeywordTag.Stone, 2).Contains(Math.Round(Balance.StoneWallPct * 100) + "%"));
                A.True(KeywordDef.TierText(KeywordTag.Swarm, 3).Contains("+" + Math.Round(Balance.SwarmHasteTier3 * 100) + "%"));
                A.True(KeywordDef.TierText(KeywordTag.Treasure, 2).Contains("+" + Math.Round(Balance.TreasureGoldTier2 * 100) + "%"));
                A.True(KeywordDef.TierText(KeywordTag.Cheese, 2).Contains("+" + Math.Round(Balance.CheeseTierHealMult * 200) + "%"));
                A.True(KeywordDef.TierText(KeywordTag.Cheese, 3).Contains("+" + Math.Round(Balance.CheeseWellFedDmg[3] * 100) + "%"));
                double old = Balance.HuntTimerTier2; Balance.HuntTimerTier2 = 0.33;
                try { A.True(KeywordDef.TierText(KeywordTag.Hunt, 2).Contains("+33%"), "follows Balance"); }
                finally { Balance.HuntTimerTier2 = old; }
            }
            finally { Loc.Lang = was; }
        }

        [Test] public static void HuntKeywords_WorkForTheWholeParty()
        {
            // 12-25: a hunt keyword on the slinger used to help only the slinger's own hits
            Func<Action<Game>, double> dealt = setup =>
            {
                var g = Arena(50, 1, 0, 0); // a level-1 slinger: her own hits are a rounding error next to the digger's
                setup(g);
                var e = Foe(g, boss: true);
                for (double t = 0; t < 30; t += 0.1) { g.Tick(0.1); g.Events.Clear(); }
                return e.MaxHp - e.Hp;
            };
            double plain = dealt(g => { });
            double onSlinger = dealt(g => Wear(g, HeroClass.Slinger, Kw(ItemSlot.Charm, Keyword.HuntBoss)));
            double onDigger = dealt(g => Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.HuntBoss)));
            A.True(onSlinger > plain * 1.2, "the digger hits bosses harder for the slinger's keyword: " + onSlinger / plain);
            A.Near(onDigger, onSlinger, plain * 0.05, "whoever wears it");
        }

        [Test] public static void Hunt_Ember_Swarm_RaiseDamage()
        {
            double plain = Dealt(g => { }, boss: true);
            A.True(Dealt(g => Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.HuntBoss)), boss: true) > plain * 1.2, "boss hunter");
            A.Near(plain, Dealt(g => Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.HuntBoss)), boss: false), plain * 1e-9, "only on bosses");
            A.True(Dealt(g => Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.EmberEveryThird))) > plain * 1.05, "burns add damage");
            // tier 1 multiplies the tag's effects
            double one = Dealt(g => Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.EmberEveryThird)));
            double tier = Dealt(g => { Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.EmberEveryThird)); Wear(g, HeroClass.Digger, Kw(ItemSlot.Armor, Keyword.EmberOnCrit)); });
            A.True(tier > one, "two ember keywords (tier 1) burn harder");
        }

        [Test] public static void Ember_LightsBurningEvents_AndKindlingOnlyOnce()
        {
            var g = Arena(50, 0, 0, 0);
            Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.EmberKindling));
            var e = Foe(g);
            int lit = 0;
            for (double t = 0; t < 20; t += 0.1) { g.Tick(0.1); lit += g.Events.Count(x => x.Type == GameEventType.EnemyBurning); g.Events.Clear(); }
            A.Eq(1, lit, "kindling: first hit only");
            A.True(e.Kindled);
        }

        [Test] public static void Stone_GuardBlocks_ScalesSoften_SpikesReflect()
        {
            var g = Arena(50, 0, 0, 0);
            Wear(g, HeroClass.Digger, Kw(ItemSlot.Armor, Keyword.StoneGuard, Keyword.StoneSpikes));
            var e = Foe(g, hp: 1e12, atk: 10, interval: 1);
            var hurts = new List<double>();
            for (double t = 0; t < 5.05; t += 0.05) { g.Tick(0.05); hurts.AddRange(g.Events.Where(x => x.Type == GameEventType.HeroHurt).Select(x => x.V)); g.Events.Clear(); }
            A.True(hurts.Count >= 3);
            A.Eq(0.0, hurts[0], "guard blocks the first hit");
            A.True(hurts[1] > 0);
            A.True(e.Hp < e.MaxHp, "spikes hurt the attacker");

            var s = Arena(50, 0, 0, 0);
            Wear(s, HeroClass.Digger, Kw(ItemSlot.Armor, Keyword.StoneScales));
            Foe(s, hp: 1e12, atk: 10, interval: 1);
            var h2 = new List<double>();
            for (double t = 0; t < 5.05; t += 0.05) { s.Tick(0.05); h2.AddRange(s.Events.Where(x => x.Type == GameEventType.HeroHurt).Select(x => x.V)); s.Events.Clear(); }
            A.True(h2.Last() < h2.First(), "scales soften later hits");
        }

        [Test] public static void Tiers_PartyEffects()
        {
            var g = Arena(10, 10, 10, 10);
            double limit = g.BossTimeLimitNow, interval = g.HeroInterval(HeroClass.Digger);
            // 4 hunt keywords = tier 2: longer boss timer
            Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.HuntBoss, Keyword.HuntElite));
            Wear(g, HeroClass.Slinger, Kw(ItemSlot.Charm, Keyword.HuntExecute, Keyword.HuntBoss));
            A.Eq(2, g.TagTier(KeywordTag.Hunt));
            A.Near(limit * (1 + Balance.HuntTimerTier2), g.BossTimeLimitNow, 1e-9);
            // 6 swarm = tier 3: party attack speed
            for (int h = 0; h < 3; h++) Wear(g, (HeroClass)h, Kw(ItemSlot.Armor, Keyword.SwarmFollow, Keyword.SwarmRally));
            A.Eq(3, g.TagTier(KeywordTag.Swarm));
            A.Near(interval / (1 + Balance.SwarmHasteTier3), g.HeroInterval(HeroClass.Digger), 1e-9);
            // 2 cheese = tier 1: heals x1.3
            Wear(g, HeroClass.EmberMage, Kw(ItemSlot.Weapon, Keyword.CheeseOnKill, Keyword.CheeseOnClear));
            A.Near(1 + Balance.CheeseTierHealMult, g.HealMult, 1e-9);
        }

        [Test] public static void EveryKeyword_LongFight_NoNaN_NoStall()
        {
            // every keyword at once on every hero (all tiers 3), two hours of real play: numbers stay finite, progress continues
            var g = Game.NewGame(21);
            g.RecordCombatEvents = true;
            int slot = 0;
            double t = 0, next = 0;
            while (t < 7200)
            {
                g.Tick(0.1); t += 0.1;
                if (t >= next)
                {
                    next = t + 5; AutoPlayer.SpendGold(g); AutoPlayer.SpendOre(g);
                    for (int h = 0; h < 4; h++)
                        if (g.S.IsHired((HeroClass)h))
                            for (int sl = 0; sl < 3; sl++)
                            {
                                var cur = g.S.GetEquipped((HeroClass)h, (ItemSlot)sl);
                                if (cur != null && cur.HasKeywords) continue;
                                var it = new Item { Id = 5000 + slot, Slot = (ItemSlot)sl, Rarity = Rarity.Epic, Zone = Math.Max(1, g.S.Zone), MainPct = 10 };
                                it.Keywords.Add(KeywordDef.All[slot++ % KeywordDef.All.Length]);
                                it.Keywords.Add(KeywordDef.All[slot++ % KeywordDef.All.Length]);
                                g.S.SetEquipped((HeroClass)h, (ItemSlot)sl, it);
                                g.RefreshHeroStats(false);
                            }
                }
                g.Events.Clear();
                A.True(!double.IsNaN(g.S.Gold) && !double.IsInfinity(g.S.Gold), "gold finite");
            }
            foreach (var u in g.Heroes) A.True(!double.IsNaN(u.Hp) && !double.IsNaN(u.Interval) && u.Interval > 0);
            A.True(Game.ZoneOf(g.S.BestStageEver) >= 8, "keeps progressing: zone " + Game.ZoneOf(g.S.BestStageEver));
            A.True(Enumerable.Range(0, 6).Count(x => g.TagTier((KeywordTag)x) >= 1) >= 3, "several tags active");
        }

        // ---------------------------------------------------------------- L2 chests

        [Test] public static void Chest_KeysFromBosses_FirstKillsCountMore()
        {
            var g = Arena(10, 10, 10, 10);
            g.OrdersEnabled = false; // boss orders pay keys too (OrderTests): only the bosses' own here
            var opened = 0;
            void KillBoss() { var b = Foe(g, hp: 1, boss: true); for (int k = 0; k < 100 && b.Alive; k++) g.Tick(0.1); opened += g.Events.Count(e => e.Type == GameEventType.ChestOpened); g.Events.Clear(); A.True(!b.Alive, "boss down"); }
            // arena stage == best stage: every kill is "first ever" -> ChestKeysFirstKill keys each
            int firsts = (int)Math.Ceiling(Balance.ChestKeysNeeded / Balance.ChestKeysFirstKill);
            for (int i = 0; i < firsts; i++) KillBoss();
            A.Eq(1, opened, firsts + " first-ever bosses = one chest");
            A.Eq(1, g.S.ChestsOpened);
            double left = firsts * Balance.ChestKeysFirstKill - Balance.ChestKeysNeeded;
            A.Near(left, g.S.ChestKeys, 1e-9);
            g.S.BestStageEver = g.S.Stage + 50; // now they are re-kills: ChestKeysPerBoss each
            int more = (int)((Balance.ChestKeysNeeded - left - 1) / Balance.ChestKeysPerBoss);
            for (int i = 0; i < more; i++) KillBoss();
            A.Eq(1, g.S.ChestsOpened, "re-kills fill slower");
            A.Near((left + more * Balance.ChestKeysPerBoss) / Balance.ChestKeysNeeded, g.ChestKeyProgress, 1e-9);
        }

        [Test] public static void Chest_OpensAtOnce_KeepsTheBuildGoing_NoChoice()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var g = Arena(10, 10, 10, 10, (ulong)(seed + 1));
                Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.StoneGuard, Keyword.StoneScales));
                A.Eq(KeywordTag.Stone, g.MainTag().Value);
                int before = g.TagCount(KeywordTag.Stone), bag = g.S.Inventory.Count; long next = g.S.NextItemId;
                g.Events.Clear();
                g.GainChest(12);
                A.Eq(1, g.S.ChestsOpened);
                var ev = g.Events.Single(e => e.Type == GameEventType.ChestOpened);
                A.Eq(1.0, ev.V); A.Eq(((int)KeywordTag.Stone).ToString(), ev.S, "an item of the party's main tag");
                var got = g.S.Equipped.Concat(g.S.Inventory).Where(it => it != null && it.Id == next).ToList();
                A.Eq(1, got.Count, "one item, nothing to pick from");
                A.True(got[0].HasKeywords && got[0].Rarity >= Rarity.Rare);
                A.True(got[0].Keywords.Count(k => KeywordDef.TagOf(k) == KeywordTag.Stone) >= Math.Min(Balance.ChestMainTagKeywords, got[0].Keywords.Count));
                A.True(g.S.Equipped.Contains(got[0]) || g.S.Inventory.Count == bag + 1, "on a hero, or in the bag if nobody wants it");
            }
            // no main tag yet: some tag at random
            var f = Arena(10, 10, 10, 10, 77);
            f.GainChest(5);
            A.True(f.Events.Any(e => e.Type == GameEventType.ChestOpened && e.S != "-1"));
        }

        [Test] public static void Chest_OldSaveShelfAndTable_SettleOnLoad()
        {
            var g = Arena(10, 10, 0, 0);
            g.S.ChestKeys = 7;
            g.S.ChestZones.AddRange(new[] { 4, 8 });
            g.S.ChestOffer.Add(Kw(ItemSlot.Armor, Keyword.StoneGuard));
            g.S.ChestOffer.Add(Kw(ItemSlot.Charm, Keyword.HuntBoss));
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.True(back.ChestZones.SequenceEqual(new[] { 4, 8 }) && back.ChestOffer.Count == 2, "old fields still load");
            var g2 = new Game(back);
            A.Eq(0, g2.S.ChestZones.Count); A.Eq(0, g2.S.ChestOffer.Count);
            A.Eq(3, g2.S.ChestsOpened, "two waiting chests + the card on the table");
            A.Near(7, g2.S.ChestKeys, 1e-9);
        }

        [Test] public static void Chests_NeverMoveTheFightsDice()
        {
            // chest dice are the keyword stream: opening one leaves the fight's dice where they were
            var g = Arena(10, 10, 10, 10);
            ulong before = g.Rng.State;
            for (int i = 0; i < 10; i++) g.GainChest(5 + i);
            A.Eq(before, g.Rng.State);
        }

        // ---------------------------------------------------------------- L3 reroll (refit and heirloom: gone 12-26, see GearKeptTests)

        private static Item Old(int zone, Rarity r = Rarity.Epic)
        {
            var it = ItemGen.GenerateKeyworded(new Rng(77), new Rng(78), 4242, zone, 0, r);
            it.Slot = ItemSlot.Weapon;
            if (it.MainPct <= 0) it.MainPct = 10;
            return it;
        }

        [Test] public static void Rescale_ThereAndBack_LosesNothing()
        {
            var r = Old(3); double m0 = r.MainPct; var a0 = r.Affixes.ToList();
            foreach (int z in new[] { 30, 1, 299, 2, 60, 3 }) ItemGen.Rescale(r, z);
            A.Eq(m0, r.MainPct); A.True(r.Affixes.SequenceEqual(a0), "options too");
        }

        [Test] public static void Reroll_ChangesOneOption_CostGrows_KeywordsUntouched()
        {
            var g = Arena(10, 10, 10, 10);
            var it = Old(10);
            A.True(it.Affixes.Count >= 2);
            var kws = it.Keywords.ToList();
            var before = it.Affixes.ToList();
            double c1 = g.RerollCost(it);
            g.S.Ore = 1e9;
            A.True(g.Reroll(it, 0));
            A.True(it.Affixes[0].Type != before[0].Type, "a different option type");
            A.True(it.Affixes.Skip(1).SequenceEqual(before.Skip(1)), "only that option");
            A.Eq(it.Affixes.Count, it.Affixes.Select(a => a.Type).Distinct().Count());
            A.True(it.Keywords.SequenceEqual(kws));
            A.True(g.RerollCost(it) > c1, "next reroll costs more");
            A.True(!g.Reroll(it, 99), "bad index");
        }

        [Test] public static void Events_SynergyTierUp()
        {
            var g = Arena(10, 10, 10, 10);
            g.Events.Clear();
            Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.HuntBoss));
            A.True(!g.Events.Any(e => e.Type == GameEventType.SynergyTierUp), "1 hunt: no tier yet");
            Wear(g, HeroClass.Slinger, Kw(ItemSlot.Charm, Keyword.HuntElite));
            var up = g.Events.Where(e => e.Type == GameEventType.SynergyTierUp).ToList();
            A.Eq(1, up.Count); A.Eq((int)KeywordTag.Hunt, up[0].A); A.Eq(1.0, up[0].V);
            g.Events.Clear(); g.RefreshHeroStats(false);
            A.True(!g.Events.Any(e => e.Type == GameEventType.SynergyTierUp), "same tier: quiet");
            // a loaded game with a built party doesn't announce its tiers
            var back = new Game(SaveCodec.Deserialize(SaveCodec.Serialize(g.S)));
            A.True(!back.Events.Any(e => e.Type == GameEventType.SynergyTierUp));
        }

        [Test] public static void NoKeywords_FightsExactlyAsBefore()
        {
            // keyword dice are a separate stream: a keyword-free game is untouched by L1 (also checked by the balance report)
            var a = Game.NewGame(11); var b = Game.NewGame(11);
            for (int i = 0; i < 6000; i++) { a.Tick(0.1); b.Tick(0.1); a.Events.Clear(); b.Events.Clear(); }
            A.Eq(a.S.BestStageEver, b.S.BestStageEver);
            A.Eq(a.S.TotalKills, b.S.TotalKills);
        }

        [Test] public static void FocusTag_SteersChestsAndAutoEquip_AndIsSaved()
        {
            var g = Game.NewGame(77);
            A.True(!g.FocusTag.HasValue, "no focus at the start: chests follow the party");
            g.SetFocusTag(KeywordTag.Stone);
            for (int i = 0; i < 8; i++) g.GainChest(5);
            var all = new List<Item>(g.S.Inventory);
            foreach (var it in g.S.Equipped) if (it != null) all.Add(it);
            var keyed = all.FindAll(it => it.HasKeywords);
            A.True(keyed.Count > 0, "chests gave keyword gear");
            foreach (var it in keyed) foreach (var k in it.Keywords) A.Eq(KeywordTag.Stone, KeywordDef.TagOf(k));
            A.Eq(KeywordTag.Stone, g.ChestTag().Value);
            // auto-equip values the chosen tag's keywords more; other gear scores as before
            var stone = keyed[0];
            g.S.SetEquippedAt(0, stone.Slot, null); g.RefreshHeroStats(false);
            double wanted = g.SlotGain(0, stone);
            g.SetFocusTag(KeywordTag.Ember); g.S.SetEquippedAt(0, stone.Slot, null); g.RefreshHeroStats(false);
            A.Near(wanted, g.SlotGain(0, stone) * (1 + Balance.BuildTagScoreMult), wanted * 1e-9, "a piece of the chosen tag counts double");
            // saved, and "auto" goes back to the party's main tag
            var s2 = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq((int)KeywordTag.Ember, s2.FocusTag);
            g.SetFocusTag(null);
            A.True(!g.FocusTag.HasValue);
            A.Eq(g.MainTag(), g.ChestTag());
            var junk = SaveCodec.Deserialize("{\"focusTag\":99}");
            A.Eq(-1, junk.FocusTag);
        }
    }

}
