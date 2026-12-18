using UnityEngine;

namespace RatRpg.Unity
{
    // The see-through window's click silhouette (E-R2): the ground's top line across the strip plus the boxes of what
    // stands on it or floats above (fighters, cart, pup, signpost, icons, the dock, the open menu); a modal popup takes
    // the whole window. Everything else — the air, behind the far hills — passes the click to the desktop.
    public sealed partial class UiRoot
    {
        private HitMask _mask;
        private readonly Vector3[] _corners = new Vector3[4];
        private int[] _groundTops = new int[0];
        private const int GroundBand = 8; // screen px per ground column

        /// <summary>Refill the mask from this frame's layout (cheap: a few dozen rectangles).</summary>
        private void UpdateHitMask()
        {
            if (_battle == null || _battleRt == null) return;
            if (_mask == null) { _mask = new HitMask(); HitMask.Current = _mask; }
            _mask.ClearRects();
            _mask.SetModal(_popupLayer != null && _popupLayer.childCount > 0);
            // ground: from the strip's feet line plus the grass, across the strip's width (screen px, bottom-left origin)
            _battleRt.GetWorldCorners(_corners);
            int x0 = Mathf.Max(0, (int)_corners[0].x), x1 = Mathf.RoundToInt(_corners[2].x);
            float k = Mathf.Max(0.01f, _scaler.scaleFactor);
            int top = Mathf.RoundToInt(_corners[0].y + (_battle.FeetY + 3f * _battle.Zoom) * k);
            int bands = Mathf.Max(0, (x1 + GroundBand - 1) / GroundBand);
            if (_groundTops.Length != bands) _groundTops = new int[bands];
            for (int i = 0; i < bands; i++) _groundTops[i] = i * GroundBand + GroundBand > x0 ? top : 0;
            _mask.SetGround(_groundTops, GroundBand);
            _battle.ForEachSolid(AddMaskRect);
            if (_dock != null) AddMaskRect((RectTransform)_dock.transform);
            if (PanelOpen && _menuRt != null) AddMaskRect(_menuRt);
            if (_guide != null) AddMaskRect(_guide);
        }

        private void AddMaskRect(RectTransform rt)
        {
            if (rt == null) return;
            rt.GetWorldCorners(_corners);
            int x = Mathf.RoundToInt(_corners[0].x), y = Mathf.RoundToInt(_corners[0].y);
            _mask.AddRect(x, y, Mathf.RoundToInt(_corners[2].x) - x, Mathf.RoundToInt(_corners[2].y) - y);
        }

        /// <summary>For checks: the published mask (null before the first frame).</summary>
        public HitMask Mask { get { return _mask; } }
    }
}
