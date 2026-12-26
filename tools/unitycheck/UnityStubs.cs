// Minimal API surface of UnityEngine / UnityEngine.UI / UnityEditor used by RatRpg,
// so the Unity-side scripts can be type-checked with plain dotnet (no Unity install).
// Signatures mirror Unity 6; bodies are empty. This does NOT replace a real Unity build.
#pragma warning disable CS0067, CS0108, CS0114, CS0649, CS0626
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object o) { }
        public static void DestroyImmediate(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindAnyObjectByType<T>() where T : Object { return null; }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object { return new T[0]; }
        public static implicit operator bool(Object o) { return o != null; }
    }
    public enum FindObjectsSortMode { None, InstanceID }
    public class Component : Object
    {
        public GameObject gameObject { get { return null; } }
        public Transform transform { get { return null; } }
        public T GetComponent<T>() { return default(T); }
        public T GetComponentInChildren<T>() { return default(T); }
        public void GetComponentsInChildren<T>(bool includeInactive, List<T> result) { }
    }
    public class Behaviour : Component { public bool enabled { get; set; } }
    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator r) { return null; }
    }
    public sealed class Coroutine { }
    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public GameObject(string name, params Type[] components) { }
        public T AddComponent<T>() where T : Component { return null; }
        public Component AddComponent(Type t) { return null; }
        public T GetComponent<T>() { return default(T); }
        public void SetActive(bool v) { }
        public bool activeSelf { get { return true; } }
        public bool activeInHierarchy { get { return true; } }
        public Transform transform { get { return null; } }
        public string tag { get; set; }
    }
    public class Transform : Component, IEnumerable
    {
        public void SetParent(Transform p, bool worldPositionStays) { }
        public Transform parent { get { return null; } }
        public int childCount { get { return 0; } }
        public Transform GetChild(int i) { return null; }
        public void SetAsFirstSibling() { }
        public void SetAsLastSibling() { }
        public Vector3 localScale { get; set; }
        public Vector3 localEulerAngles { get; set; }
        public IEnumerator GetEnumerator() { yield break; }
    }
    public sealed class RectTransform : Transform
    {
        public void GetWorldCorners(Vector3[] fourCornersArray) { }
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 offsetMin { get; set; }
        public Rect rect { get { return new Rect(0, 0, 0, 0); } }
        public Vector2 offsetMax { get; set; }
        public Vector2 pivot { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 anchoredPosition { get; set; }
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public enum SpriteMeshType { FullRect, Tight }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(0, 0); } }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { return a; }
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
        public static Color Lerp(Color a, Color b, float t) { return a; }
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }
    public static class GUIUtility { public static string systemCopyBuffer { get; set; } }
    public static class ColorUtility { public static string ToHtmlStringRGB(Color c) { return ""; } }
    public struct Rect
    {
        public Vector2 size { get { return new Vector2(width, height); } }
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float x, y, width, height;
    }
    public struct RectOffset2 { }
    public class RectOffset { public RectOffset(int l, int r, int t, int b) { } }
    public static class Mathf
    {
        public static float Clamp01(float v) { return v; }
        public static int Clamp(int v, int a, int b) { return v; }
        public static float Max(float a, float b) { return a; }
        public static int Max(int a, int b) { return a; }
        public static float Min(float a, float b) { return a; }
        public static int Min(int a, int b) { return a; }
        public static float Abs(float a) { return a; }
        public static float Sin(float a) { return a; }
        public static float Cos(float a) { return a; }
        public static float Sqrt(float a) { return a; }
        public static float Round(float a) { return a; }
        public static float Floor(float a) { return a; }
        public static float Repeat(float t, float length) { return t; }
        public static float Lerp(float a, float b, float t) { return a; }
        public static float MoveTowards(float a, float b, float d) { return a; }
        public static float Clamp(float v, float a, float b) { return v; }
        public static int RoundToInt(float v) { return 0; }
        public const float PI = 3.14159f;
    }
    public static class Random { public static float Range(float a, float b) { return a; } public static int Range(int a, int b) { return a; } }
    public static class Time { public static int frameCount; public static float unscaledDeltaTime; public static float time; public static float deltaTime; public static float unscaledTime; }
    public enum SystemLanguage { English = 10, Korean = 23, Unknown = 43 }
    public static class Application
    {
        public static bool runInBackground; public static int targetFrameRate; public static void Quit() { }
        public static SystemLanguage systemLanguage { get { return SystemLanguage.English; } }
        public static string persistentDataPath { get { return ""; } }
        public static string version { get { return ""; } }
        public static bool isBatchMode { get { return false; } }
    }
    public static class QualitySettings { public static int vSyncCount; }
    public static class PlayerPrefs
    {
        public static int GetInt(string k, int d) { return d; }
        public static void SetInt(string k, int v) { }
        public static void Save() { }
        public static void DeleteKey(string k) { }
    }
    public enum FullScreenMode { ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed }
    public struct Resolution { public int width, height; }
    public static class Screen
    {
        public static void SetResolution(int w, int h, FullScreenMode m) { }
        public static Resolution currentResolution { get { return new Resolution(); } }
        public static int width, height;
        public static float dpi { get { return 96; } }
    }
    public static class Debug
    {
        public static void Log(object o) { }
        public static void LogWarning(object o) { }
        public static void LogException(Exception e) { }
    }
    public sealed class Font : Object
    {
        public static Font CreateDynamicFontFromOSFont(string[] names, int size) { return null; }
        public Material material { get; set; }
        public static event Action<Font> textureRebuilt;
        internal static void Touch() { if (textureRebuilt != null) textureRebuilt(null); }
    }
    public static class Resources { public static T GetBuiltinResource<T>(string path) where T : Object { return null; } public static T Load<T>(string path) where T : Object { return null; } }
    public class Shader : Object { public bool isSupported { get { return true; } } }
    public sealed class CanvasRenderer : Component { public bool cull { get; set; } public int materialCount { get; set; } public Material GetMaterial() { return null; } }
    public class Material : Object { public Material(Shader s) { } public Shader shader { get; set; } public Texture mainTexture { get; set; } }
    public enum TextureFormat { RGBA32 }
    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Repeat, Clamp }
    public class Texture : Object { public FilterMode filterMode { get; set; } public TextureWrapMode wrapMode { get; set; } }
    public sealed class Texture2D : Texture
    {
        public Texture2D(int w, int h, TextureFormat f, bool mip) { }
        public void SetPixels32(Color32[] px) { }
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
        public void ReadPixels(Rect source, int destX, int destY, bool recalculateMipMaps) { }
        public Color32[] GetPixels32() { return new Color32[0]; }
    }
    public sealed class WaitForEndOfFrame { }
    public sealed class Sprite : Object
    {
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu) { return null; }
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType mesh, Vector4 border) { return null; }
        public Vector4 border { get { return new Vector4(); } }
        public Texture2D texture { get { return null; } }
        public Rect rect { get { return new Rect(); } }
    }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public sealed class CanvasGroup : Component { public float alpha { get; set; } public bool blocksRaycasts { get; set; } }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public sealed class Canvas : Behaviour { public RenderMode renderMode { get; set; } public bool pixelPerfect { get; set; } public int sortingOrder { get; set; } public bool isRootCanvas { get { return true; } } }
    public enum CameraClearFlags { Skybox, SolidColor }
    public static class SystemInfo { public static UnityEngine.Rendering.GraphicsDeviceType graphicsDeviceType; }
    public static class RectTransformUtility { public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint, Camera cam) { return false; } }
    public sealed class Camera : Behaviour
    {
        public static Camera main { get { return null; } }
        public CameraClearFlags clearFlags { get; set; } public Color backgroundColor { get; set; } public bool orthographic { get; set; }
    }
    public sealed class Light : Behaviour { }
    public sealed class AudioClip : Object
    {
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) { return null; }
        public bool SetData(float[] data, int offsetSamples) { return true; }
    }
    public sealed class AudioListener : Behaviour { }
    public static class AudioSettings { public delegate void AudioConfigurationChangeHandler(bool deviceWasChanged); public static event AudioConfigurationChangeHandler OnAudioConfigurationChanged; }

    public sealed class AudioSource : Behaviour
    {
        public bool playOnAwake { get; set; }
        public bool loop { get; set; }
        public float volume { get; set; }
        public AudioClip clip { get; set; }
        public void Play() { }
        public void PlayOneShot(AudioClip c, float volumeScale) { }
    }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
}

