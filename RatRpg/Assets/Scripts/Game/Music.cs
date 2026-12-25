using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RatRpg.Core;
using UnityEngine;

namespace RatRpg.Unity
{
    /// <summary>
    /// Procedural chiptune background music: one calm loop per biome (bass + arpeggio + soft lead),
    /// generated at startup. Quiet by default; desktop idle games are listened to for hours.
    /// </summary>
    public static class Music
    {
        private const int Rate = 22050;
        private static AudioSource _src;
        private static AudioSource _boss;   // drums + driving bass, same length as the loop, faded in on boss stages
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private static string _current;
        private static Game _game;
        /// <summary>The game as last seen through an event (footsteps read its march state).</summary>
        internal static Game CurrentGame { get { return _game; } }
        private static float _bossMix;      // 0..1 current boss layer level
        private const float BossFadeIn = 1.2f, BossFadeOut = 2.5f;
        private static float _switchMix = 1f;      // 0..1: dips to 0 while one biome's loop hands over to the next
        private static AudioClip _nextClip, _nextLayer;
        private static string _playingKey, _nextKey;
        // loops being computed on a worker thread (samples only; AudioClip.Create must stay on the main thread)
        private static readonly Dictionary<string, Task<Samples>> Jobs = new Dictionary<string, Task<Samples>>();

        private sealed class Samples
        {
            public string Name; public float[] Loop, Layer;
        }
        private const float SwitchOut = 0.7f, SwitchIn = 1.0f;
        private static float _focusMix = 1f;       // 1 focused, toward the background factor when the window loses focus
        private const float FocusFade = 0.6f;

