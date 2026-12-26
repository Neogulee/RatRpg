using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // What used to be the header strip (R5: no always-on words): the skill and advance icons over the party with a
    // cooldown shade, the boss timer over the boss, the frenzy timer over the party, and the zone / goal / status
    // line on the signpost's hover.
    public sealed partial class BattleView
    {
        private const float IconSize = 26f;
        private readonly List<Button> _shownIcons = new List<Button>();
        private readonly Dictionary<Button, Image> _shade = new Dictionary<Button, Image>();
        private readonly Dictionary<Button, Image> _glyph = new Dictionary<Button, Image>();

        /// <summary>A small square icon button (skill <paramref name="skill"/> &gt;= 0, or the advance switch for -1).</summary>
        private Button ActionIcon(string name, int skill, System.Action onClick)
        {
            var b = UiKit.Button(name, _actionRow, "", onClick, 10, UiKit.Hex("a8762a"));
            var glyph = UiKit.Image("Icon", b.transform, Color.white);
            glyph.sprite = WorldArt.ActionIcon(skill < 0 ? "push_on" : "skill" + skill);
            UiKit.PlaceAt(glyph.rectTransform, 0.5f, 0.5f, 0, 0, 24, 24);
            // while it recharges only the ground behind the picture darkens; a waiting button used to turn see-through and its
            // picture black, so over a dark thing nobody could tell which skill it was (screenshot 12-26)
            var shade = UiKit.Image("Cooldown", b.transform, new Color(0, 0, 0, 0.5f));
            shade.rectTransform.pivot = new Vector2(0.5f, 0);
            glyph.transform.SetAsLastSibling();
            var tones = b.colors;
            tones.disabledColor = Color.white;
            b.colors = tones;
            _shade[b] = shade;
            _glyph[b] = glyph;
            if (skill >= 0) UiKit.Tooltip(b, () => SkillTip(skill));
            else UiKit.Tooltip(b, () => (G.S.AutoPush ? Loc.Get("push_on") : Loc.Get("push_off")) + "\n" + Loc.Get("push_hint"));
            return b;
        }

        private Sprite _pushOn, _pushOff;
        /// <summary>From the first retry or zone 3 on (or while it is off): the advance switch is on the strip.</summary>
        private bool PushKnown { get { var s = G.S; return !s.AutoPush || s.FailStreak > 0 || s.Prestiges > 0 || Game.ZoneOf(s.BestStageEver) >= 3; } }

        private string SkillTip(int i)
        {
            var s = G.S;
            string name = Loc.Get("skill_" + i), state;
            if (s.SkillActive[i] > 0) state = Loc.F("skill_active", (int)System.Math.Ceiling(s.SkillActive[i]));
            else if (s.SkillCooldown[i] > 0) state = Loc.F("skill_cooldown", NumberFormat.Clock(s.SkillCooldown[i]));
            else state = Loc.Get("skill_ready");
            return name + "  (" + (i + 1) + ")\n" + state;
        }

        /// <summary>The zone line, the goal or status, and the frenzy: everything the old header said, on the signpost.</summary>
        public string SignText()
        {
            var s = G.S;
            int zone = s.Zone, sub = (s.Stage - 1) % Balance.StagesPerZone + 1;
            string head = Loc.F("zone_stage", zone, sub) + "  " + Loc.BiomeName(zone);
            if (Game.IsBossStage(s.Stage))
            {
                var affix = G.BossAffixNow; // the zone boss's temperament in front of the word (12-25)
                head += "  " + UiKit.Rich(affix != EliteAffix.None ? Loc.F("elite_boss", Loc.Get(EliteDef.LocKey(affix))) : Loc.Get("boss"), UiKit.BadText);
            }
            string sub2 = s.Farming && s.AutoPush ? Loc.F("farming", NumberFormat.Duration(s.FarmTimer)) : "";
            if (!s.AutoPush) sub2 = Loc.Get("push_off");
            if (sub2 == "" && G.Rushing) sub2 = UiKit.Rich(Loc.Get("rushing"), UiKit.Hex("bdf5ab"));
            if (sub2 == "") sub2 = Goals.Describe(G);
            string t = head + "\n" + sub2;
            if (G.FrenzyTimer > 0) t += "\n" + UiKit.Rich(Loc.F("frenzy", NumberFormat.Duration(G.FrenzyTimer)), UiKit.Accent);
            return t;
        }

        private void RefreshLabels()
        {
            var s = G.S;
            float k = Zoom;
            // frenzy: a small timer over the party while it runs
            UiKit.SetText(_frenzy, G.FrenzyTimer > 0 ? Loc.F("frenzy", NumberFormat.Duration(G.FrenzyTimer)) : "");
            // the middle of whoever is there: with one rat hired the icons hung in the air beside it
            float x0 = float.MaxValue, x1 = float.MinValue;
            for (int i = 0; i < _heroes.Length; i++)
                if (_heroes[i] != null && G.SlotHired(i)) { x0 = Mathf.Min(x0, _heroes[i].BaseX); x1 = Mathf.Max(x1, _heroes[i].BaseX); }
            if (x1 < x0) { x0 = _partyBack; x1 = PartyFront; }
            float partyX = SceneOffset + (x0 + x1) / 2f * k;
            UiKit.PlaceAt(_frenzy.rectTransform, 0, 0, partyX, FrenzyY, 240, 18);

            // boss timer: a thin bar over the boss's head
            bool showBoss = Game.IsBossStage(s.Stage) && G.BossSpawned;
            EnemyView boss = null;
            if (showBoss) foreach (var ev in _enemies.Values) if (ev.Boss && ev.Dying <= 0) { boss = ev; break; }
            showBoss = boss != null;
            if (_bossBar.gameObject.activeSelf != showBoss) _bossBar.gameObject.SetActive(showBoss);
            if (showBoss)
            {
                float taller = Mathf.Max(0, boss.Scale - BossScale) * EnemyArtH; // a giant's head is higher
                UiKit.PlaceAt(_bossBar, 0, 0, SceneOffset + boss.X * k, (GroundY + 104 + taller) * k, 96 * k, 6, 0.5f, 0);
                UiKit.SetFill(_bossFill, (float)(G.BossTimer / G.BossTimeLimitNow)); // hunt tier 2 lengthens it (A L1)
            }

            // skill and advance icons in a row over the party's heads
            var shown = _shownIcons;
            shown.Clear();
            for (int i = 0; i < _skills.Length; i++)
            {
                bool unlocked = G.SkillUnlocked(i);
                if (_skills[i].gameObject.activeSelf != unlocked) _skills[i].gameObject.SetActive(unlocked);
                if (!unlocked) continue;
                shown.Add(_skills[i]);
                float frac; Color col;
                if (s.SkillActive[i] > 0) { frac = 0; col = UiKit.Hex("4f8a3c"); }
                else if (s.SkillCooldown[i] > 0) { frac = Mathf.Clamp01((float)(s.SkillCooldown[i] / Balance.SkillCooldown[i])); col = UiKit.BtnOffColor; }
                else { frac = 0; col = UiKit.Hex("d8a040"); }
                _skills[i].interactable = s.SkillActive[i] <= 0 && s.SkillCooldown[i] <= 0;
                _skills[i].GetComponent<Image>().color = col;
                SetShade(_skills[i], frac);
            }
            // "stop advancing" means nothing before the first wall, and pressing it by accident stops the game's progress
            bool push = PushKnown;
            if (_push.gameObject.activeSelf != push) _push.gameObject.SetActive(push);
            if (push) shown.Add(_push);
            _push.GetComponent<Image>().color = s.AutoPush ? UiKit.Hex("6a8ac0") : UiKit.BtnOffColor;
            if (_pushOn == null) { _pushOn = WorldArt.ActionIcon("push_on"); _pushOff = WorldArt.ActionIcon("push_off"); }
            _glyph[_push].sprite = s.AutoPush ? _pushOn : _pushOff;
            SetShade(_push, 0);
            float rowW = Mathf.Max(0, shown.Count * (IconSize + 4) - 4);
            UiKit.PlaceAt(_actionRow, 0, 0, partyX - rowW / 2, (GroundY + 76) * k, rowW, IconSize, 0, 0); // just over the hats: the strip stays within ~180 px (R7 Q6)
            for (int i = 0; i < shown.Count; i++) UiKit.PlaceAt(shown[i].GetComponent<RectTransform>(), 0, 0, i * (IconSize + 4), 0, IconSize, IconSize, 0, 0);
            ApplyBiome();
        }

        /// <summary>The cooldown shade covers the icon from the top by the share of the cooldown still to run.</summary>
        private void SetShade(Button b, float frac)
        {
            var sh = _shade[b];
            sh.enabled = frac > 0;
            _glyph[b].color = frac > 0 ? new Color(0.86f, 0.86f, 0.88f) : Color.white;
            UiKit.Place(sh.rectTransform, 0, 1f - frac, 1, 1);
        }
    }
}
