using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CatchMe.EditorTools
{
    public static class SceneBuilder
    {
        const string Root = "Assets/AgentWork";
        const string SettingsDir = Root + "/Settings";
        const string ScenesDir = Root + "/Scenes";
        const string RendererPath = SettingsDir + "/CatchMeRenderer.asset";
        const string PipelinePath = SettingsDir + "/CatchMeURP.asset";
        const string ScenePath = ScenesDir + "/Game.unity";

        [MenuItem("Coin Catcher/Build Scene")]
        public static void BuildAll()
        {
            EnsureFolders();

            var renderer = EnsureRenderer();
            var pipeline = EnsurePipeline(renderer);

            GraphicsSettings.defaultRenderPipeline = pipeline;

            EnsureAlwaysIncludedShaders();
            EnsureScene();
            EnsurePlayerSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[CatchMe] Scene build complete.");
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "AgentWork");
            if (!AssetDatabase.IsValidFolder(SettingsDir)) AssetDatabase.CreateFolder(Root, "Settings");
            if (!AssetDatabase.IsValidFolder(ScenesDir)) AssetDatabase.CreateFolder(Root, "Scenes");
        }

        static UniversalRendererData EnsureRenderer()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (data != null) return data;

            data = ScriptableObject.CreateInstance<UniversalRendererData>();
            ResourceReloader.ReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath);
            AssetDatabase.CreateAsset(data, RendererPath);
            return data;
        }

        static UniversalRenderPipelineAsset EnsurePipeline(UniversalRendererData renderer)
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            EditorUtility.SetDirty(pipeline);
            return pipeline;
        }

        static void EnsureAlwaysIncludedShaders()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning("[CatchMe] GraphicsSettings.asset not loadable; skipped always-included shaders.");
                return;
            }

            var so = new SerializedObject(assets[0]);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null)
            {
                Debug.LogWarning("[CatchMe] m_AlwaysIncludedShaders not found.");
                return;
            }

            // Unity's legacy TextMesh shader is an internal DontSave asset and cannot be
            // serialized into a Player. Remove an entry created by older scene builds.
            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                var shader = list.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (shader != null && shader.name == "GUI/Text Shader")
                    list.DeleteArrayElementAtIndex(i);
            }

            var existing = new HashSet<Object>();
            for (int i = 0; i < list.arraySize; i++)
            {
                var value = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (value != null) existing.Add(value);
            }

            string[] names =
            {
                "CatchMe/Glow",
                "Sprites/Default",
                "Universal Render Pipeline/Lit",
                "UI/Default"
            };

            foreach (var name in names)
            {
                var shader = Shader.Find(name);
                if (shader == null)
                {
                    Debug.LogWarning("[CatchMe] Shader not found: " + name);
                    continue;
                }

                if (existing.Contains(shader)) continue;

                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                existing.Add(shader);
            }

            so.ApplyModifiedProperties();
        }

        static void EnsureScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var go = new GameObject("Bootstrap");
            go.AddComponent<Bootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            Debug.Log("[CatchMe] Saved scene: " + ScenePath);
        }

        static void EnsurePlayerSettings()
        {
            PlayerSettings.companyName = "OpenCode";
            PlayerSettings.productName = "Coin Catcher";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.opencode.catchme");
        }
    }
}
