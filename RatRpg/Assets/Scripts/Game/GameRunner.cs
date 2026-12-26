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
                if (FullCanvas) AdoptPresetWorld(value);
                PlayerPrefs.Save();
                StartCoroutine(ApplyWindow());
            }
        }

        public bool AlwaysOnTop
        {
            get { return PlayerPrefs.GetInt("always_on_top", 1) == 1; } // on by default: a bottom strip that sinks under every window you open is not a desktop companion (user, 2026-12-17); still steps back for fullscreen apps
            set { PlayerPrefs.SetInt("always_on_top", value ? 1 : 0); PlayerPrefs.Save(); WindowTools.SetAlwaysOnTop(value); }
        }

        /// <summary>
        /// No title bar or frame (default): the game is a strip on the desktop. Move it by dragging an empty part of the
        /// game (UI calls WindowTools.BeginDrag/Drag/EndDrag) or Alt+drag anywhere. Off = normal window ("show frame").
        /// </summary>
        public bool Borderless
        {
            get { return PlayerPrefs.GetInt("window_borderless", 1) == 1; }
            set
            {
                if (!value && Transparent) Transparent = false; // a framed window cannot be see-through
                PlayerPrefs.SetInt("window_borderless", value ? 1 : 0);
                PlayerPrefs.Save();
                WindowTools.SetBorderless(value);
                RememberWindow();
            }
        }

        /// <summary>
        /// Transparent window (E3, opt-in): the desktop shows through the sky, and clicks on empty spots go to the window
        /// behind. Drawing is UiRoot's (B2); this side does the window alpha, camera clear and click-through.
        /// Implies borderless. Falls back to opaque if the machine cannot do it.
        /// </summary>
        public bool Transparent
        {
            get { return UiRoot.Transparent; }
            set
            {
                if (value && !Borderless) Borderless = true;
                bool wasCanvas = FullCanvas;
                if (UiRoot.Current != null) UiRoot.Current.SetTransparent(value);
                if (value) _transparentFailed = false; // the user asks again: try again
                ApplyTransparentWindow(value);
                // full canvas <-> strip window: the window size itself changes (off: otherwise a screen-sized opaque box)
                if (FullCanvas != wasCanvas) RequestReapply(FullCanvas ? "see-through on: whole work area" : "see-through off: back to the strip", true);
            }
        }

        // cached so the per-frame click-through check allocates nothing
        // silhouette mask when the drawing publishes one (redesign R2), else UiRoot's rectangle test
        // 12-20: a modal popup takes the whole window; otherwise the pixels under the cursor decide (drawn = the game,
        // see-through = the desktop, PixelHit); the silhouette only when there is no fresh pixel sample
        private static readonly Func<Vector2, bool> HitsGame = p =>
        {
            if (HitMask.Current != null && HitMask.Current.Modal) return true;
            bool hit;
            if (PixelHit.Current != null && PixelHit.Current.TryHits(p, out hit)) return hit;
            return HitMask.Current != null ? HitMask.Current.Hits((int)p.x, (int)p.y)
                                           : UiRoot.Current != null && UiRoot.Current.IsInteractiveAt(p);
        };
        private float _hoverUntil; // unfocused but the cursor is on the game: run at the focused frame rate for a moment

        private bool _transparentFailed;

        private void ApplyTransparentWindow(bool on)
        {
            bool ok = WindowTools.SetTransparentWindow(on);
            if (on && !ok)
            {
                Debug.LogWarning("Transparent window not supported here; falling back to the low opaque strip");
                if (UiRoot.Current != null) UiRoot.Current.SetTransparent(false);
                on = false;
                // the tall transparent strip has air for popups; opaque, that air would be a big dark box: shrink it
                // full canvas is over: the whole-work-area window would now be one big opaque box — back to the low strip
                if (!_transparentFailed)
                {
                    _transparentFailed = true;
                    StartCoroutine(ApplyWindow());
                }
                _transparentFailed = true;
            }
            var cam = Camera.main;
            if (cam != null)
            {
                // DWM composites the swap chain as premultiplied alpha: a clear colour of (sky rgb, a=0) is still ADDED
                // over the desktop (real-Unity screenshot 2026-12-17: a pale blue veil over the whole strip). See-through
                // must clear to transparent black; the opaque colour is kept to restore when transparency goes off.
                if (cam.backgroundColor.a > 0.5f) _opaqueClear = cam.backgroundColor;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = on ? new Color(0f, 0f, 0f, 0f) : _opaqueClear;
            }
            TransparentUi.Apply(on); // alpha-correct UI material while DWM composes the window
        }

        private Color _opaqueClear = new Color(0.12f, 0.12f, 0.14f, 1f);
        private bool _wasDragging;
        private float _dockTimer;
        private float _acc;
        private float _saveTimer;
        private bool _windowPlaced; // false while a resize/move is in flight, so we never remember a half-applied rect
        private UiRoot _ui;

        // startup cost log: one "[startup]" line per launch (procedural sprites/sounds/music are built at runtime)
        private readonly System.Diagnostics.Stopwatch _boot = System.Diagnostics.Stopwatch.StartNew();
        private readonly System.Text.StringBuilder _bootLog = new System.Text.StringBuilder();
        private long _bootMark;
        private float _perfTimer;
        private const float PerfLogEvery = 600f; // "[perf]" memory line every 10 min: spots leaks in long idle sessions

        private void Mark(string phase)
        {
            long now = _boot.ElapsedMilliseconds;
            _bootLog.Append(phase).Append(' ').Append(now - _bootMark).Append("ms, ");
            _bootMark = now;
        }

        /// <summary>Private memory of the whole process (textures, sound and Mono's heap included), "?" where unknown.</summary>
        private static string ProcessMb()
        {
            try { using (var p = System.Diagnostics.Process.GetCurrentProcess()) return (p.PrivateMemorySize64 / (1024.0 * 1024.0)).ToString("0") + "MB"; }
            catch (Exception) { return "?"; }
        }

        private static string ManagedMb() { return (GC.GetTotalMemory(false) / (1024.0 * 1024.0)).ToString("0.0") + "MB"; }

        // ---- staying nearby (redesign R3): strip length/position, monitor, capture hide ---------------------------

        /// <summary>Gap between the monitor's left/right end and the full-width strip, in screen px (default 0 =
        /// whole width). Set by dragging a strip end (Begin/EndStripResize) or by dragging the strip sideways.</summary>
        public int StripMarginLeft { get { return PlayerPrefs.GetInt("strip_margin_l", 0); } }
        public int StripMarginRight { get { return PlayerPrefs.GetInt("strip_margin_r", 0); } }

        // ---- full canvas (user 12-18: "the sub window gets trapped in the window") --------------------------------
        /// <summary>
        /// See-through and working: the window always covers the whole work area, so the menu can sit anywhere, and the
        /// strip is <see cref="WorldRect"/> inside it — length/position/edge/preset size the world, not the window.
        /// Opaque (fallback or off): the window is the strip, as before, and grows upward while the menu is open.
        /// </summary>
        public bool FullCanvas { get { return Transparent && !_transparentFailed; } }

        /// <summary>Where B lays out the battlefield strip: client pixels, origin bottom-left. Whole client when opaque.</summary>
        public WinRect WorldRect
        {
            get
            {
                if (!FullCanvas) return new WinRect(0, 0, Screen.width, Screen.height);
                return WindowPlacement.WorldInClient(Screen.width, Screen.height, _dragL >= 0 ? _dragL : StripMarginLeft,
                    _dragL >= 0 ? _dragR : StripMarginRight, WindowTools.WorldHeight(), _dragL >= 0 ? _dragEdge : StripPlace,
                    WindowTools.MinWidth, _dragL >= 0 ? _dragY : StripY);
            }
        }

        /// <summary>Raised the frame <see cref="WorldRect"/> changes (drag, length, preset, zoom, monitor, mode).</summary>
        public event Action WorldRectChanged;

        private WinRect _lastWorld;
        private int _dragL = -1, _dragR = -1, _dragL0, _dragR0;
        private WindowPlacement.DockEdge _dragEdge;
        private int _dragY, _dragY0;

        private void TickWorldRect()
        {
            var w = WorldRect;
            if (w.X == _lastWorld.X && w.Y == _lastWorld.Y && w.W == _lastWorld.W && w.H == _lastWorld.H) return;
            _lastWorld = w;
            if (WorldRectChanged != null) WorldRectChanged();
        }

        /// <summary>
        /// WindowTools.ContentDrag: the world follows the cursor — sideways within its margins, and up and down anywhere
        /// on the screen, sticking to the bottom or top when it comes near (12-20: it used to move only sideways, so a
        /// full-width strip did nothing until the cursor crossed the screen's middle and then jumped to the other edge).
        /// </summary>
        private void OnContentDrag(int dx, int dy)
        {
            if (_dragL < 0)
            {
                _dragL0 = StripMarginLeft; _dragR0 = StripMarginRight;
                var w0 = WorldRect; _dragY0 = w0.Y;
            }
            int l = _dragL0, r = _dragR0;
            WindowPlacement.ShiftMargins(ref l, ref r, dx);
            _dragL = l; _dragR = r;
            int y;
            _dragEdge = WindowPlacement.DragEdge(_dragY0, dy, Screen.height, WindowTools.WorldHeight(), out y);
            _dragY = y;
        }

        private void EndContentDrag()
        {
            if (_dragL < 0) return;
            PlayerPrefs.SetInt("strip_margin_l", _dragL);
            PlayerPrefs.SetInt("strip_margin_r", _dragR);
            PlayerPrefs.SetInt("strip_edge", (int)_dragEdge);
            PlayerPrefs.SetInt("strip_y", _dragY);
            PlayerPrefs.Save();
            _dragL = _dragR = -1;
        }

        /// <summary>Full canvas: a preset sizes the world — full width = no margins, bar/compact = centred.</summary>
        private void AdoptPresetWorld(WindowTools.SizePreset preset)
        {
            int l = 0, r = 0;
            if (preset != WindowTools.SizePreset.FullWidth)
            {
                WinRect area;
                int areaW = WindowTools.TryGetWindowRect(out area) ? area.W : Screen.width;
                WindowPlacement.CenterMargins(areaW, WindowTools.PresetWorldWidth(preset), out l, out r);
            }
            PlayerPrefs.SetInt("strip_margin_l", l);
            PlayerPrefs.SetInt("strip_margin_r", r);
        }

        // opaque fallback: the window grows upward while the menu is open (bottom edge fixed)
        private bool _menuGrown;

        private void TickOpaqueMenuGrowth()
        {
            if (FullCanvas || !_windowPlaced) { _menuGrown = false; return; }
            bool open = UiRoot.PanelOpen;
            if (open == _menuGrown) return;
            _menuGrown = open;
            if (open) WindowTools.GrowUp(WindowTools.MenuHeight()); else WindowTools.UnGrow();
        }

        /// <summary>Where the strip sits (the full-canvas world, or the opaque full-width window): Bottom, Top, or None =
        /// floating at <see cref="StripY"/>.</summary>
        public WindowPlacement.DockEdge StripPlace
        {
            get
            {
                var e = (WindowPlacement.DockEdge)PlayerPrefs.GetInt("strip_edge", (int)WindowPlacement.DockEdge.Bottom);
                return e == WindowPlacement.DockEdge.Top || e == WindowPlacement.DockEdge.None ? e : WindowPlacement.DockEdge.Bottom;
            }
        }

        /// <summary>A floating strip's bottom, px above the work area's bottom (only with <see cref="StripPlace"/> None).</summary>
        public int StripY { get { return Math.Max(0, PlayerPrefs.GetInt("strip_y", 0)); } }

        public void SetStripMargins(int left, int right)
        {
            PlayerPrefs.SetInt("strip_margin_l", Math.Max(0, left));
            PlayerPrefs.SetInt("strip_margin_r", Math.Max(0, right));
            PlayerPrefs.Save();
            if (!FullCanvas) RequestReapply("strip margins", true); // full canvas: only the world moves (WorldRectChanged)
        }

        /// <summary>Full width again (settings "reset strip length").</summary>
        public void ResetStripLength() { SetStripMargins(0, 0); }

        private bool _resizingLeft, _resizing;

        /// <summary>Pointer-down on a strip end (B's grip): start changing the strip length from that end.</summary>
        public void BeginStripResize(bool leftEnd) { _resizing = true; _resizingLeft = leftEnd; }

        /// <summary>While dragging: the margin that end would get now (draw a guide there), or -1 if unknown.</summary>
        public int StripResizeMargin()
        {
            int m;
            if (!_resizing) return -1;
            return WindowTools.TryMarginAtCursor(_resizingLeft, _resizingLeft ? StripMarginRight : StripMarginLeft, out m) ? m : -1;
        }

        /// <summary>Pointer-up: apply the new length (one resize, no flicker while dragging).</summary>
        public void EndStripResize()
        {
            int m = StripResizeMargin();
            _resizing = false;
            if (m < 0) return;
            if (_resizingLeft) SetStripMargins(m, StripMarginRight); else SetStripMargins(StripMarginLeft, m);
        }

        /// <summary>Send the strip to the next monitor (right, below, then wrap). False with one monitor.</summary>
        public bool NextMonitor()
        {
            if (!WindowTools.MoveToNextMonitor()) return false;
            if (FullCanvas || WindowPreset == WindowTools.SizePreset.FullWidth) RequestReapply("next monitor", true); // that monitor's width
            else RememberWindow(true);
            return true;
        }

        /// <summary>Hide the game from screenshots, recordings and screen sharing (Windows 10 2004+; see
        /// WindowTools.SupportsCaptureHide — show the toggle only then). Default off.</summary>
        public bool HideFromCapture
        {
            get { return PlayerPrefs.GetInt("hide_capture", 0) == 1 && WindowTools.SupportsCaptureHide; }
            set
            {
                PlayerPrefs.SetInt("hide_capture", value ? 1 : 0);
                PlayerPrefs.Save();
                WindowTools.SetHideFromCapture(value);
            }
        }

        // ---- window settings version (redesign 3): migrate everyone once to the "diorama strip" defaults ----------
        private const int WindowSettingsVersion = 3;

        /// <summary>
        /// Before v3 the default was a 1280x300 opaque box. v3 default = full-width, transparent, borderless strip
        /// docked on the taskbar. Applied once per machine (fresh installs and old ones alike); later choices stick.
        /// Runs before the UI is built because the UI reads "transparent_bg" when it builds.
        /// </summary>
        private static void MigrateWindowSettings()
        {
            if (PlayerPrefs.GetInt("window_settings_version", 0) >= WindowSettingsVersion) return;
            PlayerPrefs.SetInt("window_preset", (int)WindowTools.SizePreset.FullWidth);
            PlayerPrefs.SetInt("window_borderless", 1);
            PlayerPrefs.SetInt("transparent_bg", 1); // UiRoot.Transparent's key (B)
            // the strip's height now follows the drawing, and its spot is the taskbar edge: forget old ones
            foreach (var k in new[] { "w", "h", "ok" }) PlayerPrefs.DeleteKey("window_size_" + (int)WindowTools.SizePreset.FullWidth + "_" + k);
            foreach (var k in new[] { "x", "y", "ok", "edge" }) PlayerPrefs.DeleteKey("window_pos_" + (int)WindowTools.SizePreset.FullWidth + "_" + k);
            foreach (var k in new[] { "strip_margin_l", "strip_margin_r", "strip_edge", "strip_y" }) PlayerPrefs.DeleteKey(k);
            PlayerPrefs.SetInt("window_settings_version", WindowSettingsVersion);
            PlayerPrefs.Save();
            Debug.Log("[window] settings migrated to v" + WindowSettingsVersion + " (full-width transparent strip)");
        }

        /// <summary>Re-size and re-place the window, e.g. after B changes the zoom (strip height).</summary>
        public void ReapplyWindow() { RequestReapply("api", true); }

        /// <summary>Every automatic re-size goes through here: logged with its reason and rate-limited (4 per 20 s),
        /// so an unforeseen loop shows up in Player.log instead of flickering forever.</summary>
        /// <param name="byUser">The player just pressed a switch (see-through, strip length, next monitor): never held
        /// back. 12-23 playtest P3: see-through off-on-off-on inside 20 s used up the four allowed re-sizes, the fifth was
        /// dropped, and the see-through UI sat in the small strip window ("the window got small and trapped").</param>
        private void RequestReapply(string reason, bool byUser = false)
        {
            float now = Time.unscaledTime;
            // a minimized window has no rectangle to size or place: the work was done on nothing and then forgotten, and the
            // strip came back in its old shape (PLAT-22). Done on the first frame after the restore instead.
            if (WindowTools.IsMinimized()) { _heldReapply = reason; return; }
            if (!byUser && !_reapplyLimit.Allow(now))
            {
                if (_reapplyLimit.Blocked == 1) Debug.LogWarning("[window] " + Clock() + " many re-applies (" + reason + ") — pausing the automatic ones for " + _reapplyLimit.Pause.ToString("0") + " s");
                _heldReapply = reason; // done once the pause is over, so the window never stays in the wrong size
                return;
            }
            _heldReapply = null;
            Debug.Log("[window] " + Clock() + " re-apply: " + reason);
            StartCoroutine(ApplyWindow());
        }

        private void Awake()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Watchdog.Start(Application.persistentDataPath);
