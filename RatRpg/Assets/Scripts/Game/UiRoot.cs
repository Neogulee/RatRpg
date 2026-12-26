using System;
using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>Builds the whole interface: battlefield on the left, tabbed panel on the right.</summary>
    public sealed partial class UiRoot : MonoBehaviour
    {
        public static UiRoot Current { get; private set; }
        public GameRunner Runner { get; private set; }
        public Game Game { get { return Runner.Game; } }

        private Canvas _canvas;
        private CanvasScaler _scaler;
        /// <summary>Whole-UI pixel zoom (R2): 0 = auto (2x on 4K-tall monitors, else 1x), then 1x/2x/3x — integers only, so pixels stay crisp.</summary>
        public static readonly int[] UiScales = { 0, 1, 2, 3 };
        public int UiZoom
        {
            get
            {
                int z = UiScales[UiScaleIndex];
                if (z > 0) return z;
                return Screen.currentResolution.height >= 2000 ? 2 : 1;
            }
        }

        public int UiScaleIndex
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt("ui_scale", 0), 0, UiScales.Length - 1); }
            set { PlayerPrefs.SetInt("ui_scale", value); PlayerPrefs.Save(); ApplyUiScale(); if (Runner != null) Runner.ReapplyWindow(); } // the strip grows with the zoom (E)
        }

        /// <summary>"Fewer notifications": only first discoveries, migration, the ending, wall hints and legendaries.</summary>
        public static bool QuietToasts
        {
            get { return PlayerPrefs.GetInt("quiet_toasts", 0) == 1; }
            set { PlayerPrefs.SetInt("quiet_toasts", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Toasts that still show with <see cref="QuietToasts"/> on. Replies to the player's own clicks (cart, tradition) count too.</summary>
        public static bool IsImportant(GameEvent e)
        {
            switch (e.Type)
            {
                // first discoveries and one-time unlock tips
                case GameEventType.HeroUnlocked:
                case GameEventType.SkillUnlocked:
                case GameEventType.SkillReady:
                case GameEventType.NewSpecies:
                case GameEventType.BiomeEntered:
                case GameEventType.HatUnlocked:
                case GameEventType.AutoLevelUnlocked:
                case GameEventType.AutoMigrateUnlocked:
                case GameEventType.AutoSpendUnlocked:
                case GameEventType.PrestigeAvailable:
                case GameEventType.VillageAffordable:
                case GameEventType.TraditionAvailable:
                case GameEventType.CartAppeared:
                // migration, the ending, legendaries
                case GameEventType.Prestige:
                case GameEventType.Ending:
                case GameEventType.WorldEnd:
                case GameEventType.RelicFound:
                case GameEventType.ItemDropped:
                // answers to a click
                case GameEventType.CartClicked:
                case GameEventType.TraditionChosen:
                // the lost pup: rare, and worth a click
                case GameEventType.PupAppeared:
                case GameEventType.PupRescued:
                // a golden runaway caught: rare, and it paid
                case GameEventType.RareCaught:
                // a boss trophy: five in the whole first trip
                case GameEventType.TrophyGained:
                // a full stamp card: a new regulars' tier [cross:B1]
                case GameEventType.RegularTierUp:
                    return true;
                case GameEventType.NewZone:
                    return BiomeDef.Lap(e.A) >= 1 && (e.A - 1) % Balance.FinalZone == 0; // a new lap brings a new enemy trick
            }
            return false;
        }

        private void ApplyUiScale()
        {
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.scaleFactor = UiZoom;
            if (_overScaler != null)
            {
                _overScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                _overScaler.scaleFactor = OverScale;
            }
            UiKit.RefitFonts(); // sharp pixel-font sizes depend on the canvas scale
        }

        /// <summary>Screen px per canvas unit for whichever canvas holds the transform (for <see cref="UiKit.FitFont"/>).</summary>
        private float ScaleOf(Transform t)
        {
            for (; t != null; t = t.parent)
                if (_overCanvas != null && t == _overCanvas.transform) return _overScaler != null ? _overScaler.scaleFactor : OverScale;
            return _scaler != null && _scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize ? _scaler.scaleFactor : UiZoom;
        }

        // ---- text size (user 12-18): the menu window, tooltips and popups live on a canvas of their own whose scale is
        // UI zoom x text size, so their words render at the bigger size (sharp) instead of being stretched, and the
        // menu window grows with them (clamped to the screen). The strip and its world keep whole-pixel zooms.
        // small, normal, large, extra large. Picked so the pixel font lands on sharp sizes: body text (12) shows at 12 / 20 /
        // 24 / 30 px = Galmuri11 x1, Galmuri9 x2, Galmuri11 x2, Galmuri9 x3 (the user's "12-16-20-24, sharp sizes only":
        // 16 is not a sharp Galmuri size, 20 is the nearest). Art icons snap to whole screen pixels per art pixel.
        public static readonly float[] TextScales = { 1f, 5f / 3f, 2f, 2.5f };
        /// <summary>The text-size canvas root (menu window, tooltips, pop-ups) and its pop-up layer, for screens of the
        /// menu (B2) and roster (B3) streams that open windows of their own. Its units: screen px / <see cref="OverScale"/>.</summary>
        public RectTransform OverRoot { get { return _overRoot; } }
        public RectTransform PopupLayer { get { return _popupLayer; } }

        public int TextSizeIndex
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt("text_size", 1), 0, TextScales.Length - 1); }
            set { PlayerPrefs.SetInt("text_size", Mathf.Clamp(value, 0, TextScales.Length - 1)); PlayerPrefs.Save(); ApplyUiScale(); }
        }
        /// <summary>
        /// UI zoom x the chosen text size, stepped down while the menu at its smallest comfortable size (<see cref="MenuMinW"/>
        /// x <see cref="MenuMinH"/>) would not fit the window (the opaque fallback is a short window): never off the screen.
        /// </summary>
        public float OverScale
        {
            get
            {
                int i = TextSizeIndex;
                while (i > 0 && (TextScales[i] * UiZoom * MenuMinH > Screen.height || TextScales[i] * UiZoom * MenuMinW > Screen.width)) i--;
                return UiZoom * TextScales[i];
            }
        }
        public const float MenuMinW = 700f, MenuMinH = 322f;
        private Canvas _overCanvas;
        private CanvasScaler _overScaler;
        private RectTransform _overRoot;

        private RectTransform _root;
        private BattleView _battle;
        private PanelView _panel;
        private RectTransform _toastArea;
        private RectTransform _popupLayer;
        private readonly Queue<KeyValuePair<string, float>> _toastQueue = new Queue<KeyValuePair<string, float>>();
        private float _toastCooldown;
        private float _lastFailToast = -999f;
        private string _pendingHint;
        // "so close!" bundling: one per window; better tries inside it wait and only the best one is shown
        public const float CloserWindow = 45f;
        private float _lastCloserToast = -999f;
        private const float AutoSpentWindow = 60f; // housekeeping: one small line a minute at most, summing what it bought
        private float _lastAutoSpent = -999f;
        private int _autoBuilt, _autoLearned;
        private double _pendingCloser = -1; // best remaining fraction held back, -1 = none

        public void Init(GameRunner runner)
        {
            Runner = runner;
            Current = this;
            gameObject.AddComponent<RosterNotices>().Init(this); // B3 F2: burrow notices (new rat, notice board, full burrow) [cross:B1]
            // the platform sizes the strip from these (E-R1): logical height (popup air included) x UI zoom
            WindowTools.StripHeight = () => int.MaxValue; // the whole work area (user): transparent air above the strip where the menu window floats anywhere
            WindowTools.OpaqueStripHeight = () => 180 * UiZoom;
            // E13 full canvas: the platform places the world strip (length, edge, presets) with these sizes in screen px
            WindowTools.WorldHeight = () => Mathf.RoundToInt(BattleH * UiZoom);
            WindowTools.PresetWorldWidth = p => (p == WindowTools.SizePreset.Compact ? 1000 : 1280) * UiZoom;
            WindowTools.MenuHeight = () => Mathf.RoundToInt((MenuH + 8) * OverScale);
            Runner.WorldRectChanged += ApplyPanelLayout; // a dragged/resized strip: re-place the world this frame
            EnsureEventSystem();
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            var scaler = go.AddComponent<CanvasScaler>();
            _scaler = scaler;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 300);
            // Expand: the logical canvas is never smaller than 1280x300, so nothing overlaps in any window size
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            UiKit.CanvasScaleOf = ScaleOf;
            var over = new GameObject("MenuCanvas", typeof(RectTransform));
            over.transform.SetParent(transform, false);
            _overCanvas = over.AddComponent<Canvas>();
            _overCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overCanvas.pixelPerfect = true;
            _overCanvas.sortingOrder = 10; // over the strip
            _overScaler = over.AddComponent<CanvasScaler>();
            over.AddComponent<GraphicRaycaster>();
            ApplyUiScale();
            // the automatic zoom looks at the monitor's height only; whether it should follow Windows' own scaling is decided with this line from real machines (PLAT-20)
            Debug.Log("[ui] zoom " + UiZoom + "x (setting " + UiScales[UiScaleIndex] + "), monitor " + Screen.currentResolution.width + "x" + Screen.currentResolution.height + ", dpi " + Screen.dpi.ToString("0"));
            PanelOpen = false; // the game starts as the strip alone: a menu left open last time (or an automatic start with Windows) would cover the desktop (UI-34)
            Runner.OnEvent += HandleEvent;
            Build();
            UiKit.RefitFonts(); // labels built before their branch reached a canvas
            if (Game.S.PlayTime < 1) StartGuide(); // G5: a speech bubble pointing at the dock's party tab (not a toast about an old tab)
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            DontDestroyOnLoad(es);
            es.AddComponent<EventSystem>();
            // Input System package (Project Settings > Player > Active Input Handling = Input System).
            // The module assigns its default UI actions (point/click/scroll/navigate) in OnEnable.
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void Build()
        {
            bool clear = Transparent;
            _root = UiKit.Rect("Root", _canvas.transform);
            UiKit.Place(_root, 0, 0, 1, 1);
            UiKit.Image("Background", _root, clear ? new Color(0, 0, 0, 0) : UiKit.Bg).rectTransform.SetAsFirstSibling();
            UiKit.Place((RectTransform)_root.GetChild(0), 0, 0, 1, 1);

            var battleRt = UiKit.Rect("Battle", _root);
            _battleRt = battleRt;
            _battle = battleRt.gameObject.AddComponent<BattleView>();
            UiKit.OutlineText = clear; // only the battle's labels float over the desktop; panel and rail have their own backing
            _battle.Init(this);
            UiKit.OutlineText = false;
            _battle.ApplyTransparent(clear);

            // the dock building on the ground at the right end (R4: replaces the side rail and the corner window bar)
            var dockRt = UiKit.Rect("Dock", battleRt);
            _dock = dockRt.gameObject.AddComponent<Dock>();
            _dock.Init(this, _battle);
            dockRt.gameObject.AddComponent<LootChest>().Init(this, _battle); // B2: boss chest under the notice board (L1)
            _battle.DockReserve = () => _dock.Width;
            _battle.GoldAnchor = _dock.GoldAnchor;

            // the menu: a window of its own floating in the air above the strip (R4) — frame, title bar to drag, close ×
            _overRoot = UiKit.Rect("Over", _overCanvas.transform);
            UiKit.Place(_overRoot, 0, 0, 1, 1);
            _menuRt = UiKit.Rect("Menu", _overRoot);
            // C's wood-and-parchment kit (user's pick "A"): a wooden frame with brass nails, a plank for the title
            var frame = UiKit.Frame("Frame", _menuRt, "ui_frame", 1, MenuFrame, true);
            UiKit.Place(frame.rectTransform, 0, 0, 1, 1);
            var bar = UiKit.Frame("TitleBar", _menuRt, "ui_title", 1, MenuFrame, true);
            UiKit.Place(bar.rectTransform, 0, 1, 1, 1, 0, -TitleH, 0, 0);
            bar.gameObject.AddComponent<MenuDrag>().Ui = this;
            var title = UiKit.Text("Title", bar.transform, Loc.Get("menu_title"), 12, TextAnchor.MiddleLeft, UiKit.Hex("faf0dc")); // cream on wood (C)
            UiKit.Place(title.rectTransform, 0, 0, 1, 1, 8, 0, 30, 0);
            var fold = UiKit.Button("Fold", bar.transform, Loc.Get("mini_fold"), () => SetPanelOpen(false, -1), 13, new Color(0.62f, 0.3f, 0.24f));
            UiKit.PlaceAt(fold.GetComponent<RectTransform>(), 1, 0.5f, -3, 0, 22, TitleH - 4, 1, 0.5f);
            UiKit.Tooltip(fold, () => Loc.Get("menu_close_hint"));

            var panelRt = UiKit.Rect("Panel", _menuRt);
            UiKit.Place(panelRt, 0, 0, 1, 1, 7, 3, 7, TitleH); // inside the frame's wood border at the sides (the window is 8 wider); the bottom keeps the cards' height
            _panel = panelRt.gameObject.AddComponent<PanelView>();
            _panel.Init(this);

            _toastArea = UiKit.Rect("Toasts", battleRt);
            // toasts: small pills over the camp at the left, just above head height (R5: no bands at the top of the sky)
            UiKit.PlaceAt(_toastArea, 0, 0, 8, ToastY, ToastW, ToastH, 0, 0);
            var vl = _toastArea.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlHeight = true; vl.childControlWidth = true;
            vl.childForceExpandHeight = false; vl.childForceExpandWidth = false;
            vl.spacing = 2;

            // glance signals: a twinkle over the thing itself (B3; no edge rectangle since 12-18)
            var glowRt = UiKit.Rect("EdgeGlow", battleRt);
            UiKit.Place(glowRt, 0, 0, 1, 1);
            _glow = glowRt.gameObject.AddComponent<EdgeGlow>();
            _glow.Init(this);

            // hover help: one box in the battlefield's upper-right sky, right next to the panel's (or rail's) buttons
            _tipBox = UiKit.Frame("Tooltip", _overRoot, "ui_card", 1, UiKit.WithAlpha(UiKit.Panel, 0.96f)); // a parchment card (C)
            _tipBox.rectTransform.anchorMin = _tipBox.rectTransform.anchorMax = Vector2.zero;
            _tipBox.rectTransform.pivot = new Vector2(0.5f, 0);
            _tipText = UiKit.Text("T", _tipBox.transform, "", 11, TextAnchor.UpperLeft, _tipBox.sprite != null ? UiKit.InkText : UiKit.TextColor);
            UiKit.Place(_tipText.rectTransform, 0, 0, 1, 1, 7, 4, 7, 4);
            _tipBox.gameObject.SetActive(false);
            _tipSource = null;

            _popupLayer = UiKit.Rect("Popups", _overRoot);
            UiKit.Place(_popupLayer, 0, 0, 1, 1);
            ApplyPanelLayout();
        }

        /// <summary>Top centre of what a glance signal is about, in the battle strip's units (null = not on screen).</summary>
        public Vector2? CueAnchor(EdgeGlow.Reason r)
        {
            RectTransform t = null;
            switch (r)
            {
                case EdgeGlow.Reason.Cart: t = _battle.CartRect; break;
                case EdgeGlow.Reason.Pup: t = _battle.PupRect; break;
                case EdgeGlow.Reason.Wall: t = _battle.SignRect; break;
                case EdgeGlow.Reason.Migrate: t = _dock.MigrateRect; break;
            }
            if (t == null || !t.gameObject.activeInHierarchy) return null;
            var c = _corners;
            t.GetWorldCorners(c);
            float k = Mathf.Max(1, UiZoom); // the strip's canvas: screen px / UI zoom, and it sits at the window's bottom left
            return new Vector2((c[1].x + c[2].x) / 2 / k, c[1].y / k);
        }

        // ---- glance signals (B3)
        private EdgeGlow _glow;
        public EdgeGlow.Reason GlowReason { get { return _glow == null ? EdgeGlow.Reason.None : _glow.Current; } }

        /// <summary>
        /// Something worth a look began: "migrate" (a good moment to migrate), "cart", "wall" (stuck, hint shown), "ending".
        /// The platform may flash the taskbar button when the window is not focused (E5).
        /// </summary>
        public static event Action<string> AttentionWanted;
        public static void RaiseAttention(string what) { if (AttentionWanted != null) AttentionWanted(what); }

        // ---- transparent mode (B2): drawing side only; the window itself (alpha, click-through) is the platform's (E3)
        public static bool Transparent
        {
            get { return PlayerPrefs.GetInt("transparent_bg", 0) == 1; }
            private set { PlayerPrefs.SetInt("transparent_bg", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Switch the drawing to transparent mode and rebuild (labels get outlines at creation).</summary>
        public void SetTransparent(bool on)
        {
            if (on == Transparent) return;
            Transparent = on;
            Rebuild();
        }

        /// <summary>
        /// For click-through (E3): should the window take a click at this screen point (pixels, bottom-left origin)?
        /// Yes on a popup, the panel or rail, the battle header, a fighter or the cart; no on empty sky and ground.
        /// </summary>
        public bool IsInteractiveAt(Vector2 screenPos)
        {
            if (_popupLayer != null)
                for (int i = 0; i < _popupLayer.childCount; i++)
                {
                    var box = PopupBox(_popupLayer.GetChild(i));
                    if (box == null || RectTransformUtility.RectangleContainsScreenPoint(box, screenPos, null)) return true;
                }
            if (PanelOpen && RectTransformUtility.RectangleContainsScreenPoint(_menuRt, screenPos, null)) return true;
            if (_dock != null && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_dock.transform, screenPos, null)) return true;
            return _battle != null && _battle.HitsInteractive(screenPos);
        }

        // ---- the menu window (R4): never pushes or shrinks the battle; floats in the air above the strip
        /// <summary>Logical height of the battle strip at the bottom; the rest of the (screen-tall) window is see-through air.</summary>
        public const float BattleH = 300f;
        public const float MenuW = 868f, MenuH = 450f, TitleH = 22f; // the references' popup size (Tiny Pasture 860x450)
        private static readonly Color MenuFrame = new Color(0.36f, 0.24f, 0.16f, 1f); // burrow wood, readable on light and dark desktops
        private RectTransform _battleRt, _menuRt;
        private Dock _dock;
        private Vector2 _laidFor = new Vector2(-1, -1);
        private float _laidOver = -1;
        private WinRect _laidWorld;

        // The menu stands on the screen, not on the strip (user 12-26: moving the battle dragged the menu along). Its place
        // is settled when it opens, when the user drags it, and when the window or the text size changes; never because the
        // strip moved. The two may overlap: the menu is on top, and its own title bar and close button move it away.
        private Rect _menuAt;              // in the menu canvas's units, origin bottom-left
        private bool _menuPlaced;          // false while closed: the next opening finds a place
        private Vector3 _menuPlacedFor;    // canvas width, height and scale it was placed for
        private Vector2 _menuDrag;         // title bar's top-left in screen px, as far as the cursor asks (may be off the screen)

        /// <summary>The spot the user dragged the menu to: its top-left corner in screen px (kept between runs), or null.</summary>
        private static Vector2? MenuDropped
        {
            get
            {
                if (PlayerPrefs.GetInt("menu_dropped", 0) == 0) return null;
                return new Vector2(PlayerPrefs.GetInt("menu_left", 0), PlayerPrefs.GetInt("menu_top", 0));
            }
            set
            {
                PlayerPrefs.SetInt("menu_dropped", value.HasValue ? 1 : 0);
                if (value.HasValue) { PlayerPrefs.SetInt("menu_left", Mathf.RoundToInt(value.Value.x)); PlayerPrefs.SetInt("menu_top", Mathf.RoundToInt(value.Value.y)); }
                PlayerPrefs.Save();
            }
        }

        /// <summary>The title bar was pressed: a drag starts from where the menu is.</summary>
        public void BeginMenuDrag()
        {
            float k = Mathf.Max(0.01f, OverScale);
            _menuDrag = new Vector2(_menuAt.x * k, (_menuAt.y + _menuAt.height) * k);
        }

        /// <summary>The title bar was dragged by <paramref name="delta"/> screen pixels.</summary>
        public void DragMenu(Vector2 delta)
        {
            float k = Mathf.Max(0.01f, OverScale);
            _menuDrag += delta;
            _menuAt = MenuAt(_overRoot.rect.width, _overRoot.rect.height, _menuAt.width, _menuAt.height, _menuDrag.x / k, _menuDrag.y / k);
            MenuDropped = new Vector2(_menuAt.x * k, (_menuAt.y + _menuAt.height) * k);
            ApplyPanelLayout();
        }

        public static bool PanelOpen
        {
            get { return PlayerPrefs.GetInt("panel_open", 0) == 1; }
            private set { PlayerPrefs.SetInt("panel_open", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>The menu or a popup is open.</summary>
        public bool Busy { get { return PanelOpen || (_popupLayer != null && _popupLayer.childCount > 0); } }

        /// <summary>Open or fold the management panel; <paramref name="tab"/> &gt;= 0 also switches to that tab.</summary>
        public void SetPanelOpen(bool open, int tab)
        {
            PanelOpen = open;
            if (open) GuideDone(0);
            ApplyPanelLayout();
            if (open && tab >= 0) _panel.Select(tab);
        }

        private const float MenuGap = 8f, MenuEdge = 4f;

        /// <summary>
        /// Where a menu the user never moved opens, in its own canvas's units: just above the strip, or just below it when
        /// the strip hangs at the top or floats high; shorter rather than over the strip while it stays comfortable. Only
        /// when neither side has room does it open over the battle.
        /// </summary>
        public static Rect MenuHome(float W, float H, float strip0, float strip1)
        {
            float w = Mathf.Min(MenuW, W - 16), h = Mathf.Min(MenuH, H - 8);
            float above = H - strip1 - MenuGap - MenuEdge, below = strip0 - MenuGap - MenuEdge;
            float y = H - h - MenuEdge;
            if (above >= MenuMinH) { h = Mathf.Min(h, above); y = strip1 + MenuGap; }
            else if (below >= MenuMinH) { h = Mathf.Min(h, below); y = strip0 - MenuGap - h; }
            return MenuAt(W, H, w, h, (W - w) / 2, y + h);
        }

        /// <summary>A menu of this size with its top-left corner here, kept whole on the screen.</summary>
        public static Rect MenuAt(float W, float H, float w, float h, float left, float top)
        {
            return new Rect(Mathf.Clamp(left, MenuEdge, Mathf.Max(MenuEdge, W - w - MenuEdge)), Mathf.Clamp(top - h, MenuEdge, Mathf.Max(MenuEdge, H - h - MenuEdge)), w, h);
        }

        /// <summary>
        /// A dropped menu's height: what fits beside a strip docked at the screen's edge, wherever the strip is now, so the
        /// menu neither moves nor changes size with it.
        /// </summary>
        public static float MenuDroppedHeight(float H, float stripH)
        {
            float beside = H - stripH - MenuGap - MenuEdge;
            return Mathf.Min(Mathf.Min(MenuH, H - 8), beside >= MenuMinH ? beside : MenuH);
        }

        private void ApplyPanelLayout()
        {
            if (_root == null) return;
            bool open = PanelOpen;
            WindowDragHandle.Enabled = Runner != null && (Runner.Borderless || Runner.Transparent);
            var size = _root.rect.size;
            _laidFor = size;
            // E13: the battle is the platform's world rect inside the (full-canvas) window — length, edge and position are
            // the strip's, not the window's; opaque: the whole window. A short window: all of it.
            float wk = Mathf.Max(0.01f, _scaler.scaleFactor);
            var wr = Runner != null ? Runner.WorldRect : new WinRect(0, 0, Screen.width, Screen.height);
            if (Runner != null && Runner.FullCanvas && wr.W > 0 && wr.H > 0)
            {
                UiKit.Place(_battleRt, 0, 0, 0, 0);
                _battleRt.offsetMin = new Vector2(wr.X / wk, wr.Y / wk);
                _battleRt.offsetMax = new Vector2((wr.X + wr.W) / wk, (wr.Y + Mathf.Min(wr.H, BattleH * wk)) / wk);
            }
            else if (size.y <= BattleH + 20) UiKit.Place(_battleRt, 0, 0, 1, 1);
            else UiKit.Place(_battleRt, 0, 0, 1, 0, 0, 0, 0, -BattleH);
            _laidWorld = wr;
            // the menu lives on the text-size canvas: its units are screen px / (UI zoom x text size)
            float W = _overRoot.rect.width, H = _overRoot.rect.height;
            float battleTop = (_battleRt.offsetMax.y > 0 && Runner != null && Runner.FullCanvas ? _battleRt.offsetMax.y : Mathf.Min(size.y, BattleH)) * UiZoom / OverScale;
            bool full = Runner != null && Runner.FullCanvas && _battleRt.offsetMax.y > 0;
            float strip0 = full ? _battleRt.offsetMin.y * UiZoom / OverScale : 0f;
            var fits = new Vector3(W, H, OverScale);
            if (!_menuPlaced || !fits.Equals(_menuPlacedFor))
            {
                var at = MenuDropped;
                _menuAt = at.HasValue
                    ? MenuAt(W, H, Mathf.Min(MenuW, W - 16), MenuDroppedHeight(H, battleTop - strip0), at.Value.x / OverScale, at.Value.y / OverScale)
                    : MenuHome(W, H, strip0, battleTop);
                _menuPlacedFor = fits;
            }
            _menuPlaced = open;
            UiKit.PlaceAt(_menuRt, 0, 0, _menuAt.x, _menuAt.y, _menuAt.width, _menuAt.height, 0, 0);
            _menuRt.gameObject.SetActive(open);
            _laidOver = _overRoot.rect.width;
        }

        /// <summary>Re-lay out after the frame or the panel changes (settings).</summary>
        public void RefreshWindowChrome() { ApplyPanelLayout(); }

        private string _goldShown;
        private float _goldAt = -1f;
        /// <summary>
        /// The gold in words, one snapshot every 0.2 s for whoever shows it. The dock and the menu each read it at their own
        /// moment, and auto-training spends everything once a second: a screenshot caught 144ab on one and 23.2ab on the other.
        /// </summary>
        public string GoldShown
        {
            get
            {
                if (_goldShown == null || Time.unscaledTime - _goldAt >= 0.2f || Time.unscaledTime < _goldAt) { _goldAt = Time.unscaledTime; _goldShown = NumberFormat.Short(Game.S.Gold); }
                return _goldShown;
            }
        }

        public void AskClose()
        {
            ShowPopup(Loc.Get("win_close_title"), Loc.Get("win_close_body"), Loc.Get("win_close_yes"), WindowTools.Close, Loc.Get("cancel"), null, true);
        }

        private Image _tipBox;
        private Text _tipText;
        private TooltipSource _tipSource;
        private float _tipRefresh;
        public const float TipWidth = 360f;

        /// <summary>Rendered line count: explicit breaks plus wrapping (wide glyphs ~11px, narrow ~6px at size 11).</summary>
        public static int TipLines(string text, float size = 11f, float width = TipWidth)
        {
            float inner = width - 16;
            int lines = 0;
            foreach (var raw in System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", "").Split('\n'))
            {
                float w = 0;
                foreach (char ch in raw) w += ch >= 0x1100 ? size : size * 0.6f; // Galmuri: wide = 1 em, narrow ~0.6 em
                lines += Math.Max(1, (int)Math.Ceiling(w / inner));
            }
            return lines;
        }

        /// <summary>Estimated width of the longest line (same glyph widths as <see cref="TipLines"/>).</summary>
        public static float TipTextWidth(string text, float size = 11f)
        {
            float best = 0;
            foreach (var raw in System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", "").Split('\n'))
            {
                float w = 0;
                foreach (char ch in raw) w += ch >= 0x1100 ? size : size * 0.6f;
                if (w > best) best = w;
            }
            return best;
        }

        public void ShowTip(TooltipSource src) { _tipSource = src; _tipRefresh = 0; UpdateTip(); }
        public void HideTip(TooltipSource src) { if (_tipSource != src) return; _tipSource = null; if (_tipBox != null) _tipBox.gameObject.SetActive(false); }

        private void UpdateTip()
        {
            if (_tipBox == null) return;
            string text = _tipSource != null && _tipSource.Text != null ? _tipSource.Text() : null;
            if (string.IsNullOrEmpty(text)) { _tipBox.gameObject.SetActive(false); return; }
            UiKit.SetText(_tipText, _tipBox.sprite != null ? UiKit.OnParchment(text) : text);
            float fs = _tipText.fontSize; // the pixel font may have picked a sharp size near 11
            float W = _overRoot.rect.width, H = _overRoot.rect.height;
            float width = Math.Min(Math.Min(TipWidth, Mathf.Max(240f, W * 0.35f)), TipTextWidth(text, fs) + 18); // a one-word tip gets a small box, the largest text no half-screen one
            int lines = TipLines(text, fs, width);
            float h = lines * fs * 1.25f + 9;
            _tipBox.rectTransform.sizeDelta = new Vector2(width, h);
            var target = (RectTransform)_tipSource.transform;
            var at = TipSpot(OverRect(target), OverRect(TipCard(target)), width, h, W, H);
            _tipBox.rectTransform.anchoredPosition = new Vector2(at.x + width / 2, at.y);
            _tipBox.transform.SetAsLastSibling();
            _popupLayer.SetAsLastSibling(); // popups stay above the tip
            if (!_tipBox.gameObject.activeSelf) _tipBox.gameObject.SetActive(true);
        }

        /// <summary>A rectangle in the menu canvas's units (screen px / (UI zoom x text size)).</summary>
        private Rect OverRect(RectTransform rt)
        {
            rt.GetWorldCorners(_corners);
            float k = Mathf.Max(0.01f, OverScale);
            return new Rect(_corners[0].x / k, _corners[0].y / k, (_corners[2].x - _corners[0].x) / k, (_corners[2].y - _corners[0].y) / k);
        }

        /// <summary>The menu card or row this button belongs to: the smallest panel drawn around it (itself when it has none).</summary>
        private RectTransform TipCard(RectTransform target)
        {
            RectTransform card = null;
            var t = target.parent as RectTransform;
            for (; t != null && t != _menuRt; t = t.parent as RectTransform)
            {
                if (card != null) continue;
                var im = t.GetComponent<Image>();
                if (im != null && im.enabled && im.color.a >= 0.1f) card = t;
            }
            if (t == null || card == null) return target; // not in the menu, or nothing drawn around it
            Rect menu = OverRect(_menuRt), r = OverRect(card);
            return r.width * r.height < menu.width * menu.height * 0.5f ? card : target; // the page itself is no card
        }

        /// <summary>
        /// Where a tip of this size goes (bottom-left corner): beside what is hovered without covering the card it belongs to
        /// (UI-39: a level-up button's tip hid the portrait, name and stats it speaks of). The nearest of above, below, right
        /// and left of the card; where the screen has room on no side, above the button as before (or below it).
        /// </summary>
        public static Vector2 TipSpot(Rect target, Rect card, float w, float h, float W, float H)
        {
            const float gap = 6f, edge = 4f;
            float x = Mathf.Clamp(target.x + (target.width - w) / 2, edge, Mathf.Max(edge, W - w - edge));
            float y = Mathf.Clamp(target.y + target.height - h, edge, Mathf.Max(edge, H - h - edge));
            float cx = target.x + target.width / 2, cy = target.y + target.height / 2;
            var best = Vector2.zero;
            float dist = float.MaxValue;
            for (int side = 0; side < 4; side++)
            {
                var p = side == 0 ? new Vector2(x, card.y + card.height + gap) : side == 1 ? new Vector2(x, card.y - gap - h)
                    : side == 2 ? new Vector2(card.x + card.width + gap, y) : new Vector2(card.x - gap - w, y);
                if (p.x < edge || p.x + w > W - edge + 0.5f || p.y < 2 || p.y + h > H - 2) continue;
                float dx = Mathf.Max(0, Mathf.Max(p.x - cx, cx - p.x - w)), dy = Mathf.Max(0, Mathf.Max(p.y - cy, cy - p.y - h));
                float d = Mathf.Max(dx, dy) + (side < 2 ? 0f : 20f); // a tie goes to above and below
                if (d < dist - 0.5f) { dist = d; best = p; }
            }
            if (dist < float.MaxValue) return best;
            float top = target.y + target.height + gap;
            return new Vector2(x, top + h <= H - 2 ? top : Mathf.Max(2, target.y - gap - h));
        }

        public void Rebuild()
        {
            Destroy(_root.gameObject);
            Destroy(_overRoot.gameObject);
            _toastQueue.Clear();
            _pendingCloser = -1;
            Build();
        }

        private void Update()
        {
            _toastCooldown -= Time.unscaledDeltaTime;
            if (_overScaler != null && Mathf.Abs(_overScaler.scaleFactor - OverScale) > 0.001f) ApplyUiScale(); // window resized: the text size may step
            if (_root != null && (_root.rect.width != _laidFor.x || _root.rect.height != _laidFor.y || _overRoot.rect.width != _laidOver)) ApplyPanelLayout(); // window resized or text size changed
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && _popupLayer != null && _popupLayer.childCount > 0)
            {
                // the topmost popup hears the keys (UI-23): Esc says no (or closes one that only informs), Enter says OK
                var keys = _popupLayer.GetChild(_popupLayer.childCount - 1).GetComponent<PopupKeys>();
                if (keys != null && kb.escapeKey.wasPressedThisFrame) keys.Press(keys.No ?? keys.Ok);
                else if (keys != null && keys.EnterIsOk && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) keys.Press(keys.Ok);
            }
            else if (PanelOpen && kb != null && kb.escapeKey.wasPressedThisFrame) SetPanelOpen(false, -1);
            if (_tipSource != null)
            {
                if (!_tipSource.gameObject.activeInHierarchy) HideTip(_tipSource);
                else if ((_tipRefresh -= Time.unscaledDeltaTime) <= 0) { _tipRefresh = 0.25f; UpdateTip(); } // costs and shortfalls move
            }
            if (_pendingCloser >= 0 && Time.unscaledTime - _lastCloserToast >= CloserWindow)
            {
                if (!QuietToasts) Toast(CloserText(_pendingCloser));
                _lastCloserToast = Time.unscaledTime;
                _pendingCloser = -1;
            }
            FlushBatches();
            PlaceToasts();
            UpdateGuide();
            UpdateHitMask(); // the see-through window's click silhouette (E-R2)
            if (_toastQueue.Count > 0 && _toastCooldown <= 0 && ToastSlotFree(ToastRowsOf(_toastQueue.Peek().Key)))
            {
                var tq = _toastQueue.Dequeue();
                ShowToastNow(tq.Key, tq.Value);
                _toastCooldown = 0.35f;
            }
        }

        /// <summary>"Achievement: title · condition", or just the title when the whole line would not fit the toast column.</summary>
        public static string AchievementToast(string id)
        {
            string full = Loc.F("achievement", Loc.AchievementFull(id));
            return RoughWidth(full, 11) <= 380 ? full : Loc.F("achievement", Loc.AchievementName(id));
        }

        /// <summary>A rough pixel width of one line (Hangul/CJK about a full em, the rest a bit over half).</summary>
        public static float RoughWidth(string s, int size)
        {
            float w = 0;
            foreach (char c in System.Text.RegularExpressions.Regex.Replace(s ?? "", "<[^>]+>", "")) w += c >= 0x1100 ? size * 0.95f : size * 0.6f;
            return w;
        }

        public void Toast(string text, float life = 3.2f)
        {
            if (_toastQueue.Count > 6) _toastQueue.Dequeue();
            _toastQueue.Enqueue(new KeyValuePair<string, float>(text, life));
        }

        /// <summary>Shortest time a toast stays up before a newer one may push it off (12-25).</summary>
        public const float ToastMinRead = 1.6f;

        /// <summary>
        /// Three toasts fit. In a burst (a chest opening right after a catch: four or five lines in two seconds) the oldest
        /// used to be pushed off after ~1 s, before it could be read; now the next one waits until the oldest has had its time.
        /// </summary>
        private bool ToastSlotFree(int rows)
        {
            if (_toastArea == null) return true;
            int leave = ToastsToDrop(rows);
            for (int i = 0; i < leave; i++) { var f = _toastArea.GetChild(i).GetComponent<Fader>(); if (f != null && f.Age < ToastMinRead) return false; }
            return true;
        }

        /// <summary>How many of the oldest notices must go so that one of this many rows fits.</summary>
        private int ToastsToDrop(int rows)
        {
            int used = 0, n = _toastArea.childCount, drop = 0;
            for (int i = 0; i < n; i++) used += RowsAt(i);
            while (drop < n && used + rows > _toastRows) used -= RowsAt(drop++);
            return drop;
        }

        private int RowsAt(int i) { var f = _toastArea.GetChild(i).GetComponent<Fader>(); return f != null ? f.Rows : 1; }

        /// <summary>A notice wider than the column goes on in a second line (UI-27: a dozen of them ran out of their pill).</summary>
        private static int ToastRowsOf(string text) { return TipTextWidth(text, 12f) > ToastW - 20f ? 2 : 1; }

        private const float ToastY = 150f, ToastW = 440f, ToastH = 110f, ToastRow = 27f;
        private int _toastRows = 3;

        /// <summary>
        /// The notices' column sits over the camp. On a strip too narrow for that it reaches the party, so it moves up over
        /// the heads, the skill icons and their bubble (and shows two rows where three do not fit).
        /// </summary>
        private void PlaceToasts()
        {
            if (_toastArea == null || _battle == null) return;
            float y = ToastY, room = ToastH;
            if (8 + ToastW > _battle.PartyLeft)
            {
                float top = ((RectTransform)_battle.transform).rect.height - 4f;
                room = Mathf.Clamp(top - _battle.HeadroomTop, ToastRow, ToastH);
                y = top - ToastH; // pills hang from the column's top
            }
            _toastRows = Mathf.Clamp((int)(room / ToastRow), 1, 3);
            if (_toastArea.anchoredPosition.y != y) _toastArea.anchoredPosition = new Vector2(8, y);
        }

        private void ShowToastNow(string text, float life)
        {
            int rows = ToastRowsOf(text);
            for (int i = ToastsToDrop(rows) - 1; i >= 0; i--) Destroy(_toastArea.GetChild(i).gameObject);
            // G5: a parchment speech pill (C's ui_bubble, 9-slice at 2 units per art pixel) instead of a dark band
            var bg = UiKit.Frame("Toast", _toastArea, "ui_bubble", 2, UiKit.WithAlpha(UiKit.Bg, 0.85f));
            bool parchment = bg.sprite != null;
            var fit = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            fit.padding = new RectOffset(10, 10, 5, 6);
            fit.childControlWidth = true; fit.childControlHeight = true;
            // both default to true, which makes the pill "flexible": Unity then stretched one lone pill over the whole
            // 440x110 column (three pills shrank it back) — the big empty box of the 12-25 screenshot
            fit.childForceExpandWidth = false; fit.childForceExpandHeight = false;
            // no ContentSizeFitter here: the parent VerticalLayoutGroup already sizes us from our preferred size
            var t = UiKit.Text("T", bg.transform, parchment ? UiKit.OnParchment(text) : text, 11, TextAnchor.MiddleLeft, parchment ? UiKit.InkText : UiKit.TextColor);
            t.horizontalOverflow = rows > 1 ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow; // short ones never break at a pixel's rounding
            if (rows > 1) t.gameObject.AddComponent<LayoutElement>().preferredWidth = ToastW - 20f; // the whole column, whatever the words measure
            var fade = bg.gameObject.AddComponent<Fader>();
            fade.Life = rows > 1 ? Mathf.Max(life, 5f) : life;
            fade.Rows = rows;
        }

        /// <summary>The visible box of a <see cref="ShowPopup"/> popup in see-through mode; null = this layer takes the whole window.</summary>
        private static RectTransform PopupBox(Transform popup)
        {
            if (!Transparent || popup.gameObject.name != "Popup") return null;
            for (int i = 0; i < popup.childCount; i++) if (popup.GetChild(i).gameObject.name == "Box") return popup.GetChild(i) as RectTransform;
            return null;
        }

        /// <param name="enterIsOk">Enter presses OK too. Left out: only where there is nothing to decide (one button) — a stray
        /// Enter must not reset a save, send a rat away or migrate.</param>
        public void ShowPopup(string title, string body, string okLabel, Action onOk, string cancelLabel, Action onCancel, bool? enterIsOk = null)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); // or Enter would also press the button that opened this
            // The veil swallows the game's own clicks. In see-through mode it is invisible: the window is the whole screen then,
            // and darkening the desktop (and taking its clicks) until OK is pressed is not ours to do (12-25). Only the menu dims.
            var shade = UiKit.Image("Popup", _popupLayer, new Color(0, 0, 0, Transparent ? 0f : 0.55f), true);
            UiKit.Place(shade.rectTransform, 0, 0, 1, 1);
            if (Transparent && PanelOpen)
            {
                var dim = UiKit.Image("Dim", shade.transform, new Color(0, 0, 0, 0.45f));
                UiKit.PlaceAt(dim.rectTransform, 0, 0, _menuRt.anchoredPosition.x, _menuRt.anchoredPosition.y, _menuRt.sizeDelta.x, _menuRt.sizeDelta.y, 0, 0);
            }
            var box = UiKit.Frame("Box", shade.transform, "ui_frame", 2, UiKit.Panel, true); // wood and parchment (C)
            bool parchment = box.sprite != null;
            UiKit.PlaceAt(box.rectTransform, 0.5f, 0.5f, 0, 0, 520, 230 + 20 * Mathf.Max(0, body.Split('\n').Length - 6));
            var tt = UiKit.Text("Title", box.transform, title, 18, TextAnchor.UpperCenter, parchment ? UiKit.Hex("7a3b12") : UiKit.Accent);
            UiKit.Place(tt.rectTransform, 0, 1, 1, 1, 20, -44, 20, 14);
            var bt = UiKit.Text("Body", box.transform, parchment ? UiKit.OnParchment(body) : body, 14, TextAnchor.UpperCenter, parchment ? UiKit.InkText : UiKit.TextColor);
            UiKit.Place(bt.rectTransform, 0, 0, 1, 1, 22, 54, 22, 46);
            Action close = () => Destroy(shade.gameObject);
            bool two = cancelLabel != null;
            Action yes = () => { close(); if (onOk != null) Runner.Act(onOk); }, no = () => { close(); if (onCancel != null) onCancel(); };
            var keys = shade.gameObject.AddComponent<PopupKeys>();
            keys.Ok = yes; keys.No = two ? no : null; keys.EnterIsOk = enterIsOk ?? !two;
            var ok = UiKit.Button("Ok", box.transform, okLabel, yes, 14, UiKit.Hex("6a8f4e"));
            UiKit.PlaceAt(ok.GetComponent<RectTransform>(), 0.5f, 0, two ? 70 : 0, 24, 120, 30);
            if (two)
            {
                var cancel = UiKit.Button("Cancel", box.transform, cancelLabel, no, 14);
                UiKit.PlaceAt(cancel.GetComponent<RectTransform>(), 0.5f, 0, -70, 24, 120, 30);
            }
        }

        private void HandleEvent(GameEvent e)
        {
            if (_battle != null) _battle.OnGameEvent(e);
            string msg = ToastFor(e); // always run: it keeps the failure throttle and queues wall hints
            if (msg != null && QuietToasts && !IsImportant(e)) msg = null;
            if (msg != null && Batch(e, msg)) msg = null; // G5: same-kind toasts of the same moment become one
            bool tip = e.Type == GameEventType.AutoMigrateUnlocked || e.Type == GameEventType.AutoSpendUnlocked || e.Type == GameEventType.TraditionAvailable || e.Type == GameEventType.BiomeEntered || e.Type == GameEventType.AutoLevelUnlocked || e.Type == GameEventType.PrestigeAvailable || e.Type == GameEventType.VillageAffordable;
            if (msg != null) Toast(msg, tip ? 8f : 3.2f);
            if (_pendingHint != null) { Toast(UiKit.Rich(_pendingHint, UiKit.Accent), 8f); _pendingHint = null; if (_glow != null) _glow.PulseWall(); } // a separate line: toasts are one line high
            Sfx.OnGameEvent(e);
            Music.OnGameEvent(e, Game);
            if (e.Type == GameEventType.Ending) RaiseAttention("ending");
            if (e.Type == GameEventType.Ending)
            {
                // G3: the scene on the strip first (the owl falls, the party cheers, stars and fireworks), then the popup
                System.Action popup = () => ShowPopup(Loc.Get("ending_title"), Loc.F("ending_body", NumberFormat.Duration(Game.S.EndingPlayTime)), Loc.Get("ok"), null, null, null);
                if (_battle != null && _battle.gameObject.activeInHierarchy) _battle.PlayEnding(popup);
                else popup();
            }
            if (_panel != null) _panel.OnGameEvent(e);
        }

        /// <summary>"Welcome back" text from the offline report: at most seven lines so the popup never overflows.</summary>
        public static string OfflineSummary(Game g, OfflineReport r)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(Loc.F("offline_body", NumberFormat.Duration(r.Requested), NumberFormat.Short(r.Gold), NumberFormat.Short(Math.Max(0, r.Ore)),
                NumberFormat.Short(r.Kills), RatRpg.Core.Game.ZoneOf(g.S.BestStageEver)));
            var progress = new List<string>();
            if (r.LevelsGained > 0) progress.Add(Loc.F("offline_levels", r.LevelsGained));
            if (r.NewZones > 0) progress.Add(UiKit.Rich(Loc.F("offline_newzones", r.NewZones), UiKit.Good));
            if (progress.Count > 0) sb.Append('\n').Append(string.Join("  ·  ", progress));
            if (r.Migrations > 0)
                sb.Append('\n').Append(UiKit.Rich(Loc.F("offline_migrated", r.Migrations, NumberFormat.Short(r.MigrationGain), NumberFormat.Short(r.Acorns), r.ZoneAfter), UiKit.Accent));
            if (r.AutoBuildings + r.AutoTalents > 0) sb.Append('\n').Append(Loc.F("auto_spent", r.AutoBuildings, r.AutoTalents));
            var finds = new List<string>();
            if (r.Legendaries > 0) finds.Add(UiKit.Rich(Loc.F("offline_legends", r.Legendaries), UiKit.RarityColors[4]));
            if (r.Relics > 0) finds.Add(UiKit.Rich(Loc.F("offline_relics", NumberFormat.Short(r.Relics)), UiKit.RarityColors[4]));
            if (finds.Count > 0) sb.Append('\n').Append(string.Join("  ·  ", finds));
            if (r.Capped) sb.Append('\n').Append(UiKit.Rich(Loc.F("offline_capped", (r.CapSeconds / 3600).ToString("0")), UiKit.TextDim));
            return sb.ToString();
        }

        /// <summary>The most useful thing to do at a wall, in order: migrate, use a skill, buy a talent/building, else just wait.</summary>
        private string WallHint()
        {
            var g = Game;
            if (AutoPlayer.ShouldPrestige(g, g.SecondsSinceProgress) || (g.CanPrestige() && g.SecondsSinceProgress > 600)) return Loc.Get("hint_migrate");
            if (g.SkillReady(0)) return Loc.Get("hint_rally");
            if (!g.AutoTalentsOn) for (int i = 0; i < Enums.TalentCount; i++) if (g.CanBuyTalent((TalentType)i)) return Loc.Get("hint_talent");
            if (!g.AutoBuildOn) for (int b = 0; b < Enums.BuildingCount; b++) if (g.S.Ore >= RatRpg.Core.Game.BuildingCost(g.S.Buildings[b])) return Loc.Get("hint_village");
            return Loc.Get("hint_wait");
        }

        private static string CloserText(double remaining) { return UiKit.Rich(Loc.F("wall_closer", NumberFormat.Pct(remaining)), UiKit.Good); }

        private string ToastFor(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.HeroHired: return e.V >= 1 ? Loc.F("hero_joined", Loc.HeroName((HeroClass)e.A)) : null;
                case GameEventType.HeroUnlocked: return Loc.F("hero_available", Loc.HeroName((HeroClass)e.A));
                case GameEventType.HeroMilestone: return e.S == "first" && Game.AwakeningIsNews((int)e.V) ? Loc.F("milestone", Loc.HeroName((HeroClass)e.A), (int)e.V) : null; // re-climbing after a migration is routine (12-25: 55% of all toasts were this)
                case GameEventType.SkillUnlocked: return Loc.F("skill_unlocked", Loc.HeroName((HeroClass)e.A));
                case GameEventType.SkillReady:
                    if (e.V >= 2) return UiKit.Rich(Loc.Get("auto_skill_unlocked"), UiKit.Accent);
                    return e.V >= 1 ? UiKit.Rich(Loc.F("skill_unlocked_icon", Loc.Get("skill_" + e.A)), UiKit.Accent) : null;
                case GameEventType.SkillUsed: return null; // said by a small bubble over the skill's own icon (BattleView.ShowSkill)
                case GameEventType.NewZone:
                    if (e.V >= 1 && BiomeDef.Lap(e.A) >= 1 && (e.A - 1) % Balance.FinalZone == 0)
                        return UiKit.Rich(Loc.Get("lap_tip_" + Math.Min(4, BiomeDef.Lap(e.A))), UiKit.Accent); // a new lap: new enemy trick
                    return e.V >= 1 ? Loc.F("new_zone", Loc.BiomeTitle(e.A) + " " + e.A) : null; // re-climbs after migrating are routine
                case GameEventType.BossKilled:
                    if (RatRpg.Core.Game.ZoneOf(e.A) == Balance.FinalZone && Math.Abs(Game.S.EndingPlayTime - e.Time) < 1) return null; // the ending popup says it
                    return e.V >= 1 ? Loc.F("boss_down", Loc.EnemyName(e.S)) : null; // re-kills on the climb back are routine
                case GameEventType.WallCloser:
                    _lastFailToast = Time.unscaledTime; // replaces the plain failure message
                    if (Time.unscaledTime - _lastCloserToast < CloserWindow)
                    {
                        // each event is a new best, so the latest held one is the best of the window
                        _pendingCloser = _pendingCloser < 0 ? e.V : Math.Min(_pendingCloser, e.V);
                        return null;
                    }
                    _lastCloserToast = Time.unscaledTime;
                    _pendingCloser = -1;
                    return CloserText(e.V);
                case GameEventType.NewMaxStage:
                    _pendingCloser = -1; // the wall fell: a late "so close" would be stale
                    return null;
                case GameEventType.BossFailed:
                case GameEventType.PartyWiped:
                    // a wall should be noticed, not nagged about
                    if (Time.unscaledTime - _lastFailToast < 45f) return null;
                    _lastFailToast = Time.unscaledTime;
                    {
                        if (Game.S.FailStreak >= 3) _pendingHint = WallHint(); // stuck for a while: say what actually helps
                        if (e.Type == GameEventType.BossFailed && e.V > 0) return Loc.F("boss_failed_left", NumberFormat.Pct(e.V)); // how close it was (12-25)
                        return Loc.Get(e.Type == GameEventType.BossFailed ? "boss_failed" : "wiped");
                    }
                case GameEventType.Achievement: return AchievementToast(e.S); // "title · condition" (C), title alone when that is too long for one pill
                case GameEventType.Prestige:
                {
                    _pendingCloser = -1;
                    // the acorn count is abstract; say how much stronger the brigade just got
                    double held = Game.S.Acorns + Game.AcornsSpentAtMigration; // before auto-talents took their share
                    double after = RatRpg.Core.Game.AcornDamageMult(held), before = RatRpg.Core.Game.AcornDamageMult(held - e.V);
                    return Loc.F("migrated", NumberFormat.Short(e.V)) + "  " + Loc.F("migrated_gain", NumberFormat.Short(after / before));
                }
                case GameEventType.CartAppeared: return e.A <= 3 ? Loc.Get("cart_hint") : null; // teach it, then stop nagging
                case GameEventType.BiomeEntered:
                    if (e.V < 1) return null; // only the first time: the tip is old news on later runs
                    {
                        // the last lap: each biome echoes one earlier trick on top (A); replaces the first-lap tip
                        var echo = BiomeDef.LapEchoTrait(e.A);
                        if (echo != EnemyTrait.None && Loc.Has("lap_echo_" + (int)echo))
                            return UiKit.Rich(Loc.F("lap_echo_" + (int)echo, Loc.Get("biome_" + BiomeDef.ForZone(e.A).Key)), UiKit.Accent);
                    }
                    return Loc.Has("biome_tip_" + e.S) ? UiKit.Rich(Loc.Get("biome_tip_" + e.S), UiKit.Accent) : null;
                case GameEventType.WorldEnd: return UiKit.Rich(Loc.Get("world_end"), UiKit.Accent);
                case GameEventType.RelicFound: return UiKit.Rich(Loc.F("relic_found", (int)e.V, NumberFormat.Short(Game.RelicPower)), UiKit.RarityColors[4]);
                case GameEventType.AutoMigrateUnlocked: return UiKit.Rich(Loc.Get("auto_migrate_unlocked_on"), UiKit.Accent); // now switches itself on (A)
                case GameEventType.AutoSpendUnlocked: return UiKit.Rich(Loc.Get(e.V >= 1 ? "auto_spend_offer" : "auto_spend_unlocked"), UiKit.Accent);
                case GameEventType.AutoSpent:
                    _autoBuilt += e.A; _autoLearned += (int)e.V;
                    if (Time.unscaledTime - _lastAutoSpent < AutoSpentWindow) return null; // counted in the next line
                    _lastAutoSpent = Time.unscaledTime;
                    {
                        string line = Loc.F("auto_spent", _autoBuilt, _autoLearned);
                        _autoBuilt = _autoLearned = 0;
                        return UiKit.Rich(line, UiKit.TextDim);
                    }
                case GameEventType.PupAppeared: return UiKit.Rich(Loc.Get("pup_appeared"), UiKit.Accent);
                case GameEventType.RareAppeared: return UiKit.Rich(Loc.F("rare_appeared", Loc.EnemyName(e.S)), UiKit.Accent);
                case GameEventType.RareCaught: return UiKit.Rich(Loc.F("rare_caught", Loc.EnemyName(e.S), NumberFormat.Short(e.V), (int)Balance.RareChestKeys), UiKit.Good);
                case GameEventType.RareEscaped: return Loc.F("rare_escaped", Loc.EnemyName(e.S));
                case GameEventType.OrderDone:
                    double paid; var order = Order.FromEvent(e.S, out paid);
                    return order == null ? null : UiKit.Rich(Loc.F("order_done", order.Text(), order.PayText(paid)), UiKit.Good);
                case GameEventType.RegularTierUp:
                    return UiKit.Rich(Loc.F("regular_tier", e.A, OrderCard.Pct(e.A)) + (e.V >= 1 ? "  " + Loc.Get("regular_guest") : ""), UiKit.Accent);
                case GameEventType.PupRescued: return UiKit.Rich(Loc.F("pup_rescued", NumberFormat.Short(e.V)), UiKit.Good);
                case GameEventType.PupMissed: return UiKit.Rich(Loc.Get("pup_missed"), UiKit.TextDim);
                case GameEventType.TraditionAvailable: return UiKit.Rich(Loc.Get("trad_available"), UiKit.Accent);
                case GameEventType.TraditionChosen: return Loc.F("trad_chosen", Loc.Get("trad_" + e.A + "_" + (int)e.V));
                case GameEventType.HatUnlocked: return UiKit.Rich(Loc.F("hat_unlocked", Loc.Get("hat_" + e.S)), UiKit.Accent);
                case GameEventType.NewSpecies: return Loc.F("new_species", Loc.EnemyName(e.S));
                case GameEventType.BossEnraged: return UiKit.Rich(Loc.F("boss_enraged", Loc.EnemyName(e.S)), UiKit.BadText);
                case GameEventType.BossSummoned: return e.V >= 1 ? null : Loc.F("boss_summoned", Loc.EnemyName(e.S)); // a calling boss: only its first call
                case GameEventType.TrophyGained:
                    return UiKit.Rich(Loc.F("trophy_gained", Loc.Get(TrophyDef.LocKey(e.A)), TrophyDef.Roman((int)e.V), Game.TrophyEffectText(e.A, (int)e.V)), UiKit.RarityColors[4]);
                case GameEventType.EliteAppeared: // the first meeting explains the temperament; after that the badge and the sign say it
                    return e.V >= 1 ? UiKit.Rich(Loc.F("elite_new", Loc.Get(EliteDef.LocKey((EliteAffix)e.A)), Loc.Get(EliteDef.DescLocKey((EliteAffix)e.A))), UiKit.Accent) : null;
                case GameEventType.AutoLevelUnlocked: return UiKit.Rich(Loc.Get("tip_auto"), UiKit.Accent);
                case GameEventType.PrestigeAvailable:
                    if (e.A >= 2) return null; // after a couple of migrations the tab badge is enough
                    return UiKit.Rich(Loc.Get("tip_prestige"), UiKit.Accent);
                case GameEventType.VillageAffordable: return UiKit.Rich(Loc.Get("tip_village"), UiKit.Accent);
                case GameEventType.CartClicked:
                    if (e.A == 0) return Loc.F("cart_gold", NumberFormat.Short(e.V));
                    if (e.A == 1) return Loc.F("cart_frenzy", Math.Round(e.V));
                    return Loc.Get("cart_item");
                case GameEventType.ItemDropped:
                {
                    if (e.V < 2) return null; // only a legendary power a hero did not have yet
                    var parts = (e.S ?? "").Split(':');
                    int hero, leg;
                    if (parts.Length != 2 || !int.TryParse(parts[0], out hero) || !int.TryParse(parts[1], out leg) || hero < 0) return null;
                    return UiKit.Rich(Loc.F("legend_drop", Loc.HeroName((HeroClass)hero), Loc.Get("leg_" + leg).Split(':')[0]), UiKit.RarityColors[4]);
                }
            }
            return null;
        }
    }

    /// <summary>Shows <see cref="Text"/> in the tooltip box while the pointer is over this element.</summary>
    public sealed class TooltipSource : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Func<string> Text;
        public void OnPointerEnter(PointerEventData eventData) { if (UiRoot.Current != null) UiRoot.Current.ShowTip(this); }
        public void OnPointerExit(PointerEventData eventData) { if (UiRoot.Current != null) UiRoot.Current.HideTip(this); }
        private void OnDisable() { if (UiRoot.Current != null) UiRoot.Current.HideTip(this); } // tab rebuilt or hidden under the pointer
    }

    /// <summary>What a popup's keys do; each popup answers once (it is gone at the end of the frame).</summary>
    public sealed class PopupKeys : MonoBehaviour
    {
        public Action Ok, No;
        public bool EnterIsOk;
        private bool _done;
        public void Press(Action what) { if (_done || what == null) return; _done = true; what(); }
    }

    /// <summary>Fades out a UI element and destroys it.</summary>
    public sealed class Fader : MonoBehaviour
    {
        public float Life = 3f;
        public int Rows = 1; // a notice of two lines takes two rows of the column
        private float _t;
        public float Age { get { return _t; } }
        private CanvasGroup _g;

        private void Start() { _g = gameObject.AddComponent<CanvasGroup>(); _g.blocksRaycasts = false; }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_g != null) _g.alpha = Mathf.Clamp01((Life - _t) / 0.6f);
            if (_t >= Life) Destroy(gameObject);
        }
    }

    /// <summary>The menu window's title bar: drag to move it (the spot is remembered).</summary>
    public sealed class MenuDrag : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public UiRoot Ui;
        public void OnPointerDown(PointerEventData eventData) { if (Ui != null) Ui.BeginMenuDrag(); }
        public void OnDrag(PointerEventData eventData) { if (Ui != null) Ui.DragMenu(eventData.delta); }
    }
}
