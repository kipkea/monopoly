using System;

namespace Monopoly.Shared.Config
{
    public enum CardDeckType
    {
        Chance = 0,         // เสี่ยงดวง
        CommunityChest = 1  // หีบสมบัติ
    }

    public enum CardActionType
    {
        GainMoney = 0,
        PayMoney = 1,
        MoveToTile = 2,
        MoveSteps = 3,
        GoToJail = 4,
        GetOutOfJailFree = 5,
        CollectFromAllPlayers = 6,
        PayAllPlayers = 7,
        RepairsPerHouseAndHotel = 8
    }

    [Serializable]
    public class CardConfig
    {
        public string Title;
        public string Description;
        public CardDeckType Deck;
        public CardActionType ActionType;
        public int Value;
        public int SecondaryValue; // e.g., hotel repair cost
        public int TargetTileIndex = -1;
    }
}
