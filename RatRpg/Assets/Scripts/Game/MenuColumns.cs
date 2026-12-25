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
        private struct Block { public RectTransform Rt; public float H; public int Col; }

        public const float TwoColumnsFrom = 560f, ColumnGap = 8f, RowGap = 2f, ThumbRoom = 6f;
        private readonly RectTransform _area, _body;
        private readonly LayoutElement _size;
        private readonly List<Block> _blocks = new List<Block>();
        private bool _two, _laid;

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
            var row = Row("Section", 20, column, UiKit.WithAlpha(UiKit.Bg, 0f));
            var t = UiKit.Text("T", row, text, 11, TextAnchor.LowerLeft, UiKit.Accent);
            UiKit.Place(t.rectTransform, 0, 0, 1, 1, 6, 2, 4, 0);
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
            if (_laid && two == _two) return;
            _two = two; _laid = true;
            float left = 0, right = 0;
            foreach (var b in _blocks) if (b.Col == 0) left = Put(b, left, 0f, two ? 0.5f : 1f, 0, two ? ColumnGap / 2 : ThumbRoom);
            if (!two) right = left;
            foreach (var b in _blocks) if (b.Col != 0) right = Put(b, right, two ? 0.5f : 0f, 1f, two ? ColumnGap / 2 : 0, ThumbRoom);
            _size.minHeight = _size.preferredHeight = Mathf.Max(left, right);
        }

        private static float Put(Block b, float y, float x0, float x1, float padL, float padR)
        {
            UiKit.Place(b.Rt, x0, 1, x1, 1, padL, -(y + b.H), padR, y);
            return y + b.H + RowGap;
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
