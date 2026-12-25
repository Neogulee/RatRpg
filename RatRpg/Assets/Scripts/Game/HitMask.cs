using System;

namespace RatRpg.Unity
{
    /// <summary>
    /// Where the transparent strip takes clicks, as a silhouette instead of rectangles (redesign R2): the ground's top
    /// line (one height per column band) plus the boxes of things standing on it or floating above (sprites, the dock
    /// building, popups). Everything else — open air, behind a mountain silhouette — passes the click to the desktop.
    /// The drawing side (B) fills it whenever the scene changes; GameRunner asks it every frame. No UnityEngine, no
    /// allocation per frame (arrays are reused), so it can be tested outside Unity.
    /// Coordinates: screen pixels, origin bottom-left (Unity's screen space).
    /// </summary>
    public sealed class HitMask
    {
        /// <summary>The mask for the running game; null until the drawing side publishes one.</summary>
        public static HitMask Current;

        /// <summary>Extra pixels around every solid shape, so small sprites are not fiddly to hit.</summary>
        public int Pad = 3;

        private int[] _groundTop = new int[0]; // per band: highest solid y (exclusive), 0 = nothing
        private int _band = 1, _bands;
        private int[] _rx = new int[32], _ry = new int[32], _rw = new int[32], _rh = new int[32];
        private int _rects;
        private bool _modal;

        /// <summary>
        /// Ground silhouette: <paramref name="tops"/>[i] = height in px of the ground top for columns
        /// [i*band, (i+1)*band). Pass e.g. one value per logical pixel column times zoom. Copied.
        /// </summary>
        public void SetGround(int[] tops, int band)
        {
            if (band < 1) band = 1;
            int n = tops == null ? 0 : tops.Length;
            if (_groundTop.Length < n) _groundTop = new int[n];
            if (n > 0) Array.Copy(tops, _groundTop, n);
            _bands = n;
            _band = band;
        }

        /// <summary>Start a new list of solid boxes (call before adding this frame's sprites/buttons).</summary>
        public void ClearRects() { _rects = 0; _modal = false; }

        /// <summary>Something solid: a sprite, a building, a button, a popup card.</summary>
        public void AddRect(int x, int y, int w, int h)
        {
            if (w <= 0 || h <= 0) return;
            if (_rects == _rx.Length)
            {
                int m = _rx.Length * 2;
                Array.Resize(ref _rx, m); Array.Resize(ref _ry, m); Array.Resize(ref _rw, m); Array.Resize(ref _rh, m);
            }
            _rx[_rects] = x; _ry[_rects] = y; _rw[_rects] = w; _rh[_rects] = h;
            _rects++;
        }

        /// <summary>A modal popup is open: the whole window takes clicks (a click outside closes it).</summary>
        public void SetModal(bool modal) { _modal = modal; }

        public int RectCount { get { return _rects; } }

        /// <summary>A modal popup is open (the whole window takes clicks).</summary>
        public bool Modal { get { return _modal; } }

        /// <summary>
        /// Is a GPU read-back worth it now (PixelHit; it makes the CPU wait for the frame)? Never while a button is held
        /// (click-through does not change then); else when the cursor moved, or 0.1 s passed (the picture moves too).
        /// </summary>
        public static bool ShouldSample(bool buttonHeld, int movedX, int movedY, float sinceLast)
        {
            return !buttonHeld && (movedX != 0 || movedY != 0 || sinceLast >= 0.1f || sinceLast < 0f);
        }

        /// <summary>Does the game want a click at (x, y)?</summary>
        public bool Hits(int x, int y)
        {
            if (_modal) return true;
            if (_bands > 0 && x >= 0)
            {
                // the ground top at x, or at a neighbour within Pad (grass tufts one band wide stay easy to hit)
                int lo = Math.Max(0, (x - Pad) / _band), hi = Math.Min(_bands - 1, (x + Pad) / _band);
                for (int i = lo; i <= hi; i++)
                    if (y < _groundTop[i] + Pad) return true;
            }
            for (int i = 0; i < _rects; i++)
            {
                if (x >= _rx[i] - Pad && x < _rx[i] + _rw[i] + Pad && y >= _ry[i] - Pad && y < _ry[i] + _rh[i] + Pad) return true;
            }
            return false;
        }
    }
}
