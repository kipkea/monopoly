using System;
using System.Collections.Generic;
using System.IO;
using Monopoly.Shared.Config;
using UnityEngine;

namespace Monopoly.Shared.Storage
{
    public static class ConfigStorageService
    {
        private const string PrefsSharedFolderKey = "Monopoly_SharedDataPath";

        public static string GetSharedDataDirectory()
        {
            string saved = PlayerPrefs.GetString(PrefsSharedFolderKey, "");
            if (!string.IsNullOrWhiteSpace(saved) && Directory.Exists(saved))
                return saved;

            // Check sibling SharedData next to project root (Editor: <root>/MonopolyGame/Assets -> <root>/SharedData)
            string editorSibling = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "SharedData"));
            if (Directory.Exists(editorSibling))
                return editorSibling;

            // Check sibling SharedData next to built exe (<root>/Builds/MonopolyGame/MonopolyGame_Data -> <root>/SharedData)
            string buildSibling = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "SharedData"));
            if (Directory.Exists(buildSibling))
                return buildSibling;

            // If in Unity Editor and parent folder contains MonopolyGame or MonopolyAdmin, create SharedData there
            string parentDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            if (Directory.Exists(Path.Combine(parentDir, "Shared")))
            {
                Directory.CreateDirectory(editorSibling);
                Directory.CreateDirectory(Path.Combine(editorSibling, "AssetBundles"));
                return editorSibling;
            }

            // Fallback to persistentDataPath
            string fallback = Path.Combine(Application.persistentDataPath, "SharedData");
            Directory.CreateDirectory(fallback);
            Directory.CreateDirectory(Path.Combine(fallback, "AssetBundles"));
            return fallback;
        }

        public static void SetCustomSharedDataDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                PlayerPrefs.DeleteKey(PrefsSharedFolderKey);
            }
            else
            {
                Directory.CreateDirectory(path);
                Directory.CreateDirectory(Path.Combine(path, "AssetBundles"));
                PlayerPrefs.SetString(PrefsSharedFolderKey, path);
            }
            PlayerPrefs.Save();
        }

        public static string GetConfigFilePath()
        {
            return Path.Combine(GetSharedDataDirectory(), "config.json");
        }

        public static string GetAssetBundlesDirectory()
        {
            string dir = Path.Combine(GetSharedDataDirectory(), "AssetBundles");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return dir;
        }

        public static GameConfig LoadConfig()
        {
            string path = GetConfigFilePath();
            if (!File.Exists(path))
            {
                var def = DefaultThaiConfigFactory.Create();
                SaveConfig(def);
                return def;
            }

            try
            {
                string json = File.ReadAllText(path);
                return GameConfig.FromJson(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ConfigStorage] Failed to load config: {ex.Message}");
                return DefaultThaiConfigFactory.Create();
            }
        }

        public static void SaveConfig(GameConfig config)
        {
            if (config == null) return;
            string dir = GetSharedDataDirectory();
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string path = GetConfigFilePath();
            File.WriteAllText(path, config.ToJson(true));
            Debug.Log($"[ConfigStorage] Saved config to {path}");
        }

        public static List<string> ListAvailableAssetBundles()
        {
            var result = new List<string>();
            string dir = GetAssetBundlesDirectory();
            if (!Directory.Exists(dir)) return result;

            foreach (var file in Directory.GetFiles(dir))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".manifest" || ext == ".meta" || ext == ".txt" || ext == ".json")
                    continue;
                string name = Path.GetFileName(file);
                if (name.Equals("AssetBundles", StringComparison.OrdinalIgnoreCase))
                    continue;
                result.Add(name);
            }
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        public static string GetAssetBundleFullPath(string bundleFileName)
        {
            if (string.IsNullOrWhiteSpace(bundleFileName)) return "";
            if (Path.IsPathRooted(bundleFileName) && File.Exists(bundleFileName))
                return bundleFileName;
            return Path.Combine(GetAssetBundlesDirectory(), bundleFileName);
        }
    }
}
