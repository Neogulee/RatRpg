using System;
using System.IO;
using System.Linq;
using System.Reflection;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

/// <summary>Scripted UI session: boots the game, plays, clicks through every tab, and saves draw lists.</summary>
public static partial class PreviewProgram
{
    private static string _out;
    private static GameRunner Runner; // shared with the scenario files
    private static Game G;
    private static int _shots;

    /// <summary>Runs the tour; a failed check leaves one last picture of the screen as it was (zz_failure) for the CI artifact.</summary>
    public static int Main(string[] args)
    {
        try { return Tour(args); }
        catch (Exception e)
        {
            Console.WriteLine("Unhandled exception: " + e);
            try { File.WriteAllText(Path.Combine(_out, "zz_failure.json"), FakeRuntime.DrawList()); } catch (Exception) { } // too early to draw
            return 1;
        }
    }

    private static int Tour(string[] args)
    {
        _out = args.Length > 0 ? args[0] : "preview_out";
        Directory.CreateDirectory(_out);
        if (Directory.Exists(FakeRuntime.DataPath)) Directory.Delete(FakeRuntime.DataPath, true);
        Directory.CreateDirectory(FakeRuntime.DataPath);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { Directory.Delete(FakeRuntime.DataPath, true); } catch (IOException) { } };
        Screen.width = 1600; Screen.height = 300;

        // reproducible runs: PREVIEW_SEED=<n> replays a CI failure exactly
        var env = Environment.GetEnvironmentVariable("PREVIEW_SEED");
        ulong seed = string.IsNullOrEmpty(env) ? (ulong)DateTime.UtcNow.Ticks : ulong.Parse(env);
        Console.WriteLine("[preview] seed " + seed + " (set PREVIEW_SEED to replay)");
        // nothing that decides the tour may come from the wall clock, or the seed would not replay
        GameRunner.OfflineFixedSlices = 20;
        ulong games = 0;
        GameRunner.NewGameSeed = () => seed + 7919 * ++games;
        var fresh = new GameState { RngState = seed };
        File.WriteAllText(Path.Combine(FakeRuntime.DataPath, "save.json"), SaveCodec.Serialize(fresh));

