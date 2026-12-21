using System.Collections.Generic;
using Monopoly.Game.Core;
using Monopoly.Shared.Config;
using UnityEngine;

namespace Monopoly.Game.AI
{
    public class MonopolyAIController
    {
        private readonly GameConfig _config;

        public MonopolyAIController(GameConfig config)
        {
            _config = config;
        }

        public bool ShouldPayJailFine(PlayerState ai, GameSnapshot state)
        {
            if (!ai.InJail) return false;
            int fine = _config.Rules.JailFine;
            if (ai.Money < fine + 200) return false;

            switch (ai.Difficulty)
            {
                case AIDifficulty.Easy:
                    return Random.value < 0.35f;

                case AIDifficulty.Medium:
                    return ai.Money > fine + 1500 && ai.JailTurns >= 1;

                case AIDifficulty.Hard:
                    // Early game: leave jail quickly to buy unowned properties.
                    // Late game: stay in jail to dodge high opponent rents!
                    int unownedCount = CountUnownedBuyableTiles(state);
                    if (unownedCount >= 10) return ai.Money >= fine + 1000;
                    int opponentThreat = EstimateBoardThreat(ai.PlayerId, state);
                    return opponentThreat < 1200 && ai.Money >= fine + 2000;
            }
            return false;
        }

        public bool ShouldUseJailCard(PlayerState ai, GameSnapshot state)
        {
            if (!ai.InJail || ai.GetOutOfJailCards <= 0) return false;
            if (ai.Difficulty == AIDifficulty.Hard)
            {
                int unownedCount = CountUnownedBuyableTiles(state);
                return unownedCount >= 8 || ai.JailTurns >= _config.Rules.MaxJailTurns - 1;
            }
            return true;
        }

        public bool ShouldBuyProperty(PlayerState ai, TileConfig tile, GameSnapshot state)
        {
            if (ai.Money < tile.Price) return false;
            int remaining = ai.Money - tile.Price;

            switch (ai.Difficulty)
            {
                case AIDifficulty.Easy:
                    return remaining >= 500 && Random.value < 0.65f;

                case AIDifficulty.Medium:
                    if (WouldCompleteMonopoly(ai.PlayerId, tile, state))
                        return remaining >= 300;
                    return remaining >= 1200;

                case AIDifficulty.Hard:
                    if (WouldCompleteMonopoly(ai.PlayerId, tile, state))
                        return remaining >= 100;
                    if (WouldBlockOpponentMonopoly(ai.PlayerId, tile, state))
                        return remaining >= 250;
                    // High value groups: Orange, Red, Yellow, LightBlue, Transport
                    bool primeGroup = tile.ColorGroup == ColorGroup.Orange ||
                                      tile.ColorGroup == ColorGroup.Red ||
                                      tile.ColorGroup == ColorGroup.Yellow ||
                                      tile.ColorGroup == ColorGroup.LightBlue ||
                                      tile.ColorGroup == ColorGroup.Transport;
                    int reserve = primeGroup ? 600 : 1200;
                    return remaining >= reserve;
            }
            return false;
        }

        public int ChooseTileToBuildHouse(PlayerState ai, GameSnapshot state, MonopolyGameManager gm)
        {
            var candidates = new List<int>();
            for (int i = 0; i < 40; i++)
            {
                if (gm.CanBuildHouse(ai.PlayerId, i))
                    candidates.Add(i);
            }
            if (candidates.Count == 0) return -1;

            switch (ai.Difficulty)
            {
                case AIDifficulty.Easy:
                    if (Random.value > 0.30f) return -1;
                    int easyPick = candidates[Random.Range(0, candidates.Count)];
                    return ai.Money >= _config.Tiles[easyPick].HouseCost * 3 ? easyPick : -1;

                case AIDifficulty.Medium:
                    int bestMed = -1;
                    int bestMedPrice = -1;
                    foreach (int idx in candidates)
                    {
                        var t = _config.Tiles[idx];
                        if (ai.Money - t.HouseCost < 2000) continue;
                        if (state.Properties[idx].HouseCount < 3 && t.Price > bestMedPrice)
                        {
                            bestMedPrice = t.Price;
                            bestMed = idx;
                        }
                    }
                    return bestMed;

                case AIDifficulty.Hard:
                    // Pick highest Rent-Gain-Per-Baht (3-house ROI sweet spot) while keeping safety reserve
                    int safetyReserve = Mathf.Max(1200, EstimateBoardThreat(ai.PlayerId, state) / 2);
                    int bestHard = -1;
                    float bestScore = -1f;

                    foreach (int idx in candidates)
                    {
                        var t = _config.Tiles[idx];
                        if (ai.Money - t.HouseCost < safetyReserve) continue;

                        int curHouses = state.Properties[idx].HouseCount;
                        int curRent = t.Rents[Mathf.Clamp(curHouses, 0, 5)];
                        int nextRent = t.Rents[Mathf.Clamp(curHouses + 1, 0, 5)];
                        float roi = (nextRent - curRent) / Mathf.Max(1f, (float)t.HouseCost);

                        // Bonus for hitting 3 houses (highest ROI inflection in Monopoly)
                        if (curHouses == 2) roi *= 1.35f;
                        // Bonus for high-traffic orange/red/yellow groups
                        if (t.ColorGroup == ColorGroup.Orange || t.ColorGroup == ColorGroup.Red || t.ColorGroup == ColorGroup.Yellow)
                            roi *= 1.2f;

                        if (roi > bestScore)
                        {
                            bestScore = roi;
                            bestHard = idx;
                        }
                    }
                    return bestHard;
            }
            return -1;
        }

