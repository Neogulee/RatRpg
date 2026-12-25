using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // Little speech bubbles: the rats react to what happens (and mutter now and then when nothing does).
    public sealed partial class BattleView
    {
        private RectTransform _bubble;
        private Text _bubbleText;
        private float _bubbleTimer, _quipCooldown = 8f, _idleQuipIn = 45f;
        private int _bubbleHero = -1;
        private long _bubbleEnemy = -1;           // a named boss is talking instead of a rat
        private int _greetedZone = -1;            // bosses introduce themselves once per zone (not on every retry)
        private float _replyIn;
        private string _replyKey;
        private Image _bubbleBg, _nubA, _nubB;
        private static readonly Color RatBubble = new Color(1f, 0.98f, 0.92f, 0.95f);
        private static readonly Color BossBubble = new Color(0.93f, 0.86f, 0.98f, 0.95f);
        private System.Random _quipRng = new System.Random(1);

        private void InitQuips()
        {
            // seeded from the save's RNG: varied between players, but a preview run replays exactly (PREVIEW_SEED)
            _quipRng = new System.Random((int)(G.S.RngState ^ (G.S.RngState >> 32)));
            var bg = UiKit.Image("Bubble", _rt, RatBubble);
            _bubbleBg = bg;
            _bubble = bg.rectTransform;
            _bubble.anchorMin = _bubble.anchorMax = Vector2.zero; // same frame as the actors: bottom-left
            _bubble.pivot = new Vector2(0.5f, 0);
            // a little nub pointing down at the speaker
            _nubA = UiKit.Image("BubbleNub", _bubble, bg.color);
            var nub = _nubA.rectTransform;
            nub.anchorMin = nub.anchorMax = new Vector2(0.5f, 0);
            nub.pivot = new Vector2(0.5f, 1);
            nub.sizeDelta = new Vector2(8, 5);
            nub.anchoredPosition = Vector2.zero;
            _nubB = UiKit.Image("BubbleNub2", nub, bg.color);
            var nub2 = _nubB.rectTransform;
            nub2.anchorMin = nub2.anchorMax = new Vector2(0.5f, 0);
            nub2.pivot = new Vector2(0.5f, 1);
            nub2.sizeDelta = new Vector2(4, 3);
            nub2.anchoredPosition = Vector2.zero;
            _bubbleText = UiKit.Text("Quip", _bubble, "", 12, TextAnchor.MiddleCenter, new Color(0.2f, 0.15f, 0.2f));
            UiKit.Place(_bubbleText.rectTransform, 0, 0, 1, 1, 6, 2, 6, 2);
            _bubble.gameObject.SetActive(false);
        }

        /// <summary>Say a random line of the given kind. hero = -1 picks any standing hero. Important lines skip the cooldown.</summary>
        private void Quip(string key, int hero = -1, bool important = false)
        {
            if (_bubble == null || (!important && _quipCooldown > 0)) return;
            if (!Loc.Has("quip_" + key) && key != "idle_hero") return;
            if (hero < 0 || !G.SlotHired(hero) || !G.Heroes[hero].Alive)
            {
                hero = -1;
                int seen = 0;
                for (int i = 0; i < G.PartySlots; i++)
                    if (G.SlotHired(i) && G.SlotUnit(i).Alive && _quipRng.Next(++seen) == 0) hero = i;
                if (hero < 0) return;
            }
            // each rat has its own voice where a line exists for it
            string own = "quip_" + key + "_" + HeroDef.Get(G.SlotClass(hero)).Key;
            string pick = Loc.Has(own) && (key == "idle_hero" || _quipRng.Next(2) == 0) ? own : "quip_" + key;
            if (!Loc.Has(pick)) return;
            var lines = Loc.Get(pick).Split('|');
            string line = lines[_quipRng.Next(lines.Length)];
            ShowBubble(line, RatBubble, 2.4f);
            _bubbleHero = hero;
        }

        private void ShowBubble(string line, Color tint, float seconds)
        {
            _bubbleText.text = line;
            float w = Mathf.Min(220f, 16f + line.Length * (Loc.Lang == "ko" ? 12.5f : 6.8f));
            _bubble.sizeDelta = new Vector2(w, 20);
            _bubbleBg.color = _nubA.color = _nubB.color = tint;
            _bubbleHero = -1;
            _bubbleEnemy = -1;
            _bubbleTimer = seconds;
            _quipCooldown = 9f;
            _bubble.gameObject.SetActive(true);
            _bubble.SetAsLastSibling();
        }

        /// <summary>A named boss announces itself; a rat answers a moment later.</summary>
        private void BossSays(Unit boss)
        {
            string key = "bossline_" + boss.SpriteKey;
            if (!Loc.Has(key)) return;
            var lines = Loc.Get(key).Split('|');
            ShowBubble(lines[_quipRng.Next(lines.Length)], BossBubble, 2.6f);
            _bubbleEnemy = boss.SpawnId;
            string own = "boss_meet_" + boss.SpriteKey;
            _replyKey = Loc.Has("quip_" + own) && _quipRng.Next(3) > 0 ? own : "boss_meet";
            _replyIn = 2.9f;
        }

        private void UpdateQuips(float dt)
        {
            if (_bubble == null) return;
            _quipCooldown -= dt;
            _idleQuipIn -= dt;
            if (_idleQuipIn <= 0)
            {
                _idleQuipIn = 70f + (float)_quipRng.NextDouble() * 80f;
                Quip(_quipRng.Next(2) == 0 ? "idle_hero" : "idle_" + BiomeDef.ForZone(G.S.Zone).Key);
            }
            if (G.S.Zone != _greetedZone)
                for (int i = 0; i < G.Enemies.Count; i++)
                {
                    var u = G.Enemies[i];
                    if (!u.Named || !u.Alive || !_enemies.ContainsKey(u.SpawnId)) continue;
                    _greetedZone = G.S.Zone;
                    BossSays(u);
                    break;
                }
            if (_replyIn > 0)
            {
                _replyIn -= dt;
                if (_replyIn <= 0) Quip(_replyKey, -1, true);
            }
            if (_bubbleTimer <= 0) return;
            _bubbleTimer -= dt;
            float half = _bubble.sizeDelta.x / 2 + 4;
            if (_bubbleEnemy >= 0)
            {
                EnemyView ev;
                if (_bubbleTimer <= 0 || !_enemies.TryGetValue(_bubbleEnemy, out ev) || ev.Dying > 0) { HideBubble(); return; }
                float x = ev.X * Zoom + SceneOffset, maxX = _rt.rect.width - half;
                if (maxX > half) x = Mathf.Min(x, maxX);
                _bubble.anchoredPosition = new Vector2(Mathf.Max(half, x), (ev.Root.anchoredPosition.y + EnemyArtH * BossScale + 24) * Zoom);
                return;
            }
            if (_bubbleTimer <= 0 || _bubbleHero < 0 || !G.Heroes[_bubbleHero].Alive) { HideBubble(); return; }
            var hv = _heroes[_bubbleHero];
            var p = hv.Root.anchoredPosition;
            _bubble.anchoredPosition = new Vector2(Mathf.Max(half, p.x * Zoom + SceneOffset), (GroundY + Hats.SpriteHeight * HeroScale + 8) * Zoom); // just above the hero's head
        }

        private void HideBubble()
        {
            _bubble.gameObject.SetActive(false);
            _bubbleTimer = 0;
            _bubbleEnemy = -1;
        }

        private void QuipForEvent(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.BossSlamWindup: Quip("slam", (int)HeroClass.Digger, true); break;
                case GameEventType.BossKilled: if (e.V >= 1) Quip("boss_down", -1, true); break;
                case GameEventType.BossFailed: Quip("boss_fail"); break;
                case GameEventType.WallCloser: Quip("close", -1, true); break;
                case GameEventType.Prestige: _quipCooldown = 0; _idleQuipIn = 4f; break; // say something on arrival
                case GameEventType.CartAppeared: Quip("cart"); break;
                case GameEventType.HeroRevived: Quip("revived", e.Slot >= 0 ? e.Slot : e.A, true); break;
                case GameEventType.SkillUsed: Quip(e.A == 0 ? "rally" : "sniff", -1, true); break;
                case GameEventType.HeroHired: if (e.V >= 1) Quip("hired", e.A, true); break;
                case GameEventType.NewZone:
                    if (e.V >= 1 && BiomeDef.Lap(e.A) >= 1 && (e.A - 1) % Balance.FinalZone == 0)
                    {
                        // the hero whose job the new enemy trick calls for speaks up
                        int lap = System.Math.Min(4, BiomeDef.Lap(e.A));
                        var who = lap == 1 ? HeroClass.EmberMage : lap == 2 ? HeroClass.Herbalist : lap == 3 ? HeroClass.Slinger : HeroClass.Digger;
                        Quip("lap_" + lap, (int)who, true);
                    }
                    else if (e.V >= 1 && _quipRng.Next(3) == 0) Quip("new_zone");
                    break;
                case GameEventType.Ending: Quip("ending", -1, true); break;
                case GameEventType.WorldEnd: Quip("world_end", -1, true); break;
                case GameEventType.RelicFound: Quip("relic"); break;
                case GameEventType.NewSpecies: Quip("new_species"); break;
                case GameEventType.ItemDropped: if (e.V >= 2) Quip("legendary", -1, true); break;
            }
        }
    }
}
