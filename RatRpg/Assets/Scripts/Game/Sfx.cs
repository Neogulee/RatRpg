using System;
using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;

namespace RatRpg.Unity
{
    /// <summary>Tiny procedural sound effects (no audio assets). Quiet by default: this lives on a desktop.</summary>
    public static class Sfx
    {
        private static AudioSource _src;
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private const int Rate = 22050;

        public static float Volume
        {
            get { return PlayerPrefs.GetInt("sfx_volume", 6) / 10f; }
            set { PlayerPrefs.SetInt("sfx_volume", Mathf.Clamp((int)Math.Round(value * 10), 0, 10)); PlayerPrefs.Save(); }
        }

        /// <summary>While the window is not focused: 0 = same as focused, 1 = quieter (default), 2 = off. Kept per player.</summary>
        public static int BackgroundMode
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt("sfx_bg", 1), 0, 2); }
            set { PlayerPrefs.SetInt("sfx_bg", ((value % 3) + 3) % 3); PlayerPrefs.Save(); }
        }

        /// <summary>Volume factor for a background mode (shared with music): same / quieter / off.</summary>
        public static float BackgroundFactor(int mode) { return mode <= 0 ? 1f : mode == 1 ? 0.35f : 0f; }

        /// <summary>Window focus as last reported by Unity (see MusicDriver). Starts focused.</summary>
        public static bool Focused { get; internal set; } = true;

        /// <summary>Another app is fullscreen on our monitor (set each frame by Music): every sound is skipped, glance sounds too.</summary>
        public static bool Yielding { get; internal set; }

        /// <summary>Checks only: forget recent plays so the next sound is not dropped as "too busy" or throttled.</summary>
        public static void ResetBusy()
        {
            for (int i = 0; i < Recent.Length; i++) Recent[i] = -9f;
            LastPlayed.Clear();
        }

        /// <summary>Checks only: told about every sound that really starts (key, effective volume).</summary>
        internal static Action<string, float> Started;

        /// <summary>Effective volume of the last sound started (for checks).</summary>
        public static float LastVolume;

        public static void Init(GameObject host)
        {
            // Until 2026-12-17 the game had no AudioListener, so every volume a player picked was picked in silence:
            // forget those once so the audible defaults apply.
            if (PlayerPrefs.GetInt("audio_levels_v", 0) < 2)
            {
                foreach (var k in new[] { "sfx_volume", "music_volume", "ambience_volume" }) PlayerPrefs.DeleteKey(k);
                PlayerPrefs.SetInt("audio_levels_v", 2);
                PlayerPrefs.Save();
            }
            _src = host.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            // hit: one timbre per biome, all normalised to the same peak so changing biome never changes loudness
            Clips["hit"] = Norm(Make("hit", 0.05f, t => Noise(t) * Env(t, 0.05f) * 0.5f + Square(t, 180 - t * 1500) * Env(t, 0.05f) * 0.3f), HitPeak, HitRms);
            var lp = new OnePole();
            Clips["hit:mushroom"] = Norm(Make("hit_mushroom", 0.07f, t =>   // soft spore puff: low-passed noise + round low thump
                lp.Run(Noise(t), 0.18f) * Env(t, 0.07f) * 0.9f + Sine(t, 240 - t * 1400) * Env(t, 0.05f) * 0.5f), HitPeak, HitRms);
            var lp2 = new OnePole();
            Clips["hit:sewer"] = Norm(Make("hit_sewer", 0.09f, t =>         // wet splat + a tiny drip blip on the tail
                lp2.Run(Noise(t), 0.3f) * Env(t, 0.05f) * 0.7f + Sine(t, 120 + 40 * Sine(t, 35)) * Env(t, 0.06f) * 0.5f
                + (t > 0.055f ? Sine(t, 1500 + (t - 0.055f) * 9000) * Env(t - 0.055f, 0.035f) * 0.25f : 0f)), HitPeak, HitRms);
            Clips["hit:catcastle"] = Norm(Make("hit_catcastle", 0.09f, t => // armoured clang: square + inharmonic ring
                Noise(t) * Env(t, 0.015f) * 0.5f + (Square(t, 520) * 0.3f + Sine(t, 1387) * 0.45f + Sine(t, 2210) * 0.2f) * Env(t, 0.09f)), HitPeak, HitRms);
            Clips["hit:owltower"] = Norm(Make("hit_owltower", 0.07f, t =>  // hollow wooden thock: click + falling triangle
                Noise(t) * Env(t, 0.008f) * 0.3f + Tri(t, 330 - t * 1500) * Env(t, 0.07f) * 0.6f), HitPeak, HitRms);
            Clips["coin"] = Make("coin", 0.12f, t => Square(t, t < 0.05f ? 988 : 1319) * Env(t, 0.12f) * 0.35f);
            Clips["level"] = Make("level", 0.18f, t => Square(t, 523 + 600 * t / 0.18f) * Env(t, 0.18f) * 0.3f);
            Clips["milestone"] = Make("milestone", 0.45f, t => Square(t, Arp(t, new[] { 523f, 659f, 784f, 1047f }, 0.09f)) * Env(t, 0.45f) * 0.3f);
            Clips["boss"] = Make("boss", 0.6f, t => Square(t, Arp(t, new[] { 392f, 523f, 659f, 784f, 1047f }, 0.1f)) * Env(t, 0.6f) * 0.35f);
            Clips["fail"] = Make("fail", 0.4f, t => Square(t, 300 - 400 * t) * Env(t, 0.4f) * 0.3f);
            Clips["slam"] = Norm(Make("slam", 0.35f, t => (Noise(t) * 0.6f + Square(t, 90 - t * 120) * 0.5f) * Env(t, 0.35f) * 0.45f), 0.35f, 1f);   // peak 0.47 -> 0.35
            Clips["cart"] = Make("cart", 0.3f, t => Square(t, Arp(t, new[] { 784f, 988f, 1175f }, 0.08f)) * Env(t, 0.3f) * 0.3f);
            Clips["legend"] = Make("legend", 0.8f, t => (Square(t, Arp(t, new[] { 659f, 784f, 988f, 1319f, 1568f }, 0.12f)) * 0.25f + Sine(t, 1319) * 0.1f) * Env(t, 0.8f));
            // migration: a little "packing up and off we go" motif, rising and hopping
            Clips["migrate"] = Norm(Make("migrate", 0.9f, t => Jingle(t, new[] { 67f, 72f, 74f, 76f, 79f, 84f }, new[] { 0.1f, 0.1f, 0.1f, 0.1f, 0.12f, 0.38f }, 0.5f)), JinglePeak, JingleRms);
            // glance sounds: soft bells that cut through when the window is in the background (D2)
            Clips["chime"] = Norm(Make("chime", 1.0f, t => Bell(t, 0f, 1319f, 0.55f) + Bell(t, 0.22f, 1047f, 0.75f)), BellPeak, BellRms);              // "ding-dong": migration is ready
            Clips["discover"] = Norm(Make("discover", 0.8f, t => Bell(t, 0f, 1047f, 0.35f) + Bell(t, 0.09f, 1319f, 0.35f) + Bell(t, 0.18f, 1568f, 0.6f)), BellPeak, BellRms);   // rising sparkle: first sighting / relic
            // lost pup (A's event): tiny squeaks — high, short, gliding up; kept soft because high tones carry
            Clips["pup"] = Norm(Make("pup", 0.45f, t => Squeak(t, 0f, 2100f, 0.09f) + Squeak(t, 0.16f, 2300f, 0.11f)), SqueakPeak, SqueakRms);
            Clips["rescue"] = Norm(Make("rescue", 0.55f, t => Squeak(t, 0f, 1900f, 0.07f) + Squeak(t, 0.1f, 2300f, 0.07f) + Squeak(t, 0.2f, 2800f, 0.14f)
                + Bell(t, 0.22f, 2093f, 0.3f) * 0.5f), SqueakPeak, SqueakRms);

            // loot bundle (notes/loot.md): a chest opens by itself, a synergy tier clicks on
            Clips["chest_open"] = Norm(Make("chest_open", 0.75f, t =>
                (t < 0.26f ? Tri(t, 170 + t * 330) * (0.6f + 0.4f * Sine(t, 23)) * (float)Math.Sin(Math.PI * t / 0.26f) * 0.35f : 0f)   // lid creak
                + Bell(t, 0.24f, 1568f, 0.3f) + Bell(t, 0.31f, 2093f, 0.3f) + Bell(t, 0.38f, 2637f, 0.4f)), BellPeak, BellRms);      // and what's inside
            Clips["synergy"] = Norm(Make("synergy", 1.0f, t => Bell(t, 0f, 1047f, 0.8f) + Bell(t, 0.07f, 1319f, 0.8f) + Bell(t, 0.14f, 1568f, 0.8f)
                + Bell(t, 0.3f, 2093f, 0.7f) * 0.8f), BellPeak, BellRms);                                                                // rising shimmer: a set clicked into place

            // burrow family (notes/roster.md, F1): a newcomer's little "hello" (two soft notes and a squeak), and a light pat when the line-up changes
            Clips["join"] = Norm(Make("join", 0.5f, t => Jingle(t, new[] { 79f, 84f }, new[] { 0.11f, 0.3f }, 0.6f) * 0.8f + Squeak(t, 0.18f, 1800f, 0.08f) * 0.5f), 0.28f, 0.07f);
            Clips["slot"] = Norm(Make("slot", 0.09f, t => Noise(t) * Env(t, 0.012f) * 0.25f + Tri(t, 330 - t * 900) * Env(t, 0.07f) * 0.8f), 0.22f, 0.05f);
            foreach (var k in new[] { "join", "slot" }) Soften(Clips[k], 4000f);

            // roster merge (two members become one): a soft two-bell "pop" between join and synergy
            Clips["merge"] = Norm(Make("merge", 0.6f, t => Bell(t, 0f, 1175f, 0.45f) + Bell(t, 0.08f, 1760f, 0.5f)), BellPeak, BellRms);

            // kill coin (G game-feel): a tiny "ting" in 8 steps a semitone apart; quick kills climb, a pause resets
            for (int k = 0; k <= KillSteps; k++)
            {
                float hz = 1319f * (float)Math.Pow(2, k / 12.0);
                Clips["kill" + k] = Norm(Make("kill" + k, 0.14f, t => Bell(t, 0f, hz, 0.13f)), 0.22f, 0.05f);
            }

            // cheese-cart frenzy: a quick rising sweep that lands on a sparkle
            Clips["frenzy"] = Norm(Make("frenzy", 0.75f, t => (t < 0.42f ? Square(t, 330 + 1300 * t * t / 0.42f) * (float)Math.Sin(Math.PI * t / 0.42f) * 0.3f : 0f)
                + Bell(t, 0.38f, 2093f, 0.35f) + Bell(t, 0.45f, 2637f, 0.3f)), 0.32f, 0.08f);
            Soften(Clips["frenzy"], 4500f);
            Norm(Clips["frenzy"], 0.32f, 0.08f);

            // ending scene fanfare (B G3): pickup, held fifth, IV - V - I, final chord with a bell shimmer — 5 s
            Clips["fanfare"] = Norm(Make("fanfare", 5.0f, t =>
                Jingle(t, new[] { 67f, 72f, 76f, 79f, 77f, 76f, 74f, 72f }, new[] { 0.2f, 0.2f, 0.2f, 1.2f, 0.3f, 0.3f, 0.6f, 2.0f }, 1f)
                + Chord(t, 0.6f, new[] { 48f, 55f, 60f, 64f }, 1.3f) + Chord(t, 1.8f, new[] { 53f, 57f, 60f, 65f }, 0.7f)
                + Chord(t, 2.4f, new[] { 55f, 59f, 62f, 67f }, 0.7f) + Chord(t, 3.0f, new[] { 48f, 55f, 60f, 64f, 72f }, 2.0f)
                + (Bell(t, 3.05f, 2093f, 1.2f) + Bell(t, 3.25f, 2637f, 1.1f) + Bell(t, 3.45f, 3136f, 1.0f)) * 0.5f), JinglePeak, JingleRms);
            Soften(Clips["fanfare"], 5000f);
            Norm(Clips["fanfare"], JinglePeak, JingleRms);

            // marching footsteps: a soft low "tup", two slightly different so a walk does not sound like a metronome
            Clips["step"] = Norm(Make("step", 0.08f, t => (Noise(t) * Env(t, 0.025f) * 0.4f + Sine(t, 115 - t * 500) * Env(t, 0.07f)) * 0.6f), 0.2f, 1f);
            Clips["step2"] = Norm(Make("step2", 0.08f, t => (Noise(t) * Env(t, 0.025f) * 0.4f + Sine(t, 100 - t * 450) * Env(t, 0.07f)) * 0.6f), 0.2f, 1f);
            foreach (var k in new[] { "step", "step2" }) Soften(Clips[k], 1200f);

            // R2 "doesn't grate while you work": take the fizz off the noisy sounds. Hits and the boss slam
            // (heard most often) get a darker filter; bells and squeaks keep their tone on purpose.
            Soften(Clips["hit"], 2600f);
            Norm(Clips["hit"], HitPeak, HitRms);                       // hits stay loudness-matched across biomes
            Soften(Clips["hit:catcastle"], 4500f);
            Norm(Clips["hit:catcastle"], HitPeak, HitRms);
            Soften(Clips["slam"], 2200f);
            foreach (var k in new[] { "coin", "cart", "level", "milestone", "legend", "migrate", "boss" }) Soften(Clips[k], 5000f);
            // a hit is heard thousands of times: two more pitches of each, so a long fight is not one sample stamped over and over
            foreach (var k in new[] { "hit", "hit:mushroom", "hit:sewer", "hit:catcastle", "hit:owltower" })
            {
                Clips[k + "~1"] = Norm(Repitch(Clips[k], 0.89f), HitPeak, HitRms);
                Clips[k + "~2"] = Norm(Repitch(Clips[k], 1.09f), HitPeak, HitRms);
            }
            Raw.Clear(); // every clip is final now: 2 MB of samples that would sit in the managed heap for good (PLAT-10) [cross:D]
        }

        /// <summary>The same sound a little lower or higher (linear resampling).</summary>
        private static AudioClip Repitch(AudioClip clip, float ratio)
        {
            float[] d = Raw[clip];
            string name = clip.name.Substring(4) + (ratio < 1f ? "_lo" : "_hi");
            return Make(name, (d.Length - 1) / ratio / Rate, t =>
            {
                float at = t * Rate * ratio;
                int i = Math.Min(d.Length - 2, (int)at);
                return d[i] + (d[i + 1] - d[i]) * Math.Min(1f, at - i);
            });
        }

        // ------------------------------------------------------------ hits in a long fight
        // Four fast rats hit 3-5 times a second for hours. The first blows of a fight are full; as it goes on the hits
        // settle to about two a second and a little softer, and a lull of a few seconds makes them fresh again.
        private const float HitGapFresh = 0.25f, HitGapLong = 0.45f, HitVolFresh = 0.8f, HitVolLong = 0.55f;
        private const float HeatFull = 10f, HeatCool = 2f;   // hits until "long fight"; how fast that wears off per second
        private static float _hitHeat, _lastHit = -99f;
        private static int _hitVariant;
        /// <summary>How worn-in the current fight is: 0 fresh .. 1 long. For checks.</summary>
        public static float FightWear { get { return Math.Min(1f, _hitHeat / HeatFull); } }

        private static void PlayHit()
        {
            float now = Time.unscaledTime, since = now - _lastHit;
            float wear = Math.Max(0f, _hitHeat - Math.Max(0f, since - HitGapLong) * HeatCool) / HeatFull;
            if (since < HitGapFresh + (HitGapLong - HitGapFresh) * wear) return;
            _hitHeat = wear * HeatFull;
            string k = HitKey();
            int next = (_hitVariant + 1) % 5;   // base, low, base, high, low: never the same twice in a row
            string v = next == 1 || next == 4 ? k + "~1" : next == 3 ? k + "~2" : k;
            if (!Play(v, HitVolFresh + (HitVolLong - HitVolFresh) * wear)) return;
            _hitVariant = next;   // only a hit that rang moves on, so a dropped one cannot cause a repeat
            _lastHit = now;
            _hitHeat = Math.Min(HeatFull, _hitHeat + 1f);
        }

        /// <summary>Two-pole low-pass in place (zero-phase is not needed for one-shots).</summary>
        private static void Soften(AudioClip clip, float hz)
        {
            float[] d = Raw[clip];
            float a = 1f - (float)Math.Exp(-2 * Math.PI * hz / Rate), y1 = 0f, y2 = 0f;
            for (int i = 0; i < d.Length; i++) { y1 += a * (d[i] - y1); y2 += a * (y1 - y2); d[i] = y2; }
            clip.SetData(d, 0);
        }

        // ------------------------------------------------------------ marching footsteps (B's R6 walk between stages)
        private static float _stepTimer;
        private static bool _stepAlt;
        /// <summary>Footsteps started so far (for checks).</summary>
        public static int StepsPlayed;
        private const float StepEvery = 0.3f, StepVolume = 0.12f;

        private const int KillSteps = 7;
        private const float ComboWindow = 2f;
        private static int _killStep = -1, _killTop;
        private static float _lastKill = -99f;
        /// <summary>Semitone step of the last kill coin (0..7). For checks.</summary>
        public static int KillStep { get { return Math.Max(0, _killStep); } }

        private static void PlayKill()
        {
            float now = Time.unscaledTime;
            _killStep = now - _lastKill <= ComboWindow ? Math.Min(KillSteps, _killStep + 1) : 0;
            bool together = now - _lastKill < 0.09f;   // two rats fall in one blow: neighbouring semitones at once would clash, so one coin rings and the streak still counts
            _lastKill = now;
            _killTop = _killStep == KillSteps ? _killTop + 1 : 0;
            if (together) return;
            Play("kill" + _killStep, _killTop <= 3 ? 0.35f : 0.2f);   // a streak that never ends should not ring its top note at full for hours
        }

        /// <summary>Roster sounds by name: "join" (a rat joins the burrow), "slot" (line-up changed).</summary>
        public static void PlayRoster(string kind)
        {
            switch (kind)
            {
                case "join": Play("join", 0.6f); break;
                case "slot": PlayQuiet("slot", 0.4f); break;
            }
        }

        /// <summary>Per frame (from MusicDriver): a quiet step every 0.3 s while the party walks to the next stage.</summary>
        internal static void Tick(float dt, Game g)
        {
            if (g == null || !g.Marching) { _stepTimer = 0.05f; return; }
            _stepTimer -= dt;
            if (_stepTimer > 0f) return;
            _stepTimer += StepEvery;
            _stepAlt = !_stepAlt;
            if (PlayQuiet(_stepAlt ? "step" : "step2", StepVolume)) StepsPlayed++;
        }

        /// <summary>Lowest priority: skipped when anything else is busy, and does not count toward "busy" itself.</summary>
        private static bool PlayQuiet(string key, float vol)
        {
            if (_src == null || Volume <= 0f || Yielding) return false;
            AudioClip c;
            if (!Clips.TryGetValue(key, out c)) return false;
            float now = Time.unscaledTime;
            for (int i = 0; i < Recent.Length; i++) if (now - Recent[i] < BusyWindow) return false;
            float bg = Focused ? 1f : BackgroundMode == 2 ? 0f : BackgroundFactor(BackgroundMode);
            if (bg <= 0f) return false;
            _src.PlayOneShot(c, vol * Volume * bg);
            if (Started != null) Started(key, vol * Volume * bg);
            return true;
        }

        private static readonly Dictionary<string, float> LastPlayed = new Dictionary<string, float>();
        private const float BusyWindow = 0.12f;
        private const int MaxBusyForHits = 2, MaxBusy = 4;
        private static readonly float[] Recent = { -9f, -9f, -9f, -9f, -9f, -9f };
        private static int _recentIdx;
        /// <summary>Sounds skipped because too many were already playing (for checks).</summary>
        public static int Dropped;

        /// <summary>Start a sound unless a rule holds it back; true when it really started.</summary>
        public static bool Play(string key, float vol = 1f)
        {
            AudioClip c;
            if (_src == null || Volume <= 0 || !Clips.TryGetValue(key, out c)) return false;
            // never stack the same sound: auto-training can buy dozens of levels per second
            float last;
            if (LastPlayed.TryGetValue(key, out last) && Time.unscaledTime - last < 0.25f) return false;
            // and never more than a few sounds at once: a busy moment drops hits first, events still come through
            float now = Time.unscaledTime;
            int recent = 0;
            for (int i = 0; i < Recent.Length; i++) if (now - Recent[i] < BusyWindow) recent++;
            bool isHit = key.StartsWith("hit", StringComparison.Ordinal);
            if (recent >= (isHit ? MaxBusyForHits : MaxBusy)) { Dropped++; return false; }
            Recent[_recentIdx] = now;
            _recentIdx = (_recentIdx + 1) % Recent.Length;
            if (Yielding) return false;
            float bg = 1f;
            if (!Focused)
            {
                int mode = BackgroundMode;
                if (mode == 2) return false;   // off means off, glance sounds too
                if (mode == 1 && !IsGlance(key)) bg = BackgroundFactor(1) * (IsCombat(key) ? 0.5f : 1f);
            }
            LastPlayed[key] = now;
            LastVolume = vol * Volume * bg;
            _src.PlayOneShot(c, LastVolume);
            if (Started != null) Started(key, LastVolume);
            return true;
        }

        public static void OnGameEvent(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.HeroAttack:
                    PlayHit();
                    break;
                case GameEventType.LevelUp: case GameEventType.HeroHired: Play("level", 0.6f); break;
                case GameEventType.HeroMilestone: case GameEventType.SkillUnlocked: Play("milestone"); break;
                case GameEventType.NewZone: if (e.V >= 1) Play("milestone"); break;
                case GameEventType.BossKilled: Play("boss"); break;
                case GameEventType.Prestige: Play("migrate"); break;
                case GameEventType.Ending: Play("fanfare"); Music.Duck(5.5f); break;   // the ending scene: a 5 s fanfare over a dipped tune
                case GameEventType.BossFailed: case GameEventType.PartyWiped: Play("fail", 0.7f); break;
                case GameEventType.BossSlam: Play("slam", 1f); break;
                case GameEventType.SkillUsed: Play("milestone", 0.8f); break;
                case GameEventType.CartAppeared: case GameEventType.CartClicked: Play("cart"); break;
                case GameEventType.PrestigeAvailable: Play("chime", 0.8f); break;
                case GameEventType.PupAppeared: Play("pup", 0.8f); break;
                case GameEventType.RareAppeared: Play("chime", 0.7f); break;      // a golden runaway: look!
                case GameEventType.RareCaught: Play("cart"); break;               // ...caught: coins (RareEscaped stays silent)
                case GameEventType.EnemyKilled: PlayKill(); break;
                case GameEventType.FrenzyStarted: Play("frenzy", 0.8f); break;
                // burrow family (A's events): a pup growing up also sends MemberJoined, so its own event stays quiet and the join plays once
                case GameEventType.MemberJoined: case GameEventType.SlotUnlocked: PlayRoster("join"); break;
                case GameEventType.MemberAssigned: case GameEventType.RowChanged: PlayRoster("slot"); break;
                case GameEventType.MembersMerged: Play("merge", 0.6f); break;
                // loot bundle (A's events, L1)
                case GameEventType.ChestOpened: Play("chest_open", 0.8f); break;               // lid creaks: the chest opened and its item went on (no picking since 12-18)
                case GameEventType.SynergyTierUp: Play("synergy", 0.5f + 0.1f * Math.Min(3, Math.Max(1, (int)e.V))); break;   // tier 1..3: a little louder each step
                case GameEventType.PupRescued: Play("rescue", 0.8f); break;   // PupMissed stays silent: no point nagging
                case GameEventType.NewSpecies: case GameEventType.RelicFound: Play("discover", 0.7f); break;
                case GameEventType.TrophyGained: Play("discover"); break;
                case GameEventType.OrderDone: Play("coin", 0.5f); break;                   // an order slip comes off the board
                case GameEventType.RegularTierUp: Play("coin"); break;                    // a full stamp card, like an achievement
                case GameEventType.ItemDropped:
                    if (e.V >= 2) Play("legend"); // fanfare only for upgrades
                    break;
                case GameEventType.BuildingUp: case GameEventType.TalentUp: if (e.S != "auto") Play("coin"); break; // the teahouse shops quietly (AutoSpent)
                case GameEventType.Achievement: Play("coin"); break;
            }
        }

        private const float HitPeak = 0.35f, HitRms = 0.085f;
        private const float JinglePeak = 0.35f, JingleRms = 0.12f;
        private const float BellPeak = 0.32f, BellRms = 0.07f;
        private const float SqueakPeak = 0.26f, SqueakRms = 0.06f;

        /// <summary>One squeak at <paramref name="at"/>: sine gliding up ~35% with a little vibrato, quick attack.</summary>
        private static float Squeak(float t, float at, float hz, float len)
        {
            if (t < at || t > at + len) return 0f;
            float u = t - at, k = u / len;
            // integrate the glide so the phase stays continuous
            float phase = hz * (u + 0.35f * u * k * 0.5f) + 0.004f * (float)Math.Sin(u * 2 * Math.PI * 30) * hz / 30f;
            float env = Math.Min(1f, u * 300f) * (float)Math.Sin(Math.PI * k);
            return (float)Math.Sin(2 * Math.PI * phase) * env * 0.7f;
        }

        /// <summary>Bell strike at <paramref name="at"/>: fundamental + inharmonic partials (2.76x, 5.4x) that die faster.</summary>
        private static float Bell(float t, float at, float hz, float len)
        {
            if (t < at) return 0f;
            float u = t - at, a = Math.Min(1f, u * 600f);
            return a * (Sine(u, hz) * Env(u, len) * 0.6f + Sine(u, hz * 2.76f) * Env(u, len * 0.45f) * 0.25f + Sine(u, hz * 5.4f) * Env(u, len * 0.2f) * 0.12f);
        }

        /// <summary>Sounds that are a reason to look at the window: kept at full volume while it is in the background ("quieter" mode).</summary>
        public static bool IsGlance(string key) { return key == "cart" || key == "pup" || key == "chime" || key == "discover" || key == "fanfare" || key == "migrate"; }

        /// <summary>Repetitive fight noise: extra quiet while the window is in the background ("quieter" mode).</summary>
        public static bool IsCombat(string key) { return key.StartsWith("hit", StringComparison.Ordinal) || key.StartsWith("kill", StringComparison.Ordinal) || key == "slam"; }

        private static float Midi(float m) { return 440f * (float)Math.Pow(2, (m - 69f) / 12.0); }

        /// <summary>Lead line: notes (midi) with lengths in seconds; square lead + an octave-down triangle, plucked envelope each note.</summary>
        private static float Jingle(float t, float[] notes, float[] lens, float bassAmt)
        {
            float start = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                if (t < start + lens[k] || k == notes.Length - 1)
                {
                    float u = t - start, len = lens[k];
                    float hz = Midi(notes[k]);
                    float env = Math.Min(1f, u * 400f) * Env(u, len * 1.05f);
                    return (Square(t, hz) * 0.22f + Tri(t, hz / 2) * 0.3f * bassAmt) * env;
                }
                start += lens[k];
            }
            return 0f;
        }

        /// <summary>Soft sustained chord entering at <paramref name="at"/> seconds and fading over <paramref name="len"/>.</summary>
        private static float Chord(float t, float at, float[] notes, float len)
        {
            if (t < at) return 0f;
            float u = t - at, v = 0f;
            foreach (var n in notes) v += Tri(t, Midi(n));
            return v / notes.Length * 0.35f * Math.Min(1f, u * 200f) * Env(u, len);
        }

        /// <summary>The hit sound for the biome whose music is playing (meadow's for unknown biomes).</summary>
        public static string HitKey()
        {
            string k = "hit:" + Music.CurrentBiome;
            return Clips.ContainsKey(k) ? k : "hit";
        }

        // ------------------------------------------------------------ synth helpers
        private static AudioClip Make(string name, float seconds, Func<float, float> f)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            for (int i = 0; i < 16 && i < n; i++) data[i] *= i / 16f;   // 0.7 ms: a wave that starts at full height clicks
            var clip = AudioClip.Create("sfx_" + name, n, 1, Rate, false);
            clip.SetData(data, 0);
            Raw[clip] = data;
            return clip;
        }

        // samples kept so a clip can be rescaled after synthesis (AudioClip.GetData is not needed)
        private static readonly Dictionary<AudioClip, float[]> Raw = new Dictionary<AudioClip, float[]>();

        /// <summary>Scale a clip to the target loudness (rms), never letting its loudest sample pass <paramref name="peak"/>.</summary>
        private static AudioClip Norm(AudioClip clip, float peak, float rms)
        {
            float[] d = Raw[clip];
            float m = 0f;
            double sq = 0;
            for (int i = 0; i < d.Length; i++) { m = Math.Max(m, Math.Abs(d[i])); sq += d[i] * d[i]; }
            if (m <= 0f) return clip;
            float r = (float)Math.Sqrt(sq / d.Length);
            float k = Math.Min(rms / r, peak / m);
            for (int i = 0; i < d.Length; i++) d[i] *= k;
            clip.SetData(d, 0);
            return clip;
        }

        /// <summary>One-pole low-pass, stateful: feed samples in order.</summary>
        private sealed class OnePole
        {
            private float _y;
            public float Run(float x, float a) { _y += a * (x - _y); return _y; }
        }

        private static float Square(float t, float hz) { return Mathf.Sin(2 * Mathf.PI * hz * t) >= 0 ? 1f : -1f; }
        private static float Tri(float t, float hz) { float p = hz * t; p -= (float)Math.Floor(p); return 4 * Math.Abs(p - 0.5f) - 1; }
        private static float Sine(float t, float hz) { return Mathf.Sin(2 * Mathf.PI * hz * t); }
        private static float Env(float t, float len) { float x = Math.Max(0f, 1 - t / len); return x * x; }
        private static float Arp(float t, float[] notes, float step) { int i = Mathf.Min(notes.Length - 1, (int)(t / step)); return notes[i]; }
        private static readonly System.Random Rnd = new System.Random(1);
        private static float Noise(float t) { return (float)(Rnd.NextDouble() * 2 - 1); }
    }
}
