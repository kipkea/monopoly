using System;
using UnityEngine;

namespace Monopoly.Shared.Config
{
    public enum TileType
    {
        Go = 0,
        Property = 1,
        CommunityChest = 2, // หีบสมบัติ
        Tax = 3,            // ภาษี
        Transport = 4,      // สถานีรถไฟ / สนามบิน / ท่าเรือ
        Chance = 5,         // เสี่ยงดวง
        Jail = 6,           // คุก / เยี่ยมคุก
        Utility = 7,        // การไฟฟ้า / การประปา
        FreeParking = 8,    // จอดรถฟรี
        GoToJail = 9        // ไปเข้าคุก
    }

    public enum ColorGroup
    {
        None = 0,
        Brown = 1,
        LightBlue = 2,
        Pink = 3,
        Orange = 4,
        Red = 5,
        Yellow = 6,
        Green = 7,
        DarkBlue = 8,
        Transport = 9,
        Utility = 10
    }

    [Serializable]
    public class TileConfig
    {
        public int Index;
        public string Name;
        public TileType Type;
        public ColorGroup ColorGroup;
        public int Price;
        public int HouseCost;
        public int MortgageValue;
        // Rents[0]=Base, [1]=1 House, [2]=2 Houses, [3]=3 Houses, [4]=4 Houses, [5]=Hotel
        public int[] Rents = new int[6];
        public int TaxAmount;
        public string CustomColorHex = "";
        public string CustomModelKey = ""; // Optional per-tile 3D landmark model key

        public Color GetGroupColor()
        {
            if (!string.IsNullOrEmpty(CustomColorHex) && ColorUtility.TryParseHtmlString(CustomColorHex, out Color parsed))
                return parsed;

            switch (ColorGroup)
            {
                case ColorGroup.Brown: return new Color(0.55f, 0.27f, 0.07f);
                case ColorGroup.LightBlue: return new Color(0.45f, 0.78f, 0.96f);
                case ColorGroup.Pink: return new Color(0.88f, 0.28f, 0.58f);
                case ColorGroup.Orange: return new Color(0.96f, 0.55f, 0.12f);
                case ColorGroup.Red: return new Color(0.86f, 0.16f, 0.18f);
                case ColorGroup.Yellow: return new Color(0.95f, 0.82f, 0.12f);
                case ColorGroup.Green: return new Color(0.14f, 0.62f, 0.28f);
                case ColorGroup.DarkBlue: return new Color(0.10f, 0.24f, 0.65f);
                case ColorGroup.Transport: return new Color(0.25f, 0.28f, 0.34f);
                case ColorGroup.Utility: return new Color(0.42f, 0.56f, 0.58f);
                default: return new Color(0.85f, 0.85f, 0.80f);
            }
        }
    }
}
