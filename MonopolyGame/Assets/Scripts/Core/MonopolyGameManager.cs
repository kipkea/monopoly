using System;
using System.Collections;
using System.Collections.Generic;
using Monopoly.Game.AI;
using Monopoly.Game.Board;
using Monopoly.Game.Network;
using Monopoly.Shared.Config;
using Monopoly.Shared.Storage;
using UnityEngine;

namespace Monopoly.Game.Core
{
    public class MonopolyGameManager : MonoBehaviour
    {
        public static MonopolyGameManager Instance { get; private set; }

        public GameConfig Config { get; private set; }
        public GameSnapshot State { get; private set; }
        public BoardVisualizer Board { get; set; }
        public MonopolyNetworkManager NetManager { get; set; }

        public event Action<GameSnapshot> OnStateChanged;
        public event Action<GameConfig> OnConfigReloaded;

        private MonopolyAIController _ai;
        private readonly List<string> _logs = new List<string>();
        private bool _isTurnBusy;

        private void Awake()
        {
            Instance = this;
            Config = ConfigStorageService.LoadConfig();
            _ai = new MonopolyAIController(Config);
            InitializeDefaultLobbyState();
        }

        public void ReloadConfigFromDisk()
        {
            AssetBundleModelLoader.UnloadAll(false);
            Config = ConfigStorageService.LoadConfig();
            _ai = new MonopolyAIController(Config);
            Board?.RebuildBoard(Config, State);
            OnConfigReloaded?.Invoke(Config);
            NotifyStateChanged();
        }

        public void ApplySyncedConfigFromHost(string configJson)
        {
            Config = GameConfig.FromJson(configJson);
            _ai = new MonopolyAIController(Config);
            Board?.RebuildBoard(Config, State);
            OnConfigReloaded?.Invoke(Config);
            NotifyStateChanged();
        }

        public void InitializeDefaultLobbyState()
        {
            State = new GameSnapshot
            {
                Phase = TurnPhase.Lobby,
                CurrentPlayerId = 0,
                TurnNumber = 1,
                WinnerPlayerId = -1,
                Players = new PlayerState[4],
                Properties = new PropertyState[40]
            };

            string[] defaultNames = { "ผู้เล่น 1", "AI เศรษฐี", "AI นักลงทุน", "AI เจ้าสัว" };
            AIDifficulty[] defaultDiffs = { AIDifficulty.Easy, AIDifficulty.Easy, AIDifficulty.Medium, AIDifficulty.Hard };

            for (int i = 0; i < 4; i++)
            {
                State.Players[i] = new PlayerState
                {
                    PlayerId = i,
                    Name = defaultNames[i],
                    IsActive = true,
                    IsAI = i > 0,
                    Difficulty = defaultDiffs[i],
                    Money = Config.Rules.StartingMoney
                };
            }

            for (int i = 0; i < 40; i++)
            {
                State.Properties[i] = new PropertyState { TileIndex = i, OwnerId = -1 };
            }

            _logs.Clear();
            AddLog("ยินดีต้อนรับสู่ " + Config.GameTitle);
            NotifyStateChanged();
        }

        public bool IsAuthoritative => NetManager == null || !NetManager.IsNetworkActive || NetManager.IsHost;

        public bool CanLocalPlayerControl(int playerId)
        {
            if (State == null || playerId < 0 || playerId >= 4) return false;
            var p = State.Players[playerId];
            if (!p.IsActive || p.IsBankrupt || p.IsAI) return false;

            if (NetManager == null || !NetManager.IsNetworkActive)
                return true; // Local / Hotseat

            return p.OwnerClientId == NetManager.LocalClientId;
        }

        public void StartMatch()
        {
            if (!IsAuthoritative) return;

            int activeCount = 0;
            for (int i = 0; i < 4; i++)
            {
                var p = State.Players[i];
                if (p.IsActive) activeCount++;
                p.Money = Config.Rules.StartingMoney;
                p.TileIndex = 0;
                p.InJail = false;
                p.JailTurns = 0;
                p.GetOutOfJailCards = 0;
                p.IsBankrupt = !p.IsActive;
                p.ConsecutiveDoubles = 0;
            }

            if (activeCount < 2)
            {
                AddLog("ต้องมีผู้เล่นอย่างน้อย 2 คนจึงจะเริ่มเกมได้");
                NotifyStateChanged();
                return;
            }

            for (int i = 0; i < 40; i++)
            {
                State.Properties[i] = new PropertyState { TileIndex = i, OwnerId = -1 };
            }

            State.Phase = TurnPhase.WaitingToRoll;
            State.TurnNumber = 1;
            State.FreeParkingPot = 0;
            State.WinnerPlayerId = -1;
            State.CanRollAgain = false;
            State.CurrentPlayerId = FindFirstActivePlayer();
            _logs.Clear();
            AddLog($"เริ่มเกม! เงินเริ่มต้น {FormatMoney(Config.Rules.StartingMoney)}");

            Board?.RebuildBoard(Config, State);
            BroadcastAndNotify();
            TryScheduleAITurn();
        }