        /// <summary>While the window is not focused: 0 = same, 1 = quieter (default), 2 = off. Separate from sound effects.</summary>
        public static int BackgroundMode
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt("music_bg", 1), 0, 2); }
            set { PlayerPrefs.SetInt("music_bg", ((value % 3) + 3) % 3); PlayerPrefs.Save(); }
        }

        /// <summary>Checks only: force "another app is fullscreen" on/off (null = ask GameRunner).</summary>
        public static bool? YieldOverride;

        private static bool ReadYielding()
        {
            if (YieldOverride.HasValue) return YieldOverride.Value;
            var ui = UiRoot.Current;
            return ui != null && ui.Runner != null && ui.Runner.Yielding;
        }

        /// <summary>Boss fights add drums and bass on top of the tune. Kept per player; on by default.</summary>
        public static bool BossLayerOn
        {
            get { return PlayerPrefs.GetInt("music_boss_layer", 1) != 0; }
            set { PlayerPrefs.SetInt("music_boss_layer", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // rests: a loop heard for hours wears on you, so the tune steps aside now and then and lets the ambience carry on
        private static float _playSpan = 180f, _restSpan = 120f;
        private const float RestFadeOut = 4f, RestFadeIn = 3f;
        private static float _restClock, _restMix = 1f;
        private static bool _resting;

        /// <summary>Let the music rest now and then (on by default). Kept per player.</summary>
        public static bool Rests
        {
            get { return PlayerPrefs.GetInt("music_rests", 1) != 0; }
            set { PlayerPrefs.SetInt("music_rests", value ? 1 : 0); PlayerPrefs.Save(); if (!value) EndRest(); }
        }

        /// <summary>True while the tune is resting (ambience only). For checks.</summary>
        public static bool Resting { get { return _resting; } }
        /// <summary>Current rest factor (1 = playing). For checks.</summary>
        public static float RestLevel { get { return _restMix; } }

        /// <summary>Checks only: shorten the play/rest spans (seconds).</summary>
        public static void SetRestSpans(float play, float rest) { _playSpan = play; _restSpan = rest; _restClock = 0f; }

        private static void EndRest()
        {
            if (!_resting) { _restClock = 0f; return; }
            _resting = false;
            _restClock = 0f;
            if (_src != null && _src.clip != null) { _src.Play(); _boss.Play(); }   // back from the top of the loop, layer still locked
        }

        private static float _duckTimer, _duckMix = 1f;
        private const float DuckLevel = 0.25f;

        /// <summary>Dip the tune (and ambience) for a while so a long sound such as the ending fanfare sits on top.</summary>
        public static void Duck(float seconds) { _duckTimer = Math.Max(_duckTimer, seconds); }

        /// <summary>Current duck factor (1 = none). For checks.</summary>
        public static float DuckLevelNow { get { return _duckMix; } }

        /// <summary>Report window focus (Unity's OnApplicationFocus reaches <see cref="MusicDriver"/>; the preview calls this directly).</summary>
        public static void SetFocused(bool focused) { Sfx.Focused = focused; }

        /// <summary>Current music level from the focus policy (1 = focused). For checks.</summary>
        public static float FocusLevel { get { return _focusMix; } }

        public static float Volume
        {
            get { return PlayerPrefs.GetInt("music_volume", 6) / 10f; }
            set
            {
                PlayerPrefs.SetInt("music_volume", Mathf.Clamp((int)Math.Round(value * 10), 0, 10));
                PlayerPrefs.Save();
                ApplyVolume();
            }
        }

        private static void ApplyVolume()
        {
            float v = Volume * _switchMix * _focusMix * _duckMix * _restMix;
            if (_src != null) _src.volume = v;
            if (_boss != null) _boss.volume = v * _bossMix;
        }

        /// <summary>Biome of the loop that is playing ("meadow" before any). Sound effects follow it.</summary>
        public static string CurrentBiome
        {
            get
            {
                if (string.IsNullOrEmpty(_current)) return "meadow";
                int at = _current.IndexOf('@');
                return at > 0 ? _current.Substring(0, at) : _current;
            }
        }

        /// <summary>Level of the loop during a biome change (1 = settled). For checks.</summary>
        public static float SwitchLevel { get { return _switchMix; } }

        /// <summary>True while the boss layer is (at least partly) audible. For checks.</summary>
        public static float BossLayerLevel { get { return _bossMix; } }

        public static void Init(GameObject host)
        {
            _src = host.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.loop = true;
            _boss = host.AddComponent<AudioSource>();
            _boss.playOnAwake = false;
            _boss.loop = true;
            host.AddComponent<MusicDriver>();
            // The scene's camera has no AudioListener (it only draws UI). Without a listener Unity plays nothing at all,
            // so make sure there is exactly one.
            var cam = Camera.main;
            if ((cam == null || cam.GetComponent<AudioListener>() == null) && host.GetComponent<AudioListener>() == null)
                host.AddComponent<AudioListener>();
            Ambience.Init(host);
            ApplyVolume();
        }

        /// <summary>Per-frame: fade the boss layer toward "is a boss on the field".</summary>
        internal static void Tick(float dt)
        {
            if (_boss == null) return;
            if (Jobs.Count > 0) Advance();
            if (_game != null)
            {
                int zone = _game.S.Zone, zpb = BiomeDef.ZonesPerBiome;
                Ambience.SetPhase(DayNight.PhaseOf(BiomeDef.ForZone(zone).Key, (zone - 1) % zpb, zpb));
            }
            // rests: count only time the tune is actually heard, and never start one in the middle of a boss fight.
            // (A boss does not end a rest: a strong party meets one every half minute late on, which would leave no rest at all.)
            if (Rests && _src.clip != null)
            {
                bool boss = _game != null && Game.IsBossStage(_game.S.Stage) && _game.Enemies.Exists(u => u.IsBoss);
                if (!_resting && !boss && _focusMix > 0.01f && _nextClip == null) { _restClock += dt; if (_restClock >= _playSpan) { _resting = true; _restClock = 0f; } }
                else if (_resting) { _restClock += dt; if (_restClock >= _restSpan) EndRest(); }
            }
            float restTarget = _resting ? 0f : 1f;
            if (_restMix != restTarget)
            {
                _restMix = _resting ? Math.Max(0f, _restMix - dt / RestFadeOut) : Math.Min(1f, _restMix + dt / RestFadeIn);
                ApplyVolume();
            }
            // ducking under a long sound: quick dip, gentle return
            _duckTimer = Math.Max(0f, _duckTimer - dt);
            float duckTarget = _duckTimer > 0f ? DuckLevel : 1f;
            if (_duckMix != duckTarget)
            {
                _duckMix = duckTarget < _duckMix ? Math.Max(duckTarget, _duckMix - dt / 0.3f) : Math.Min(duckTarget, _duckMix + dt / 1.5f);
                ApplyVolume();
            }
            Ambience.Tick(dt, _focusMix * _duckMix, _bossMix);
            // another app fullscreen on our monitor (game, video, slides): stay out of its way entirely
            Sfx.Yielding = ReadYielding();
            // window focus: glide toward the background level (or back to full)
            float focusTarget = Sfx.Yielding ? 0f : Sfx.Focused ? 1f : Sfx.BackgroundFactor(BackgroundMode);
            if (_focusMix != focusTarget)
            {
                float fs = dt / FocusFade;
                _focusMix = _focusMix < focusTarget ? Math.Min(focusTarget, _focusMix + fs) : Math.Max(focusTarget, _focusMix - fs);
                ApplyVolume();
            }
            // biome change: fade the old loop out, swap, fade the new one in
            if (_nextClip != null)
            {
                _switchMix = Math.Max(0f, _switchMix - dt / SwitchOut);
                if (_switchMix <= 0f) StartClips(_nextKey);
                ApplyVolume();
            }
            else if (_switchMix < 1f)
            {
                _switchMix = Math.Min(1f, _switchMix + dt / SwitchIn);
                ApplyVolume();
            }
            bool want = BossLayerOn && _game != null && Game.IsBossStage(_game.S.Stage) && _game.Enemies.Exists(u => u.IsBoss);
            float target = want ? 1f : 0f;
            if (_bossMix == target) return;
            float step = dt / (want ? BossFadeIn : BossFadeOut);
            _bossMix = want ? Math.Min(1f, _bossMix + step) : Math.Max(0f, _bossMix - step);
            ApplyVolume();
        }

        /// <summary>Switch to the biome's loop. A loop not heard yet is computed on a worker thread; the old one keeps playing until it is ready.</summary>
        /// <param name="lap">after the ending, each lap plays the biome's tune in a new key and a little faster</param>
        public static void PlayBiome(string biome, int lap = 0)
        {
            Ambience.Play(biome);
            string key = lap > 0 ? biome + "@" + System.Math.Min(lap, 4) : biome;
            if (_src == null || key == _current) return;
            _current = key;
            if (!Clips.ContainsKey(key) && !Jobs.ContainsKey(key))
                Jobs[key] = Task.Run(() => Compute(key));
            Advance();
        }

        /// <summary>Block until every pending loop is computed and handed over (previews and checks; the game never waits).</summary>
        public static void FinishPending()
        {
            foreach (var j in Jobs.Values) j.Wait();
            Advance();
            Ambience.FinishPending();
        }

        /// <summary>Clips held right now (loop + boss layer per tune). For checks: stays at 2..4.</summary>
        public static int CachedClipCount { get { return Clips.Count; } }

        /// <summary>Main thread: turn finished jobs into clips, queue the wanted tune, drop tunes nobody needs.</summary>
        private static void Advance()
        {
            if (Jobs.Count > 0)
            {
                var done = new List<string>();
                foreach (var kv in Jobs) if (kv.Value.IsCompleted) done.Add(kv.Key);
                foreach (var k in done)
                {
                    var job = Jobs[k];
                    Jobs.Remove(k);
                    if (k != _current) continue;   // superseded while it was being computed
                    var smp = job.Status == TaskStatus.RanToCompletion ? job.Result : Compute(k);   // a failed worker: do it here
                    Clips[k] = MakeClip(smp.Name, smp.Loop);
                    Clips[k + "#boss"] = MakeClip(smp.Name + "_boss", smp.Layer);
                }
            }
            if (_current == _playingKey && _nextKey != null) { _nextKey = null; _nextClip = _nextLayer = null; }   // changed our mind: fade back up
            if (_current != null && _current != _playingKey && _current != _nextKey && Clips.ContainsKey(_current))
            {
                if (_src.clip == null) StartClips(_current);   // first tune: no fade
                else { _nextKey = _current; _nextClip = Clips[_current]; _nextLayer = Clips[_current + "#boss"]; }
            }
            Trim();
        }

        private static void Trim()
        {
            if (Clips.Count <= 4) return;
            var drop = new List<string>();
            foreach (var k in Clips.Keys)
            {
                string tune = k.EndsWith("#boss", StringComparison.Ordinal) ? k.Substring(0, k.Length - 5) : k;
                if (tune != _playingKey && tune != _nextKey && tune != _current) drop.Add(k);
            }
            foreach (var k in drop) { UnityEngine.Object.Destroy(Clips[k]); Clips.Remove(k); }
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void StartClips(string key)
        {
            _resting = false;   // a new place deserves its tune: any rest ends, and the play clock starts over
            _restClock = 0f;
            _playingKey = key;
            _nextKey = null;
            _nextClip = _nextLayer = null;
            _src.clip = Clips[key];
            _boss.clip = Clips[key + "#boss"];
            ApplyVolume();
            // started in the same frame from sample 0 and equally long, so the two loops stay locked
            _src.Play();
            _boss.Play();
            Trim();
        }

        public static void OnGameEvent(GameEvent e, Game g)
        {
            _game = g;
            if (e.Type == GameEventType.NewZone || e.Type == GameEventType.Prestige || e.Type == GameEventType.BiomeEntered)
                PlayBiome(BiomeDef.ForZone(g.S.Zone).Key, BiomeDef.Lap(g.S.Zone));
        }

        // ------------------------------------------------------------ composition

        private sealed class Style
        {
            public int Root;          // midi note of the key
            public int[][] Chords;    // scale-degree triads as semitone offsets from root
            public float Bpm;
            public float Swing;
        }

        private static Style StyleFor(string biome)
        {
            // I-vi-IV-V style progressions, shifted per biome for a different mood
            switch (biome)
            {
                case "mushroom": return new Style { Root = 57, Bpm = 84, Chords = new[] { new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { -2, 2, 5 }, new[] { -5, -1, 2 } } }; // A minor, dreamy
                case "sewer": return new Style { Root = 55, Bpm = 92, Chords = new[] { new[] { 0, 3, 7 }, new[] { 1, 5, 8 }, new[] { 0, 3, 7 }, new[] { -2, 2, 5 } } };   // G phrygian-ish, drippy
                case "catcastle": return new Style { Root = 62, Bpm = 100, Chords = new[] { new[] { 0, 4, 7 }, new[] { 5, 9, 12 }, new[] { 7, 11, 14 }, new[] { 0, 4, 7 } } }; // D major, march
                case "owltower": return new Style { Root = 59, Bpm = 76, Chords = new[] { new[] { 0, 3, 7 }, new[] { 5, 8, 12 }, new[] { 3, 7, 10 }, new[] { 7, 10, 14 } } }; // B minor, night
                default: return new Style { Root = 60, Bpm = 90, Chords = new[] { new[] { 0, 4, 7 }, new[] { 9, 12, 16 }, new[] { 5, 9, 12 }, new[] { 7, 11, 14 } } }; // C major, sunny
            }
        }

        private static float Hz(float midi) { return 440f * (float)Math.Pow(2, (midi - 69) / 12.0); }

        private static readonly int[] LapShift = { 0, -2, 3, -3, -5 }; // semitones per lap: same tune, different colour

        /// <summary>Stable seed from a name (string.GetHashCode differs between runs on .NET, so previews would not repeat).</summary>
        private static int Fnv(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in s) { h ^= c; h *= 16777619; }
                return (int)h;
            }
        }

        /// <summary>Samples of the calm loop and its boss overlay (kick, snare, hats, eighth-note bass). Pure: safe on a worker thread.</summary>
        private static Samples Compute(string key)
        {
            string biome = key;
            int lap = 0;
            int at = key.IndexOf('@');
            if (at > 0) { biome = key.Substring(0, at); int.TryParse(key.Substring(at + 1), out lap); }
            var st = StyleFor(biome);
            st.Root += LapShift[System.Math.Max(0, System.Math.Min(lap, LapShift.Length - 1))];
            st.Bpm *= 1f + 0.06f * lap;
            float beat = 60f / st.Bpm;
            int beatsPerChord = 8, chords = st.Chords.Length;
            float seconds = beat * beatsPerChord * chords;
            int n = (int)(seconds * Rate);
            var data = new float[n];
            var rnd = new System.Random(Fnv(biome));
            // a simple melody: one note per 2 beats drawn from the current chord, an octave up
            var melody = new int[chords * beatsPerChord / 2];
            for (int i = 0; i < melody.Length; i++) melody[i] = rnd.Next(0, 3);

            string clipName = "music_" + biome + (lap > 0 ? "_lap" + lap : "");
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float b = t / beat;
                int chordIdx = Math.Min(chords - 1, (int)(b / beatsPerChord));
                var chord = st.Chords[chordIdx];
                float inBeat = b - (float)Math.Floor(b);

                // bass: root on every beat, triangle wave, plucky envelope
                float bassHz = Hz(st.Root - 24 + chord[0]);
                float bass = Triangle(t * bassHz) * Env(inBeat, 0.9f) * 0.22f;

                // arpeggio: chord tones in eighth notes, soft pulse
                float eighth = b * 2;
                int step = (int)eighth;
                float inEighth = eighth - step;
                float arpHz = Hz(st.Root + chord[step % 3] + (step % 6 >= 3 ? 12 : 0));
                float arp = (Pulse(t * arpHz, 0.25f) + 0.5f) * Env(inEighth, 0.7f) * 0.07f;

                // lead: long gentle notes
                int mIdx = Math.Min(melody.Length - 1, (int)(b / 2));
                float leadHz = Hz(st.Root + 12 + chord[melody[mIdx]]);
                float inTwo = (b / 2) - (float)Math.Floor(b / 2);
                float lead = Triangle(t * leadHz) * Env(inTwo, 1.6f) * 0.09f * (1 + 0.15f * (float)Math.Sin(t * 6f));

                data[i] = (bass + arp + lead) * FadeLoop(t, seconds);
            }
            return new Samples { Name = clipName, Loop = data, Layer = BossLayer(st, beat, beatsPerChord, n, seconds, lap) };
        }

        /// <param name="lap">post-ending laps push harder: 16th-note hats from lap 1, a crash on each chord change from lap 2, ghost kicks from lap 3</param>
        private static float[] BossLayer(Style st, float beat, int beatsPerChord, int n, float seconds, int lap)
        {
            var data = new float[n];
            var rnd = new System.Random(7);
            int chords = st.Chords.Length;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float b = t / beat;
                int beatIdx = (int)b;
                float inBeat = b - beatIdx;
                float tb = inBeat * beat;                       // seconds since this beat
                var chord = st.Chords[Math.Min(chords - 1, (int)(b / beatsPerChord))];

                // kick on every beat: fast pitch drop 140 -> 45 Hz
                float kHz = 45f + 95f * (float)Math.Exp(-tb * 30);
                float kick = (float)Math.Sin(2 * Math.PI * kHz * tb) * (float)Math.Exp(-tb * 12) * 0.20f;

                // snare on beats 2 and 4: noise burst + a little body
                float snare = 0f;
                if (beatIdx % 2 == 1)
                    snare = ((float)(rnd.NextDouble() * 2 - 1) * 0.7f + (float)Math.Sin(2 * Math.PI * 190 * tb) * 0.3f) * (float)Math.Exp(-tb * 22) * 0.11f;

                // closed hats on eighths, very soft
                float eighth = b * 2;
                float te = (eighth - (float)Math.Floor(eighth)) * beat / 2;
                float hat = (float)(rnd.NextDouble() * 2 - 1) * (float)Math.Exp(-te * 90) * 0.035f;

                // driving bass: root in eighths, octave jump on the off-beat, pulse wave
                int step = (int)eighth;
                float bassHz = Hz(st.Root - 24 + chord[0] + (step % 2 == 1 ? 12 : 0));
                float bass = Pulse(t * bassHz, 0.5f) * Env(eighth - step, 0.8f) * 0.07f;

                if (lap >= 1)
                {
                    // 16th hats: the off-16ths quieter
                    float six = b * 4;
                    int sIdx = (int)six;
                    float ts = (six - sIdx) * beat / 4;
                    if (sIdx % 2 == 1) hat += (float)(rnd.NextDouble() * 2 - 1) * (float)Math.Exp(-ts * 110) * 0.022f;
                }
                float crash = 0f;
                if (lap >= 2)
                {
                    float tc = (b % beatsPerChord) * beat;   // seconds since the chord changed
                    crash = (float)(rnd.NextDouble() * 2 - 1) * (float)Math.Exp(-tc * 3.5f) * 0.06f;
                }
                if (lap >= 3 && inBeat >= 0.75f)
                {
                    // ghost kick on the last 16th of each beat
                    float tg = (inBeat - 0.75f) * beat;
                    float gHz = 45f + 70f * (float)Math.Exp(-tg * 30);
                    kick += (float)Math.Sin(2 * Math.PI * gHz * tg) * (float)Math.Exp(-tg * 16) * 0.09f;
                }
                float layerGain = 1f / (1f + 0.08f * Math.Min(lap, 4));   // busier, not louder
                data[i] = (kick + snare + hat + crash + bass) * layerGain * FadeLoop(t, seconds);
            }
            return data;
        }

        private static float Triangle(float phase) { float p = phase - (float)Math.Floor(phase); return 4 * Math.Abs(p - 0.5f) - 1; }
        private static float Pulse(float phase, float duty) { float p = phase - (float)Math.Floor(phase); return p < duty ? 1 : -1; }
        private static float Env(float x, float decay) { return (float)Math.Exp(-x * 4 / decay) * Math.Min(1, x * 60); }
        // tiny fades at the loop seam to avoid clicks
        private static float FadeLoop(float t, float len) { return Math.Min(1, Math.Min(t, len - t) * 50); }
    }

    /// <summary>
    /// Ambience bed under the music: a seamless loop per biome (meadow breeze and birds, mushroom crickets and toads,
    /// a sewer pipe dripping into a hollow tunnel, cat-castle wind, owl-tower night insects and owls). Own volume, so "music off, ambience on" works.
    /// Rule (playtest 12-23, "it sounds like rain"): no steady noise above 1 kHz and no scattered drips — both read as rain.
    /// Noise may only be a low, slowly swelling wind; everything above it must be a tone (bird, cricket, owl, toad).
    /// Follows the music's focus/fullscreen level and ducks under the boss layer.
    /// </summary>
    public static class Ambience
    {
        private const int Rate = 22050;
        private const float LoopSeconds = 24f, Seam = 1.5f;
        private const float SwitchOut = 0.8f, SwitchIn = 1.5f;
        private static AudioSource _src;
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, Task<float[]>> Jobs = new Dictionary<string, Task<float[]>>();
        private static string _want, _playing;
        private static float _mix = 1f, _level;

        /// <summary>0..1 in tenths, kept per player. Default low: it should be felt more than heard.</summary>
        public static float Volume
        {
            get { return PlayerPrefs.GetInt("ambience_volume", 5) / 10f; }
            set { PlayerPrefs.SetInt("ambience_volume", Mathf.Clamp((int)Math.Round(value * 10), 0, 10)); PlayerPrefs.Save(); }
        }

        /// <summary>Biome whose bed is playing (null before the first). For checks.</summary>
        public static string Playing { get { return _playing; } }
        /// <summary>Effective source volume last frame. For checks.</summary>
        public static float Level { get { return _level; } }
        /// <summary>Beds held right now. For checks.</summary>
        public static int CachedClipCount { get { return Clips.Count; } }

        internal static void Init(GameObject host)
        {
            _src = host.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.loop = true;
            _src.volume = 0f;
        }

        private static string _biome;
        private static DayPhase _phase = DayPhase.Day;

        /// <summary>Bed name: the biome for daytime (and for sewer/owl tower, which never change), "biome_phase" otherwise.</summary>
        public static string KeyOf(string biome, DayPhase phase)
        {
            if (phase == DayPhase.Day || biome == "sewer" || biome == "owltower") return biome;
            return biome + "_" + phase.ToString().ToLowerInvariant();
        }

        internal static void Play(string biome) { _biome = biome; Want(); }

        /// <summary>Time of day from C's table (Core.DayNight), same as the picture: birds at dawn, crickets and owls at night.</summary>
        internal static void SetPhase(DayPhase phase) { if (phase != _phase) { _phase = phase; Want(); } }

        private static void Want()
        {
            if (_src == null || _biome == null) return;
            string key = KeyOf(_biome, _phase);
            if (key == _want) return;
            _want = key;
            if (!Clips.ContainsKey(key) && !Jobs.ContainsKey(key))
            {
                string b = _biome; var ph = _phase;
                Jobs[key] = Task.Run(() => Compute(b, ph));
            }
        }

        internal static void FinishPending()
        {
            foreach (var j in Jobs.Values) j.Wait();
            Collect();
            if (_playing == null && _want != null && Clips.ContainsKey(_want)) Start(_want);
        }

        private static void Collect()
        {
            if (Jobs.Count == 0) return;
            var done = new List<string>();
            foreach (var kv in Jobs) if (kv.Value.IsCompleted) done.Add(kv.Key);
            foreach (var k in done)
            {
                var job = Jobs[k];
                Jobs.Remove(k);
                if (k != _want) continue;
                float[] d = job.Status == TaskStatus.RanToCompletion ? job.Result : Compute(_biome, _phase);
                var clip = AudioClip.Create("amb_" + k, d.Length, 1, Rate, false);
                clip.SetData(d, 0);
                Clips[k] = clip;
            }
            Trim();
        }

        private static void Trim()
        {
            if (Clips.Count <= 1) return;
            var drop = new List<string>();
            foreach (var k in Clips.Keys) if (k != _playing && k != _want) drop.Add(k);
            foreach (var k in drop) { UnityEngine.Object.Destroy(Clips[k]); Clips.Remove(k); }
        }

        private static void Start(string biome)
        {
            _playing = biome;
            _src.clip = Clips[biome];
            _src.Play();
            Trim();
        }

        /// <param name="policy">music's focus/fullscreen level (1 focused, 0 off)</param>
        /// <param name="boss">music's boss layer level: the bed ducks to half under it</param>
        internal static void Tick(float dt, float policy, float boss)
        {
            if (_src == null) return;
            Collect();
            bool ready = _want != null && Clips.ContainsKey(_want);
            if (_playing == null) { if (ready) { Start(_want); _mix = 0f; } }
            else if (_want != _playing && ready)
            {
                _mix = Math.Max(0f, _mix - dt / SwitchOut);
                if (_mix <= 0f) Start(_want);
            }
            else if (_mix < 1f) _mix = Math.Min(1f, _mix + dt / SwitchIn);
            _level = Volume * _mix * policy * (1f - 0.5f * boss);
            _src.volume = _level;
        }

        // ------------------------------------------------------------ synthesis (pure: runs on a worker thread)

        private sealed class Rng
        {
            private readonly System.Random _r;
            public Rng(string seed)
            {
                unchecked { uint h = 2166136261; foreach (char c in seed) { h ^= c; h *= 16777619; } _r = new System.Random((int)h); }
            }
            public float N() { return (float)(_r.NextDouble() * 2 - 1); }
            public float U(float a, float b) { return a + (float)_r.NextDouble() * (b - a); }
        }

        /// <summary>Chamberlin state-variable band-pass (stateful; feed samples in order).</summary>
        private sealed class Band
        {
            private float _low, _band;
            public float Run(float x, float hz, float q)
            {
                float f = 2f * (float)Math.Sin(Math.PI * Math.Min(hz, Rate / 6f) / Rate);
                _low += f * _band;
                float high = x - _low - _band / q;
                _band += f * high;
                return _band;
            }
        }

        private sealed class Low
        {
            private float _y;
            public float Run(float x, float hz) { float a = 1f - (float)Math.Exp(-2 * Math.PI * hz / Rate); _y += a * (x - _y); return _y; }
        }

        internal static float[] Compute(string biome, DayPhase phase)
        {
            int n = (int)(LoopSeconds * Rate), x = (int)(Seam * Rate), total = n + x;
            var g = new float[total];
            var r = new Rng("amb_" + KeyOf(biome, phase));
            bool night = phase == DayPhase.Night, dusk = phase == DayPhase.Dusk, dawn = phase == DayPhase.Dawn;
            const float End = LoopSeconds + Seam;
            switch (biome)
            {
                case "mushroom":   // a still, damp wood: hardly any wind, crickets, a toad now and then
                    Wind(g, r, 170f, 380f, 0.5f, 210f, 320f, 0.6f);
                    Crickets(g, r, 4200f, 26f, night ? 0.05f : dusk ? 0.035f : 0.02f);   // the forest floor gets louder after dark
                    for (int k = 0; k < 3; k++) Toad(g, k * 8f + r.U(1f, 6f), r.U(300, 380));
                    break;
                case "sewer":   // a hollow tunnel hum, a pipe that drips at its own steady pace, a gurgle now and then
                    Wind(g, r, 130f, 260f, 0.7f, 150f, 210f, 1.2f);
                    for (int k = 0; k < 5; k++) Plink(g, 1.3f + k * 4.8f + r.U(-0.15f, 0.15f), k % 2 == 0 ? 620f : 540f, 0.2f);
                    for (int k = 0; k < 3; k++) Gurgle(g, r, k * 8f + r.U(2.5f, 5.5f));
                    break;
                case "catcastle":   // wind around the walls: a low moan that rises and falls with the gusts
                    Wind(g, r, night ? 180f : 220f, night ? 420f : 620f, 0.7f, 260f, night ? 420f : 560f, 1.6f);
                    if (night) Crickets(g, r, 3800f, 20f, 0.02f);   // courtyard insects once the wind settles
                    break;
                case "owltower":
                    Wind(g, r, 140f, 320f, 0.6f, 190f, 300f, 0.8f);
                    Crickets(g, r, 3400f, 17f, 0.04f);
                    for (int k = 0; k < 2; k++) Owl(g, r.U(k * 12f + 2f, k * 12f + 9f), r.U(340, 400));
                    break;
                default:   // meadow: a soft breeze that comes and goes, and a few birds
                    Wind(g, r, 200f, night ? 420f : 600f, 0.8f, 240f, 420f, 0.7f);
                    // dawn chorus, a quiet day, the last birds at dusk with the first crickets, a night of crickets and an owl
                    int birds = dawn ? 14 : dusk ? 3 : night ? 0 : 8;
                    for (int k = 0; k < birds; k++) Bird(g, r, (k + r.U(0.1f, 0.75f)) * (End - 1.2f) / birds);
                    if (dusk) Crickets(g, r, 3900f, 22f, 0.02f);
                    if (night) { Crickets(g, r, 3600f, 18f, 0.035f); Owl(g, r.U(5f, 16f), r.U(330, 370)); }
                    break;
            }
            // stitch: the tail fades into the head so the loop has no seam
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i < x)
                {
                    float k = i / (float)x;
                    o[i] = g[i] * (float)Math.Sin(k * Math.PI / 2) + g[n + i] * (float)Math.Cos(k * Math.PI / 2);
                }
                else o[i] = g[i];
            }
            // quiet bed: rms 0.035, never above 0.25
            double sq = 0; float pk = 0f;
            for (int i = 0; i < n; i++) { sq += o[i] * o[i]; pk = Math.Max(pk, Math.Abs(o[i])); }
            float rms = (float)Math.Sqrt(sq / n);
            float gain = pk > 0 ? Math.Min(0.035f / Math.Max(rms, 1e-6f), 0.25f / pk) : 0f;
            for (int i = 0; i < n; i++) o[i] *= gain;
            return o;
        }

        private static void Add(float[] g, float at, float len, Func<float, float> f)
        {
            int a = (int)(at * Rate), b = Math.Min(g.Length, a + (int)(len * Rate));
            for (int i = Math.Max(0, a); i < b; i++) g[i] += f((i - a) / (float)Rate);
        }

        private static void Bird(float[] g, Rng r, float at)
        {
            int syll = 3 + (int)r.U(0, 4);
            float baseHz = r.U(2600, 3600), t = at;
            bool down = r.U(0, 1) > 0.5f;
            for (int s = 0; s < syll; s++)
            {
                float len = r.U(0.04f, 0.09f), hz = baseHz * r.U(0.9f, 1.12f), sweep = (down ? -1 : 1) * r.U(600, 1400);
                Add(g, t, len, u => (float)Math.Sin(2 * Math.PI * (hz * u + 0.5f * sweep * u * u / len)) * (float)Math.Sin(Math.PI * u / len) * 0.14f);
                t += len + r.U(0.03f, 0.08f);
            }
        }

        private static void Crickets(float[] g, Rng r, float hz, float pulseRate, float amp)
        {
            float group = r.U(0.45f, 0.6f), wander = r.U(0, 6.28f);
            for (int i = 0; i < g.Length; i++)
            {
                float t = i / (float)Rate;
                float inGroup = t % group;
                if (inGroup > 4f / pulseRate) continue;                                   // a chirp = 4 pulses, then a pause
                float p = (inGroup * pulseRate) % 1f;
                if (p > 0.55f) continue;
                float env = (float)Math.Sin(Math.PI * p / 0.55f);
                float slow = 0.7f + 0.3f * (float)Math.Sin(t * 0.3f + wander);
                g[i] += (float)Math.Sin(2 * Math.PI * hz * t) * env * slow * amp;
            }
        }

        /// <summary>
        /// Wind that cannot be mistaken for rain: noise through a steep low-pass (24 dB/oct) whose cutoff opens with the gust,
        /// plus a narrow moan that glides with it. Gusts swell over 5-12 s and nearly die away in between; their periods divide
        /// the loop, so the swell runs on across the seam.
        /// </summary>
        private static void Wind(float[] g, Rng r, float loHz, float hiHz, float amp, float moanLo, float moanHi, float moanAmp)
        {
            float p1 = r.U(0, 6.28f), p2 = r.U(0, 6.28f), p3 = r.U(0, 6.28f);
            var lp = new[] { new Low(), new Low(), new Low(), new Low() };
            var pre = new[] { new Low(), new Low(), new Low() };
            var sub = new Low(); var moan = new Band();
            const double W = 2 * Math.PI / LoopSeconds;
            for (int i = 0; i < g.Length; i++)
            {
                float t = i / (float)Rate;
                float s = 0.5f + 0.26f * (float)Math.Sin(2 * W * t + p1) + 0.16f * (float)Math.Sin(3 * W * t + p2) + 0.08f * (float)Math.Sin(5 * W * t + p3);
                float gust = s * s * (3 - 2 * s);                                   // 0..1, rounded at both ends
                float nz = r.N(), v = nz, cut = loHz + (hiHz - loHz) * gust;
                foreach (var f in lp) v = f.Run(v, cut * 1.6f);                     // four poles: nothing left to hiss
                v -= sub.Run(v, 70f);                                               // and no rumble a small speaker cannot play
                float hz = moanLo + (moanHi - moanLo) * gust, m = nz;
                foreach (var f in pre) m = f.Run(m, hz * 1.5f);                     // keep the resonance's skirt out of the highs
                g[i] += (v * amp + moan.Run(m, hz, 8f) * moanAmp * 0.12f) * (0.2f + 0.8f * gust);
            }
        }

        /// <summary>A toad's low "grrrup": a tone chopped at 26 Hz, sliding up a little.</summary>
        private static void Toad(float[] g, float at, float hz)
        {
            for (int k = 0; k < 2; k++)
                Add(g, at + k * 0.62f, 0.34f, u =>
                {
                    float beat = 0.5f - 0.5f * (float)Math.Cos(2 * Math.PI * 26f * u);
                    double ph = 2 * Math.PI * (hz * u + 0.5f * hz * 0.5f * u * u);
                    return ((float)Math.Sin(ph) + 0.3f * (float)Math.Sin(2 * ph)) * beat * (float)Math.Sin(Math.PI * u / 0.34f) * 0.1f;
                });
        }

        /// <summary>One drop from a pipe in a tunnel: a round low "ploonk" with a long string of echoes. Kept slow and regular — scattered drips are rain.</summary>
        private static void Plink(float[] g, float at, float hz, float amp)
        {
            for (int echo = 0; echo < 5; echo++)
            {
                float a = amp * (float)Math.Pow(0.5, echo), k = 1f - 0.03f * echo;
                Add(g, at + echo * 0.21f, 0.3f, u => (float)Math.Sin(2 * Math.PI * hz * k * (u + 0.012f * (1f - (float)Math.Exp(-u * 60)))) * (float)Math.Exp(-u * 16)
                    * Math.Min(1f, u * 250f) * Math.Min(1f, (0.3f - u) * 50f) * a);
            }
        }

        /// <summary>Water going down a drain somewhere: a run of low round bubbles, close together.</summary>
        private static void Gurgle(float[] g, Rng r, float at)
        {
            int n = 6 + (int)r.U(0, 4);
            for (int k = 0; k < n; k++)
            {
                float hz = r.U(190, 330), len = r.U(0.07f, 0.12f), a = 0.09f * (float)Math.Sin(Math.PI * (k + 1f) / (n + 1f));
                Add(g, at, len, u => (float)Math.Sin(2 * Math.PI * (hz * u + 0.4f * hz * u * u / len)) * (float)Math.Sin(Math.PI * u / len) * a);
                at += len * r.U(0.8f, 1.4f);
            }
        }

        private static void Owl(float[] g, float at, float hz)
        {
            float[] lens = { 0.22f, 0.22f, 0.55f }, gaps = { 0.18f, 0.12f, 0f };
            float t = at;
            for (int k = 0; k < 3; k++)
            {
                float len = lens[k], h = hz * (k == 2 ? 0.94f : 1f);
                Add(g, t, len, u =>
                {
                    float env = Math.Min(1f, u / 0.06f) * Math.Min(1f, (len - u) / 0.1f);
                    float f = h * (1f - 0.04f * u / len);
                    return ((float)Math.Sin(2 * Math.PI * f * u) + 0.2f * (float)Math.Sin(4 * Math.PI * f * u)) * env * 0.35f;
                });
                t += len + gaps[k];
            }
        }
    }

    /// <summary>Drives the music's per-frame fades (added by <see cref="Music.Init"/>).</summary>
    public sealed class MusicDriver : MonoBehaviour
    {
        private void Update() { Music.Tick(Time.unscaledDeltaTime); Sfx.Tick(Time.unscaledDeltaTime, Music.CurrentGame); }
        private void OnApplicationFocus(bool focus) { Music.SetFocused(focus); }
    }
}