        public int ChooseTileToUnmortgage(PlayerState ai, GameSnapshot state, MonopolyGameManager gm)
        {
            if (ai.Difficulty == AIDifficulty.Easy) return -1;

            int reserve = ai.Difficulty == AIDifficulty.Hard ? 1500 : 2500;
            int bestTile = -1;
            int bestValue = -1;

            for (int i = 0; i < 40; i++)
            {
                if (!gm.CanUnmortgage(ai.PlayerId, i)) continue;
                int cost = gm.GetUnmortgageCost(i);
                if (ai.Money - cost < reserve) continue;

                int score = _config.Tiles[i].Price;
                if (gm.HasFullColorMonopoly(ai.PlayerId, _config.Tiles[i].ColorGroup))
                    score *= 3;

                if (score > bestValue)
                {
                    bestValue = score;
                    bestTile = i;
                }
            }
            return bestTile;
        }

        public int ChooseTileToMortgageForDebt(PlayerState ai, GameSnapshot state, MonopolyGameManager gm)
        {
            int bestTile = -1;
            int lowestKeepScore = int.MaxValue;

            for (int i = 0; i < 40; i++)
            {
                if (!gm.CanMortgage(ai.PlayerId, i)) continue;
                var t = _config.Tiles[i];
                int keepScore = t.Price;
                if (ai.Difficulty == AIDifficulty.Hard && gm.HasFullColorMonopoly(ai.PlayerId, t.ColorGroup))
                    keepScore *= 4;

                if (keepScore < lowestKeepScore)
                {
                    lowestKeepScore = keepScore;
                    bestTile = i;
                }
            }
            return bestTile;
        }

        private bool WouldCompleteMonopoly(int playerId, TileConfig tile, GameSnapshot state)
        {
            if (tile.Type != TileType.Property) return false;
            int total = 0, owned = 0;
            for (int i = 0; i < 40; i++)
            {
                if (_config.Tiles[i].ColorGroup == tile.ColorGroup)
                {
                    total++;
                    if (state.Properties[i].OwnerId == playerId) owned++;
                }
            }
            return total > 0 && owned == total - 1;
        }

        private bool WouldBlockOpponentMonopoly(int playerId, TileConfig tile, GameSnapshot state)
        {
            if (tile.Type != TileType.Property) return false;
            int total = 0;
            var counts = new Dictionary<int, int>();
            for (int i = 0; i < 40; i++)
            {
                if (_config.Tiles[i].ColorGroup == tile.ColorGroup)
                {
                    total++;
                    int owner = state.Properties[i].OwnerId;
                    if (owner >= 0 && owner != playerId)
                    {
                        counts[owner] = counts.ContainsKey(owner) ? counts[owner] + 1 : 1;
                    }
                }
            }
            foreach (var kv in counts)
            {
                if (kv.Value >= total - 1) return true;
            }
            return false;
        }

        private int CountUnownedBuyableTiles(GameSnapshot state)
        {
            int count = 0;
            for (int i = 0; i < 40; i++)
            {
                var t = _config.Tiles[i];
                if ((t.Type == TileType.Property || t.Type == TileType.Transport || t.Type == TileType.Utility)
                    && state.Properties[i].OwnerId == -1)
                {
                    count++;
                }
            }
            return count;
        }

        private int EstimateBoardThreat(int playerId, GameSnapshot state)
        {
            int totalThreat = 0;
            for (int i = 0; i < 40; i++)
            {
                var prop = state.Properties[i];
                if (prop.OwnerId >= 0 && prop.OwnerId != playerId && !prop.IsMortgaged)
                {
                    var t = _config.Tiles[i];
                    if (t.Type == TileType.Property)
                        totalThreat += t.Rents[Mathf.Clamp(prop.HouseCount, 0, 5)];
                }
            }
            return totalThreat / 4;
        }
    }
}
