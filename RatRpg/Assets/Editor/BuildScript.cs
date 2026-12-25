using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RatRpg.EditorTools
{
    /// <summary>
    /// The game builds its whole UI from code (see RatRpg.Unity.Bootstrap), so the only scene is an empty one.
    /// This makes sure it exists and is in the build list, sets player settings, and builds from CI.
    /// </summary>
    [InitializeOnLoad]
    public static class BuildScript
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";

        /// <summary>Product name used for the executable, the zip and the itch.io upload.</summary>
        public const string ExeName = "BurrowBrigade";

        /// <summary>
        /// Major.minor of the game: the ONE place to bump it. CI appends the run number as the patch
        /// (`-buildNumber N` → 0.1.N); local builds get ".0-dev". Shown via Application.version.
        /// </summary>
        public const string BaseVersion = "0.1";

        /// <summary>Version for this build: -buildVersion (explicit, e.g. a tag) wins, then -buildNumber, then dev.</summary>
        public static string ResolveVersion()
        {
            string v = GetArg("-buildVersion");
            if (!string.IsNullOrEmpty(v) && !v.Equals("none", StringComparison.OrdinalIgnoreCase)) return v.TrimStart('v');
            string n = GetArg("-buildNumber");
            int num;
            if (!string.IsNullOrEmpty(n) && int.TryParse(n, out num) && num >= 0) return BaseVersion + "." + num;
            return BaseVersion + ".0-dev";
        }

        static BuildScript()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode) return;
                EnsureScene();
                OpenMainSceneIfUntitled();
                ApplyPlayerSettings();
            };
        }

        [MenuItem("RatRpg/Ensure Main Scene")]
        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                // Unity refuses an additive new scene while the open scene is "Untitled" and unsaved (fresh project).
                // An untouched Untitled scene can simply be replaced; a modified one is the user's work, so leave it.
                var active = SceneManager.GetActiveScene();
                bool untitled = string.IsNullOrEmpty(active.path);
                if (untitled && active.isDirty && !Application.isBatchMode)
                {
                    Debug.LogWarning("RatRpg: save or discard the Untitled scene, then run menu RatRpg > Ensure Main Scene.");
                    return;
                }
                var mode = untitled ? NewSceneMode.Single : NewSceneMode.Additive;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
                var camGo = new GameObject("Main Camera");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.17f, 0.14f, 0.19f);
                cam.orthographic = true;
                camGo.tag = "MainCamera";
                SceneManager.MoveGameObjectToScene(camGo, scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                if (mode == NewSceneMode.Additive) EditorSceneManager.CloseScene(scene, true); // else keep it open: ready to Play
                AssetDatabase.Refresh();
            }
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        /// <summary>
        /// A fresh clone opens on an empty "Untitled" scene; switch to Main so Play just works.
        /// Leaves the editor alone if a scene is already open or the Untitled scene has edits.
        /// </summary>
        private static void OpenMainSceneIfUntitled()
        {
            var active = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path) || active.isDirty || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        public static void ApplyPlayerSettings()
        {
            PlayerSettings.bundleVersion = ResolveVersion();
            // transparent window (E3): DWM composes the window with per-pixel alpha only from a D3D11 bit-blt swapchain,
            // so no flip model and no D3D12/Vulkan. The 2D game loses nothing by it.
            PlayerSettings.useFlipModelSwapchain = false;
            // no splash: it draws an opaque screen-sized frame before the see-through strip exists, read by players as a
            // black box at every launch (Unity 6 lets Personal turn it off)
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
            PlayerSettings.companyName = "Neogulee";
            PlayerSettings.productName = "Burrow Brigade";
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 300;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = false; // Alt+Enter would blow the strip up to an opaque fullscreen game
            PlayerSettings.forceSingleInstance = true;     // two copies overwrite each other's save.json in turn (PLAT-24)
            EnsureInputSystemOnly();
            DisableDynamicBatching();
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/icon.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            ApplySizedIcons();
        }

        /// <summary>Pixel sizes drawn by hand in Assets/Art/icon_N.png (tools/appicon.py makes them).</summary>
        public static readonly int[] IconSizes = { 16, 24, 32, 48, 128, 256, 512, 1024 };

        /// <summary>The drawn size to use for a slot of <paramref name="want"/> px: exact, else the nearest larger one,
        /// else the largest (downscaling a bigger drawing beats upscaling a smaller one).</summary>
        public static int PickIconSize(int want, int[] have)
        {
            int best = -1;
            foreach (int h in have) if (h >= want && (best < 0 || h < best)) best = h;
            if (best > 0) return best;
            foreach (int h in have) if (h > best) best = h;
            return best;
        }

        /// <summary>
        /// One icon per Windows slot (taskbar 16/24/32, Alt+Tab 48, explorer 256...), each from its own pixel drawing,
        /// so the small ones stay crisp instead of being squashed from 256.
        /// </summary>
        private static void ApplySizedIcons()
        {
            var target = UnityEditor.Build.NamedBuildTarget.Standalone;
            int[] slots = PlayerSettings.GetIconSizes(target, IconKind.Application);
            if (slots == null || slots.Length == 0) return;
            var icons = new Texture2D[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                int size = PickIconSize(slots[i], IconSizes);
                icons[i] = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/icon_" + size + ".png");
                if (icons[i] == null) { Debug.LogWarning("Missing Assets/Art/icon_" + size + ".png; keeping the default icon"); return; }
            }
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
        }

        /// <summary>
        /// The game reads input through the Input System package (UI module + keyboard shortcuts).
        /// Make sure Active Input Handling is "Input System Package (New)" (= 1); takes effect after an editor restart.
        /// </summary>
        private static void EnsureInputSystemOnly()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || GetInt(prop) == 1) return;
            SetInt(prop, 1);
            so.ApplyModifiedProperties();
            Debug.LogWarning("RatRpg: Active Input Handling set to Input System. Restart the editor to apply.");
        }

        // Project settings flags are bools in some Unity versions and ints in others; intValue throws
        // "type is not a supported int value" on a bool, so read/write through the property's real type.
        private static int GetInt(SerializedProperty p) { return p.propertyType == SerializedPropertyType.Boolean ? (p.boolValue ? 1 : 0) : p.intValue; }
        private static void SetInt(SerializedProperty p, int v) { if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; }

        /// <summary>
        /// Dynamic batching is deprecated in Unity 6 (the editor warns about it). The game draws a few dozen
        /// UI quads, so it gains nothing from it. There is no public API, so this goes through the serialized settings.
        /// </summary>
        private static void DisableDynamicBatching()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var list = so.FindProperty("m_BuildTargetBatching");
            if (list == null || !list.isArray) return;
            bool changed = false, hasStandalone = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                var target = e.FindPropertyRelative("m_BuildTarget");
                var dyn = e.FindPropertyRelative("m_DynamicBatching");
                if (target != null && target.stringValue == "Standalone") hasStandalone = true;
                if (dyn != null && GetInt(dyn) != 0) { SetInt(dyn, 0); changed = true; }
            }
            if (!hasStandalone)
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                var target = e.FindPropertyRelative("m_BuildTarget");
                var stat = e.FindPropertyRelative("m_StaticBatching");
                var dyn = e.FindPropertyRelative("m_DynamicBatching");
                if (target != null) target.stringValue = "Standalone";
                if (stat != null) SetInt(stat, 1);
                if (dyn != null) SetInt(dyn, 0);
                changed = true;
            }
            if (changed) so.ApplyModifiedProperties();
        }

        [MenuItem("RatRpg/Build Windows")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "build/StandaloneWindows64/" + ExeName + ".exe");
        }

        /// <summary>Entry point for game-ci/unity-builder (buildMethod).</summary>
        public static void BuildFromCommandLine()
        {
            string path = GetArg("-customBuildPath");
            var target = EditorUserBuildSettings.activeBuildTarget;
            string targetArg = GetArg("-buildTarget");
            if (!string.IsNullOrEmpty(targetArg))
            {
                BuildTarget parsed;
                if (Enum.TryParse(targetArg, out parsed)) target = parsed;
            }
            if (string.IsNullOrEmpty(path)) path = "build/" + target + "/" + ExeName + (target == BuildTarget.StandaloneWindows64 ? ".exe" : "");
            Build(target, path);
        }

        private static void Build(BuildTarget target, string path)
        {
            EnsureScene();
            ApplyPlayerSettings();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Build result: " + report.summary.result + " size " + report.summary.totalSize + " version " + PlayerSettings.bundleVersion);
            if (report.summary.result == BuildResult.Succeeded)
            {
                // CI reads this to name the artifact / itch.io upload; players can see it too
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), "version.txt"), PlayerSettings.bundleVersion + "\n");
            }
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static string GetArg(string name)
        {
            // last occurrence wins: game-ci passes its own args first (e.g. -buildVersion none), ours come after
            var args = Environment.GetCommandLineArgs();
            for (int i = args.Length - 2; i >= 0; i--) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
