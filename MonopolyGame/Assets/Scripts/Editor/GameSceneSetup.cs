using System.IO;
using Monopoly.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Monopoly.Game.Editor
{
    public static class GameSceneSetup
    {
        [MenuItem("Tools/Monopoly/Setup Game MainScene")]
        public static void CreateAndRegisterMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var bootstrapGo = new GameObject("GameBootstrap");
            bootstrapGo.AddComponent<GameBootstrap>();

            string scenesDir = "Assets/Scenes";
            if (!Directory.Exists(scenesDir)) Directory.CreateDirectory(scenesDir);
            string scenePath = Path.Combine(scenesDir, "MainScene.unity");

            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };

            AssetDatabase.SaveAssets();
            Debug.Log($"[MonopolyGame] Created and registered {scenePath}");
        }
    }
}
