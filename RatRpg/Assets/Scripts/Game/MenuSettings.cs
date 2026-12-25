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
        private static readonly int[] StripPercents = { 40, 60, 80, 100 };

        private sealed class Setting
        {
            public Button Row, Less, More;
            public Text Name, Value;
            public Func<string> Label;      // "name: value", split on the row
            public Func<bool> On;           // switches
            public Func<int> Level;         // 0..10 bars
            public Func<bool> Usable;
            public Image Track, Knob;
            public Image[] Pips;
        }

        private UiRoot _ui;
        private MenuColumns _page;
        private readonly List<Setting> _rows = new List<Setting>();

        public void Build(UiRoot ui, RectTransform area)
        {
            _ui = ui;
            _page = new MenuColumns(area);
            var run = _ui.Runner;

            // ---- left: the window, then how things look
            _page.Head(Loc.Get("set_sec_window"), 0);
            Choice(0, d => run.WindowPreset = (WindowTools.SizePreset)(((int)run.WindowPreset + d + 3) % 3), () => Loc.F("set_size", Loc.Get(
                run.WindowPreset == WindowTools.SizePreset.Bar ? "size_bar" : run.WindowPreset == WindowTools.SizePreset.Compact ? "size_compact" : "size_fullwidth")), "set_size_hint");
            // centred; dragging the strip sideways moves it
            Choice(0, d =>
            {
                int next = StripPercents[(Array.IndexOf(StripPercents, StripPercent()) + d + StripPercents.Length) % StripPercents.Length];
                int m = Mathf.RoundToInt(Screen.width * (100 - next) / 200f);
                run.SetStripMargins(m, m);
            }, () => Loc.F("set_strip_length", StripPercent()), "settings_strip_length_hint");
            Switch(0, () => run.AlwaysOnTop = !run.AlwaysOnTop, () => run.AlwaysOnTop, "set_ontop", "set_ontop_hint").Usable = () => WindowTools.SupportsAlwaysOnTop;
            Switch(0, () => run.Transparent = !run.Transparent, () => run.Transparent, "set_transparent", "set_transparent_hint"); // rebuilds the UI (this tab too); falls back to off if unsupported
            Switch(0, () => { run.Borderless = !run.Borderless; _ui.RefreshWindowChrome(); }, () => !run.Borderless, "settings_window_frame", "settings_window_frame_hint");
            Switch(0, () => run.FlashTaskbar = !run.FlashTaskbar, () => run.FlashTaskbar, "settings_flash", "settings_flash_hint");
            if (WindowTools.SupportsAutoStart) Switch(0, () => WindowTools.AutoStart = !WindowTools.AutoStart, () => WindowTools.AutoStart, "settings_autostart", "settings_autostart_hint");
            if (WindowTools.SupportsCaptureHide) Switch(0, () => run.HideFromCapture = !run.HideFromCapture, () => run.HideFromCapture, "settings_hide_capture", "settings_hide_capture_hint");
            Do(0, "settings_next_monitor", "settings_next_monitor_hint", () => { if (!run.NextMonitor()) _ui.Toast(Loc.Get("settings_one_monitor")); });

            _page.Head(Loc.Get("set_sec_display"), 0);
            Choice(0, d => _ui.TextSizeIndex = (_ui.TextSizeIndex + d + UiRoot.TextScales.Length) % UiRoot.TextScales.Length, () => Loc.F("set_textsize", Loc.Get("textsize_" + _ui.TextSizeIndex)), "set_textsize_hint");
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
            }, () => Loc.F("set_worldzoom", BattleView.WorldZoom + "x"), "set_worldzoom_hint");

            // ---- right: sound and notices, the game, the save
            _page.Head(Loc.Get("set_sec_sound"), 1);
            Choice(1, d => UiRoot.QuietToasts = !UiRoot.QuietToasts, () => Loc.Get(UiRoot.QuietToasts ? "set_toasts_quiet" : "set_toasts_all"), "set_toasts_hint");
            Volume(1, () => Sfx.Volume, v => { Sfx.Volume = v; Sfx.Play("coin"); }, "set_volume", "set_volume_hint");
            Volume(1, () => Music.Volume, v => Music.Volume = v, "set_music", "set_music_hint");
            Volume(1, () => Ambience.Volume, v => Ambience.Volume = v, "set_ambience", "set_ambience_hint");
            Switch(1, () => Music.BossLayerOn = !Music.BossLayerOn, () => Music.BossLayerOn, "set_boss_music", "set_boss_music_hint");
            Switch(1, () => Music.Rests = !Music.Rests, () => Music.Rests, "set_music_rests", "set_music_rests_hint");
            Choice(1, d => Music.BackgroundMode = Music.BackgroundMode + d, () => Loc.F("set_bg_music", Loc.Get("bgmode_" + Music.BackgroundMode)), "set_bg_hint");
            Choice(1, d => Sfx.BackgroundMode = Sfx.BackgroundMode + d, () => Loc.F("set_bg_sfx", Loc.Get("bgmode_" + Sfx.BackgroundMode)), "set_bg_hint");

            _page.Head(Loc.Get("set_sec_game"), 1);
            Choice(1, d =>
            {
                var s = _ui.Game.S;
                int lo = (int)Rarity.Uncommon, n = (int)Rarity.Legendary - lo + 1;
                s.KeepMinRarity = lo + (s.KeepMinRarity - lo + d + n) % n;
            }, () => Loc.F("set_keep", Loc.Get("rarity_" + _ui.Game.S.KeepMinRarity)), "set_keep_hint");
            Do(1, "set_help", "set_help_hint", () => ShowHelp(1));

            _page.Head(Loc.Get("set_sec_data"), 1);
            Do(1, "set_export", "set_export_hint", () =>
            {
                GUIUtility.systemCopyBuffer = SaveSystem.Export(_ui.Game);
                _ui.Toast(Loc.Get("save_exported"));
            });
            Do(1, "set_import", "set_import_hint", () =>
            {
                var st = SaveSystem.Import(GUIUtility.systemCopyBuffer);
                if (st == null) { _ui.Toast(UiKit.Rich(Loc.Get("save_import_bad"), UiKit.BadText)); return; }
                _ui.ShowPopup(Loc.Get("set_import"), Loc.F("save_import_confirm", Game.ZoneOf(st.BestStageEver), NumberFormat.Duration(st.PlayTime)),
                    Loc.Get("ok"), () => run.LoadState(st), Loc.Get("cancel"), null);
            });
            Do(1, "set_reset", "set_reset_hint", () => _ui.ShowPopup(Loc.Get("set_reset"), Loc.Get("set_reset_confirm"), Loc.Get("ok"), () => run.ResetSave(), Loc.Get("cancel"), null), true);
            // which build this is, for bug reports (E)
            var ver = _page.Row("Version", 18, 1, UiKit.WithAlpha(UiKit.Bg, 0f));
            var vt = UiKit.Text("T", ver, Loc.F("set_version", Application.version), 10, TextAnchor.MiddleRight, UiKit.TextDim);
            UiKit.Place(vt.rectTransform, 0, 0, 1, 1, 6, 0, 6, 0);
        }

        // ------------------------------------------------------------------ row kinds

        private Setting Add(int col, Func<string> label, string hintKey, Action click)
        {
            var row = _page.Row("Opt", RowH, col, UiKit.WithAlpha(UiKit.Bg, 0f));
            var s = new Setting { Label = label, Row = UiKit.Button("B", row, "", () => { click(); Refresh(); }, 12, RowColor) };
            UiKit.Place((RectTransform)s.Row.transform, 0, 0, 1, 1);
            s.Name = UiKit.Label(s.Row);
            s.Name.alignment = TextAnchor.MiddleLeft;
            UiKit.Place(s.Name.rectTransform, 0, 0, 1, 1, 8, 0, ControlW + 6, 0);
            UiKit.Tooltip(s.Row, () => Loc.Get(hintKey));
            _rows.Add(s);
            return s;
        }

        /// <summary>On/off: a word and a switch, green with the knob to the right when on.</summary>
        private Setting Switch(int col, Action flip, Func<bool> on, string key, string hintKey)
        {
            // the names come from several streams: some end in ": {0}", some are the bare name
            Func<string> label = () =>
            {
                string v = Loc.Get(on() ? "on" : "off"), full = Loc.F(key, v);
                return full.EndsWith(": " + v) ? full : full + ": " + v;
            };
            var s = Add(col, label, hintKey, flip);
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
        private Setting Choice(int col, Action<int> step, Func<string> label, string hintKey)
        {
            var s = Add(col, label, hintKey, () => step(1));
            var well = Control(s, () => step(-1), () => step(1));
            s.Value = UiKit.Text("Value", well, "", 12, TextAnchor.MiddleCenter, UiKit.Accent);
            UiKit.Place(s.Value.rectTransform, 0, 0, 1, 1, 1, 0, 1, 0);
            return s;
        }

        /// <summary>A 0..10 level: ◀ ten bars and the number ▶ (the arrows stop at the ends, a click on the row wraps).</summary>
        private Setting Volume(int col, Func<float> get, Action<float> set, string key, string hintKey)
        {
            Func<int> level = () => Mathf.RoundToInt(get() * 10);
            var s = Add(col, () => Loc.F(key, level()), hintKey, () => set(level() >= 10 ? 0f : (level() + 1) / 10f));
            s.Level = level;
            var well = Control(s, () => set(Mathf.Max(0, level() - 1) / 10f), () => set(Mathf.Min(10, level() + 1) / 10f));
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

        private RectTransform Control(Setting s, Action less, Action more)
        {
            var box = UiKit.Rect("Control", s.Row.transform);
            UiKit.Place(box, 1, 0, 1, 1, -ControlW, 3, 4, 3);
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
            var row = _page.Row("Do", RowH + 2, col, UiKit.WithAlpha(UiKit.Bg, 0f));
            var b = UiKit.Button("Do_" + key, row, Loc.Get(key), act, 12);
            UiKit.Place((RectTransform)b.transform, 0, 0, 1, 1, 0, 1, 0, 1);
            var face = b.GetComponent<Image>();
            UiKit.SetFrame(face, "ui_button", LootArt.Snap(face.transform, 1), UiKit.Hex("8a5a34"));
            if (danger) face.color = UiKit.Hex("ffb8b0");
            UiKit.Label(b).color = LootArt.Ink; // the wood is light
            UiKit.Tooltip(b, () => Loc.Get(hintKey));
        }

        // ------------------------------------------------------------------ state

        public void Refresh()
        {
            _page.Layout();
            foreach (var s in _rows)
            {
                string full = s.Label();
                int cut = full.LastIndexOf(": ", StringComparison.Ordinal);
                bool usable = s.Usable == null || s.Usable();
                UiKit.SetButton(s.Row, cut < 0 ? full : full.Substring(0, cut), usable);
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
                last ? null : Loc.Get("close"), null);
        }

        /// <summary>The strip's length as the nearest of the offered percents (margins are kept in screen pixels).</summary>
        private int StripPercent()
        {
            float w = Mathf.Max(1, Screen.width);
            float p = 100f * (1f - (_ui.Runner.StripMarginLeft + _ui.Runner.StripMarginRight) / w);
            int best = StripPercents[0];
            foreach (int s in StripPercents) if (Mathf.Abs(s - p) < Mathf.Abs(best - p)) best = s;
            return best;
        }

        public void OnGameEvent(GameEvent e) { }
    }
}