#endif
            WindowTools.NoGhostWindow();
            MigrateWindowSettings();
            // drop the title bar now, not two frames later after the resize (it flashed at every launch);
            // ApplyWindow applies it again because a resolution change can bring the frame back
            WindowTools.SetBorderless(Borderless || Transparent);
            Application.runInBackground = true;
            Application.targetFrameRate = 30;
            try { _perfCpu0 = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime; } catch (Exception) { }
            QualitySettings.vSyncCount = 0;

            var state = SaveSystem.Load();
            bool fresh = state == null;
            if (fresh)
            {
                state = new GameState { RngState = NewGameSeed() };
                // first launch: follow the OS language (Korean -> ko, anything else -> en); changeable in Settings
                state.Language = Application.systemLanguage == SystemLanguage.Korean ? "ko" : "en";
            }
            Loc.Lang = state.Language;
            _loadedSaveUnix = state.LastSaveUnix;
            NumberFormat.Style = state.NumberStyle;
            Game = new Game(state);
            Mark("load");

            Sfx.Init(gameObject);
            Mark("sfx");
            Music.Init(gameObject);
            _ui = gameObject.AddComponent<UiRoot>();
            gameObject.AddComponent<PixelHit>();
            PixelHit.CanBeDrawn = (x, y) =>
            {
                var w = WorldRect;
                return (x >= w.X && x < w.Right && y >= w.Y && y < w.Bottom) || (HitMask.Current != null && HitMask.Current.Hits(x, y));
            };
            PixelHit.AfterSample = () => { if (_windowPlaced) WindowTools.TickClickThrough(HitsGame); AfterDrawing(); }; // flip on the same frame
            // a headset or a screen with speakers came or went: Unity restarts its sound output on the main thread (PLAT-05, a
            // P0 suspect). Stamped, so a [hitch] line next to it tells.
            AudioSettings.OnAudioConfigurationChanged += OnAudioDevice;
            _ui.Init(this);
            Mark("ui");

            if (!fresh) ApplyOfflineProgress();
            _showSaveNews = true;
            if (!Game.OfflineRunning) { _showSaveNews = false; ShowSaveNews(); } // else after the offline popup, so it is on top
            Mark("offline");
            StartCoroutine(ApplyWindow());
            StartCoroutine(StartMusicAfterFirstFrame());
            UiRoot.AttentionWanted += OnAttention;
            WindowTools.DragsContent = () => FullCanvas;
            WindowTools.ContentDrag = OnContentDrag;
            WindowTools.RepairAutoStart(); // start-with-Windows entry follows the exe if the folder moved
        }

        /// <summary>
        /// The first biome loop takes the longest to build of anything at startup (~0.1 s), so draw the first frame
        /// before it: the window shows up sooner and the music fades in a moment later.
        /// </summary>
        private IEnumerator StartMusicAfterFirstFrame()
        {
            yield return null;
            Mark("first-frame");
            Music.PlayBiome(BiomeDef.ForZone(Game.S.Zone).Key, BiomeDef.Lap(Game.S.Zone));
            Mark("music");
            Debug.Log("[startup] " + _bootLog + "total " + _boot.ElapsedMilliseconds + "ms, managed heap " + ManagedMb());
            _boot.Stop();
        }

        private IEnumerator ApplyWindow()
        {
            _windowPlaced = false;
            WindowTools.UnGrow();
            _menuGrown = false;
            var preset = WindowPreset;
            Watchdog.Phase = "window: set size";
            WindowTools.ApplySize(preset, !Transparent || _transparentFailed, StripMarginLeft + StripMarginRight, FullCanvas);
            yield return null;
            yield return null;
            // after the resize: Unity may rebuild the frame when it changes resolution, so (re)apply the style each time
            WindowTools.SetBorderless(Borderless || Transparent);
            if (Transparent && !_transparentFailed) ApplyTransparentWindow(true);
            if (FullCanvas)
                WindowTools.PlaceStrip(0, 0, WindowPlacement.DockEdge.Bottom); // the whole work area of today's monitor
            else if (preset == WindowTools.SizePreset.FullWidth)
                WindowTools.PlaceStrip(StripMarginLeft, StripMarginRight, StripPlace, StripY); // margins + edge (or height) on today's monitor
            // remembered spot first (pulled back on screen if the monitors changed); the bar docks by default
            else if (!WindowTools.RestorePosition(preset) && preset != WindowTools.SizePreset.Compact)
                WindowTools.DockBottom(Screen.width, Screen.height);
            // not while stepped back: a fullscreen game that changes the resolution moves the work area, which re-applies the
            // window - and put the strip on top of that very game (playtest P5)
            if (AlwaysOnTop && !Yielding) WindowTools.SetAlwaysOnTop(true);
            if (HideFromCapture) WindowTools.SetHideFromCapture(true);
            _windowPlaced = true;
        }

        /// <param name="moved">The user just dragged the window (or it was sent to another monitor). Only then may a strip
        /// be re-fitted — checked on every autosave it looped when a frame made the outer rect wider.</param>
        private void RememberWindow(bool moved = false)
        {
            if (!_windowPlaced) return;
            if (FullCanvas)
            {
                // the window is the work area; what the user placed is the world (saved by EndContentDrag/SetStripMargins)
                // not in the middle of a drag: an autosave then made the next step count the whole distance twice (a jump)
                if (!WindowTools.IsDragging) EndContentDrag();
                return;
            }
            if (WindowTools.IsGrown) return; // opaque menu growth is temporary: never remember that size
            if (WindowPreset == WindowTools.SizePreset.FullWidth)
            {
                // the strip is described by margins + edge/height, so it follows monitor and resolution changes. Frameless it
                // only moves by a drag; with a frame the title bar moves it behind our back, so look on every save
                bool frameless = Borderless || Transparent;
                int l, r, y;
                WindowPlacement.DockEdge edge;
                bool refit;
                if ((moved || !frameless) && WindowTools.TryStripDrop(frameless && StripMarginLeft == 0 && StripMarginRight == 0, out l, out r, out edge, out y, out refit))
                {
                    PlayerPrefs.SetInt("strip_margin_l", l);
                    PlayerPrefs.SetInt("strip_margin_r", r);
                    PlayerPrefs.SetInt("strip_edge", (int)edge);
                    PlayerPrefs.SetInt("strip_y", y);
                    if (refit && moved && frameless) RequestReapply("strip dropped", true); // off the side, or on another monitor: take its width
                }
            }
            WindowTools.RememberSize(WindowPreset);
            WindowTools.RememberPosition(WindowPreset);
            PlayerPrefs.Save();
        }

        /// <param name="now">Wait until it is on disk (quitting); otherwise a worker thread writes it.</param>
        private void SaveAll(bool now = false)
        {
            if (Game == null) return; // start-up failed or not done: there is nothing to save, and a good file to keep
            // half-way through the time away: a save now would stamp the present time and lose the rest. The file on disk still
            // has the old time, so a kill here loses nothing; quitting finishes the sum first.
            if (Game.OfflineRunning) { if (!now) { RememberWindow(); return; } FinishOffline(); }
            _lastSave = Time.unscaledTime;
            SaveSystem.Save(Game, now);
            RememberWindow();
        }

        private float _lastSave = -100f;

        // ---- saves that keep failing (PLAT-15): it was only in the log, so hours of play could be lost without a word
        private const int TellAfterFailures = 3; // about a minute of autosaves; one that fails now and then is made up for by the next
        private bool _saveTroubleTold;

        private void TickSaveTrouble()
        {
            int failed = SaveSystem.FailuresInARow;
            if (!_saveTroubleTold && failed >= TellAfterFailures)
            {
                _saveTroubleTold = true;
                Debug.LogWarning("[save] " + Clock() + " " + failed + " saves failed in a row: telling the player");
                _ui.ShowPopup(Loc.Get("save_failing_title"), Loc.Get("save_failing_body"), Loc.Get("ok"), null, null, null); // stays until read
            }
            else if (_saveTroubleTold && failed == 0)
            {
                _saveTroubleTold = false;
                Debug.Log("[save] " + Clock() + " saving works again");
                _ui.Toast(Loc.Get("save_failing_over"), 8f);
            }
        }

        /// <summary>
        /// What the player should know about how loading went. save.json was missing or broken and a backup was loaded: say so,
        /// and from how long ago. Or a newer build's save is here (an old exe was started): why the progress is not there,
        /// and that it is safe - once per build, not at every sign-in of an auto-started old copy.
        /// </summary>
        private void ShowSaveNews()
        {
            if (SaveSystem.NewerKept)
            {
                if (PlayerPrefs.GetInt("save_newer_told", 0) == GameState.CurrentVersion) return;
                PlayerPrefs.SetInt("save_newer_told", GameState.CurrentVersion);
                PlayerPrefs.Save();
                _ui.ShowPopup(Loc.Get("save_newer_title"), Loc.Get("save_newer_body"), Loc.Get("ok"), null, null, null);
                return; // nothing was damaged
            }
            var r = SaveSystem.LastLoad;
            if (r == null || !r.Recovered) return;
            double age = Math.Max(0, SaveSystem.NowUnix() - _loadedSaveUnix);
            _ui.ShowPopup(Loc.Get("save_recovered_title"), Loc.F("save_recovered_body", NumberFormat.Duration(age)), Loc.Get("ok"), null, null, null);
        }

        private void ApplyOfflineProgress()
        {
            double now = SaveSystem.NowUnix(), away = SaveFiles.AwaySeconds(now, Game.S.LastSaveUnix);
            if (Game.S.LastSaveUnix - now > 60) Debug.LogWarning("[save] the clock is " + (Game.S.LastSaveUnix - now).ToString("0") + "s behind the last save: no offline progress this time");
            if (away < 60) return;
            RunOffline(away);
        }

        /// <summary>
        /// Fast-forward and show a summary. Minutes are done at once; hours are cut into slices of a few hundredths of a
        /// second per frame (CORE-11), so the strip is up and moving meanwhile. The game's own clock, saves and events wait
        /// until it is done; whatever needs the finished state sooner (a click, quitting) finishes it on the spot.
        /// </summary>
        public void RunOffline(double seconds)
        {
            FinishOffline(); // one at a time
            Game.Events.Clear();
            _offNotable.Clear();
            Game.BeginOffline(seconds);
            if (seconds < 600) FinishOffline();
        }

        private const int OfflineSliceMs = 30, OfflineSliceTicks = 1000;
        /// <summary>UI preview only: slices per frame, whatever the machine's speed (0 = as many as fit OfflineSliceMs). By the clock, the
        /// same seed took a different number of frames on every run and everything after the first offline popup came out different.</summary>
        public static int OfflineFixedSlices = 0;
        /// <summary>Dice of a new game; the UI preview sets it so a reset replays too.</summary>
        public static Func<ulong> NewGameSeed = () => (ulong)DateTime.UtcNow.Ticks;
        private readonly System.Collections.Generic.List<GameEvent> _offNotable = new System.Collections.Generic.List<GameEvent>();
        private readonly System.Diagnostics.Stopwatch _offClock = new System.Diagnostics.Stopwatch();
        private bool _showSaveNews;
        private double _loadedSaveUnix;

        /// <summary>One frame's share. True while there is more to do.</summary>
        private bool TickOffline()
        {
            if (!Game.OfflineRunning) return false;
            _offClock.Reset(); _offClock.Start();
            bool done = false;
            int slices = 0;
            while (!done && (OfflineFixedSlices > 0 ? slices++ < OfflineFixedSlices : _offClock.ElapsedMilliseconds < OfflineSliceMs)) { done = Game.StepOffline(OfflineSliceTicks); KeepNotable(); }
            if (done) EndOffline();
            return !done;
        }

        private void FinishOffline()
        {
            if (!Game.OfflineRunning) return;
            Game.StepOffline(int.MaxValue);
            KeepNotable();
            EndOffline();
        }

        /// <summary>Of everything that happened while away only these are announced; drop the rest as we go (a day away
        /// left 33,000 events in the list).</summary>
        private void KeepNotable()
        {
            foreach (var e in Game.Events) if (e.Type == GameEventType.Ending || e.Type == GameEventType.Achievement) _offNotable.Add(e);
            Game.Events.Clear();
        }

        private void EndOffline()
        {
            var report = Game.EndOffline();
            if (report.Requested >= 60) // a short hitch: no popup
                _ui.ShowPopup(Loc.Get("offline_title"), UiRoot.OfflineSummary(Game, report), Loc.Get("ok"), null, null, null); // text lives with the UI stream [cross:E]
            var notable = _offNotable.ToArray();
            _offNotable.Clear();
            foreach (var e in notable) Dispatch(e);
            if (_showSaveNews) { _showSaveNews = false; ShowSaveNews(); }
        }

        // ---- hitches (12-23 playtest P0: the game froze for about a minute and the log said nothing) ------------------
        private const float HitchSeconds = 2f; // the slowest intended frame is 0.5 s (2 fps while yielding)
        private readonly System.Diagnostics.Stopwatch _work = new System.Diagnostics.Stopwatch();
        private long _msWindow, _msSim, _msSave;
        private int _lastSteps;
        /// <summary>Wall clock for log lines (Player.log has no times of its own).</summary>
        public static string Clock() { return DateTime.Now.ToString("HH:mm:ss"); }

        /// <summary>A frame took far longer than any intended one: say when, and how long this script's own parts of
        /// the previous frame took (small numbers = the time went somewhere else: drawing, UI, the OS).</summary>
        private void NoteHitch(float gap)
        {
            int gcs = GC.CollectionCount(0) - _gcSeen;
            _gcSeen += gcs;
            if (gap <= HitchSeconds || _perfFrames < 5) return;
            Debug.LogWarning("[hitch] " + Clock() + " " + gap.ToString("0.0") + "s since the last frame (" + (gap > 10f ? "counted as sleep: offline catch-up" : "caught up in steps")
                + "); the frame before: window " + _msWindow + "ms, sim " + _msSim + "ms in " + _lastSteps + " steps, save " + _msSave + "ms, other scripts " + _msOthers.ToString("0") + "ms, layout and drawing " + _msDraw.ToString("0") + "ms, " + gcs + " garbage collections; "
                + (_focused ? "focused" : "unfocused") + (Yielding ? ", yielding" : "") + (WindowTools.IsMinimized() ? ", minimized" : "") + (FullCanvas ? ", full canvas" : "")
                + ", target " + Application.targetFrameRate + "fps, zone " + Game.S.Zone + ", managed heap " + ManagedMb() + ", memory " + ProcessMb()
                + (gap > 3f && Watchdog.LastStall != null ? "; stuck in: " + Watchdog.LastStall + " (hitch.log)" : ""));
        }

        private void Update()
        {
            NoteHitch(Time.unscaledDeltaTime);
            if (Time.unscaledDeltaTime > _longestFrame && _perfFrames > 5) { _longestFrame = Time.unscaledDeltaTime; _longestPhase = Watchdog.LastStall; }
            _work.Reset(); _work.Start();
            _msDraw = 0;
            Watchdog.Beat();
            Watchdog.Phase = "window: restore, drag";
            TickRestore();
            // window moves: Alt+drag fallback here, UI-forwarded drags end in WindowTools; remember where it landed
            if (WindowTools.TickAltDrag() || ((_wasDragging || _dragL >= 0) && !WindowTools.IsDragging)) RememberWindow(true); // _dragL: a flick that began and ended between two frames
            _wasDragging = WindowTools.IsDragging;
            DragLog.Tick(DescribePlace);
            TickOpaqueMenuGrowth();
            TickWorldRect();
            _perfFrames++;
            _policyTimer += Time.unscaledDeltaTime;
            if (_policyTimer >= (Yielding ? 0.4f : 1f)) // while stepped back, look more often: the strip should return at once
            {
                Watchdog.Phase = "window: once-a-second policy";
                Watchdog.Context = (_focused ? "focused" : "unfocused") + (Yielding ? ", yielding" : "") + (_wasMinimized ? ", minimized" : "") + ", zone " + Game.S.Zone + ", heap " + ManagedMb();
                _heapLow = Math.Min(_heapLow, GC.GetTotalMemory(false));
                float since = _policyTimer; _policyTimer = 0; ApplyFramePolicy(since); TickSaveTrouble();
            }
            Watchdog.Phase = "window: click-through";
            if (_windowPlaced) WindowTools.TickClickThrough(HitsGame);
            TickHoverFrameRate();
            _dockTimer += Time.unscaledDeltaTime;
            if (_dockTimer >= 2f)
            {
                Watchdog.Phase = "window: dock check";
                _dockTimer = 0;
                bool areaChanged = false;
                bool follow = FullCanvas || WindowPreset == WindowTools.SizePreset.FullWidth;
                if (_windowPlaced && WindowTools.KeepDocked(WindowPreset, out areaChanged, follow)) RememberWindow();
                // the full-width strip must also take the new width (taskbar moved to a side, other monitor...)
                if (areaChanged && (FullCanvas || WindowPreset == WindowTools.SizePreset.FullWidth)) RequestReapply("dock area changed");
            }
            _msWindow = _work.ElapsedMilliseconds;
            Watchdog.Phase = "sim";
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
            if (Game.OfflineRunning) { Watchdog.Phase = "offline catch-up"; if (TickOffline()) { _msSim = _work.ElapsedMilliseconds - _msWindow; _msOwn = _work.Elapsed.TotalMilliseconds; return; } }
            while (_acc >= Step && steps < 400)
            {
                _acc -= Step;
                steps++;
                try { Game.Tick(Step); }
                catch (Exception ex)
                {
                    // an error in the rules must not take the autosave below (and the window code next frame) down with it
                    if (_tickErrors++ < 5) Debug.LogException(ex);
                    break;
                }
                if (Game.Events.Count > 0) FlushEvents();
            }
            _lastSteps = steps;
            _msSim = _work.ElapsedMilliseconds - _msWindow;

            Watchdog.Phase = "save";
            _saveTimer += dt;
            if (_saveTimer >= AutosaveEvery) { _saveTimer = 0; SaveAll(); }
            _msSave = _work.ElapsedMilliseconds - _msWindow - _msSim;
            _perfTimer += dt;
            if (_perfTimer >= PerfLogEvery)
            {
                _perfTimer = 0;
                Debug.Log("[perf] " + Clock() + " managed heap " + ManagedMb() + " (" + HeapLine() + "), memory " + ProcessMb() + ", " + PerfLine() + ", zone " + Game.S.Zone);
            }
            Watchdog.Phase = "other scripts' updates (UI, battlefield, sound)";
            _msOwn = _work.Elapsed.TotalMilliseconds;
        }

        // ---- the rest of the frame (PLAT-13, P0): everything after our own Update used to be one blur in the logs. LateUpdate
        // runs when every script's Update is done, the end-of-frame coroutine (PixelHit) after layout and drawing.
        private double _msOwn, _msOthers, _msDraw;
        private double _sumOwn, _sumOthers, _sumDraw;

        private void LateUpdate()
        {
            _msOthers = Math.Max(0, _work.Elapsed.TotalMilliseconds - _msOwn);
            _sumOwn += _msOwn; _sumOthers += _msOthers;
            Watchdog.Phase = "UI layout and drawing";
        }

        private void AfterDrawing()
        {
            _msDraw = Math.Max(0, _work.Elapsed.TotalMilliseconds - _msOwn - _msOthers);
            _sumDraw += _msDraw;
            Watchdog.Phase = "between frames (showing the picture, sound device, Windows messages)";
        }

        private int _tickErrors;

        // ---- coming back from the taskbar (12-22 playtest P2: a delay before anything shows) --------------------------
        private bool _wasMinimized;
        private float _minimizedAt;

        /// <summary>
        /// The first frame after a restore: go to full speed now. The rate used to stay at the minimized one until the next
        /// once-a-second policy check (the focus event can arrive while Windows still calls the window minimized).
        /// This very frame is drawn, so the strip is back with it.
        /// </summary>
        private void TickRestore()
        {
            bool mini = WindowTools.IsMinimized();
            if (mini == _wasMinimized) return;
            _wasMinimized = mini;
            float now = Time.unscaledTime;
            if (mini) { _minimizedAt = now; return; }
            _hoverUntil = now + 2f; // also when it comes back without the focus
            _policyTimer = 0;
            ApplyFramePolicy();
            _dockTimer = 2f; // the taskbar or the monitor may have changed meanwhile: look now, not in two seconds
            Debug.Log("[window] " + Clock() + " restored after " + (now - _minimizedAt).ToString("0") + "s minimized, " + (Time.unscaledDeltaTime * 1000f).ToString("0") + "ms since the last frame");
        }

        /// <summary>For the [drag] log: what a drag moves, and where it is.</summary>
        private string DescribePlace()
        {
            if (FullCanvas) return "world " + WorldRect + " " + StripPlace + (_windowPlaced ? "" : " (window being placed)");
            WinRect win;
            return "window " + (WindowTools.TryGetWindowRect(out win) ? win.ToString() : "unknown");
        }

        private void FlushEvents()
        {
            // copy because handlers may cause more events (e.g. clicking), into a reused list: this runs up to 20 times a
            // second for days. A handler that flushes in turn takes the next list.
            var list = _spareLists.Count > 0 ? _spareLists.Pop() : new System.Collections.Generic.List<GameEvent>();
            list.AddRange(Game.Events);
            Game.Events.Clear();
            for (int i = 0; i < list.Count; i++) Dispatch(list[i]);
            list.Clear();
            _spareLists.Push(list);
        }

        private readonly System.Collections.Generic.Stack<System.Collections.Generic.List<GameEvent>> _spareLists = new System.Collections.Generic.Stack<System.Collections.Generic.List<GameEvent>>();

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
            FinishOffline(); // the player acts on the finished state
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
            NumberFormat.Style = state.NumberStyle;
            SaveSystem.Save(Game, true);
            var r = OnReset;
            if (r != null) r();
            _ui.Rebuild();
        }

        public void ResetSave()
        {
            bool worth = Game.S.PlayTime >= 600; // a second reset right after must not replace the copy with the empty game
            SaveSystem.Delete(worth);
            if (worth) Debug.Log("[save] data reset at zone " + Game.S.Zone + "; the old save stays as save.before-reset.json");
            var state = new GameState { RngState = NewGameSeed(), Language = Game.S.Language, NumberStyle = Game.S.NumberStyle };
            state.CarryRecordsFrom(Game.S); // personal records survive a restart
            Game = new Game(state);
            var r = OnReset;
            if (r != null) r();
            _ui.Rebuild();
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveAll(); }
        private void OnApplicationFocus(bool focus)
        {
            _focused = focus;
            ApplyFramePolicy();
            if (!focus) 
            {
                Watchdog.Phase = "save on losing focus";
                if (Time.unscaledTime - _lastSave >= 5f) SaveAll(); else RememberWindow(); // clicking to and fro between windows
            }
        }

        // ---- stepping aside (E4): fullscreen apps, minimized ------------------------------------------------------
        private bool _focused = true;
        private float _policyTimer;

        // ---- taskbar flash (E5) ----------------------------------------------------------------------------------
        /// <summary>Blink the taskbar button for important moments while the window is in the background (default on).</summary>
        public bool FlashTaskbar
        {
            get { return PlayerPrefs.GetInt("flash_taskbar", 1) == 1; }
            set { PlayerPrefs.SetInt("flash_taskbar", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        private float _lastFlash = -1000f;

        private void OnAttention(string what)
        {
            float since = Time.unscaledTime - _lastFlash;
            if (!WindowPlacement.ShouldFlash(what, FlashTaskbar, _focused, Yielding, since)) return;
            _lastFlash = Time.unscaledTime;
            WindowTools.FlashTaskbar();
        }

        private void OnDestroy() { UiRoot.AttentionWanted -= OnAttention; AudioSettings.OnAudioConfigurationChanged -= OnAudioDevice; }

        private static void OnAudioDevice(bool deviceChanged) { Debug.Log("[audio] " + Clock() + " sound output restarted" + (deviceChanged ? ": the device changed" : "")); }

        /// <summary>True while another app is fullscreen on our monitor: 2 fps and not on top (audio may read this).</summary>
        public bool Yielding { get; private set; }

        // anti-flicker guards (user 12-18: "the window keeps re-adjusting / flickering"): every window change that can
        // repeat on its own is debounced or rate-limited, counted, and logged with its reason
        private readonly Debounced _yieldState = new Debounced(3f, 0.4f); // slow to step back, quick to return
        private readonly RateLimit _topmostLimit = new RateLimit(3, 30f, 60f);
        private readonly RateLimit _reapplyLimit = new RateLimit(4, 20f, 60f, 10f); // the first pause is short: a dock or a wake-up, not a loop
        private int _yieldFlips;
        private string _topmostLeftTo;

        /// <summary>
        /// The window is mostly unfocused (10 fps): a click decision made once per 100 ms lags behind a quick hand —
        /// point at a hero and click, and the click went to the window behind. While the cursor is on something drawn,
        /// run at the focused rate (and two seconds after), so the game answers the pointer promptly.
        /// </summary>
        private void TickHoverFrameRate()
        {
            if (_focused || PixelHit.Current == null) return;
            int x, y;
            bool hit;
            if (!WindowTools.TryCursorClient(out x, out y) || !PixelHit.Current.TryHits(new Vector2(x, y), out hit) || !hit) return;
            bool was = Time.unscaledTime < _hoverUntil;
            _hoverUntil = Time.unscaledTime + 2f;
            if (!was) Application.targetFrameRate = WindowPlacement.FrameRate(true, WindowTools.IsMinimized(), Yielding);
        }

        private string _heldReapply; // a re-size refused by the rate limit or while minimized, waiting for that to end
        private const string HeldBack = " (held back earlier)";

        private void ApplyFramePolicy(float elapsed = 0f)
        {
            float now = Time.unscaledTime;
            bool mini = WindowTools.IsMinimized();
            if (_heldReapply != null && !mini && !_reapplyLimit.IsBlocked(now)) { string r = _heldReapply; _heldReapply = null; RequestReapply(r.EndsWith(HeldBack, StringComparison.Ordinal) ? r : r + HeldBack); }
            if (_yieldState.Update(WindowTools.OtherAppFullscreen(), now))
            {
                Yielding = _yieldState.Value;
                _yieldFlips++;
                // an always-on-top strip would sit over the fullscreen game: step back, come back afterwards
                if (AlwaysOnTop) { if (Yielding) WindowTools.StepBehindFullscreenApp(); else WindowTools.SetAlwaysOnTop(true); }
                Debug.Log("[window] " + Clock() + (Yielding ? " fullscreen app in front (" + WindowTools.LastFullscreenClass + "): yielding" : " fullscreen app gone (was " + WindowTools.LastFullscreenClass + ")"));
            }
            bool busy = Yielding; // (its 3 s hold must not keep the game at 2 fps once the player is back in it)
            Application.targetFrameRate = WindowPlacement.FrameRate(_focused || Time.unscaledTime < _hoverUntil, mini, busy && !_focused);
            // not before ApplyWindow has set it once (the focus event at startup ran this first: a false "re-applied", log 12-18)
            if (AlwaysOnTop && !busy && _windowPlaced && !_topmostLimit.IsBlocked(now))
            {
                bool back = WindowTools.EnsureTopmost();
                string front = WindowTools.TopmostLostTo;
                if (back)
                {
                    if (_topmostLimit.Allow(now)) Debug.Log("[window] " + Clock() + " always-on-top re-applied (in front: " + front + ")");
                    else Debug.LogWarning("[window] " + Clock() + " always-on-top keeps getting lost (in front: " + front + "): pausing the guard for 60 s");
                }
                // lost and left so, because what is in front is pinned on top itself: say so once per such window
                else if (front != null && front != _topmostLeftTo) Debug.Log("[window] " + Clock() + " not on top: " + front + " is in front and always on top itself");
                _topmostLeftTo = back ? null : front;
            }
            if (Transparent && !_transparentFailed && _windowPlaced) TransparentUi.Apply(true); // UI built since the last pass
            if (busy) _perfYield += elapsed; else if (mini) _perfMini += elapsed;
        }

        // ---- [perf] counters: CPU share of one core and frames since the last line
        private TimeSpan _perfCpu0;
        private int _perfFrames;
        private float _longestFrame; // since the last [perf] line
        private string _longestPhase;
        private float _perfYield, _perfMini;

        // P8: "the heap is 29 MB" cannot tell a leak from garbage not collected yet. The lowest reading (once a second) comes
        // right after a collection and is close to what is really kept: that one must stay level from line to line.
        private long _heapLow = long.MaxValue;
        private int _gcSeen, _gcAtPerf;

        private string HeapLine()
        {
            int gcs = GC.CollectionCount(0);
            string line = "lowest " + (_heapLow == long.MaxValue ? "?" : (_heapLow / (1024.0 * 1024.0)).ToString("0.0") + "MB") + ", " + (gcs - _gcAtPerf) + " collections, sprites "
                + SpriteFactory.Count + ", icons tracked " + UiKit.TrackedIcons;
            _heapLow = long.MaxValue;
            _gcAtPerf = gcs;
            return line;
        }

        private string PerfLine()
        {
            string cpu = "?";
            try
            {
                var now = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime;
                if (_perfCpu0 != TimeSpan.Zero) cpu = ((now - _perfCpu0).TotalSeconds / PerfLogEvery * 100.0).ToString("0.0") + "%";
                _perfCpu0 = now;
            }
            catch (Exception) { }
            string line = "cpu " + cpu + " of one core, " + (_perfFrames / PerfLogEvery).ToString("0.0") + " fps avg, yielded " +
                          _perfYield.ToString("0") + "s, minimized " + _perfMini.ToString("0") + "s, window: yield flips " + _yieldFlips +
                          ", topmost re-applied " + _topmostLimit.Total + ", re-applies " + _reapplyLimit.Total + " (+" + _reapplyLimit.Blocked +
                          " held back), click-through flips " + WindowTools.ClickThroughToggles +
                          ", ms per frame: this script " + PerFrame(_sumOwn) + ", others " + PerFrame(_sumOthers) + ", layout+drawing " + PerFrame(_sumDraw) +
                          ", pixel reads " + PixelHit.Reads + " (avg " + (PixelHit.ReadMsTotal / Math.Max(1, PixelHit.Reads)).ToString("0.00") + "ms, max " + PixelHit.ReadMsMax.ToString("0.0") + "ms), longest frame " + _longestFrame.ToString("0.0") + "s" + (_longestFrame > 3f && _longestPhase != null ? " in " + _longestPhase : "");
            _longestFrame = 0; PixelHit.Reads = 0; PixelHit.ReadMsTotal = PixelHit.ReadMsMax = 0;
            _sumOwn = _sumOthers = _sumDraw = 0;
            _perfFrames = 0; _perfYield = 0; _perfMini = 0; _yieldFlips = 0;
            _topmostLimit.ResetCounters(); _reapplyLimit.ResetCounters(); WindowTools.ClickThroughToggles = 0;
            return line;
        }
        private string PerFrame(double ms) { return (ms / Math.Max(1, _perfFrames)).ToString("0.0"); }
        private void OnApplicationQuit() { Watchdog.Stop(); SaveAll(true); }
    }
}