        public void ReturnToLobby()
        {
            StopAllCoroutines();
            _isTurnBusy = false;
            State.Phase = TurnPhase.Lobby;
            BroadcastAndNotify();
        }

        // --- Player Action Entry Points (work for both Local and Network Clients) ---

        public void RequestRollDice()
        {
            if (!IsAuthoritative) { NetManager.SendActionToHost("ROLL", 0); return; }
            ExecuteRollDice(State.CurrentPlayerId);
        }

        public void RequestBuyCurrentTile()
        {
            if (!IsAuthoritative) { NetManager.SendActionToHost("BUY", State.Players[State.CurrentPlayerId].TileIndex); return; }
            ExecuteBuyTile(State.CurrentPlayerId, State.Players[State.CurrentPlayerId].TileIndex);
        }

        public void RequestBuildHouse(int tileIndex)
        {
            if (!IsAuthoritative) { NetManager.SendActionToHost("BUILD", tileIndex); return; }
            ExecuteBuildHouse(State.CurrentPlayerId, tileIndex);
        }

        public void RequestMortgageToggle(int tileIndex)
        {
            if (!IsAuthoritative) { NetManager.SendActionToHost("MORTGAGE", tileIndex); return; }
            ExecuteMortgageToggle(State.CurrentPlayerId, tileIndex);
        }

        public void RequestPayJailFine()
        {
            if (!IsAuthoritative) { NetManager.SendActionToHost("JAIL_FINE", 0); return; }
            ExecutePayJailFine(State.CurrentPlayerId);
        }

        public void RequestUseJailCard()
        {
            if (!IsAuthoritative) { NetManager.SendActionToHost("JAIL_CARD", 0); return; }
            ExecuteUseJailCard(State.CurrentPlayerId);
        }

        public void RequestEndTurn()
        {
            if (!IsAuthoritative) { NetManager.SendActionToHost("END_TURN", 0); return; }
            ExecuteEndTurn(State.CurrentPlayerId);
        }

        public void HandleClientActionOnHost(ulong senderClientId, string action, int param)
        {
            if (!IsAuthoritative) return;
            var cur = State.Players[State.CurrentPlayerId];
            if (cur.IsAI || cur.OwnerClientId != senderClientId) return;

            switch (action)
            {
                case "ROLL": ExecuteRollDice(cur.PlayerId); break;
                case "BUY": ExecuteBuyTile(cur.PlayerId, param); break;
                case "BUILD": ExecuteBuildHouse(cur.PlayerId, param); break;
                case "MORTGAGE": ExecuteMortgageToggle(cur.PlayerId, param); break;
                case "JAIL_FINE": ExecutePayJailFine(cur.PlayerId); break;
                case "JAIL_CARD": ExecuteUseJailCard(cur.PlayerId); break;
                case "END_TURN": ExecuteEndTurn(cur.PlayerId); break;
            }
        }

        // --- Authoritative Execution ---

        private void ExecutePayJailFine(int playerId)
        {
            if (_isTurnBusy || State.Phase != TurnPhase.WaitingToRoll || State.CurrentPlayerId != playerId) return;
            var p = State.Players[playerId];
            if (!p.InJail || p.Money < Config.Rules.JailFine) return;

            p.Money -= Config.Rules.JailFine;
            if (Config.Rules.CollectTaxInFreeParking) State.FreeParkingPot += Config.Rules.JailFine;
            p.InJail = false;
            p.JailTurns = 0;
            AddLog($"{p.Name} จ่ายค่าปรับ {FormatMoney(Config.Rules.JailFine)} ออกจากคุกแล้ว!");
            BroadcastAndNotify();
        }

        private void ExecuteUseJailCard(int playerId)
        {
            if (_isTurnBusy || State.Phase != TurnPhase.WaitingToRoll || State.CurrentPlayerId != playerId) return;
            var p = State.Players[playerId];
            if (!p.InJail || p.GetOutOfJailCards <= 0) return;

            p.GetOutOfJailCards--;
            p.InJail = false;
            p.JailTurns = 0;
            AddLog($"{p.Name} ใช้บัตรออกจากคุกฟรี!");
            BroadcastAndNotify();
        }

