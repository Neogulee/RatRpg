using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// A scrolling page of fixed-height rows in two columns (R4b): side by side in the wide menu window, one under the
    /// other in a narrow one. Rows are added top to bottom, each to the left (0) or right (1) column.
    /// </summary>
    public sealed class MenuColumns
    {
        private struct Block { public RectTransform Rt; public float H; public int Col; public bool Firm; }

        public const float TwoColumnsFrom = 560f, ColumnGap = 8f, RowGap = 2f, ThumbRoom = 6f;
        private readonly RectTransform _area, _body;
        private readonly LayoutElement _size;
        private readonly List<Block> _blocks = new List<Block>();
        private bool _two, _laid;
        private float _laidH = -1;

        /// <summary>
        /// How far (0..1) the rows may be lowered so that the whole page shows at once; 1 = never. A page a little longer than
        /// the window otherwise ends in half a row (user 12-26: the last button of the settings). Longer than that: it scrolls.
        /// </summary>
        public float Squeeze = 1f;

        public MenuColumns(RectTransform area)
        {
            _area = area;
            ScrollRect sr;
            var list = UiKit.ScrollList("List", area, out sr);
            UiKit.Place((RectTransform)sr.transform, 0, 0, 1, 1);
            ScrollThumb.Add((RectTransform)sr.transform);
            _body = UiKit.Row("Columns", list, 0, UiKit.WithAlpha(UiKit.Bg, 0f));
            _size = _body.GetComponent<LayoutElement>();
        }

        public int Count { get { return _blocks.Count; } }

        public RectTransform Row(string name, float height, int column, Color? color = null)
        {
            var rt = UiKit.Image(name, _body, color ?? UiKit.Panel).rectTransform;
            _blocks.Add(new Block { Rt = rt, H = height, Col = column });
            _laid = false;
            return rt;
        }

        /// <summary>A small gold heading over a group of rows.</summary>
        public Text Head(string text, int column)
        {
            var row = Row("Section", 18, column, UiKit.WithAlpha(UiKit.Bg, 0f));
            var b = _blocks[_blocks.Count - 1];
            b.Firm = true; // as low as its words allow already
            _blocks[_blocks.Count - 1] = b;
            var t = UiKit.Text("T", row, text, 11, TextAnchor.LowerLeft, UiKit.Accent);
            UiKit.Place(t.rectTransform, 0, 0, 1, 1, 6, 1, 4, 0);
            return t;
        }

        /// <summary>Drop every row from the <paramref name="n"/>-th on (a page that rebuilds its lower part).</summary>
        public void RemoveFrom(int n)
        {
            for (int i = _blocks.Count - 1; i >= n; i--) { Object.Destroy(_blocks[i].Rt.gameObject); _blocks.RemoveAt(i); }
            _laid = false;
        }

        /// <summary>Call from the tab's Refresh: places the rows when some were added or the window's width class changed.</summary>
        public void Layout()
        {
            bool two = _area.rect.width >= TwoColumnsFrom;
            float room = _area.rect.height - 4; // the viewport's edge and the list's padding
            if (_laid && two == _two && (Squeeze >= 1 || Mathf.Abs(room - _laidH) < 0.5f)) return;
            _two = two; _laid = true; _laidH = room;
            _k = Fitting(two, room);
            _px = UiKit.CanvasScaleOf != null ? Mathf.Max(0.01f, UiKit.CanvasScaleOf(_area)) : 1f;
            float left = 0, right = 0;
            foreach (var b in _blocks) if (b.Col == 0) left = Put(b, left, 0f, two ? 0.5f : 1f, 0, two ? ColumnGap / 2 : ThumbRoom);
            if (!two) right = left;
            foreach (var b in _blocks) if (b.Col != 0) right = Put(b, right, two ? 0.5f : 0f, 1f, two ? ColumnGap / 2 : 0, ThumbRoom);
            _size.minHeight = _size.preferredHeight = Mathf.Max(left, right) - RowGap;
        }

        private float _k = 1, _px = 1;

        /// <summary>The factor on every row's height at which the longer column just fits, or 1 when it fits as it is or would get too low.</summary>
        private float Fitting(bool two, float room)
        {
            if (Squeeze >= 1) return 1;
            float k = 1;
            for (int col = 0; col < (two ? 2 : 1); col++)
            {
                float rows = 0, rest = -RowGap; // rest: what stays as it is, gaps and headings
                foreach (var b in _blocks)
                {
                    if (two && (b.Col != 0 ? 1 : 0) != col) continue;
                    rest += RowGap;
                    if (b.Firm) rest += b.H; else rows += b.H;
                }
                if (rows > 0) k = Mathf.Min(k, (room - rest) / rows);
            }
            return k < Squeeze ? 1 : k;
        }

        private float Put(Block b, float y, float x0, float x1, float padL, float padR)
        {
            float h = _k < 1 && !b.Firm ? Mathf.Floor(b.H * _k * _px) / _px : b.H; // whole screen pixels
            UiKit.Place(b.Rt, x0, 1, x1, 1, padL, -(y + h), padR, y);
            return y + h + RowGap;
        }
    }

    /// <summary>A thin bar on a list's right edge showing there is more below and where you are; gone when everything fits.</summary>
    public sealed class ScrollThumb : MonoBehaviour
    {
        private const float W = 4f;
        private ScrollRect _list;
        private Image _bar;
        private float _y = -1, _h = -1;

        public static void Add(RectTransform list)
        {
            var bar = UiKit.Image("ScrollThumb", list, UiKit.WithAlpha(UiKit.Accent, 0.6f));
            var s = list.gameObject.AddComponent<ScrollThumb>();
            s._list = list.GetComponent<ScrollRect>();
            s._bar = bar;
            bar.enabled = false;
        }

        private void Update()
        {
            float view = _list.viewport.rect.height, all = _list.content.rect.height;
            bool show = view > 1 && all > view + 1;
            if (_bar.enabled != show) _bar.enabled = show;
            if (!show) return;
            float h = Mathf.Max(16, view * view / all), y = Mathf.Clamp01(_list.content.anchoredPosition.y / (all - view)) * (view - h);
            if (Mathf.Abs(h - _h) < 0.5f && Mathf.Abs(y - _y) < 0.5f) return;
            _h = h; _y = y;
            UiKit.PlaceAt(_bar.rectTransform, 1, 1, 0, -1 - y, W, h, 1, 1);
        }
    }
}
