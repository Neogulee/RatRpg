using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // Reacting to game events: hits, floaters, projectiles, shakes.
    public sealed partial class BattleView
    {
        public void OnGameEvent(GameEvent e)
        {
            QuipForEvent(e);
            int who = e.Slot >= 0 ? e.Slot : e.A; // hero events: the party slot (F3b — A is only the class, and two may share it)
            switch (e.Type)
            {
                case GameEventType.HeroAttack:
                {
                    var hv = _heroes[who];
                    if (hv != null) { hv.Lunge = 0.12f; HeroStruck(who); }
                    long id;
                    EnemyView ev;
                    if (long.TryParse(e.S, out id) && _enemies.TryGetValue(id, out ev))
                    {
                        ev.Hurt = 0.1f;
                        ev.Knock = 0.12f;
                        var cls = (HeroClass)e.A;
                        if (hv != null && (cls == HeroClass.Slinger || cls == HeroClass.EmberMage))
                            Shoot(cls == HeroClass.Slinger ? "prop_pebble" : "prop_fireball",
                                new Vector2(hv.BaseX + 20, GroundY + 40), new Vector2(ev.X, GroundY + (ev.Boss ? 40 : 24)), cls == HeroClass.Slinger ? 0.15f : 0.25f);
                        bool blocked = e.V <= 0; // all of it went into a shield
                        if (blocked && Time.unscaledTime - ev.LastBlocked < 0.6f) break; // one "blocked" at a time, not a pile
                        if (blocked) ev.LastBlocked = Time.unscaledTime;
                        // a big hit (a fifth of its life or more, the killing blow, any hit on a boss) prints twice as big and gold (G2)
                        bool big = !blocked && ev.U != null && (ev.Boss || !ev.U.Alive || e.V >= 0.2 * ev.U.MaxHp);
                        if (blocked) Float(Loc.Get("blocked"), new Vector2(ev.X, GroundY + (ev.Boss ? 90 : 56)), new Color(0.6f, 0.85f, 1f));
                        else DamageFloat(ev, e.V, big);
                    }
                    break;
                }
                case GameEventType.HeroHurt:
                {
                    var hv = _heroes[who];
                    if (hv != null) hv.Hurt = 0.15f;
                    long id;
                    EnemyView ev;
                    if (long.TryParse(e.S, out id) && _enemies.TryGetValue(id, out ev) && ev.Dying <= 0) ev.Lunge = 0.18f; // S = attacker
                    break;
                }
                case GameEventType.HeroHealed:
                {
                    var hv = _heroes[who];
                    if (hv != null)
                    {
                        Float("+" + NumberFormat.Short(e.V), new Vector2(hv.BaseX, GroundY + 72), UiKit.Good);
                        Shoot("prop_sparkle", new Vector2(HealerX(hv.BaseX), GroundY + 60), new Vector2(hv.BaseX, GroundY + 50), 0.3f);
                    }
                    break;
                }
                case GameEventType.HeroRevived:
                {
                    var hv = _heroes[who];
                    if (hv != null) Float("♥", new Vector2(hv.BaseX, GroundY + 80), UiKit.Good);
                    break;
                }
                case GameEventType.LevelUp:
                    LevelUpFx(who); // auto training too: the party visibly grows
                    break;
                case GameEventType.EnemyBurning:
                {
                    long id;
                    EnemyView ev;
                    if (long.TryParse(e.S, out id) && _enemies.TryGetValue(id, out ev)) ev.BurnPop = 0.25f; // the flame (state) flares
                    break;
                }
                case GameEventType.FrenzyStarted:
                    // the cheese cart's frenzy: sparkles burst off the party (the glow and bouncing follow from G.FrenzyTimer)
                    for (int k = 0; k < 4; k++)
                    {
                        var from = new Vector2(Mathf.Lerp(_partyBack, PartyFront, k / 3f), GroundY + 10);
                        Shoot("prop_sparkle", from, from + new Vector2(-14f + k * 9f, 46f), 0.45f);
                    }
                    break;
                case GameEventType.StageCleared:
                    _stageCleared = true; // the next layout plants the new flag with a drop
                    break;
                case GameEventType.EnemyKilled:
                    Float("+" + NumberFormat.Short(e.V), GoldAnchor != null ? ToFx(GoldAnchor()) : new Vector2(BossSpot + 40, GroundY + 110), UiKit.Accent, 1, true); // over the dock's money sign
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
                {
                    _shake = 0.45f;
                    PartyHappy(1.6f);
                    // a burst on the boss itself instead of lighting the whole window rectangle
                    var at = new Vector2(BossSpot, GroundY + 40);
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * Mathf.PI / 4f;
                        Shoot("prop_sparkle", at, at + new Vector2(Mathf.Cos(ang) * 60f, 20f + Mathf.Sin(ang) * 45f), 0.5f);
                    }
                    break;
                }
                case GameEventType.TrophyGained:
                {
                    // the keepsake pops out where the boss fell and the party gets a ring of sparkles
                    var at = new Vector2(BossSpot, GroundY + 40);
                    Shoot(TrophyDef.IconKey(e.A), at, at + new Vector2(0, 70), 1.1f);
                    for (int k = 0; k < 10; k++)
                    {
                        float ang = k * 2f * Mathf.PI / 10;
                        Shoot("prop_sparkle", at + new Vector2(0, 40), at + new Vector2(Mathf.Cos(ang) * 54f, 40f + Mathf.Sin(ang) * 34f), 0.7f);
                    }
                    break;
                }
                case GameEventType.EliteAppeared:
                {
                    // its temperament, said once over its head as it steps out
                    EnemyView bv = null;
                    foreach (var kv in _enemies) if (kv.Value.Boss && kv.Value.Dying <= 0) bv = kv.Value;
                    float taller = (EliteAffix)e.A == EliteAffix.Giant ? BossScale * 0.5f * EnemyArtH : 0; // its view may not exist yet this frame
                    Float(Loc.Get(EliteDef.LocKey((EliteAffix)e.A)) + "!", new Vector2(bv != null ? bv.X : BossSpot, GroundY + 122 + taller), UiKit.BadText, 2); // above its clock
                    break;
                }
                case GameEventType.EliteActed:
                {
                    // a twin stepping out, or a stubborn boss getting up: a word over its head and a puff of sparkles
                    EnemyView bv = null;
                    foreach (var kv in _enemies) if (kv.Value.Boss && kv.Value.Dying <= 0) bv = kv.Value;
                    var at = new Vector2(bv != null ? bv.X : BossSpot, GroundY + 60);
                    Float(Loc.Get((EliteAffix)e.A == EliteAffix.Stubborn ? "elite_stood" : "elite_split"), at + new Vector2(0, 62), UiKit.BadText, 2);
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * 2f * Mathf.PI / 6;
                        Shoot("prop_sparkle", at, at + new Vector2(Mathf.Cos(ang) * 40f, Mathf.Sin(ang) * 26f), 0.5f);
                    }
                    break;
                }
                case GameEventType.BossMended:
                {
                    EnemyView bv = null;
                    foreach (var kv in _enemies) if (kv.Value.Boss && kv.Value.Dying <= 0) bv = kv.Value;
                    if (bv != null) Float("+" + NumberFormat.Short(e.V), new Vector2(bv.X + 18, GroundY + 70), UiKit.Good);
                    break;
                }
                case GameEventType.RareAppeared:
                case GameEventType.RareCaught:
                case GameEventType.RareEscaped:
                {
                    // a ring of sparkles where it stands (caught: twice as many, plus the gold it carried)
                    EnemyView rv = null;
                    foreach (var kv in _enemies) if (kv.Value.U != null && kv.Value.U.Rare) rv = kv.Value;
                    var at = new Vector2(rv != null ? rv.X : Mathf.Min(560f, FieldRight), GroundY + 20);
                    if (e.Type == GameEventType.RareEscaped) { Float(Loc.Get("rare_gone"), at + new Vector2(0, 26), UiKit.TextDim); break; }
                    int n = e.Type == GameEventType.RareCaught ? 12 : 6;
                    for (int k = 0; k < n; k++)
                    {
                        float ang = k * 2f * Mathf.PI / n;
                        Shoot("prop_sparkle", at, at + new Vector2(Mathf.Cos(ang) * 46f, 14f + Mathf.Sin(ang) * 30f), 0.55f);
                    }
                    if (e.Type == GameEventType.RareCaught) Float("+" + NumberFormat.Short(e.V), at + new Vector2(0, 30), UiKit.Accent, 2);
                    break;
                }
                case GameEventType.HeroMilestone:
                {
                    var hv = _heroes[who];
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

        /// <summary>Where the healing comes from: the nearest herbalist standing (the event only names who got it).</summary>
        private float HealerX(float to)
        {
            float best = to, d = float.MaxValue;
            for (int i = 0; i < G.PartySlots; i++)
            {
                if (!G.SlotHired(i) || G.SlotClass(i) != HeroClass.Herbalist || !G.SlotUnit(i).Alive) continue;
                float x = _heroes[i].BaseX;
                if (Mathf.Abs(x - to) < d) { d = Mathf.Abs(x - to); best = x; }
            }
            return best;
        }

        /// <summary>Death puff: a few sparkles where the enemy stood and a coin that hops to the dock's money sign.</summary>
        private void Poof(EnemyView ev)
        {
            var at = new Vector2(ev.X, GroundY + (ev.Boss ? 30 : 16));
            for (int k = 0; k < 3; k++)
                Shoot("prop_sparkle", at, at + new Vector2(-18f + k * 18f, 18f + (k == 1 ? 10f : 0f)), 0.3f);
            Puff(at + new Vector2(0, -6), ev.Boss ? 3f : 1.5f); // C's puff of smoke
            if (GoldAnchor != null && _projectiles.Count < 18) 
            {
                Shoot(ArtOr(CoinSpin[0], "icon_gold"), at, ToFx(GoldAnchor()), 0.55f, HeroScale); // gold you can see arriving
                if (PixelArt.Get(CoinSpin[0]) != null) _projectiles[_projectiles.Count - 1].Spin = CoinSpin; // ...turning in the air (C)
            }
        }

        private void Shoot(string sprite, Vector2 from, Vector2 to, float dur, float scale = 3f, float arc = 18f, bool fade = false)
        {
            if (_projectiles.Count > 24) return;
            var img = UiKit.Icon("Proj", _fx, sprite, scale, false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
            img.rectTransform.anchoredPosition = from;
            _projectiles.Add(new Projectile { Img = img, From = from, To = to, Dur = dur, Arc = arc, Fade = fade });
        }

        /// <summary>Canvas point of the dock's money sign, in the effects layer's units.</summary>
        public System.Func<Vector2> GoldAnchor;
        private Vector2 ToFx(Vector2 canvas) { return new Vector2((canvas.x - SceneOffset) / Zoom, canvas.y / Zoom); }

        private Floater Float(string text, Vector2 pos, Color c, int size = 1, bool overDock = false)
        {
            if (_floaters.Count > 40) return null;
            Text t = _floaterPool.Count > 0 ? _floaterPool.Pop() : null;
            if (t == null)
            {
                t = UiKit.Text("Float", _fx, "", 11, TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            t.gameObject.SetActive(true);
            t.color = c;
            UiKit.SetOutline(t, new Color(0, 0, 0, FloatOutline)); // a reused one had faded
            UiKit.PlaceAt(t.rectTransform, 0, 0, pos.x, pos.y, 120, 16);
            var f = new Floater { Text = t, T = 0, Start = pos, WantX = pos.x, OverDock = overDock, Born = Time.time };
            Print(f, text, size);
            _floaters.Add(f); // newest last: it gets its spot, older ones make room (SpreadFloaters)
            SpreadFloaters();         // in the same frame: events may come after this frame's animation
            return f;
        }

        /// <summary>Sets a floating number's words: the same screen size at any zoom (R5: not a big grey number in the sky), big hits x2 (whole pixels).</summary>
        private void Print(Floater f, string text, int size)
        {
            f.Text.text = text;
            float inv = size / Zoom;
            f.Text.rectTransform.localScale = new Vector3(inv, inv, 1);
            f.W = (UiRoot.RoughWidth(text, 11) + 4f) * inv;
            f.H = 14f * inv;
            f.Start.x = f.OverDock ? f.WantX : Mathf.Min(f.WantX, FieldRight + DockGap - f.W / 2f); // not behind the dock (UI-37)
        }

        private const float SumWindow = 0.3f; // hits this close together on one enemy add up into one number
        private const int FloatsPerEnemy = 2;

        /// <summary>
        /// Damage on an enemy (12-25: late in the game four heroes' hits piled up into an unreadable smear). Hits within
        /// <see cref="SumWindow"/> add into the number already there; the next number starts on the other side; an enemy
        /// never shows more than <see cref="FloatsPerEnemy"/>.
        /// </summary>
        private void DamageFloat(EnemyView ev, double dmg, bool big)
        {
            Floater last = null, oldest = null;
            int n = 0;
            foreach (var f in _floaters)
            {
                if (f.Enemy != ev.Id) continue;
                n++;
                if (oldest == null) oldest = f;
                last = f;
            }
            if (last != null && Time.time - last.Born < SumWindow)
            {
                last.Sum += dmg;
                last.Big |= big || (ev.U != null && last.Sum >= 0.2 * ev.U.MaxHp);
                last.T = 0; // the new total is readable for its full time
                last.Text.color = last.Big ? UiKit.Accent : Color.white;
                Print(last, NumberFormat.Short(last.Sum), last.Big ? 2 : 1);
                SpreadFloaters();
                return;
            }
            if (n >= FloatsPerEnemy) Drop(oldest);
            ev.FloatSide = -ev.FloatSide;
            var made = Float(NumberFormat.Short(dmg), new Vector2(ev.X + 6f * ev.FloatSide, GroundY + (ev.Boss ? 90 : 56)), big ? UiKit.Accent : Color.white, big ? 2 : 1);
            if (made != null) { made.Enemy = ev.Id; made.Sum = dmg; made.Big = big; }
        }

        private void Drop(Floater f)
        {
            f.Text.gameObject.SetActive(false);
            _floaterPool.Push(f.Text);
            _floaters.Remove(f);
        }

        /// <summary>Places the floating words so that no two cover each other: the newest stands where it belongs, older ones it would cover hop above it.</summary>
        private void SpreadFloaters()
        {
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                float y = f.Start.y + f.T * 22f; // a short hop, not a long climb
                float at = y + f.Lift;
                bool moved = true;
                for (int guard = 0; moved && guard < 12; guard++)
                {
                    moved = false;
                    for (int k = _floaters.Count - 1; k > i; k--)
                    {
                        var o = _floaters[k];
                        float oy = o.Text.rectTransform.anchoredPosition.y;
                        if (Mathf.Abs(f.Start.x - o.Start.x) >= (f.W + o.W) / 2f || Mathf.Abs(at - oy) >= (f.H + o.H) / 2f - 0.01f) continue;
                        at = oy + (f.H + o.H) / 2f;
                        moved = true;
                    }
                }
                f.Lift = at - y; // stays up: no falling back when the lower one goes
                f.Text.rectTransform.anchoredPosition = new Vector2(f.Start.x, at);
            }
        }
    }
}