        private void ExecuteRollDice(int playerId)
        {
            if (_isTurnBusy || State.Phase != TurnPhase.WaitingToRoll || State.CurrentPlayerId != playerId) return;
            StartCoroutine(RollAndMoveRoutine(playerId));
        }

        private IEnumerator RollAndMoveRoutine(int playerId)
        {
            _isTurnBusy = true;
            State.Phase = TurnPhase.RollingAndMoving;

            var p = State.Players[playerId];
            int d1 = UnityEngine.Random.Range(1, 7);
            int d2 = UnityEngine.Random.Range(1, 7);
            bool isDouble = d1 == d2;
            State.LastDice1 = d1;
            State.LastDice2 = d2;
            State.CanRollAgain = false;

            BroadcastAndNotify();
            if (Board != null)
                yield return Board.AnimateDiceRoll(d1, d2);
            else
                yield return new WaitForSeconds(0.5f);

            AddLog($"{p.Name} ทอยได้ [{d1}] + [{d2}] = {d1 + d2}" + (isDouble ? " (ดับเบิล!)" : ""));

            // Jail logic
            if (p.InJail)
            {
                if (isDouble)
                {
                    p.InJail = false;
                    p.JailTurns = 0;
                    AddLog($"{p.Name} ทอยดับเบิล ออกจากคุกได้!");
                }
                else
                {
                    p.JailTurns++;
                    if (p.JailTurns >= Config.Rules.MaxJailTurns)
                    {
                        AddLog($"{p.Name} ครบกำหนดติดคุก จ่ายค่าปรับ {FormatMoney(Config.Rules.JailFine)} แล้วออกเดิน");
                        DeductMoney(p, Config.Rules.JailFine, -1);
                        p.InJail = false;
                        p.JailTurns = 0;
                    }
                    else
                    {
                        AddLog($"{p.Name} ยังอยู่ในคุก (ครั้งที่ {p.JailTurns}/{Config.Rules.MaxJailTurns})");
                        State.Phase = TurnPhase.ActionPhase;
                        _isTurnBusy = false;
                        BroadcastAndNotify();
                        yield break;
                    }
                }
            }
            else if (isDouble)
            {
                p.ConsecutiveDoubles++;
                if (p.ConsecutiveDoubles >= Config.Rules.MaxConsecutiveDoubles)
                {
                    AddLog($"{p.Name} ทอยดับเบิล {Config.Rules.MaxConsecutiveDoubles} ครั้งติด! ถูกส่งเข้าคุกทันที!");
                    SendPlayerToJail(p);
                    State.Phase = TurnPhase.ActionPhase;
                    _isTurnBusy = false;
                    BroadcastAndNotify();
                    yield break;
                }
                State.CanRollAgain = true;
            }
            else
            {
                p.ConsecutiveDoubles = 0;
            }

            if (!p.IsBankrupt)
            {
                yield return MovePlayerStepsRoutine(p, d1 + d2);
                ResolveLandingTile(p, d1 + d2);
            }

            if (State.Phase != TurnPhase.GameOver)
            {
                State.Phase = TurnPhase.ActionPhase;
            }

            _isTurnBusy = false;
            BroadcastAndNotify();
        }

        private IEnumerator MovePlayerStepsRoutine(PlayerState p, int steps)
        {
            int dir = steps >= 0 ? 1 : -1;
            int absSteps = Mathf.Abs(steps);

            for (int s = 0; s < absSteps; s++)
            {
                p.TileIndex = (p.TileIndex + dir + 40) % 40;
                if (dir > 0 && p.TileIndex == 0)
                {
                    int reward = (s == absSteps - 1) ? Config.Rules.LandOnGoBonus : Config.Rules.PassGoReward;
                    p.Money += reward;
                    AddLog($"{p.Name} ผ่านจุดเริ่มต้น รับเงิน {FormatMoney(reward)}!");
                }

                if (Board != null)
                    yield return Board.AnimateTokenStep(p.PlayerId, p.TileIndex);
                else
                    yield return new WaitForSeconds(0.08f);
            }
        }

