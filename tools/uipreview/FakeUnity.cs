// A tiny behavioral emulation of the parts of UnityEngine / uGUI that RatRpg uses.
// Purpose: run the real game UI code headlessly to catch runtime exceptions and to render
// approximate screenshots of the layout. It is NOT Unity: layout and text metrics are simplified.
#pragma warning disable CS0067, CS0108, CS0114, CS0649, CS0626, CS0660, CS0661
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine
{
    public class Object
    {
        internal static readonly List<GameObject> AllObjects = new List<GameObject>();
        internal static readonly List<Object> PendingDestroy = new List<Object>();
        internal bool _destroyed;
        public string name { get; set; }

        public static void Destroy(Object o) { if (o != null && !o._destroyed) PendingDestroy.Add(o); }
        public static void DestroyImmediate(Object o) { if (o != null) { PendingDestroy.Add(o); FlushDestroy(); } }
        public static void DontDestroyOnLoad(Object o) { }

        internal static void FlushDestroy()
        {
            var list = PendingDestroy.ToList();
            PendingDestroy.Clear();
            foreach (var o in list)
            {
                var go = o as GameObject ?? (o as Component)?.gameObject;
                if (go == null || go._destroyed) continue;
                go.DestroyTree();
            }
        }

        public static T FindAnyObjectByType<T>() where T : Object
        {
            foreach (var go in AllObjects)
            {
                if (go._destroyed) continue;
                if (typeof(T) == typeof(GameObject)) return go as T;
                foreach (var c in go.Components) if (c is T t && !c._destroyed) return t;
            }
            return null;
        }

        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object
        {
            var r = new List<T>();
            foreach (var go in AllObjects) foreach (var c in go.Components) if (c is T t) r.Add(t);
            return r.ToArray();
        }

        public static implicit operator bool(Object o) { return o != null && !o._destroyed; }
    }

    public enum FindObjectsSortMode { None, InstanceID }

    public class Component : Object
    {
        internal GameObject _go;
        public GameObject gameObject { get { return _go; } }
        public Transform transform { get { return _go.transform; } }
        public T GetComponent<T>() { return _go.GetComponent<T>(); }
        public T GetComponentInChildren<T>() { return _go.GetComponentInChildren<T>(); }
        public void GetComponentsInChildren<T>(bool includeInactive, List<T> result)
        {
            result.Clear();
            var todo = new Stack<Transform>();
            todo.Push(transform);
            while (todo.Count > 0)
            {
                var t = todo.Pop();
                if (!includeInactive && !t.gameObject.activeInHierarchy) continue;
                foreach (var c in t.gameObject.Components) if (c is T x && !c._destroyed) result.Add(x);
                foreach (var ch in t.Children) todo.Push(ch);
            }
        }
    }

    public class Behaviour : Component { public bool enabled { get; set; } = true; }

    public class MonoBehaviour : Behaviour
    {
        internal bool _started;
        internal readonly List<IEnumerator> _coroutines = new List<IEnumerator>();
        public Coroutine StartCoroutine(IEnumerator r)
        {
            // run until first yield immediately, like Unity
            if (r.MoveNext()) _coroutines.Add(r);
            return new Coroutine();
        }
    }

    public sealed class Coroutine { }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> Components = new List<Component>();
        private Transform _t;
        private bool _active = true;

        public GameObject() : this("GameObject") { }
        public GameObject(string name) : this(name, new Type[0]) { }
        public GameObject(string name, params Type[] components)
        {
            this.name = name;
            _t = components.Contains(typeof(RectTransform)) ? new RectTransform() : new Transform();
            _t._go = this;
            Components.Add(_t);
            AllObjects.Add(this);
            foreach (var c in components) if (c != typeof(RectTransform) && c != typeof(Transform)) AddComponent(c);
        }

        public Transform transform { get { return _t; } }
        public bool activeSelf { get { return _active; } }
        public bool activeInHierarchy
        {
            get
            {
                for (var t = _t; t != null; t = t.parent) if (!t.gameObject._active) return false;
                return true;
            }
        }
        public void SetActive(bool v) { _active = v; }

        public T AddComponent<T>() where T : Component { return (T)AddComponent(typeof(T)); }

        public Component AddComponent(Type t)
        {
            if (t == typeof(RectTransform))
            {
                // Unity replaces Transform with RectTransform
                var old = _t;
                var rt = new RectTransform { _go = this };
                rt.CopyHierarchyFrom(old);
                Components[Components.IndexOf(old)] = rt;
                _t = rt;
                return rt;
            }
            var c = (Component)Activator.CreateInstance(t);
            c._go = this;
            Components.Add(c);
            FakeRuntime.OnAdded(c);
            return c;
        }

        public T GetComponent<T>()
        {
            foreach (var c in Components) if (c is T t && !c._destroyed) return t;
            return default(T);
        }

        public T GetComponentInChildren<T>()
        {
            var mine = GetComponent<T>();
            if (mine != null) return mine;
            foreach (var ch in _t.Children)
            {
                var r = ch.gameObject.GetComponentInChildren<T>();
                if (r != null) return r;
            }
            return default(T);
        }

        internal void DestroyTree()
        {
            foreach (var ch in _t.Children.ToList()) ch.gameObject.DestroyTree();
            // Unity calls OnDisable on active behaviours of a destroyed object
            foreach (var c in Components.ToList()) if (c is MonoBehaviour mb && !mb._destroyed && mb.enabled && activeInHierarchy) FakeRuntime.CallLifecycle(mb, "OnDisable");
            _destroyed = true;
            foreach (var c in Components) c._destroyed = true;
            if (_t.parent != null) _t.parent.Children.Remove(_t);
            AllObjects.Remove(this);
        }
    }

    public class Transform : Component, IEnumerable
    {
        internal Transform _parent;
        internal readonly List<Transform> Children = new List<Transform>();
        public Transform parent { get { return _parent; } }
        public void SetParent(Transform p, bool worldPositionStays)
        {
            if (_parent != null) _parent.Children.Remove(this);
            _parent = p;
            if (p != null) p.Children.Add(this);
        }
        public int childCount { get { return Children.Count; } }
        public Transform GetChild(int i) { return Children[i]; }
        public void SetAsLastSibling() { if (_parent != null) { _parent.Children.Remove(this); _parent.Children.Add(this); } }
        public void SetAsFirstSibling() { if (_parent == null) return; _parent.Children.Remove(this); _parent.Children.Insert(0, this); }
        public Vector3 localScale { get; set; } = new Vector3(1, 1, 1);
        public Vector3 localEulerAngles { get; set; }
        public IEnumerator GetEnumerator() { return Children.ToList().GetEnumerator(); }

        internal void CopyHierarchyFrom(Transform old)
        {
            _parent = old._parent;
            if (_parent != null) { int i = _parent.Children.IndexOf(old); if (i >= 0) _parent.Children[i] = this; }
            Children.AddRange(old.Children);
            foreach (var c in Children) c._parent = this;
        }
    }

    public sealed class RectTransform : Transform
    {
        /// <summary>Screen-space overlay: world corners are screen pixels (bottom-left, top-left, top-right, bottom-right).</summary>
        public void GetWorldCorners(Vector3[] c)
        {
            float k = PreviewScale.Value;
            var r = WorldRect;
            c[0] = new Vector3(r.x * k, r.y * k, 0); c[1] = new Vector3(r.x * k, (r.y + r.height) * k, 0);
            c[2] = new Vector3((r.x + r.width) * k, (r.y + r.height) * k, 0); c[3] = new Vector3((r.x + r.width) * k, r.y * k, 0);
        }
        public Vector2 anchorMin { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 anchorMax { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 pivot { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 sizeDelta { get; set; } = new Vector2(100, 100);
        public Vector2 anchoredPosition { get; set; }

        public Vector2 offsetMin
        {
            get { return new Vector2(anchoredPosition.x - sizeDelta.x * pivot.x, anchoredPosition.y - sizeDelta.y * pivot.y); }
            set
            {
                var d = new Vector2(value.x - offsetMin.x, value.y - offsetMin.y);
                sizeDelta = new Vector2(sizeDelta.x - d.x, sizeDelta.y - d.y);
                anchoredPosition = new Vector2(anchoredPosition.x + d.x * (1 - pivot.x), anchoredPosition.y + d.y * (1 - pivot.y));
            }
        }

        public Vector2 offsetMax
        {
            get { return new Vector2(anchoredPosition.x + sizeDelta.x * (1 - pivot.x), anchoredPosition.y + sizeDelta.y * (1 - pivot.y)); }
            set
            {
                var d = new Vector2(value.x - offsetMax.x, value.y - offsetMax.y);
                sizeDelta = new Vector2(sizeDelta.x + d.x, sizeDelta.y + d.y);
                anchoredPosition = new Vector2(anchoredPosition.x + d.x * pivot.x, anchoredPosition.y + d.y * pivot.y);
            }
        }

        /// <summary>Rect in canvas space (x, y = bottom-left).</summary>
        internal Rect WorldRect;
        internal float LocalW = -1, LocalH = -1; // size before parent/own scale (Unity's rect is local)
        public Rect rect
        {
            get
            {
                float w = LocalW >= 0 ? LocalW : WorldRect.width, h = LocalH >= 0 ? LocalH : WorldRect.height;
                return new Rect(-w * pivot.x, -h * pivot.y, w, h);
            }
        }

        internal void Resolve(Rect parentRect)
        {
            float ax0 = parentRect.x + parentRect.width * anchorMin.x, ay0 = parentRect.y + parentRect.height * anchorMin.y;
            float ax1 = parentRect.x + parentRect.width * anchorMax.x, ay1 = parentRect.y + parentRect.height * anchorMax.y;
            float w = (ax1 - ax0) + sizeDelta.x, h = (ay1 - ay0) + sizeDelta.y;
            float px = ax0 + (ax1 - ax0) * pivot.x + anchoredPosition.x, py = ay0 + (ay1 - ay0) * pivot.y + anchoredPosition.y;
            WorldRect = new Rect(px - w * pivot.x, py - h * pivot.y, w, h);
        }
    }

    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public enum SpriteMeshType { FullRect, Tight }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(0, 0); } }
        public static Vector2 one { get { return new Vector2(1, 1); } }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); }
        public static Vector2 operator *(Vector2 a, float k) { return new Vector2(a.x * k, a.y * k); }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t); }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public static Color operator *(Color a, Color b) { return new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a); }
        public static bool operator ==(Color a, Color b) { return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a; }
        public static bool operator !=(Color a, Color b) { return !(a == b); }
        public override bool Equals(object o) { return o is Color c && c == this; }
        public override int GetHashCode() { return 0; }
        public static Color white { get { return new Color(1, 1, 1, 1); } }
        public static Color clear { get { return new Color(0, 0, 0, 0); } }
        public static Color black { get { return new Color(0, 0, 0, 1); } }
        public static Color gray { get { return new Color(.5f, .5f, .5f, 1); } }
        public static Color green { get { return new Color(0, 1, 0, 1); } }
        public static Color Lerp(Color a, Color b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        }
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    public static class ColorUtility
    {
        public static string ToHtmlStringRGB(Color c)
        {
            int R = (int)Math.Round(Mathf.Clamp01(c.r) * 255), G = (int)Math.Round(Mathf.Clamp01(c.g) * 255), B = (int)Math.Round(Mathf.Clamp01(c.b) * 255);
            return R.ToString("X2") + G.ToString("X2") + B.ToString("X2");
        }
    }

    public static class GUIUtility { public static string systemCopyBuffer { get; set; } = ""; }

    public struct Rect
    {
        public Vector2 size { get { return new Vector2(width, height); } }
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
    }

    public class RectOffset
    {
        public int left, right, top, bottom;
        public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; }
    }

    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
        public static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
        public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static int Max(int a, int b) { return Math.Max(a, b); }
        public static float Min(float a, float b) { return Math.Min(a, b); }
        public static int Min(int a, int b) { return Math.Min(a, b); }
        public static float Abs(float a) { return Math.Abs(a); }
        public static float Sin(float a) { return (float)Math.Sin(a); }
        public static float Cos(float a) { return (float)Math.Cos(a); }
        public static float Sqrt(float a) { return (float)Math.Sqrt(a); }
        public static float Round(float a) { return (float)Math.Round(a, MidpointRounding.ToEven); }
        public static float Floor(float a) { return (float)Math.Floor(a); }
        public static float Repeat(float t, float length) { return Clamp(t - (float)Math.Floor(t / length) * length, 0f, length); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float MoveTowards(float a, float b, float d) { return Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d; }
        public static int RoundToInt(float v) { return (int)Math.Round(v); }
    }

    public static class Random
    {
        private static readonly System.Random R = new System.Random(1);
        public static float Range(float a, float b) { return a + (float)R.NextDouble() * (b - a); }
        public static int Range(int a, int b) { return R.Next(a, b); }
    }

    public static class Time { public static int frameCount; public static float unscaledDeltaTime; public static float time; public static float deltaTime; public static float unscaledTime; }

    public enum SystemLanguage { English = 10, Korean = 23, Unknown = 43 }
    public static class Application
    {
        public static bool runInBackground; public static int targetFrameRate;
        public static int QuitCalls; public static void Quit() { QuitCalls++; } // WindowTools.Close (E)
        public static SystemLanguage systemLanguage = SystemLanguage.Korean;
        public static string persistentDataPath { get { return FakeRuntime.DataPath; } }
        public static string version { get { return "0.1.0-preview"; } }
        public static bool isBatchMode { get { return true; } }
    }

    public static class QualitySettings { public static int vSyncCount; }

    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, int> Ints = new Dictionary<string, int>();
        public static int GetInt(string k, int d) { int v; return Ints.TryGetValue(k, out v) ? v : d; }
        public static void SetInt(string k, int v) { Ints[k] = v; }
        public static void DeleteKey(string k) { Ints.Remove(k); }
        public static void Save() { }
    }

    public enum FullScreenMode { ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed }
    public struct Resolution { public int width, height; }

    public static class Screen
    {
        /// <summary>tools/win32fake: resize the fake window too.</summary>
        public static Action<int, int> Resized;
        public static void SetResolution(int w, int h, FullScreenMode m) { width = w; height = h; if (Resized != null) Resized(w, h); }
        public static Resolution currentResolution { get { return new Resolution { width = 1920, height = 1080 }; } }
        public static int width = 1600, height = 300;
        public static float dpi { get { return 96; } }
    }

    public static class Debug
    {
        public static readonly List<string> Errors = new List<string>();
        public static void Log(object o) { Console.WriteLine("[log] " + o); }
        public static Action<string> Warned; // checks
        public static void LogWarning(object o) { Console.WriteLine("[warn] " + o); if (Warned != null) Warned(o.ToString()); }
        public static void LogException(Exception e) { Errors.Add(e.ToString()); Console.WriteLine("[exception] " + e); }
    }

    public sealed class Font : Object
    {
        public static Font CreateDynamicFontFromOSFont(string[] names, int size) { return new Font { name = names[0] }; }
        public Material material { get; set; }
        public static event Action<Font> textureRebuilt;
        internal static void Touch() { if (textureRebuilt != null) textureRebuilt(null); }
    }

    public static class Resources
    {
        public static T GetBuiltinResource<T>(string path) where T : Object, new() { return new T(); }
        /// <summary>Fonts only: a font that exists under Assets/Resources (run from the repo root) loads, by file name.</summary>
        public static T Load<T>(string path) where T : Object, new()
        {
            if (typeof(T) == typeof(Font) && System.IO.File.Exists(System.IO.Path.Combine("RatRpg/Assets/Resources", path + ".ttf")))
                return new T { name = System.IO.Path.GetFileName(path) };
            if (typeof(T) == typeof(Shader)) return new T { name = path };
            return null;
        }
    }

    /// <summary>What a graphic is really drawn with: filled in by a rebuild (tools/win32fake).</summary>
    public sealed class CanvasRenderer { public bool cull; public int materialCount; internal Material Set; public Material GetMaterial() { return Set; } }
    public class Material : Object { public Material() { } public Material(Shader s) { shader = s; } public Shader shader { get; set; } public Texture mainTexture { get; set; } }
    public class Shader : Object { public bool isSupported { get { return true; } } }
    public static class SystemInfo { public static UnityEngine.Rendering.GraphicsDeviceType graphicsDeviceType = UnityEngine.Rendering.GraphicsDeviceType.Direct3D11; }

    public enum TextureFormat { RGBA32 }
    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Repeat, Clamp }

    public class Texture : Object { public FilterMode filterMode { get; set; } public TextureWrapMode wrapMode { get; set; } }

    public sealed class Texture2D : Texture
    {
        public readonly int Width, Height;
        public Color32[] Pixels;
        public Texture2D(int w, int h, TextureFormat f, bool mip) { Width = w; Height = h; }
        public void SetPixels32(Color32[] px) { Pixels = (Color32[])px.Clone(); }
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
        public void ReadPixels(Rect source, int destX, int destY, bool recalculateMipMaps) { } // no back buffer here: PixelHit never samples (not see-through at window level)
        public Color32[] GetPixels32() { return Pixels ?? new Color32[Width * Height]; }
    }
    public sealed class WaitForEndOfFrame { }

    public sealed class Sprite : Object
    {
        public Texture2D Texture;
        private Rect _rect;
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu) { return new Sprite { Texture = t, _rect = r, pixelsPerUnit = ppu }; }
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType mesh, Vector4 border) { return new Sprite { Texture = t, _rect = r, pixelsPerUnit = ppu, border = border }; }
        public Vector4 border { get; private set; }
        public Texture2D texture { get { return Texture; } }
        public float pixelsPerUnit { get; private set; } = 1;
        public Rect rect { get { return _rect; } }
    }

    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }

    public sealed class CanvasGroup : Component { public float alpha { get; set; } = 1; public bool blocksRaycasts { get; set; } = true; }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public sealed class Canvas : Behaviour { public RenderMode renderMode { get; set; } public bool pixelPerfect { get; set; } public int sortingOrder { get; set; } public bool isRootCanvas { get { return transform.parent == null || transform.parent.GetComponent<Canvas>() == null; } } }
    public enum CameraClearFlags { Skybox, SolidColor }
    public static class RectTransformUtility
    {
        /// <summary>Screen pixels (bottom-left origin) against the rect as laid out on the scaled canvas; inactive = miss.</summary>
        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint, Camera cam)
        {
            if (rect == null || !rect.gameObject.activeInHierarchy) return false;
            float k = FakeRuntime.CanvasScale;
            var r = rect.WorldRect;
            float x = screenPoint.x / k, y = screenPoint.y / k;
            return x >= r.x && x <= r.x + r.width && y >= r.y && y <= r.y + r.height;
        }
    }

    public sealed class Camera : Behaviour
    {
        public static Camera main { get { return null; } }
        public CameraClearFlags clearFlags { get; set; } public Color backgroundColor { get; set; } public bool orthographic { get; set; }
    }
    public sealed class Light : Behaviour { }

    public sealed class AudioClip : Object
    {
        public static readonly List<AudioClip> Created = new List<AudioClip>();
        public float[] Data; public int Frequency;
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream)
        {
            var c = new AudioClip { name = name, Frequency = frequency };
            Created.Add(c);
            return c;
        }
        public bool SetData(float[] data, int offsetSamples) { Data = (float[])data.Clone(); return true; }
    }

    public sealed class AudioListener : Behaviour { }
    public static class AudioSettings { public delegate void AudioConfigurationChangeHandler(bool deviceWasChanged); public static event AudioConfigurationChangeHandler OnAudioConfigurationChanged; public static void Simulate(bool device) { if (OnAudioConfigurationChanged != null) OnAudioConfigurationChanged(device); } }

    public sealed class AudioSource : Behaviour
    {
        public static int Plays;
        public bool playOnAwake { get; set; }
        public bool loop { get; set; }
        public float volume { get; set; }
        public AudioClip clip { get; set; }
        public void Play() { }
        public void PlayOneShot(AudioClip c, float volumeScale) { Plays++; }
    }

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
}

