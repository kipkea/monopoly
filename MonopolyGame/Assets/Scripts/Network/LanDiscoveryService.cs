using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Monopoly.Game.Network
{
    [Serializable]
    public class LanRoomInfo
    {
        public string RoomName;
        public string HostIp;
        public ushort Port;
        public int PlayerCount;
        public float LastSeenRealtime;
    }

    public class LanDiscoveryService : MonoBehaviour
    {
        private const int BroadcastPort = 47777;
        private const string MagicHeader = "THAI_MONOPOLY_LAN|";

        public List<LanRoomInfo> DiscoveredRooms { get; } = new List<LanRoomInfo>();
        public event Action OnRoomsUpdated;

        private UdpClient _broadcastClient;
        private UdpClient _listenClient;
        private Thread _listenThread;
        private volatile bool _isListening;
        private bool _isBroadcasting;
        private string _broadcastRoomName = "ห้องเกมเศรษฐี";
        private ushort _broadcastGamePort = 7777;
        private int _broadcastPlayerCount = 1;
        private float _nextBroadcastTime;

        private readonly Queue<LanRoomInfo> _incomingQueue = new Queue<LanRoomInfo>();
        private readonly object _queueLock = new object();

        public void StartBroadcasting(string roomName, ushort gamePort, int playerCount)
        {
            StopBroadcasting();
            _broadcastRoomName = string.IsNullOrWhiteSpace(roomName) ? "ห้องเกมเศรษฐี" : roomName;
            _broadcastGamePort = gamePort;
            _broadcastPlayerCount = playerCount;
            _broadcastClient = new UdpClient { EnableBroadcast = true };
            _isBroadcasting = true;
            _nextBroadcastTime = 0f;
        }

        public void UpdateBroadcastPlayerCount(int count)
        {
            _broadcastPlayerCount = count;
        }

        public void StopBroadcasting()
        {
            _isBroadcasting = false;
            if (_broadcastClient != null)
            {
                try { _broadcastClient.Close(); } catch { }
                _broadcastClient = null;
            }
        }

        public void StartListening()
        {
            if (_isListening) return;
            try
            {
                _listenClient = new UdpClient();
                _listenClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _listenClient.Client.Bind(new IPEndPoint(IPAddress.Any, BroadcastPort));
                _isListening = true;
                _listenThread = new Thread(ListenLoop) { IsBackground = true };
                _listenThread.Start();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LanDiscovery] Could not start listening on UDP {BroadcastPort}: {ex.Message}");
            }
        }

        public void StopListening()
        {
            _isListening = false;
            if (_listenClient != null)
            {
                try { _listenClient.Close(); } catch { }
                _listenClient = null;
            }
        }

        private void ListenLoop()
        {
            var remoteEp = new IPEndPoint(IPAddress.Any, 0);
            while (_isListening && _listenClient != null)
            {
                try
                {
                    byte[] data = _listenClient.Receive(ref remoteEp);
                    string msg = Encoding.UTF8.GetString(data);
                    if (!msg.StartsWith(MagicHeader)) continue;

                    string[] parts = msg.Substring(MagicHeader.Length).Split('|');
                    if (parts.Length >= 3 && ushort.TryParse(parts[1], out ushort port) && int.TryParse(parts[2], out int count))
                    {
                        var info = new LanRoomInfo
                        {
                            RoomName = parts[0],
                            HostIp = remoteEp.Address.ToString(),
                            Port = port,
                            PlayerCount = count
                        };
                        lock (_queueLock)
                        {
                            _incomingQueue.Enqueue(info);
                        }
                    }
                }
                catch
                {
                    if (!_isListening) break;
                }
            }
        }

        private void Update()
        {
            if (_isBroadcasting && _broadcastClient != null && Time.realtimeSinceStartup >= _nextBroadcastTime)
            {
                _nextBroadcastTime = Time.realtimeSinceStartup + 1.5f;
                try
                {
                    string payload = $"{MagicHeader}{_broadcastRoomName}|{_broadcastGamePort}|{_broadcastPlayerCount}";
                    byte[] bytes = Encoding.UTF8.GetBytes(payload);
                    _broadcastClient.Send(bytes, bytes.Length, new IPEndPoint(IPAddress.Broadcast, BroadcastPort));
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LanDiscovery] Broadcast error: {ex.Message}");
                }
            }

            bool changed = false;
            lock (_queueLock)
            {
                while (_incomingQueue.Count > 0)
                {
                    var item = _incomingQueue.Dequeue();
                    item.LastSeenRealtime = Time.realtimeSinceStartup;
                    int existingIdx = DiscoveredRooms.FindIndex(r => r.HostIp == item.HostIp && r.Port == item.Port);
                    if (existingIdx >= 0)
                        DiscoveredRooms[existingIdx] = item;
                    else
                        DiscoveredRooms.Add(item);
                    changed = true;
                }
            }

            for (int i = DiscoveredRooms.Count - 1; i >= 0; i--)
            {
                if (Time.realtimeSinceStartup - DiscoveredRooms[i].LastSeenRealtime > 6f)
                {
                    DiscoveredRooms.RemoveAt(i);
                    changed = true;
                }
            }

            if (changed) OnRoomsUpdated?.Invoke();
        }

        private void OnDestroy()
        {
            StopBroadcasting();
            StopListening();
        }
    }
}
