using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>The side-scrolling battlefield strip: party on the left, enemies on the right.</summary>
    public sealed class BattleView : MonoBehaviour
    {
        private const float GroundY = 74f;
        private const float HeroScale = 3f;
        private const float EnemyScale = 3f;
        private const float BossScale = 5f;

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
        private Button _cart;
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
            _flash = UiKit.Image("Flash", _rt, new Color(1, 1, 1, 0));
            UiKit.Place(_flash.rectTransform, 0, 0, 1, 1);

            for (int i = 0; i < Order.Length; i++) _heroes[(int)Order[i]] = MakeHero(Order[i], HeroX[i]);

            var band = UiKit.Image("HeaderBand", _rt, new Color(0.08f, 0.06f, 0.1f, 0.45f));
            UiKit.Place(band.rectTransform, 0, 1, 1, 1, 0, -54, 0, 0);
            _header = UiKit.Text("Header", _rt, "", 16, TextAnchor.UpperLeft);
            UiKit.Place(_header.rectTransform, 0, 1, 1, 1, 10, -30, 180, 6);
            _header.horizontalOverflow = HorizontalWrapMode.Overflow;
            _sub = UiKit.Text("Sub", _rt, "", 12, TextAnchor.UpperLeft, UiKit.Hex("e8dcef"));
            UiKit.Place(_sub.rectTransform, 0, 1, 1, 1, 10, -50, 180, 30);
            // zone progress: one pip per stage, the current one fills as enemies fall
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i] = UiKit.Image("Pip", _rt, UiKit.WithAlpha(Color.black, 0.45f));
                UiKit.PlaceAt(_pips[i].rectTransform, 0, 1, 300 + i * 17, -20, 14, 6, 0, 0.5f);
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
            _cart.gameObject.SetActive(false);

            ApplyBiome();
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

        private static float SlotX(int slot)
        {
            if (slot < EnemyX.Length) return EnemyX[slot];
            return EnemyX[EnemyX.Length - 1] + 70 + 60 * (slot - EnemyX.Length); // extras queue up behind
        }

        private EnemyView MakeEnemy(Unit u, int slotHint)
        {
            var v = new EnemyView { Id = u.SpawnId, Boss = u.IsBoss };
            v.Slot = u.IsBoss ? -1 : FreeSlot();
            v.X = u.IsBoss ? 530 : SlotX(v.Slot);
            v.Root = UiKit.Rect("Enemy", _actors);
            float scale = u.IsBoss ? BossScale : u.IsMinion ? EnemyScale * 0.8f : EnemyScale;
            UiKit.PlaceAt(v.Root, 0, 0, v.X, GroundY + 36, 16 * scale, 16 * scale + 20, 0.5f, 0);
            v.Sprite = UiKit.Icon("Sprite", v.Root, "enemy_" + u.SpriteKey, scale);
            var srt = v.Sprite.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0);
            srt.pivot = new Vector2(0.5f, 0);
            srt.anchoredPosition = Vector2.zero;
            if (SpriteFactory.FacesRight(u.SpriteKey)) srt.localScale = new Vector3(-1, 1, 1);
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
            string icon = u.Trait == EnemyTrait.Armored ? "prop_armor" : u.Trait == EnemyTrait.Poison ? "prop_poison" : null;
            if (icon != null)
            {
                var ic = UiKit.Icon("Trait", hpBg.transform, icon, 2);
                UiKit.PlaceAt(ic.rectTransform, 0, 0.5f, -8, 0, 12, 12);
            }
            return v;
        }

        /// <summary>Places props from their fractions; sky props spread over whatever height the window has.</summary>
        private void LayoutDecor()
        {
            var size = _rt.rect.size;
            if (size.x == _laidOutFor.x && size.y == _laidOutFor.y) return;
            _laidOutFor = size;
            float skyLow = GroundY + 95, skyHigh = Mathf.Max(skyLow + 70, size.y - 70); // stay under the header
            for (int i = 0; i < _decor.Count; i++)
            {
                bool sky = i >= 10;
                float y = sky ? skyLow + _decorFy[i] * (skyHigh - skyLow) : 2 + _decorFy[i];
                _decor[i].anchoredPosition = new Vector2(_decorFx[i] * size.x, y);
            }
        }

        private Color _skyBase = Color.white;

        /// <summary>Within a biome the sky drifts from morning to dusk zone by zone, so long biomes still change.</summary>
        private void ApplyTimeOfDay()
        {
            if (_biomeKey == "sewer") { _sky.color = _skyBase; return; } // underground
            int k = (G.S.Zone - 1) % BiomeDef.ZonesPerBiome;
            float t = k / (float)Mathf.Max(1, BiomeDef.ZonesPerBiome - 1);
            Color c = _skyBase;
            if (t < 0.25f) c = Color.Lerp(new Color(1f, 0.86f, 0.7f), _skyBase, 0.72f + t / 0.25f * 0.28f);        // morning glow
            else if (t > 0.6f) c = Color.Lerp(_skyBase, new Color(0.98f, 0.62f, 0.5f), (t - 0.6f) / 0.4f * 0.55f); // toward dusk
            _sky.color = c;
        }

        private void ApplyBiome()
        {
            var b = BiomeDef.ForZone(G.S.Zone);
            if (b.Key == _biomeKey) { ApplyTimeOfDay(); return; }
            _biomeKey = b.Key;
            string sky, ground;
            string[] groundDeco, skyDeco;
            switch (b.Key)
            {
                case "mushroom": sky = "4b3b6b"; ground = "4f6a34"; groundDeco = new[] { "deco_mushroom", "deco_grass", "deco_mushroom" }; skyDeco = new[] { "deco_star" }; break;
                case "sewer": sky = "2a3436"; ground = "46544a"; groundDeco = new[] { "deco_rock", "deco_pipe" }; skyDeco = new[] { "deco_drip", "deco_pipe" }; break;
                case "catcastle": sky = "6f5f8f"; ground = "8a7a6a"; groundDeco = new[] { "deco_brick", "deco_rock" }; skyDeco = new[] { "deco_banner", "deco_brick" }; break;
                case "owltower": sky = "1c2444"; ground = "3a3a58"; groundDeco = new[] { "deco_brick", "deco_rock" }; skyDeco = new[] { "deco_star", "deco_star", "deco_star", "deco_star", "deco_star", "deco_moon" }; break; // one moon
                default: sky = "8fcff0"; ground = "6aa84f"; groundDeco = new[] { "deco_grass", "deco_flower", "deco_rock" }; skyDeco = new[] { "deco_cloud" }; break;
            }
            Color hill;
            switch (b.Key)
            {
                case "mushroom": hill = new Color(0.55f, 0.5f, 0.75f); break;
                case "sewer": hill = Color.clear; break; // underground: no horizon
                case "catcastle": hill = new Color(0.85f, 0.78f, 0.95f); break;
                case "owltower": hill = new Color(0.3f, 0.36f, 0.6f); break;
                default: hill = Color.white; break;
            }
            for (int i = 0; i < _hills.Count; i++)
            {
                var img = _hills[i].GetComponent<Image>();
                img.sprite = SpriteFactory.Get("prop_deco_hill");
                img.color = hill;
                img.enabled = hill.a > 0 && img.sprite != null;
                if (img.sprite != null) _hills[i].sizeDelta = new Vector2(img.sprite.rect.width * (4 + i % 2), img.sprite.rect.height * (3 + i % 3));
            }
            _laidOutFor = Vector2.zero;
            _skyBase = UiKit.Hex(sky);
            ApplyTimeOfDay();
            _ground.color = UiKit.Hex(ground);
            for (int i = 0; i < _decor.Count; i++)
            {
                var img = _decor[i].GetComponent<Image>();
                bool skySlot = i >= 10;
                string key = skySlot ? (skyDeco == null ? null : skyDeco[i % skyDeco.Length]) : groundDeco[i % groundDeco.Length];
                img.enabled = key != null;
                if (key == null) continue;
                img.sprite = SpriteFactory.Get("prop_" + key);
                if (img.sprite != null) _decor[i].sizeDelta = new Vector2(img.sprite.rect.width * 3, img.sprite.rect.height * 3);
            }
        }

        public void OnGameEvent(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.HeroAttack:
                {
                    var hv = _heroes[e.A];
                    if (hv != null) hv.Lunge = 0.12f;
                    long id;
                    EnemyView ev;
                    if (long.TryParse(e.S, out id) && _enemies.TryGetValue(id, out ev))
                    {
                        ev.Hurt = 0.1f;
                        var cls = (HeroClass)e.A;
                        if (hv != null && (cls == HeroClass.Slinger || cls == HeroClass.EmberMage))
                            Shoot(cls == HeroClass.Slinger ? "prop_pebble" : "prop_fireball",
                                new Vector2(hv.BaseX + 20, GroundY + 40), new Vector2(ev.X, GroundY + (ev.Boss ? 40 : 24)), cls == HeroClass.Slinger ? 0.15f : 0.25f);
                        // jitter so rapid hits do not stack into an unreadable blob
                        bool blocked = e.V <= 0; // all of it went into a shield
                        if (blocked && Time.unscaledTime - ev.LastBlocked < 0.6f) break; // one "blocked" at a time, not a pile
                        if (blocked) ev.LastBlocked = Time.unscaledTime;
                        Float(blocked ? Loc.Get("blocked") : NumberFormat.Short(e.V), new Vector2(ev.X + Random.Range(-22f, 22f), GroundY + (ev.Boss ? 90 : 56) + Random.Range(-6f, 14f)),
                            blocked ? new Color(0.6f, 0.85f, 1f) : Color.white);
                    }
                    break;
                }
                case GameEventType.HeroHurt:
                {
                    var hv = _heroes[e.A];
                    if (hv != null) hv.Hurt = 0.15f;
                    break;
                }
                case GameEventType.HeroHealed:
                {
                    var hv = _heroes[e.A];
                    if (hv != null)
                    {
                        Float("+" + NumberFormat.Short(e.V), new Vector2(hv.BaseX, GroundY + 72), UiKit.Good);
                        Shoot("prop_sparkle", new Vector2(_heroes[(int)HeroClass.Herbalist].BaseX, GroundY + 60), new Vector2(hv.BaseX, GroundY + 50), 0.3f);
                    }
                    break;
                }
                case GameEventType.HeroRevived:
                {
                    var hv = _heroes[e.A];
                    if (hv != null) Float("♥", new Vector2(hv.BaseX, GroundY + 80), UiKit.Good);
                    break;
                }
                case GameEventType.EnemyKilled:
                    Float("+" + NumberFormat.Short(e.V) + " G", new Vector2(560, GroundY + 110), UiKit.Accent);
                    break;
                case GameEventType.NewZone:
                case GameEventType.Prestige:
                    ApplyBiome();
                    break;
                case GameEventType.BossSlamWindup:
                {
                    EnemyView ev;
                    long id;
                    if (long.TryParse(e.S, out id) && _enemies.TryGetValue(id, out ev))
                        Float("!", new Vector2(ev.X, GroundY + 118), UiKit.Accent);
                    break;
                }
                case GameEventType.BossSlam:
                    _shake = Mathf.Max(_shake, 0.25f);
                    for (int k = 0; k < 4; k++)
                    {
                        float x = 120 + k * 90;
                        Shoot("prop_sparkle", new Vector2(x + 30, GroundY + 4), new Vector2(x - 10, GroundY + 26), 0.3f);
                    }
                    break;
                case GameEventType.BossKilled:
                    _shake = 0.35f;
                    _flash.color = new Color(1, 1, 0.85f, 0.45f);
                    break;
                case GameEventType.HeroMilestone:
                {
                    var hv = _heroes[e.A];
                    if (hv == null) break;
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * Mathf.PI / 3f;
                        var from = new Vector2(hv.BaseX, GroundY + 30);
                        Shoot("prop_sparkle", from, from + new Vector2(Mathf.Sin(ang) * 40f, 30f + Mathf.Sin(ang + 1.57f) * 40f), 0.45f);
                    }
                    Float("★", new Vector2(hv.BaseX, GroundY + 90), UiKit.Accent);
                    break;
                }
            }
        }

        private void Shoot(string sprite, Vector2 from, Vector2 to, float dur)
        {
            if (_projectiles.Count > 24) return;
            var img = UiKit.Icon("Proj", _fx, sprite, 3);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
            img.rectTransform.anchoredPosition = from;
            _projectiles.Add(new Projectile { Img = img, From = from, To = to, Dur = dur });
        }

        private void Float(string text, Vector2 pos, Color c)
        {
            if (_floaters.Count > 40) return;
            // nudge up past fresh numbers at the same spot so simultaneous hits don't print on top of each other
            for (int tries = 0; tries < 4; tries++)
            {
                bool clash = false;
                foreach (var f in _floaters)
                    if (f.T < 0.35f && Mathf.Abs(f.Start.x - pos.x) < 44f && Mathf.Abs(f.Start.y - pos.y) < 13f) { clash = true; break; }
                if (!clash) break;
                pos.y += 14f;
            }
            Text t = _floaterPool.Count > 0 ? _floaterPool.Pop() : null;
            if (t == null)
            {
                t = UiKit.Text("Float", _fx, "", 13, TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0, 0, 0, 0.8f);
            }
            t.gameObject.SetActive(true);
            t.text = text;
            t.color = c;
            UiKit.PlaceAt(t.rectTransform, 0, 0, pos.x, pos.y, 120, 20);
            _floaters.Add(new Floater { Text = t, T = 0, Start = pos });
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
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
                var p = ev.Root.anchoredPosition;
                p.x = ev.X;
                p.y = Mathf.MoveTowards(p.y, GroundY - 4, 220 * dt); // hop down into place (never crosses a neighbour)
                ev.Root.anchoredPosition = p;
                Color tint = Color.white;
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
                crt.anchoredPosition = new Vector2(Mathf.Lerp(120, 700, frac), GroundY + 60 + Mathf.Abs(Mathf.Sin(Time.time * 6)) * 3);
            }

            _uiTimer -= dt;
            if (_uiTimer <= 0) { _uiTimer = 0.1f; RefreshLabels(); }
        }

        private void RefreshLabels()
        {
            var s = G.S;
            int zone = s.Zone, sub = (s.Stage - 1) % Balance.StagesPerZone + 1;
            bool boss = Game.IsBossStage(s.Stage);
            string head = Loc.F("zone_stage", zone, sub) + "  " + Loc.BiomeName(zone);
            if (boss) head += "  " + UiKit.Rich(Loc.Get("boss"), UiKit.BadText);
            UiKit.SetText(_header, head);
            string sub2 = s.Farming && s.AutoPush ? Loc.F("farming", NumberFormat.Duration(s.FarmTimer)) : "";
            if (!s.AutoPush) sub2 = Loc.Get("push_off");
            if (sub2 == "" && G.Rushing) sub2 = UiKit.Rich(Loc.Get("rushing"), UiKit.Hex("bdf5ab"));
            if (sub2 == "") sub2 = Goals.Describe(G);
            UiKit.SetText(_sub, sub2);
            UiKit.SetText(_frenzy, G.FrenzyTimer > 0 ? Loc.F("frenzy", NumberFormat.Duration(G.FrenzyTimer)) : "");
            int subStage = (s.Stage - 1) % Balance.StagesPerZone; // 0-based
            for (int i = 0; i < _pips.Length; i++)
            {
                float f = i < subStage ? 1f : i > subStage ? 0f
                    : boss ? (G.Enemies.Count > 0 ? 1f - (float)G.Enemies[0].HpFrac : 0f)
                    : Mathf.Clamp01(G.KillsThisStage / (float)G.KillsNeeded);
                UiKit.SetFill(_pipFill[i], f);
                _pipFill[i].color = i == _pips.Length - 1 ? UiKit.Bad : UiKit.Accent;
            }
            bool showBoss = boss && G.BossSpawned;
            if (_bossBar.gameObject.activeSelf != showBoss) _bossBar.gameObject.SetActive(showBoss);
            if (showBoss) UiKit.SetFill(_bossFill, (float)(G.BossTimer / Balance.BossTimeLimit));
            UiKit.SetButton(_push, s.AutoPush ? Loc.Get("push_on") : Loc.Get("push_off"), true);
            for (int i = 0; i < _skills.Length; i++)
            {
                bool unlocked = G.SkillUnlocked(i);
                if (_skills[i].gameObject.activeSelf != unlocked)
                {
                    _skills[i].gameObject.SetActive(unlocked);
                    // pack the unlocked buttons against the Advance button
                    for (int j = 0, slot = 0; j < _skills.Length; j++)
                    {
                        int jj = _skills.Length - 1 - j;
                        if (!G.SkillUnlocked(jj)) continue;
                        UiKit.PlaceAt(_skills[jj].GetComponent<RectTransform>(), 1, 1, -124 - slot * 98, -8, 94, 24, 1, 1);
                        slot++;
                    }
                }
                if (!unlocked) continue;
                string name = Loc.Get("skill_" + i);
                string label;
                Color col;
                if (s.SkillActive[i] > 0) { label = name + " " + (int)System.Math.Ceiling(s.SkillActive[i]) + "s"; col = UiKit.Hex("4f8a3c"); }
                else if (s.SkillCooldown[i] > 0) { label = name + " " + NumberFormat.Clock(s.SkillCooldown[i]); col = UiKit.BtnOffColor; }
                else { label = name + "!"; col = UiKit.Hex("a8762a"); }
                UiKit.SetButton(_skills[i], label, s.SkillActive[i] <= 0 && s.SkillCooldown[i] <= 0);
                _skills[i].GetComponent<Image>().color = col;
            }
            ApplyBiome();
        }
    }
}
