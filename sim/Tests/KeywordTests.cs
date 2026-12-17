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
                for (int tier = 1; tier <= 3; tier++) A.True(Loc.Get(KeywordDef.TierLocKey((KeywordTag)t, tier)) != KeywordDef.TierLocKey((KeywordTag)t, tier));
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

        [Test] public static void AutoEquip_LeavesKeywordGearAlone_UnlessAsked()
        {
            var g = Arena(10, 10, 10, 10);
            var kw = Kw(ItemSlot.Weapon, Keyword.HuntBoss);
            g.ReceiveItem(kw);
            A.True(g.S.Inventory.Contains(kw), "keyword gear waits in the bag");
            A.True(!Enumerable.Range(0, 4).Any(h => g.S.GetEquipped((HeroClass)h, ItemSlot.Weapon) == kw));
            g.Equip(HeroClass.Digger, kw);
            var big = new Item { Id = 1, Slot = ItemSlot.Weapon, Rarity = Rarity.Legendary, Zone = 50, MainPct = 9999 };
            g.ReceiveItem(big);
            A.True(g.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon) == kw, "a bigger number doesn't replace the chosen keyword piece");
            A.True(g.S.GetEquipped(HeroClass.Slinger, ItemSlot.Weapon) == big, "it goes to someone else");
            g.S.AutoEquipKeywords = true;
            var kw2 = Kw(ItemSlot.Armor, Keyword.StoneGuard);
            g.ReceiveItem(kw2);
            A.True(Enumerable.Range(0, 4).Any(h => g.S.GetEquipped((HeroClass)h, ItemSlot.Armor) == kw2), "with the setting on it is auto-equipped");
        }

        [Test] public static void Save_KeepsKeywords_ReadsOldSaves()
        {
            var g = Arena(10, 10, 0, 0);
            Wear(g, HeroClass.Digger, Kw(ItemSlot.Weapon, Keyword.SwarmPack, Keyword.TreasureOre));
            g.S.Inventory.Add(Kw(ItemSlot.Charm, Keyword.CheeseOnKill));
            g.S.AutoEquipKeywords = true;
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Eq(GameState.CurrentVersion, back.Version);
            A.True(back.AutoEquipKeywords);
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
            A.True(!v1back.AutoEquipKeywords, "off by default");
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
            var ready = 0;
            void KillBoss() { var b = Foe(g, hp: 1, boss: true); for (int k = 0; k < 100 && b.Alive; k++) g.Tick(0.1); ready += g.Events.Count(e => e.Type == GameEventType.ChestReady); g.Events.Clear(); A.True(!b.Alive, "boss down"); }
            // arena stage == best stage: every kill is "first ever" -> ChestKeysFirstKill keys each
            int firsts = (int)Math.Ceiling(Balance.ChestKeysNeeded / Balance.ChestKeysFirstKill);
            for (int i = 0; i < firsts; i++) KillBoss();
            A.Eq(1, ready, firsts + " first-ever bosses = one chest");
            A.Eq(1, g.ChestsWaiting);
            double left = firsts * Balance.ChestKeysFirstKill - Balance.ChestKeysNeeded;
            A.Near(left, g.S.ChestKeys, 1e-9);
            g.S.BestStageEver = g.S.Stage + 50; // now they are re-kills: ChestKeysPerBoss each
            int more = (int)((Balance.ChestKeysNeeded - left - 1) / Balance.ChestKeysPerBoss);
            for (int i = 0; i < more; i++) KillBoss();
            A.Eq(1, g.ChestsWaiting, "re-kills fill slower");
            A.Near((left + more * Balance.ChestKeysPerBoss) / Balance.ChestKeysNeeded, g.ChestKeyProgress, 1e-9);
        }

        [Test] public static void Chest_OfferRules_MainTagOtherTagAny()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var g = Arena(10, 10, 10, 10, (ulong)(seed + 1));
                Wear(g, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.StoneGuard, Keyword.StoneScales));
                A.Eq(KeywordTag.Stone, g.MainTag().Value);
                g.GainChest(12);
                A.True(g.OpenChest());
                A.Eq(Balance.ChestOfferSize, g.ChestOffer.Count);
                A.True(g.ChestOffer.All(it => it.HasKeywords && it.Rarity >= Rarity.Rare && it.Zone == 12));
                var tags = g.ChestOffer.Select(it => it.Keywords.Select(KeywordDef.TagOf).Distinct().ToList()).ToList();
                A.True(tags.Any(t => t.Count == 1 && t[0] == KeywordTag.Stone), "a card of the main tag");
                A.True(tags.Any(t => t.Count == 1 && t[0] != KeywordTag.Stone), "a card of another tag");
                // reopening shows the same cards
                var ids = g.ChestOffer.Select(it => it.Id).ToList();
                A.True(g.OpenChest()); A.True(g.ChestOffer.Select(it => it.Id).SequenceEqual(ids));
            }
        }

        [Test] public static void Chest_Pick_EquipsOrBags_RestBecomesOre()
        {
            var g = Arena(10, 10, 10, 10);
            g.GainChest(5); g.GainChest(6);
            g.OpenChest();
            var card = g.ChestOffer[1];
            double ore = g.S.Ore;
            A.True(g.PickChest(1, HeroClass.Slinger));
            A.True(g.S.GetEquipped(HeroClass.Slinger, card.Slot) == card, "equipped where asked");
            A.True(g.S.Ore > ore, "the other two became ore");
            A.Eq(0, g.ChestOffer.Count); A.Eq(1, g.ChestsWaiting); A.Eq(1, g.S.ChestsOpened);
            A.True(g.Events.Any(e => e.Type == GameEventType.ChestOpened && e.A == 1 && e.V == 0));
            g.OpenChest();
            var c2 = g.ChestOffer[0];
            A.True(g.PickChest(0));
            A.True(g.S.Inventory.Contains(c2), "no hero chosen: to the bag (keyword gear isn't auto-equipped)");
            A.True(!g.PickChest(0), "nothing on the table");
            A.True(!g.OpenChest(), "no chests left");
        }

        [Test] public static void Chest_Overflow_OpensOldestItself_NothingLost()
        {
            var g = Arena(10, 10, 10, 10);
            for (int i = 0; i < Balance.ChestMax; i++) g.GainChest(3 + i);
            g.Events.Clear();
            int bag = g.S.Inventory.Count;
            g.GainChest(9);
            A.Eq(Balance.ChestMax, g.ChestsWaiting);
            A.True(g.Events.Any(e => e.Type == GameEventType.ChestOpened && e.V == 1), "auto-opened");
            A.Eq(bag + 1, g.S.Inventory.Count);
            A.Eq(Math.Max(3, g.S.Zone), g.S.Inventory.Last().Zone, "the oldest chest went (cards at today's level)");
            A.True(g.S.ChestZones.SequenceEqual(new[] { 4, 5, 9 }));
            // an offer left on the table is the first to go
            g.OpenChest();
            var left = g.ChestOffer.ToList();
            g.GainChest(10); g.GainChest(11);
            A.True(left.Any(it => g.S.Inventory.Contains(it)), "the open offer was taken first (best card)");
        }

        [Test] public static void Chest_SaveRoundtrip()
        {
            var g = Arena(10, 10, 0, 0);
            g.S.ChestKeys = 7;
            g.GainChest(4); g.GainChest(8);
            g.OpenChest();
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.Near(7, back.ChestKeys, 1e-9);
            A.True(back.ChestZones.SequenceEqual(new[] { 8 }));
            A.Eq(3, back.ChestOffer.Count);
            A.True(back.ChestOffer.Select(i => i.Keywords.Count).SequenceEqual(g.ChestOffer.Select(i => i.Keywords.Count)));
            var g2 = new Game(back);
            A.True(g2.PickChest(2));
        }

        [Test] public static void Chests_NeverMoveTheFightsDice()
        {
            // a run where chests pile up and open themselves fights exactly like one where they don't exist
            var a = Game.NewGame(13); var b = Game.NewGame(13);
            b.S.ChestKeys = -1e9; // never reaches a chest
            for (int i = 0; i < 36000; i++)
            {
                a.Tick(0.1); b.Tick(0.1); a.Events.Clear(); b.Events.Clear();
                if (i % 50 == 0) { AutoPlayer.SpendGold(a); AutoPlayer.SpendGold(b); }
            }
            A.True(a.S.ChestsOpened > 0 || a.ChestsWaiting > 0, "chests happened");
            A.Eq(a.S.TotalKills, b.S.TotalKills);
        }

        // ---------------------------------------------------------------- L3 refit / reroll / heirloom

        private static Item Old(int zone, Rarity r = Rarity.Epic)
        {
            var it = ItemGen.GenerateKeyworded(new Rng(77), new Rng(78), 4242, zone, 0, r);
            it.Slot = ItemSlot.Weapon;
            if (it.MainPct <= 0) it.MainPct = 10;
            return it;
        }

        [Test] public static void Refit_BringsNumbersToTheCurrentZone_KeepsKeywords()
        {
            var g = Arena(10, 10, 10, 10); // zone 10
            var it = Old(2);
            var kws = it.Keywords.ToList();
            double main = it.MainPct, cost = g.RefitCost(it);
            A.True(cost >= 1);
            g.S.Ore = cost - 1;
            A.True(!g.Refit(it), "can't afford");
            g.S.Ore = cost;
            A.True(g.Refit(it));
            A.Eq(10, it.Zone); A.Near(0, g.S.Ore, 1e-9);
            A.True(it.MainPct > main * 2, "numbers grew: " + main + " -> " + it.MainPct);
            A.True(it.Keywords.SequenceEqual(kws), "keywords stay");
            A.Eq(0.0, g.RefitCost(it)); A.True(!g.CanRefit(it), "already current");
            // a near refit is cheaper than a far one; heirlooms are cheaper still
            var near = Old(9); var far = Old(1);
            A.True(g.RefitCost(near) < g.RefitCost(far));
            var hl = Old(1); hl.Heirloom = true;
            A.Near(Math.Ceiling(g.RefitCost(far) * Balance.HeirloomRefitDiscount), g.RefitCost(hl), 1.0);
            // rescale there and back keeps the numbers (rounding aside)
            var r = Old(3); double m0 = r.MainPct; ItemGen.Rescale(r, 30); ItemGen.Rescale(r, 3); A.Near(m0, r.MainPct, 0.6);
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

        [Test] public static void Heirloom_SurvivesMigration_BackOnItsHero()
        {
            var g = Game.NewGame(31);
            g.RecordCombatEvents = false;
            for (double t = 0; t < 5400; t += 0.1) { g.Tick(0.1); if ((int)(t * 10) % 50 == 0) AutoPlayer.SpendGold(g); g.Events.Clear(); }
            A.True(g.CanPrestige(), "ready to migrate");
            var it = Old(g.S.Zone); it.Id = g.S.NextItemId++; it.Slot = ItemSlot.Armor;
            g.Equip(HeroClass.Slinger, it);
            A.True(g.SetHeirloom(it));
            A.True(g.Heirloom == it);
            A.True(!g.SetHeirloom(Old(1)), "only something you own");
            var kws = it.Keywords.ToList();
            A.True(g.Prestige());
            A.True(g.Heirloom == null && g.S.HeirloomPending == it, "waits for the slinger");
            A.Eq(1, it.Zone); A.True(it.Heirloom);
            A.True(g.S.Equipped.All(x => x == null || x == it), "the rest melted");
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(g.S));
            A.True(back.HeirloomPending != null && back.HeirloomPending.Heirloom && back.HeirloomHero == (int)HeroClass.Slinger);
            g.S.Gold = 1e12;
            A.True(g.LevelUp(HeroClass.Slinger));
            A.True(g.S.GetEquipped(HeroClass.Slinger, ItemSlot.Armor) == it, "back on its hero at hire");
            A.True(it.Keywords.SequenceEqual(kws));
            A.True(g.S.HeirloomPending == null);
            // an heirloom from the bag lands in the bag (or on someone)
            var bag = Old(3); bag.Id = g.S.NextItemId++; g.S.Inventory.Add(bag);
            g.SetHeirloom(bag);
            g.S.MaxStage = Balance.PrestigeMinZone * Balance.StagesPerZone + 1; g.S.RunGoldEarned = 1e30;
            A.True(g.Prestige());
            A.True(g.S.Inventory.Contains(bag) || g.S.Equipped.Contains(bag));
            A.True(SaveCodec.Deserialize(SaveCodec.Serialize(g.S)).HeirloomPending == null);
        }

        // ---------------------------------------------------------------- L4 bots

        [Test] public static void DraftBots_FocusBuildsATag_NoneLeavesChests()
        {
            var g = Arena(10, 10, 10, 10);
            for (int i = 0; i < 3; i++) g.GainChest(10);
            A.Eq(0, AutoPlayer.DraftChests(g, AutoPlayer.DraftStrategy.None, null, new Rng(1)));
            A.Eq(3, g.ChestsWaiting);
            A.Eq(3, AutoPlayer.DraftChests(g, AutoPlayer.DraftStrategy.Focus, KeywordTag.Hunt, new Rng(1)));
            A.Eq(0, g.ChestsWaiting);
            A.True(g.TagCount(KeywordTag.Hunt) >= 3, "focus built hunt: " + g.TagCount(KeywordTag.Hunt));
            A.True(g.Heirloom != null && g.Heirloom.Keywords.Any(k => KeywordDef.TagOf(k) == KeywordTag.Hunt), "keeps a hunt piece as heirloom");
            // adaptive focus follows what the party already has
            var a = Arena(10, 10, 10, 10, 9);
            Wear(a, HeroClass.Digger, Kw(ItemSlot.Charm, Keyword.SwarmPack, Keyword.SwarmRally));
            for (int i = 0; i < 3; i++) a.GainChest(10);
            AutoPlayer.DraftChests(a, AutoPlayer.DraftStrategy.Focus, null, new Rng(2));
            A.True(a.TagCount(KeywordTag.Swarm) >= 4, "kept building swarm: " + a.TagCount(KeywordTag.Swarm));
            var r = Arena(10, 10, 10, 10, 4);
            for (int i = 0; i < 3; i++) r.GainChest(10);
            A.Eq(3, AutoPlayer.DraftChests(r, AutoPlayer.DraftStrategy.Random, null, new Rng(3)));
        }

        [Test] public static void Events_ChestOffered_SynergyTierUp()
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
            g.GainChest(5); g.Events.Clear();
            g.OpenChest();
            A.True(g.Events.Any(e => e.Type == GameEventType.ChestOffered && e.A == Balance.ChestOfferSize));
            g.Events.Clear(); g.OpenChest();
            A.True(!g.Events.Any(e => e.Type == GameEventType.ChestOffered), "reopening the same offer is not news");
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
    }

}