namespace UnityEngine.Events
{
    public class UnityEvent
    {
        internal readonly List<Action> Listeners = new List<Action>();
        public void AddListener(Action a) { Listeners.Add(a); }
        public void Invoke() { foreach (var l in Listeners.ToList()) l(); }
    }
}

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : MonoBehaviour { }
    public struct RaycastResult { public GameObject gameObject; }
    public class EventSystem : UIBehaviour
    {
        public static EventSystem current;
        public void SetSelectedGameObject(GameObject selected) { }
        public void RaycastAll(PointerEventData eventData, List<RaycastResult> raycastResults)
        {
            var go = FakeRuntime.TopRaycast(eventData.position);
            if (go != null) raycastResults.Add(new RaycastResult { gameObject = go });
        }
    }
    public class BaseInputModule : UIBehaviour { }
    public class StandaloneInputModule : BaseInputModule { }
    public class BaseEventData { public BaseEventData(EventSystem eventSystem) { } }
    public class PointerEventData : BaseEventData { public PointerEventData(EventSystem eventSystem) : base(eventSystem) { } public Vector2 delta, position; public InputButton button; public enum InputButton { Left = 0, Right = 1, Middle = 2 } }
    public interface IEventSystemHandler { }
    public interface IPointerEnterHandler : IEventSystemHandler { void OnPointerEnter(PointerEventData eventData); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData eventData); }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData eventData); }
}

