using System.Collections.Generic;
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
            _checkStart = -1f;
            _mismatches = 0;
            if (_perGraphic) { HandOut(transparent); return; }
            Default.Set(transparent ? Mat : null);
            // those already on screen take the new one at their next rebuild, later in this frame (hidden ones when shown)
            foreach (var g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None)) g.SetMaterialDirty();
        }

        // ---- does it work on a real machine? The swap was only ever seen in a fake runtime. So look at what the renderers really
        // got, and if it is not ours, say so in Player.log and hand the material out graphic by graphic, once a second, for
        // the rest of the session: that way is known to work.
        private static bool _perGraphic;
        private static float _checkStart = -1f, _nextLook;
        private static int _mismatches;
        private static bool _reportAfter;

        /// <summary>The swap did not hold on this machine and the old way is in use.</summary>
        public static bool FellBack { get { return _perGraphic; } }

        /// <summary>Call at the end of every frame, after the UI was drawn. Looks twice a second for the first five seconds of
        /// see-through mode, then every ten.</summary>
        public static void Verify(float now)
        {
            if (!_on || Mat == null) return;
            if (_checkStart < 0f) { _checkStart = now; _nextLook = now; }
            if (now < _nextLook) return;
            if (_perGraphic)
            {
                _nextLook = now + 1f;
                if (_reportAfter) { _reportAfter = false; Report("after that", true); }
                HandOut(true);
                return;
            }
            _nextLook = now + (now - _checkStart < 5f ? 0.5f : 10f);
            if (Report("see-through material did not take", false)) { _mismatches = 0; return; }
            if (++_mismatches < 2) { _nextLook = now; return; } // look again next frame: one odd frame is no proof
            Report("see-through material did not take", true);
            _perGraphic = true;
            _reportAfter = true;
            Default.Set(null);
            HandOut(true);
            _nextLook = now;
        }

        /// <summary>Count the drawn graphics whose renderer has another shader than ours. True if there are none.</summary>
        private static bool Report(string what, bool log)
        {
            int all = 0, wrong = 0;
            Graphic first = null;
            Material firstMat = null;
            foreach (var g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                if (g.material != g.defaultMaterial && g.material != _mat) continue; // given a material of its own on purpose
                var r = g.canvasRenderer;
                if (!g.IsActive() || r == null || r.cull || r.materialCount == 0) continue; // not drawn, or not built yet
                var m = r.GetMaterial();
                all++;
                if (m != null && m.shader == _mat.shader) continue; // a masked graphic has a copy of the material: same shader
                if (wrong++ == 0) { first = g; firstMat = m; }
            }
            if (log)
            {
                string line = "[window] " + GameRunner.Clock() + " " + what + ": " + wrong + " of " + all + " graphics drawn with another";
                if (first != null) line += ", first " + PathOf(first.transform) + " (" + (firstMat != null && firstMat.shader != null ? firstMat.shader.name : "none") + ")";
                if (!_perGraphic) line += "; handing it out one by one from now on";
                if (wrong > 0) Debug.LogWarning(line); else Debug.Log(line);
            }
            return wrong == 0;
        }

        private static string PathOf(Transform t)
        {
            string path = t.gameObject.name;
            for (t = t.parent; t != null; t = t.parent) path = t.gameObject.name + "/" + path;
            return path;
        }

        /// <summary>The old way: every graphic that has the default now (hidden ones too) gets ours, or the default back.</summary>
        private static void HandOut(bool transparent)
        {
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue; // reached through its root
                c.GetComponentsInChildren(true, _graphics);
                foreach (var g in _graphics)
                {
                    if (transparent) { if (g.material == g.defaultMaterial) g.material = _mat; }
                    else if (g.material == _mat) g.material = null; // back to the default
                }
            }
            _graphics.Clear();
        }

        private static readonly List<Graphic> _graphics = new List<Graphic>(512);

        /// <summary>Never created: a subclass is what may set Graphic's shared default (null = Unity's own again).</summary>
        private abstract class Default : Graphic
        {
            public static void Set(Material m) { s_DefaultUI = m; }
        }
#else
        public static void Apply(bool transparent) { }
        public static void Verify(float now) { }
#endif
    }
}
