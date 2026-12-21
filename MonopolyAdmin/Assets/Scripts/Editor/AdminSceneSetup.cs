using System.IO;
using Monopoly.Admin;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Monopoly.Admin.Editor
{
    public static class AdminSceneSetup
    {
        [MenuItem("Tools/Monopoly/Setup Admin Scene")]
        public static void CreateAndRegisterAdminScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var bootstrapGo = new GameObject("AdminBootstrap");
            bootstrapGo.AddComponent<AdminBootstrap>();

            string scenesDir = "Assets/Scenes";
            if (!Directory.Exists(scenesDir)) Directory.CreateDirectory(scenesDir);
            string scenePath = Path.Combine(scenesDir, "AdminScene.unity");

            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };

            AssetDatabase.SaveAssets();
            Debug.Log($"[MonopolyAdmin] Created and registered {scenePath}");
        }
    }
}