        PlayerPrefs.SetInt("panel_open", 1); // the menu was open when the game was last closed: it must not come back by itself (UI-34)
        // what Unity does at startup
        typeof(Bootstrap).GetMethod("Init", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        FakeRuntime.Run(3);
        Shot("01_first_seconds"); // mini mode: what a new player sees first
        if (RatRpg.Unity.UiRoot.PanelOpen) throw new Exception("the panel should start folded (mini mode)");
        ShellStart();
        FakeRuntime.All<RatRpg.Unity.UiRoot>().First().SetPanelOpen(true, 0); // the rest of the tour works in the open panel
        FakeRuntime.Run(0.3f);

        // self-test of the blocked-button checker: cover a tab button and expect a report
        var tab = FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Tab2");
        var cover = UiKit.Image("TestCover", tab.transform.parent, new Color(0, 0, 0, 0), true);
        UiKit.Place(cover.rectTransform, 0, 0, 1, 1);
        FakeRuntime.Run(0.1f);
        if (!FakeRuntime.BlockedButtons().Any(s => s.Contains("Tab2"))) throw new Exception("blocked-button checker failed its self-test");
        UnityEngine.Object.Destroy(cover.gameObject);
        FakeRuntime.Run(0.1f);

        var runner = UnityEngine.Object.FindAnyObjectByType<GameRunner>();
        var g = runner.Game;
        Runner = runner; G = g;
        // play ~25 minutes quickly (the UI keeps running every few seconds of game time)
        for (int minute = 0; minute < 25; minute++)
        {
            for (int i = 0; i < 1200; i++) { g.Tick(0.05); }
            g.Events.Clear();
            AutoPlayer.SpendGold(g);
            FakeRuntime.Run(0.5f);
        }
        // dress up: unlock some hats and click portraits to cycle them
        for (int i = 0; i < 26; i++) if (!g.S.Achievements.Contains("x" + i)) g.S.Achievements.Add("x" + i);
        var portraits = FakeRuntime.All<UnityEngine.UI.Button>().Where(b => b.gameObject.name == "Portrait").ToList();
        for (int p = 0; p < portraits.Count; p++) for (int k = 0; k <= p * 2 + 1; k++) portraits[p].onClick.Invoke();
        FakeRuntime.Run(2);
        Shot("02_party_after_25min");
        // PREVIEW_ONLY=strip: just the staged strip moments, for a quick look while working on them (CI runs everything)
        if (Environment.GetEnvironmentVariable("PREVIEW_ONLY") == "strip")
        {
            Liveliness(); StripMoments(); FieldOnShortStrips(); EndsOfTheStrip(); EndingScene(); HitMaskCheck();
            ShellScenarios();
            Console.WriteLine($"[preview] {_shots} shots, {FakeRuntime.Exceptions.Count} exceptions (strip only)");
            return FakeRuntime.Exceptions.Count == 0 ? 0 : 1;
        }
        if (Environment.GetEnvironmentVariable("PREVIEW_ONLY") == "menu") // a quick look at one stream's screens (seconds, not the whole tour)
        {
            MenuScenarios();
            Console.WriteLine($"[preview] {_shots} shots (menu only), {FakeRuntime.Exceptions.Count} exceptions, {Debug.Errors.Count} logged errors");
            return FakeRuntime.Exceptions.Count + Debug.Errors.Count == 0 ? 0 : 1;
        }
        // mini mode: fold the panel, the battle strip takes the width, the rail opens tabs
        MiniMode();
        // transparent mode (B2): ground strip + fighters over three desktops, and the click-through hit test (E3)
        TransparentMode();
        // moving the strip by the ground, coming back from the taskbar (E, Scenarios.Platform.cs)
        PlatformScenarios();
        // glance signals (B3): edge pulse for the cart / a wall hint, off for the cart in "important only"
        GlanceSignals();
        // the lost pup (A): wanders across, pink pulse, click → acorns, counted on the Records tab
        LostPup();
        // frameless window (B1 step 2): corner pin/minimize/close, header drag handle, window switches in Settings
        WindowChrome();
        // desktop composites (R1): the strip on fake light/dark desktops at 1920/2560/3440, measured by render.py's gates
        DeskShots();
        // hover help on the party buttons: next level, the distance to the awakening, what "max" buys
        PartyTooltips();
        // the Rally skill unlocks at zone 5: click it like a player would
        if (!g.SkillReady(0)) throw new Exception("Rally should be ready by zone " + g.S.Zone);
        FakeRuntime.All<UnityEngine.UI.Button>().First(b => b.gameObject.name == "Skill0" && b.gameObject.activeInHierarchy).onClick.Invoke(); // R5: an icon over the party
        FakeRuntime.Run(1f);
        if (g.S.SkillActive[0] <= 0) throw new Exception("Rally click did nothing");
        Shot("02b_skill_rally");

        string[] tabs = { "tab_gear", "tab_village", "tab_migrate", "tab_records", "tab_settings" };
        for (int i = 0; i < tabs.Length; i++)
        {
            FakeRuntime.Click(Loc.Get(tabs[i]));
            FakeRuntime.Run(0.5f);
            Shot("0" + (3 + i) + "_" + tabs[i]);
        }

        // personal records: empty ones read "—", filled ones in both languages (English is the longer line)
        PersonalRecords();

        // gear tab with the longest possible item description selected (legendary charm)
        var legend = ItemGen.Generate(g.Rng, g.S.NextItemId++, 12, 0, false, Rarity.Legendary);
        legend.Slot = ItemSlot.Charm;
        g.S.Inventory.Insert(0, legend);
        FakeRuntime.Click(Loc.Get("tab_gear"));
        FakeRuntime.Run(0.3f);
        var stashItem = FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.name == "Item");
        if (stashItem != null) { stashItem.onClick.Invoke(); FakeRuntime.Run(0.3f); Shot("08_gear_selected"); }
        {
            // hover an equipped slot: its full description
            var worn = FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.name == "Slot" && b.gameObject.Components.OfType<RatRpg.Unity.TooltipSource>().Any());
            if (worn != null)
            {
                Runner.enabled = false; // a find in these moments would redraw the list under the pointer (seed 24576)
                worn.gameObject.Components.OfType<RatRpg.Unity.TooltipSource>().First().OnPointerEnter(null);
                FakeRuntime.Run(0.3f);
                ExpectText("  (" + Prefix("item_zone"), "equipped slot tooltip");
                Shot("08d_tooltip_slot");
                FakeRuntime.Unhover();
                Runner.enabled = true;
                FakeRuntime.Run(0.2f);
            }
        }

        // gear comparison: a stash weapon vs what the best-fit hero wears, stat by stat
        GearCompare();

        // migrate, then show the confirmation popup
        while (!g.CanPrestige()) { for (int i = 0; i < 1200; i++) g.Tick(0.05); g.Events.Clear(); AutoPlayer.SpendGold(g); if (g.S.PlayTime > 4 * 3600) break; }
        FakeRuntime.Click(Loc.Get("tab_migrate"));
        FakeRuntime.Run(0.5f);
        // the advice line follows the same rule as auto-migrate: check both "still moving" and "past the peak"
        if (g.PendingAcorns() >= g.S.Acorns + 1)
        {
            g.AcornRatePeak = 0;
            FakeRuntime.Run(0.3f);
            if (g.SecondsSinceProgress < AutoPlayer.PrestigeStallSeconds)
                ExpectOnScreen(Loc.Get("migrate_advice_ok"), "advice while still progressing");
            g.AcornRatePeak = g.AcornRate * 10; // efficiency has clearly fallen off
            FakeRuntime.Run(0.3f);
            ExpectOnScreen(Loc.Get("migrate_advice_good"), "advice past the peak");
            Shot("05b_migrate_advice");
        }
        FakeRuntime.Click(Loc.F("migrate_btn", NumberFormat.Short(g.PendingAcorns())).Split('(')[0].Trim());
        FakeRuntime.Run(0.3f);
        Shot("09_migrate_popup");
        FakeRuntime.Click(Loc.Get("ok"));
        FakeRuntime.Run(2);
        Shot("10_after_migration");

        // hover help: talent (net effect after the held-acorn bonus), building (before → after), tradition (permanent)
        MigrateTooltips();

        // English + large window
        FakeRuntime.Click(Loc.Get("tab_settings"));
        FakeRuntime.Run(0.3f);
        FakeRuntime.Click(Loc.Get("set_help"));
        FakeRuntime.Run(0.2f);
        Shot("07b_help_1");
        for (int pg = 0; pg < 3; pg++) { FakeRuntime.Click(Loc.Get("help_next")); FakeRuntime.Run(0.1f); }
        Shot("07c_help_4");
        FakeRuntime.Click(Loc.Get("help_next")); FakeRuntime.Run(0.1f);
        Shot("07c_help_5");
        FakeRuntime.Click(Loc.Get("ok"));
        FakeRuntime.Run(0.2f);
        FakeRuntime.Click(Loc.Get("set_language"));
        FakeRuntime.Run(0.5f);
        FakeRuntime.Click("Party");
        FakeRuntime.Run(0.5f);
        Shot("11_english_party");
        Screen.width = 1280; Screen.height = 640;
        FakeRuntime.Run(1);
        Shot("12_large_window");
        Screen.width = 1000; Screen.height = 280;
        FakeRuntime.Run(1);
        Shot("13_compact_window");
        Screen.width = 1600; Screen.height = 300;
        FakeRuntime.Click("Settings");
        FakeRuntime.Run(0.3f);
        FakeRuntime.Click(Prefix("set_textsize")); // normal -> large
        FakeRuntime.Click(Prefix("set_textsize")); // -> extra large (the 1600x300 window steps it back down to fit)
        FakeRuntime.Click("Party");
        FakeRuntime.Run(0.5f);
        Shot("13b_ui_scale_130");
        FakeRuntime.Click("Settings");
        FakeRuntime.Run(0.3f);
        FakeRuntime.Click(Prefix("set_textsize")); // -> small
        FakeRuntime.Click(Prefix("set_textsize")); // -> normal again
        FakeRuntime.Click(Loc.Get("set_language")); // back to Korean: later screens get checked in both languages overall
        FakeRuntime.Run(0.3f);
        if (Loc.Lang != "ko") throw new Exception("language toggle did not return to Korean");
        FakeRuntime.Click(Loc.Get("tab_party"));
        FakeRuntime.Run(0.3f);

        // enemy attack frame: a hit on a hero flashes the attacker's _atk sprite and leans it toward the party
        EnemyAttackFrame();

        // hero expression portraits on the party tab: happy after a boss kill, hurt when low (hurt wins)
        HeroPortraits();

        // final lap: entering a biome names the trick it echoes (shown once, in place of the first-lap biome tip)
        LapEchoToast();

        // achievement toast with a title (C): the longest one must fit the toast strip, in both languages
        AchievementTitles();
        Loc.Lang = g.S.Language;

        // cheese cart: appears, gets clicked, gives a reward toast
        g.CartTimer = Balance.CartIntervalMax; // keep the natural spawn away, or a new cart can pop up right after the click
        g.CartVisibleTimer = Balance.CartVisibleTime * 0.6;
        FakeRuntime.Run(0.5f);
        Shot("19_cart_visible");
        var cartBtn = FakeRuntime.All<UnityEngine.UI.Button>().FirstOrDefault(b => b.gameObject.name == "Cart");
        if (cartBtn == null) throw new Exception("cart button not shown");
        cartBtn.onClick.Invoke();
        FakeRuntime.Run(1f);
        if (g.CartVisible) throw new Exception("cart still visible after click");
        Shot("20_cart_clicked");
        // stuck at a wall: the failure toast carries a concrete hint (two lines must fit)
        WallHint();
        // version line at the bottom of Settings (E): scroll there and read it
        VersionLine();
        // save recovered from a backup (E): popup text in both languages
        SaveRecovered();
        Loc.Lang = g.S.Language;
        // "notifications: important only": routine toasts vanish, wall hints and discoveries stay
        QuietToasts();

        // "so close!" bundling: three better tries in a row show one toast now and only the best one after the window
        SoCloseBundling();

        // coming back after 3 hours away
        OfflineInSlices();
        runner.RunOffline(3 * 3600);
        for (int i = 0; i < 200 && g.OfflineRunning; i++) FakeRuntime.Run(0.05f);
        FakeRuntime.Run(0.5f);
        Shot("21_offline_popup");
        // every optional line at once (migrations, new zones, finds, cap), in both languages: must fit the popup
        OfflineFull();

        // visit every biome (and a named boss) to check decor, trait icons, shields, crowns
        Screen.width = 1600; Screen.height = 300;
        FakeRuntime.Click(Loc.Get("tab_party"));
        int zpb = BiomeDef.ZonesPerBiome;
        var visits = new[] { (zpb + 3, "14_mushroom"), (2 * zpb + 3, "15_sewer"), (3 * zpb + 3, "16_catcastle"), (4 * zpb + 3, "17_owltower"), (5 * zpb, "18_final_boss") };
        foreach (var (zone, shot) in visits)
        {
            var st = g.S;
            st.Stage = zone * Balance.StagesPerZone - (shot.Contains("boss") ? 0 : 5);
            st.MaxStage = st.BestStageEver = Math.Max(st.BestStageEver, st.Stage);
            for (int i = 0; i < HeroDef.Count; i++) st.HeroLevels[i] = (shot.Contains("boss") ? 60 : 40) * zone;
            g.RefreshHeroStats(true);
            g.ResetCombat();
            FakeRuntime.Run(shot.Contains("boss") ? 6 : 1.5f);
            Shot(shot);
        }
        // the ending scene (G3) plays first; the popup comes after it
        for (int i = 0; i < 20 && !FakeRuntime.All<UnityEngine.UI.Text>().Any(t => t.gameObject.activeInHierarchy && t.text == Loc.Get("ending_title")); i++) FakeRuntime.Run(0.5f);
        // the named boss rearing up for its slam (telegraph must be visible)
        FakeRuntime.Click(Loc.Get("ok")); // the ending popup from the shot above
        g.S.Stage = 5 * zpb * Balance.StagesPerZone;
        for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 25 * 5 * zpb; // weak enough that the boss stands
        var wornAtBoss = (Item[])g.S.Equipped.Clone(); Array.Clear(g.S.Equipped, 0, g.S.Equipped.Length); // and without their gear, which is worth this zone now (12-26)
        g.RefreshHeroStats(true);
        g.ResetCombat();
        for (int i = 0; i < 10 && g.Enemies.Count == 0; i++) g.Tick(0.05);
        foreach (var u in g.Enemies) if (u.Named) u.SlamTimer = 0.01;
        bool caught = false;
        for (int i = 0; i < 40 && !caught; i++)
        {
            foreach (var u in g.Enemies) if (u.Named) u.Hp = u.MaxHp * 0.8; // keep it standing for the shot
            FakeRuntime.Run(0.1f);
            foreach (var u in g.Enemies) if (u.Named && u.SlamWindupFrac > 0.7) caught = true;
        }
        if (!caught) throw new Exception("named boss never wound up a slam: " + string.Join(", ", g.Enemies.Select(u => u.Key + (u.Named ? "*" : ""))));
        Shot("18b_boss_slam_windup");
        FakeRuntime.Run(1f);
        // keyboard shortcut: "2" fires Sniff when it is ready
        g.S.SkillCooldown[1] = 0; g.S.SkillActive[1] = 0;
        bool menuWas = RatRpg.Unity.UiRoot.PanelOpen;
        FakeRuntime.All<RatRpg.Unity.UiRoot>().First().SetPanelOpen(false, -1); // the keys are the fight's only while nothing is open (UI-24)
        FakeRuntime.Run(0.05f);
        UnityEngine.InputSystem.Keyboard.Pressed.Add("digit2");
        FakeRuntime.Run(0.05f);
        UnityEngine.InputSystem.Keyboard.Pressed.Clear();
        if (g.S.SkillActive[1] <= 0) throw new Exception("key 2 did not fire Sniff");
        if (menuWas) FakeRuntime.All<RatRpg.Unity.UiRoot>().First().SetPanelOpen(true, -1);
        // a late lap after the ending, in English (longest zone title)
        var langBefore = g.S.Language;
        g.S.Language = "en"; Loc.Lang = "en";
        g.S.Stage = g.S.MaxStage = 245 * Balance.StagesPerZone + 9;
        g.ResetCombat();
        FakeRuntime.Run(2f);
        Shot("18c_late_lap_en");
        {
            // lap-colored enemies (C): the "@lap<n>" sprite, without the old whole-sprite tint on top
            int lapNow = BiomeDef.Lap(g.S.Zone);
            var battle = FakeRuntime.All<RatRpg.Unity.BattleView>().First();
            var dict = (System.Collections.IDictionary)typeof(RatRpg.Unity.BattleView).GetField("_enemies", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(battle);
            if (lapNow < 1) throw new Exception("late-lap scene is not on a post-ending lap");
            runner.enabled = false;
            // step the fight by hand until a wave is up (the scene above may have ended in a wipe), then freeze
            for (int t = 0; t < 2400 && !g.Enemies.Any(u => u.Alive && !u.Enraged); t++) { g.Tick(0.05); g.Events.Clear(); }
            FakeRuntime.Run(0.5f);
            var live = g.Enemies.FirstOrDefault(u => u.Alive && dict.Contains(u.SpawnId) && !u.Enraged && u.SlamWindupFrac <= 0);
            if (live == null) throw new Exception("no enemy on screen for the lap-color check");
            {
                var view = dict[live.SpawnId];
                var img = (UnityEngine.UI.Image)view.GetType().GetField("Sprite").GetValue(view);
                string art = (img.sprite != null && img.sprite.name.StartsWith("hd_") ? "hd_enemy_" : "enemy_") + live.SpriteKey; // a boss wears C's double-density picture [cross:C]
                var want = SpriteFactory.Get(art + "@lap" + lapNow);
                var atk = SpriteFactory.Get(art + "_atk@lap" + lapNow);
                if (img.sprite != want && img.sprite != atk) throw new Exception("enemy on lap " + lapNow + " is not using its lap-colored sprite");
                if (img.color.r < 0.99f && img.color.g < 0.99f) throw new Exception("lap-colored enemy is still tinted");
            }
            Shot("18e_lap_colors_en");
            runner.enabled = true;
        }
        g.S.Language = langBefore; Loc.Lang = langBefore;
        // a named boss introduces itself in its own bubble (content stream) [cross:C]
        g.S.Stage = 2 * zpb * Balance.StagesPerZone;
        for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 25 * 2 * zpb; // weak enough that the boss stands
        g.RefreshHeroStats(true);
        g.ResetCombat();
        for (int i = 0; i < 8; i++) { g.Tick(0.05); foreach (var u in g.Enemies) if (u.Named) u.Hp = u.MaxHp = 1e30; FakeRuntime.Run(0.1f); }
        var named = g.Enemies.First(u => u.Named);
        if (!Loc.Get("bossline_" + named.SpriteKey).Split('|').Any(l => FakeRuntime.DrawList().Contains(l))) throw new Exception("boss greeting not shown: " + named.Key);
        Shot("18d_boss_greeting");
        Array.Copy(wornAtBoss, g.S.Equipped, wornAtBoss.Length); g.RefreshHeroStats(false);

        // offline popup on next launch
        // soak: 20 minutes of real-time frames; live UI objects must stay bounded
        FakeRuntime.Click(Loc.Get("tab_party"));
        var counts = new System.Collections.Generic.List<int>();
        for (int minute = 0; minute < 20; minute++)
        {
            FakeRuntime.Run(60, 20);
            counts.Add(UnityEngine.Object.AllObjects.Count);
        }
        Console.WriteLine("[preview] live objects per minute: " + string.Join(",", counts));
        int early = counts.Take(5).Max(), late = counts.Skip(15).Max();
        if (late > early * 1.3 + 50) throw new Exception($"UI object leak: {early} -> {late}");
        IconRegistryStaysSmall();

        // [audio] boss music layer: fades in on a boss stage, out again after
        AudioBossLayer();

        // [audio] biome change crossfade: old loop dips out, new one comes back up
        AudioCrossfade();

        // [audio] burst: six different sounds in one frame -> only a few get through
        AudioBurst();
        AudioBackgroundPolicy();
        AudioGlance();
        MenuScenarios();   // stream B2 (Scenarios.Menu.cs)
        RosterScenarios(); // stream B3 (Scenarios.Roster.cs)
        AudioYield();
        AudioAmbience();
        AudioSteps();
        AudioLoot();
        AudioGameFeel();
        AudioRests();
        AudioFastFight();
        AudioNotRain();

        // render every music loop and sound effect to WAV; check levels
        for (int lap = 1; lap <= 4; lap++) { Music.PlayBiome("catcastle", lap); Music.FinishPending(); }   // [audio] every post-ending lap's boss layer gets level-checked too
        foreach (var b in BiomeDef.All)
        {
            Music.PlayBiome(b.Key);
            Music.FinishPending();   // loops are computed on a worker thread
            string hk = Sfx.HitKey();   // [audio] each biome has its own hit sound
            if (hk != "hit:" + b.Key && !(b.Key == "meadow" && hk == "hit")) throw new Exception("biome " + b.Key + " plays hit sound " + hk);
        }
        foreach (var clip in AudioClip.Created)
        {
            if (clip.Data == null) continue;
            float peak = clip.Data.Max(v => Math.Abs(v));
            double rms = Math.Sqrt(clip.Data.Average(v => (double)v * v));
            Console.WriteLine($"[audio] {clip.name,-18} {clip.Data.Length / (double)clip.Frequency,5:0.0}s peak {peak:0.00} rms {rms:0.000}");
            if (peak > 1.0f) throw new Exception("clipping in " + clip.name);
            // [audio] level rules: every clip at most 0.35 peak (this is a quiet desktop game), none silent or broken
            if (clip.Data.Any(v => float.IsNaN(v) || float.IsInfinity(v))) throw new Exception("NaN/inf samples in " + clip.name);
            if (peak > 0.355f) throw new Exception($"{clip.name} too loud: peak {peak:0.00} > 0.35");
            if (rms < 0.01) throw new Exception($"{clip.name} is (nearly) silent: rms {rms:0.0000}");
            if (clip.Data.Count(v => Math.Abs(v) >= peak * 0.999f) > clip.Data.Length / 50) throw new Exception(clip.name + " is flat-topped (hard clipped) for more than 2% of samples");
            if (clip.name.StartsWith("music_") || clip.name.StartsWith("sfx_") || clip.name.StartsWith("amb_")) WriteWav(Path.Combine(_out, clip.name + ".wav"), clip.Data, clip.Frequency);
        }
        AudioAudible();
        AudioCache();
        // boss mixes (loop + boss layer, as heard in game) so the overlay can be judged in context
        foreach (var layer in AudioClip.Created.Where(c => c.Data != null && c.name.EndsWith("_boss")))
        {
            var main = AudioClip.Created.LastOrDefault(c => c.Data != null && c.name == layer.name.Substring(0, layer.name.Length - 5) && c.Data.Length == layer.Data.Length);
            if (main == null) continue;
            var mix = main.Data.Zip(layer.Data, (a, b) => a + b).ToArray();
            float mpeak = mix.Max(v => Math.Abs(v));
            Console.WriteLine($"[audio] {main.name + "+boss",-18} {mix.Length / (double)main.Frequency,5:0.0}s peak {mpeak:0.00} rms {Math.Sqrt(mix.Average(v => (double)v * v)):0.000}");
            if (mpeak > 1.0f) throw new Exception("clipping in boss mix " + main.name);
            WriteWav(Path.Combine(_out, main.name + "_bossmix.wav"), mix, main.Frequency);
        }

        Console.WriteLine($"[preview] {_shots} shots, {FakeRuntime.Exceptions.Count} exceptions, {Debug.Errors.Count} logged errors, sfx plays {AudioSource.Plays}, dropped as too busy {Sfx.Dropped}");
        return FakeRuntime.Exceptions.Count + Debug.Errors.Count == 0 ? 0 : 1;
    }

    /// <summary>Deliver a game event to the UI as if the simulation had raised it (toasts, quips, sounds, panels).</summary>
    private static void Fire(GameEvent e)
    {
        var ui = FakeRuntime.All<RatRpg.Unity.UiRoot>().First();
        typeof(RatRpg.Unity.UiRoot).GetMethod("HandleEvent", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { e });
    }

    private static void WriteWav(string path, float[] data, int rate)
    {
        using (var bw = new BinaryWriter(File.Create(path)))
        {
            int bytes = data.Length * 2 * 2;   // two loops, 16-bit
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + bytes); bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write(bytes);
            // two loops so the seam can be heard
            for (int rep = 0; rep < 2; rep++) foreach (var v in data) bw.Write((short)Math.Round(Math.Max(-1, Math.Min(1, v)) * 32000));
        }
    }

    private static void ExpectOnScreen(string text, string what)
    {
        string probe = text.Length > 10 ? text.Substring(0, 10) : text;
        // a toast may wait its turn: with three lines up, the next one comes when the oldest has had UiRoot.ToastMinRead
        // (CI seed 8722: the chest line came 1 s later than this check looked). Present at once = no time passes.
        for (int k = 0; k < 30 && !FakeRuntime.DrawList().Contains(probe); k++) FakeRuntime.Run(0.1f);
        if (!FakeRuntime.DrawList().Contains(probe)) throw new Exception(what + ": expected to see \"" + probe + "\"");
    }

    /// <summary>The part of the "so close" line from the number on: unique per value (the start is the same for all).</summary>
    private static string CloserTail(double v)
    {
        string full = Loc.F("wall_closer", NumberFormat.Pct(v));
        return full.Substring(full.IndexOf(NumberFormat.Pct(v), StringComparison.Ordinal));
    }

    /// <summary>A format string's fixed text before its first placeholder ("배우기 (" from "배우기 ({0})").</summary>
    private static string Prefix(string key) { return Loc.F(key, "\u0001", "\u0001", "\u0001").Split('\u0001')[0]; }

    /// <summary>A button that reads as this ("name: value" on the settings page).</summary>
    private static void ExpectButton(string text, string what)
    {
        if (!FakeRuntime.All<UnityEngine.UI.Button>().Any(b => FakeRuntime.ButtonText(b).Contains(text))) throw new Exception(what + ": no button reads \"" + text + "\"");
    }

    private static void ExpectInString(string hay, string needle, string what)
    {
        if (!hay.Contains(needle)) throw new Exception(what + ": expected \"" + needle + "\" in \"" + hay + "\"");
    }

    private static void ExpectText(string text, string what)
    {
        if (!FakeRuntime.DrawList().Contains(text)) throw new Exception(what + ": expected to see \"" + text + "\"");
    }

    private static void ExpectNoText(string text, string what)
    {
        if (FakeRuntime.DrawList().Contains(text)) throw new Exception(what + ": did not expect \"" + text + "\"");
    }

    private static void ExpectNotOnScreen(string text, string what)
    {
        string probe = text.Length > 10 ? text.Substring(0, 10) : text;
        if (FakeRuntime.DrawList().Contains(probe)) throw new Exception(what + ": did not expect \"" + probe + "\"");
    }

    // the pictures the quality gates judge (render.py "quiet"): the strip with nothing going on
    private static readonly System.Text.RegularExpressions.Regex QuietShot = new System.Text.RegularExpressions.Regex(
        @"^desk_clear_\d+(_(camp|meadow|mushroom|sewer|catcastle|owltower|dawn|dusk|night|short_strip))?$");

    /// <summary>Take down notices still on screen. Which ones are up depends on the seed (a runaway caught by chance a moment
    /// ago = three pills = 4% of the air: gate Q1 failed at 21% with PREVIEW_SEED=24568).</summary>
    private static void ClearNotices()
    {
        var area = FakeRuntime.All<RectTransform>().First(r => r.gameObject.name == "Toasts");
        for (int i = area.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(area.GetChild(i).gameObject);
    }

    private static void Shot(string name)
    {
        if (QuietShot.IsMatch(name)) ClearNotices();
        bool popupOpen = FakeRuntime.All<UnityEngine.UI.Image>().Any(i => i.gameObject.name == "Popup");
        if (!popupOpen)
            foreach (var b in FakeRuntime.BlockedButtons())
            {
                Console.WriteLine("[preview] BLOCKED BUTTON in " + name + ": " + b);
                FakeRuntime.Exceptions.Add("blocked button " + b);
            }
        File.WriteAllText(Path.Combine(_out, name + ".json"), FakeRuntime.DrawList());
        _shots++;
    }
}
