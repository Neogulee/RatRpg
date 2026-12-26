using System.Collections.Generic;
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
        private Image _bubbleBg, _tail;
        private const float BubbleH = 24f, TailH = 8f;
        private static readonly Color RatBubble = new Color(1f, 0.98f, 0.92f, 0.95f);
        private static readonly Color BossBubble = new Color(0.93f, 0.86f, 0.98f, 0.95f);
        private System.Random _quipRng = new System.Random(1);

        private void InitQuips()
        {
            // seeded from the save's RNG: varied between players, but a preview run replays exactly (PREVIEW_SEED)
            _quipRng = new System.Random((int)(G.S.RngState ^ (G.S.RngState >> 32)));
            bool outline = UiKit.OutlineText;
            UiKit.OutlineText = false; // dark words on parchment: the see-through mode's black outline smeared them
            _bubbleBg = MakeBubble("Bubble", out _tail);
            _bubble = _bubbleBg.rectTransform;
            _bubbleText = UiKit.Text("Quip", _bubble, "", 12, TextAnchor.MiddleCenter, new Color(0.2f, 0.15f, 0.2f));
            UiKit.Place(_bubbleText.rectTransform, 0, 0, 1, 1, 6, 4, 6, 2);
            _bubble.gameObject.SetActive(false);
            InitSkillBubble();
            UiKit.OutlineText = outline;
        }

        /// <summary>A small parchment speech bubble (C's ui_bubble like the notices, plain where there is none) with its tail.</summary>
        private Image MakeBubble(string name, out Image tail)
        {
            var bg = UiKit.Frame(name, _rt, "ui_bubble", 2, RatBubble);
            var b = bg.rectTransform;
            b.anchorMin = b.anchorMax = Vector2.zero; // same frame as the actors: bottom-left
            b.pivot = new Vector2(0.5f, 0);
            tail = UiKit.Icon("BubbleTail", b, "ui_bubble_tail", 2);
            var tr = tail.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0); tr.pivot = new Vector2(0.5f, 1);
            tr.anchoredPosition = new Vector2(0, 2); // overlaps the bubble's bottom edge by one art pixel
            if (tail.sprite == null) { tr.sizeDelta = new Vector2(8, 5); tail.color = bg.color; }
            return bg;
        }

        /// <summary>Say a random line of the given kind. hero = -1 picks any standing hero. Important lines skip the cooldown.</summary>
        private void Quip(string key, int hero = -1, bool important = false)
        {
            if (_bubble == null || SkillBubbleUp || (!important && _quipCooldown > 0)) return; // one bubble over the party at a time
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
            _bubble.sizeDelta = new Vector2(Mathf.Round(w / 2f) * 2f, BubbleH);
            _bubbleBg.color = _tail.color = tint;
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
            UpdateSkillBubble(dt);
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
            float bx = Mathf.Max(half, p.x * Zoom + SceneOffset);
            _bubble.anchoredPosition = new Vector2(bx, BubbleY(bx, _bubble.sizeDelta.x)); // just above the hero's head
        }

        // ---- what a skill does, said right over its icon (12-25: it was a line in the far corner, in a box of its own size) ----
        private RectTransform _skillBubble;
        private Text _skillText;
        private float _skillT;
        private readonly Queue<KeyValuePair<int, int>> _skillSaid = new Queue<KeyValuePair<int, int>>(); // both skills can go off together
        private const float SkillBubbleTime = 2.6f;

        private bool SkillBubbleUp { get { return _skillBubble != null && _skillBubble.gameObject.activeSelf; } }

        private void InitSkillBubble()
        {
            Image tail;
            _skillBubble = MakeBubble("SkillBubble", out tail).rectTransform;
            _skillText = UiKit.Text("T", _skillBubble, "", 12, TextAnchor.MiddleCenter, UiKit.InkText);
            _skillText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Place(_skillText.rectTransform, 0, 0, 1, 1, 6, 4, 6, 2);
            _skillBubble.gameObject.SetActive(false);
        }

        private static string SkillLine(int skill, int seconds) { return Loc.F("skill_bubble_" + skill, NumberFormat.Short(Balance.SkillMult[skill]), seconds); }

        private void ShowSkill(int skill, double seconds)
        {
            PartyHappy(1.2f);
            if (_skillSaid.Count < 2) _skillSaid.Enqueue(new KeyValuePair<int, int>(skill, (int)System.Math.Round(seconds)));
        }

        private void UpdateSkillBubble(float dt)
        {
            if (SkillBubbleUp && (_skillT -= dt) <= 0) _skillBubble.gameObject.SetActive(false);
            if (!SkillBubbleUp)
            {
                if (_skillSaid.Count == 0 || EndingPlaying) return;
                var s = _skillSaid.Dequeue();
                _skillText.text = SkillLine(s.Key, s.Value);
                // one size for every skill, so the bubble never changes shape
                float w = 0;
                for (int i = 0; i < GameState.SkillCount; i++) w = Mathf.Max(w, UiRoot.RoughWidth(SkillLine(i, 88), 12));
                _skillBubble.sizeDelta = new Vector2(Mathf.Round((w + 21f) / 2f) * 2f, BubbleH);
                _skillT = SkillBubbleTime;
                _skillOf = s.Key;
                if (_bubbleHero >= 0) HideBubble(); // a rat's remark gives way
                _skillBubble.gameObject.SetActive(true);
                _skillBubble.SetAsLastSibling();
            }
            var icon = (RectTransform)_skills[_skillOf].transform;
            float half = _skillBubble.sizeDelta.x / 2 + 4;
            float x = Mathf.Max(half, _actionRow.anchoredPosition.x + icon.anchoredPosition.x + IconSize / 2f);
            _skillBubble.anchoredPosition = new Vector2(x, BubbleY(x, _skillBubble.sizeDelta.x));
        }
        private int _skillOf;

        /// <summary>Bubble height over the party: just over the heads, or over the row of icons (and the frenzy clock) where they are in the way.</summary>
        private float BubbleY(float x, float width)
        {
            float y = (GroundY + Hats.SpriteHeight * HeroScale + 8) * Zoom, half = width / 2f + 3f;
            if (_actionRow.gameObject.activeSelf && x + half > _actionRow.anchoredPosition.x && x - half < _actionRow.anchoredPosition.x + _actionRow.sizeDelta.x)
                y = Mathf.Max(y, _actionRow.anchoredPosition.y + IconSize + TailH + 1f);
            if (!string.IsNullOrEmpty(_frenzy.text)) y = Mathf.Max(y, FrenzyY + 9f + TailH);
            return Mathf.Min(y, _rt.rect.height - BubbleH - 1f);
        }

        private float FrenzyY { get { return (GroundY + 118) * Zoom; } }
        /// <summary>Left end of what stands or is said over the party (canvas units); notices keep left of it or go over it.</summary>
        public float PartyLeft { get { return SceneOffset + _partyBack * Zoom - 34f * Zoom; } }
        /// <summary>Top of the bubble row over the party (canvas units).</summary>
        public float HeadroomTop { get { return (GroundY + 76) * Zoom + IconSize + TailH + 1f + BubbleH + 2f; } }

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
                case GameEventType.SkillUsed: ShowSkill(e.A, e.V); break;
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
