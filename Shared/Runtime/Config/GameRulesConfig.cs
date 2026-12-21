using System;

namespace Monopoly.Shared.Config
{
    [Serializable]
    public class GameRulesConfig
    {
        public string CurrencySymbol = "฿";
        public int StartingMoney = 15000;
        public int PassGoReward = 2000;
        public int LandOnGoBonus = 4000;
        public int JailFine = 500;
        public int MaxJailTurns = 3;
        public int MaxConsecutiveDoubles = 3;
        public int MaxHousesPerProperty = 4;
        public float MonopolyRentMultiplier = 2.0f;
        public float MortgageRate = 0.5f;
        public float UnmortgageInterestRate = 0.1f;
        public bool CollectTaxInFreeParking = true;
        public bool AllowBuildWithoutFullMonopoly = false;
        public bool AllowAuctionOnSkip = false;
        public int MaxTurnsLimit = 0; // 0 = unlimited until 1 player remains
        public float TurnTimeLimitSeconds = 0f; // 0 = no limit
    }
}
