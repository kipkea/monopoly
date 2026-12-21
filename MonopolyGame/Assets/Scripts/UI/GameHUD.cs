using Monopoly.Game.AI;
using Monopoly.Game.Core;
using Monopoly.Game.Network;
using Monopoly.Game.View;
using Monopoly.Shared.Config;
using Monopoly.Shared.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Monopoly.Game.UI
{
    public class GameHUD : MonoBehaviour
    {
        private MonopolyGameManager _gm;
        private MonopolyNetworkManager _net;
        private CameraViewController _camCtrl;

        private GameObject _hudRoot;
        private Text _topInfoText;
        private Text _cameraBtnText;
        private Text _diceText;
        private Text _currentTileInfoText;
        private Text _logText;

        private readonly Image[] _playerCardBgs = new Image[4];
        private readonly Text[] _playerCardTexts = new Text[4];

        private Button _rollBtn;
        private Button _buyBtn;
        private Button _jailFineBtn;
        private Button _jailCardBtn;
        private Button _endTurnBtn;
        private Button _managePropsBtn;

        private GameObject _propModal;
        private RectTransform _propListContent;

        private GameObject _cardPopup;
        private Text _cardTitleText;
        private Text _cardDescText;
        private int _lastShownCardNonce;

        private GameObject _victoryPopup;
        private Text _victoryText;

        public void Initialize(Canvas canvas, MonopolyGameManager gm, MonopolyNetworkManager net, CameraViewController camCtrl)
        {
            _gm = gm;
            _net = net;
            _camCtrl = camCtrl;

            BuildHUD(canvas.transform);
            _gm.OnStateChanged += RefreshHUD;
            RefreshHUD(_gm.State);
        }

        private void BuildHUD(Transform canvasRoot)
        {
            _hudRoot = new GameObject("GameHUDRoot");
            _hudRoot.transform.SetParent(canvasRoot, false);
            var rt = _hudRoot.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // --- TOP BAR ---
            var topBar = ThaiUIFactory.CreatePanel(
                _hudRoot.transform, "TopBar",
                new Color(0.08f, 0.11f, 0.16f, 0.90f),
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -64), Vector2.zero);

            _topInfoText = ThaiUIFactory.CreateText(topBar.transform, "", 19, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            var topTxtRt = _topInfoText.GetComponent<RectTransform>();
            topTxtRt.anchorMin = new Vector2(0, 0);
            topTxtRt.anchorMax = new Vector2(0.60f, 1);
            topTxtRt.offsetMin = new Vector2(20, 0);
            topTxtRt.offsetMax = Vector2.zero;

            var topBtns = new GameObject("TopBtns");
            topBtns.transform.SetParent(topBar.transform, false);
            var tbRt = topBtns.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.60f, 0);
            tbRt.anchorMax = new Vector2(1, 1);
            tbRt.offsetMin = new Vector2(10, 10);
            tbRt.offsetMax = new Vector2(-16, -10);
            var tbHlg = topBtns.AddComponent<HorizontalLayoutGroup>();
            tbHlg.spacing = 10;
            tbHlg.childControlWidth = true;
            tbHlg.childControlHeight = true;

            var camBtn = ThaiUIFactory.CreateButton(topBtns.transform, "มุมมอง: 3D (กดสลับ 2D/3D)", new Color(0.20f, 0.48f, 0.72f), OnToggle2D3D, 15, 42);
            _cameraBtnText = camBtn.GetComponentInChildren<Text>();

            ThaiUIFactory.CreateButton(topBtns.transform, "รีเซ็ตกล้อง", new Color(0.26f, 0.32f, 0.40f), () => _camCtrl.ResetView(), 15, 42);
            ThaiUIFactory.CreateButton(topBtns.transform, "กลับหน้าหลัก", new Color(0.58f, 0.22f, 0.22f), () => _gm.ReturnToLobby(), 15, 42);

            // --- LEFT PANEL: 4 PLAYERS ---
            var leftPanel = ThaiUIFactory.CreatePanel(
                _hudRoot.transform, "PlayersPanel",
                new Color(0.08f, 0.11f, 0.16f, 0.82f),
                new Vector2(0, 0.18f), new Vector2(0, 1),
                new Vector2(14, 14), new Vector2(320, -78));

            var leftVlg = leftPanel.AddComponent<VerticalLayoutGroup>();
            leftVlg.padding = new RectOffset(10, 10, 10, 10);
            leftVlg.spacing = 10;
            leftVlg.childControlWidth = true;
            leftVlg.childControlHeight = true;

            for (int i = 0; i < 4; i++)
            {
                var card = new GameObject($"PlayerCard_{i}");
                card.transform.SetParent(leftPanel.transform, false);
                var bg = card.AddComponent<Image>();
                bg.color = new Color(0.14f, 0.18f, 0.24f, 0.95f);
                _playerCardBgs[i] = bg;

                var accent = new GameObject("Accent");
                accent.transform.SetParent(card.transform, false);
                accent.AddComponent<Image>().color = PlayerState.PlayerColors[i];
                var art = accent.GetComponent<RectTransform>();
                art.anchorMin = new Vector2(0, 0);
                art.anchorMax = new Vector2(0, 1);
                art.offsetMin = Vector2.zero;
                art.offsetMax = new Vector2(8, 0);

                var txt = ThaiUIFactory.CreateText(card.transform, "", 16, Color.white, TextAnchor.UpperLeft);
                var trt = txt.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(16, 8);
                trt.offsetMax = new Vector2(-10, -8);
                _playerCardTexts[i] = txt;
            }

            // --- RIGHT PANEL: ACTIONS + LOG ---
            var rightPanel = ThaiUIFactory.CreatePanel(
                _hudRoot.transform, "ActionPanel",
                new Color(0.08f, 0.11f, 0.16f, 0.88f),
                new Vector2(1, 0), new Vector2(1, 1),
                new Vector2(-360, 14), new Vector2(-14, -78));

            var rightVlg = rightPanel.AddComponent<VerticalLayoutGroup>();
            rightVlg.padding = new RectOffset(14, 14, 14, 14);
            rightVlg.spacing = 8;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandHeight = false;

            _diceText = ThaiUIFactory.CreateText(rightPanel.transform, "ลูกเต๋า: -", 20, new Color(0.98f, 0.85f, 0.30f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _diceText.gameObject.AddComponent<LayoutElement>().preferredHeight = 32;

            _currentTileInfoText = ThaiUIFactory.CreateText(rightPanel.transform, "", 15, new Color(0.88f, 0.92f, 0.98f), TextAnchor.MiddleCenter);
            _currentTileInfoText.gameObject.AddComponent<LayoutElement>().preferredHeight = 56;

            _rollBtn = ThaiUIFactory.CreateButton(rightPanel.transform, "🎲 ทอยลูกเต๋า (Roll Dice)", new Color(0.16f, 0.64f, 0.34f), () => _gm.RequestRollDice(), 18, 48);
            _buyBtn = ThaiUIFactory.CreateButton(rightPanel.transform, "🏠 ซื้อที่ดิน (Buy Property)", new Color(0.18f, 0.50f, 0.80f), () => _gm.RequestBuyCurrentTile(), 17, 44);
            _managePropsBtn = ThaiUIFactory.CreateButton(rightPanel.transform, "🏗️ สร้างบ้าน / จำนองที่ดิน", new Color(0.68f, 0.48f, 0.14f), OpenPropertyModal, 16, 42);
            _jailFineBtn = ThaiUIFactory.CreateButton(rightPanel.transform, "จ่ายค่าปรับออกจากคุก", new Color(0.72f, 0.36f, 0.16f), () => _gm.RequestPayJailFine(), 16, 40);
            _jailCardBtn = ThaiUIFactory.CreateButton(rightPanel.transform, "ใช้บัตรออกจากคุกฟรี", new Color(0.45f, 0.30f, 0.72f), () => _gm.RequestUseJailCard(), 16, 40);
            _endTurnBtn = ThaiUIFactory.CreateButton(rightPanel.transform, "⏭ จบเทิร์น (End Turn)", new Color(0.44f, 0.24f, 0.56f), () => _gm.RequestEndTurn(), 17, 44);

            var logHeader = ThaiUIFactory.CreateText(rightPanel.transform, "บันทึกเหตุการณ์:", 15, new Color(0.75f, 0.82f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Bold);
            logHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;

            var logBox = new GameObject("LogBox");
            logBox.transform.SetParent(rightPanel.transform, false);
            logBox.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.10f, 0.92f);
            var logLe = logBox.AddComponent<LayoutElement>();
            logLe.flexibleHeight = 1;
            logLe.minHeight = 160;

            _logText = ThaiUIFactory.CreateText(logBox.transform, "", 14, new Color(0.86f, 0.90f, 0.94f), TextAnchor.LowerLeft);
            var lrt = _logText.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(10, 8);
            lrt.offsetMax = new Vector2(-10, -8);

            BuildPropertyModal();
            BuildCardPopup();
            BuildVictoryPopup();
        }

        private void BuildPropertyModal()
        {
            _propModal = ThaiUIFactory.CreatePanel(
                _hudRoot.transform, "PropertyModal",
                new Color(0.08f, 0.10f, 0.15f, 0.96f),
                new Vector2(0.24f, 0.14f), new Vector2(0.76f, 0.86f),
                Vector2.zero, Vector2.zero);

            var vlg = _propModal.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 18, 18);
            vlg.spacing = 10;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            var header = ThaiUIFactory.CreateText(_propModal.transform, "จัดการทรัพย์สินของฉัน (สร้างบ้าน/โรงแรม และจำนอง)", 21, new Color(0.98f, 0.85f, 0.30f), TextAnchor.MiddleLeft, FontStyle.Bold);
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;

            var listArea = new GameObject("PropListArea");
            listArea.transform.SetParent(_propModal.transform, false);
            listArea.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.11f, 1f);
            listArea.AddComponent<LayoutElement>().flexibleHeight = 1;
            ThaiUIFactory.CreateScrollView(listArea.transform, out _propListContent);

            ThaiUIFactory.CreateButton(_propModal.transform, "ปิดหน้าต่าง", new Color(0.48f, 0.22f, 0.22f), () => _propModal.SetActive(false), 17, 44);
            _propModal.SetActive(false);
        }

        private void BuildCardPopup()
        {
            _cardPopup = ThaiUIFactory.CreatePanel(
                _hudRoot.transform, "CardPopup",
                new Color(0.14f, 0.16f, 0.24f, 0.97f),
                new Vector2(0.34f, 0.34f), new Vector2(0.66f, 0.66f),
                Vector2.zero, Vector2.zero);

            var vlg = _cardPopup.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 22, 22);
            vlg.spacing = 14;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            _cardTitleText = ThaiUIFactory.CreateText(_cardPopup.transform, "", 22, new Color(0.98f, 0.84f, 0.26f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _cardTitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;

            _cardDescText = ThaiUIFactory.CreateText(_cardPopup.transform, "", 18, Color.white, TextAnchor.MiddleCenter);
            _cardDescText.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;

            ThaiUIFactory.CreateButton(_cardPopup.transform, "ตกลง", new Color(0.18f, 0.56f, 0.36f), () => _cardPopup.SetActive(false), 18, 44);
            _cardPopup.SetActive(false);
        }

        private void BuildVictoryPopup()
        {
            _victoryPopup = ThaiUIFactory.CreatePanel(
                _hudRoot.transform, "VictoryPopup",
                new Color(0.09f, 0.14f, 0.22f, 0.97f),
                new Vector2(0.30f, 0.30f), new Vector2(0.70f, 0.70f),
                Vector2.zero, Vector2.zero);

            var vlg = _victoryPopup.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 28, 28);
            vlg.spacing = 18;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            _victoryText = ThaiUIFactory.CreateText(_victoryPopup.transform, "", 28, new Color(0.98f, 0.86f, 0.28f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _victoryText.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;

            ThaiUIFactory.CreateButton(_victoryPopup.transform, "กลับไปหน้า Lobby", new Color(0.18f, 0.56f, 0.36f), () =>
            {
                _victoryPopup.SetActive(false);
                _gm.ReturnToLobby();
            }, 20, 52);

            _victoryPopup.SetActive(false);
        }

        private void OnToggle2D3D()
        {
            _camCtrl.Toggle2D3D();
            if (_cameraBtnText != null)
                _cameraBtnText.text = _camCtrl.Is2DMode ? "มุมมอง: 2D (กดสลับ 3D)" : "มุมมอง: 3D (กดสลับ 2D)";
        }

        private void OpenPropertyModal()
        {
            _propModal.SetActive(true);
            RefreshPropertyModal();
        }

        private void RefreshPropertyModal()
        {
            if (!_propModal.activeSelf || _gm?.State == null) return;
            for (int i = _propListContent.childCount - 1; i >= 0; i--)
                Destroy(_propListContent.GetChild(i).gameObject);

            int pid = _gm.State.CurrentPlayerId;
            bool canAct = _gm.CanLocalPlayerControl(pid) && _gm.State.Phase == TurnPhase.ActionPhase;
            int ownedCount = 0;

            for (int i = 0; i < 40; i++)
            {
                var prop = _gm.State.Properties[i];
                if (prop.OwnerId != pid) continue;
                ownedCount++;

                int tileIdx = i;
                var tile = _gm.Config.Tiles[i];
                var row = new GameObject($"PropRow_{i}");
                row.transform.SetParent(_propListContent, false);
                row.AddComponent<Image>().color = new Color(0.14f, 0.17f, 0.23f, 1f);
                row.AddComponent<LayoutElement>().preferredHeight = 52;

                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(10, 10, 6, 6);
                hlg.spacing = 8;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;

                string bld = prop.IsMortgaged ? "[จำนอง]" :
                             prop.HouseCount >= 5 ? "[โรงแรม]" :
                             prop.HouseCount > 0 ? $"[บ้าน {prop.HouseCount}]" : "";

                var lbl = ThaiUIFactory.CreateText(row.transform, $"{tile.Name} {bld}", 16, Color.white, TextAnchor.MiddleLeft);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

                var buildBtn = ThaiUIFactory.CreateButton(row.transform, $"สร้าง (+{_gm.FormatMoney(tile.HouseCost)})", new Color(0.18f, 0.58f, 0.32f), () =>
                {
                    _gm.RequestBuildHouse(tileIdx);
                    RefreshPropertyModal();
                }, 14, 38);
                buildBtn.GetComponent<LayoutElement>().preferredWidth = 155;
                buildBtn.interactable = canAct && _gm.CanBuildHouse(pid, tileIdx);

                string mLabel = prop.IsMortgaged
                    ? $"ไถ่ถอน ({_gm.FormatMoney(_gm.GetUnmortgageCost(tileIdx))})"
                    : $"จำนอง (+{_gm.FormatMoney(_gm.GetMortgageValue(tileIdx))})";
                var mortBtn = ThaiUIFactory.CreateButton(row.transform, mLabel, new Color(0.62f, 0.42f, 0.16f), () =>
                {
                    _gm.RequestMortgageToggle(tileIdx);
                    RefreshPropertyModal();
                }, 14, 38);
                mortBtn.GetComponent<LayoutElement>().preferredWidth = 175;
                mortBtn.interactable = canAct && (prop.IsMortgaged ? _gm.CanUnmortgage(pid, tileIdx) : _gm.CanMortgage(pid, tileIdx));
            }

            if (ownedCount == 0)
            {
                var empty = ThaiUIFactory.CreateText(_propListContent, "คุณยังไม่มีที่ดินในครอบครอง", 16, new Color(0.7f, 0.75f, 0.82f), TextAnchor.MiddleCenter);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
            }
        }

        private void RefreshHUD(GameSnapshot state)
        {
            if (_hudRoot == null || state == null) return;
            bool inMatch = state.Phase != TurnPhase.Lobby;
            _hudRoot.SetActive(inMatch);
            if (!inMatch) return;

            var curPlayer = state.Players[state.CurrentPlayerId];
            string relayTag = !string.IsNullOrEmpty(_net.ActiveRelayJoinCode) ? $"  |  Relay Code: {_net.ActiveRelayJoinCode}" : "";
            _topInfoText.text = $"{_gm.Config.GameTitle}  |  เทิร์นที่ {state.TurnNumber}  |  กองกลาง: {_gm.FormatMoney(state.FreeParkingPot)}{relayTag}";

            // Refresh 4 Player Cards
            for (int i = 0; i < 4; i++)
            {
                var p = state.Players[i];
                _playerCardBgs[i].gameObject.SetActive(p.IsActive);
                if (!p.IsActive) continue;

                bool isTurn = (i == state.CurrentPlayerId && state.Phase != TurnPhase.GameOver);
                _playerCardBgs[i].color = isTurn
                    ? new Color(0.22f, 0.30f, 0.42f, 0.98f)
                    : new Color(0.13f, 0.16f, 0.22f, 0.90f);

                int propCount = 0;
                for (int t = 0; t < 40; t++) if (state.Properties[t].OwnerId == i) propCount++;

                string role = p.IsAI ? p.Difficulty.ToThaiLabel() : "คนเล่น";
                string status = p.IsBankrupt ? " [ล้มละลาย]" : p.InJail ? " [ติดคุก]" : isTurn ? " ◀ เทิร์นนี้" : "";
                string tileName = _gm.Config.Tiles[Mathf.Clamp(p.TileIndex, 0, 39)].Name;

                _playerCardTexts[i].text =
                    $"<b>{p.Name}</b> ({role}){status}\n" +
                    $"เงินสด: {_gm.FormatMoney(p.Money)}  |  ที่ดิน: {propCount}\n" +
                    $"ตำแหน่ง: {tileName}";
            }

            // Dice & Current Tile
            _diceText.text = state.LastDice1 > 0
                ? $"ลูกเต๋า: [{state.LastDice1}] + [{state.LastDice2}] = {state.LastDice1 + state.LastDice2}"
                : "พร้อมทอยลูกเต๋า";

            var curTile = _gm.Config.Tiles[Mathf.Clamp(curPlayer.TileIndex, 0, 39)];
            var curProp = state.Properties[Mathf.Clamp(curPlayer.TileIndex, 0, 39)];
            string ownerTxt = curProp.OwnerId >= 0 ? $"เจ้าของ: {state.Players[curProp.OwnerId].Name}" : (curTile.Price > 0 ? $"ว่าง (ราคา {_gm.FormatMoney(curTile.Price)})" : "");
            _currentTileInfoText.text = $"เทิร์นของ: {curPlayer.Name}\nช่องปัจจุบัน: {curTile.Name} {ownerTxt}";

            // Buttons state
            bool canControl = _gm.CanLocalPlayerControl(curPlayer.PlayerId);
            _rollBtn.interactable = canControl && state.Phase == TurnPhase.WaitingToRoll;
            _buyBtn.interactable = canControl && state.Phase == TurnPhase.ActionPhase && _gm.CanBuyTile(curPlayer.PlayerId, curPlayer.TileIndex);
            _managePropsBtn.interactable = canControl && state.Phase == TurnPhase.ActionPhase;
            _jailFineBtn.gameObject.SetActive(curPlayer.InJail);
            _jailFineBtn.interactable = canControl && state.Phase == TurnPhase.WaitingToRoll && curPlayer.Money >= _gm.Config.Rules.JailFine;
            _jailCardBtn.gameObject.SetActive(curPlayer.InJail && curPlayer.GetOutOfJailCards > 0);
            _jailCardBtn.interactable = canControl && state.Phase == TurnPhase.WaitingToRoll;
            _endTurnBtn.interactable = canControl && state.Phase == TurnPhase.ActionPhase;

            // Logs
            if (state.RecentLogs != null)
                _logText.text = string.Join("\n", state.RecentLogs);

            // Card popup
            if (state.LastCardNonce > _lastShownCardNonce && !string.IsNullOrEmpty(state.LastCardTitle))
            {
                _lastShownCardNonce = state.LastCardNonce;
                _cardTitleText.text = state.LastCardTitle;
                _cardDescText.text = state.LastCardDescription;
                _cardPopup.SetActive(true);
            }

            // Victory popup
            if (state.Phase == TurnPhase.GameOver)
            {
                string winner = state.WinnerPlayerId >= 0 ? state.Players[state.WinnerPlayerId].Name : "ไม่มี";
                _victoryText.text = $"🏆 จบเกมแล้ว!\nผู้ชนะคือ\n{winner}";
                _victoryPopup.SetActive(true);
            }

            if (_propModal.activeSelf) RefreshPropertyModal();
        }
    }
}