namespace UnityEngine.UI
{
    using UnityEngine.EventSystems;

    public class Graphic : UIBehaviour
    {
        // as in uGUI's Graphic.cs: one shared default, taken from the canvas when nobody has set it
        internal static readonly Material CanvasDefault = new Material(new Shader { name = "UI/Default" });
        /// <summary>Checks: a uGUI where setting the shared default changes nothing.</summary>
        internal static bool SharedDefaultFixed;
        protected static Material s_DefaultUI = null;
        public static Material defaultGraphicMaterial { get { return SharedDefaultFixed ? CanvasDefault : s_DefaultUI ?? (s_DefaultUI = CanvasDefault); } }
        private Material _material;
        public Material defaultMaterial { get { return defaultGraphicMaterial; } }
        public Material material { get { return _material ?? defaultMaterial; } set { _material = value; SetMaterialDirty(); } }
        /// <summary>What the renderer has: set by a rebuild (a new graphic's first, or after SetMaterialDirty) before the frame is
        /// drawn, not by the getter.</summary>
        internal Material Drawn { get { return canvasRenderer.Set; } }
        internal bool MaterialDirty = true;
        public CanvasRenderer canvasRenderer { get; } = new CanvasRenderer();
        public virtual bool IsActive() { return enabled && gameObject.activeInHierarchy; }
        /// <summary>uGUI's UpdateMaterial, before the frame is drawn.</summary>
        internal void RebuildMaterial()
        {
            if (!IsActive()) { MaterialDirty = true; return; } // rebuilt when shown (OnEnable)
            if (!MaterialDirty) return;
            canvasRenderer.Set = material;
            canvasRenderer.materialCount = 1;
            MaterialDirty = false;
        }
        public virtual void SetMaterialDirty() { MaterialDirty = true; }
        public Color color { get; set; } = Color.white;
        public bool raycastTarget { get; set; } = true;
        public RectTransform rectTransform { get { return (RectTransform)transform; } }
    }

