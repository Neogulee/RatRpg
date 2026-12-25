using UnityEngine;
using System.Collections;

namespace RatRpg.Unity
{
    /// <summary>
    /// "What you see is the game" for the see-through window (user, 12-20: it was unclear when a click hits the game and
    /// when the window behind). The silhouette (<see cref="HitMask"/>) is boxes and a ground line: 17% of what it caught was
    /// empty air (the space above and between the heroes, the sky inside the dock's box) and 14% of what is drawn let
    /// the click through (trees, fences, bushes, hills, the camp's mound). So at the end of each frame, while the
    /// cursor is over the window, read back the few pixels under it: any drawn pixel nearby = the game takes the click,
    /// all transparent = the desktop does. The mask stays the fallback (no sample yet, a failed read-back, the editor).
    /// </summary>
    public sealed class PixelHit : MonoBehaviour
    {
        public static PixelHit Current;

        /// <summary>Run right after each sample (GameRunner: decide click-through on the same frame as the read-back).</summary>
        public static System.Action AfterSample;

        private const int Size = 5;             // 5x5: two pixels of slack around a thin outline
        private const byte AlphaMin = 24;        // shadows and anti-aliased edges count, the cleared air (0) does not
        private Texture2D _tex;
        private bool _failed;
        private int _sx = -1, _sy = -1;
        private float _sTime = -10f;

        /// <summary>Can anything be drawn at this client point? (GameRunner: inside the strip's world, or in the click
        /// mask's boxes, i.e. the menu.) Elsewhere - most of the screen - nothing is read: it is the desktop's.</summary>
        public static System.Func<int, int, bool> CanBeDrawn;

        // for the [perf] line
        public static int Reads;
        public static float ReadMsTotal, ReadMsMax;
        private readonly System.Diagnostics.Stopwatch _clock = new System.Diagnostics.Stopwatch();
        private bool _drawn;

        private void Awake() { Current = this; }

        private IEnumerator Start()
        {
            var eof = new WaitForEndOfFrame();
            while (true)
            {
                yield return eof;
                Sample();
                if (AfterSample != null) AfterSample();
            }
        }

        private void Sample()
        {
            if (_failed || !WindowTools.IsTransparent) return;
            int x, y;
            if (!WindowTools.TryCursorClient(out x, out y)) return;
            float now = Time.unscaledTime;
            if (CanBeDrawn != null && !CanBeDrawn(x, y)) { _drawn = false; _sx = x; _sy = y; _sTime = now; return; }
            if (!HitMask.ShouldSample(WindowTools.LeftButtonHeld, x - _sx, y - _sy, now - _sTime)) return;
            try
            {
                Watchdog.Phase = "pixel read (waiting for the GPU)";
                _clock.Reset(); _clock.Start();
                if (_tex == null) _tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                int x0 = Mathf.Clamp(x - Size / 2, 0, Mathf.Max(0, Screen.width - Size));
                int y0 = Mathf.Clamp(y - Size / 2, 0, Mathf.Max(0, Screen.height - Size));
                _tex.ReadPixels(new Rect(x0, y0, Size, Size), 0, 0, false); // the back buffer, after the overlay UI drew
                var px = _tex.GetPixels32();
                bool drawn = false;
                for (int i = 0; i < px.Length && !drawn; i++) drawn = px[i].a >= AlphaMin;
                _drawn = drawn;
                _sx = x; _sy = y; _sTime = now;
                float ms = (float)_clock.Elapsed.TotalMilliseconds;
                Reads++; ReadMsTotal += ms;
                if (ms > ReadMsMax) ReadMsMax = ms;
                if (ms > 50f) Debug.LogWarning("[hitch] " + GameRunner.Clock() + " pixel read took " + ms.ToString("0") + "ms");
                Watchdog.Phase = "after the pixel read (drawing, the OS)";
            }
            catch (System.Exception e)
            {
                _failed = true; // keep the silhouette from now on
                Debug.LogWarning("[window] pixel hit test off, using the silhouette: " + e.Message);
            }
        }

        /// <summary>
        /// The game's answer for the point <paramref name="p"/> (screen px), if there is a fresh sample close to it:
        /// taken in the last moment (0.2 s) within a few pixels. Otherwise false (ask the silhouette).
        /// </summary>
        public bool TryHits(Vector2 p, out bool hit)
        {
            hit = false;
            if (_failed || Time.unscaledTime - _sTime > 0.2f) return false;
            if (Mathf.Abs(p.x - _sx) > 3 || Mathf.Abs(p.y - _sy) > 3) return false;
            hit = _drawn;
            return true;
        }

        /// <summary>For the [perf] line and checks.</summary>
        public bool Working { get { return !_failed && _sTime >= 0; } }
    }
}
