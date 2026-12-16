using System;
using System.Collections;
using RatRpg.Core;
using UnityEngine;

namespace RatRpg.Unity
{
    /// <summary>Creates the game object at startup so no scene setup is required.</summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (UnityEngine.Object.FindAnyObjectByType<GameRunner>() != null) return;
            var go = new GameObject("RatRpg");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<GameRunner>();
        }
    }

    /// <summary>Owns the simulation, ticks it at a fixed step, saves, and feeds events to the views.</summary>
    public sealed class GameRunner : MonoBehaviour
    {
        public const float Step = 0.05f;
        private const float AutosaveEvery = 20f;

        public Game Game { get; private set; }
        public event Action<GameEvent> OnEvent;
        public event Action OnReset;

        public WindowTools.SizePreset WindowPreset
        {
            get { return (WindowTools.SizePreset)PlayerPrefs.GetInt("window_preset", 0); }
            set
            {
                RememberWindow(); // each preset keeps its own spot
                PlayerPrefs.SetInt("window_preset", (int)value);
                PlayerPrefs.Save();
                StartCoroutine(ApplyWindow());
            }
        }

        public bool AlwaysOnTop
        {
            get { return PlayerPrefs.GetInt("always_on_top", 0) == 1; }
            set { PlayerPrefs.SetInt("always_on_top", value ? 1 : 0); PlayerPrefs.Save(); WindowTools.SetAlwaysOnTop(value); }
        }

        private float _acc;
        private float _saveTimer;
        private bool _windowPlaced; // false while a resize/move is in flight, so we never remember a half-applied rect
        private UiRoot _ui;

        private void Awake()
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;

            var state = SaveSystem.Load();
            bool fresh = state == null;
            if (fresh)
            {
                state = new GameState { RngState = (ulong)DateTime.UtcNow.Ticks };
                // first launch: follow the OS language (Korean -> ko, anything else -> en); changeable in Settings
                state.Language = Application.systemLanguage == SystemLanguage.Korean ? "ko" : "en";
            }
            Loc.Lang = state.Language;
            Game = new Game(state);

            Sfx.Init(gameObject);
            Music.Init(gameObject);
            _ui = gameObject.AddComponent<UiRoot>();
            _ui.Init(this);

            if (!fresh) ApplyOfflineProgress();
            Music.PlayBiome(BiomeDef.ForZone(Game.S.Zone).Key, BiomeDef.Lap(Game.S.Zone));
            StartCoroutine(ApplyWindow());
        }

        private IEnumerator ApplyWindow()
        {
            _windowPlaced = false;
            var preset = WindowPreset;
            WindowTools.ApplySize(preset);
            yield return null;
            yield return null;
            // remembered spot first (pulled back on screen if the monitors changed); the bar docks by default
            if (!WindowTools.RestorePosition(preset) && preset == WindowTools.SizePreset.Bar)
                WindowTools.DockBottom(Screen.width, Screen.height);
            if (AlwaysOnTop) WindowTools.SetAlwaysOnTop(true);
            _windowPlaced = true;
        }

        private void RememberWindow()
        {
            if (!_windowPlaced) return;
            WindowTools.RememberPosition(WindowPreset);
            PlayerPrefs.Save();
        }

        private void SaveAll()
        {
            SaveSystem.Save(Game);
            RememberWindow();
        }

        private void ApplyOfflineProgress()
        {
            if (Game.S.LastSaveUnix <= 0) return;
            double away = SaveSystem.NowUnix() - Game.S.LastSaveUnix;
            if (away < 60) return;
            RunOffline(away);
        }

        /// <summary>Fast-forward and show a summary.</summary>
        public void RunOffline(double seconds)
        {
            double gold = Game.S.LifetimeGold, ore = Game.S.Ore, kills = Game.S.TotalKills;
            int legends = Game.S.LegendariesFound, levels = 0, best = Game.S.BestStageEver;
            foreach (var l in Game.S.HeroLevels) levels += l;
            Game.Events.Clear();
            Game.SimulateOffline(seconds);
            // keep only the notable events from the offline period
            var notable = Game.Events.FindAll(e => e.Type == GameEventType.Ending || e.Type == GameEventType.Achievement);
            Game.Events.Clear();
            double cap = Game.OfflineCapSeconds;
            string body = Loc.F("offline_body", NumberFormat.Duration(seconds), NumberFormat.Short(Game.S.LifetimeGold - gold),
                NumberFormat.Short(Math.Max(0, Game.S.Ore - ore)), NumberFormat.Short(Game.S.TotalKills - kills), Game.ZoneOf(Game.S.BestStageEver));
            int levelsAfter = 0;
            foreach (var l in Game.S.HeroLevels) levelsAfter += l;
            if (levelsAfter > levels) body += "\n" + Loc.F("offline_levels", levelsAfter - levels);
            if (Game.S.BestStageEver > best) body += "\n" + Loc.F("offline_newbest", Game.ZoneOf(Game.S.BestStageEver));
            if (Game.S.LegendariesFound > legends) body += "\n" + UiKit.Rich(Loc.F("offline_legends", Game.S.LegendariesFound - legends), UiKit.RarityColors[4]);
            if (seconds > cap) body += "\n" + Loc.F("offline_capped", (cap / 3600).ToString("0"));
            if (seconds < 60) { foreach (var e in notable) Dispatch(e); return; } // short hitch: no popup
            _ui.ShowPopup(Loc.Get("offline_title"), body, Loc.Get("ok"), null, null, null);
            foreach (var e in notable) Dispatch(e);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 10f)
            {
                // the machine slept: treat it as offline time
                RunOffline(dt);
                dt = 0;
            }
            // throttled background windows can deliver frames seconds apart: catch up in full
            _acc += dt;
            int steps = 0;
            while (_acc >= Step && steps < 400)
            {
                Game.Tick(Step);
                _acc -= Step;
                steps++;
                if (Game.Events.Count > 0) FlushEvents();
            }

            _saveTimer += dt;
            if (_saveTimer >= AutosaveEvery) { _saveTimer = 0; SaveAll(); }
        }

        private void FlushEvents()
        {
            // copy because handlers may cause more events (e.g. clicking)
            var list = Game.Events.ToArray();
            Game.Events.Clear();
            foreach (var e in list) Dispatch(e);
        }

        private void Dispatch(GameEvent e)
        {
            var h = OnEvent;
            if (h == null) return;
            try { h(e); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        /// <summary>Run an action that may emit events (button clicks) and dispatch them immediately.</summary>
        public void Act(Action a)
        {
            a();
            if (Game.Events.Count > 0) FlushEvents();
        }

        public void SetLanguage(string lang)
        {
            Game.S.Language = lang;
            Loc.Lang = lang;
            _ui.Rebuild();
        }

        public void LoadState(GameState state)
        {
            Game = new Game(state);
            Loc.Lang = state.Language;
            SaveSystem.Save(Game);
            var r = OnReset;
            if (r != null) r();
            _ui.Rebuild();
        }

        public void ResetSave()
        {
            SaveSystem.Delete();
            var state = new GameState { RngState = (ulong)DateTime.UtcNow.Ticks, Language = Game.S.Language };
            state.CarryRecordsFrom(Game.S); // personal records survive a restart
            Game = new Game(state);
            var r = OnReset;
            if (r != null) r();
            _ui.Rebuild();
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveAll(); }
        private void OnApplicationFocus(bool focus)
        {
            // a desktop idle game mostly sits in the background: render less, simulate the same (fixed step)
            Application.targetFrameRate = focus ? 30 : 10;
            if (!focus) SaveAll();
        }
        private void OnApplicationQuit() { SaveAll(); }
    }
}
