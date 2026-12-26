using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Drives the fake Unity: component lifecycle, frames, simplified layout, and draw-list export.</summary>
public static class FakeRuntime
{
    public static string DataPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ratrpg_preview_" + Environment.ProcessId); // its own folder: two previews at once overwrote each other's save
    public static readonly List<string> Exceptions = new List<string>();
    private static readonly List<MonoBehaviour> Behaviours = new List<MonoBehaviour>();
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    internal static void OnAdded(Component c)
    {
        var mb = c as MonoBehaviour;
        if (mb == null) return;
        Behaviours.Add(mb);
        Invoke(mb, "Awake");
    }

    internal static void CallLifecycle(MonoBehaviour mb, string method) { Invoke(mb, method); }

    /// <summary>Move the pointer onto the first active button whose label contains the text (fires IPointerEnterHandler).</summary>
    public static bool Hover(string labelContains)
    {
        foreach (var b in All<Button>())
        {
            var t = b.GetComponentInChildren<Text>();
            if (t == null || !StripTags(t.text).Contains(labelContains)) continue;
            foreach (var c in b.gameObject.Components.ToList())
                if (c is UnityEngine.EventSystems.IPointerEnterHandler h)
                    try { h.OnPointerEnter(new UnityEngine.EventSystems.PointerEventData(null)); } catch (Exception e) { Record("hover " + labelContains, e); }
            return true;
        }
        Console.WriteLine("[preview] no button to hover with label containing '" + labelContains + "'");
        return false;
    }

    /// <summary>Move the pointer onto the n-th active object with this name that has hover help.</summary>
    public static bool HoverNamed(string goName, int n = 0)
    {
        foreach (var go in UnityEngine.Object.AllObjects.ToList())
        {
            if (go._destroyed || !go.activeInHierarchy || go.name != goName) continue;
            var h = go.Components.OfType<UnityEngine.EventSystems.IPointerEnterHandler>().FirstOrDefault();
            if (h == null || n-- > 0) continue;
            try { h.OnPointerEnter(new UnityEngine.EventSystems.PointerEventData(null)); } catch (Exception e) { Record("hover " + goName, e); }
            return true;
        }
        return false;
    }

    /// <summary>Move the pointer off every hovered element (fires IPointerExitHandler).</summary>
    public static void Unhover()
    {
        foreach (var go in UnityEngine.Object.AllObjects.ToList())
            foreach (var c in go.Components.ToList())
                if (c is UnityEngine.EventSystems.IPointerExitHandler h && !c._destroyed)
                    try { h.OnPointerExit(new UnityEngine.EventSystems.PointerEventData(null)); } catch (Exception e) { Record("unhover", e); }
    }

    private static void Invoke(object target, string method)
    {
        var m = target.GetType().GetMethod(method, Any, null, Type.EmptyTypes, null);
        if (m == null) return;
        try { if (m.Invoke(target, null) is IEnumerator co && target is MonoBehaviour mb) mb.StartCoroutine(co); } // Start may be a coroutine
        catch (TargetInvocationException e) { Record(target.GetType().Name + "." + method, e.InnerException); }
    }

