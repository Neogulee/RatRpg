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
                        ev.Knock = 0.12f;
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
                    long id;
                    EnemyView ev;
                    if (long.TryParse(e.S, out id) && _enemies.TryGetValue(id, out ev) && ev.Dying <= 0) ev.Lunge = 0.18f; // S = attacker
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
                    Float("+" + NumberFormat.Short(e.V), GoldAnchor != null ? ToFx(GoldAnchor()) : new Vector2(BossX + 40, GroundY + 110), UiKit.Accent); // over the dock's money sign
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
                    // a burst on the boss itself instead of lighting the whole window rectangle
                    var at = new Vector2(BossX, GroundY + 40);
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * Mathf.PI / 4f;
                        Shoot("prop_sparkle", at, at + new Vector2(Mathf.Cos(ang) * 60f, 20f + Mathf.Sin(ang) * 45f), 0.5f);
                    }
                    break;
                }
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

        /// <summary>Death puff: a few sparkles where the enemy stood and a coin that hops to the dock's money sign.</summary>
        private void Poof(EnemyView ev)
        {
            var at = new Vector2(ev.X, GroundY + (ev.Boss ? 30 : 16));
            for (int k = 0; k < 3; k++)
                Shoot("prop_sparkle", at, at + new Vector2(-18f + k * 18f, 18f + (k == 1 ? 10f : 0f)), 0.3f);
            if (GoldAnchor != null && _projectiles.Count < 18) Shoot("icon_gold", at, ToFx(GoldAnchor()), 0.55f, HeroScale); // gold you can see arriving
        }

        private void Shoot(string sprite, Vector2 from, Vector2 to, float dur, float scale = 3f)
        {
            if (_projectiles.Count > 24) return;
            var img = UiKit.Icon("Proj", _fx, sprite, scale);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
            img.rectTransform.anchoredPosition = from;
            _projectiles.Add(new Projectile { Img = img, From = from, To = to, Dur = dur });
        }

        /// <summary>Canvas point of the dock's money sign, in the effects layer's units.</summary>
        public System.Func<Vector2> GoldAnchor;
        private Vector2 ToFx(Vector2 canvas) { return new Vector2((canvas.x - SceneOffset) / Zoom, canvas.y / Zoom); }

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
                t = UiKit.Text("Float", _fx, "", 11, TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0, 0, 0, 0.8f);
            }
            t.gameObject.SetActive(true);
            t.text = text;
            t.color = c;
            UiKit.PlaceAt(t.rectTransform, 0, 0, pos.x, pos.y, 120, 16);
            float inv = 1f / Zoom; // small and the same size at any zoom (R5: not a big grey number in the sky)
            t.rectTransform.localScale = new Vector3(inv, inv, 1);
            _floaters.Add(new Floater { Text = t, T = 0, Start = pos });
        }
    }
}
