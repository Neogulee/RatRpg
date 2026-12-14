using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // The header strip: zone title, goal line, pips, skill and advance buttons.
    public sealed partial class BattleView
    {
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
