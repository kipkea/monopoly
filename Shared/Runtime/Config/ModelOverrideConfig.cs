using System;
using UnityEngine;

namespace Monopoly.Shared.Config
{
    /// <summary>
    /// Standard keys for replaceable 3D objects in MonopolyGame and MonopolyAdmin.
    /// Admin can also add per-tile keys like "Tile_39" for landmark models.
    /// </summary>
    public static class StandardModelKeys
    {
        public const string BoardBase = "BoardBase";
        public const string BoardCenterpiece = "BoardCenterpiece";
        public const string TokenPlayer0 = "Token_Player0";
        public const string TokenPlayer1 = "Token_Player1";
        public const string TokenPlayer2 = "Token_Player2";
        public const string TokenPlayer3 = "Token_Player3";
        public const string House = "House";
        public const string Hotel = "Hotel";
        public const string Dice = "Dice";
        public const string TileStandard = "TileStandard";
        public const string TileCorner = "TileCorner";

        public static readonly string[] AllStandardKeys =
        {
            BoardBase,
            BoardCenterpiece,
            TokenPlayer0,
            TokenPlayer1,
            TokenPlayer2,
            TokenPlayer3,
            House,
            Hotel,
            Dice,
            TileStandard,
            TileCorner
        };

        public static string GetDisplayName(string key)
        {
            switch (key)
            {
                case BoardBase: return "ฐานกระดาน (Board Base)";
                case BoardCenterpiece: return "โมเดลกลางกระดาน (Centerpiece)";
                case TokenPlayer0: return "ตัวเดินผู้เล่น 1 (Token P1)";
                case TokenPlayer1: return "ตัวเดินผู้เล่น 2 (Token P2)";
                case TokenPlayer2: return "ตัวเดินผู้เล่น 3 (Token P3)";
                case TokenPlayer3: return "ตัวเดินผู้เล่น 4 (Token P4)";
                case House: return "บ้าน (House)";
                case Hotel: return "โรงแรม (Hotel)";
                case Dice: return "ลูกเต๋า (Dice)";
                case TileStandard: return "ช่องเมืองปกติ (Standard Tile)";
                case TileCorner: return "ช่องมุมกระดาน (Corner Tile)";
                default: return key;
            }
        }
    }

    [Serializable]
    public class ModelOverrideConfig
    {
        public string ObjectKey;
        public string BundleFileName; // Relative to SharedData/AssetBundles (e.g. "custom_tokens.bundle")
        public string AssetName;      // Prefab or Mesh name inside the AssetBundle
        public Vector3 Scale = Vector3.one;
        public Vector3 PositionOffset = Vector3.zero;
        public Vector3 RotationEuler = Vector3.zero;

        public bool HasBundleAssigned =>
            !string.IsNullOrWhiteSpace(BundleFileName) && !string.IsNullOrWhiteSpace(AssetName);
    }
}
