using System;
using Monopoly.Game.AI;
using UnityEngine;

namespace Monopoly.Game.Core
{
    [Serializable]
    public class PlayerState
    {
        public int PlayerId;
        public string Name;
        public bool IsActive = true;
        public bool IsAI;
        public AIDifficulty Difficulty = AIDifficulty.Medium;
        public ulong OwnerClientId;
        public int Money;
        public int TileIndex;
        public bool InJail;
        public int JailTurns;
        public int GetOutOfJailCards;
        public bool IsBankrupt;
        public int ConsecutiveDoubles;

        public static readonly Color[] PlayerColors =
        {
            new Color(0.90f, 0.24f, 0.24f), // Red
            new Color(0.20f, 0.56f, 0.94f), // Blue
            new Color(0.18f, 0.76f, 0.36f), // Green
            new Color(0.95f, 0.72f, 0.14f)  // Gold
        };

        public Color GetColor() => PlayerColors[Mathf.Clamp(PlayerId, 0, PlayerColors.Length - 1)];
    }

    [Serializable]
    public class PropertyState
    {
        public int TileIndex;
        public int OwnerId = -1;
        public int HouseCount; // 0..4 houses, 5 = Hotel
        public bool IsMortgaged;
    }

    public enum TurnPhase
    {
        Lobby = 0,
        WaitingToRoll = 1,
        RollingAndMoving = 2,
        ActionPhase = 3,
        GameOver = 4
    }

    [Serializable]
    public class GameSnapshot
    {
        public TurnPhase Phase;
        public int CurrentPlayerId;
        public int TurnNumber;
        public int LastDice1;
        public int LastDice2;
        public bool CanRollAgain;
        public int FreeParkingPot;
        public int WinnerPlayerId = -1;
        public string LastCardTitle = "";
        public string LastCardDescription = "";
        public int LastCardNonce;
        public PlayerState[] Players = new PlayerState[4];
        public PropertyState[] Properties = new PropertyState[40];
        public string[] RecentLogs = Array.Empty<string>();
    }
}
