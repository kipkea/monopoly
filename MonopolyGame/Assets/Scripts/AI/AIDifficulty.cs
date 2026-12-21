using System;

namespace Monopoly.Game.AI
{
    public enum AIDifficulty
    {
        Easy = 0,   // ง่าย
        Medium = 1, // ปานกลาง
        Hard = 2    // ยาก
    }

    public static class AIDifficultyExtensions
    {
        public static string ToThaiLabel(this AIDifficulty diff)
        {
            switch (diff)
            {
                case AIDifficulty.Easy: return "AI (ง่าย)";
                case AIDifficulty.Medium: return "AI (ปานกลาง)";
                case AIDifficulty.Hard: return "AI (ยาก)";
                default: return "AI";
            }
        }
    }
}
