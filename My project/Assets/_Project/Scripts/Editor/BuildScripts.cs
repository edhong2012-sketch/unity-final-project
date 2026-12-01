using System;
using System.Linq;
using LowSignal.Core;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LowSignal.Editor
{
    // Mac and Web player builds. Run from the menu or with
    // -executeMethod LowSignal.Editor.BuildScripts.BuildMac / BuildWeb.
    public static class BuildScripts
    {
        public const string BootScene = "Assets/_Project/Scenes/Boot.unity";
        public static readonly string[] Scenes = { BootScene, OperationsMenu.MenuScene, OperationsMenu.HospitalScene };

        [MenuItem("Tools/Build/Mac")]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/Mac/" + GameInfo.Title.Replace(" ", "") + ".app");

        [MenuItem("Tools/Build/Web")]
        public static void BuildWeb()
        {
            ApplyWebSettings();
            Build(BuildTarget.WebGL, "Builds/Web");
        }

        public static void ApplyWebSettings()
        {
            PlayerSettings.productName = GameInfo.Title;
            PlayerSettings.WebGL.template = "PROJECT:LowSignal";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true; // itch.io sends no Content-Encoding header.
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            AssetDatabase.SaveAssets();
        }

        static void Build(BuildTarget target, string path)
        {
            CreditsBuilder.Build();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = path,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = BuildOptions.None
            });
            var summary = report.summary;
            Debug.Log($"{target} build {summary.result}: {summary.totalSize / 1048576} MB, {summary.totalErrors} errors, " +
                $"{summary.totalWarnings} warnings, {summary.totalTime.TotalSeconds:F0} s -> {path}");
            if (summary.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw new InvalidOperationException(target + " build failed.");
            }
        }

        [MenuItem("Tools/Build/Build Boot Scene")]
        public static void BuildBootScene()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play mode before building the boot scene.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(BootScene);
            foreach (var root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
            var boot = new GameObject("Boot");
            boot.AddComponent<BootScreen>().Configure(
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/Prototype.asset"));
            new GameObject("Boot input", typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule)).transform.SetParent(boot.transform, false);
            var camera = new GameObject("Boot Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(boot.transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.065f, .075f, .08f);
            EditorSceneManager.SaveScene(scene);
            OperationsMenuBuilder.RegisterScenes();
        }
    }
}
