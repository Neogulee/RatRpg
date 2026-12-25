using System;
using System.IO;
using System.Linq;
using System.Reflection;
using RatRpg.Core;
using RatRpg.Unity;
using UnityEngine;

/// <summary>Audio checks (stream D): music layers, crossfades, sound bursts. Called from Main in order.</summary>
public static partial class PreviewProgram
{
    // [audio] boss music layer: fades in on a boss stage, out again after
    private static void AudioBossLayer()
    {
        var g = G; var runner = Runner;
            {
                int bossStage = (g.S.Stage / Balance.StagesPerZone + 1) * Balance.StagesPerZone;
                float HoldBoss()
                {
                    float best = 0f;
                    for (int k = 0; k < 40; k++)   // hold the party on a boss stage
                    {
                        if (g.S.Stage != bossStage) { g.S.Stage = bossStage; g.ResetCombat(); }
                        foreach (var h in g.Heroes) h.Hp = h.MaxHp;   // a wiped party would retreat at once
                        foreach (var u in g.Enemies) if (u.IsBoss) { u.Hp = u.MaxHp = 1e300; u.Atk = 0; }   // an endless, harmless boss: the check is about music, not the fight
                        FakeRuntime.Run(0.1f);
                        best = Math.Max(best, Music.BossLayerLevel);
                    }
                    return best;
                }
                float inBoss = HoldBoss();
                g.S.Stage = bossStage + 1;
                g.ResetCombat();
                FakeRuntime.Run(4f);
                float after = Music.BossLayerLevel;
                // the player's "boss music layer: off" setting keeps the calm tune through the fight
                bool was = Music.BossLayerOn;
                Music.BossLayerOn = false;
                float offInBoss = HoldBoss();
                Music.BossLayerOn = was;
                g.S.Stage = bossStage + 1;
                g.ResetCombat();
                FakeRuntime.Run(4f);
                Console.WriteLine($"[audio] boss layer level: in boss {inBoss:0.00}, after {after:0.00}, setting off {offInBoss:0.00}");
                if (inBoss < 0.9f || after > 0.01f || offInBoss > 0.001f) throw new Exception("boss music layer did not fade in/out");
            }
    }

    // [audio] biome change crossfade: old loop dips out, new one comes back up
    private static void AudioCrossfade()
    {
        var g = G; var runner = Runner;
            {
                var from = Music.CurrentBiome;
                var to = BiomeDef.All.First(b => b.Key != from).Key;
                Music.PlayBiome(to); Music.FinishPending();
                FakeRuntime.Run(0.4f);
                float mid = Music.SwitchLevel;
                FakeRuntime.Run(2.5f);
                Console.WriteLine($"[audio] music switch {from}->{to}: level mid-fade {mid:0.00}, settled {Music.SwitchLevel:0.00}");
                if (mid > 0.8f || Music.SwitchLevel < 0.99f) throw new Exception("music switch did not fade");
                Music.PlayBiome(from); Music.FinishPending();
                FakeRuntime.Run(3f);
            }
    }

    // [audio] burst: six different sounds in one frame -> only a few get through
    private static void AudioBurst()
    {
        var g = G; var runner = Runner;
            {
                FakeRuntime.Run(1f);
                int before = Sfx.Dropped, plays = AudioSource.Plays;
                foreach (var k in new[] { "coin", "level", "milestone", "cart", "fail", "legend" }) Sfx.Play(k);
                Sfx.Play(Sfx.HitKey());
                Console.WriteLine($"[audio] burst of 7: played {AudioSource.Plays - plays}, dropped {Sfx.Dropped - before}");
                if (AudioSource.Plays - plays > 4) throw new Exception("too many sounds at once");
            }
    }

