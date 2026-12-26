using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Stream B3 (F3): camp jobs over the party tab. Three job boxes on top (workers n/2 and what they bring, as numbers —
    /// nobody is drawn on the strip), then every resting rat with Rest / Mining / Cooking / Scouting buttons.
    /// </summary>
    public sealed class RosterCamp
    {
        private static readonly CampJob[] Jobs = { CampJob.Ore, CampJob.Cook, CampJob.Scout };
        private static readonly string[] JobIcons = { "icon_ore", "icon_tag_cheese", "icon_tag_hunt" };

        private readonly UiRoot _ui;
        private readonly RectTransform _root, _list;
        private readonly Text[] _jobCount = new Text[3], _jobResult = new Text[3];
        private ulong _builtFor;
        private readonly List<KeyValuePair<Member, Button[]>> _rows = new List<KeyValuePair<Member, Button[]>>();

        public RosterCamp(UiRoot ui, RectTransform area, Action onClose)
        {
            _ui = ui;
            var bg = UiKit.Image("RosterCamp", area, UiKit.Panel, true);
            _root = bg.rectTransform;
            UiKit.Place(_root, 0, 0, 1, 1);
            var title = UiKit.Text("Title", _root, Loc.Get("roster_camp_title"), 14, TextAnchor.MiddleLeft, UiKit.Accent);
            UiKit.Place(title.rectTransform, 0, 1, 1, 1, 10, -34, 112, 4);
            var close = UiKit.Button("Close", _root, Loc.Get("roster_close"), onClose, 12);
            UiKit.PlaceAt(close.GetComponent<RectTransform>(), 1, 1, -6, -5, 96, 26, 1, 1);
            // job boxes
            var boxes = UiKit.Rect("Jobs", _root);
            UiKit.Place(boxes, 0, 1, 1, 1, 6, -(34 + JobBoxH), 6, 34);
            for (int j = 0; j < 3; j++)
            {
                var box = UiKit.Image("Job", boxes, UiKit.PanelLight, true).rectTransform;
                UiKit.Place(box, j / 3f, 0, (j + 1) / 3f, 1, j == 0 ? 0 : 3, 0, j == 2 ? 0 : 3, 0);
                var job = Jobs[j];
                UiKit.Tooltip(box.GetComponent<Image>(), () => JobDesc(_ui.Game, job));
                var icon = UiKit.Icon("Icon", box, JobIcons[j], 2, false);
                if (icon.sprite != null) { float ik = RosterKit.ArtScale(box, 24f / icon.sprite.rect.width); UiKit.PlaceAt(icon.rectTransform, 0, 1, 8, -8, icon.sprite.rect.width * ik, icon.sprite.rect.height * ik, 0, 1); } // whole screen pixels (UI-22)
                var name = UiKit.Text("Name", box, Loc.Get("roster_job_" + (int)job), 13, TextAnchor.MiddleLeft);
                UiKit.Place(name.rectTransform, 0, 1, 1, 1, 40, -32, 70, 8);
                _jobCount[j] = UiKit.Text("Count", box, "", 12, TextAnchor.MiddleRight, UiKit.TextDim);
                UiKit.Place(_jobCount[j].rectTransform, 1, 1, 1, 1, -66, -32, 8, 8);
                _jobResult[j] = UiKit.Text("Result", box, "", 12, TextAnchor.UpperLeft, UiKit.Good);
                UiKit.Place(_jobResult[j].rectTransform, 0, 0, 1, 1, 8, 4, 8, 36);
            }
            var hint = UiKit.Text("Hint", _root, Loc.F("roster_camp_hint", Balance.CampJobMax), 11, TextAnchor.MiddleLeft, UiKit.TextDim);
            UiKit.Place(hint.rectTransform, 0, 1, 1, 1, 10, -(34 + JobBoxH + 22), 10, 34 + JobBoxH + 2);
            ScrollRect sr;
            _list = UiKit.ScrollList("List", _root, out sr, 4);
            UiKit.Place((RectTransform)sr.transform, 0, 0, 1, 1, 6, 6, 6, 34 + JobBoxH + 26);
        }

        private const float JobBoxH = 64;

        public void Close() { UnityEngine.Object.Destroy(_root.gameObject); }

        private static string JobDesc(Game g, CampJob j)
        {
            switch (j)
            {
                case CampJob.Ore: return Loc.Get("roster_job_desc_1");
                case CampJob.Cook: return Loc.F("roster_job_desc_2", NumberFormat.Pct(Balance.CampCookHpCap));
                default:
                    double none = EpicChance(g, 0), now = EpicChance(g, g.CampScoutLuck);
                    return Loc.Get("roster_job_desc_3") + "\n" + (now > none ? Loc.F("roster_job_epic_up", NumberFormat.Pct(none), NumberFormat.Pct(now)) : Loc.F("roster_job_epic", NumberFormat.Pct(none)));
            }
        }

        private static string JobResult(Game g, CampJob j)
        {
            switch (j)
            {
                case CampJob.Ore: return Loc.F("roster_job_res_1", NumberFormat.Short(g.CampOrePerHour), NumberFormat.Short(g.S.CampOreDug));
                case CampJob.Cook: return Loc.F("roster_job_res_2", NumberFormat.Pct(g.CampCookHp));
                default: return Loc.F("roster_job_res_3", ((EpicChance(g, g.CampScoutLuck) - EpicChance(g, 0)) * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// Chance that a boss chest's gear is epic or better, with this much luck from the scouts: the raw luck ("+0.25") said nothing
        /// (UI-38). The same weights as ItemGen.RollRarity, checked against its rolls in the preview.
        /// </summary>
        public static double EpicChance(Game g, double scouts)
        {
            double l = g.Luck + Balance.ChestLuck + scouts + 1; // + 1: a boss's
            var w = Balance.RarityWeights;
            double high = w[3] * (1 + 1.0 * l) + w[4] * (1 + 1.4 * l);
            return high / (w[0] / (1 + l) + w[1] * (1 + 0.3 * l) + w[2] * (1 + 0.6 * l) + high);
        }

        /// <summary>Resting rats: workers first (by job), then the idle, best first.</summary>
        public static List<Member> Resting(Game g)
        {
            return g.Bench().OrderBy(m => m.Job == CampJob.None ? 1 : 0).ThenBy(m => (int)m.Job).ThenByDescending(m => m.Stars).ThenBy(m => m.Id).ToList();
        }

        public void Refresh()
        {
            var g = _ui.Game;
            for (int j = 0; j < 3; j++)
            {
                int n = g.JobCount(Jobs[j]);
                UiKit.SetText(_jobCount[j], Loc.F("roster_job_count", n, Balance.CampJobMax));
                UiKit.SetText(_jobResult[j], n > 0 ? JobResult(g, Jobs[j]) : UiKit.Rich(Jobs[j] == CampJob.Ore && g.S.CampOreDug >= 1 ? JobResult(g, Jobs[j]) : Loc.Get("roster_job_none"), UiKit.TextDim));
            }
            ulong sig = RosterKit.Sig(RosterKit.Sig(RosterKit.SigStart, Loc.Lang.GetHashCode() + (long)(RosterKit.CanvasScale(_root) * 1000) * 7919), (int)_root.rect.width);
            for (int i = 0; i < g.Members.Count; i++)
                if (!g.InParty(g.Members[i])) sig = RosterKit.Sig(RosterKit.Sig(sig, g.Members[i]), (int)g.Members[i].Job);
            if (sig != _builtFor) { _builtFor = sig; Build(g, Resting(g)); }
            // buttons follow the job counts (a full job greys out for everyone else)
            foreach (var kv in _rows)
            {
                var m = kv.Key;
                for (int b = 0; b < kv.Value.Length; b++)
                {
                    var job = (CampJob)b;
                    bool on = m.Job == job;
                    bool can = on || g.CanAssignJob(m, job);
                    UiKit.SetButton(kv.Value[b], Loc.Get(b == 0 ? "roster_job_0" : "roster_jobs_" + b), can && !on);
                    kv.Value[b].GetComponent<Image>().color = on ? (b == 0 ? UiKit.Hex("6b5a8a") : UiKit.Hex("5f8a43")) : can ? UiKit.BtnColor : UiKit.BtnOffColor; // the chosen one lit, others plain buttons, full ones dark
                }
            }
        }

        private void Build(Game g, List<Member> rest)
        {
            UiKit.Clear(_list);
            _rows.Clear();
            if (rest.Count == 0)
            {
                var row = UiKit.Row("Empty", _list, 52, UiKit.WithAlpha(UiKit.Bg, 0f));
                var t = UiKit.Text("T", row, Loc.Get("roster_camp_empty"), 12, TextAnchor.MiddleCenter, UiKit.TextDim);
                UiKit.Place(t.rectTransform, 0, 0, 1, 1, 8, 2, 8, 2);
                return;
            }
            const float buttonsW = 4 * 66 + 8;
            float left = 16 + RosterKit.FaceW * RosterKit.FaceScale(_root); // right of the face
            bool narrow = _root.rect.width - 12 - left - buttonsW < 200;
            foreach (var m in rest)
            {
                float h = narrow ? 104 : 64;
                var row = UiKit.Row("Worker", _list, h, m.Job != CampJob.None ? UiKit.PanelLight : UiKit.WithAlpha(UiKit.PanelLight, 0.7f));
                row.GetComponent<Image>().raycastTarget = true;
                var mm = m;
                UiKit.Tooltip(row.GetComponent<Image>(), () => m.Trait != MemberTrait.None ? RosterKit.TraitTip(mm) : RosterKit.StarsTip(mm.Stars));
                var face = UiKit.Icon("Face", row, "hero_" + HeroDef.Get(m.Class).Key, 1, false);
                face.sprite = PartyTab.MemberFace(m) ?? face.sprite; // this rat's own fur, hair and eyes (MemberLook)
                RosterKit.PlaceFace(face, 8, 64);
                var name = UiKit.Text("Name", row, "", 13, TextAnchor.LowerLeft);
                float textW = _root.rect.width - 12 - 4 - left - (narrow ? 8 : buttonsW); // the list's own margins off
                RosterKit.NameLine(name, 13, textW, m);
                UiKit.Place(name.rectTransform, 0, 1, 1, 1, left, -31, narrow ? 8 : buttonsW, 7);
                string trait = m.Trait == MemberTrait.Diligent ? UiKit.Rich(RosterKit.TraitName(m) + " +50%", UiKit.Accent) : RosterKit.TraitName(m);
                // in words too: the lit button alone told the job by colour
                string doing = (m.Job == CampJob.None ? UiKit.Rich(Loc.Get("roster_job_resting"), UiKit.TextDim) : UiKit.Rich(Loc.F("roster_job_now", Loc.Get("roster_job_" + (int)m.Job)), UiKit.Good));
                var sub = UiKit.Text("Sub", row, doing, 12, TextAnchor.UpperLeft, UiKit.TextDim);
                float quirk = RosterKit.RowQuirk(row, m, left, 33 + sub.fontSize * 0.65f);
                if (m.Trait != MemberTrait.None && RosterKit.Fits(sub, trait + " · " + doing, textW - quirk)) UiKit.SetText(sub, trait + " · " + doing); // else the icon says it (the row's tooltip has the words)
                UiKit.Place(sub.rectTransform, 0, 1, 1, 1, left + quirk, -53, narrow ? 8 : buttonsW, 33);
                var buttons = new Button[4];
                for (int b = 0; b < 4; b++)
                {
                    var job = (CampJob)b;
                    var btn = UiKit.Button("Job" + b, row, "", () => _ui.Runner.Act(() => _ui.Game.AssignJob(mm, job)), 11);
                    UiKit.PlaceAt(btn.GetComponent<RectTransform>(), 1, 0, -8 - (3 - b) * 66, narrow ? 6 : (h - 32) / 2f, 62, 32, 1, 0);
                    if (b > 0) { var jj = job; UiKit.Tooltip(btn, () => JobDesc(_ui.Game, jj)); }
                    buttons[b] = btn;
                }
                _rows.Add(new KeyValuePair<Member, Button[]>(m, buttons));
            }
        }
    }
}
