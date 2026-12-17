using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Alpha-correct UI drawing for the transparent window (E). uGUI's default material blends the alpha channel with
    /// SrcAlpha too, so anything drawn at alpha a over the cleared window stores a*a; DWM composes that as
    /// premultiplied alpha and soft pixels (faint far hills, text edges, shadows) look hazier than drawn.
    /// While the window is transparent, every Graphic still on its default material gets RatRpg/UiPremulAlpha
    /// (same look, alpha blended One/OneMinusSrcAlpha); graphics with their own material are left alone.
    /// Windows player only: elsewhere nothing composes the window, so it is a no-op.
    /// </summary>
    public static class TransparentUi
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private static Material _mat;
        private static bool _tried;

        private static Material Mat
        {
            get
            {
                if (_tried) return _mat;
                _tried = true;
                var shader = Resources.Load<Shader>("Platform/UiPremulAlpha");
                if (shader != null && shader.isSupported) _mat = new Material(shader) { name = "UiPremulAlpha (E)" };
                else Debug.LogWarning("UiPremulAlpha shader missing or unsupported; transparent edges may look hazy");
                return _mat;
            }
        }

        /// <summary>Swap materials on every active Graphic (call when transparency changes and about once a second,
        /// to catch UI built since). Cheap enough at 1 Hz for a few hundred graphics.</summary>
        public static void Apply(bool transparent)
        {
            var m = Mat;
            if (m == null) return;
            foreach (var g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                if (transparent) { if (g.material == g.defaultMaterial) g.material = m; }
                else if (g.material == m) g.material = null; // back to the default
            }
        }
#else
        public static void Apply(bool transparent) { }
#endif
    }
}
