using System;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#endif

namespace RatRpg.Unity
{
    /// <summary>
    /// "[drag]" lines in Player.log (12-22 playtest P1: "the window does not move" and the log said nothing). One line per
    /// press on the game that travelled a drag's distance: what was under the cursor, and whether anything moved.
    /// </summary>
    public static class DragLog
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const int Travel = 30, MaxLines = 40; // screen px; lines per run
        private static bool _held, _onGame, _dragged;
        private static int _x, _y, _dx, _dy, _lines;
        private static string _under, _before;

        /// <param name="place">Describes what a drag moves and where it is now.</param>
        public static void Tick(Func<string> place)
        {
            if (_lines >= MaxLines) return;
            bool held = WindowTools.LeftButtonHeld;
            int x, y;
            bool inside = WindowTools.TryCursorClient(out x, out y);
            if (held && !_held)
            {
                _dragged = false; _dx = _dy = 0; _x = x; _y = y;
                // click-through on = the press went to the window behind; that is the point of it, not a failed drag
                _onGame = inside && !WindowTools.IsClickThrough;
                if (_onGame) { _under = Under(x, y); _before = place(); }
            }
            if (held && _onGame)
            {
                if (WindowTools.IsDragging) _dragged = true;
                if (inside && Math.Abs(x - _x) + Math.Abs(y - _y) > Math.Abs(_dx) + Math.Abs(_dy)) { _dx = x - _x; _dy = y - _y; }
            }
            if (!held && _held && _onGame && Math.Abs(_dx) + Math.Abs(_dy) >= Travel)
            {
                _lines++;
                string after = place();
                Debug.Log("[drag] " + GameRunner.Clock() + " " + (_dragged ? after == _before ? "taken but NOTHING MOVED" : "moved" : "not a window drag") +
                    ": cursor " + _dx + "," + _dy + " (up +) from " + _x + "," + _y + " on " + _under + "; " + _before + " -> " + after +
                    "; handle " + (WindowDragHandle.Enabled ? "on" : "off") + ", " + (WindowTools.IsForeground ? "foreground" : "not foreground") +
                    (_lines == MaxLines ? " (last [drag] line of this run)" : ""));
            }
            _held = held;
        }

        /// <summary>What the UI would give a press here: the topmost raycast target and its parents.</summary>
        private static string Under(int x, int y)
        {
            var es = EventSystem.current;
            if (es == null) return "no event system";
            var hits = new List<RaycastResult>();
            es.RaycastAll(new PointerEventData(es) { position = new Vector2(x, y) }, hits);
            if (hits.Count == 0) return "nothing";
            string path = "";
            for (var t = hits[0].gameObject.transform; t != null; t = t.parent) path = path.Length == 0 ? t.gameObject.name : t.gameObject.name + "/" + path;
            return path;
        }
#else
        public static void Tick(Func<string> place) { }
#endif
    }
}
