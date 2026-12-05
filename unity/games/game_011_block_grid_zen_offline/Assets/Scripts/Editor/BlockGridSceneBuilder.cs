using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Emperor.BlockGridZen.Editor
{
    /// <summary>
    /// Builds the self-contained BlockGridZen scene, ensures EmperorStudioCardBase.mat is in Resources/Materials
    /// so Unity never strips Emperor/UI/StudioGradientCard from IL2CPP Android builds, and configures EditorBuildSettings.
    /// </summary>
    public static class BlockGridSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/BlockGridZen.unity";

        [MenuItem("Emperor/Block Grid Zen/Build Full Game Scene")]
        public static void BuildFullGameScene()
        {
            EnsureStudioCardMaterial();

            string scenesDir = Path.GetFullPath(Path.Combine(Application.dataPath, "Scenes"));
            Directory.CreateDirectory(scenesDir);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.968f, 0.956f, 0.933f, 1f);
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            var appGo = new GameObject("BlockGridZenApp");
            appGo.AddComponent<BlockGridZenApp>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Emperor #011] Built clean scene at {ScenePath}");
        }

        public static void EnsureStudioCardMaterial()
        {
            string matDir = Path.GetFullPath(Path.Combine(Application.dataPath, "Resources", "Materials"));
            Directory.CreateDirectory(matDir);
            const string matAssetPath = "Assets/Resources/Materials/EmperorStudioCardBase.mat";

            Shader shader = Shader.Find("Emperor/UI/StudioGradientCard");
            if (shader == null)
            {
                shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/EmperorUI_StudioCard.shader");
            }

            if (shader == null)
            {
                Debug.LogError("[Emperor #011] Could not locate Emperor/UI/StudioGradientCard shader!");
                return;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matAssetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matAssetPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
