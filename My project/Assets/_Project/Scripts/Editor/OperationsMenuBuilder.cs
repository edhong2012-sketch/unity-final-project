using System;
using System.Linq;
using LowSignal.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace LowSignal.Editor
{
    public static class OperationsMenuBuilder
    {
        [MenuItem("Tools/Operations/Build Title")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play mode before building the title.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = SceneManager.GetActiveScene().path == OperationsMenu.MenuScene
                ? SceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(OperationsMenu.MenuScene);
            var existing = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Operations desk");
            if (existing) UnityEngine.Object.DestroyImmediate(existing);
            var root = new GameObject("Operations desk");
            var controller = root.AddComponent<OperationsMenu>();
            controller.Configure(
                AssetDatabase.LoadAssetAtPath<GameBalance>("Assets/_Project/Data/GameBalance.asset"),
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/Prototype.asset"),
                AssetDatabase.LoadAssetAtPath<Texture>("Assets/_Project/Art/Textures/OperationsBackdrop.jpg"));
            new GameObject("Menu input", typeof(EventSystem), typeof(InputSystemUIInputModule))
                .transform.SetParent(root.transform, false);
            var camera = new GameObject("Menu Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.065f, .075f, .08f);

            EditorSceneManager.SaveScene(scene);
            RegisterScenes();
        }

        internal static void RegisterScenes()
        {
            // Unity 6 keeps a global scene list (ProjectSettings/EditorBuildSettings.asset) and a
            // per-profile list. Write both so the tracked list and the active profile agree.
            EditorBuildSettings.globalScenes = Ordered(EditorBuildSettings.globalScenes);
            EditorBuildSettings.scenes = Ordered(EditorBuildSettings.scenes);
            AssetDatabase.SaveAssets();
        }

        static EditorBuildSettingsScene[] Ordered(EditorBuildSettingsScene[] current) => new[]
            {
                new EditorBuildSettingsScene(OperationsMenu.MenuScene, true),
                new EditorBuildSettingsScene(OperationsMenu.HospitalScene, true)
            }.Concat(current.Where(scene =>
                scene.path != OperationsMenu.MenuScene && scene.path != OperationsMenu.HospitalScene)).ToArray();
    }
}