    // [audio] window not focused: music and sound effects follow their own background modes
    private static void AudioBackgroundPolicy()
    {
        int sm = Sfx.BackgroundMode, mm = Music.BackgroundMode;
        // Our own hit must really play: battle keeps playing the biome hit, so Sfx's "same sound within 0.25 s" rule
        // swallowed this call and the check read the volume of whatever battle hit came last (seed-dependent pass/fail,
        // e.g. seed 16451). Use another biome's hit clip (also a combat sound) and retry past the busy-moment rule.
        float Hit()
        {
            for (int k = 0; k < 12; k++)
            {
                FakeRuntime.Run(0.3f);
                int plays = AudioSource.Plays;
                // a hit clip battle is NOT playing right now (battle uses the current biome's), still a combat sound
                string key = "hit";
                foreach (var cand in new[] { "hit:sewer", "hit:mushroom", "hit:owltower", "hit:catcastle", "hit" })
                    if (cand != Sfx.HitKey()) { key = cand; break; }
                Sfx.Play(key, 0.8f);
                if (AudioSource.Plays > plays) return Sfx.LastVolume;
            }
            throw new Exception("the test hit sound never played (throttled or busy for 3.6 s)");
        }
        float focused = Hit();
        // defaults: both "quieter"
        Music.SetFocused(false);
        FakeRuntime.Run(1.5f);
        float mQuiet = Music.FocusLevel, sQuiet = Hit();
        // music off, sound effects unchanged
        Music.BackgroundMode = 2; Sfx.BackgroundMode = 0;
        FakeRuntime.Run(1.5f);
        float mOff = Music.FocusLevel, sSame = Hit();
        int before = AudioSource.Plays;
        Sfx.BackgroundMode = 2; FakeRuntime.Run(0.5f); Sfx.Play(Sfx.HitKey(), 0.8f);
        bool sfxSilent = AudioSource.Plays == before;
        Music.SetFocused(true);
        FakeRuntime.Run(1.5f);
        float mBack = Music.FocusLevel;
        Sfx.BackgroundMode = sm; Music.BackgroundMode = mm;
        Console.WriteLine($"[audio] background: music quiet {mQuiet:0.00} off {mOff:0.00} refocused {mBack:0.00}; hit vol focused {focused:0.000} quiet {sQuiet:0.000} same {sSame:0.000} off-silent {sfxSilent}");
        if (Math.Abs(mQuiet - 0.35f) > 0.01f || mOff > 0.001f || mBack < 0.999f || Math.Abs(sQuiet - focused * 0.35f * 0.5f) > 0.001f
            || Math.Abs(sSame - focused) > 0.001f || !sfxSilent)
            throw new Exception("background sound policy wrong");
    }

    // [audio] glance sounds: in the background ("quieter") they keep full volume while fight noise drops further
    private static void AudioGlance()
    {
        int sm = Sfx.BackgroundMode;
        Sfx.BackgroundMode = 1;
        bool wasRunning = Runner.enabled;
        Runner.enabled = false;   // no game sounds in between: each Vol() measures exactly one sound
        float Vol(GameEventType t) { FakeRuntime.Run(0.5f); Sfx.ResetBusy(); Sfx.LastVolume = -1f; Sfx.OnGameEvent(new GameEvent { Type = t, S = "x" }); return Sfx.LastVolume; }
        float chimeF = Vol(GameEventType.PrestigeAvailable), discF = Vol(GameEventType.NewSpecies);
        Music.SetFocused(false);
        float chimeB = Vol(GameEventType.PrestigeAvailable), discB = Vol(GameEventType.NewSpecies), cartB = Vol(GameEventType.CartAppeared), pupB = Vol(GameEventType.PupAppeared), coinB = Vol(GameEventType.Achievement);
        Sfx.BackgroundMode = 2;
        float chimeOff = Vol(GameEventType.PrestigeAvailable);
        Music.SetFocused(true);
        Sfx.BackgroundMode = sm;
        FakeRuntime.Run(1.5f);
        Runner.enabled = wasRunning;
        Console.WriteLine($"[audio] glance (background, quieter): chime {chimeF:0.000}->{chimeB:0.000}, discover {discF:0.000}->{discB:0.000}, cart {cartB:0.000}, pup {pupB:0.000}, coin {coinB:0.000}; off mode chime played {chimeOff >= 0}");
        if (chimeB != chimeF || discB != discF || chimeF <= 0 || cartB <= 0 || Math.Abs(pupB - 0.8f * Sfx.Volume) > 0.001f || coinB >= cartB || chimeOff >= 0) throw new Exception("glance sounds wrong");
    }