        private void ResolveLandingTile(PlayerState p, int diceSum)
        {
            var tile = Config.Tiles[p.TileIndex];
            var prop = State.Properties[p.TileIndex];

            switch (tile.Type)
            {
                case TileType.Go:
                    AddLog($"{p.Name} ตกที่ {tile.Name}");
                    break;

                case TileType.Property:
                case TileType.Transport:
                case TileType.Utility:
                    if (prop.OwnerId == -1)
                    {
                        AddLog($"{p.Name} ตกที่ {tile.Name} (ว่าง — ราคา {FormatMoney(tile.Price)})");
                    }
                    else if (prop.OwnerId == p.PlayerId)
                    {
                        AddLog($"{p.Name} ตกที่ดินของตัวเอง ({tile.Name})");
                    }
                    else if (prop.IsMortgaged)
                    {
                        AddLog($"{tile.Name} ติดจำนองอยู่ ไม่ต้องจ่ายค่าผ่านทาง");
                    }
                    else
                    {
                        int rent = CalculateRent(tile, prop, diceSum);
                        var owner = State.Players[prop.OwnerId];
                        AddLog($"{p.Name} จ่ายค่าผ่านทาง {tile.Name} ให้ {owner.Name} จำนวน {FormatMoney(rent)}");
                        DeductMoney(p, rent, owner.PlayerId);
                    }
                    break;

                case TileType.Tax:
                    AddLog($"{p.Name} จ่าย {tile.Name} จำนวน {FormatMoney(tile.TaxAmount)}");
                    if (Config.Rules.CollectTaxInFreeParking) State.FreeParkingPot += tile.TaxAmount;
                    DeductMoney(p, tile.TaxAmount, -1);
                    break;

                case TileType.FreeParking:
                    if (Config.Rules.CollectTaxInFreeParking && State.FreeParkingPot > 0)
                    {
                        p.Money += State.FreeParkingPot;
                        AddLog($"{p.Name} ตกจอดรถฟรี! รับเงินกองกลาง {FormatMoney(State.FreeParkingPot)}!");
                        State.FreeParkingPot = 0;
                    }
                    else
                    {
                        AddLog($"{p.Name} พักผ่อนที่จอดรถฟรี");
                    }
                    break;

                case TileType.GoToJail:
                    AddLog($"{p.Name} ตกช่องไปเข้าคุก! ถูกส่งเข้าคุกทันที");
                    SendPlayerToJail(p);
                    State.CanRollAgain = false;
                    break;

                case TileType.Chance:
                    DrawAndApplyCard(p, Config.ChanceCards, "เสี่ยงดวง");
                    break;

                case TileType.CommunityChest:
                    DrawAndApplyCard(p, Config.CommunityChestCards, "หีบสมบัติ");
                    break;

                case TileType.Jail:
                    AddLog($"{p.Name} แวะเยี่ยมคุก");
                    break;
            }
        }

        private void DrawAndApplyCard(PlayerState p, List<CardConfig> deck, string deckLabel)
        {
            if (deck == null || deck.Count == 0) return;
            var card = deck[UnityEngine.Random.Range(0, deck.Count)];
            State.LastCardTitle = $"[{deckLabel}] {card.Title}";
            State.LastCardDescription = card.Description;
            State.LastCardNonce++;

            AddLog($"{p.Name} จั่วการ์ด{deckLabel}: {card.Title} — {card.Description}");

            switch (card.ActionType)
            {
                case CardActionType.GainMoney:
                    p.Money += card.Value;
                    break;

                case CardActionType.PayMoney:
                    if (Config.Rules.CollectTaxInFreeParking) State.FreeParkingPot += card.Value;
                    DeductMoney(p, card.Value, -1);
                    break;

                case CardActionType.GoToJail:
                    SendPlayerToJail(p);
                    State.CanRollAgain = false;
                    break;

                case CardActionType.GetOutOfJailFree:
                    p.GetOutOfJailCards++;
                    break;

                case CardActionType.MoveToTile:
                    if (card.TargetTileIndex >= 0 && card.TargetTileIndex < 40)
                    {
                        if (card.TargetTileIndex < p.TileIndex || card.TargetTileIndex == 0)
                        {
                            p.Money += Config.Rules.PassGoReward;
                            AddLog($"{p.Name} ผ่านจุดเริ่มต้น รับเงิน {FormatMoney(Config.Rules.PassGoReward)}");
                        }
                        p.TileIndex = card.TargetTileIndex;
                        Board?.SyncAllTokensImmediate(State);
                        if (p.TileIndex != 0) ResolveLandingTile(p, State.LastDice1 + State.LastDice2);
                    }
                    break;

                case CardActionType.MoveSteps:
                    p.TileIndex = (p.TileIndex + card.Value + 40) % 40;
                    Board?.SyncAllTokensImmediate(State);
                    ResolveLandingTile(p, State.LastDice1 + State.LastDice2);
                    break;

                case CardActionType.CollectFromAllPlayers:
                    foreach (var other in State.Players)
                    {
                        if (other.PlayerId != p.PlayerId && other.IsActive && !other.IsBankrupt)
                            DeductMoney(other, card.Value, p.PlayerId);
                    }
                    break;

                case CardActionType.PayAllPlayers:
                    foreach (var other in State.Players)
                    {
                        if (other.PlayerId != p.PlayerId && other.IsActive && !other.IsBankrupt)
                            DeductMoney(p, card.Value, other.PlayerId);
                    }
                    break;

                case CardActionType.RepairsPerHouseAndHotel:
                    int houses = 0, hotels = 0;
                    for (int i = 0; i < 40; i++)
                    {
                        if (State.Properties[i].OwnerId == p.PlayerId)
                        {
                            if (State.Properties[i].HouseCount == 5) hotels++;
                            else houses += State.Properties[i].HouseCount;
                        }
                    }
                    int repairTotal = houses * card.Value + hotels * card.SecondaryValue;
                    if (repairTotal > 0)
                    {
                        AddLog($"{p.Name} จ่ายค่าซ่อมแซมรวม {FormatMoney(repairTotal)}");
                        DeductMoney(p, repairTotal, -1);
                    }
                    break;
            }
        }

