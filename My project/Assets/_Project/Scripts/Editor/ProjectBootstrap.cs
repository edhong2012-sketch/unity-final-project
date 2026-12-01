using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LowSignal.Editor
{
    // Creates only missing scenes. Re-running never replaces the combat sandbox or scene work.
    public static class ProjectBootstrap
    {
        const string Root = "Assets/_Project/";
        const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
        static readonly string[] Scenes = { "Boot", "MainMenu", "Hospital", "Sandbox_Combat", "Sandbox_AI" };
        static readonly string[] Presets = { "Web_Low", "Web_Medium", "Mac_High" };

        [MenuItem("Tools/Project/Bootstrap Foundation")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before bootstrapping.");
            foreach (var name in new[] {
                "Art/Models", "Art/Materials", "Art/Textures", "Art/Animations", "Art/VFX",
                "Audio/SFX", "Audio/Ambience", "Audio/Music", "Audio/Voice", "Data/Items",
                "Data/Weapons", "Data/Parts", "Data/Ammo", "Data/Armor", "Data/Medical",
                "Data/Grenades", "Data/LootTables", "Data/Archetypes", "Data/Missions",
                "Data/Survival", "Data/Balance", "Data/Levels", "Input", "Rendering", "Scenes",
                "Prefabs/Characters", "Prefabs/Weapons", "Prefabs/Items", "Prefabs/Environment",
                "Prefabs/UI", "Prefabs/Systems", "Tests/PlayMode" })
                Directory.CreateDirectory(Root + name);
            AssetDatabase.Refresh();
            CreateScenes();
            CreateControls();
            CreateRendering();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            UnityEditor.VersionControlSettings.mode = "Visible Meta Files";
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            player.FindProperty("activeInputHandler").intValue = 1;
            player.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Validate();
        }

        static void CreateScenes()
        {
            var active = SceneManager.GetActiveScene();
            foreach (var name in Scenes)
            {
                var path = Root + "Scenes/" + name + ".unity";
                if (File.Exists(path)) continue;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SaveScene(scene, path);
                EditorSceneManager.CloseScene(scene, true);
            }
            if (active.IsValid()) SceneManager.SetActiveScene(active);
            // Boot and menu remain placeholders until their runtime tasks land.
            // Leave the existing build scene list alone until T02 adds a working build flow.
        }

        static void CreateControls()
        {
            var path = Root + "Input/GameControls.inputactions";
            if (File.Exists(path)) return;
            var controls = ScriptableObject.CreateInstance<InputActionAsset>();
            controls.name = "GameControls";
            var map = controls.AddActionMap("Player");
            var move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            map.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
            Add(map, "Fire", "<Mouse>/leftButton");
            Add(map, "Aim", "<Mouse>/rightButton");
            Add(map, "Sprint", "<Keyboard>/leftShift").AddBinding("<Keyboard>/rightShift");
            Add(map, "Crouch", "<Keyboard>/c");
            Add(map, "ProneDive", "<Keyboard>/z");
            Add(map, "LeanLeft", "<Keyboard>/q");
            Add(map, "LeanRight", "<Keyboard>/e");
            // The runtime router resolves tap versus hold from the same physical key.
            Add(map, "Reload", "<Keyboard>/r", "tap(duration=0.5)");
            Add(map, "MagazineCheck", "<Keyboard>/r", "hold(duration=0.5)");
            Add(map, "CycleFireMode", "<Keyboard>/x");
            Add(map, "TacticalDevice", "<Keyboard>/t");
            Add(map, "Primary", "<Keyboard>/1");
            Add(map, "Sidearm", "<Keyboard>/2");
            Add(map, "Grenade", "<Keyboard>/3");
            Add(map, "Scanner", "<Keyboard>/4");
            Add(map, "QuickHeal", "<Keyboard>/h");
            Add(map, "Interact", "<Keyboard>/f");
            Add(map, "Inventory", "<Keyboard>/tab");
            Add(map, "CommandWheel", "<Keyboard>/g");
            Add(map, "CycleOrderTarget", "<Keyboard>/b");
            Add(map, "Pause", "<Keyboard>/escape");
            File.WriteAllText(path, controls.ToJson());
            UnityEngine.Object.DestroyImmediate(controls);
            AssetDatabase.ImportAsset(path);
        }

        static InputAction Add(InputActionMap map, string name, string binding, string interactions = null)
            => map.AddAction(name, InputActionType.Button, binding, interactions);

        static void CreateRendering()
        {
            var pipelines = new UniversalRenderPipelineAsset[Presets.Length];
            for (int i = 0; i < Presets.Length; i++)
            {
                var rendererPath = Root + "Rendering/" + Presets[i] + "_Renderer.asset";
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (!renderer)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                }
                var rendererSettings = new SerializedObject(renderer);
                rendererSettings.FindProperty("m_RenderingMode").intValue = 0; // Forward, not Forward+.
                rendererSettings.ApplyModifiedPropertiesWithoutUndo();
                // Without post-process data URP skips the pain, shock and gas volume effects.
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
                AddVhs(renderer);
                EditorUtility.SetDirty(renderer);
                var pipelinePath = Root + "Rendering/" + Presets[i] + ".asset";
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
                if (!pipeline)
                {
                    pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                    AssetDatabase.CreateAsset(pipeline, pipelinePath);
                }
                var settings = new SerializedObject(pipeline);
                var renderers = settings.FindProperty("m_RendererDataList");
                renderers.arraySize = 1;
                renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                settings.FindProperty("m_DefaultRendererIndex").intValue = 0;
                settings.FindProperty("m_MainLightShadowsSupported").boolValue = false;
                settings.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
                pipeline.maxAdditionalLightsCount = i == 2 ? 8 : 4;
                pipeline.additionalLightsShadowmapResolution = i == 2 ? 2048 : 1024;
                pipeline.shadowDistance = i == 2 ? 50 : 30;
                pipeline.msaaSampleCount = i == 0 ? 1 : i == 1 ? 2 : 4;
                pipeline.supportsHDR = i == 2;
                pipeline.renderScale = 1;
                EditorUtility.SetDirty(pipeline);
                pipelines[i] = pipeline;
            }
            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = quality.FindProperty("m_QualitySettings");
            levels.arraySize = Presets.Length;
            for (int i = 0; i < Presets.Length; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = Presets[i];
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipelines[i];
                level.FindPropertyRelative("excludedTargetPlatforms").arraySize = 0;
            }
            var defaults = quality.FindProperty("m_PerPlatformDefaultQuality");
            defaults.ClearArray();
            defaults.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                var item = defaults.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("first").stringValue = i == 0 ? "WebGL" : "Standalone";
                item.FindPropertyRelative("second").intValue = i == 0 ? 0 : 2;
            }
            quality.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = pipelines[0];
            QualitySettings.SetQualityLevel(2, true);
        }

        const string VhsMaterialPath = Root + "Rendering/Vhs.mat";

        static Material VhsMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(VhsMaterialPath);
            if (material) return material;
            material = new Material(Shader.Find("LowSignal/VHS"));
            AssetDatabase.CreateAsset(material, VhsMaterialPath);
            return material;
        }

        [MenuItem("Tools/Project/Add VHS Filter")]
        public static void AddVhsToAllRenderers()
        {
            foreach (var preset in Presets)
                AddVhs(AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Root + "Rendering/" + preset + "_Renderer.asset"));
            AssetDatabase.SaveAssets();
        }

        static void AddVhs(UniversalRendererData renderer)
        {
            var feature = renderer.rendererFeatures.OfType<VhsFeature>().FirstOrDefault();
            if (!feature)
            {
                feature = ScriptableObject.CreateInstance<VhsFeature>();
                feature.name = "VHS";
                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);
                var serialized = new SerializedObject(renderer);
                var map = serialized.FindProperty("m_RendererFeatureMap");
                map.arraySize = renderer.rendererFeatures.Count;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            feature.material = VhsMaterial();
            feature.SetActive(true);
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
        }

        [MenuItem("Tools/Project/Validate Foundation")]
        public static void Validate()
        {
            foreach (var name in Scenes)
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Root + "Scenes/" + name + ".unity"))
                    throw new InvalidOperationException("Missing scene: " + name);
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "Input/GameControls.inputactions");
            if (!controls || controls.FindActionMap("Player", true).actions.Count != 23)
                throw new InvalidOperationException("GameControls actions missing.");
            foreach (var binding in controls.bindings)
                if (binding.path.IndexOf("ctrl", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    System.Text.RegularExpressions.Regex.IsMatch(binding.path, @"<Keyboard>/f\d+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    throw new InvalidOperationException("Browser-reserved binding: " + binding.path);
            for (int i = 0; i < Presets.Length; i++)
            {
                if (QualitySettings.names[i] != Presets[i]) throw new InvalidOperationException("Quality preset missing.");
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root + "Rendering/" + Presets[i] + ".asset");
                if (!pipeline || pipeline.maxAdditionalLightsCount != (i == 2 ? 8 : 4))
                    throw new InvalidOperationException("Invalid rendering preset: " + Presets[i]);
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Root + "Rendering/" + Presets[i] + "_Renderer.asset");
                if (!renderer || new SerializedObject(renderer).FindProperty("m_RenderingMode").intValue != 0 ||
                    renderer.rendererFeatures.Count != 1 || renderer.rendererFeatures[0] is not VhsFeature { material: not null })
                    throw new InvalidOperationException("Expected Forward renderer with only the VHS feature: " + Presets[i]);
                if (!renderer.postProcessData)
                    throw new InvalidOperationException("Post-processing disabled on renderer: " + Presets[i]);
                if (pipeline.supportsMainLightShadows || !pipeline.supportsAdditionalLightShadows ||
                    (i < 2 && pipeline.additionalLightsShadowmapResolution != 1024))
                    throw new InvalidOperationException("Invalid shadow settings: " + Presets[i]);
            }
            foreach (var id in new[] { "com.unity.inputsystem", "com.unity.ai.navigation", "com.unity.probuilder",
                "com.unity.test-framework", "com.unity.nuget.newtonsoft-json", "com.unity.pipeline", "com.unity.render-pipelines.universal" })
                if (!UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Any(p => p.name == id))
                    throw new InvalidOperationException("Missing foundation package: " + id);
            Debug.Log("Foundation assets and packages validated. Standalone build verification belongs to T02.");
        }
    }
}