    public class MaskableGraphic : Graphic { }

    public class Image : MaskableGraphic
    {
        public Sprite sprite { get; set; }
        public bool preserveAspect { get; set; }
        public enum Type { Simple, Sliced, Tiled, Filled }
        public Type type { get; set; }
        public float pixelsPerUnitMultiplier { get; set; } = 1;
        public bool fillCenter { get; set; } = true;
    }

    public class Text : MaskableGraphic
    {
        public Font font { get; set; }
        public string text { get; set; } = "";
        public int fontSize { get; set; } = 14;
        public TextAnchor alignment { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
        public bool supportRichText { get; set; }
    }

    public struct ColorBlock { public Color highlightedColor, pressedColor, disabledColor, normalColor; }

    public class Selectable : UIBehaviour
    {
        public Graphic targetGraphic { get; set; }
        public ColorBlock colors { get; set; }
        public bool interactable { get; set; } = true;
    }

    public class Button : Selectable
    {
        public class ButtonClickedEvent : UnityEngine.Events.UnityEvent { }
        private readonly ButtonClickedEvent _click = new ButtonClickedEvent();
        public ButtonClickedEvent onClick { get { return _click; } }
    }

    public class ScrollRect : UIBehaviour
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public bool horizontal { get; set; } public bool vertical { get; set; }
        public MovementType movementType { get; set; } public float scrollSensitivity { get; set; }
        public RectTransform viewport { get; set; } public RectTransform content { get; set; }
    }

