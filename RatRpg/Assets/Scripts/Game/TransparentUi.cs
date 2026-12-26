using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// Alpha-correct UI drawing for the transparent window (E). uGUI's default material blends the alpha channel with
    /// SrcAlpha too, so anything drawn at alpha a over the cleared window stores a*a; DWM composes that as
    /// premultiplied alpha and soft pixels (faint far hills, text edges, shadows) look hazier than drawn.
    /// While the window is transparent, every Graphic on the default material draws with RatRpg/UiPremulAlpha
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

        private static bool _on;

        /// <summary>
        /// Call when transparency changes. What is swapped is uGUI's own default material, so a graphic made later has the
        /// right one from its first frame. (It used to be handed out once a second to whatever existed by then: coins,
        /// projectiles and damage numbers live shorter than that and were drawn hazy all their life, a popup or a speech
        /// bubble for up to its first second - found by win32fake failing now and then.)
        /// </summary>
        public static void Apply(bool transparent)
        {
            if (transparent == _on || Mat == null) return;
            _on = transparent;
            Default.Set(transparent ? Mat : null);
            // those already on screen pick it up at their next rebuild (hidden ones rebuild anyway when shown)
            foreach (var g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None)) g.SetMaterialDirty();
        }

        /// <summary>Never created: a subclass is what may set Graphic's shared default (null = Unity's own again).</summary>
        private abstract class Default : Graphic
        {
            public static void Set(Material m) { s_DefaultUI = m; }
        }
#else
        public static void Apply(bool transparent) { }
#endif
    }
}
