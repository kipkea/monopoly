using System;
using Monopoly.Game.AI;
using Monopoly.Game.Core;
using Monopoly.Game.Network;
using Monopoly.Shared.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Monopoly.Game.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        private MonopolyGameManager _gm;
        private MonopolyNetworkManager _net;
        private LanDiscoveryService _lan;

        private GameObject _rootPanel;
        private Text _titleText;
        private Text _statusText;
        private InputField _roomNameInput;
        private InputField _ipInput;
        private InputField _portInput;
        private InputField _relayCodeInput;
        private RectTransform _lanListContent;

        private readonly InputField[] _slotNameInputs = new InputField[4];
        private readonly Text[] _slotTypeLabels = new Text[4];

        public void Initialize(Canvas canvas, MonopolyGameManager gm, MonopolyNetworkManager net, LanDiscoveryService lan)
        {
            _gm = gm;
            _net = net;
            _lan = lan;

            BuildUI(canvas.transform);

            _gm.OnStateChanged += OnStateChanged;
            _gm.OnConfigReloaded += cfg => { if (_titleText != null) _titleText.text = cfg.GameTitle; };
            _net.OnStatusChanged += status => { if (_statusText != null) _statusText.text = "สถานะ: " + status; };
            _lan.OnRoomsUpdated += RefreshLanRoomList;
            _lan.StartListening();

            RefreshSlotUI();
            RefreshLanRoomList();
        }

        private void BuildUI(Transform canvasRoot)
        {
            _rootPanel = ThaiUIFactory.CreatePanel(
                canvasRoot, "MainMenuPanel",
                new Color(0.06f, 0.08f, 0.12f, 0.92f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Header
            var header = ThaiUIFactory.CreatePanel(
                _rootPanel.transform, "Header",
                new Color(0.10f, 0.14f, 0.22f, 1f),
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -90), Vector2.zero);

            _titleText = ThaiUIFactory.CreateText(header.transform, _gm.Config.GameTitle, 32, new Color(0.98f, 0.84f, 0.30f), TextAnchor.MiddleLeft, FontStyle.Bold);
            var titleRt = _titleText.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0, 0);
            titleRt.anchorMax = new Vector2(0.7f, 1);
            titleRt.offsetMin = new Vector2(30, 0);
            titleRt.offsetMax = Vector2.zero;

            var reloadBtn = ThaiUIFactory.CreateButton(header.transform, "โหลดค่าจาก Admin ใหม่", new Color(0.22f, 0.45f, 0.65f), () => _gm.ReloadConfigFromDisk(), 16, 44);
            var reloadRt = reloadBtn.GetComponent<RectTransform>();
            reloadRt.anchorMin = new Vector2(1, 0.5f);
            reloadRt.anchorMax = new Vector2(1, 0.5f);
            reloadRt.pivot = new Vector2(1, 0.5f);
            reloadRt.sizeDelta = new Vector2(240, 46);
            reloadRt.anchoredPosition = new Vector2(-30, 0);

            // Left Column: 4-Player Lobby Configuration
            var leftCard = ThaiUIFactory.CreatePanel(
                _rootPanel.transform, "PlayerSetupCard",
                new Color(0.11f, 0.14f, 0.20f, 0.96f),
                new Vector2(0.04f, 0.12f), new Vector2(0.50f, 0.86f),
                Vector2.zero, Vector2.zero);

            var leftVlg = leftCard.AddComponent<VerticalLayoutGroup>();
            leftVlg.padding = new RectOffset(22, 22, 20, 20);
            leftVlg.spacing = 14;
            leftVlg.childControlWidth = true;
            leftVlg.childControlHeight = true;
            leftVlg.childForceExpandHeight = false;

            var pHeader = ThaiUIFactory.CreateText(leftCard.transform, "ตั้งค่าผู้เล่น (สูงสุด 4 คน — เลือกคนหรือ AI 3 ระดับ)", 22, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            pHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;

            for (int i = 0; i < 4; i++)
            {
                int slotIdx = i;
                var row = new GameObject($"PlayerSlot_{i}");
                row.transform.SetParent(leftCard.transform, false);
                var rowBg = row.AddComponent<Image>();
                rowBg.color = new Color(0.16f, 0.19f, 0.26f, 1f);
                row.AddComponent<LayoutElement>().preferredHeight = 64;

                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(12, 12, 10, 10);
                hlg.spacing = 12;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;

                // Color badge
                var badge = new GameObject("ColorBadge");
                badge.transform.SetParent(row.transform, false);
                badge.AddComponent<Image>().color = PlayerState.PlayerColors[i];
                var badgeLe = badge.AddComponent<LayoutElement>();
                badgeLe.preferredWidth = 18;
                badgeLe.flexibleWidth = 0;

                // Player Name Input
                var nameInput = ThaiUIFactory.CreateInputField(row.transform, _gm.State.Players[i].Name, $"ชื่อผู้เล่น {i + 1}", 42);
                nameInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
                nameInput.onEndEdit.AddListener(val =>
                {
                    if (!string.IsNullOrWhiteSpace(val))
                        _gm.State.Players[slotIdx].Name = val.Trim();
                });
                _slotNameInputs[i] = nameInput;

                // Cycle Type Button (Human -> AI Easy -> AI Medium -> AI Hard -> Off)
                var typeBtn = ThaiUIFactory.CreateButton(row.transform, "คนเล่น", new Color(0.24f, 0.36f, 0.56f), () => CycleSlotType(slotIdx), 16, 42);
                var typeLe = typeBtn.GetComponent<LayoutElement>();
                typeLe.preferredWidth = 190;
                typeLe.flexibleWidth = 0;
                _slotTypeLabels[i] = typeBtn.GetComponentInChildren<Text>();
            }

            var startBtn = ThaiUIFactory.CreateButton(leftCard.transform, "▶  เริ่มเกม (Start Match)", new Color(0.16f, 0.66f, 0.34f), () => _gm.StartMatch(), 24, 62);
            startBtn.GetComponent<LayoutElement>().preferredHeight = 62;

            _statusText = ThaiUIFactory.CreateText(leftCard.transform, "สถานะ: ออฟไลน์ (พร้อมเล่นคนเดียว / Hotseat)", 16, new Color(0.75f, 0.88f, 1f), TextAnchor.MiddleLeft);
            _statusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;

            // Right Column: LAN & Internet Multiplayer
            var rightCard = ThaiUIFactory.CreatePanel(
                _rootPanel.transform, "NetworkCard",
                new Color(0.11f, 0.14f, 0.20f, 0.96f),
                new Vector2(0.52f, 0.12f), new Vector2(0.96f, 0.86f),
                Vector2.zero, Vector2.zero);

            var rightVlg = rightCard.AddComponent<VerticalLayoutGroup>();
            rightVlg.padding = new RectOffset(22, 22, 20, 20);
            rightVlg.spacing = 10;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandHeight = false;

            var netHeader = ThaiUIFactory.CreateText(rightCard.transform, "ระบบออนไลน์: LAN & Internet (Unity Netcode)", 22, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            netHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;

            // LAN Host Row
            var lanRow = CreateHorizontalRow(rightCard.transform, 42);
            _roomNameInput = ThaiUIFactory.CreateInputField(lanRow, "ห้องเกมเศรษฐี LAN", "ชื่อห้อง LAN", 40);
            _roomNameInput.GetComponent<LayoutElement>().flexibleWidth = 1;
            _portInput = ThaiUIFactory.CreateInputField(lanRow, "7777", "Port", 40, InputField.ContentType.IntegerNumber);
            _portInput.GetComponent<LayoutElement>().preferredWidth = 90;
            var hostLanBtn = ThaiUIFactory.CreateButton(lanRow, "สร้างห้อง LAN", new Color(0.18f, 0.54f, 0.78f), OnHostLanClicked, 16, 40);
            hostLanBtn.GetComponent<LayoutElement>().preferredWidth = 150;

            // Direct IP Join Row (Works for LAN & Internet Port Forward)
            var ipRow = CreateHorizontalRow(rightCard.transform, 42);
            _ipInput = ThaiUIFactory.CreateInputField(ipRow, "127.0.0.1", "IP ปลายทาง (LAN หรือ Public IP)", 40);
            _ipInput.GetComponent<LayoutElement>().flexibleWidth = 1;
            var joinIpBtn = ThaiUIFactory.CreateButton(ipRow, "เข้าด้วย IP", new Color(0.28f, 0.48f, 0.72f), OnJoinIpClicked, 16, 40);
            joinIpBtn.GetComponent<LayoutElement>().preferredWidth = 150;

            // Internet Unity Relay Row
            var relayLabel = ThaiUIFactory.CreateText(rightCard.transform, "เล่นผ่าน Internet ด้วย Unity Relay (ไม่ต้อง Forward Port):", 15, new Color(0.85f, 0.88f, 0.95f));
            relayLabel.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;

            var relayRow = CreateHorizontalRow(rightCard.transform, 42);
            var hostRelayBtn = ThaiUIFactory.CreateButton(relayRow, "สร้างห้อง Internet (Relay)", new Color(0.56f, 0.30f, 0.78f), OnHostRelayClicked, 15, 40);
            hostRelayBtn.GetComponent<LayoutElement>().preferredWidth = 220;
            _relayCodeInput = ThaiUIFactory.CreateInputField(relayRow, "", "กรอก Join Code", 40);
            _relayCodeInput.GetComponent<LayoutElement>().flexibleWidth = 1;
            var joinRelayBtn = ThaiUIFactory.CreateButton(relayRow, "เข้าร่วม", new Color(0.46f, 0.28f, 0.68f), OnJoinRelayClicked, 15, 40);
            joinRelayBtn.GetComponent<LayoutElement>().preferredWidth = 100;

            var disconnectBtn = ThaiUIFactory.CreateButton(rightCard.transform, "ตัดการเชื่อมต่อ / กลับโหมดออฟไลน์", new Color(0.45f, 0.22f, 0.24f), () => _net.ShutdownNetwork(), 15, 36);
            disconnectBtn.GetComponent<LayoutElement>().preferredHeight = 36;

            // Auto-discovered LAN Rooms
            var discoveredLabel = ThaiUIFactory.CreateText(rightCard.transform, "ห้อง LAN ที่ค้นพบอัตโนมัติ (คลิกเพื่อเข้าร่วม):", 16, new Color(0.95f, 0.85f, 0.45f), TextAnchor.MiddleLeft, FontStyle.Bold);
            discoveredLabel.gameObject.AddComponent<LayoutElement>().preferredHeight = 28;

            var listBox = new GameObject("LanListBox");
            listBox.transform.SetParent(rightCard.transform, false);
            listBox.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.14f, 1f);
            var listLe = listBox.AddComponent<LayoutElement>();
            listLe.preferredHeight = 220;
            listLe.flexibleHeight = 1;

            ThaiUIFactory.CreateScrollView(listBox.transform, out _lanListContent);
        }

        private Transform CreateHorizontalRow(Transform parent, float height)
        {
            var go = new GameObject("Row");
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().preferredHeight = height;
            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            return go.transform;
        }

        private void CycleSlotType(int idx)
        {
            if (!_gm.IsAuthoritative) return;
            var p = _gm.State.Players[idx];

            if (!p.IsActive)
            {
                p.IsActive = true;
                p.IsAI = false;
            }
            else if (!p.IsAI)
            {
                p.IsAI = true;
                p.Difficulty = AIDifficulty.Easy;
            }
            else if (p.Difficulty == AIDifficulty.Easy)
            {
                p.Difficulty = AIDifficulty.Medium;
            }
            else if (p.Difficulty == AIDifficulty.Medium)
            {
                p.Difficulty = AIDifficulty.Hard;
            }
            else
            {
                if (idx >= 2) p.IsActive = false; // Always keep at least slots 0 & 1 active
                else p.IsAI = false;
            }

            RefreshSlotUI();
            if (_net.IsHost) _net.BroadcastSnapshotToClients(JsonUtility.ToJson(_gm.State));
        }

        private void RefreshSlotUI()
        {
            if (_gm?.State?.Players == null) return;
            for (int i = 0; i < 4; i++)
            {
                var p = _gm.State.Players[i];
                if (_slotNameInputs[i] != null && !_slotNameInputs[i].isFocused)
                    _slotNameInputs[i].text = p.Name;

                if (_slotTypeLabels[i] != null)
                {
                    if (!p.IsActive) _slotTypeLabels[i].text = "ปิดช่อง (Off)";
                    else if (!p.IsAI) _slotTypeLabels[i].text = "คนเล่น (Human)";
                    else _slotTypeLabels[i].text = p.Difficulty.ToThaiLabel();
                }
            }
        }

        private void RefreshLanRoomList()
        {
            if (_lanListContent == null) return;
            for (int i = _lanListContent.childCount - 1; i >= 0; i--)
                Destroy(_lanListContent.GetChild(i).gameObject);

            if (_lan.DiscoveredRooms.Count == 0)
            {
                var empty = ThaiUIFactory.CreateText(_lanListContent, "  กำลังค้นหาห้อง LAN ในเครือข่ายเดียวกัน...", 15, new Color(0.65f, 0.70f, 0.78f), TextAnchor.MiddleLeft);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;
                return;
            }

            foreach (var room in _lan.DiscoveredRooms)
            {
                var r = room;
                string label = $"{r.RoomName}  —  {r.HostIp}:{r.Port}  ({r.PlayerCount}/4 คน)";
                ThaiUIFactory.CreateButton(_lanListContent, label, new Color(0.18f, 0.34f, 0.48f), () =>
                {
                    _net.JoinDirectIp(r.HostIp, r.Port);
                }, 15, 42);
            }
        }

        private ushort GetPort()
        {
            return ushort.TryParse(_portInput?.text, out ushort p) && p > 0 ? p : (ushort)7777;
        }

        private void OnHostLanClicked()
        {
            _net.StartLanHost(_roomNameInput.text, GetPort());
        }

        private void OnJoinIpClicked()
        {
            _net.JoinDirectIp(_ipInput.text, GetPort());
        }

        private async void OnHostRelayClicked()
        {
            string code = await _net.StartRelayHostAsync(3);
            if (!string.IsNullOrEmpty(code) && _relayCodeInput != null)
                _relayCodeInput.text = code;
        }

        private async void OnJoinRelayClicked()
        {
            await _net.JoinRelayByCodeAsync(_relayCodeInput.text);
        }

        private void OnStateChanged(GameSnapshot state)
        {
            if (_rootPanel != null)
                _rootPanel.SetActive(state.Phase == TurnPhase.Lobby);
            RefreshSlotUI();
        }
    }
}
