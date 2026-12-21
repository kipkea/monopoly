using System;
using System.Collections.Generic;
using System.IO;
using Monopoly.Shared.Config;
using Monopoly.Shared.Models;
using UnityEngine;

namespace Monopoly.Shared.Storage
{
    public static class AssetBundleModelLoader
    {
        private static readonly Dictionary<string, AssetBundle> LoadedBundles = new Dictionary<string, AssetBundle>(StringComparer.OrdinalIgnoreCase);

        public static AssetBundle GetOrLoadBundle(string bundleFileName)
        {
            if (string.IsNullOrWhiteSpace(bundleFileName)) return null;

            string fullPath = ConfigStorageService.GetAssetBundleFullPath(bundleFileName);
            if (!File.Exists(fullPath))
            {
                Debug.LogWarning($"[AssetBundleModelLoader] Bundle file not found: {fullPath}");
                return null;
            }

            if (LoadedBundles.TryGetValue(fullPath, out var existing) && existing != null)
                return existing;

            try
            {
                var bundle = AssetBundle.LoadFromFile(fullPath);
                if (bundle != null)
                {
                    LoadedBundles[fullPath] = bundle;
                }
                return bundle;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AssetBundleModelLoader] Error loading bundle '{fullPath}': {ex.Message}");
                return null;
            }
        }

        public static string[] ListAssetNamesInBundle(string bundleFileName)
        {
            var bundle = GetOrLoadBundle(bundleFileName);
            if (bundle == null) return Array.Empty<string>();
            return bundle.GetAllAssetNames();
        }

        public static GameObject InstantiateModel(GameConfig config, string objectKey, Transform parent, Color accentColor)
        {
            var overrideCfg = config?.GetModelOverride(objectKey);
            if (overrideCfg != null && overrideCfg.HasBundleAssigned)
            {
                var bundle = GetOrLoadBundle(overrideCfg.BundleFileName);
                if (bundle != null)
                {
                    GameObject prefab = bundle.LoadAsset<GameObject>(overrideCfg.AssetName);
                    if (prefab != null)
                    {
                        var instance = UnityEngine.Object.Instantiate(prefab, parent);
                        instance.name = $"Custom_{objectKey}";
                        instance.transform.localPosition = overrideCfg.PositionOffset;
                        instance.transform.localRotation = Quaternion.Euler(overrideCfg.RotationEuler);
                        instance.transform.localScale = overrideCfg.Scale == Vector3.zero ? Vector3.one : overrideCfg.Scale;
                        return instance;
                    }
                    else
                    {
                        Debug.LogWarning($"[AssetBundleModelLoader] Asset '{overrideCfg.AssetName}' not found in bundle '{overrideCfg.BundleFileName}'. Falling back to procedural model.");
                    }
                }
            }

            var fallback = ProceduralModelFactory.CreateDefaultModel(objectKey, parent, accentColor);
            if (overrideCfg != null)
            {
                fallback.transform.localPosition += overrideCfg.PositionOffset;
                fallback.transform.localRotation *= Quaternion.Euler(overrideCfg.RotationEuler);
                if (overrideCfg.Scale != Vector3.zero)
                    fallback.transform.localScale = Vector3.Scale(fallback.transform.localScale, overrideCfg.Scale);
            }
            return fallback;
        }

        public static void UnloadAll(bool unloadAllLoadedObjects = false)
        {
            foreach (var kvp in LoadedBundles)
            {
                if (kvp.Value != null)
                    kvp.Value.Unload(unloadAllLoadedObjects);
            }
            LoadedBundles.Clear();
        }
    }
}