    private static void Record(string where, Exception e)
    {
        Exceptions.Add(where + ": " + e);
        Console.WriteLine("[EXCEPTION] " + where + ": " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
    }

    public static void Frame(float dt)
    {
        Time.unscaledDeltaTime = Time.deltaTime = dt;
        Time.time += dt; Time.unscaledTime += dt;
        foreach (var mb in Behaviours.ToList())
        {
            if (mb._destroyed || !mb.enabled || !mb.gameObject.activeInHierarchy) continue;
            if (!mb._started) { mb._started = true; Invoke(mb, "Start"); }
            Invoke(mb, "Update");
            foreach (var co in mb._coroutines.ToList()) if (!(co.Current is WaitForEndOfFrame)) Step(mb, co);
        }
        UnityEngine.Object.FlushDestroy();
        Behaviours.RemoveAll(b => b._destroyed);
        Layout();
        if (Drawing != null) Drawing();
        foreach (var mb in Behaviours.ToList())
            foreach (var co in mb._coroutines.ToList()) if (co.Current is WaitForEndOfFrame) Step(mb, co);
    }

    /// <summary>The frame is laid out and about to be drawn; coroutines waiting for the end of the frame come after it.</summary>
    public static Action Drawing;

    private static void Step(MonoBehaviour mb, IEnumerator co)
    {
        try { if (!co.MoveNext()) mb._coroutines.Remove(co); }
        catch (Exception e) { Record("coroutine", e); mb._coroutines.Remove(co); }
    }

    public static void Run(float seconds, float fps = 30)
    {
        int n = (int)(seconds * fps);
        for (int i = 0; i < n; i++) Frame(1f / fps);
    }

    // ------------------------------------------------------------ layout

    private static float _scale = 1;
    internal static float CanvasScale { get { return _scale; } }
    /// <summary>Set by the preview while the game draws in transparent mode.</summary>
    public static bool ClearBackground;
    private static Canvas _canvas;
    /// <summary>Root canvases in drawing order (the game's main one first, then e.g. the menu canvas with its own scale),
    /// each mapped into the main canvas's units after layout; the value is its scale over the main one (text sizes).</summary>
    private static readonly List<KeyValuePair<Canvas, float>> _roots = new List<KeyValuePair<Canvas, float>>();
    private static float _textMul = 1;

    private static float ScaleOf(Canvas c)
    {
        var scaler = c.GetComponent<CanvasScaler>();
        float s = 1;
        if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
        {
            double lw = Math.Log(Screen.width / scaler.referenceResolution.x, 2), lh = Math.Log(Screen.height / scaler.referenceResolution.y, 2);
            if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand) s = (float)Math.Min(Screen.width / scaler.referenceResolution.x, Screen.height / scaler.referenceResolution.y);
            else if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Shrink) s = (float)Math.Max(Screen.width / scaler.referenceResolution.x, Screen.height / scaler.referenceResolution.y);
            else s = (float)Math.Pow(2, lw + (lh - lw) * scaler.matchWidthOrHeight);
        }
        if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize) s = scaler.scaleFactor > 0 ? scaler.scaleFactor : 1;
        return s;
    }

    private static bool IsRootCanvas(Canvas c)
    {
        for (var t = c.transform.parent; t != null; t = t.parent) if (t.GetComponent<Canvas>() != null) return false;
        return true;
    }

    private static void Layout()
    {
        _roots.Clear();
        var all = UnityEngine.Object.AllObjects.ToList().Where(go => !go._destroyed && go.activeInHierarchy)
            .SelectMany(go => go.Components.OfType<Canvas>()).Where(c => !c._destroyed && IsRootCanvas(c)).OrderBy(c => c.sortingOrder).ToList();
        _canvas = all.FirstOrDefault();
        if (_canvas == null) return;
        _scale = ScaleOf(_canvas);
        UnityEngine.PreviewScale.Value = _scale;
        foreach (var c in all)
        {
            float s = ScaleOf(c);
            var root = (RectTransform)c.transform;
            root.WorldRect = new Rect(0, 0, Screen.width / s, Screen.height / s);
            for (int pass = 0; pass < 2; pass++) foreach (var ch in root.Children) LayoutNode(ch as RectTransform, root.WorldRect, false);
            RecordLocal(root);
            ApplyScales(root);
            float k = s / _scale;
            if (Math.Abs(k - 1) > 1e-4f) ScaleSubtree(root, 0, 0, k, k); // into the main canvas's units
            _roots.Add(new KeyValuePair<Canvas, float>(c, k));
        }
    }

    private static void RecordLocal(RectTransform rt)
    {
        if (rt == null) return;
        rt.LocalW = rt.WorldRect.width; rt.LocalH = rt.WorldRect.height;
        foreach (var ch in rt.Children) RecordLocal(ch as RectTransform);
    }

    /// <summary>
    /// Unity draws a scaled RectTransform (and everything under it) magnified around its pivot. The layout above works in
    /// unscaled space; this pass maps each scaled subtree, parents first so nested scales multiply. Sign (flips) is the
    /// renderer's business ("flip"), only the magnitude moves rects.
    /// </summary>
    private static void ApplyScales(RectTransform rt)
    {
        if (rt == null) return;
        float sx = Math.Abs(rt.localScale.x), sy = Math.Abs(rt.localScale.y);
        if ((Math.Abs(sx - 1) > 1e-4f || Math.Abs(sy - 1) > 1e-4f) && sx > 0 && sy > 0)
        {
            var r = rt.WorldRect;
            float px = r.x + r.width * rt.pivot.x, py = r.y + r.height * rt.pivot.y;
            ScaleSubtree(rt, px, py, sx, sy);
        }
        foreach (var ch in rt.Children) ApplyScales(ch as RectTransform);
    }

    private static void ScaleSubtree(RectTransform rt, float px, float py, float sx, float sy)
    {
        var r = rt.WorldRect;
        rt.WorldRect = new Rect(px + (r.x - px) * sx, py + (r.y - py) * sy, r.width * sx, r.height * sy);
        foreach (var ch in rt.Children)
        {
            var c = ch as RectTransform;
            if (c == null) continue;
            ScaleSubtree(c, px, py, sx, sy);
        }
    }

    private static readonly HashSet<RectTransform> Controlled = new HashSet<RectTransform>();

    private static void LayoutNode(RectTransform rt, Rect parentRect, bool controlled)
    {
        if (rt == null) return;
        var fitter = rt.GetComponent<ContentSizeFitter>();
        if (!controlled)
        {
            if (fitter != null)
            {
                var sd = rt.sizeDelta;
                if (fitter.verticalFit == ContentSizeFitter.FitMode.PreferredSize) sd.y = Preferred(rt, 1) - parentRect.height * (rt.anchorMax.y - rt.anchorMin.y);
                if (fitter.horizontalFit == ContentSizeFitter.FitMode.PreferredSize) sd.x = Preferred(rt, 0) - parentRect.width * (rt.anchorMax.x - rt.anchorMin.x);
                rt.sizeDelta = sd;
            }
            rt.Resolve(parentRect);
        }
        else if (fitter != null)
        {
            // a fitter inside a layout group: size from content, keep the position the group gave
            var r = rt.WorldRect;
            if (fitter.horizontalFit == ContentSizeFitter.FitMode.PreferredSize) r.width = Preferred(rt, 0);
            if (fitter.verticalFit == ContentSizeFitter.FitMode.PreferredSize) { float h = Preferred(rt, 1); r.y += r.height - h; r.height = h; }
            rt.WorldRect = r;
        }

        var vlg = rt.GetComponent<VerticalLayoutGroup>();
        var hlg = rt.GetComponent<HorizontalLayoutGroup>();
        var kids = rt.Children.OfType<RectTransform>().Where(c => c.gameObject.activeSelf).ToList();
        if (vlg != null || hlg != null)
        {
            var g = (HorizontalOrVerticalLayoutGroup)vlg ?? hlg;
            bool vertical = vlg != null;
            var r = rt.WorldRect;
            float innerW = r.width - g.padding.left - g.padding.right, innerH = r.height - g.padding.top - g.padding.bottom;
            var main = kids.Select(k => vertical && g.childControlWidth ? HeightAt(k, innerW) : Preferred(k, vertical ? 1 : 0)).ToList();
            float used = main.Sum() + g.spacing * Math.Max(0, kids.Count - 1);
            // Unity shares the leftover by each child's flexible size: 1 or more when the group force-expands, else the child's
            // own (a layout group that force-expands ITS children is itself flexible — a lone notice filled its whole column)
            int ax = vertical ? 1 : 0;
            var flex = kids.Select(k => (vertical ? g.childForceExpandHeight : g.childForceExpandWidth) ? Math.Max(1f, Flexible(k, ax)) : Flexible(k, ax)).ToList();
            float leftover = Math.Max(0, (vertical ? innerH : innerW) - used), flexSum = flex.Sum();
            bool fromEnd = vertical && (g.childAlignment == TextAnchor.LowerLeft || g.childAlignment == TextAnchor.LowerCenter || g.childAlignment == TextAnchor.LowerRight);
            float cursor = 0;
            var order = fromEnd ? Enumerable.Range(0, kids.Count).Reverse().ToList() : Enumerable.Range(0, kids.Count).ToList();
            foreach (int i in order)
            {
                var k = kids[i];
                float len = main[i] + (flexSum > 0 ? leftover * flex[i] / flexSum : 0);
                Rect kr;
                if (vertical)
                {
                    float w = g.childControlWidth ? (g.childForceExpandWidth || Flexible(k, 0) > 0 ? innerW : Math.Min(innerW, Preferred(k, 0))) : k.sizeDelta.x;
                    float y = fromEnd ? r.y + g.padding.bottom + cursor : r.y + r.height - g.padding.top - cursor - len;
                    kr = new Rect(r.x + g.padding.left, y, w, len);
                }
                else
                {
                    float h = g.childControlHeight ? innerH : k.sizeDelta.y;
                    kr = new Rect(r.x + g.padding.left + cursor, r.y + g.padding.bottom, len, h);
                }
                cursor += len + g.spacing;
                k.WorldRect = kr;
                LayoutNode(k, kr, true);
            }
            foreach (var k in rt.Children.OfType<RectTransform>().Where(c => !c.gameObject.activeSelf)) LayoutNode(k, rt.WorldRect, false);
            return;
        }
        foreach (var k in rt.Children) LayoutNode(k as RectTransform, rt.WorldRect, false);
    }

    /// <summary>ILayoutElement.flexibleWidth/Height of a child: groups pass on what their own children ask for.</summary>
    private static float Flexible(RectTransform rt, int axis)
    {
        var g = (HorizontalOrVerticalLayoutGroup)rt.GetComponent<VerticalLayoutGroup>() ?? rt.GetComponent<HorizontalLayoutGroup>();
        if (g == null || rt.GetComponent<ContentSizeFitter>() != null) return 0;
        bool expand = axis == 0 ? g.childForceExpandWidth : g.childForceExpandHeight;
        var each = rt.Children.OfType<RectTransform>().Where(c => c.gameObject.activeSelf).Select(k => expand ? Math.Max(1f, Flexible(k, axis)) : Flexible(k, axis)).ToList();
        return each.Count == 0 ? 0 : g is VerticalLayoutGroup == (axis == 1) ? each.Sum() : each.Max();
    }

    /// <summary>Preferred height once the width is known: a wrapping label inside a group gets as many lines as its words need.</summary>
    private static float HeightAt(RectTransform rt, float width)
    {
        var g = rt.GetComponent<HorizontalLayoutGroup>();
        var kids = rt.Children.OfType<RectTransform>().Where(c => c.gameObject.activeSelf).ToList();
        if (g != null && kids.Count == 1 && rt.GetComponent<LayoutElement>() == null) return g.padding.top + g.padding.bottom + HeightAt(kids[0], width - g.padding.left - g.padding.right);
        var t = rt.GetComponent<Text>();
        if (t == null || t.horizontalOverflow != HorizontalWrapMode.Wrap) return Preferred(rt, 1);
        return Math.Max(TextLines(t), WrappedLines(t, width)) * t.fontSize * 1.25f;
    }

    public static int WrappedLines(Text t, float width)
    {
        int lines = 0;
        foreach (var raw in StripTags(t.text).Split('\n'))
        {
            float x = 0; lines++;
            foreach (var word in raw.Split(' '))
            {
                float w = word.Sum(c => CharWidth(c, t.fontSize)), space = CharWidth(' ', t.fontSize);
                if (x > 0 && x + space + w > width) { lines++; x = w; }
                else x += (x > 0 ? space : 0) + w;
            }
        }
        return lines;
    }

    /// <summary>Simplified preferred size (axis 0 = width, 1 = height).</summary>
    public static float Preferred(RectTransform rt, int axis)
    {
        var le = rt.GetComponent<LayoutElement>();
        if (le != null && axis == 0 && le.preferredWidth >= 0) return le.preferredWidth;
        if (le != null && axis == 1)
        {
            if (le.preferredHeight >= 0) return le.preferredHeight;
            if (le.minHeight >= 0) return le.minHeight;
        }
        var kids = rt.Children.OfType<RectTransform>().Where(c => c.gameObject.activeSelf).ToList();
        var g = (HorizontalOrVerticalLayoutGroup)rt.GetComponent<VerticalLayoutGroup>() ?? rt.GetComponent<HorizontalLayoutGroup>();
        if (g != null)
        {
            bool vertical = g is VerticalLayoutGroup;
            var sizes = kids.Select(k => Preferred(k, axis)).ToList();
            float pad = axis == 0 ? g.padding.left + g.padding.right : g.padding.top + g.padding.bottom;
            bool along = vertical == (axis == 1);
            return pad + (sizes.Count == 0 ? 0 : along ? sizes.Sum() + g.spacing * (sizes.Count - 1) : sizes.Max());
        }
        var t = rt.GetComponent<Text>();
        if (t != null) return axis == 0 ? TextWidth(t) : TextLines(t) * t.fontSize * 1.25f;
        return 0;
    }

    public static string StripTags(string s) { return System.Text.RegularExpressions.Regex.Replace(s ?? "", "<[^>]+>", ""); }

    public static float CharWidth(char c, int size)
    {
        if (c >= 0xAC00 && c <= 0xD7A3 || c >= 0x3130 && c <= 0x318F || c > 0x2E80) return size * 0.95f;
        return size * 0.55f;
    }

    public static float TextWidth(Text t)
    {
        return StripTags(t.text).Split('\n').Select(l => l.Sum(c => CharWidth(c, t.fontSize))).DefaultIfEmpty(0).Max();
    }

    public static int TextLines(Text t) { return Math.Max(1, StripTags(t.text).Split('\n').Length); }

    // ------------------------------------------------------------ interaction helpers

    public static IEnumerable<T> All<T>() where T : Component
    {
        foreach (var go in UnityEngine.Object.AllObjects.ToList())
            if (!go._destroyed && go.activeInHierarchy)
                foreach (var c in go.Components) if (c is T t && !c._destroyed) yield return t;
    }

    /// <summary>What a button reads as: its labels joined, so a settings row with a name and a value is "name: value".</summary>
    public static string ButtonText(Button b)
    {
        var parts = new List<string>();
        void Collect(Transform t)
        {
            var x = t.GetComponent<Text>();
            if (x != null && x.gameObject.activeInHierarchy && !string.IsNullOrEmpty(x.text)) parts.Add(StripTags(x.text));
            foreach (var c in t.Children) Collect(c);
        }
        Collect(b.transform);
        return string.Join(": ", parts);
    }

    /// <summary>Click the first active, interactable button whose label contains the text.</summary>
    public static bool Click(string labelContains)
    {
        foreach (var b in All<Button>())
        {
            if (!ButtonText(b).Contains(labelContains) || !b.interactable) continue;
            try { b.onClick.Invoke(); }
            catch (Exception e) { Record("click " + labelContains, e); }
            return true;
        }
        Console.WriteLine("[preview] no clickable button with label containing '" + labelContains + "'");
        return false;
    }

    // ------------------------------------------------------------ raycast check

    /// <summary>Buttons whose center is covered by another raycast-blocking graphic drawn on top.</summary>
    public static List<string> BlockedButtons()
    {
        var order = new List<(Graphic g, Rect clip)>();
        if (_canvas == null) return new List<string>();
        foreach (var kv in _roots) CollectRaycastables((RectTransform)kv.Key.transform, ((RectTransform)kv.Key.transform).WorldRect, order, true);
        var blocked = new List<string>();
        for (int i = 0; i < order.Count; i++)
        {
            var b = order[i].g.GetComponent<Button>();
            if (b == null || !b.interactable) continue;
            var r = order[i].g.rectTransform.WorldRect;
            var clip = order[i].clip;
            float cx = r.x + r.width / 2, cy = r.y + r.height / 2;
            if (cx < clip.x || cx > clip.x + clip.width || cy < clip.y || cy > clip.y + clip.height) continue; // scrolled out of view
            for (int j = order.Count - 1; j > i; j--)
            {
                var o = order[j];
                var orr = o.g.rectTransform.WorldRect;
                bool inside = cx >= orr.x && cx <= orr.x + orr.width && cy >= orr.y && cy <= orr.y + orr.height
                    && cx >= o.clip.x && cx <= o.clip.x + o.clip.width && cy >= o.clip.y && cy <= o.clip.y + o.clip.height;
                if (!inside) continue;
                if (IsDescendant(o.g.transform, b.transform)) break; // own label etc.
                if (UnderNamed(o.g.transform, "Menu") && !UnderNamed(b.transform, "Menu")) break; // the menu window is meant to sit on top (R4: a short window has no air above the strip)
                blocked.Add(Path(b.transform) + " covered by " + Path(o.g.transform));
                break;
            }
        }
        return blocked;
    }

    /// <summary>What a press at this screen point (px, bottom-left origin) would land on: the topmost raycast target, or null.</summary>
    public static GameObject TopRaycast(Vector2 screen)
    {
        var order = new List<(Graphic g, Rect clip)>();
        foreach (var kv in _roots) CollectRaycastables((RectTransform)kv.Key.transform, ((RectTransform)kv.Key.transform).WorldRect, order, true);
        float x = screen.x / _scale, y = screen.y / _scale;
        for (int i = order.Count - 1; i >= 0; i--)
        {
            var r = Intersect(order[i].clip, order[i].g.rectTransform.WorldRect);
            if (x >= r.x && x <= r.x + r.width && y >= r.y && y <= r.y + r.height) return order[i].g.gameObject;
        }
        return null;
    }

    private static bool UnderNamed(Transform t, string name)
    {
        for (; t != null; t = t.parent) if (t.gameObject.name == name) return true;
        return false;
    }

    private static bool IsDescendant(Transform t, Transform ancestor)
    {
        for (; t != null; t = t.parent) if (t == ancestor) return true;
        return false;
    }

    private static void CollectRaycastables(RectTransform rt, Rect clip, List<(Graphic, Rect)> order, bool raycastsOn)
    {
        if (rt == null || !rt.gameObject.activeSelf) return;
        var cg = rt.GetComponent<CanvasGroup>();
        if (cg != null && !cg.blocksRaycasts) raycastsOn = false;
        var g = rt.GetComponent<Graphic>();
        if (g != null && g.enabled && g.raycastTarget && raycastsOn) order.Add((g, clip));
        if (rt.GetComponent<RectMask2D>() != null) clip = Intersect(clip, rt.WorldRect);
        foreach (var ch in rt.Children) CollectRaycastables(ch as RectTransform, clip, order, raycastsOn);
    }

    // ------------------------------------------------------------ draw list

    public static string DrawList()
    {
        var sb = new StringBuilder();
        var sprites = new Dictionary<string, Sprite>();
        sb.Append("{\"w\":").Append(Screen.width).Append(",\"h\":").Append(Screen.height);
        if (ClearBackground) sb.Append(",\"bg\":\"clear\""); // transparent mode: render.py composites over several desktops
        sb.Append(",\"scale\":").Append(_scale.ToString(System.Globalization.CultureInfo.InvariantCulture)); // screen px per logical (canvas) px, for the quality gates
        sb.Append(",\"ops\":[");
        bool first = true;
        foreach (var kv in _roots)
        {
            _textMul = kv.Value;
            Walk((RectTransform)kv.Key.transform, 1f, ((RectTransform)kv.Key.transform).WorldRect, sb, ref first, sprites, 1f);
        }
        _textMul = 1;
        sb.Append("],\"sprites\":{");
        bool f2 = true;
        foreach (var kv in sprites)
        {
            if (!f2) sb.Append(',');
            f2 = false;
            var tex = kv.Value.Texture;
            sb.Append('"').Append(kv.Key).Append("\":{\"w\":").Append(tex.Width).Append(",\"h\":").Append(tex.Height).Append(",\"px\":\"");
            foreach (var p in tex.Pixels) sb.Append(p.r.ToString("x2")).Append(p.g.ToString("x2")).Append(p.b.ToString("x2")).Append(p.a.ToString("x2"));
            sb.Append("\"}");
        }
        sb.Append("}}");
        return sb.ToString();
    }

    private static string F(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

    private static string Col(Color c, float alpha)
    {
        return "[" + F(c.r) + "," + F(c.g) + "," + F(c.b) + "," + F(c.a * alpha) + "]";
    }

    private static void Walk(RectTransform rt, float alpha, Rect clip, StringBuilder sb, ref bool first, Dictionary<string, Sprite> sprites, float scl)
    {
        if (rt == null || !rt.gameObject.activeSelf) return;
        scl *= Math.Abs(rt.localScale.y); // like Unity: a scaled parent draws its labels bigger
        var cg = rt.GetComponent<CanvasGroup>();
        if (cg != null) alpha *= cg.alpha;
        var r = rt.WorldRect;
        // canvas -> screen pixels, y down
        float sx = r.x * _scale, sy = Screen.height - (r.y + r.height) * _scale, sw = r.width * _scale, sh = r.height * _scale;
        string rect = "[" + F(sx) + "," + F(sy) + "," + F(sw) + "," + F(sh) + "]";
        string clipS = "[" + F(clip.x * _scale) + "," + F(Screen.height - (clip.y + clip.height) * _scale) + "," + F(clip.width * _scale) + "," + F(clip.height * _scale) + "]";
        var img = rt.GetComponent<Image>();
        if (img != null && img.enabled)
        {
            if (!first) sb.Append(',');
            first = false;
            string sp = img.sprite != null ? img.sprite.name ?? ("sprite" + img.sprite.GetHashCode()) : null;
            if (sp != null) sprites[sp] = img.sprite;
            sb.Append("{\"t\":\"img\",\"r\":").Append(rect).Append(",\"c\":").Append(Col(img.color, alpha)).Append(",\"clip\":").Append(clipS);
            if (sp != null) sb.Append(",\"s\":\"").Append(sp).Append('"');
            if (rt.localScale.x < 0) sb.Append(",\"flip\":true");
            if (img.sprite != null && (img.type == Image.Type.Sliced || img.type == Image.Type.Tiled) && img.sprite.border.x > 0)
            {
                // 9-slice: borders in art px, drawn at k screen px per art px (border units = border / multiplier at ppu 100)
                var bd = img.sprite.border;
                float k = _scale * scl * (100f / img.sprite.pixelsPerUnit) / Math.Max(0.0001f, img.pixelsPerUnitMultiplier);
                sb.Append(",\"nine\":[").Append(F(bd.x)).Append(',').Append(F(bd.y)).Append(',').Append(F(bd.z)).Append(',').Append(F(bd.w)).Append("],\"k\":").Append(F(k));
                if (img.type == Image.Type.Tiled) sb.Append(",\"tile\":true");
            }
            if (Math.Abs(rt.localEulerAngles.z) > 1) sb.Append(",\"rot\":").Append(F(rt.localEulerAngles.z));
            sb.Append(",\"name\":\"").Append(Esc(rt.gameObject.name)).Append("\"}");
        }
        var txt = rt.GetComponent<Text>();
        if (txt != null && txt.enabled && !string.IsNullOrEmpty(txt.text))
        {
            if (!first) sb.Append(',');
            first = false;
            sb.Append("{\"t\":\"txt\",\"r\":").Append(rect).Append(",\"c\":").Append(Col(txt.color, alpha)).Append(",\"clip\":").Append(clipS)
              .Append(",\"size\":").Append(F(txt.fontSize * _scale * _textMul * scl)).Append(",\"f\":\"").Append(Esc(txt.font != null ? txt.font.name : "")).Append('"').Append(",\"al\":\"").Append(txt.alignment).Append("\",\"wrap\":")
              .Append(txt.horizontalOverflow == HorizontalWrapMode.Wrap ? "true" : "false").Append(",\"ol\":").Append(rt.gameObject.Components.OfType<Shadow>().Count()).Append(",\"oa\":").Append(F(rt.gameObject.Components.OfType<Shadow>().Select(o => o.effectColor.a).DefaultIfEmpty(0).Max() * txt.color.a * alpha)).Append(",\"s\":\"").Append(Esc(txt.text))
              .Append("\",\"name\":\"").Append(Esc(Path(rt))).Append("\"}");
        }
        if (rt.GetComponent<RectMask2D>() != null) clip = Intersect(clip, r);
        foreach (var ch in rt.Children) Walk(ch as RectTransform, alpha, clip, sb, ref first, sprites, scl);
    }

    private static Rect Intersect(Rect a, Rect b)
    {
        float x0 = Math.Max(a.x, b.x), y0 = Math.Max(a.y, b.y), x1 = Math.Min(a.x + a.width, b.x + b.width), y1 = Math.Min(a.y + a.height, b.y + b.height);
        return new Rect(x0, y0, Math.Max(0, x1 - x0), Math.Max(0, y1 - y0));
    }

    private static string Path(Transform t)
    {
        var parts = new List<string>();
        for (; t != null && parts.Count < 4; t = t.parent) parts.Insert(0, t.gameObject.name);
        return string.Join("/", parts);
    }

    private static string Esc(string s)
    {
        return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");
    }
}