    // [audio] music cache stays small: after visiting every biome only the playing tune (+ one incoming) is kept
    private static void AudioCache()
    {
        // main-thread cost of switching to a tune not heard yet vs the worker's compute time
        var back = Music.CurrentBiome;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Music.PlayBiome("owltower", 3);
        double callMs = sw.Elapsed.TotalMilliseconds;
        Music.FinishPending();
        double totalMs = sw.Elapsed.TotalMilliseconds;
        Music.PlayBiome(back); Music.FinishPending();
        Console.WriteLine($"[audio] new tune: PlayBiome {callMs:0.0} ms on the main thread, ready after {totalMs:0} ms on a worker");
        FakeRuntime.Run(3f);
        Console.WriteLine($"[audio] music cache: {Music.CachedClipCount} clips held after {AudioClip.Created.Count(c => c.name.StartsWith("music_"))} made");
        if (Music.CachedClipCount > 4) throw new Exception("music cache keeps old tunes");
    }

    // [audio] another app fullscreen (E's GameRunner.Yielding): music fades out, every sound skipped, all back afterwards
    private static void AudioYield()
    {
        bool wasRunning = Runner.enabled;
        Runner.enabled = false;
        Music.YieldOverride = true;
        FakeRuntime.Run(1.5f);
        float mYield = Music.FocusLevel;
        Sfx.ResetBusy();
        int before = AudioSource.Plays;
        Sfx.OnGameEvent(new GameEvent { Type = GameEventType.CartAppeared });
        Sfx.OnGameEvent(new GameEvent { Type = GameEventType.PrestigeAvailable });
        bool silent = AudioSource.Plays == before;
        Music.YieldOverride = false;
        FakeRuntime.Run(1.5f);
        float mBack = Music.FocusLevel;
        Sfx.ResetBusy();
        before = AudioSource.Plays;
        Sfx.OnGameEvent(new GameEvent { Type = GameEventType.CartAppeared });
        bool back = AudioSource.Plays == before + 1;
        Music.YieldOverride = null;
        Runner.enabled = wasRunning;
        Console.WriteLine($"[audio] yield to fullscreen: music {mYield:0.00}, cart/chime silent {silent}; after: music {mBack:0.00}, cart plays {back}");
        if (mYield > 0.001f || !silent || mBack < 0.999f || !back) throw new Exception("yield sound policy wrong");
    }

