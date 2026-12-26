using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // Life on the strip (G2 game feel, R6 liveliness): the heroes' frames (breathing, walking, a happy face), what they do
    // while they wait (look back, hop, cheer), the frenzy glow, burning enemies, level-up arrows, frame effects (kill
    // smoke), swaying grass and the little animals that live in the world.
    public sealed partial class BattleView
    {
        private sealed class HeroLife
        {
            public Sprite Breathe, Happy, Cheer, Windup, Blink, BreatheBlink, Sit;
            public float NextBlink = 2f, BlinkT; // eyes shut for a moment every few seconds (12-25)
            public float AtkShow;                // the strike frame stays a beat longer than the lunge
            public bool CursorOn;                // the cursor is on this hero right now
            public float PetT, PetRest;          // a pleased little hop when the cursor arrives, then a rest before the next
            public Sprite[] Walk;
            public Image Glow;
            public float SinceAttack = 9f;   // seconds since this hero last struck (idle acts only in a lull)
            public float NextIdle;           // seconds until the next idle act
            public int IdleKind;             // 0 none, 1 look back, 2 hop, 3 cheer, 4 sit down (where C has the frame)
            public float IdleT, IdleDur;
            public float HappyT;             // happy face (boss kill, idle cheer)
            public float LastLevelFx = -9f;  // level-up arrow at most once a second per hero
        }

        private readonly HeroLife[] _life = new HeroLife[Game.MaxPartySlots];

        /// <summary>The hero's frames for its current hat (C: _breathe, _walk0..3, _happy; a bare head under a cosmetic hat).</summary>
        private void LoadHeroFrames(int i, int hat)
        {
            var hv = _heroes[i];
            var l = Life(i);
            var h = G.SlotClass(i);
            var m = G.SlotMember(i); // the rat in this slot: its own fur, hair and eyes
            hv.Idle = PartyTab.HeroFrame(h, "", hat, m);
            hv.Attack = PartyTab.HeroFrame(h, "_atk", hat, m) ?? hv.Idle;
            l.Windup = PartyTab.HeroFrame(h, "_windup", hat, m);
            l.Blink = PartyTab.HeroFrame(h, "_blink", hat, m);
            l.Breathe = PartyTab.HeroFrame(h, "_breathe", hat, m);
            l.BreatheBlink = PartyTab.HeroFrame(h, "_breathe_blink", hat, m) ?? l.Blink;
            l.Happy = PartyTab.HeroFrame(h, "_happy", hat, m);
            l.Sit = PixelArt.Get("hero_" + HeroDef.Get(h).Key + "_sit") != null ? PartyTab.HeroFrame(h, "_sit", hat, m) : null; // C (#189): null until that art is in
            l.Cheer = PartyTab.HeroFrame(h, "_cheer", hat, m) ?? l.Happy; // C: arms up (G3), else the happy face
            var w0 = PartyTab.HeroFrame(h, "_walk0", hat, m);
            l.Walk = w0 == null ? null : new[] { w0, PartyTab.HeroFrame(h, "_walk1", hat, m) ?? w0, PartyTab.HeroFrame(h, "_walk2", hat, m) ?? w0, PartyTab.HeroFrame(h, "_walk3", hat, m) ?? w0 };
        }

        private float _rareSparkle;

        /// <summary>A golden runaway (12-25): skips on the spot, throws sparkles, and flickers in its last three seconds.</summary>
        private void AnimateRare(EnemyView ev, Unit u, float dt)
        {
            var p = ev.Root.anchoredPosition;
            p.y = GroundY - 4 + Mathf.Round(Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 3f) * EnemyScale;
            ev.Root.anchoredPosition = p;
            if (u.FleeTimer < 3.0) { var c = ev.Sprite.color; c.a = Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? 1f : 0.45f; ev.Sprite.color = c; }
            _rareSparkle -= dt;
            if (_rareSparkle > 0) return;
            _rareSparkle = 0.22f;
            var at = new Vector2(p.x + Random.Range(-14f, 14f), GroundY + Random.Range(8f, 34f));
            Shoot("prop_sparkle", at, at + new Vector2(Random.Range(-10f, 10f), 16f), 0.45f);
        }

        /// <summary>Preview and tests: pretend the cursor is here (screen pixels, y up). Null = ask the window.</summary>
        public static Vector2? CursorOverride;
        private readonly Vector3[] _petCorners = new Vector3[4];
        private bool _cursorKnown;
        private float _cursorX, _cursorY;

        /// <summary>Where the cursor is this frame (once a frame, before the heroes are animated). Read from the window,
        /// so it works while another app has the focus (the game sits beside your work).</summary>
        private void ReadCursor()
        {
            int cx, cy;
            if (CursorOverride.HasValue) { _cursorKnown = true; _cursorX = CursorOverride.Value.x; _cursorY = CursorOverride.Value.y; }
            else if (WindowTools.TryCursorClient(out cx, out cy)) { _cursorKnown = true; _cursorX = cx; _cursorY = cy; }
            else _cursorKnown = false;
        }

        /// <summary>Is the cursor on this rectangle? (12-25: the rats notice the cursor — a happy face and a small hop.)</summary>
        private bool CursorOver(RectTransform rt)
        {
            if (!_cursorKnown || rt == null) return false;
            rt.GetWorldCorners(_petCorners);
            return _cursorX >= _petCorners[0].x && _cursorX <= _petCorners[2].x && _cursorY >= _petCorners[0].y && _cursorY <= _petCorners[2].y;
        }

        private HeroLife Life(int i)
        {
            if (_life[i] == null) _life[i] = new HeroLife { NextIdle = 4f + i * 2.3f, NextBlink = 1.5f + i * 0.9f };
            return _life[i];
        }

        /// <summary>
        /// One hero's frame and lift this frame: ending cheer > attack > walk cycle > happy > breathing. While nothing happens (no strike for
        /// a while, not marching) each hero now and then looks back, hops or cheers, on its own clock. Frenzy: fast hops.
        /// Returns the lift in actor units; sets the frame and facing.
        /// </summary>
        private float AnimateHero(int i, HeroView hv, Unit u, bool walking, bool atk, float dt)
        {
            var l = Life(i);
            l.SinceAttack += dt;
            l.HappyT = Mathf.Max(0, l.HappyT - dt);
            bool frenzy = G.FrenzyTimer > 0;
            float lift = 0f, face = 1f;
            Sprite frame = hv.Idle;
            float beat = (float)System.Math.Max(0.2, u.Interval);
            l.AtkShow = atk ? Mathf.Min(0.2f, beat * 0.4f) : Mathf.Max(0, l.AtkShow - dt);
            // wind-up: the tool goes back just before the blow lands (12-25: a strike was one frame for 0.12 s)
            bool windup = l.Windup != null && u.Alive && !walking && _enemies.Count > 0 && u.Cooldown > 0 && u.Cooldown < System.Math.Min(0.16, beat * 0.3);
            if (!u.Alive) { l.IdleKind = 0; frame = hv.Idle; }
            else if (CheerLift(i) >= 0f) { l.IdleKind = 0; lift = CheerLift(i); frame = l.Cheer ?? hv.Idle; } // the ending scene: over a march or a blow
            else if (atk || (l.AtkShow > 0 && !walking)) { l.IdleKind = 0; frame = hv.Attack; } // the strike stays a beat after the lunge
            else if (walking)
            {
                l.IdleKind = 0;
                if (l.Walk != null) { frame = l.Walk[(int)(_walk / 0.12f + i) % 4]; lift = Mathf.Abs(Mathf.Sin(_walk * 13f + i)) < 0.5f ? HeroScale : 0f; }
                else lift = Mathf.Abs(Mathf.Sin((_walk * 9f) + i)) * 5f;
            }
            else if (windup) { l.IdleKind = 0; frame = l.Windup; }
            else
            {
                // idle acts in a lull
                if (l.IdleKind == 0 && l.SinceAttack > 1.5f && !frenzy)
                {
                    l.NextIdle -= dt;
                    if (l.NextIdle <= 0)
                    {
                        l.IdleKind = 1 + Random.Range(0, l.Sit != null ? 4 : 3);
                        l.IdleT = 0;
                        l.IdleDur = l.IdleKind == 1 ? 1.1f : l.IdleKind == 2 ? 0.5f : l.IdleKind == 3 ? 1.3f : 3f; // a blow or a march gets it back on its feet
                        l.NextIdle = Random.Range(6f, 14f);
                    }
                }
                if (l.IdleKind != 0)
                {
                    l.IdleT += dt;
                    float k = l.IdleT / l.IdleDur;
                    if (l.IdleKind == 1) face = k > 0.15f && k < 0.85f ? -1f : 1f;                                  // look back
                    else if (l.IdleKind == 2) lift = Mathf.Round(Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 5f) * HeroScale; // a little hop
                    else if (l.IdleKind == 3) { l.HappyT = Mathf.Max(l.HappyT, 0.05f); lift = k < 0.5f ? Mathf.Round(Mathf.Sin(k * 2f * Mathf.PI) * 3f) * HeroScale : 0f; } // cheer
                    if (l.IdleT >= l.IdleDur) l.IdleKind = 0;
                }
                // the cursor came to say hello: a happy face and one small hop, then a rest
                bool over = CursorOver(hv.Sprite.rectTransform);
                l.PetRest = Mathf.Max(0, l.PetRest - dt);
                if (over && !l.CursorOn && l.PetRest <= 0) { l.PetT = 0.4f; l.PetRest = 2.5f; l.IdleKind = 0; }
                l.CursorOn = over;
                if (over) l.HappyT = Mathf.Max(l.HappyT, 0.6f);
                if (l.PetT > 0) { l.PetT = Mathf.Max(0, l.PetT - dt); lift = Mathf.Round(Mathf.Sin((1f - l.PetT / 0.4f) * Mathf.PI) * 4f) * HeroScale; }
                if (frenzy) lift = Mathf.Round(Mathf.Abs(Mathf.Sin(Time.time * 12f + i * 0.9f)) * 4f) * HeroScale; // the cheese smell: bouncy
                bool breathIn = Mathf.Repeat(Time.time * 1f + i * 0.29f, 1f) < 0.5f; // 0.5 s each (C)
                // a blink every few seconds, each hero on its own clock
                l.BlinkT = Mathf.Max(0, l.BlinkT - dt);
                l.NextBlink -= dt;
                if (l.NextBlink <= 0) { l.BlinkT = 0.13f; l.NextBlink = Random.Range(2.5f, 6f); }
                if (l.HappyT > 0 && l.Happy != null) frame = l.IdleKind == 3 && l.Cheer != null ? l.Cheer : l.Happy; // idle cheer: tool held high
                else if (l.IdleKind == 4 && l.Sit != null) frame = l.Sit;
                else if (l.BlinkT > 0 && l.Blink != null) frame = breathIn && l.Breathe != null ? (l.BreatheBlink ?? l.Blink) : l.Blink;
                else if (l.Breathe != null) frame = breathIn ? l.Breathe : hv.Idle;
                else if (breathIn && lift == 0) lift = HeroScale; // no breathing frame: one art pixel up
            }
            if (frame != null && hv.Sprite.sprite != frame) hv.Sprite.sprite = frame;
            var sc = hv.Sprite.rectTransform.localScale;
            if (sc.x != face) hv.Sprite.rectTransform.localScale = new Vector3(face, sc.y, 1);
            // frenzy: warm light under the feet
            if (frenzy && u.Alive)
            {
                if (l.Glow == null)
                {
                    l.Glow = UiKit.Image("Glow", hv.Root, Color.white);
                    l.Glow.sprite = WorldArt.Glow();
                    var g = l.Glow.rectTransform;
                    g.anchorMin = g.anchorMax = new Vector2(0.5f, 0); g.pivot = new Vector2(0.5f, 0.5f);
                    g.sizeDelta = new Vector2(l.Glow.sprite.rect.width * HeroScale, l.Glow.sprite.rect.height * HeroScale);
                    g.SetAsFirstSibling();
                }
                if (!l.Glow.gameObject.activeSelf) l.Glow.gameObject.SetActive(true);
                l.Glow.rectTransform.anchoredPosition = new Vector2(0, 2 * HeroScale - lift); // stays on the ground while the hero hops
                l.Glow.color = new Color(1f, 0.78f, 0.3f, 0.75f + 0.2f * Mathf.Sin(Time.time * 8f + i));
            }
            else if (l.Glow != null && l.Glow.gameObject.activeSelf) l.Glow.gameObject.SetActive(false);
            return lift;
        }

        /// <summary>A hero struck: no idle act for a while.</summary>
        private void HeroStruck(int i) { var l = Life(i); l.SinceAttack = 0; l.IdleKind = 0; }

        /// <summary>A boss went down: everyone alive is happy for a moment.</summary>
        private void PartyHappy(float seconds) { for (int i = 0; i < _life.Length; i++) Life(i).HappyT = Mathf.Max(Life(i).HappyT, seconds); }

        /// <summary>Level up (auto training included): a small green arrow rises over the head — once a second per hero at most.</summary>
        private void LevelUpFx(int i)
        {
            var hv = _heroes[i];
            if (hv == null || !hv.Root.gameObject.activeInHierarchy) return;
            var l = Life(i);
            if (Time.unscaledTime - l.LastLevelFx < 1f) return;
            l.LastLevelFx = Time.unscaledTime;
            var head = new Vector2(hv.BaseX, GroundY + 74);
            Shoot(ArtOr("fx_levelup", "cue_arrow_up"), head, head + new Vector2(0, 22), 0.6f, HeroScale, 0f, true);
        }

        // ---- enemies: burning (keyword burn) ----
        private void AnimateBurn(EnemyView ev, float dt)
        {
            bool burning = ev.U != null && ev.U.Alive && ev.U.BurnTimer > 0;
            if (!burning) { if (ev.Flame != null && ev.Flame.gameObject.activeSelf) ev.Flame.gameObject.SetActive(false); return; }
            if (ev.Flame == null)
            {
                ev.Flame = UiKit.Image("Flame", ev.Root, Color.white);
                var f = ev.Flame.rectTransform;
                f.anchorMin = f.anchorMax = new Vector2(0.5f, 0); f.pivot = new Vector2(0.5f, 0);
            }
            if (!ev.Flame.gameObject.activeSelf) ev.Flame.gameObject.SetActive(true);
            ev.BurnPop = Mathf.Max(0, ev.BurnPop - dt);
            float s = (ev.BurnPop > 0 ? 2f : 1f) * EnemyScale; // enemy-sized art pixels; flares up when lit
            int flick = (int)(Time.time / 0.1f + ev.Id) % 2;
            if (_flames == null) _flames = PixelArt.Get("fx_burn_0") != null ? new[] { SpriteFactory.Get("fx_burn_0"), SpriteFactory.Get("fx_burn_1") } : new[] { WorldArt.Flame(0), WorldArt.Flame(1) };
            var sp = _flames[flick];
            ev.Flame.sprite = sp;
            var r = ev.Flame.rectTransform;
            r.sizeDelta = new Vector2(sp.rect.width * s, sp.rect.height * s);
            float body = ev.Sprite != null && ev.Sprite.sprite != null ? ev.Sprite.sprite.rect.height * (ev.Boss ? BossScale : EnemyScale) * ev.ArtRatio : EnemyArtH * EnemyScale;
            r.anchoredPosition = new Vector2((ev.Boss ? 10f : 5f) * EnemyScale, // its back, clear of the face
                 Mathf.Round(body * 0.3f / EnemyScale) * EnemyScale); // licking up its body
        }

        private static Sprite[] _flames; // C's fx_burn frames, or the older drawn ones

        // ---- frame effects (kill smoke) ----
        private sealed class FrameFx { public Image Img; public Sprite[] Frames; public float T, Step; }
        private readonly List<FrameFx> _frameFx = new List<FrameFx>();

        /// <summary>The first of these that is drawn (C's newer effect art where it is in, else what was there before).</summary>
        private static string ArtOr(string wanted, string fallback) { return PixelArt.Get(wanted) != null ? wanted : fallback; }
        private static readonly string[] CoinSpin = { "fx_coin_0", "fx_coin_1", "fx_coin_2", "fx_coin_3" };

        /// <summary>A puff of smoke: C's fx_poof frames, or the older hd_fx_smoke.</summary>
        private void Puff(Vector2 at, float scale) { PlayFrames(PixelArt.Get("fx_poof_0") != null ? "fx_poof_" : "hd_fx_smoke", 3, at, 0.08f, scale); }

        private void PlayFrames(string prefix, int count, Vector2 at, float step, float scale)
        {
            if (_frameFx.Count > 12) return;
            var frames = new Sprite[count];
            for (int k = 0; k < count; k++) frames[k] = SpriteFactory.Get(prefix + k);
            if (frames[0] == null) return;
            var img = UiKit.Image("FrameFx", _fx, Color.white);
            img.sprite = frames[0];
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0);
            r.sizeDelta = new Vector2(frames[0].rect.width * scale, frames[0].rect.height * scale);
            r.anchoredPosition = at;
            _frameFx.Add(new FrameFx { Img = img, Frames = frames, Step = step });
        }

        private void AnimateFrameFx(float dt)
        {
            for (int i = _frameFx.Count - 1; i >= 0; i--)
            {
                var f = _frameFx[i];
                f.T += dt;
                int k = (int)(f.T / f.Step);
                if (k >= f.Frames.Length) { Destroy(f.Img.gameObject); _frameFx.RemoveAt(i); continue; }
                if (f.Frames[k] != null) f.Img.sprite = f.Frames[k];
            }
        }

        // ---- the world: swaying grass and flowers, little animals ----
        private sealed class Sway { public Image Img; public Sprite A, B; public float Phase; }
        private readonly List<Sway> _sway = new List<Sway>();

        /// <summary>A ground decoration with a second frame (C "_b") rocks between the two, each on its own beat.</summary>
        private void AddSway(Image img, string key, float phase)
        {
            var b = PixelArt.Get(key + "_b") != null ? SpriteFactory.Get(key + "_b") : null; // rocks, puddles and grates have no second frame: not a missing sprite
            if (b == null || img.sprite == null) return;
            _sway.Add(new Sway { Img = img, A = img.sprite, B = b, Phase = phase });
        }

        private void AnimateSway()
        {
            float t = Time.time / 1.2f; // 0.6 s each frame (C)
            for (int i = 0; i < _sway.Count; i++)
            {
                var s = _sway[i];
                if (!s.Img) continue;
                var want = Mathf.Repeat(t + s.Phase, 1f) < 0.5f ? s.A : s.B;
                if (s.Img.sprite != want) s.Img.sprite = want;
            }
        }

        private sealed class Critter { public Image Img; public string Kind; public Sprite[] Frames; public float X, Y, T, Wait; public int Dir = 1; }
        private readonly List<Critter> _critters = new List<Critter>();
        private RectTransform _critterLayer;

        private bool Outdoors { get { return _biomeKey != "sewer" && _biomeKey != "owltower"; } }

        /// <summary>A butterfly over the camp, a snail on the grass and, now and then, a bird across the sky (C's critters).</summary>
        private void AnimateCritters(float dt, float wUnits)
        {
            if (_critterLayer == null) return;
            if (_critters.Count == 0)
            {
                _critters.Add(NewCritter("butterfly", 0.18f, 0));
                _critters.Add(NewCritter("snail", 0.6f, 0));
                _critters.Add(NewCritter("bird", 0.6f, Random.Range(8f, 20f)));
                for (int k = 0; k < 8; k++) { var f = NewCritter("firefly", 0.5f, 0); f.X = 40f + k * 97f; f.T = k * 0.37f; _critters.Add(f); }
            }
            float feet = GroundY - U;
            foreach (var c in _critters)
            {
                bool allowed = c.Kind == "snail" ? _biomeKey != "owltower" && _biomeKey != "catcastle" : c.Kind == "firefly" ? _look.Fireflies : Outdoors;
                var sp0 = c.Frames[0];
                if (!allowed || sp0 == null) { if (c.Img.gameObject.activeSelf) c.Img.gameObject.SetActive(false); continue; }
                c.T += dt;
                float step = c.Kind == "butterfly" ? 0.15f : c.Kind == "bird" ? 0.12f : 0.5f; // fireflies 0.5 s like the snail
                var sp = c.Frames[(int)(c.T / step) % 2] ?? sp0;
                float x, y;
                if (c.Kind == "butterfly")
                {
                    // flutters back and forth over the left part of the strip (the camp), bobbing
                    c.X += c.Dir * 14f * dt;
                    float lo = 20f, hi = Mathf.Max(60f, Mathf.Min(wUnits * 0.35f, SceneOffset / Zoom + 40f));
                    if (c.X > hi) c.Dir = -1; else if (c.X < lo) c.Dir = 1;
                    x = c.X; y = feet + 34f + Mathf.Sin(c.T * 2.3f) * 10f + Mathf.Sin(c.T * 7f) * 2f;
                }
                else if (c.Kind == "firefly")
                {
                    // drift slowly within 40 units over the grass, spread over the whole width
                    float span = Mathf.Max(100f, wUnits - 40f);
                    x = 20f + Mathf.Repeat(c.X + Mathf.Sin(c.T * 0.4f + c.X) * 30f, span);
                    y = feet + 8f + 16f + Mathf.Sin(c.T * 0.7f + c.X * 0.1f) * 16f;
                }
                else if (c.Kind == "snail")
                {
                    // creeps one art pixel every half second near the right end of the field, then turns around
                    if (c.X == 0) c.X = Mathf.Max(40f, SceneOffset / Zoom + DesignWidth + 30f);
                    c.X += c.Dir * 2f * U * dt - _marchStep * U; // on the march it rides past with the ground it sits on
                    if (c.X < -20f) { c.X = wUnits + 20f; c.Dir = -1; }
                    if (c.X > wUnits - 60f) c.Dir = -1; else if (c.X < SceneOffset / Zoom + DesignWidth) c.Dir = 1;
                    x = Mathf.Round(c.X / U) * U; y = feet - U;
                }
                else
                {
                    // a bird crosses right to left high over the strip, then waits a while
                    if (c.Wait > 0) { c.Wait -= dt; if (c.Img.gameObject.activeSelf) c.Img.gameObject.SetActive(false); continue; }
                    if (c.X <= 0) { c.X = wUnits + 20f; c.Y = feet + 70f + Random.Range(0f, 24f); }
                    c.X -= 90f * dt;
                    if (c.X < -20f) { c.X = 0; c.Wait = Random.Range(25f, 50f); continue; }
                    x = c.X; y = c.Y + Mathf.Sin(c.T * 3f) * 4f;
                }
                if (!c.Img.gameObject.activeSelf) c.Img.gameObject.SetActive(true);
                c.Img.sprite = sp;
                var r = c.Img.rectTransform;
                float s = U * WorldArt.UnitScale(sp);
                r.sizeDelta = new Vector2(sp.rect.width * s, sp.rect.height * s);
                // the art faces right; flip when going left (the bird always flies left)
                float face = c.Kind == "bird" ? -1f : c.Dir;
                if (r.localScale.x != face) r.localScale = new Vector3(face, 1, 1);
                r.anchoredPosition = new Vector2(Mathf.Round(x / U) * U, Mathf.Round(y / U) * U);
            }
        }

        private Critter NewCritter(string kind, float step, float wait)
        {
            var img = UiKit.Image("Critter_" + kind, _critterLayer, Color.white);
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0);
            img.gameObject.SetActive(false);
            return new Critter { Img = img, Kind = kind, Frames = new[] { SpriteFactory.Get("hd_critter_" + kind + "0"), SpriteFactory.Get("hd_critter_" + kind + "1") }, Wait = wait, X = kind == "butterfly" ? 60f : 0f };
        }

        // ---- a flag planted when a stage is cleared (G2 #5) ----
        private bool _stageCleared;
        private Image _popFlag;
        private float _popFlagT, _popFlagY;

        private void AnimateFlagPop(float dt)
        {
            if (_popFlag == null || _popFlagT <= 0) return;
            _popFlagT -= dt;
            var r = _popFlag.rectTransform;
            float k = Mathf.Clamp01(1f - _popFlagT / 0.25f); // drops in from above and lands
            float y = _popFlagY + Mathf.Round((1f - k) * 8f) * U;
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, y);
            if (_popFlagT <= 0)
            {
                r.anchoredPosition = new Vector2(r.anchoredPosition.x, _popFlagY);
                // a puff where it landed (props layer and fx layer share units; the fx layer is shifted by the scene offset)
                var at = new Vector2(r.anchoredPosition.x - SceneOffset / Zoom, _popFlagY);
                Puff(at, 1.5f);
            }
        }

        // ---- the next goal at a glance (G6): a progress ring with the party face over the signpost; words stay on hover ----
        private Image _goalRing, _goalIcon;
        public RectTransform GoalRingRect { get { return _goalRing != null && _goalRing.gameObject.activeInHierarchy ? _goalRing.rectTransform : null; } }
        private int _goalShown = -1;

        private bool _signIsHd;
        private Image _signNum;
        private int _signNumZone = -1;

        /// <summary>The zone number on the signpost: a child of whichever pooled prop is the sign right now, filling it.</summary>
        private void UpdateSignNumber()
        {
            bool show = _sign != null && _sign.gameObject.activeInHierarchy && _signIsHd;
            if (!show) { if (_signNum != null) _signNum.gameObject.SetActive(false); return; }
            if (_signNum == null)
            {
                _signNum = UiKit.Image("SignNumber", _sign.transform, Color.white);
                _signNum.raycastTarget = false;
            }
            if (_signNum.transform.parent != _sign.transform)
            {
                _signNum.transform.SetParent(_sign.transform, false);
                _signNumZone = -1;
            }
            if (G.S.Zone != _signNumZone)
            {
                _signNumZone = G.S.Zone;
                _signNum.sprite = WorldArt.SignNumber(_signNumZone);
                UiKit.Place(_signNum.rectTransform, 0, 0, 1, 1);
            }
            _signNum.gameObject.SetActive(_signNum.sprite != null);
            _signNum.color = _sign.color; // dusk and night tint like the sign itself
        }

        private void UpdateGoalBadge()
        {
            UpdateSignNumber();
            if (_sign == null || !_sign.gameObject.activeInHierarchy || _props == null) { if (_goalRing != null) _goalRing.gameObject.SetActive(false); return; }
            var goal = Goals.Next(G);
            bool any = goal.Cost < double.MaxValue && !double.IsNaN(goal.Cost);
            if (_goalRing == null)
            {
                _goalRing = UiKit.Image("GoalRing", _props, Color.white, true);
                _goalRing.rectTransform.anchorMin = _goalRing.rectTransform.anchorMax = Vector2.zero;
                _goalRing.rectTransform.pivot = new Vector2(0.5f, 0);
                UiKit.Tooltip(_goalRing, SignText); // the same words as the signpost
                _goalIcon = UiKit.Icon("GoalIcon", _goalRing.transform, "icon_tab_party", HeroScale);
                var ir = _goalIcon.rectTransform;
                ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f); ir.pivot = new Vector2(0.5f, 0.5f);
            }
            if (_goalRing.gameObject.activeSelf != any) _goalRing.gameObject.SetActive(any);
            if (!any) return;
            bool hire = goal.TargetLevel <= 1;
            int filled = Mathf.Clamp((int)System.Math.Floor(goal.Progress * 12), 0, 12);
            int key = filled * 2 + (hire ? 1 : 0);
            if (key != _goalShown)
            {
                _goalShown = key;
                var sp = WorldArt.GoalRing(filled, hire);
                _goalRing.sprite = sp;
                _goalRing.rectTransform.sizeDelta = new Vector2(sp.rect.width * HeroScale, sp.rect.height * HeroScale);
                _goalIcon.color = filled >= 12 ? Color.white : new Color(1f, 1f, 1f, 0.85f);
            }
            var sr = _sign.rectTransform;
            // just over the signpost, bobbing one art pixel when the goal can be bought now
            float bob = filled >= 12 && Mathf.Repeat(Time.time * 1.5f, 1f) < 0.5f ? HeroScale : 0f;
            _goalRing.rectTransform.anchoredPosition = new Vector2(sr.anchoredPosition.x, sr.anchoredPosition.y + sr.sizeDelta.y + 2 * HeroScale + bob);
            _goalRing.transform.SetAsLastSibling();
        }
    }
}