namespace UnityEngine.Events
{
    public class UnityEvent { public void AddListener(Action a) { } }
}

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : MonoBehaviour { }
    public struct RaycastResult { public GameObject gameObject { get { return null; } } }
    public class EventSystem : UIBehaviour { public static EventSystem current { get; set; } public void SetSelectedGameObject(GameObject selected) { } public void RaycastAll(PointerEventData eventData, System.Collections.Generic.List<RaycastResult> raycastResults) { } }
    public class BaseInputModule : UIBehaviour { }
    public class StandaloneInputModule : BaseInputModule { }
    public class BaseEventData { public BaseEventData(EventSystem eventSystem) { } }
    public class PointerEventData : BaseEventData { public PointerEventData(EventSystem eventSystem) : base(eventSystem) { } public Vector2 delta; public Vector2 position { get; set; } public InputButton button; public enum InputButton { Left = 0, Right = 1, Middle = 2 } }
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
        public Color color { get; set; }
        public bool raycastTarget { get; set; }
        public RectTransform rectTransform { get { return null; } }
        public virtual Material material { get; set; }
        public virtual Material defaultMaterial { get { return null; } }
        protected static Material s_DefaultUI = null;
        public virtual void SetMaterialDirty() { }
        public CanvasRenderer canvasRenderer { get { return null; } }
        public virtual bool IsActive() { return true; }
    }
    public class MaskableGraphic : Graphic { }
    public class Image : MaskableGraphic
    {
        public Sprite sprite { get; set; }
        public bool preserveAspect { get; set; }
        public enum Type { Simple, Sliced, Tiled, Filled }
        public Type type { get; set; }
        public float pixelsPerUnitMultiplier { get; set; }
        public bool fillCenter { get; set; }
    }
    public class Text : MaskableGraphic
    {
        public Font font { get; set; }
        public string text { get; set; }
        public int fontSize { get; set; }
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
        public bool interactable { get; set; }
    }
    public class Button : Selectable
    {
        public class ButtonClickedEvent : UnityEngine.Events.UnityEvent { }
        public ButtonClickedEvent onClick { get { return null; } }
    }
    public class ScrollRect : UIBehaviour
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public bool horizontal { get; set; } public bool vertical { get; set; }
        public MovementType movementType { get; set; } public float scrollSensitivity { get; set; }
        public RectTransform viewport { get; set; } public RectTransform content { get; set; }
    }
    public class RectMask2D : UIBehaviour { }
    public abstract class LayoutGroup : UIBehaviour { public RectOffset padding { get; set; } public TextAnchor childAlignment { get; set; } }
    public abstract class HorizontalOrVerticalLayoutGroup : LayoutGroup
    {
        public float spacing { get; set; }
        public bool childControlHeight { get; set; } public bool childControlWidth { get; set; }
        public bool childForceExpandHeight { get; set; } public bool childForceExpandWidth { get; set; }
    }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class ContentSizeFitter : UIBehaviour
    {
        public enum FitMode { Unconstrained, MinSize, PreferredSize }
        public FitMode verticalFit { get; set; } public FitMode horizontalFit { get; set; }
    }
    public class LayoutElement : UIBehaviour { public float minHeight { get; set; } public float preferredHeight { get; set; } public float preferredWidth { get; set; } }
    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        public ScaleMode uiScaleMode { get; set; } public Vector2 referenceResolution { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; } public float matchWidthOrHeight { get; set; }
        public float scaleFactor { get; set; }
    }
    public class GraphicRaycaster : UIBehaviour { }
    public class BaseMeshEffect : UIBehaviour { }
    public class Shadow : BaseMeshEffect { public Color effectColor { get; set; } }
    public class Outline : Shadow { }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public string path { get { return ""; } } public bool isDirty { get { return false; } } }
    public static class SceneManager
    {
        public static void MoveGameObjectToScene(GameObject go, Scene s) { }
        public static Scene GetActiveScene() { return default(Scene); }
    }
}

namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Class)] public sealed class InitializeOnLoadAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItem : Attribute { public MenuItem(string p) { } }
    public static class EditorApplication { public static Action delayCall; public static bool isPlayingOrWillChangePlaymode; public static void Exit(int code) { } }
    public static class AssetDatabase
    {
        public static void Refresh() { }
        public static UnityEngine.Object[] LoadAllAssetsAtPath(string path) { return null; }
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object { return null; }
    }
    public enum SerializedPropertyType { Generic = -1, Integer = 0, Boolean = 1, Float = 2, String = 3, Enum = 7 }
    public class SerializedProperty
    {
        public int intValue { get; set; }
        public bool boolValue { get; set; }
        public SerializedPropertyType propertyType { get { return SerializedPropertyType.Integer; } }
        public string stringValue { get; set; }
        public bool isArray { get { return false; } }
        public int arraySize { get { return 0; } set { } }
        public SerializedProperty GetArrayElementAtIndex(int i) { return null; }
        public void InsertArrayElementAtIndex(int i) { }
        public SerializedProperty FindPropertyRelative(string name) { return null; }
    }
    public class SerializedObject
    {
        public SerializedObject(UnityEngine.Object o) { }
        public SerializedProperty FindProperty(string name) { return null; }
        public bool ApplyModifiedProperties() { return true; }
    }
    public sealed class EditorBuildSettingsScene { public EditorBuildSettingsScene(string path, bool enabled) { this.path = path; } public string path; }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes; }
    public enum BuildTarget { StandaloneWindows64, StandaloneLinux64, StandaloneOSX }
    [Flags] public enum BuildOptions { None = 0 }
    public struct BuildPlayerOptions { public string[] scenes; public string locationPathName; public BuildTarget target; public BuildOptions options; }
    public static class BuildPipeline { public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions o) { return null; } }
    public static class EditorUserBuildSettings { public static BuildTarget activeBuildTarget; }
    public static class PlayerSettings
    {
        public static string companyName, productName, bundleVersion;
        public static bool runInBackground, resizableWindow, visibleInBackground, allowFullscreenSwitch, forceSingleInstance, useFlipModelSwapchain;
        public static void SetUseDefaultGraphicsAPIs(BuildTarget t, bool on) { }
        public static class SplashScreen { public static bool show; }
        public static void SetGraphicsAPIs(BuildTarget t, UnityEngine.Rendering.GraphicsDeviceType[] apis) { }
        public static UnityEngine.FullScreenMode fullScreenMode;
        public static int defaultScreenWidth, defaultScreenHeight;
        public static void SetIcons(UnityEditor.Build.NamedBuildTarget t, UnityEngine.Texture2D[] icons, IconKind kind) { }
        public static int[] GetIconSizes(UnityEditor.Build.NamedBuildTarget t, IconKind kind) { return new int[0]; }
    }
}
namespace UnityEditor
{
    public enum IconKind { Any = -1, Application = 0 }
}
namespace UnityEditor.Build
{
    public struct NamedBuildTarget { public static readonly NamedBuildTarget Unknown; public static readonly NamedBuildTarget Standalone; }
}
namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Unknown, Succeeded, Failed, Cancelled }
    public struct BuildSummary { public BuildResult result; public ulong totalSize; }
    public sealed class BuildReport { public BuildSummary summary; }
}
namespace UnityEditor.SceneManagement
{
    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
    public enum OpenSceneMode { Single, Additive, AdditiveWithoutLoading }
    public static class EditorSceneManager
    {
        public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup s, NewSceneMode m) { return new UnityEngine.SceneManagement.Scene(); }
        public static bool SaveScene(UnityEngine.SceneManagement.Scene s, string path) { return true; }
        public static bool CloseScene(UnityEngine.SceneManagement.Scene s, bool removeScene) { return true; }
        public static UnityEngine.SceneManagement.Scene OpenScene(string path, OpenSceneMode mode) { return new UnityEngine.SceneManagement.Scene(); }
    }
}

namespace UnityEngine.InputSystem.Controls
{
    public class KeyControl { public bool wasPressedThisFrame { get { return false; } } public bool isPressed { get { return false; } } }
}
namespace UnityEngine.InputSystem
{
    using UnityEngine.InputSystem.Controls;
    public class Keyboard
    {
        public static Keyboard current { get { return null; } }
        public KeyControl digit1Key { get { return null; } }
        public KeyControl digit2Key { get { return null; } }
        public KeyControl numpad1Key { get { return null; } }
        public KeyControl numpad2Key { get { return null; } }
        public KeyControl upArrowKey { get { return null; } }
        public KeyControl downArrowKey { get { return null; } }
        public KeyControl equalsKey { get { return null; } }
        public KeyControl minusKey { get { return null; } }
        public KeyControl ctrlKey { get { return null; } }
        public KeyControl enterKey { get { return null; } }
        public KeyControl numpadEnterKey { get { return null; } }
        public KeyControl escapeKey { get { return null; } }
    }
}
namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : UnityEngine.EventSystems.BaseInputModule { }
}

namespace UnityEngine.Rendering
{
    public enum GraphicsDeviceType { Direct3D11 = 2, Null = 4, Direct3D12 = 18, Vulkan = 21 }
}