    // [audio] ambience bed: follows the biome, keeps going with music off, silent while yielding to a fullscreen app
    private static void AudioAmbience()
    {
        var back = Music.CurrentBiome;
        var to = BiomeDef.All.First(b => b.Key != back).Key;
        Music.PlayBiome(to); Music.FinishPending();
        FakeRuntime.Run(3f);
        string playing = Ambience.Playing;
        float on = Ambience.Level;
        float mv = Music.Volume;
        Music.Volume = 0f;
        FakeRuntime.Run(0.5f);
        float musicOff = Ambience.Level;
        Music.Volume = mv;
        Music.YieldOverride = true;
        FakeRuntime.Run(1.5f);
        float yielding = Ambience.Level;
        Music.YieldOverride = null;
        Music.PlayBiome(back); Music.FinishPending();
        FakeRuntime.Run(3f);
        // time of day (C's table): walk the meadow from its first zone to its last and listen to the bed change
        var seen = new System.Collections.Generic.List<string>();
        int zpb = BiomeDef.ZonesPerBiome, meadowFirst = Array.FindIndex(BiomeDef.All, b => b.Key == "meadow") * zpb + 1;
        int savedStage = G.S.Stage;
        foreach (int zib in new[] { 0, zpb / 2 - 1, zpb * 3 / 4 - 1, zpb - 1 })
        {
            G.S.Stage = (meadowFirst + zib - 1) * Balance.StagesPerZone + 1;
            G.ResetCombat();
            Music.PlayBiome("meadow");
            FakeRuntime.Run(0.1f); Music.FinishPending(); FakeRuntime.Run(3f);
            seen.Add(Ambience.Playing);
        }
        G.S.Stage = savedStage; G.ResetCombat();
        Music.PlayBiome(back); FakeRuntime.Run(0.1f); Music.FinishPending(); FakeRuntime.Run(3f);
        Console.WriteLine($"[audio] ambience through the meadow's day: {string.Join(" -> ", seen)}");
        if (string.Join(",", seen) != "meadow_dawn,meadow,meadow_dusk,meadow_night") throw new Exception("ambience does not follow the time of day");
        Console.WriteLine($"[audio] ambience: {playing} level {on:0.000}, music off {musicOff:0.000}, yielding {yielding:0.000}, back to {Ambience.Playing}, beds held {Ambience.CachedClipCount}");
        if (playing == null || !playing.StartsWith(to) || on <= 0f || Math.Abs(musicOff - on) > 0.001f || yielding > 0.001f || Ambience.Playing == null || !Ambience.Playing.StartsWith(back) || Ambience.CachedClipCount > 2)
            throw new Exception("ambience bed wrong");
    }

    // [audio] marching footsteps: quiet steps while walking to the next stage, none while fighting
    private static void AudioSteps()
    {
        var g = G;
        FakeRuntime.Run(1f);
        int before = Sfx.StepsPlayed;
        g.TransitionTimer = Balance.StageTransitionTime;
        FakeRuntime.Run((float)Balance.StageTransitionTime);
        int marching = Sfx.StepsPlayed - before;
        // then: no step on any frame where nobody is walking (a strong party may clear the next stage and march again — those steps are fine)
        int after = 0;
        for (int k = 0; k < 30; k++)
        {
            before = Sfx.StepsPlayed;
            FakeRuntime.Run(0.05f);
            if (!g.Marching && Sfx.StepsPlayed > before) after++;
        }
        Console.WriteLine($"[audio] footsteps: {marching} during a {Balance.StageTransitionTime:0.0}s march, {after} while standing in 1.5s after");
        if (marching < 2 || after > 0) throw new Exception("marching footsteps wrong");
    }

    // [audio] can anything be heard at all? one AudioListener, and first-run levels well above "practically silent"
    private static void AudioAudible()
    {
        bool listener = Runner.gameObject.GetComponent<AudioListener>() != null;
        // first-run defaults: drop any volume a scenario set, read the defaults, put things back
        var keys = new[] { "sfx_volume", "music_volume", "ambience_volume" };
        var saved = keys.Select(k => PlayerPrefs.GetInt(k, -1)).ToArray();
        foreach (var k in keys) PlayerPrefs.DeleteKey(k);
        float mv = Music.Volume, sv = Sfx.Volume, av = Ambience.Volume;
        for (int k = 0; k < keys.Length; k++) if (saved[k] >= 0) PlayerPrefs.SetInt(keys[k], saved[k]);
        double Rms(string name) { var c = AudioClip.Created.LastOrDefault(x => x.name == name && x.Data != null); return c == null ? 0 : Math.Sqrt(c.Data.Average(v => (double)v * v)); }
        double Db(double x) { return 20 * Math.Log10(Math.Max(x, 1e-9)); }
        double music = Db(mv * Rms("music_meadow")), hit = Db(0.8 * sv * Rms("sfx_hit")), amb = Db(av * Rms("amb_meadow"));
        Console.WriteLine($"[audio] audible: listener {listener}; first-run volumes music {mv:0.0} sfx {sv:0.0} ambience {av:0.0} -> rms music {music:0} dBFS, hit {hit:0} dBFS, ambience {amb:0} dBFS");
        if (!listener) throw new Exception("no AudioListener: the game would be silent");
        if (music < -36 || hit < -34 || amb < -42) throw new Exception("first-run audio practically inaudible");
    }

