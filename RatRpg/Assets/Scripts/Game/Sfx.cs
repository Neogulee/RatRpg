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
            get { return PlayerPrefs.GetInt("sfx_volume", 3) / 10f; }
            set { PlayerPrefs.SetInt("sfx_volume", Mathf.Clamp((int)Math.Round(value * 10), 0, 10)); PlayerPrefs.Save(); }
        }

        public static void Init(GameObject host)
        {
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
            Clips["slam"] = Make("slam", 0.35f, t => (Noise(t) * 0.6f + Square(t, 90 - t * 120) * 0.5f) * Env(t, 0.35f) * 0.45f);
            Clips["cart"] = Make("cart", 0.3f, t => Square(t, Arp(t, new[] { 784f, 988f, 1175f }, 0.08f)) * Env(t, 0.3f) * 0.3f);
            Clips["legend"] = Make("legend", 0.8f, t => (Square(t, Arp(t, new[] { 659f, 784f, 988f, 1319f, 1568f }, 0.12f)) * 0.25f + Sine(t, 1319) * 0.1f) * Env(t, 0.8f));
        }

        private static readonly Dictionary<string, float> LastPlayed = new Dictionary<string, float>();

        public static void Play(string key, float vol = 1f)
        {
            AudioClip c;
            if (_src == null || Volume <= 0 || !Clips.TryGetValue(key, out c)) return;
            // never stack the same sound: auto-training can buy dozens of levels per second
            float last;
            if (LastPlayed.TryGetValue(key, out last) && Time.unscaledTime - last < 0.25f) return;
            LastPlayed[key] = Time.unscaledTime;
            _src.PlayOneShot(c, vol * Volume);
        }

        public static void OnGameEvent(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.HeroAttack:
                    Play(HitKey(), 0.8f);
                    break;
                case GameEventType.LevelUp: case GameEventType.HeroHired: Play("level", 0.6f); break;
                case GameEventType.HeroMilestone: case GameEventType.SkillUnlocked: Play("milestone"); break;
                case GameEventType.NewZone: if (e.V >= 1) Play("milestone"); break;
                case GameEventType.BossKilled: case GameEventType.Prestige: case GameEventType.Ending: Play("boss"); break;
                case GameEventType.BossFailed: case GameEventType.PartyWiped: Play("fail", 0.7f); break;
                case GameEventType.BossSlam: Play("slam", 0.8f); break;
                case GameEventType.SkillUsed: Play("milestone", 0.8f); break;
                case GameEventType.CartAppeared: case GameEventType.CartClicked: Play("cart"); break;
                case GameEventType.ItemDropped:
                    if (e.V >= 2) Play("legend"); // fanfare only for upgrades
                    break;
                case GameEventType.BuildingUp: case GameEventType.TalentUp: case GameEventType.Achievement: Play("coin"); break;
            }
        }

        private const float HitPeak = 0.35f, HitRms = 0.085f;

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