    public class RectMask2D : UIBehaviour { }

    public abstract class LayoutGroup : UIBehaviour
    {
        public RectOffset padding { get; set; } = new RectOffset(0, 0, 0, 0);
        public TextAnchor childAlignment { get; set; }
    }

    public abstract class HorizontalOrVerticalLayoutGroup : LayoutGroup
    {
        public float spacing { get; set; }
        public bool childControlHeight { get; set; } public bool childControlWidth { get; set; }
        public bool childForceExpandHeight { get; set; } = true; public bool childForceExpandWidth { get; set; } = true;
    }

    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }

    public class ContentSizeFitter : UIBehaviour
    {
        public enum FitMode { Unconstrained, MinSize, PreferredSize }
        public FitMode verticalFit { get; set; } public FitMode horizontalFit { get; set; }
    }

    public class LayoutElement : UIBehaviour { public float minHeight { get; set; } = -1; public float preferredHeight { get; set; } = -1; public float preferredWidth { get; set; } = -1; }

    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        public ScaleMode uiScaleMode { get; set; } public Vector2 referenceResolution { get; set; } = new Vector2(800, 600);
        public ScreenMatchMode screenMatchMode { get; set; } public float matchWidthOrHeight { get; set; }
        public float scaleFactor { get; set; } = 1;
    }

    public class GraphicRaycaster : UIBehaviour { }
    public class BaseMeshEffect : UIBehaviour { }
    public class Shadow : BaseMeshEffect { public Color effectColor { get; set; } }
    public class Outline : Shadow { }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { }
}