    // [audio] loot bundle sounds (L1): A's events each play their sound once; a self-opening (overflow) chest stays quiet
    private static void AudioLoot()
    {
        bool wasRunning = Runner.enabled;
        Runner.enabled = false;
        int Plays(GameEventType t, double v)
        {
            FakeRuntime.Run(0.5f);
            Sfx.ResetBusy();
            int before = AudioSource.Plays;
            Sfx.OnGameEvent(new GameEvent { Type = t, A = 1, V = v, S = "0" });
            return AudioSource.Plays - before;
        }
        int opened = Plays(GameEventType.ChestOpened, 1), tier = Plays(GameEventType.SynergyTierUp, 2);
        int rosterPlays = 0;
        foreach (var k in new[] { "join", "slot" }) { FakeRuntime.Run(0.5f); Sfx.ResetBusy(); int b0 = AudioSource.Plays; Sfx.PlayRoster(k); rosterPlays += AudioSource.Plays - b0; }
        Runner.enabled = wasRunning;
        Console.WriteLine($"[audio] roster sounds (F1, before A's events): {rosterPlays}/2");
        if (rosterPlays != 2) throw new Exception("roster sounds missing");
        Console.WriteLine($"[audio] loot events: chest opened {opened}, synergy {tier}");
        if (opened != 1 || tier != 1) throw new Exception("loot event sounds wrong");
    }

    // [audio] game-feel pass (G): kill coins climb a semitone per quick kill and reset after a pause; the ending fanfare
    // dips the music; frenzy and the burrow-family events make a sound (a growing pup only via its MemberJoined)
    private static void AudioGameFeel()
    {
        bool wasRunning = Runner.enabled;
        Runner.enabled = false;
        int Fire1(GameEventType t, double v = 0)
        {
            Sfx.ResetBusy();
            int before = AudioSource.Plays;
            Sfx.OnGameEvent(new GameEvent { Type = t, A = 1, V = v, S = "m1" });
            return AudioSource.Plays - before;
        }
        FakeRuntime.Run(3f);
        var steps = new System.Collections.Generic.List<int>();
        for (int k = 0; k < 10; k++) { Fire1(GameEventType.EnemyKilled); steps.Add(Sfx.KillStep); FakeRuntime.Run(0.3f); }
        FakeRuntime.Run(2.5f);
        Fire1(GameEventType.EnemyKilled);
        int afterPause = Sfx.KillStep;
        FakeRuntime.Run(0.5f);
        int frenzy = Fire1(GameEventType.FrenzyStarted);
        FakeRuntime.Run(0.5f);
        int joined = Fire1(GameEventType.MemberJoined, 3), grown = Fire1(GameEventType.PupGrown);
        FakeRuntime.Run(0.5f);
        int assigned = Fire1(GameEventType.MemberAssigned), merged = Fire1(GameEventType.MembersMerged);
        FakeRuntime.Run(0.5f);
        int ending = Fire1(GameEventType.Ending);
        FakeRuntime.Run(0.6f);
        float duck = Music.DuckLevelNow;
        FakeRuntime.Run(7.5f);
        float duckAfter = Music.DuckLevelNow;
        Runner.enabled = wasRunning;
        Console.WriteLine($"[audio] game feel: kill steps {string.Join(",", steps)} then {afterPause} after a pause; frenzy {frenzy}, joined {joined}, pup grown {grown}, assigned {assigned}, merged {merged}, ending {ending}; music duck {duck:0.00} -> {duckAfter:0.00}");
        if (steps[0] != 0 || steps[4] != 4 || steps[9] != 7 || afterPause != 0 || frenzy != 1 || joined != 1 || grown != 0 || assigned != 1 || merged != 1
            || ending != 1 || duck > 0.3f || duckAfter < 0.999f)
            throw new Exception("game-feel sounds wrong");
    }