        private void SendPlayerToJail(PlayerState p)
        {
            p.TileIndex = 10;
            p.InJail = true;
            p.JailTurns = 0;
            p.ConsecutiveDoubles = 0;
            Board?.SyncAllTokensImmediate(State);
        }

        private void DeductMoney(PlayerState debtor, int amount, int creditorId)
        {
            debtor.Money -= amount;

            // If AI is negative, auto-mortgage properties to survive
            while (debtor.Money < 0 && debtor.IsAI)
            {
                int mTile = _ai.ChooseTileToMortgageForDebt(debtor, State, this);
                if (mTile < 0) break;
                ExecuteMortgageToggle(debtor.PlayerId, mTile);
            }

            if (debtor.Money >= 0)
            {
                if (creditorId >= 0) State.Players[creditorId].Money += amount;
                return;
            }

            // Still negative -> check if human has assets they could mortgage; if total net worth < 0 or AI, bankrupt
            int potentialMortgage = 0;
            for (int i = 0; i < 40; i++)
            {
                if (CanMortgage(debtor.PlayerId, i))
                    potentialMortgage += GetMortgageValue(i);
            }

            if (debtor.IsAI || debtor.Money + potentialMortgage < 0)
            {
                int paid = Mathf.Max(0, amount + debtor.Money);
                if (creditorId >= 0) State.Players[creditorId].Money += paid;
                DeclareBankruptcy(debtor, creditorId);
            }
            else if (creditorId >= 0)
            {
                State.Players[creditorId].Money += amount;
            }
        }

        private void DeclareBankruptcy(PlayerState p, int creditorId)
        {
            p.IsBankrupt = true;
            p.Money = 0;
            AddLog($"*** {p.Name} ล้มละลายออกจากเกม! ***");

            for (int i = 0; i < 40; i++)
            {
                if (State.Properties[i].OwnerId == p.PlayerId)
                {
                    State.Properties[i].OwnerId = creditorId >= 0 ? creditorId : -1;
                    State.Properties[i].HouseCount = 0;
                    if (creditorId < 0) State.Properties[i].IsMortgaged = false;
                }
            }

            Board?.RefreshPropertyVisuals(Config, State);
            CheckWinCondition();
        }

        private void CheckWinCondition()
        {
            int aliveCount = 0;
            int lastAliveId = -1;
            for (int i = 0; i < 4; i++)
            {
                if (State.Players[i].IsActive && !State.Players[i].IsBankrupt)
                {
                    aliveCount++;
                    lastAliveId = i;
                }
            }

            if (aliveCount <= 1)
            {
                State.Phase = TurnPhase.GameOver;
                State.WinnerPlayerId = lastAliveId;
                string winnerName = lastAliveId >= 0 ? State.Players[lastAliveId].Name : "ไม่มี";
                AddLog($"=== จบเกม! ผู้ชนะคือ {winnerName} ===");
            }
            else if (Config.Rules.MaxTurnsLimit > 0 && State.TurnNumber > Config.Rules.MaxTurnsLimit)
            {
                int richestId = -1;
                int maxNetWorth = int.MinValue;
                for (int i = 0; i < 4; i++)
                {
                    if (!State.Players[i].IsActive || State.Players[i].IsBankrupt) continue;
                    int nw = CalculateNetWorth(i);
                    if (nw > maxNetWorth) { maxNetWorth = nw; richestId = i; }
                }
                State.Phase = TurnPhase.GameOver;
                State.WinnerPlayerId = richestId;
                AddLog($"=== ครบ {Config.Rules.MaxTurnsLimit} เทิร์น! ผู้ชนะคือ {State.Players[richestId].Name} (ทรัพย์สินรวม {FormatMoney(maxNetWorth)}) ===");
            }
        }

