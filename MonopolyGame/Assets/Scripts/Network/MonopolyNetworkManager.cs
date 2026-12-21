using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Monopoly.Game.Core;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace Monopoly.Game.Network
{
    public class MonopolyNetworkManager : MonoBehaviour
    {
        private const string MsgConfigSync = "MONOPOLY_CONFIG_SYNC";
        private const string MsgStateSync = "MONOPOLY_STATE_SYNC";
        private const string MsgPlayerAction = "MONOPOLY_PLAYER_ACTION";

        public MonopolyGameManager GameManager { get; set; }
        public LanDiscoveryService LanDiscovery { get; set; }

        public bool IsNetworkActive => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        public bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
        public bool IsClient => NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient;
        public ulong LocalClientId => NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;

        public string ConnectionStatus { get; private set; } = "ออฟไลน์ (Offline)";
        public string ActiveRelayJoinCode { get; private set; } = "";
        public event Action<string> OnStatusChanged;

        private NetworkManager _nm;
        private UnityTransport _transport;
        private bool _handlersRegistered;

        public void InitializeNetworkComponents()
        {
            _nm = GetComponent<NetworkManager>();
            if (_nm == null) _nm = gameObject.AddComponent<NetworkManager>();

            _transport = GetComponent<UnityTransport>();
            if (_transport == null) _transport = gameObject.AddComponent<UnityTransport>();

            if (_nm.NetworkConfig == null)
                _nm.NetworkConfig = new NetworkConfig();

            _nm.NetworkConfig.NetworkTransport = _transport;
            _nm.OnClientConnectedCallback += OnClientConnected;
            _nm.OnClientDisconnectCallback += OnClientDisconnected;
        }

        public bool StartLanHost(string roomName, ushort port = 7777)
        {
            ShutdownNetwork();
            _transport.SetConnectionData("0.0.0.0", port);

            if (_nm.StartHost())
            {
                RegisterCustomMessageHandlers();
                AssignHostPlayerSlot();
                LanDiscovery?.StartBroadcasting(roomName, port, CountHumanPlayers());
                SetStatus($"โฮสต์ LAN เปิดแล้ว ({GetLocalIPAddress()}:{port})");
                return true;
            }

            SetStatus("ไม่สามารถเปิดโฮสต์ LAN ได้");
            return false;
        }

        public bool JoinDirectIp(string ipAddress, ushort port = 7777)
        {
            ShutdownNetwork();
            if (string.IsNullOrWhiteSpace(ipAddress)) ipAddress = "127.0.0.1";
            _transport.SetConnectionData(ipAddress.Trim(), port);

            if (_nm.StartClient())
            {
                RegisterCustomMessageHandlers();
                SetStatus($"กำลังเชื่อมต่อ {ipAddress}:{port}...");
                return true;
            }

            SetStatus("เชื่อมต่อไม่สำเร็จ");
            return false;
        }

        public async Task<string> StartRelayHostAsync(int maxConnections = 3)
        {
            ShutdownNetwork();
            SetStatus("กำลังเชื่อมต่อ Unity Relay...");
            try
            {
                await EnsureUnityServicesSignedInAsync();
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);
                string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                var relayData = new RelayServerData(
                    allocation.RelayServer.IpV4,
                    (ushort)allocation.RelayServer.Port,
                    allocation.AllocationIdBytes,
                    allocation.ConnectionData,
                    allocation.ConnectionData,
                    allocation.Key,
                    true);
                _transport.SetRelayServerData(relayData);

                if (_nm.StartHost())
                {
                    ActiveRelayJoinCode = joinCode;
                    RegisterCustomMessageHandlers();
                    AssignHostPlayerSlot();
                    SetStatus($"โฮสต์ Internet (Relay) พร้อมแล้ว | รหัสห้อง: {joinCode}");
                    return joinCode;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MonopolyNetwork] Relay Host failed: {ex.Message}");
                SetStatus($"Relay Error: {ex.Message} (ใช้ Direct IP แทนได้)");
            }
            return "";
        }

        public async Task<bool> JoinRelayByCodeAsync(string joinCode)
        {
            ShutdownNetwork();
            if (string.IsNullOrWhiteSpace(joinCode))
            {
                SetStatus("กรุณากรอกรหัสห้อง (Join Code)");
                return false;
            }

            SetStatus($"กำลังเข้าร่วมห้อง Relay: {joinCode}...");
            try
            {
                await EnsureUnityServicesSignedInAsync();
                JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode.Trim().ToUpperInvariant());
                var relayData = new RelayServerData(
                    joinAllocation.RelayServer.IpV4,
                    (ushort)joinAllocation.RelayServer.Port,
                    joinAllocation.AllocationIdBytes,
                    joinAllocation.ConnectionData,
                    joinAllocation.HostConnectionData,
                    joinAllocation.Key,
                    true);
                _transport.SetRelayServerData(relayData);

                if (_nm.StartClient())
                {
                    ActiveRelayJoinCode = joinCode.Trim().ToUpperInvariant();
                    RegisterCustomMessageHandlers();
                    SetStatus($"เชื่อมต่อ Relay สำเร็จ ({ActiveRelayJoinCode})");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MonopolyNetwork] Relay Join failed: {ex.Message}");
                SetStatus($"เข้าร่วม Relay ไม่สำเร็จ: {ex.Message}");
            }
            return false;
        }

        public void ShutdownNetwork()
        {
            LanDiscovery?.StopBroadcasting();
            ActiveRelayJoinCode = "";
            if (_nm != null && _nm.IsListening)
            {
                UnregisterCustomMessageHandlers();
                _nm.Shutdown();
            }
            SetStatus("ออฟไลน์ (Offline)");
        }

        private async Task EnsureUnityServicesSignedInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private void RegisterCustomMessageHandlers()
        {
            if (_handlersRegistered || _nm?.CustomMessagingManager == null) return;
            _nm.CustomMessagingManager.RegisterNamedMessageHandler(MsgConfigSync, OnReceiveConfigSync);
            _nm.CustomMessagingManager.RegisterNamedMessageHandler(MsgStateSync, OnReceiveStateSync);
            _nm.CustomMessagingManager.RegisterNamedMessageHandler(MsgPlayerAction, OnReceivePlayerAction);
            _handlersRegistered = true;
        }

        private void UnregisterCustomMessageHandlers()
        {
            if (!_handlersRegistered || _nm?.CustomMessagingManager == null) return;
            _nm.CustomMessagingManager.UnregisterNamedMessageHandler(MsgConfigSync);
            _nm.CustomMessagingManager.UnregisterNamedMessageHandler(MsgStateSync);
            _nm.CustomMessagingManager.UnregisterNamedMessageHandler(MsgPlayerAction);
            _handlersRegistered = false;
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!IsHost)
            {
                SetStatus("เชื่อมต่อโฮสต์สำเร็จ! รอโฮสต์เริ่มเกม...");
                return;
            }

            if (clientId != LocalClientId)
            {
                // Assign first available AI or inactive slot to the newly connected human client
                for (int i = 1; i < 4; i++)
                {
                    var p = GameManager.State.Players[i];
                    if (p.IsAI || !p.IsActive)
                    {
                        p.IsActive = true;
                        p.IsAI = false;
                        p.OwnerClientId = clientId;
                        p.Name = $"ผู้เล่นออนไลน์ {i + 1}";
                        break;
                    }
                }

                LanDiscovery?.UpdateBroadcastPlayerCount(CountHumanPlayers());

                // Sync Host's Admin GameConfig & current Lobby/Game state to new client
                SendStringMessage(MsgConfigSync, clientId, GameManager.Config.ToJson(false));
                SendStringMessage(MsgStateSync, clientId, JsonUtility.ToJson(GameManager.State));
                GameManager.NotifyStateChanged();
            }
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (IsHost && GameManager != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var p = GameManager.State.Players[i];
                    if (!p.IsAI && p.OwnerClientId == clientId && clientId != LocalClientId)
                    {
                        // Convert disconnected player to Medium AI so the match continues smoothly
                        p.IsAI = true;
                        p.Name += " (AI แทน)";
                    }
                }
                LanDiscovery?.UpdateBroadcastPlayerCount(CountHumanPlayers());
                BroadcastSnapshotToClients(JsonUtility.ToJson(GameManager.State));
                GameManager.NotifyStateChanged();
            }
            else if (!IsHost)
            {
                SetStatus("หลุดการเชื่อมต่อจากโฮสต์");
            }
        }

        private void AssignHostPlayerSlot()
        {
            if (GameManager == null) return;
            GameManager.State.Players[0].IsActive = true;
            GameManager.State.Players[0].IsAI = false;
            GameManager.State.Players[0].OwnerClientId = LocalClientId;
        }

        public void BroadcastSnapshotToClients(string snapshotJson)
        {
            if (!IsHost || _nm?.CustomMessagingManager == null) return;
            SendStringToAllClients(MsgStateSync, snapshotJson);
        }

        public void BroadcastConfigToClients(string configJson)
        {
            if (!IsHost || _nm?.CustomMessagingManager == null) return;
            SendStringToAllClients(MsgConfigSync, configJson);
        }

        public void SendActionToHost(string action, int param)
        {
            if (!IsClient || IsHost || _nm?.CustomMessagingManager == null) return;
            SendStringMessage(MsgPlayerAction, NetworkManager.ServerClientId, $"{action}|{param}");
        }

        private void SendStringMessage(string msgName, ulong targetClientId, string payload)
        {
            int size = Encoding.UTF8.GetByteCount(payload) + 16;
            using var writer = new FastBufferWriter(size, Allocator.Temp);
            writer.WriteValueSafe(payload);
            _nm.CustomMessagingManager.SendNamedMessage(msgName, targetClientId, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void SendStringToAllClients(string msgName, string payload)
        {
            int size = Encoding.UTF8.GetByteCount(payload) + 16;
            using var writer = new FastBufferWriter(size, Allocator.Temp);
            writer.WriteValueSafe(payload);
            _nm.CustomMessagingManager.SendNamedMessageToAll(msgName, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void OnReceiveConfigSync(ulong senderClientId, FastBufferReader reader)
        {
            if (IsHost) return;
            reader.ReadValueSafe(out string json);
            GameManager?.ApplySyncedConfigFromHost(json);
        }

        private void OnReceiveStateSync(ulong senderClientId, FastBufferReader reader)
        {
            if (IsHost) return;
            reader.ReadValueSafe(out string json);
            GameManager?.ApplySyncedSnapshotFromHost(json);
        }

        private void OnReceivePlayerAction(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsHost) return;
            reader.ReadValueSafe(out string raw);
            string[] parts = raw.Split('|');
            if (parts.Length >= 2 && int.TryParse(parts[1], out int param))
            {
                GameManager?.HandleClientActionOnHost(senderClientId, parts[0], param);
            }
        }

        private int CountHumanPlayers()
        {
            if (GameManager == null) return 1;
            int count = 0;
            foreach (var p in GameManager.State.Players)
                if (p.IsActive && !p.IsAI) count++;
            return Mathf.Max(1, count);
        }

        private void SetStatus(string status)
        {
            ConnectionStatus = status;
            OnStatusChanged?.Invoke(status);
        }

        public static string GetLocalIPAddress()
        {
            try
            {
                foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                        return ip.ToString();
                }
            }
            catch { }
            return "127.0.0.1";
        }
    }
}