    // [audio] music rests: after a stretch of play the tune fades out (ambience stays), comes back after the rest,
    // and a boss on the field or a new biome brings it back early
    private static void AudioRests()
    {
        bool wasRunning = Runner.enabled;
        Runner.enabled = false;   // the game holds still (no boss arriving mid-check); the music driver keeps ticking
        // A rest never starts during a boss fight, and with the game frozen the boss would stand there forever: the check
        // failed whenever the seed happened to leave a boss on the field here (seed 639337619327160944). Test both cases on purpose.
        int stageBefore = G.S.Stage, plainStage = (G.S.Stage - 1) / Balance.StagesPerZone * Balance.StagesPerZone + 1;
        G.S.Stage = plainStage + Balance.StagesPerZone - 1;
        G.ResetCombat();
        for (int k = 0; k < 200 && !G.Enemies.Exists(u => u.IsBoss); k++) G.Tick(0.05);
        bool bossUp = Game.IsBossStage(G.S.Stage) && G.Enemies.Exists(u => u.IsBoss);
        Music.SetRestSpans(6f, 8f);
        FakeRuntime.Run(8f);
        bool heldForBoss = !Music.Resting;
        G.S.Stage = plainStage;
        G.ResetCombat();
        FakeRuntime.Run(0.1f);
        Music.SetRestSpans(6f, 8f);    // rest starts at 6 s, silent at 10 s, ends at 14 s, full again at 17 s, next rest at 20 s
        FakeRuntime.Run(10.5f);
        bool resting = Music.Resting; float restLevel = Music.RestLevel, amb = Ambience.Level;
        FakeRuntime.Run(7f);
        bool backAfterRest = !Music.Resting && Music.RestLevel > 0.99f;
        FakeRuntime.Run(3.5f);
        bool resting2 = Music.Resting;
        var other = BiomeDef.All.First(b => b.Key != Music.CurrentBiome).Key;
        var home = Music.CurrentBiome;
        Music.PlayBiome(other); Music.FinishPending(); FakeRuntime.Run(1.5f);
        bool newBiomeEnds = !Music.Resting;
        Music.PlayBiome(home); Music.FinishPending(); FakeRuntime.Run(4f);
        // the setting turns rests off
        Music.Rests = false;
        FakeRuntime.Run(12f);
        bool offNoRest = !Music.Resting && Music.RestLevel > 0.99f;
        Music.Rests = true;
        Music.SetRestSpans(180f, 120f);
        G.S.Stage = stageBefore;
        G.ResetCombat();
        Runner.enabled = wasRunning;
        Console.WriteLine($"[audio] music rests: held during a boss {bossUp && heldForBoss}, resting {resting} (music {restLevel:0.00}, ambience {amb:0.00}), back after the rest {backAfterRest}, rest again {resting2}, new biome ends it {newBiomeEnds}, setting off keeps playing {offNoRest}");
        if (!bossUp || !heldForBoss || !resting || restLevel > 0.01f || amb <= 0f || !backAfterRest || !resting2 || !newBiomeEnds || !offNoRest) throw new Exception("music rests wrong");
    }

    // [audio] no bed may sound like rain (playtest 12-23): rain is steady noise above ~1.5 kHz. The median 20 ms frame ignores
    // birds and other passing tones, so what is left is the hiss that never stops, relative to the whole bed.
    // The old beds measured -30 (meadow) to -18 dB (sewer); today's sit at -39 or lower.
    private static void AudioNotRain()
    {
        var worst = ("", -99.0);
        foreach (var b in BiomeDef.All)
            foreach (DayPhase ph in Enum.GetValues(typeof(DayPhase)))
            {
                string key = Ambience.KeyOf(b.Key, ph);
                if (key == b.Key && ph != DayPhase.Day) continue;
                double db = Hiss(Ambience.Compute(b.Key, ph), 22050);
                if (db > worst.Item2) worst = (key, db);
            }
        Console.WriteLine($"[audio] rain check: steadiest hiss is {worst.Item1} at {worst.Item2:0} dB under its bed (limit -36)");
        if (worst.Item2 > -36) throw new Exception($"ambience {worst.Item1} hisses like rain: {worst.Item2:0.0} dB");
    }