        public int CalculateNetWorth(int playerId)
        {
            int total = State.Players[playerId].Money;
            for (int i = 0; i < 40; i++)
            {
                if (State.Properties[i].OwnerId == playerId)
                {
                    var t = Config.Tiles[i];
                    total += State.Properties[i].IsMortgaged ? t.MortgageValue : t.Price;
                    total += State.Properties[i].HouseCount * t.HouseCost;
                }
            }
            return total;
        }

        private void ExecuteBuyTile(int playerId, int tileIndex)
        {
            if (_isTurnBusy || State.Phase != TurnPhase.ActionPhase || State.CurrentPlayerId != playerId) return;
            if (!CanBuyTile(playerId, tileIndex)) return;

            var p = State.Players[playerId];
            var tile = Config.Tiles[tileIndex];
            p.Money -= tile.Price;
            State.Properties[tileIndex].OwnerId = playerId;

            AddLog($"{p.Name} ซื้อ {tile.Name} ในราคา {FormatMoney(tile.Price)}");
            Board?.RefreshPropertyVisuals(Config, State);
            BroadcastAndNotify();
        }

        private void ExecuteBuildHouse(int playerId, int tileIndex)
        {
            if (_isTurnBusy || State.Phase != TurnPhase.ActionPhase || State.CurrentPlayerId != playerId) return;
            if (!CanBuildHouse(playerId, tileIndex)) return;

            var p = State.Players[playerId];
            var tile = Config.Tiles[tileIndex];
            var prop = State.Properties[tileIndex];

            p.Money -= tile.HouseCost;
            prop.HouseCount++;

            string buildingLabel = prop.HouseCount >= 5 ? "โรงแรม" : $"บ้านหลังที่ {prop.HouseCount}";
            AddLog($"{p.Name} สร้าง{buildingLabel}ที่ {tile.Name} ({FormatMoney(tile.HouseCost)})");
            Board?.RefreshPropertyVisuals(Config, State);
            BroadcastAndNotify();
        }

        private void ExecuteMortgageToggle(int playerId, int tileIndex)
        {
            if (State.CurrentPlayerId != playerId && !_isTurnBusy) return;
            var p = State.Players[playerId];
            var tile = Config.Tiles[tileIndex];
            var prop = State.Properties[tileIndex];

            if (!prop.IsMortgaged && CanMortgage(playerId, tileIndex))
            {
                int val = GetMortgageValue(tileIndex);
                prop.IsMortgaged = true;
                p.Money += val;
                AddLog($"{p.Name} จำนอง {tile.Name} รับเงิน {FormatMoney(val)}");
                Board?.RefreshPropertyVisuals(Config, State);
                BroadcastAndNotify();
            }
            else if (prop.IsMortgaged && CanUnmortgage(playerId, tileIndex))
            {
                int cost = GetUnmortgageCost(tileIndex);
                prop.IsMortgaged = false;
                p.Money -= cost;
                AddLog($"{p.Name} ไถ่ถอน {tile.Name} จ่าย {FormatMoney(cost)}");
                Board?.RefreshPropertyVisuals(Config, State);
                BroadcastAndNotify();
            }
        }

        private void ExecuteEndTurn(int playerId)
        {
            if (_isTurnBusy || State.Phase != TurnPhase.ActionPhase || State.CurrentPlayerId != playerId) return;
            var p = State.Players[playerId];
            if (p.Money < 0 && !p.IsBankrupt)
            {
                AddLog($"{p.Name} เงินติดลบ กรุณาจำนองทรัพย์สินก่อนจบเทิร์น");
                NotifyStateChanged();
                return;
            }

            if (State.CanRollAgain && !p.InJail && !p.IsBankrupt)
            {
                State.CanRollAgain = false;
                State.Phase = TurnPhase.WaitingToRoll;
                AddLog($"{p.Name} ได้สิทธิ์ทอยลูกเต๋าอีกครั้ง (ดับเบิล!)");
                BroadcastAndNotify();
                TryScheduleAITurn();
                return;
            }

            p.ConsecutiveDoubles = 0;
            int next = FindNextActivePlayer(State.CurrentPlayerId);
            if (next <= State.CurrentPlayerId) State.TurnNumber++;
            State.CurrentPlayerId = next;
            State.Phase = TurnPhase.WaitingToRoll;

            CheckWinCondition();
            BroadcastAndNotify();
            TryScheduleAITurn();
        }

