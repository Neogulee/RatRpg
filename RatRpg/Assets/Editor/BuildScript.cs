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

        static BuildScript()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode) return;
                EnsureScene();
                ApplyPlayerSettings();
            };
        }

        [MenuItem("RatRpg/Ensure Main Scene")]
        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                var cam = Camera.main;
                if (cam != null)
                {
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.17f, 0.14f, 0.19f);
                    cam.orthographic = true;
                }
                // the default directional light is not needed for a UI-only game
                foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(l.gameObject);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Neogulee";
            PlayerSettings.productName = "Burrow Brigade";
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 300;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = true;
            EnsureLegacyInputEnabled();
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/icon.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        /// <summary>
        /// The UI uses StandaloneInputModule (legacy input). If the project was set to "Input System only"
        /// without that package installed, switch to "Both" so clicks keep working. Takes effect after an editor restart.
        /// </summary>
        private static void EnsureLegacyInputEnabled()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue != 1) return;
            if (Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem") != null) return;
            prop.intValue = 2;
            so.ApplyModifiedProperties();
            Debug.LogWarning("RatRpg: enabled legacy input (Active Input Handling = Both). Restart the editor if clicks do not register.");
        }

        [MenuItem("RatRpg/Build Windows")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "build/StandaloneWindows64/BurrowBrigade.exe");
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
            if (string.IsNullOrEmpty(path)) path = "build/" + target + "/BurrowBrigade" + (target == BuildTarget.StandaloneWindows64 ? ".exe" : "");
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
            Debug.Log("Build result: " + report.summary.result + " size " + report.summary.totalSize);
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
