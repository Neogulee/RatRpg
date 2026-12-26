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
        private const float GroundY = 36f; // feet line in 3x units: 48px above the strip's bottom at 4x (Tiny Pasture-like thin ground)
        private const float HeroScale = 1.5f; // 48px heroes: 1.5 units/px -> whole screen pixels at even zooms (4x: 2px per art px, ~98px tall)
        private const float EnemyScale = 1.5f; // 36px enemies (+1px outline margin): 1.5 units/px like the heroes [cross:C]
        private const float EnemyArtH = 37f;   // enemy sprite height in art pixels
        private const float BossScale = 3f; // twice a minion; multiples of 1.5 keep art pixels whole at even zooms [cross:C]

        private sealed class HeroView
        {
            public RectTransform Root;
            public Image Sprite;
            public Image Hp;
            public RectTransform HpBox, HpBack; // the bar's light rim, and the dark trough inside it
            public Text Level;
            public float BaseX;
            public float Lunge;
            public float Hurt;
            public Image Hat;
            public int HatShown = -2;
            public long MemberShown = -1;   // whose colours the frames wear (MemberLook)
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
            public RectTransform HpBox, HpBack;
            public float Hurt;
            public float Dying;
            public float X;
            public bool Boss;
            public float Scale = 1.5f;    // units per art pixel it is drawn at (a giant boss is taller: the clock sits higher)
            public float ArtRatio = 1f;   // 0.5 when its picture is C's double-density one ("hd_enemy_<key>": twice the pixels at half the units) [cross:C]
            public int Slot;
            public bool Flank;            // stepped out beside a boss (keeps that place when the boss falls)
            public Image Shield;
            public float LastBlocked = -9f;
            public int FloatSide = 1;     // which side the last damage number started on
            public Sprite Idle, Attack;   // attack frame flashes when this enemy lands a hit
            public float Lunge;
            public float Knock;           // pushed back a little when hit (game feel)
            public float DriftX;          // dying: flies back and away instead of fading in place
            public Unit U;                // the simulated enemy (to tell a kill from a clean-up when it leaves)
            public bool ShowingAttack;
            public bool Recolored;        // lap-colored sprite (C): no extra whole-sprite tint
            public Image Flame;           // keyword burn (G2)
            public float BurnPop;         // the flame flares up for a moment when (re)lit
        }

        private sealed class Projectile
        {
            public Image Img;
            public Vector2 From, To;
            public float T, Dur;
            public float Arc = 18f;
            public bool Fade;
            public string[] Spin;         // frames to turn through on the way (a coin)
        }

        private sealed class Floater
        {
            public Text Text;
            public float T;
            public Vector2 Start;
            public float WantX;           // where it belongs: a wide one near the dock starts a little further left (Print)
            public bool OverDock;         // gold rising from the dock's sign
            public float W, H;            // drawn size in effects units
            public float Lift;            // pushed up by a newer number that needs the spot
            public long Enemy;            // damage on this enemy (0: anything else)
            public double Sum;            // the damage it stands for: hits close together add up into one number
            public float Born;
            public bool Big;
            public bool Solid;            // its outline is at full strength
        }

        private const float FloatTime = 0.7f, FloatOutline = 0.8f;

        private UiRoot _ui;
        private Game G { get { return _ui.Game; } }
        private RectTransform _rt;
        private Image _sky;
        // per-prop layout as fractions, so props cover any window width/height
        private Text _frenzy;
        private RectTransform _actionRow;
        private Image _bossFill;
        private RectTransform _bossBar;
        private Button _push;
        private readonly Button[] _skills = new Button[GameState.SkillCount];
        private Button _cart, _pup;
        private Image _cartArrow;
        private float _pupW, _pupH;
        private readonly HeroView[] _heroes = new HeroView[Game.MaxPartySlots]; // by party slot (F3b), not by class
        private readonly Dictionary<long, EnemyView> _enemies = new Dictionary<long, EnemyView>();
        private readonly List<Floater> _floaters = new List<Floater>();
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly Stack<Text> _floaterPool = new Stack<Text>();
        private RectTransform _actors, _fx;
        private string _biomeKey;
        /// <summary>The biome on the strip right now ("meadow", "sewer", ...): the dock building wears it too.</summary>
        public string BiomeKey { get { return _biomeKey; } }
        private float _walk;
        private float _uiTimer;
        private float _shake;
        private readonly HashSet<long> _seen = new HashSet<long>();
        private readonly List<long> _remove = new List<long>();

        // where the party stands (F3b: up to six, in Game.StripOrder): the foremost at PartyFront, the rest behind it (left).
        // Four keep the old spacing; a fifth and sixth stand a little closer and use the free ground on the left, so the
        // enemies and the dock stay where they are.
        private const float PartyFront = 248f, HeroGap = 64f, SixGap = 57f, MinGap = 48f, HpBarW = 50f;
        private const float PartyBack = PartyFront - 3 * HeroGap; // the last of four
        private float _partyBack = PartyBack;                      // the last one now
        private long _partyKey = -1;

        public void Init(UiRoot ui)
        {
            _ui = ui;
            _rt = (RectTransform)transform;
            _rt.gameObject.AddComponent<RectMask2D>(); // E13: a shorter strip ends cleanly (the repeating layers run one tile past its ends)

            // its own invisible layer, not the sky: see-through mode switches the sky off, and the handle went with it, so
            // the default window could not be dragged by the ground at all (playtest 12-22 P1) [cross:B1]
            var drag = UiKit.Image("DragArea", _rt, new Color(0, 0, 0, 0), true);
            UiKit.Place(drag.rectTransform, 0, 0, 1, 1);
            drag.gameObject.AddComponent<WindowDragHandle>();
            _sky = UiKit.Image("Sky", _rt, Color.gray);
            UiKit.Place(_sky.rectTransform, 0, 0, 1, 1);
            // the strip's own back (12-20): ground, trees, hills — anything drawn that is not a fighter or a button — moves
            // the window (or slides the world in the full canvas), like the dock building already did. Behind everything,
            // so heroes, the cart and the icons keep their clicks; air never gets here in see-through mode (PixelHit).
            InitWorldBack();
            // the ground: the biome's tile repeated (C); its 5th row is where feet stand. Both modes (no flat fill any more)
            _tileClip = ClipLayer("TileClip");
            _groundTiles = UiKit.Rect("GroundTiles", _tileClip);
            UiKit.Place(_groundTiles, 0, 0, 1, 1);
            InitWorldFront();

            _actors = UiKit.Rect("Actors", _rt);
            UiKit.Place(_actors, 0, 0, 1, 1);
            _fx = UiKit.Rect("Fx", _rt);
            UiKit.Place(_fx, 0, 0, 1, 1);
            // the world zoom magnifies these from the bottom-left corner (the ground line stays put relative to the strip)
            _actors.pivot = _fx.pivot = _groundTiles.pivot = Vector2.zero;
            ApplyZoom();

            for (int i = 0; i < _heroes.Length; i++) _heroes[i] = MakeHero(i);
            InitQuips();

            // R5: no header any more. The zone, goal and status live on the signpost's hover; progress is the flags;
            // the skills and the advance switch are small icons over the party; the boss timer sits over the boss.
            _frenzy = UiKit.Text("Frenzy", _rt, "", 12, TextAnchor.MiddleCenter, UiKit.Accent);
            UiKit.SetOutline(_frenzy, new Color(0.25f, 0.1f, 0, 0.9f));
            _frenzy.horizontalOverflow = HorizontalWrapMode.Overflow;

            var bossBg = UiKit.Image("BossBar", _rt, new Color(0.16f, 0.1f, 0.12f, 0.85f));
            _bossBar = bossBg.rectTransform;
            _bossFill = UiKit.Image("Fill", _bossBar, UiKit.Accent);
            UiKit.Place(_bossFill.rectTransform, 0, 0, 1, 1, 1, 1, 1, 1);
            UiKit.Tooltip(bossBg, () => Loc.Get("boss_timer_hint"));
            bossBg.raycastTarget = true;

            _actionRow = UiKit.Rect("Actions", _rt);
            _push = ActionIcon("Push", -1, () => _ui.Runner.Act(() => G.SetPush(!G.S.AutoPush)));
            for (int i = 0; i < _skills.Length; i++)
            {
                int k = i;
                _skills[i] = ActionIcon("Skill" + i, i, () => _ui.Runner.Act(() => G.UseSkill(k)));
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
            return UiKit.Icon("Sprite", parent, key, scale, false);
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

        /// <summary>Who stands where: strip order, spacing, bars. Rats walk to a new place; one who just arrived is simply there.</summary>
        private void PlaceParty(float dt)
        {
            var order = G.StripOrder();
            int n = order.Count;
            float gap = HeroGap;
            if (n > 4)
            {
                float room = Mathf.Max(0, SceneOffset / Zoom - 23f); // up to the signpost, which keeps clear of the strip's end
                gap = Mathf.Clamp((float)System.Math.Floor((PartyFront - PartyBack + room) / (n - 1) / HeroScale) * HeroScale, MinGap, n > 5 ? SixGap : HeroGap);
            }
            _partyBack = Mathf.Min(PartyBack, PartyFront - (n - 1) * gap);
            long key = Mathf.RoundToInt(gap * 100); // compared every frame: a number, not a string
            for (int k = 0; k < n; k++) key = key * 8 + order[k] + 1;
            bool changed = key != _partyKey;
            _partyKey = key;
            for (int k = 0; k < n; k++)
            {
                var hv = _heroes[order[k]];
                float x = PartyFront - k * gap;
                hv.BaseX = hv.Root.gameObject.activeSelf ? Mathf.MoveTowards(hv.BaseX, x, 160 * dt) : x;
                if (!changed) continue;
                hv.Root.SetAsFirstSibling(); // front to back: the foremost ends up on top
                hv.HpBox.sizeDelta = new Vector2(Mathf.Min(HpBarW, gap - 6), hv.HpBox.sizeDelta.y);
            }
        }

        private HeroView MakeHero(int slot)
        {
            var h = G.SlotClass(slot);
            var v = new HeroView { BaseX = PartyFront };
            v.Root = UiKit.Rect(Game.IsHomeSlot(slot) ? "Hero_" + h : "Hero_Seat" + (slot + 1), _actors);
            v.Root.gameObject.SetActive(false); // PlaceParty puts whoever is hired straight in place
            UiKit.PlaceAt(v.Root, 0, 0, PartyFront, GroundY - 4, 70, 90, 0.5f, 0);
            v.Sprite = UiKit.Icon("Sprite", v.Root, "hero_" + HeroDef.Get(h).Key, HeroScale);
            v.Idle = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key);
            v.Attack = SpriteFactory.Get("hero_" + HeroDef.Get(h).Key + "_atk") ?? v.Idle;
            var srt = v.Sprite.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0);
            srt.pivot = new Vector2(0.5f, 0);
            srt.anchoredPosition = new Vector2(0, 0);
            v.Hat = PartyTab.HatOverlay(v.Sprite, HeroScale);
            v.HpBox = HpBar(v.Root, HpBarW, out v.HpBack);
            v.Hp = UiKit.Image("Hp", v.HpBack, UiKit.Good);
            UiKit.Place(v.Hp.rectTransform, 0, 0, 1, 1);
            v.Level = UiKit.Text("Lv", v.Root, "", 11, TextAnchor.UpperCenter, UiKit.TextColor);
            UiKit.PlaceAt(v.Level.rectTransform, 0.5f, 0, 0, -16, 80, 16, 0.5f, 1);
            UiKit.SetOutline(v.Level, new Color(0, 0, 0, 0.75f));
            KeepLabelSize(v);
            return v;
        }

        /// <summary>
        /// An hp bar under someone's feet: a light rim one screen pixel wide around a dark trough. The empty part was plain
        /// see-through black and vanished against dark flagstones (UI-10).
        /// </summary>
        private RectTransform HpBar(RectTransform root, float w, out RectTransform back)
        {
            var box = UiKit.PlaceAt(UiKit.Image("HpBg", root, new Color(0.93f, 0.87f, 0.74f, 0.6f)).rectTransform, 0.5f, 0, 0, -10, w, 6);
            back = UiKit.Image("HpBack", box, new Color(0.08f, 0.06f, 0.08f, 1f)).rectTransform;
            RimHp(box, back);
            return box;
        }

        /// <summary>The rim is one screen pixel at every zoom.</summary>
        private void RimHp(RectTransform box, RectTransform back)
        {
            float px = 1f / Zoom;
            box.sizeDelta = new Vector2(box.sizeDelta.x, 6f + 2f * px);
            UiKit.Place(back, 0, 0, 1, 1, px, px, px, px);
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

        // Where enemies stand (actor units). With room: a wave at 350/420/490, a boss at 430 with its helpers at 326 and 540.
        // On a short strip or at a big zoom the dock begins sooner than that (UI-37: the third enemy fought behind the
        // notice board), so the row closes up toward the party and always ends before the dock.
        private const float BossX = 430f, WaveFirst = 350f, WaveLast = 490f, FlankFirst = 326f, FlankLast = 540f;
        private const float BodyHalf = EnemyArtH * EnemyScale / 2f, FullField = FlankLast + BodyHalf;
        private const float WaveClosest = 320f, FlankClosest = 312f; // the first one never stands in the foremost rat
        private const float BadgeHalf = 69f; // half a boss's hp bar and the temperament badge at its end
        private const float DockGap = 8f;    // free ground before the dock: a blow knocks them back into it
        /// <summary>Right end of the enemies' ground, in actor units.</summary>
        private float FieldRight { get { return (DockEdge - SceneOffset) / Zoom - DockGap; } }

        private float BossSpot { get { return StandAt(true, true, 0, BossScale, false); } }

        private float StandAt(EnemyView v) { return StandAt(v.Boss, v.Flank, v.Slot, v.Scale, v.Boss && v.U != null && v.U.Affix != EliteAffix.None); }

        private float StandAt(bool boss, bool flank, int slot, float scale, bool badge)
        {
            float edge = FieldRight, x, first, last;
            if (boss || flank)
            {
                last = Mathf.Min(FlankLast, edge - BodyHalf);
                first = Mathf.Max(FlankClosest, FlankFirst - (FlankLast - last));
            }
            else
            {
                last = Mathf.Min(WaveLast, edge - BodyHalf);
                first = Mathf.Max(WaveClosest, WaveFirst - (WaveLast - last) / 2f);
            }
            int row = flank ? 2 : 3;
            if (boss) x = Mathf.Min(BossX, (first + last) / 2f);
            else if (slot < row) x = Mathf.Lerp(first, last, slot / (row - 1f));
            else
            {
                int extra = slot - row;
                x = last + 56 + 50 * extra; // extras queue up behind, or step in between where the dock is in the way
                if (x + BodyHalf > edge) x = extra % 2 == 0 ? first + 26f : last - 26f;
            }
            float half = Mathf.Max(EnemyArtH * scale / 2f, badge ? BadgeHalf : 0f);
            return Mathf.Min(x, edge - half);
        }

        private bool BossStands()
        {
            foreach (var kv in _enemies) if (kv.Value.Boss && kv.Value.Dying <= 0) return true;
            return false;
        }

        private EnemyView MakeEnemy(Unit u, int slotHint)
        {
            var v = new EnemyView { Id = u.SpawnId, Boss = u.IsBoss, U = u };
            v.Slot = u.IsBoss ? -1 : FreeSlot();
            v.Flank = !u.IsBoss && BossStands();
            v.Root = UiKit.Rect("Enemy", _actors);
            float scale = u.IsBoss ? BossScale : EnemyScale; // minions were 0.8x (blurry); same pixel size now
            if (u.Affix == EliteAffix.Giant) scale = BossScale * 1.5f; // a giant: half again as big (a multiple of 1.5 keeps art pixels whole)
            v.Scale = scale;
            v.X = StandAt(v);
            UiKit.PlaceAt(v.Root, 0, 0, v.X, GroundY + 36, EnemyArtH * scale, EnemyArtH * scale + 20, 0.5f, 0);
            // post-ending laps: body recolored per lap by PixelArt ("@lap<n>"); falls back to the plain sprite + tint
            int lap = BiomeDef.Lap(G.S.Zone);
            string suffix = lap > 0 ? "@lap" + lap : "";
            // anything boss-sized shows the minion's picture twice as big, i.e. pixels twice as coarse as the party's:
            // C's "hd_enemy_<key>" has twice the pixels, drawn at half the units, where that lands on whole screen pixels [cross:C]
            string art = "enemy_" + u.SpriteKey;
            float artScale = scale;
            if (scale >= BossScale && PixelArt.Get("hd_" + art) != null)
            {
                float px = scale * 0.5f * Zoom; // screen px per art px
                if (px >= 0.99f && Mathf.Abs(px - Mathf.Round(px)) < 0.01f) { art = "hd_" + art; artScale = scale * 0.5f; }
            }
            v.ArtRatio = artScale / scale;
            v.Sprite = UiKit.Icon("Sprite", v.Root, art + suffix, artScale, false);
            v.Recolored = lap > 0 && v.Sprite.sprite != null;
            if (v.Sprite.sprite == null) v.Sprite = ReplaceIcon(v.Sprite, v.Root, art, artScale);
            v.Idle = v.Sprite.sprite;
            v.Attack = SpriteFactory.Get(art + "_atk" + (v.Recolored ? suffix : "")) ?? v.Idle;
            var srt = v.Sprite.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0);
            srt.pivot = new Vector2(0.5f, 0);
            srt.anchoredPosition = Vector2.zero;
            if (SpriteFactory.FacesRight(u.SpriteKey)) srt.localScale = new Vector3(-1, 1, 1);
            if (_transparent) SpriteHalo.Attach(v.Sprite, v.Root);
            if (u.IsBoss)
            {
                var crown = UiKit.Icon("Crown", v.Root, "prop_crown", 3, false); // 3 units per art pixel like everything zoomed
                crown.rectTransform.anchorMin = crown.rectTransform.anchorMax = new Vector2(0.5f, 0);
                crown.rectTransform.pivot = new Vector2(0.5f, 0);
                crown.rectTransform.anchoredPosition = new Vector2(0, EnemyArtH * scale - 6);
            }
            var hpBg = v.HpBox = HpBar(v.Root, u.IsBoss ? 90 : 44, out v.HpBack);
            v.Hp = UiKit.Image("Hp", v.HpBack, UiKit.Bad);
            UiKit.Place(v.Hp.rectTransform, 0, 0, 1, 1);
            v.Shield = UiKit.Image("Shield", v.HpBack, UiKit.Hex("6fb6ff"));
            UiKit.Place(v.Shield.rectTransform, 0, 0.5f, 0, 1);
            int slot = 0;
            foreach (var t in new[] { EnemyTrait.Armored, EnemyTrait.Poison })
            {
                if (!u.Has(t) && u.LapEcho != t) continue; // the final lap's echo trick shows like any other
                var ic = UiKit.Icon("Trait", hpBg, t == EnemyTrait.Armored ? "prop_armor" : "prop_poison", HeroScale, false); // whole pixels at even zooms (2 was 2.67 at 4x)
                UiKit.PlaceAt(ic.rectTransform, 0, 0.5f, -8 - slot * 13, 0, ic.sprite != null ? ic.sprite.rect.width * HeroScale : 12, ic.sprite != null ? ic.sprite.rect.height * HeroScale : 12);
                slot++;
            }
            if (u.Affix != EliteAffix.None)
            {
                // the temperament's badge at the right end of the hp bar (traits sit at the left)
                var badge = UiKit.Icon("Elite", hpBg, EliteDef.IconKey(u.Affix), BossScale, false); // 7 px art at 3 units: readable at a glance
                UiKit.PlaceAt(badge.rectTransform, 1, 0.5f, 14, 0, badge.sprite != null ? badge.sprite.rect.width * BossScale : 21, badge.sprite != null ? badge.sprite.rect.height * BossScale : 21);
            }
            return v;
        }

        private RectTransform _groundTiles;
        private readonly List<Image> _tiles = new List<Image>();
        private float _tilesFor = -1;
        private bool _transparent;
        private const float TileW = 48f, TileH = 72f, TileSurface = 12f; // 16x24 at 3x; feet on row 4

        /// <summary>Enough tiles to cover the strip, re-laid out when it gets wider (mini mode, window presets).</summary>
        private void LayoutGroundTiles()
        {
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
            _sky.gameObject.SetActive(!on); // the opaque fallback keeps a sky behind the same world
            _tilesFor = -1;
            LayoutGroundTiles();
            if (on) foreach (var hv in _heroes) if (hv != null && hv.Sprite.GetComponent<SpriteHalo>() == null) SpriteHalo.Attach(hv.Sprite, hv.Root);
        }

        /// <summary>Everything on the strip that takes a click, for the silhouette click mask (E-R2 HitMask).</summary>
        public void ForEachSolid(System.Action<RectTransform> add)
        {
            if (_endSkip != null) add((RectTransform)_endSkip.transform);
            if (_actionRow.gameObject.activeInHierarchy) add(_actionRow);
            if (_bossBar.gameObject.activeInHierarchy) add(_bossBar);
            if (_sign != null && _sign.gameObject.activeInHierarchy) add(_sign.rectTransform);
            if (_goalRing != null && _goalRing.gameObject.activeInHierarchy) add(_goalRing.rectTransform);
            if (_cart.gameObject.activeInHierarchy) add((RectTransform)_cart.transform);
            if (_pup.gameObject.activeInHierarchy) add((RectTransform)_pup.transform);
            foreach (var hv in _heroes) if (hv != null && hv.Root.gameObject.activeInHierarchy) add(hv.Root);
            foreach (var ev in _enemies.Values) if (ev.Dying <= 0) add(ev.Root);
        }

        /// <summary>Is this screen point on something that should take the click (header, a fighter, the cart)?</summary>
        public bool HitsInteractive(Vector2 screenPos)
        {
            if (_endSkip != null && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_endSkip.transform, screenPos, null)) return true; // the ending scene: a click on the strip skips it
            if (RectTransformUtility.RectangleContainsScreenPoint(_actionRow, screenPos, null)) return true; // skill and advance icons
            if (_bossBar.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(_bossBar, screenPos, null)) return true;
            if (SignHit(screenPos)) return true;
            if (_cart != null && _cart.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_cart.transform, screenPos, null)) return true; // Unity tests hidden rects too
            if (_pup != null && _pup.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_pup.transform, screenPos, null)) return true;
            foreach (var hv in _heroes) if (hv != null && RectTransformUtility.RectangleContainsScreenPoint(hv.Root, screenPos, null)) return true;
            foreach (var ev in _enemies.Values) if (RectTransformUtility.RectangleContainsScreenPoint(ev.Root, screenPos, null)) return true;
            return false;
        }

        // ---- world zoom (R2): characters at whole-pixel sizes, 3x = the old size, 4x (default) ≈ 90px heroes
        public const int MinZoom = 3, MaxZoom = 6, DefaultZoom = 4, FloorZoom = 2; // 4x: 48px heroes ~98px like the references (was 5x for the 22px heroes) [cross:C]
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

        // Free ground left of the dock (layer units) that the closest row needs: signpost, four rats, three enemies.
        // 1000 px keeps 4x with it (510), 1280 px goes up to 5x (529), 1920 px to 6x (722).
        private const float FieldMin = 500f;

        /// <summary>The zoom in use: the setting, but never so big that the fight does not fit between the strip's left end
        /// and the dock (whose building grows with the zoom too).</summary>
        private int FittingZoom()
        {
            float w = _rt.rect.width;
            if (w <= 0) return MinZoom;
            int z = WorldZoom;
            while (z > FloorZoom && (w - (DockReserve != null ? WorldArt.DockW * z + Dock.Margin : 0f)) * 3f / z < FieldMin) z--;
            return z;
        }

        /// <summary>Where the scene begins (canvas units): in the middle of a wide strip, else further left so the enemies end
        /// before the dock, but never so far that the signpost or the last rat leaves the strip.</summary>
        private float FittingOffset()
        {
            int n = 0;
            for (int i = 0; i < _heroes.Length; i++) if (G.SlotHired(i)) n++;
            float least = n > 5 ? 56f : 22f; // six rats reach further left than four or five
            float centre = (_rt.rect.width - DesignWidth * Zoom) / 2f, clear = DockEdge - (DockGap + FullField) * Zoom;
            return Mathf.Round(Mathf.Max(least * Zoom, Mathf.Min(centre, clear)));
        }

        private int _zoomInUse;

        /// <summary>A place in the scene (layer units) as a strip position whose right half ends before the dock: what is
        /// clicked there must not lie over the dock's buttons (a narrow strip).</summary>
        private float ClearOfDock(float x, float half)
        {
            float to = SceneOffset + x * Zoom;
            return DockReserve == null ? to : Mathf.Min(to, _rt.rect.width - DockReserve() - half - 2f);
        }

        private void ApplyZoom()
        {
            _zoomInUse = FittingZoom();
            Zoom = _zoomInUse / 3f;
            var v = new Vector3(Zoom, Zoom, 1);
            _actors.localScale = v; _fx.localScale = v; _groundTiles.localScale = v;
            foreach (var hv in _heroes) if (hv != null) { KeepLabelSize(hv); RimHp(hv.HpBox, hv.HpBack); }
            foreach (var ev in _enemies.Values) RimHp(ev.HpBox, ev.HpBack);
            ZoomWorld(v);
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
        public const float DesignWidth = 600f; // fighters' slots span 30..560 (R3b; was 742)
        /// <summary>How far the fighters are moved right (see <see cref="FittingOffset"/>).</summary>
        public float SceneOffset { get; private set; }

        /// <summary>Ctrl with ↑/↓ or +/− steps the world zoom. The bare keys did too, and kept it: typing on after a click on
        /// the strip changed the characters' size without a word (UI-24).</summary>
        private static bool kbZoom()
        {
            var kb = Keyboard.current;
            if (kb == null || kb.upArrowKey == null || !kb.ctrlKey.isPressed) return false;
            if (kb.upArrowKey.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame) { WorldZoom = WorldZoom + 1; return true; }
            if (kb.downArrowKey.wasPressedThisFrame || kb.minusKey.wasPressedThisFrame) { WorldZoom = WorldZoom - 1; return true; }
            return false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            LayoutGroundTiles();
            SlideWorld(dt);
            bool stepped = kbZoom(); // it sets off ApplyZoom by itself unless the zoom was at its end
            if (stepped || FittingZoom() != _zoomInUse) ApplyZoom(); // a key, or the field got wider/narrower
            if (stepped) _ui.Toast(WorldZoom == _zoomInUse ? Loc.F("zoom_now", WorldZoom + "x") : Loc.F("zoom_now_less", WorldZoom + "x", _zoomInUse + "x"), 1.6f);
            float off = FittingOffset();
            if (off != SceneOffset)
            {
                SceneOffset = off;
                _actors.anchoredPosition = new Vector2(off, 0);
                _fx.anchoredPosition = new Vector2(off, 0);
            }
            UpdateQuips(dt);
            // keyboard shortcuts for the skills
            var kb = Keyboard.current; // null when no keyboard is attached
            if (kb != null && !_ui.Busy) // not while a menu or a question is open: the keys are not meant for the fight then
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) _ui.Runner.Act(() => G.UseSkill(0));
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) _ui.Runner.Act(() => G.UseSkill(1));
            }
            var s = G.S;

            // boss-kill shake (no full-rect flash: in the transparent strip it lit up the window's rectangle — benchmark principle 1)
            if (_shake > 0)
            {
                _shake -= dt;
                float k = Mathf.Max(0, _shake) * 18f;
                _actors.anchoredPosition = new Vector2(SceneOffset + Random.Range(-k, k), Random.Range(-k, k) * 0.5f);
                if (_shake <= 0) _actors.anchoredPosition = new Vector2(SceneOffset, 0); // shake around the centred field
            }

            // walking between stages
            bool walking = G.TransitionTimer > 0 && !PartyCheering; // the ending: everyone stops to cheer, the next march goes on unseen
            if (walking) _walk += dt;
            LayoutWorld();

            // heroes
            ReadCursor();
            PlaceParty(dt);
            for (int i = 0; i < _heroes.Length; i++)
            {
                var hv = _heroes[i];
                var u = G.SlotUnit(i);
                bool hired = G.SlotHired(i);
                if (hv.Root.gameObject.activeSelf != hired) hv.Root.gameObject.SetActive(hired);
                if (!hired) continue;
                hv.Lunge = Mathf.Max(0, hv.Lunge - dt);
                hv.Hurt = Mathf.Max(0, hv.Hurt - dt);
                int hat = G.SlotHat(i);
                var who = G.SlotMember(i);
                long whoId = who != null ? who.Id : 0;
                if (hat != hv.HatShown || whoId != hv.MemberShown) { hv.HatShown = hat; hv.MemberShown = whoId; PartyTab.ShowHat(hv.Hat, hat, HeroScale); LoadHeroFrames(i, hat); } // bare head under a cosmetic hat [cross:C]
                float lunge = hv.Lunge > 0 && !PartyCheering ? Mathf.Round(10f * Mathf.Sqrt(hv.Lunge / 0.12f) / HeroScale) * HeroScale : 0f; // snap forward, ease back
                bool atk = hv.Lunge > 0 && u.Alive;
                hv.ShowingAttack = atk;
                float bob = AnimateHero(i, hv, u, walking, atk, dt); // frames: breathe / walk / happy / idle acts (R6)
                hv.Root.anchoredPosition = new Vector2(hv.BaseX + lunge, GroundY - 4 + bob);
                hv.HpBox.anchoredPosition = new Vector2(-lunge, -10); // the bar and the level stay put while the rat strikes: six in a row, they ran into the neighbour's
                hv.Level.rectTransform.anchoredPosition = new Vector2(-lunge, -16);
                bool alive = u.Alive;
                hv.Sprite.color = !u.Alive ? new Color(0.4f, 0.4f, 0.45f, 0.7f) : hv.Hurt > 0 ? new Color(1f, 0.55f, 0.55f)
                    : u.PoisonTimer > 0 ? new Color(0.7f, 1f, 0.6f) : _heroTintNow; // day/night tint (C B plan)
                hv.Sprite.rectTransform.localEulerAngles = new Vector3(0, 0, alive ? 0 : 80);
                UiKit.SetFill(hv.Hp, (float)u.HpFrac);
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
                ev.U = u;
                ev.X = StandAt(ev); // the strip may have got shorter, the zoom bigger, the party longer
                ev.Hurt = Mathf.Max(0, ev.Hurt - dt);
                ev.Lunge = Mathf.Max(0, ev.Lunge - dt);
                ev.Knock = Mathf.Max(0, ev.Knock - dt);
                bool eatk = ev.Lunge > 0;
                if (eatk != ev.ShowingAttack) { ev.ShowingAttack = eatk; ev.Sprite.sprite = eatk ? ev.Attack : ev.Idle; }
                var p = ev.Root.anchoredPosition;
                float knock = ev.Knock > 0 ? Mathf.Round((ev.Boss ? 2f : 4f) * ev.Knock / 0.12f) * EnemyScale : 0f; // shoved back by the hit, settles in 0.12s
                float breathe = !eatk && ev.Knock <= 0 && Mathf.Repeat(Time.time * 0.7f + (ev.Id % 7) * 0.13f, 1f) < 0.5f ? EnemyScale : 0f;
                p.x = ev.X - (eatk ? (ev.Boss ? 12f : 8f) : 0f) + knock; // lean toward the party
                p.y = Mathf.MoveTowards(p.y, GroundY - 4 + breathe, 220 * dt); // hop down into place (never crosses a neighbour)
                ev.Root.anchoredPosition = p;
                Color tint = ev.Recolored ? Color.white : LapTint(BiomeDef.Lap(G.S.Zone));
                if (u.Enraged) tint = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f));
                float wind = (float)u.SlamWindupFrac;
                if (wind > 0) tint = Color.Lerp(tint, new Color(1f, 0.85f, 0.3f), 0.3f + 0.5f * wind); // charging up
                float sy = 1f + 0.18f * wind, sx = 1f - 0.06f * wind;                                     // squash & rear up
                ev.Sprite.rectTransform.localScale = new Vector3(ev.Sprite.rectTransform.localScale.x < 0 ? -sx : sx, sy, 1);
                ev.Sprite.color = ev.Hurt > 0 ? new Color(1f, 0.6f, 0.6f) : tint * _tintNow;
                if (u.Rare) AnimateRare(ev, u, dt);
                UiKit.SetFill(ev.Hp, (float)u.HpFrac);
                UiKit.SetFill(ev.Shield, (float)(u.Shield / u.MaxHp / Balance.ShieldFraction));
                AnimateBurn(ev, dt);
            }
            var remove = _remove;
            remove.Clear();
            foreach (var kv in _enemies)
            {
                if (seen.Contains(kv.Key)) continue;
                var ev = kv.Value;
                bool killed = ev.U != null && !ev.U.Alive; // wipes, migrations and stage resets just fade out as before
                if (killed && ev.DriftX == 0) { ev.DriftX = Mathf.Clamp((FieldRight + DockGap - ev.X - EnemyArtH * ev.Scale / 2f) / 0.35f, 1f, ev.Boss ? 40f : 90f); Poof(ev); } // first frame of death: puff + coin
                ev.Dying += dt;
                if (ev.DriftX == 0)
                {
                    ev.Sprite.color = new Color(1, 1, 1, Mathf.Clamp01(1 - ev.Dying * 4));
                    ev.Root.anchoredPosition += new Vector2(0, 40 * dt);
                    if (ev.Dying > 0.25f) { Destroy(ev.Root.gameObject); remove.Add(kv.Key); }
                    continue;
                }
                // knocked up and back, tipping over, then gone — a kill should read as a kill, not a fade
                float d = ev.Dying;
                ev.Sprite.color = new Color(1, 1, 1, Mathf.Clamp01(1f - d * 2.9f));
                ev.Root.anchoredPosition += new Vector2(ev.DriftX * dt, (120f - 600f * d) * dt);
                ev.Sprite.rectTransform.localEulerAngles = new Vector3(0, 0, -Mathf.Min(70f, d * 260f));
                if (d > 0.35f) { Destroy(ev.Root.gameObject); remove.Add(kv.Key); }
            }
            foreach (var id in remove) _enemies.Remove(id);
            AnimateFrameFx(dt);
            AnimateSway();
            AnimateCritters(dt, _rt.rect.width / Zoom);
            AnimateFlagPop(dt);
            AnimateEnding(dt);
            UpdateDayNight(dt);
            UpdateGoalBadge();

            // floating numbers
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                f.T += dt;
                // readable for its whole time, then gone quickly. The outline is four copies drawn over each other: at half
                // strength they stay darker than the letter, a black smear on a light desktop, so it leaves first
                var c = f.Text.color; c.a = Mathf.Clamp01((FloatTime - f.T) / 0.15f); f.Text.color = c;
                if (c.a < 1f || !f.Solid) { f.Solid = c.a >= 1f; UiKit.SetOutline(f.Text, new Color(0, 0, 0, FloatOutline * c.a * c.a)); }
                if (f.T > FloatTime)
                {
                    f.Text.gameObject.SetActive(false);
                    _floaterPool.Push(f.Text);
                    _floaters.RemoveAt(i);
                }
            }

            SpreadFloaters();

            // projectiles fly in a small arc and vanish
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                p.T += dt;
                float k = Mathf.Clamp01(p.T / p.Dur);
                var pos = Vector2.Lerp(p.From, p.To, k);
                pos.y += Mathf.Sin(k * Mathf.PI) * p.Arc;
                p.Img.rectTransform.anchoredPosition = pos;
                if (p.Spin != null) { var sp = SpriteFactory.Get(p.Spin[(int)(p.T / 0.07f) % p.Spin.Length]); if (sp != null) p.Img.sprite = sp; }
                if (p.Fade) p.Img.color = new Color(1, 1, 1, Mathf.Clamp01(2f - 2f * k));
                if (k >= 1f) { Destroy(p.Img.gameObject); _projectiles.RemoveAt(i); }
            }

            // cart
            bool cart = G.CartVisible;
            if (_cart.gameObject.activeSelf != cart) _cart.gameObject.SetActive(cart);
            if (cart)
            {
                float frac = (float)(G.CartVisibleTimer / Balance.CartVisibleTime);
                var crt = _cart.GetComponent<RectTransform>();
                crt.anchoredPosition = new Vector2(Mathf.Lerp(SceneOffset + 100 * Zoom, ClearOfDock(DesignWidth - 40, 30), frac), (GroundY + 108) * Zoom + Mathf.Abs(Mathf.Sin(Time.time * 6)) * 3); // over the skill icons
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
                prt.anchoredPosition = new Vector2(Mathf.Lerp(SceneOffset + 30 * Zoom, ClearOfDock(DesignWidth - 30, _pupW * Zoom / 2f), k), (GroundY - 6) * Zoom + Mathf.Abs(Mathf.Sin(Time.time * 9)) * 4);
            }

            _uiTimer -= dt;
            if (_uiTimer <= 0) { _uiTimer = 0.1f; RefreshLabels(); }
        }

    }
}