        // --- Rules Helpers ---

        public bool CanBuyTile(int playerId, int tileIndex)
        {
            if (tileIndex < 0 || tileIndex >= 40) return false;
            var p = State.Players[playerId];
            if (p.TileIndex != tileIndex) return false;
            var t = Config.Tiles[tileIndex];
            if (t.Type != TileType.Property && t.Type != TileType.Transport && t.Type != TileType.Utility) return false;
            return State.Properties[tileIndex].OwnerId == -1 && p.Money >= t.Price;
        }

        public bool HasFullColorMonopoly(int playerId, ColorGroup group)
        {
            if (group == ColorGroup.None || group == ColorGroup.Transport || group == ColorGroup.Utility) return false;
            int total = 0, owned = 0;
            for (int i = 0; i < 40; i++)
            {
                if (Config.Tiles[i].ColorGroup == group)
                {
                    total++;
                    if (State.Properties[i].OwnerId == playerId && !State.Properties[i].IsMortgaged)
                        owned++;
                }
            }
            return total > 0 && owned == total;
        }

        public bool CanBuildHouse(int playerId, int tileIndex)
        {
            if (tileIndex < 0 || tileIndex >= 40) return false;
            var t = Config.Tiles[tileIndex];
            var prop = State.Properties[tileIndex];
            if (t.Type != TileType.Property || prop.OwnerId != playerId || prop.IsMortgaged) return false;
            if (prop.HouseCount >= Config.Rules.MaxHousesPerProperty + 1) return false; // +1 for Hotel
            if (State.Players[playerId].Money < t.HouseCost) return false;

            if (!Config.Rules.AllowBuildWithoutFullMonopoly && !HasFullColorMonopoly(playerId, t.ColorGroup))
                return false;

            return true;
        }

        public bool CanMortgage(int playerId, int tileIndex)
        {
            var prop = State.Properties[tileIndex];
            return prop.OwnerId == playerId && !prop.IsMortgaged && prop.HouseCount == 0;
        }

        public bool CanUnmortgage(int playerId, int tileIndex)
        {
            var prop = State.Properties[tileIndex];
            return prop.OwnerId == playerId && prop.IsMortgaged && State.Players[playerId].Money >= GetUnmortgageCost(tileIndex);
        }

        public int GetMortgageValue(int tileIndex)
        {
            var t = Config.Tiles[tileIndex];
            return t.MortgageValue > 0 ? t.MortgageValue : Mathf.RoundToInt(t.Price * Config.Rules.MortgageRate);
        }

        public int GetUnmortgageCost(int tileIndex)
        {
            return Mathf.RoundToInt(GetMortgageValue(tileIndex) * (1f + Config.Rules.UnmortgageInterestRate));
        }

        public int CalculateRent(TileConfig tile, PropertyState prop, int diceSum)
        {
            if (tile.Type == TileType.Transport)
            {
                int ownedTransports = 0;
                for (int i = 0; i < 40; i++)
                    if (Config.Tiles[i].Type == TileType.Transport && State.Properties[i].OwnerId == prop.OwnerId && !State.Properties[i].IsMortgaged)
                        ownedTransports++;
                int idx = Mathf.Clamp(ownedTransports - 1, 0, 3);
                return tile.Rents[idx];
            }

            if (tile.Type == TileType.Utility)
            {
                int ownedUtils = 0;
                for (int i = 0; i < 40; i++)
                    if (Config.Tiles[i].Type == TileType.Utility && State.Properties[i].OwnerId == prop.OwnerId && !State.Properties[i].IsMortgaged)
                        ownedUtils++;
                int mult = ownedUtils >= 2 ? tile.Rents[1] : tile.Rents[0];
                return mult * Mathf.Max(2, diceSum);
            }

            int baseRent = tile.Rents[Mathf.Clamp(prop.HouseCount, 0, 5)];
            if (prop.HouseCount == 0 && HasFullColorMonopoly(prop.OwnerId, tile.ColorGroup))
                return Mathf.RoundToInt(baseRent * Config.Rules.MonopolyRentMultiplier);
            return baseRent;
        }

