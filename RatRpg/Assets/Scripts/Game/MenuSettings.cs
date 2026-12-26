using System;
using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// The settings page (12-25, after the user's screenshot of eleven identical long buttons): one row per setting with its
    /// name on the left and what it is set to on the right — a switch for on/off, "◀ value ▶" for a choice, a level bar for
    /// a volume. Things that <i>do</i> something (another monitor, export, reset) are wooden buttons, so they never look
    /// like a value. Clicking anywhere on a row steps it; every row explains itself on hover.
    /// </summary>
    public sealed class SettingsTab : ITab
    {
        private const float RowH = 26f, ControlW = 148f, ArrowW = 20f;
        private static readonly Color RowColor = UiKit.PanelLight, Well = UiKit.Hex("2f2736"), SwitchOn = UiKit.Hex("5f9a43"), SwitchOff = UiKit.Hex("6a5f74");

        private sealed class Setting
        {
            public Button Row, Less, More;
            public Text Name, Value;
            public Func<string> Label;      // "name: value", split on the row
            public Func<bool> On;           // switches
            public Func<int> Level;         // 0..10 bars
            public Func<bool> Usable;
            public Func<bool> Faint;        // means nothing in this mode (its help says why)
            public Image Track, Knob;
            public Image[] Pips;
        }

        /// <summary>For the preview: draw the rows only Windows has, so the page is as long as on the player's screen.</summary>
        public static bool ShowWindowsRows;

        private UiRoot _ui;
        private MenuColumns _page;
        private readonly List<Setting> _rows = new List<Setting>();

        private static int NumStyleShown() { return Loc.Lang == "ko" ? NumberFormat.Style : NumberFormat.Style % 2; }

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _page = new MenuColumns(area) { Squeeze = 0.72f }; // all of it at once in a full-height menu, at every text size
            var run = _ui.Runner;

            // ---- left: what is used most — sound and notices, then how things look
            _page.Head(Loc.Get("set_sec_sound"), 0);
            Choice(0, d => UiRoot.QuietToasts = !UiRoot.QuietToasts, () => Loc.Get(UiRoot.QuietToasts ? "set_toasts_quiet" : "set_toasts_all"), "set_toasts_hint");
            Volume(0, () => Sfx.Volume, v => { Sfx.Volume = v; Sfx.Play("coin"); }, "set_volume", "set_volume_hint");
            Volume(0, () => Music.Volume, v => Music.Volume = v, "set_music", "set_music_hint");
            Volume(0, () => Ambience.Volume, v => Ambience.Volume = v, "set_ambience", "set_ambience_hint");
            Switch(0, () => Music.BossLayerOn = !Music.BossLayerOn, () => Music.BossLayerOn, "set_boss_music", "set_boss_music_hint");
            Switch(0, () => Music.Rests = !Music.Rests, () => Music.Rests, "set_music_rests", "set_music_rests_hint");
            Choice(0, d => Music.BackgroundMode = Music.BackgroundMode + d, () => Loc.F("set_bg_music", Loc.Get("bgmode_" + Music.BackgroundMode)), "set_bg_hint");
            Choice(0, d => Sfx.BackgroundMode = Sfx.BackgroundMode + d, () => Loc.F("set_bg_sfx", Loc.Get("bgmode_" + Sfx.BackgroundMode)), "set_bg_hint");

            _page.Head(Loc.Get("set_sec_display"), 0);
            Choice(0, d => _ui.TextSizeIndex = (_ui.TextSizeIndex + d + UiRoot.TextScales.Length) % UiRoot.TextScales.Length, () => Loc.F("set_textsize", Loc.Get("textsize_" + _ui.TextSizeIndex)), "set_textsize_hint");
            Choice(0, d =>
            {
                int n = Loc.Lang == "ko" ? 3 : 2; // Korean units exist in Korean only
                _ui.Game.S.NumberStyle = NumberFormat.Style = (Mathf.Min(_ui.Game.S.NumberStyle, n - 1) + d + n) % n;
            }, () => Loc.F("set_numstyle", Loc.Get("numstyle_" + NumStyleShown())), "set_numstyle_hint", 196f);
            Choice(0, d => run.SetLanguage(Loc.Lang == "ko" ? "en" : "ko"), () => Loc.Get("set_language"), "set_language_hint");
            Choice(0, d => _ui.UiScaleIndex = (_ui.UiScaleIndex + d + UiRoot.UiScales.Length) % UiRoot.UiScales.Length, () =>
            {
                int uz = UiRoot.UiScales[_ui.UiScaleIndex];
                return Loc.F("set_uizoom", uz == 0 ? Loc.F("zoom_auto", _ui.UiZoom) : uz + "x");
            }, "set_uizoom_hint");
            Choice(0, d =>
            {
                int z = BattleView.WorldZoom + d;
                BattleView.WorldZoom = z > BattleView.MaxZoom ? BattleView.MinZoom : z < BattleView.MinZoom ? BattleView.MaxZoom : z;
            }, () => Loc.F("set_worldzoom", BattleView.WorldZoom + "x"), () => Loc.Get("set_charzoom_hint") + "\n" + Loc.Get("keys_hint"));

            // ---- right: the window, the game, the save
            _page.Head(Loc.Get("set_sec_window"), 1);
            // one row for "how long": see-through, both the preset and the strip length moved the same strip and disagreed
            // about it (UI-20), so there it is the length with its real pixels; opaque, the window's preset
            Choice(1, StepWindow, () => run.FullCanvas ? StripLabel() : Loc.F("set_size", Loc.Get(
                run.WindowPreset == WindowTools.SizePreset.Bar ? "size_bar" : run.WindowPreset == WindowTools.SizePreset.Compact ? "size_compact" : "size_fullwidth")),
                () => Loc.Get(run.FullCanvas ? "settings_strip_length_hint" : "set_size_hint"));
            Switch(1, () => run.AlwaysOnTop = !run.AlwaysOnTop, () => run.AlwaysOnTop, "set_ontop", "set_ontop_hint").Usable = () => WindowTools.SupportsAlwaysOnTop;
            Switch(1, () => run.Transparent = !run.Transparent, () => run.Transparent, "set_transparent", "set_transparent_hint"); // rebuilds the UI (this tab too); falls back to off if unsupported
            Switch(1, () => { run.Borderless = !run.Borderless; _ui.RefreshWindowChrome(); }, () => !run.Borderless, "settings_window_frame",
                () => run.FullCanvas ? Loc.Get("set_frame_clear") : Loc.Get("settings_window_frame_hint")).Faint = () => run.FullCanvas;
            Switch(1, () => run.FlashTaskbar = !run.FlashTaskbar, () => run.FlashTaskbar, "settings_flash", "settings_flash_hint");
            if (WindowTools.SupportsAutoStart || ShowWindowsRows) Switch(1, () => WindowTools.AutoStart = !WindowTools.AutoStart, () => WindowTools.AutoStart, "settings_autostart", "settings_autostart_hint");
            if (WindowTools.SupportsCaptureHide || ShowWindowsRows) Switch(1, () => run.HideFromCapture = !run.HideFromCapture, () => run.HideFromCapture, "settings_hide_capture", "settings_hide_capture_hint");
            Do(1, "settings_next_monitor", "settings_next_monitor_hint", () => { if (!run.NextMonitor()) _ui.Toast(Loc.Get("settings_one_monitor")); });

            _page.Head(Loc.Get("set_sec_game"), 1);
            Choice(1, d =>
            {
                var s = _ui.Game.S;
                int lo = (int)Rarity.Uncommon, n = (int)Rarity.Legendary - lo + 1;
                s.KeepMinRarity = lo + (s.KeepMinRarity - lo + d + n) % n;
            }, () => Loc.F("set_keep", Loc.Get("rarity_" + _ui.Game.S.KeepMinRarity)), "set_keep_hint");
            Do(1, "set_help", "set_help_hint", () => ShowHelp(1));

            // which build this is, for bug reports (E): at the end of the last heading
            var head = _page.Head(Loc.Get("set_sec_data"), 1);
            var vt = UiKit.Text("Version", head.transform.parent, Loc.F("set_version", Application.version), 10, TextAnchor.LowerRight, UiKit.TextDim);
            UiKit.Place(vt.rectTransform, 0, 0, 1, 1, 60, 1, 6, 0);
            // out and in are a pair: side by side (what goes where is in their help)
            var pair = DoRow();
            DoButton(pair, 0, 0.5f, "set_export", Loc.Get("set_export_short"), "set_export_hint", () =>
            {
                GUIUtility.systemCopyBuffer = SaveSystem.Export(_ui.Game);
                _ui.Toast(Loc.Get("save_exported"));
            });
            DoButton(pair, 0.5f, 1, "set_import", Loc.Get("set_import_short"), "set_import_hint", () =>
            {
                var st = SaveSystem.Import(GUIUtility.systemCopyBuffer);
                if (st == null) { _ui.Toast(UiKit.Rich(Loc.Get("save_import_bad"), UiKit.BadText)); return; }
                _ui.ShowPopup(Loc.Get("set_import"), Loc.F("save_import_confirm", Game.ZoneOf(st.BestStageEver), NumberFormat.Duration(st.PlayTime)),
                    Loc.Get("ok"), () => run.LoadState(st), Loc.Get("cancel"), null);
            });
            Do(1, "set_reset", "set_reset_hint", () => _ui.ShowPopup(Loc.Get("set_reset"), Loc.Get("set_reset_confirm"), Loc.Get("ok"), () => run.ResetSave(), Loc.Get("cancel"), null), true);
        }

        // ------------------------------------------------------------------ row kinds

        private Setting Add(int col, Func<string> label, Func<string> hint, Action click, float controlW = ControlW)
        {
            var row = _page.Row("Opt", RowH, col, UiKit.WithAlpha(UiKit.Bg, 0f));
            var s = new Setting { Label = label, Row = UiKit.Button("B", row, "", () => { click(); Refresh(); }, 12, RowColor) };
            UiKit.Place((RectTransform)s.Row.transform, 0, 0, 1, 1);
            s.Name = UiKit.Label(s.Row);
            s.Name.alignment = TextAnchor.MiddleLeft;
            UiKit.Place(s.Name.rectTransform, 0, 0, 1, 1, 8, 0, controlW + 6, 0);
            UiKit.Tooltip(s.Row, hint);
            _rows.Add(s);
            return s;
        }

        /// <summary>On/off: a word and a switch, green with the knob to the right when on.</summary>
        private Setting Switch(int col, Action flip, Func<bool> on, string key, string hintKey) { return Switch(col, flip, on, key, () => Loc.Get(hintKey)); }
        private Setting Switch(int col, Action flip, Func<bool> on, string key, Func<string> hint)
        {
            // the names come from several streams: some end in ": {0}", some are the bare name
            Func<string> label = () =>
            {
                string v = Loc.Get(on() ? "on" : "off"), full = Loc.F(key, v);
                return full.EndsWith(": " + v) ? full : full + ": " + v;
            };
            var s = Add(col, label, hint, flip);
            s.On = on;
            UiKit.Place(s.Name.rectTransform, 0, 0, 1, 1, 8, 0, 78, 0);
            s.Value = UiKit.Text("Value", s.Row.transform, "", 12, TextAnchor.MiddleRight);
            UiKit.Place(s.Value.rectTransform, 1, 0, 1, 1, -78, 0, 42, 0);
            s.Track = UiKit.Image("Track", s.Row.transform, SwitchOff);
            UiKit.PlaceAt(s.Track.rectTransform, 1, 0.5f, -6, 0, 32, 16, 1, 0.5f);
            s.Knob = UiKit.Image("Knob", s.Track.transform, UiKit.TextColor);
            return s;
        }

        /// <summary>One of several values: ◀ value ▶ (a click elsewhere on the row is ▶).</summary>
        private Setting Choice(int col, Action<int> step, Func<string> label, string hintKey, float controlW = ControlW) { return Choice(col, step, label, () => Loc.Get(hintKey), controlW); }
        private Setting Choice(int col, Action<int> step, Func<string> label, Func<string> hint, float controlW = ControlW)
        {
            var s = Add(col, label, hint, () => step(1), controlW);
            s.Row.gameObject.AddComponent<HoldRepeat>().Right = () => { step(-1); Refresh(); }; // right-click = back
            var well = Control(s, () => step(-1), () => step(1), controlW);
            s.Value = UiKit.Text("Value", well, "", 12, TextAnchor.MiddleCenter, UiKit.Accent);
            UiKit.Place(s.Value.rectTransform, 0, 0, 1, 1, 1, 0, 1, 0);
            return s;
        }

        /// <summary>A 0..10 level: ◀ ten bars and the number ▶ (it stops at the ends; hold an arrow to keep going).</summary>
        private Setting Volume(int col, Func<float> get, Action<float> set, string key, string hintKey)
        {
            Func<int> level = () => Mathf.RoundToInt(get() * 10);
            Action less = () => { if (level() > 0) set((level() - 1) / 10f); }, more = () => { if (level() < 10) set((level() + 1) / 10f); };
            var s = Add(col, () => Loc.F(key, level()), () => Loc.Get(hintKey), more);
            s.Row.gameObject.AddComponent<HoldRepeat>().Right = () => { less(); Refresh(); };
            s.Level = level;
            var well = Control(s, less, more);
            s.Less.gameObject.AddComponent<HoldRepeat>().Repeat = () => { less(); Refresh(); };
            s.More.gameObject.AddComponent<HoldRepeat>().Repeat = () => { more(); Refresh(); };
            s.Pips = new Image[10];
            for (int i = 0; i < 10; i++)
            {
                s.Pips[i] = UiKit.Image("Pip", well, SwitchOff);
                UiKit.PlaceAt(s.Pips[i].rectTransform, 0, 0.5f, 5 + i * 7, 0, 5, 10, 0, 0.5f);
            }
            s.Value = UiKit.Text("Value", well, "", 12, TextAnchor.MiddleRight, UiKit.Accent);
            UiKit.Place(s.Value.rectTransform, 0, 0, 1, 1, 74, 0, 4, 0);
            return s;
        }

        private RectTransform Control(Setting s, Action less, Action more, float controlW = ControlW)
        {
            var box = UiKit.Rect("Control", s.Row.transform);
            UiKit.Place(box, 1, 0, 1, 1, -controlW, 2, 4, 2);
            var well = UiKit.Image("Well", box, Well);
            UiKit.Place(well.rectTransform, 0, 0, 1, 1, ArrowW + 1, 0, ArrowW + 1, 0);
            s.Less = UiKit.Button("Less", box, "◀", () => { less(); Refresh(); }, 11);
            UiKit.Place((RectTransform)s.Less.transform, 0, 0, 0, 1, 0, 0, -ArrowW, 0);
            s.More = UiKit.Button("More", box, "▶", () => { more(); Refresh(); }, 11);
            UiKit.Place((RectTransform)s.More.transform, 1, 0, 1, 1, -ArrowW, 0, 0, 0);
            return well.rectTransform;
        }

        /// <summary>Something that happens when pressed: a wooden button, unlike any setting.</summary>
        private void Do(int col, string key, string hintKey, Action act, bool danger = false)
        {
            DoButton(DoRow(col), 0, 1, key, Loc.Get(key), hintKey, act, danger);
        }

        private RectTransform DoRow(int col = 1) { return _page.Row("Do", RowH + 2, col, UiKit.WithAlpha(UiKit.Bg, 0f)); }

        private void DoButton(RectTransform row, float x0, float x1, string key, string label, string hintKey, Action act, bool danger = false)
        {
            var b = UiKit.Button("Do_" + key, row, label, act, 12);
            UiKit.Place((RectTransform)b.transform, x0, 0, x1, 1, x0 > 0 ? 2 : 0, 1, x1 < 1 ? 2 : 0, 1);
            var face = b.GetComponent<Image>();
            UiKit.SetFrame(face, "ui_button", LootArt.Snap(face.transform, 1), UiKit.Hex("8a5a34"));
            if (danger) face.color = UiKit.Hex("ffcfc8");
            _wood.Add(face);
            UiKit.Label(b).color = LootArt.Ink; // the wood is light
            UiKit.Tooltip(b, () => Loc.Get(hintKey));
        }

        // ------------------------------------------------------------------ state

        private readonly List<Image> _wood = new List<Image>();

        public void Refresh()
        {
            _page.Layout();
            foreach (var w in _wood) w.pixelsPerUnitMultiplier = 1f / LootArt.Snap(w.transform, 1); // the text size may have changed right here
            foreach (var s in _rows)
            {
                string full = s.Label();
                int cut = full.LastIndexOf(": ", StringComparison.Ordinal);
                bool usable = s.Usable == null || s.Usable();
                UiKit.SetButton(s.Row, cut < 0 ? full : full.Substring(0, cut), usable);
                float a = s.Faint != null && s.Faint() ? 0.45f : 1f;
                s.Name.color = UiKit.WithAlpha(UiKit.TextColor, a);
                string value = cut < 0 ? "" : full.Substring(cut + 2);
                if (s.On != null)
                {
                    bool on = s.On();
                    UiKit.SetText(s.Value, value);
                    s.Value.color = on ? UiKit.Good : UiKit.TextDim;
                    s.Track.color = on ? SwitchOn : SwitchOff;
                    UiKit.PlaceAt(s.Knob.rectTransform, on ? 1 : 0, 0.5f, on ? -2 : 2, 0, 12, 12, on ? 1 : 0, 0.5f);
                }
                else if (s.Level != null)
                {
                    int lv = s.Level();
                    UiKit.SetText(s.Value, lv.ToString());
                    s.Value.color = lv > 0 ? UiKit.Accent : UiKit.TextDim;
                    for (int i = 0; i < s.Pips.Length; i++) s.Pips[i].color = i < lv ? UiKit.Accent : SwitchOff;
                    s.Less.interactable = lv > 0;
                    s.More.interactable = lv < 10;
                }
                else UiKit.SetText(s.Value, value);
            }
        }

        private void ShowHelp(int page)
        {
            bool last = page >= 5;
            _ui.ShowPopup(Loc.Get("help_" + page + "_t"), Loc.Get("help_" + page),
                last ? Loc.Get("ok") : Loc.Get("help_next"), last ? (Action)null : () => ShowHelp(page + 1),
                last ? null : Loc.Get("close"), null, true); // Enter turns the page
        }

        /// <summary>◀▶ on the window row: the preset, or see-through the next shorter/longer of a few strip lengths (centred; drag it to move).</summary>
        private void StepWindow(int d)
        {
            var run = _ui.Runner;
            if (!run.FullCanvas) { run.WindowPreset = (WindowTools.SizePreset)(((int)run.WindowPreset + d + 3) % 3); return; }
            var sizes = StripSizes();
            int now = StripWidth(), to = -1;
            if (d > 0) { for (int i = 0; i < sizes.Count && to < 0; i++) if (sizes[i] > now + 2) to = i; if (to < 0) to = 0; }
            else { for (int i = sizes.Count - 1; i >= 0 && to < 0; i--) if (sizes[i] < now - 2) to = i; if (to < 0) to = sizes.Count - 1; }
            int rest = Mathf.Max(0, Screen.width - sizes[to]);
            run.SetStripMargins(rest / 2, rest - rest / 2);
        }

        /// <summary>Offered strip lengths in screen px, shortest first: 1000 px, 1280 px, 60 %, 80 %, the whole width.</summary>
        private static List<int> StripSizes()
        {
            var l = new List<int>();
            foreach (int w in new[] { 1000, 1280, Mathf.RoundToInt(Screen.width * 0.6f), Mathf.RoundToInt(Screen.width * 0.8f), Screen.width })
                if (w <= Screen.width && !l.Exists(x => Mathf.Abs(x - w) <= 2)) l.Add(w);
            l.Sort();
            return l;
        }

        private int StripWidth() { return Mathf.RoundToInt(_ui.Runner.WorldRect.W); }

        /// <summary>"Strip length: 60% · 1152px" — what is really on screen, whoever set it.</summary>
        private string StripLabel()
        {
            int w = StripWidth();
            return Loc.F("set_strip_length", Mathf.RoundToInt(100f * w / Mathf.Max(1, Screen.width)) + "% · " + w + "px");
        }

        public void OnGameEvent(GameEvent e) { }
    }
}
