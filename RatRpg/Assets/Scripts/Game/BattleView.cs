using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>The side-scrolling battlefield strip: party on the left, enemies on the right.</summary>
    public sealed partial class BattleView : MonoBehaviour
    {
        private const float GroundY = 74f;
        private const float HeroScale = 3f;
        private const float EnemyScale = 3f;
        private const float BossScale = 6f; // multiples of 3: the world zoom scales by WorldZoom/3, so art pixels stay whole

        private sealed class HeroView
        {
            public RectTransform Root;
            public Image Sprite;
            public Image Hp;
            public Text Level;
            public float BaseX;
            public float Lunge;
            public float Hurt;
            public Image Hat;
            public int HatShown = -2;
            public int LevelShown = -1;
            public Sprite Idle, Attack;
            public bool ShowingAttack;
        }

        private sealed class EnemyView
        {
            public long Id;
            public RectTransform Root;
            public Image Sprite;
            public Image Hp;
            public float Hurt;
            public float Dying;
            public float X;
            public bool Boss;
            public int Slot;
            public Image Shield;
            public float LastBlocked = -9f;
            public Sprite Idle, Attack;   // attack frame flashes when this enemy lands a hit
            public float Lunge;
            public bool ShowingAttack;
            public bool Recolored;        // lap-colored sprite (C): no extra whole-sprite tint
        }

        private sealed class Projectile
        {
            public Image Img;
            public Vector2 From, To;
            public float T, Dur;
        }

        private sealed class Floater
        {
            public Text Text;
            public float T;
            public Vector2 Start;
        }

        private UiRoot _ui;
        private Game G { get { return _ui.Game; } }
        private RectTransform _rt;
        private Image _sky, _ground;
        private readonly List<RectTransform> _decor = new List<RectTransform>();
        // per-prop layout as fractions, so props cover any window width/height
        private readonly List<float> _decorFx = new List<float>(), _decorFy = new List<float>();
        private readonly List<RectTransform> _hills = new List<RectTransform>();
        private Vector2 _laidOutFor;
        private Text _header, _sub, _frenzy;
        private Image _bossFill;
        private RectTransform _bossBar;
        private Button _push;
        private readonly Button[] _skills = new Button[GameState.SkillCount];
        private Button _cart, _pup;
        private Image _cartArrow;
        private float _pupW, _pupH;
        private readonly HeroView[] _heroes = new HeroView[HeroDef.Count];
        private readonly Dictionary<long, EnemyView> _enemies = new Dictionary<long, EnemyView>();
        private readonly List<Floater> _floaters = new List<Floater>();
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly Stack<Text> _floaterPool = new Stack<Text>();
        private RectTransform _actors, _fx;
        private string _biomeKey;
        private float _walk;
        private float _uiTimer;
        private float _shake;
        private readonly Image[] _pips = new Image[10];
        private readonly Image[] _pipFill = new Image[10];
        private Image _flash;
        private readonly HashSet<long> _seen = new HashSet<long>();
        private readonly List<long> _remove = new List<long>();

        // order on screen from the back (left) to the front (right)
        private static readonly HeroClass[] Order = { HeroClass.Herbalist, HeroClass.EmberMage, HeroClass.Slinger, HeroClass.Digger };
        private static readonly float[] HeroX = { 60, 140, 220, 305 };
        private static readonly float[] EnemyX = { 420, 510, 600 };

        public void Init(UiRoot ui)
        {
            _ui = ui;
            _rt = (RectTransform)transform;

            _sky = UiKit.Image("Sky", _rt, Color.gray);
            UiKit.Place(_sky.rectTransform, 0, 0, 1, 1);
            _ground = UiKit.Image("Ground", _rt, Color.green);
            UiKit.Place(_ground.rectTransform, 0, 0, 1, 0, 0, 0, 0, -GroundY);
            // transparent mode's ground: the biome's tile repeated (C); its 5th row is where feet stand
            _groundTiles = UiKit.Rect("GroundTiles", _rt);
            UiKit.Place(_groundTiles, 0, 0, 1, 1);
            _groundTiles.gameObject.SetActive(false);
            // distant hills sit on the horizon, behind everything else
            for (int i = 0; i < 5; i++)
            {
                var h = UiKit.Image("Hill", _rt, Color.white).rectTransform;
                h.anchorMin = h.anchorMax = new Vector2(i / 4.5f - 0.05f, 0);
                h.pivot = new Vector2(0.5f, 0);
                h.anchoredPosition = new Vector2(0, GroundY);
                _hills.Add(h);
            }
            var rng = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                var d = UiKit.Image("Decor", _rt, Color.white).rectTransform;
                // first half on the ground strip, second half in the sky (stars/banners/drips)
                bool sky = i >= 10;
                // ground props stay below the actors' feet and HP bars; sky props stay above their heads
                UiKit.PlaceAt(d, 0, 0, 0, 0, 16, 16, 0, 0);
                _decor.Add(d);
                _decorFx.Add((float)rng.NextDouble());
                _decorFy.Add(sky ? (float)rng.NextDouble() : rng.Next(0, 12));
            }

            _actors = UiKit.Rect("Actors", _rt);
            UiKit.Place(_actors, 0, 0, 1, 1);
            _fx = UiKit.Rect("Fx", _rt);
            UiKit.Place(_fx, 0, 0, 1, 1);
            // the world zoom magnifies these from the bottom-left corner (the ground line stays put relative to the strip)
            _actors.pivot = _fx.pivot = _groundTiles.pivot = Vector2.zero;
            ApplyZoom();
            _flash = UiKit.Image("Flash", _rt, new Color(1, 1, 1, 0));
            UiKit.Place(_flash.rectTransform, 0, 0, 1, 1);

            for (int i = 0; i < Order.Length; i++) _heroes[(int)Order[i]] = MakeHero(Order[i], HeroX[i]);
            InitQuips();

            var band = UiKit.Image("HeaderBand", _rt, new Color(0.08f, 0.06f, 0.1f, 0.45f));
            UiKit.Place(band.rectTransform, 0, 1, 1, 1, 0, -54, 0, 0);
            _headerBand = band.rectTransform;
            band.raycastTarget = true; // the drag handle for a frameless window
            band.gameObject.AddComponent<WindowDragHandle>();
            _header = UiKit.Text("Header", _rt, "", 16, TextAnchor.UpperLeft);
            UiKit.Place(_header.rectTransform, 0, 1, 1, 1, 10, -30, 180, 6);
            _header.horizontalOverflow = HorizontalWrapMode.Overflow;
            _sub = UiKit.Text("Sub", _rt, "", 12, TextAnchor.UpperLeft, UiKit.Hex("e8dcef"));
            UiKit.Place(_sub.rectTransform, 0, 1, 1, 1, 10, -50, 180, 30);
            // zone progress: one pip per stage, the current one fills as enemies fall
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i] = UiKit.Image("Pip", _rt, UiKit.WithAlpha(Color.black, 0.45f));
                UiKit.PlaceAt(_pips[i].rectTransform, 0, 1, 320 + i * 17, -20, 14, 6, 0, 0.5f);
                _pipFill[i] = UiKit.Image("Fill", _pips[i].transform, UiKit.Accent);
                UiKit.Place(_pipFill[i].rectTransform, 0, 0, 1, 1);
            }
            _frenzy = UiKit.Text("Frenzy", _rt, "", 14, TextAnchor.UpperCenter, UiKit.Accent);
            _frenzy.gameObject.AddComponent<Outline>().effectColor = new Color(0.25f, 0.1f, 0, 0.9f);
            UiKit.Place(_frenzy.rectTransform, 0, 1, 1, 1, 0, -80, 0, 56);

            var bossBg = UiKit.Image("BossBar", _rt, UiKit.WithAlpha(Color.black, 0.5f));
            _bossBar = bossBg.rectTransform;
            UiKit.PlaceAt(_bossBar, 0.5f, 1, 40, -44, 220, 8);
            _bossFill = UiKit.Image("Fill", _bossBar, UiKit.Bad);
            UiKit.Place(_bossFill.rectTransform, 0, 0, 1, 1);

            _push = UiKit.Button("Push", _rt, "", () => _ui.Runner.Act(() => G.SetPush(!G.S.AutoPush)), 12);
            UiKit.PlaceAt(_push.GetComponent<RectTransform>(), 1, 1, -8, -8, 110, 24, 1, 1);
            for (int i = 0; i < _skills.Length; i++)
            {
                int k = i;
                _skills[i] = UiKit.Button("Skill" + i, _rt, "", () => _ui.Runner.Act(() => G.UseSkill(k)), 12);
                UiKit.PlaceAt(_skills[i].GetComponent<RectTransform>(), 1, 1, -124 - (_skills.Length - 1 - i) * 98, -8, 94, 24, 1, 1);
            }

            _cart = UiKit.Button("Cart", _rt, "", () => _ui.Runner.Act(() => G.ClickCart()), 1, Color.white);
            var cartImg = _cart.GetComponent<Image>();
            cartImg.sprite = SpriteFactory.Get("prop_cart");
            cartImg.preserveAspect = true;
            UiKit.Label(_cart).text = "";
            UiKit.PlaceAt(_cart.GetComponent<RectTransform>(), 0, 0, 0, GroundY + 70, 60, 42, 0.5f, 0);
            // a bouncing yellow arrow over the cart (C's cue), so it reads at a glance
            _cartArrow = UiKit.Icon("CueArrow", _cart.transform, "cue_arrow_down", 2);
            UiKit.PlaceAt(_cartArrow.rectTransform, 0.5f, 1, 0, 6, 18, 18, 0.5f, 0);
            _cart.gameObject.SetActive(false);
            // the lost pup (A): a small rat that wanders across; click to walk it home
            _pup = UiKit.Button("Pup", _rt, "", () => _ui.Runner.Act(() => G.ClickPup()), 1, Color.white);
            var pupImg = _pup.GetComponent<Image>();
            pupImg.sprite = SpriteFactory.Get("pup") ?? SpriteFactory.Get("hero_" + HeroDef.Get((HeroClass)0).Key);
            UiKit.Label(_pup).text = "";
            // same pixel scale as the heroes (C): a baby next to them, and big enough to click
            float pw = pupImg.sprite != null ? pupImg.sprite.rect.width * HeroScale : 24f, ph = pupImg.sprite != null ? pupImg.sprite.rect.height * HeroScale : 24f;
            _pupW = pw; _pupH = ph;
            UiKit.PlaceAt(_pup.GetComponent<RectTransform>(), 0, 0, 0, GroundY, pw, ph, 0.5f, 0);
            _pup.gameObject.SetActive(false);

            ApplyBiome();
        }

        /// <summary>Enemies of later laps look older and meaner.</summary>
        private static Image ReplaceIcon(Image old, RectTransform parent, string key, float scale)
        {
            Destroy(old.gameObject);
            return UiKit.Icon("Sprite", parent, key, scale);
        }

        private static Color LapTint(int lap)
        {
            switch (lap)
            {
                case 0: return Color.white;
                case 1: return new Color(0.85f, 0.8f, 1f);    // ancient: faded violet
                case 2: return new Color(1f, 0.9f, 0.6f);     // legendary: gilded
                case 3: return new Color(1f, 0.7f, 0.7f);     // mythic: blood-red
                default: return new Color(0.7f, 0.75f, 0.9f); // world's end: cold
            }
        }

        private HeroView MakeHero(HeroClass h, float x)
        {
            var v = new HeroView { BaseX = x };
            v.Root = UiKit.Rect("Hero_" + h, _actors);
            UiKit.PlaceAt(v.Root, 0, 0, x, GroundY - 4, 70, 90, 0.5f, 0);
            v.Sprite = UiKit.Icon("Sprite", v.Root, "hero_" + HeroDef.Get(h).Key, HeroScale);
            v.Idle = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key);
            v.Attack = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key + "_atk") ?? v.Idle;
            var srt = v.Sprite.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0);
            srt.pivot = new Vector2(0.5f, 0);
            srt.anchoredPosition = new Vector2(0, 0);
            v.Hat = PartyTab.HatOverlay(v.Sprite, HeroScale);
            var hpBg = UiKit.Image("HpBg", v.Root, UiKit.WithAlpha(Color.black, 0.6f));
            UiKit.PlaceAt(hpBg.rectTransform, 0.5f, 0, 0, -10, 50, 6);
            v.Hp = UiKit.Image("Hp", hpBg.transform, UiKit.Good);
            UiKit.Place(v.Hp.rectTransform, 0, 0, 1, 1);
            v.Level = UiKit.Text("Lv", v.Root, "", 11, TextAnchor.UpperCenter, UiKit.TextColor);
            UiKit.PlaceAt(v.Level.rectTransform, 0.5f, 0, 0, -16, 80, 16, 0.5f, 1);
            v.Level.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.75f);
            KeepLabelSize(v);
            return v;
        }

        /// <summary>First screen slot not used by a living enemy view (slots beyond 2 squeeze in between).</summary>
        private int FreeSlot()
        {
            for (int s = 0; s < 8; s++)
            {
                bool used = false;
                foreach (var kv in _enemies) if (kv.Value.Dying <= 0 && !kv.Value.Boss && kv.Value.Slot == s) { used = true; break; }
                if (!used) return s;
            }
            return 0;
        }

        private static readonly float[] BesideBossX = { 400, 640 }; // a boss stands at 530 and is ~96px wide: minions flank it

        private float SlotX(int slot)
        {
            bool boss = false;
            foreach (var kv in _enemies) if (kv.Value.Boss && kv.Value.Dying <= 0) { boss = true; break; }
            var xs = boss ? BesideBossX : EnemyX;
            if (slot < xs.Length) return xs[slot];
            return xs[xs.Length - 1] + 70 + 60 * (slot - xs.Length); // extras queue up behind
        }

        private EnemyView MakeEnemy(Unit u, int slotHint)
        {
            var v = new EnemyView { Id = u.SpawnId, Boss = u.IsBoss };
            v.Slot = u.IsBoss ? -1 : FreeSlot();
            v.X = u.IsBoss ? 530 : SlotX(v.Slot);
            v.Root = UiKit.Rect("Enemy", _actors);
            float scale = u.IsBoss ? BossScale : EnemyScale; // minions were 0.8x (blurry); same pixel size now
            UiKit.PlaceAt(v.Root, 0, 0, v.X, GroundY + 36, 16 * scale, 16 * scale + 20, 0.5f, 0);
            // post-ending laps: body recolored per lap by PixelArt ("@lap<n>"); falls back to the plain sprite + tint
            int lap = BiomeDef.Lap(G.S.Zone);
            string suffix = lap > 0 ? "@lap" + lap : "";
            v.Sprite = UiKit.Icon("Sprite", v.Root, "enemy_" + u.SpriteKey + suffix, scale);
            v.Recolored = lap > 0 && v.Sprite.sprite != null;
            if (v.Sprite.sprite == null) v.Sprite = ReplaceIcon(v.Sprite, v.Root, "enemy_" + u.SpriteKey, scale);
            v.Idle = v.Sprite.sprite;
            v.Attack = SpriteFactory.Get("enemy_" + u.SpriteKey + "_atk" + (v.Recolored ? suffix : "")) ?? v.Idle;
            var srt = v.Sprite.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0);
            srt.pivot = new Vector2(0.5f, 0);
            srt.anchoredPosition = Vector2.zero;
            if (SpriteFactory.FacesRight(u.SpriteKey)) srt.localScale = new Vector3(-1, 1, 1);
            if (_transparent) SpriteHalo.Attach(v.Sprite, v.Root);
            if (u.IsBoss)
            {
                var crown = UiKit.Icon("Crown", v.Root, "prop_crown", 4);
                crown.rectTransform.anchorMin = crown.rectTransform.anchorMax = new Vector2(0.5f, 0);
                crown.rectTransform.pivot = new Vector2(0.5f, 0);
                crown.rectTransform.anchoredPosition = new Vector2(0, 16 * scale - 6);
            }
            var hpBg = UiKit.Image("HpBg", v.Root, UiKit.WithAlpha(Color.black, 0.6f));
            UiKit.PlaceAt(hpBg.rectTransform, 0.5f, 0, 0, -10, u.IsBoss ? 90 : 44, 6);
            v.Hp = UiKit.Image("Hp", hpBg.transform, UiKit.Bad);
            UiKit.Place(v.Hp.rectTransform, 0, 0, 1, 1);
            v.Shield = UiKit.Image("Shield", hpBg.transform, UiKit.Hex("6fb6ff"));
            UiKit.Place(v.Shield.rectTransform, 0, 0.5f, 0, 1);
            int slot = 0;
            foreach (var t in new[] { EnemyTrait.Armored, EnemyTrait.Poison })
            {
                if (!u.Has(t) && u.LapEcho != t) continue; // the final lap's echo trick shows like any other
                var ic = UiKit.Icon("Trait", hpBg.transform, t == EnemyTrait.Armored ? "prop_armor" : "prop_poison", 2);
                UiKit.PlaceAt(ic.rectTransform, 0, 0.5f, -8 - slot * 13, 0, 12, 12);
                slot++;
            }
            return v;
        }

        private RectTransform _headerBand;
        private RectTransform _groundTiles;
        private readonly List<Image> _tiles = new List<Image>();
        private float _tilesFor = -1;
        private bool _transparent;
        private const float TileW = 48f, TileH = 72f, TileSurface = 12f; // 16x24 at 3x; feet on row 4

        /// <summary>Enough tiles to cover the strip, re-laid out when it gets wider (mini mode, window presets).</summary>
        private void LayoutGroundTiles()
        {
            if (!_transparent) return;
            float w = _rt.rect.width;
            if (w == _tilesFor) return;
            _tilesFor = w;
            int need = (int)System.Math.Ceiling(w / (TileW * Zoom)) + 1; // the tiles' container is zoomed
            while (_tiles.Count < need) _tiles.Add(UiKit.Image("Tile", _groundTiles, Color.white));
            var sp = SpriteFactory.Get("ground_" + _biomeKey);
            for (int i = 0; i < _tiles.Count; i++)
            {
                _tiles[i].gameObject.SetActive(i < need);
                _tiles[i].sprite = sp;
                _tiles[i].enabled = sp != null;
                UiKit.PlaceAt(_tiles[i].rectTransform, 0, 0, i * TileW, GroundY + TileSurface, TileW, TileH, 0, 1);
            }
        }

        /// <summary>
        /// Transparent mode (the desktop shows through): no sky, hills, sky props or header shade — only the ground
        /// strip, the fighters and the controls. Text outlines come from <see cref="UiKit.OutlineText"/>.
        /// </summary>
        public void ApplyTransparent(bool on)
        {
            _transparent = on;
            _sky.gameObject.SetActive(!on);
            foreach (var h in _hills) h.gameObject.SetActive(!on);
            foreach (var d in _decor) d.gameObject.SetActive(!on); // ground props would hang under the tiles' fade
            _ground.gameObject.SetActive(!on);
            _groundTiles.gameObject.SetActive(on);
            _tilesFor = -1;
            LayoutGroundTiles();
            if (on) foreach (var hv in _heroes) if (hv != null && hv.Sprite.GetComponent<SpriteHalo>() == null) SpriteHalo.Attach(hv.Sprite, hv.Root);
            _headerBand.GetComponent<Image>().color = on ? new Color(0, 0, 0, 0) : new Color(0.08f, 0.06f, 0.1f, 0.45f);
        }

        /// <summary>Is this screen point on something that should take the click (header, a fighter, the cart)?</summary>
        public bool HitsInteractive(Vector2 screenPos)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(_headerBand, screenPos, null)) return true; // buttons, and the drag handle (E1)
            if (_cart != null && _cart.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_cart.transform, screenPos, null)) return true; // Unity tests hidden rects too
            if (_pup != null && _pup.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_pup.transform, screenPos, null)) return true;
            foreach (var hv in _heroes) if (hv != null && RectTransformUtility.RectangleContainsScreenPoint(hv.Root, screenPos, null)) return true;
            foreach (var ev in _enemies.Values) if (RectTransformUtility.RectangleContainsScreenPoint(ev.Root, screenPos, null)) return true;
            return false;
        }

        // ---- world zoom (R2): characters at whole-pixel sizes, 3x = the old size, 4x (default) ≈ 90px heroes
        public const int MinZoom = 3, MaxZoom = 6, DefaultZoom = 4, FloorZoom = 2;
        public static event System.Action ZoomChanged;
        public static int WorldZoom
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt("world_zoom", DefaultZoom), MinZoom, MaxZoom); }
            set
            {
                int z = Mathf.Clamp(value, MinZoom, MaxZoom);
                PlayerPrefs.SetInt("world_zoom", z); PlayerPrefs.Save();
                if (ZoomChanged != null) ZoomChanged();
            }
        }
        /// <summary>The containers' magnification: art drawn at 3 units per pixel becomes WorldZoom screen px per pixel.</summary>
        public float Zoom { get; private set; } = 1f;
        /// <summary>Whole-number zoom being drawn (setting limited by the field's width).</summary>
        public int ZoomInUse { get { return _zoomInUse; } }

        /// <summary>The zoom in use: the setting, but never wider than the field (a narrow strip beside the open panel drops to 3x, a cramped one to 2x).</summary>
        private int FittingZoom()
        {
            float w = _rt.rect.width;
            int fit = w > 0 ? (int)System.Math.Floor(3f * w / DesignWidth) : MinZoom;
            return Mathf.Clamp(Mathf.Min(WorldZoom, fit), FloorZoom, MaxZoom); // a cramped field (compact window + panel) drops to 2x rather than spill under the panel
        }

        private int _zoomInUse;

        private void ApplyZoom()
        {
            _zoomInUse = FittingZoom();
            Zoom = _zoomInUse / 3f;
            var v = new Vector3(Zoom, Zoom, 1);
            _actors.localScale = v; _fx.localScale = v; _groundTiles.localScale = v;
            foreach (var hv in _heroes) if (hv != null) KeepLabelSize(hv);
            UiKit.Place(_ground.rectTransform, 0, 0, 1, 0, 0, 0, 0, -GroundY * Zoom);
            _tilesFor = -1;
            SceneOffset = -1; // re-centre next frame
        }

        /// <summary>The level label stays at its font size whatever the zoom (2x would shrink it to 7px).</summary>
        private void KeepLabelSize(HeroView hv)
        {
            float k = 1f / Zoom;
            hv.Level.rectTransform.localScale = new Vector3(k, k, 1);
        }

        private void OnEnable() { ZoomChanged += ApplyZoomIfReady; }
        private void OnDisable() { ZoomChanged -= ApplyZoomIfReady; }
        private void ApplyZoomIfReady() { if (_actors != null) ApplyZoom(); }

        /// <summary>Width the fighters' slots were laid out for (the battle area beside an open panel at 1280).</summary>
        public const float DesignWidth = 742f;
        /// <summary>How far the fighters are moved right so they stand in the middle of a wider field (mini mode).</summary>
        public float SceneOffset { get; private set; }

        /// <summary>↑/↓ or +/− steps the world zoom.</summary>
        private static bool kbZoom()
        {
            var kb = Keyboard.current;
            if (kb == null || kb.upArrowKey == null) return false;
            if (kb.upArrowKey.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame) { WorldZoom = WorldZoom + 1; return true; }
            if (kb.downArrowKey.wasPressedThisFrame || kb.minusKey.wasPressedThisFrame) { WorldZoom = WorldZoom - 1; return true; }
            return false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            LayoutGroundTiles();
            if (kbZoom() || FittingZoom() != _zoomInUse) ApplyZoom(); // a key, or the field got wider/narrower
            bool roomForGoal = _rt.rect.width >= 700; // stopgap until R5 moves the goal line onto a signpost
            if (_sub.gameObject.activeSelf != roomForGoal) _sub.gameObject.SetActive(roomForGoal);
            float off = Mathf.Max(0f, (_rt.rect.width - DesignWidth * Zoom) / 2f);
            if (off != SceneOffset)
            {
                SceneOffset = off;
                _actors.anchoredPosition = new Vector2(off, 0);
                _fx.anchoredPosition = new Vector2(off, 0);
            }
            UpdateQuips(dt);
            // keyboard shortcuts for the skills
            var kb = Keyboard.current; // null when no keyboard is attached
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) _ui.Runner.Act(() => G.UseSkill(0));
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) _ui.Runner.Act(() => G.UseSkill(1));
            }
            var s = G.S;

            // boss-kill shake and flash
            if (_shake > 0)
            {
                _shake -= dt;
                float k = Mathf.Max(0, _shake) * 18f;
                _actors.anchoredPosition = new Vector2(Random.Range(-k, k), Random.Range(-k, k) * 0.5f);
                if (_shake <= 0) _actors.anchoredPosition = Vector2.zero;
            }
            if (_flash.color.a > 0)
            {
                var fc = _flash.color; fc.a = Mathf.Max(0, fc.a - dt * 1.8f); _flash.color = fc;
            }

            // walking between stages: scroll the ground decor
            bool walking = G.TransitionTimer > 0;
            if (walking)
            {
                _walk += dt;
                float w = Mathf.Max(200f, _rt.rect.width);
                for (int i = 0; i < _decorFx.Count; i++)
                {
                    _decorFx[i] -= 140 * dt / w;
                    if (_decorFx[i] < -0.04f) _decorFx[i] += 1.08f;
                }
                _laidOutFor = Vector2.zero; // re-place
            }
            // clouds drift on their own (sky props move slowly even when standing still)
            if (_biomeKey == "meadow")
            {
                float w = Mathf.Max(200f, _rt.rect.width);
                for (int i = 10; i < _decorFx.Count; i++)
                {
                    _decorFx[i] -= 6 * dt / w;
                    if (_decorFx[i] < -0.08f) _decorFx[i] += 1.16f;
                }
                _laidOutFor = Vector2.zero;
            }
            LayoutDecor();

            // heroes
            for (int i = 0; i < HeroDef.Count; i++)
            {
                var hv = _heroes[i];
                var u = G.Heroes[i];
                bool hired = s.IsHired((HeroClass)i);
                if (hv.Root.gameObject.activeSelf != hired) hv.Root.gameObject.SetActive(hired);
                if (!hired) continue;
                hv.Lunge = Mathf.Max(0, hv.Lunge - dt);
                hv.Hurt = Mathf.Max(0, hv.Hurt - dt);
                float bob = walking ? Mathf.Abs(Mathf.Sin((_walk * 9f) + i)) * 5f : 0f;
                float lunge = hv.Lunge > 0 ? 10f : 0f;
                bool atk = hv.Lunge > 0 && u.Alive;
                if (atk != hv.ShowingAttack) { hv.ShowingAttack = atk; hv.Sprite.sprite = atk ? hv.Attack : hv.Idle; }
                hv.Root.anchoredPosition = new Vector2(hv.BaseX + lunge, GroundY - 4 + bob);
                bool alive = u.Alive;
                hv.Sprite.color = !u.Alive ? new Color(0.4f, 0.4f, 0.45f, 0.7f) : hv.Hurt > 0 ? new Color(1f, 0.55f, 0.55f)
                    : u.PoisonTimer > 0 ? new Color(0.7f, 1f, 0.6f) : Color.white;
                hv.Sprite.rectTransform.localEulerAngles = new Vector3(0, 0, alive ? 0 : 80);
                UiKit.SetFill(hv.Hp, (float)u.HpFrac);
                int hat = s.HeroHats[i];
                if (hat != hv.HatShown) { hv.HatShown = hat; PartyTab.ShowHat(hv.Hat, hat, HeroScale); }
                if (hv.LevelShown != s.HeroLevels[i]) { hv.LevelShown = s.HeroLevels[i]; UiKit.SetText(hv.Level, Loc.F("level", s.HeroLevels[i])); }
            }

            // enemies: sync views with the simulation.
            // Mark departed enemies as dying FIRST so their slots are free for this frame's newcomers.
            var seen = _seen;
            seen.Clear();
            for (int i = 0; i < G.Enemies.Count; i++) seen.Add(G.Enemies[i].SpawnId);
            foreach (var kv in _enemies) if (!seen.Contains(kv.Key) && kv.Value.Dying <= 0) kv.Value.Dying = 0.0001f;
            for (int i = 0; i < G.Enemies.Count; i++)
            {
                var u = G.Enemies[i];
                EnemyView ev;
                if (!_enemies.TryGetValue(u.SpawnId, out ev))
                {
                    ev = MakeEnemy(u, i);
                    _enemies[u.SpawnId] = ev;
                }
                ev.Hurt = Mathf.Max(0, ev.Hurt - dt);
                ev.Lunge = Mathf.Max(0, ev.Lunge - dt);
                bool eatk = ev.Lunge > 0;
                if (eatk != ev.ShowingAttack) { ev.ShowingAttack = eatk; ev.Sprite.sprite = eatk ? ev.Attack : ev.Idle; }
                var p = ev.Root.anchoredPosition;
                p.x = ev.X - (eatk ? (ev.Boss ? 12f : 8f) : 0f); // lean toward the party
                p.y = Mathf.MoveTowards(p.y, GroundY - 4, 220 * dt); // hop down into place (never crosses a neighbour)
                ev.Root.anchoredPosition = p;
                Color tint = ev.Recolored ? Color.white : LapTint(BiomeDef.Lap(G.S.Zone));
                if (u.Enraged) tint = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f));
                float wind = (float)u.SlamWindupFrac;
                if (wind > 0) tint = Color.Lerp(tint, new Color(1f, 0.85f, 0.3f), 0.3f + 0.5f * wind); // charging up
                float sy = 1f + 0.18f * wind, sx = 1f - 0.06f * wind;                                     // squash & rear up
                ev.Sprite.rectTransform.localScale = new Vector3(ev.Sprite.rectTransform.localScale.x < 0 ? -sx : sx, sy, 1);
                ev.Sprite.color = ev.Hurt > 0 ? new Color(1f, 0.6f, 0.6f) : tint;
                UiKit.SetFill(ev.Hp, (float)u.HpFrac);
                UiKit.SetFill(ev.Shield, (float)(u.Shield / u.MaxHp / Balance.ShieldFraction));
            }
            var remove = _remove;
            remove.Clear();
            foreach (var kv in _enemies)
            {
                if (seen.Contains(kv.Key)) continue;
                var ev = kv.Value;
                ev.Dying += dt;
                ev.Sprite.color = new Color(1, 1, 1, Mathf.Clamp01(1 - ev.Dying * 4));
                ev.Root.anchoredPosition += new Vector2(0, 40 * dt);
                if (ev.Dying > 0.25f) { Destroy(ev.Root.gameObject); remove.Add(kv.Key); }
            }
            foreach (var id in remove) _enemies.Remove(id);

            // floating numbers
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                f.T += dt;
                f.Text.rectTransform.anchoredPosition = f.Start + new Vector2(0, f.T * 40);
                var c = f.Text.color; c.a = Mathf.Clamp01(1.2f - f.T * 1.4f); f.Text.color = c;
                if (f.T > 0.85f)
                {
                    f.Text.gameObject.SetActive(false);
                    _floaterPool.Push(f.Text);
                    _floaters.RemoveAt(i);
                }
            }

            // projectiles fly in a small arc and vanish
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                p.T += dt;
                float k = Mathf.Clamp01(p.T / p.Dur);
                var pos = Vector2.Lerp(p.From, p.To, k);
                pos.y += Mathf.Sin(k * Mathf.PI) * 18f;
                p.Img.rectTransform.anchoredPosition = pos;
                if (k >= 1f) { Destroy(p.Img.gameObject); _projectiles.RemoveAt(i); }
            }

            // cart
            bool cart = G.CartVisible;
            if (_cart.gameObject.activeSelf != cart) _cart.gameObject.SetActive(cart);
            if (cart)
            {
                float frac = (float)(G.CartVisibleTimer / Balance.CartVisibleTime);
                var crt = _cart.GetComponent<RectTransform>();
                crt.anchoredPosition = new Vector2(SceneOffset + Mathf.Lerp(120, 700, frac) * Zoom, (GroundY + 60) * Zoom + Mathf.Abs(Mathf.Sin(Time.time * 6)) * 3);
                _cartArrow.rectTransform.anchoredPosition = new Vector2(0, 6 + Mathf.Abs(Mathf.Sin(Time.time * 5)) * 5);
            }

            // lost pup: hops left to right in front of everyone while it is visible
            bool pup = G.PupVisible;
            if (_pup.gameObject.activeSelf != pup) { _pup.gameObject.SetActive(pup); if (pup) _pup.transform.SetAsLastSibling(); }
            if (pup)
            {
                float k = 1f - (float)(G.PupVisibleTimer / Balance.PupVisibleTime);
                var prt = _pup.GetComponent<RectTransform>();
                prt.sizeDelta = new Vector2(_pupW * Zoom, _pupH * Zoom);
                prt.anchoredPosition = new Vector2(SceneOffset + Mathf.Lerp(30, DesignWidth - 30, k) * Zoom, (GroundY - 6) * Zoom + Mathf.Abs(Mathf.Sin(Time.time * 9)) * 4);
            }

            _uiTimer -= dt;
            if (_uiTimer <= 0) { _uiTimer = 0.1f; RefreshLabels(); }
        }

    }
}