    private static double Hiss(float[] d, int rate)
    {
        double a = 1 - Math.Exp(-2 * Math.PI * 1500 / rate), sum = 0, frame = 0;
        var low = new double[4];
        int size = rate / 50;
        var frames = new System.Collections.Generic.List<double>();
        for (int i = 0; i < d.Length; i++)
        {
            double y = d[i];
            sum += y * y;
            for (int k = 0; k < low.Length; k++) { low[k] += a * (y - low[k]); y -= low[k]; }
            frame += y * y;
            if ((i + 1) % size == 0) { frames.Add(Math.Sqrt(frame / size)); frame = 0; }
        }
        frames.Sort();
        return 20 * Math.Log10(frames[frames.Count / 2] / Math.Sqrt(sum / d.Length));
    }

    // [audio] a fast fight like the 12-25 playtest shot (zone 38, heroes around level 800): how dense do the combat sounds get?
    private static void AudioFastFight()
    {
        var g = G;
        const int zone = 38;
        const float span = 30f;
        int stage = (zone - 1) * Balance.StagesPerZone + 1;
        for (int i = 0; i < HeroDef.Count; i++) g.S.HeroLevels[i] = 800;
        void Hold() { g.S.Stage = stage; g.ResetCombat(); }
        Hold();
        Music.PlayBiome(BiomeDef.ForZone(zone).Key); Music.FinishPending();
        FakeRuntime.Run(3f);
        var log = new System.Collections.Generic.List<(float t, string key, float vol)>();
        float start = Time.unscaledTime;
        Sfx.Started = (k, v) => log.Add((Time.unscaledTime - start, k, v));
        int dropped = Sfx.Dropped;
        var born = new System.Collections.Generic.Dictionary<long, float>();
        while (Time.unscaledTime - start < span)
        {
            foreach (var h in g.Heroes) h.Hp = h.MaxHp;
            foreach (var u in g.Enemies)   // every enemy stands about 1.5 s, however strong the preview's save happens to be
            {
                if (!born.TryGetValue(u.SpawnId, out var at)) { born[u.SpawnId] = at = Time.unscaledTime; u.MaxHp = u.Hp = 1e300; u.Atk = 0; }
                if (Time.unscaledTime - at > 1.5f) u.Hp = 1;
            }
            if (g.S.Stage < stage || g.S.Stage > stage + Balance.StagesPerZone - 2) Hold();
            FakeRuntime.Run(0.1f);
        }
        Sfx.Started = null;
        File.WriteAllLines(Path.Combine(_out, "fastfight.csv"), log.Select(e => FormattableString.Invariant($"{e.t:0.000},{e.key},{e.vol:0.000}")));
        int hits = log.Count(e => e.key.StartsWith("hit"));
        int worst = 0;
        foreach (var e in log) worst = Math.Max(worst, log.Count(o => o.t >= e.t && o.t < e.t + 1f));
        Console.WriteLine($"[audio] fast fight (zone {zone}, {span:0}s): {log.Count / span:0.0} sounds/s, hits {hits / span:0.0}/s, busiest second {worst}, dropped {Sfx.Dropped - dropped}; "
            + string.Join(" ", log.GroupBy(e => e.key).OrderByDescending(x => x.Count()).Select(x => x.Key + "=" + x.Count())));
        if (hits < span * 0.7f || hits > span * 2.5f) throw new Exception($"hits in a long fight should settle to about two a second, got {hits / span:0.0}");
        for (int i = 1; i < log.Count; i++)
        {
            if (log[i].key.StartsWith("hit") && log[i].key == log.Take(i).LastOrDefault(e => e.key.StartsWith("hit")).key) throw new Exception("the same hit sample twice in a row: " + log[i].key);
            if (log[i].key.StartsWith("kill") && log[i - 1].key.StartsWith("kill") && log[i].t == log[i - 1].t) throw new Exception("two kill coins in one frame");
        }
    }
}
