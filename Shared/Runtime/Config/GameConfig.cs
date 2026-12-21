using System;
using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Shared.Config
{
    [Serializable]
    public class GameConfig
    {
        public string ConfigVersion = "1.0.0";
        public string GameTitle = "เกมเศรษฐี ประเทศไทย (Thai Monopoly 3D)";
        public GameRulesConfig Rules = new GameRulesConfig();
        public List<TileConfig> Tiles = new List<TileConfig>();
        public List<CardConfig> ChanceCards = new List<CardConfig>();
        public List<CardConfig> CommunityChestCards = new List<CardConfig>();
        public List<ModelOverrideConfig> ModelOverrides = new List<ModelOverrideConfig>();

        public ModelOverrideConfig GetModelOverride(string objectKey)
        {
            if (ModelOverrides == null || string.IsNullOrEmpty(objectKey)) return null;
            for (int i = 0; i < ModelOverrides.Count; i++)
            {
                if (ModelOverrides[i] != null && ModelOverrides[i].ObjectKey == objectKey)
                    return ModelOverrides[i];
            }
            return null;
        }

        public ModelOverrideConfig GetOrCreateModelOverride(string objectKey)
        {
            var existing = GetModelOverride(objectKey);
            if (existing != null) return existing;

            var created = new ModelOverrideConfig
            {
                ObjectKey = objectKey,
                BundleFileName = "",
                AssetName = "",
                Scale = Vector3.one,
                PositionOffset = Vector3.zero,
                RotationEuler = Vector3.zero
            };
            ModelOverrides.Add(created);
            return created;
        }

        public string ToJson(bool prettyPrint = true)
        {
            return JsonUtility.ToJson(this, prettyPrint);
        }

        public static GameConfig FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return DefaultThaiConfigFactory.Create();
            try
            {
                var cfg = JsonUtility.FromJson<GameConfig>(json);
                if (cfg == null || cfg.Tiles == null || cfg.Tiles.Count != 40)
                    return DefaultThaiConfigFactory.Create();
                if (cfg.Rules == null) cfg.Rules = new GameRulesConfig();
                if (cfg.ModelOverrides == null) cfg.ModelOverrides = new List<ModelOverrideConfig>();
                return cfg;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameConfig] Failed to parse JSON, using default Thai config: {ex.Message}");
                return DefaultThaiConfigFactory.Create();
            }
        }
    }
}