        // --- AI Turn Automation ---

        private void TryScheduleAITurn()
        {
            if (!IsAuthoritative || State.Phase == TurnPhase.GameOver || State.Phase == TurnPhase.Lobby) return;
            var cur = State.Players[State.CurrentPlayerId];
            if (cur.IsActive && !cur.IsBankrupt && cur.IsAI)
                StartCoroutine(RunAITurnRoutine(cur.PlayerId));
        }

        private IEnumerator RunAITurnRoutine(int aiPlayerId)
        {
            yield return new WaitForSeconds(0.55f);
            if (State.Phase != TurnPhase.WaitingToRoll || State.CurrentPlayerId != aiPlayerId) yield break;

            var aiPlayer = State.Players[aiPlayerId];
            if (aiPlayer.InJail)
            {
                if (_ai.ShouldUseJailCard(aiPlayer, State))
                {
                    ExecuteUseJailCard(aiPlayerId);
                    yield return new WaitForSeconds(0.4f);
                }
                else if (_ai.ShouldPayJailFine(aiPlayer, State))
                {
                    ExecutePayJailFine(aiPlayerId);
                    yield return new WaitForSeconds(0.4f);
                }
            }

            ExecuteRollDice(aiPlayerId);

            // Wait until rolling/moving finishes
            while (_isTurnBusy) yield return null;
            if (State.Phase != TurnPhase.ActionPhase || State.CurrentPlayerId != aiPlayerId) yield break;

            yield return new WaitForSeconds(0.45f);

            // 1. Decide whether to buy landed tile
            if (CanBuyTile(aiPlayerId, aiPlayer.TileIndex))
            {
                var tile = Config.Tiles[aiPlayer.TileIndex];
                if (_ai.ShouldBuyProperty(aiPlayer, tile, State))
                {
                    ExecuteBuyTile(aiPlayerId, aiPlayer.TileIndex);
                    yield return new WaitForSeconds(0.35f);
                }
            }

            // 2. Decide whether to unmortgage
            int unmortgageTile = _ai.ChooseTileToUnmortgage(aiPlayer, State, this);
            if (unmortgageTile >= 0)
            {
                ExecuteMortgageToggle(aiPlayerId, unmortgageTile);
                yield return new WaitForSeconds(0.25f);
            }

            // 3. Decide whether to build houses (up to 2 builds per turn for pacing)
            for (int b = 0; b < 2; b++)
            {
                int buildTile = _ai.ChooseTileToBuildHouse(aiPlayer, State, this);
                if (buildTile < 0) break;
                ExecuteBuildHouse(aiPlayerId, buildTile);
                yield return new WaitForSeconds(0.35f);
            }

            yield return new WaitForSeconds(0.35f);
            ExecuteEndTurn(aiPlayerId);
        }

        // --- Sync & Helpers ---

        public void ApplySyncedSnapshotFromHost(string snapshotJson)
        {
            var incoming = JsonUtility.FromJson<GameSnapshot>(snapshotJson);
            if (incoming == null) return;
            State = incoming;
            Board?.SyncAllTokensImmediate(State);
            Board?.RefreshPropertyVisuals(Config, State);
            NotifyStateChanged();
        }

        private void BroadcastAndNotify()
        {
            State.RecentLogs = _logs.ToArray();
            if (IsAuthoritative && NetManager != null && NetManager.IsNetworkActive)
            {
                NetManager.BroadcastSnapshotToClients(JsonUtility.ToJson(State));
            }
            NotifyStateChanged();
        }

        public void NotifyStateChanged()
        {
            OnStateChanged?.Invoke(State);
        }

        private void AddLog(string msg)
        {
            _logs.Add(msg);
            if (_logs.Count > 24) _logs.RemoveAt(0);
            State.RecentLogs = _logs.ToArray();
            Debug.Log($"[Monopoly] {msg}");
        }

        private int FindFirstActivePlayer()
        {
            for (int i = 0; i < 4; i++)
                if (State.Players[i].IsActive && !State.Players[i].IsBankrupt) return i;
            return 0;
        }

        private int FindNextActivePlayer(int current)
        {
            for (int offset = 1; offset <= 4; offset++)
            {
                int idx = (current + offset) % 4;
                if (State.Players[idx].IsActive && !State.Players[idx].IsBankrupt) return idx;
            }
            return current;
        }

        public string FormatMoney(int amount) => $"{Config.Rules.CurrencySymbol}{amount:N0}";
    }
}
