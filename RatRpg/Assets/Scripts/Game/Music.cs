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

        /// <summary>Report window focus (Unity's OnApplicationFocus reaches <see cref="MusicDriver"/>; the preview calls this directly).</summary>
        public static void SetFocused(bool focused) { Sfx.Focused = focused; }

        /// <summary>Current music level from the focus policy (1 = focused). For checks.</summary>
        public static float FocusLevel { get { return _focusMix; } }

        public static float Volume
        {
            get { return PlayerPrefs.GetInt("music_volume", 2) / 10f; }
            set
            {
                PlayerPrefs.SetInt("music_volume", Mathf.Clamp((int)Math.Round(value * 10), 0, 10));
                PlayerPrefs.Save();
                ApplyVolume();
            }
        }

        private static void ApplyVolume()
        {
            float v = Volume * 0.5f * _switchMix * _focusMix;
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
            ApplyVolume();
        }

        /// <summary>Per-frame: fade the boss layer toward "is a boss on the field".</summary>
        internal static void Tick(float dt)
        {
            if (_boss == null) return;
            if (Jobs.Count > 0) Advance();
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
            bool want = _game != null && Game.IsBossStage(_game.S.Stage) && _game.Enemies.Exists(u => u.IsBoss);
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
                float arp = Pulse(t * arpHz, 0.25f) * Env(inEighth, 0.7f) * 0.07f;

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

    /// <summary>Drives the music's per-frame fades (added by <see cref="Music.Init"/>).</summary>
    public sealed class MusicDriver : MonoBehaviour
    {
        private void Update() { Music.Tick(Time.unscaledDeltaTime); }
        private void OnApplicationFocus(bool focus) { Music.SetFocused(focus); }
    }
}
