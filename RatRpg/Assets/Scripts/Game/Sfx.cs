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
            Clips["hit"] = Make(0.05f, t => Noise(t) * Env(t, 0.05f) * 0.5f + Square(t, 180 - t * 1500) * Env(t, 0.05f) * 0.3f);
            Clips["coin"] = Make(0.12f, t => Square(t, t < 0.05f ? 988 : 1319) * Env(t, 0.12f) * 0.35f);
            Clips["level"] = Make(0.18f, t => Square(t, 523 + 600 * t / 0.18f) * Env(t, 0.18f) * 0.3f);
            Clips["milestone"] = Make(0.45f, t => Square(t, Arp(t, new[] { 523f, 659f, 784f, 1047f }, 0.09f)) * Env(t, 0.45f) * 0.3f);
            Clips["boss"] = Make(0.6f, t => Square(t, Arp(t, new[] { 392f, 523f, 659f, 784f, 1047f }, 0.1f)) * Env(t, 0.6f) * 0.35f);
            Clips["fail"] = Make(0.4f, t => Square(t, 300 - 400 * t) * Env(t, 0.4f) * 0.3f);
            Clips["slam"] = Make(0.35f, t => (Noise(t) * 0.6f + Square(t, 90 - t * 120) * 0.5f) * Env(t, 0.35f) * 0.45f);
            Clips["cart"] = Make(0.3f, t => Square(t, Arp(t, new[] { 784f, 988f, 1175f }, 0.08f)) * Env(t, 0.3f) * 0.3f);
            Clips["legend"] = Make(0.8f, t => (Square(t, Arp(t, new[] { 659f, 784f, 988f, 1319f, 1568f }, 0.12f)) * 0.25f + Sine(t, 1319) * 0.1f) * Env(t, 0.8f));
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
                    Play("hit", 0.4f);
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

        // ------------------------------------------------------------ synth helpers
        private static AudioClip Make(float seconds, Func<float, float> f)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create("sfx", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Square(float t, float hz) { return Mathf.Sin(2 * Mathf.PI * hz * t) >= 0 ? 1f : -1f; }
        private static float Sine(float t, float hz) { return Mathf.Sin(2 * Mathf.PI * hz * t); }
        private static float Env(float t, float len) { float x = 1 - t / len; return x * x; }
        private static float Arp(float t, float[] notes, float step) { int i = Mathf.Min(notes.Length - 1, (int)(t / step)); return notes[i]; }
        private static readonly System.Random Rnd = new System.Random(1);
        private static float Noise(float t) { return (float)(Rnd.NextDouble() * 2 - 1); }
    }
}
