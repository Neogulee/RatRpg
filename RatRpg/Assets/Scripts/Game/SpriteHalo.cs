using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Transparent mode on a dark desktop: dark fighters (bats, roaches, the black cat) sink into the wallpaper.
    /// Four white copies of the sprite, one sprite-pixel off up/down/left/right at ~30% alpha, behind it — a soft rim (C).
    /// Follows the sprite: frame swaps, flips, the knocked-out tilt, fades — touched only when one of those changed (UI-31:
    /// every set property of 28 pictures a frame, most of them the same as before).
    /// </summary>
    public sealed class SpriteHalo : MonoBehaviour
    {
        private const float Alpha = 0.3f;
        private static readonly Vector2[] Dirs = { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) };
        private Image _src;
        private Image[] _rim;
        private Sprite _sprite;
        private bool _shown;
        private float _alpha = -1f;
        private Vector2 _pos, _size;
        private Vector3 _scale, _turn;
        /// <summary>How often a rim was laid again (preview check).</summary>
        public static int Laid;

        public static SpriteHalo Attach(Image sprite, RectTransform parent)
        {
            var h = sprite.gameObject.AddComponent<SpriteHalo>();
            h._src = sprite;
            h._rim = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var im = UiKit.Image("Halo", parent, Color.white);
                im.rectTransform.SetAsFirstSibling(); // behind the sprite, its bars and hat
                h._rim[i] = im;
            }
            h.Sync();
            return h;
        }

        private void Update() { Sync(); }

        private void Sync()
        {
            if (_src == null || _rim == null) return;
            var s = _src.rectTransform;
            var sprite = _src.sprite;
            bool shown = _src.enabled && sprite != null;
            float alpha = _src.color.a;
            Vector2 pos = s.anchoredPosition, size = s.sizeDelta;
            Vector3 scale = s.localScale, turn = s.localEulerAngles;
            if (alpha == _alpha && shown == _shown && sprite == _sprite && pos.x == _pos.x && pos.y == _pos.y && size.x == _size.x && size.y == _size.y
                && scale.x == _scale.x && scale.y == _scale.y && turn.z == _turn.z) return;
            _alpha = alpha; _shown = shown; _sprite = sprite; _pos = pos; _size = size; _scale = scale; _turn = turn;
            Laid++;
            float px = _src.sprite != null && _src.sprite.rect.width > 0 ? Mathf.Abs(s.sizeDelta.x) / _src.sprite.rect.width : 2f;
            for (int i = 0; i < 4; i++)
            {
                var im = _rim[i];
                im.sprite = _src.sprite;
                im.enabled = _src.enabled && _src.sprite != null;
                var r = im.rectTransform;
                r.anchorMin = s.anchorMin; r.anchorMax = s.anchorMax; r.pivot = s.pivot;
                r.sizeDelta = s.sizeDelta;
                r.anchoredPosition = new Vector2(s.anchoredPosition.x + Dirs[i].x * px, s.anchoredPosition.y + Dirs[i].y * px);
                r.localScale = s.localScale;
                r.localEulerAngles = s.localEulerAngles;
                im.color = new Color(1, 1, 1, Alpha * _src.color.a);
            }
        }
    }
}