namespace UnityEngine.InputSystem.Controls
{
    public class KeyControl
    {
        internal string Name;
        public bool wasPressedThisFrame { get { return UnityEngine.InputSystem.Keyboard.Pressed.Contains(Name); } }
        public bool isPressed { get { return wasPressedThisFrame; } }
    }
}
namespace UnityEngine.InputSystem
{
    using UnityEngine.InputSystem.Controls;
    /// <summary>Fake keyboard: tests put key names ("digit2") into Pressed for one frame.</summary>
    public class Keyboard
    {
        public static readonly System.Collections.Generic.HashSet<string> Pressed = new System.Collections.Generic.HashSet<string>();
        public static Keyboard current { get; } = new Keyboard();
        public KeyControl digit1Key { get; } = new KeyControl { Name = "digit1" };
        public KeyControl digit2Key { get; } = new KeyControl { Name = "digit2" };
        public KeyControl numpad1Key { get; } = new KeyControl { Name = "numpad1" };
        public KeyControl numpad2Key { get; } = new KeyControl { Name = "numpad2" };
        public KeyControl upArrowKey { get; } = new KeyControl { Name = "up" };
        public KeyControl downArrowKey { get; } = new KeyControl { Name = "down" };
        public KeyControl equalsKey { get; } = new KeyControl { Name = "equals" };
        public KeyControl minusKey { get; } = new KeyControl { Name = "minus" };
        public KeyControl ctrlKey { get; } = new KeyControl { Name = "ctrl" };
        public KeyControl enterKey { get; } = new KeyControl { Name = "enter" };
        public KeyControl numpadEnterKey { get; } = new KeyControl { Name = "numpadEnter" };
        public KeyControl escapeKey { get; } = new KeyControl { Name = "escape" };
    }
}
namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : UnityEngine.EventSystems.BaseInputModule { }
}

namespace UnityEngine
{
    /// <summary>The fake canvas scale, for the few calls that return screen pixels.</summary>
    internal static class PreviewScale { public static float Value = 1f; }
}

namespace UnityEngine.Rendering { public enum GraphicsDeviceType { Direct3D11 = 2, Null = 4, Direct3D12 = 18, Vulkan = 21 } }
