using System;
using System.Collections.Generic;
using Monopoly.Shared.Config;
using Monopoly.Shared.Storage;
using Monopoly.Shared.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Monopoly.Admin
{
    public class AdminStudioUI : MonoBehaviour
    {
        private GameConfig _config;
        private ModelPreviewStage _previewStage;

        private Text _statusText;
        private readonly GameObject[] _tabPanels = new GameObject[4];
        private readonly Image[] _tabBtnBgs = new Image[4];

        // Tab 1: Rules
        private RectTransform _rulesContent;

        // Tab 2: Tiles
        private RectTransform _tilesListContent;
        private RectTransform _tileDetailContent;
        private int _selectedTileIndex = 1;

        // Tab 3: Cards
        private RectTransform _cardsListContent;
        private RectTransform _cardDetailContent;
        private bool _editingChanceDeck = true;
        private int _selectedCardIndex = 0;

        // Tab 4: 3D Models
        private RectTransform _modelKeysContent;
        private RectTransform _modelEditorContent;
        private string _selectedModelKey = StandardModelKeys.TokenPlayer0;

        public void Initialize(Canvas canvas, ModelPreviewStage previewStage)
        {
            _previewStage = previewStage;
            _config = ConfigStorageService.LoadConfig();

            BuildLayout(canvas.transform);
            SwitchTab(0);
            RefreshAllTabs();
        }

        private void BuildLayout(Transform canvasRoot)
        {
            var bg = ThaiUIFactory.CreatePanel(
                canvasRoot, "AdminBg",
                new Color(0.07f, 0.09f, 0.13f, 1f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // --- TOP BAR ---
            var topBar = ThaiUIFactory.CreatePanel(
                bg.transform, "TopBar",
                new Color(0.11f, 0.14f, 0.21f, 1f),
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -76), Vector2.zero);

            var title = ThaiUIFactory.CreateText(topBar.transform, "Monopoly Admin Studio — ตั้งค่ากติกา เมือง การ์ด และโมเดล 3D", 24, new Color(0.98f, 0.84f, 0.28f), TextAnchor.MiddleLeft, FontStyle.Bold);
            var trt = title.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0, 0);
            trt.anchorMax = new Vector2(0.56f, 1);
            trt.offsetMin = new Vector2(22, 0);
            trt.offsetMax = Vector2.zero;

            var topActions = new GameObject("TopActions");
            topActions.transform.SetParent(topBar.transform, false);
            var tart = topActions.AddComponent<RectTransform>();
            tart.anchorMin = new Vector2(0.56f, 0);
            tart.anchorMax = new Vector2(1, 1);
            tart.offsetMin = new Vector2(8, 14);
            tart.offsetMax = new Vector2(-18, -14);
            var topHlg = topActions.AddComponent<HorizontalLayoutGroup>();
            topHlg.spacing = 10;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;

            ThaiUIFactory.CreateButton(topActions.transform, "💾 บันทึก (Save Config)", new Color(0.16f, 0.62f, 0.34f), OnSaveClicked, 16, 44);
            ThaiUIFactory.CreateButton(topActions.transform, "🔄 โหลดใหม่", new Color(0.20f, 0.46f, 0.72f), OnReloadClicked, 16, 44);
            ThaiUIFactory.CreateButton(topActions.transform, "⚠ รีเซ็ตค่าเริ่มต้น", new Color(0.62f, 0.24f, 0.24f), OnResetClicked, 16, 44);

            // --- TAB BAR ---
            var tabBar = ThaiUIFactory.CreatePanel(
                bg.transform, "TabBar",
                new Color(0.09f, 0.11f, 0.16f, 1f),
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -130), new Vector2(0, -76));

            var tabHlg = tabBar.AddComponent<HorizontalLayoutGroup>();
            tabHlg.padding = new RectOffset(18, 18, 6, 6);
            tabHlg.spacing = 10;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;

            string[] tabTitles =
            {
                "1. กติกาเกม (Rules)",
                "2. เมืองและกระดาน 40 ช่อง (Cities)",
                "3. การ์ดเสี่ยงดวง/หีบสมบัติ (Cards)",
                "4. เปลี่ยนโมเดล 3D (AssetBundles)"
            };

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var btn = ThaiUIFactory.CreateButton(tabBar.transform, tabTitles[i], new Color(0.18f, 0.22f, 0.30f), () => SwitchTab(idx), 16, 40);
                _tabBtnBgs[i] = btn.GetComponent<Image>();
            }

            // --- CONTENT AREA ---
            var contentArea = ThaiUIFactory.CreatePanel(
                bg.transform, "ContentArea",
                new Color(0.07f, 0.09f, 0.13f, 1f),
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(16, 44), new Vector2(-16, -138));

            BuildRulesTab(contentArea.transform);
            BuildTilesTab(contentArea.transform);
            BuildCardsTab(contentArea.transform);
            BuildModelsTab(contentArea.transform);

            // --- STATUS BAR ---
            var statusBar = ThaiUIFactory.CreatePanel(
                bg.transform, "StatusBar",
                new Color(0.10f, 0.13f, 0.19f, 1f),
                new Vector2(0, 0), new Vector2(1, 0),
                Vector2.zero, new Vector2(0, 38));

            _statusText = ThaiUIFactory.CreateText(statusBar.transform, $"โฟลเดอร์ข้อมูลร่วม (SharedData): {ConfigStorageService.GetSharedDataDirectory()}", 14, new Color(0.75f, 0.88f, 1f), TextAnchor.MiddleLeft);
            var srt = _statusText.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(18, 0);
            srt.offsetMax = new Vector2(-18, 0);
        }

        private void SwitchTab(int tabIdx)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_tabPanels[i] != null) _tabPanels[i].SetActive(i == tabIdx);
                if (_tabBtnBgs[i] != null)
                    _tabBtnBgs[i].color = (i == tabIdx) ? new Color(0.20f, 0.50f, 0.78f) : new Color(0.18f, 0.22f, 0.30f);
            }

            if (tabIdx == 3)
                _previewStage?.ShowModel(_config, _selectedModelKey);
        }

        private void RefreshAllTabs()
        {
            RebuildRulesForm();
            RebuildTilesList();
            RebuildTileDetailForm();
            RebuildCardsList();
            RebuildCardDetailForm();
            RebuildModelKeysList();
            RebuildModelEditor();
        }

        // ======================== TAB 1: RULES ========================

        private void BuildRulesTab(Transform parent)
        {
            var panel = ThaiUIFactory.CreatePanel(parent, "Tab_Rules", new Color(0.10f, 0.13f, 0.18f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ThaiUIFactory.CreateScrollView(panel.transform, out _rulesContent);
            _tabPanels[0] = panel;
        }

        private void RebuildRulesForm()
        {
            ClearChildren(_rulesContent);
            var r = _config.Rules;

            AddSectionHeader(_rulesContent, "ตั้งค่าทั่วไปและกติกาเกมเศรษฐี");
            AddStringField(_rulesContent, "ชื่อเกม (Game Title):", _config.GameTitle, v => _config.GameTitle = v);
            AddStringField(_rulesContent, "สัญลักษณ์สกุลเงิน (Currency):", r.CurrencySymbol, v => r.CurrencySymbol = v);
            AddIntField(_rulesContent, "เงินเริ่มต้น (Starting Money):", r.StartingMoney, v => r.StartingMoney = v);
            AddIntField(_rulesContent, "เงินผ่านจุดเริ่มต้น (Pass GO Reward):", r.PassGoReward, v => r.PassGoReward = v);
            AddIntField(_rulesContent, "โบนัสตกช่องจุดเริ่มต้น (Land on GO):", r.LandOnGoBonus, v => r.LandOnGoBonus = v);
            AddIntField(_rulesContent, "ค่าปรับออกจากคุก (Jail Fine):", r.JailFine, v => r.JailFine = v);
            AddIntField(_rulesContent, "จำนวนเทิร์นติดคุกสูงสุด (Max Jail Turns):", r.MaxJailTurns, v => r.MaxJailTurns = Mathf.Max(1, v));
            AddIntField(_rulesContent, "ทอยดับเบิลติดกันเข้าคุก (Max Doubles):", r.MaxConsecutiveDoubles, v => r.MaxConsecutiveDoubles = Mathf.Max(2, v));
            AddIntField(_rulesContent, "จำนวนบ้านสูงสุดก่อนโรงแรม (Max Houses):", r.MaxHousesPerProperty, v => r.MaxHousesPerProperty = Mathf.Clamp(v, 1, 4));
            AddFloatField(_rulesContent, "ตัวคูณค่าผ่านทางเมื่อครบสี (Monopoly Multiplier):", r.MonopolyRentMultiplier, v => r.MonopolyRentMultiplier = Mathf.Max(1f, v));
            AddFloatField(_rulesContent, "อัตราจำนอง (Mortgage Rate 0.1-1.0):", r.MortgageRate, v => r.MortgageRate = Mathf.Clamp(v, 0.1f, 1f));
            AddFloatField(_rulesContent, "ดอกเบี้ยไถ่ถอน (Unmortgage Interest):", r.UnmortgageInterestRate, v => r.UnmortgageInterestRate = Mathf.Clamp(v, 0f, 1f));
            AddIntField(_rulesContent, "จำกัดจำนวนเทิร์น (0 = เล่นจนกว่าจะเหลือผู้ชนะคนเดียว):", r.MaxTurnsLimit, v => r.MaxTurnsLimit = Mathf.Max(0, v));

            ThaiUIFactory.CreateToggle(_rulesContent, "เก็บเงินภาษีและค่าปรับเข้ากองกลาง 'จอดรถฟรี' (Free Parking Pot)", r.CollectTaxInFreeParking, v => r.CollectTaxInFreeParking = v);
            ThaiUIFactory.CreateToggle(_rulesContent, "อนุญาตให้สร้างบ้านได้โดยไม่ต้องครองครบสี (Allow Build Without Monopoly)", r.AllowBuildWithoutFullMonopoly, v => r.AllowBuildWithoutFullMonopoly = v);
        }

        // ======================== TAB 2: TILES / CITIES ========================

        private void BuildTilesTab(Transform parent)
        {
            var panel = ThaiUIFactory.CreatePanel(parent, "Tab_Tiles", new Color(0.08f, 0.10f, 0.14f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var left = ThaiUIFactory.CreatePanel(panel.transform, "TilesList", new Color(0.10f, 0.13f, 0.18f, 1f), new Vector2(0, 0), new Vector2(0.36f, 1), Vector2.zero, new Vector2(-8, 0));
            ThaiUIFactory.CreateScrollView(left.transform, out _tilesListContent);

            var right = ThaiUIFactory.CreatePanel(panel.transform, "TileDetail", new Color(0.10f, 0.13f, 0.18f, 1f), new Vector2(0.36f, 0), new Vector2(1, 1), new Vector2(8, 0), Vector2.zero);
            ThaiUIFactory.CreateScrollView(right.transform, out _tileDetailContent);

            _tabPanels[1] = panel;
        }

        private void RebuildTilesList()
        {
            ClearChildren(_tilesListContent);
            for (int i = 0; i < _config.Tiles.Count; i++)
            {
                int idx = i;
                var t = _config.Tiles[i];
                Color btnCol = (idx == _selectedTileIndex) ? new Color(0.20f, 0.50f, 0.78f) : new Color(0.16f, 0.19f, 0.26f);
                string label = $"#{idx:00}  {t.Name}  ({t.Type})";
                ThaiUIFactory.CreateButton(_tilesListContent, label, btnCol, () =>
                {
                    _selectedTileIndex = idx;
                    RebuildTilesList();
                    RebuildTileDetailForm();
                }, 15, 38);
            }
        }

        private void RebuildTileDetailForm()
        {
            ClearChildren(_tileDetailContent);
            if (_selectedTileIndex < 0 || _selectedTileIndex >= _config.Tiles.Count) return;
            var t = _config.Tiles[_selectedTileIndex];

            AddSectionHeader(_tileDetailContent, $"แก้ไขช่อง #{t.Index:00} — ประเภท: {t.Type} (กลุ่มสี: {t.ColorGroup})");
            AddStringField(_tileDetailContent, "ชื่อเมือง / ชื่อช่อง:", t.Name, v => { t.Name = v; RebuildTilesList(); });
            AddIntField(_tileDetailContent, "ราคาซื้อ (Price):", t.Price, v => t.Price = Mathf.Max(0, v));
            AddIntField(_tileDetailContent, "ราคาสร้างบ้าน/โรงแรม (House Cost):", t.HouseCost, v => t.HouseCost = Mathf.Max(0, v));
            AddIntField(_tileDetailContent, "มูลค่าจำนอง (Mortgage Value):", t.MortgageValue, v => t.MortgageValue = Mathf.Max(0, v));
            AddIntField(_tileDetailContent, "ค่าภาษี (Tax Amount — สำหรับช่องภาษี):", t.TaxAmount, v => t.TaxAmount = Mathf.Max(0, v));

            if (t.Rents == null || t.Rents.Length < 6) t.Rents = new int[6];
            AddIntField(_tileDetailContent, "ค่าผ่านทางพื้นฐาน (Base Rent):", t.Rents[0], v => t.Rents[0] = v);
            AddIntField(_tileDetailContent, "ค่าผ่านทาง 1 บ้าน:", t.Rents[1], v => t.Rents[1] = v);
            AddIntField(_tileDetailContent, "ค่าผ่านทาง 2 บ้าน:", t.Rents[2], v => t.Rents[2] = v);
            AddIntField(_tileDetailContent, "ค่าผ่านทาง 3 บ้าน:", t.Rents[3], v => t.Rents[3] = v);
            AddIntField(_tileDetailContent, "ค่าผ่านทาง 4 บ้าน:", t.Rents[4], v => t.Rents[4] = v);
            AddIntField(_tileDetailContent, "ค่าผ่านทางโรงแรม (Hotel):", t.Rents[5], v => t.Rents[5] = v);

            AddStringField(_tileDetailContent, "สีแถบหัวเมืองแบบกำหนดเอง (Hex เช่น #FF6600):", t.CustomColorHex, v => t.CustomColorHex = v);
            AddStringField(_tileDetailContent, "รหัสโมเดล 3D เฉพาะเมือง (เช่น Tile_39):", t.CustomModelKey, v =>
            {
                t.CustomModelKey = v;
                if (!string.IsNullOrWhiteSpace(v))
                {
                    _config.GetOrCreateModelOverride(v.Trim());
                    RebuildModelKeysList();
                }
            });
        }

        // ======================== TAB 3: CARDS ========================

        private void BuildCardsTab(Transform parent)
        {
            var panel = ThaiUIFactory.CreatePanel(parent, "Tab_Cards", new Color(0.08f, 0.10f, 0.14f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var left = ThaiUIFactory.CreatePanel(panel.transform, "CardsLeft", new Color(0.10f, 0.13f, 0.18f, 1f), new Vector2(0, 0), new Vector2(0.38f, 1), Vector2.zero, new Vector2(-8, 0));
            ThaiUIFactory.CreateScrollView(left.transform, out _cardsListContent);

            var right = ThaiUIFactory.CreatePanel(panel.transform, "CardsRight", new Color(0.10f, 0.13f, 0.18f, 1f), new Vector2(0.38f, 0), new Vector2(1, 1), new Vector2(8, 0), Vector2.zero);
            ThaiUIFactory.CreateScrollView(right.transform, out _cardDetailContent);

            _tabPanels[2] = panel;
        }

        private List<CardConfig> GetActiveDeck() => _editingChanceDeck ? _config.ChanceCards : _config.CommunityChestCards;

        private void RebuildCardsList()
        {
            ClearChildren(_cardsListContent);

            var switchRow = CreateRow(_cardsListContent, 40);
            ThaiUIFactory.CreateButton(switchRow, "เสี่ยงดวง (Chance)", _editingChanceDeck ? new Color(0.22f, 0.52f, 0.78f) : new Color(0.20f, 0.24f, 0.30f), () =>
            {
                _editingChanceDeck = true;
                _selectedCardIndex = 0;
                RebuildCardsList();
                RebuildCardDetailForm();
            }, 15, 38);
            ThaiUIFactory.CreateButton(switchRow, "หีบสมบัติ (Community)", !_editingChanceDeck ? new Color(0.22f, 0.52f, 0.78f) : new Color(0.20f, 0.24f, 0.30f), () =>
            {
                _editingChanceDeck = false;
                _selectedCardIndex = 0;
                RebuildCardsList();
                RebuildCardDetailForm();
            }, 15, 38);

            var deck = GetActiveDeck();
            ThaiUIFactory.CreateButton(_cardsListContent, "+ เพิ่มการ์ดใหม่", new Color(0.16f, 0.58f, 0.32f), () =>
            {
                deck.Add(new CardConfig
                {
                    Deck = _editingChanceDeck ? CardDeckType.Chance : CardDeckType.CommunityChest,
                    Title = "การ์ดใหม่",
                    Description = "รับเงินรางวัล 500 บาท",
                    ActionType = CardActionType.GainMoney,
                    Value = 500
                });
                _selectedCardIndex = deck.Count - 1;
                RebuildCardsList();
                RebuildCardDetailForm();
            }, 15, 38);

            for (int i = 0; i < deck.Count; i++)
            {
                int idx = i;
                var c = deck[i];
                Color col = (idx == _selectedCardIndex) ? new Color(0.20f, 0.50f, 0.78f) : new Color(0.16f, 0.19f, 0.26f);
                ThaiUIFactory.CreateButton(_cardsListContent, $"{idx + 1}. {c.Title}", col, () =>
                {
                    _selectedCardIndex = idx;
                    RebuildCardsList();
                    RebuildCardDetailForm();
                }, 15, 36);
            }
        }

        private void RebuildCardDetailForm()
        {
            ClearChildren(_cardDetailContent);
            var deck = GetActiveDeck();
            if (_selectedCardIndex < 0 || _selectedCardIndex >= deck.Count) return;

            var card = deck[_selectedCardIndex];
            AddSectionHeader(_cardDetailContent, $"แก้ไขการ์ด: {card.Title} (Action: {card.ActionType})");
            AddStringField(_cardDetailContent, "หัวข้อการ์ด (Title):", card.Title, v => { card.Title = v; RebuildCardsList(); });
            AddStringField(_cardDetailContent, "คำอธิบาย (Description):", card.Description, v => card.Description = v);
            AddIntField(_cardDetailContent, "จำนวนเงิน / จำนวนก้าว (Value):", card.Value, v => card.Value = v);
            AddIntField(_cardDetailContent, "ค่าซ่อมโรงแรม (Secondary Value):", card.SecondaryValue, v => card.SecondaryValue = v);
            AddIntField(_cardDetailContent, "ช่องเป้าหมาย 0-39 (TargetTileIndex):", card.TargetTileIndex, v => card.TargetTileIndex = Mathf.Clamp(v, -1, 39));

            ThaiUIFactory.CreateButton(_cardDetailContent, "เปลี่ยนประเภทเอฟเฟกต์การ์ด (Cycle ActionType)", new Color(0.26f, 0.42f, 0.62f), () =>
            {
                int next = ((int)card.ActionType + 1) % Enum.GetValues(typeof(CardActionType)).Length;
                card.ActionType = (CardActionType)next;
                RebuildCardDetailForm();
            }, 15, 40);

            ThaiUIFactory.CreateButton(_cardDetailContent, "ลบการ์ดใบนี้", new Color(0.62f, 0.22f, 0.22f), () =>
            {
                deck.RemoveAt(_selectedCardIndex);
                _selectedCardIndex = Mathf.Clamp(_selectedCardIndex, 0, Mathf.Max(0, deck.Count - 1));
                RebuildCardsList();
                RebuildCardDetailForm();
            }, 15, 40);
        }

        // ======================== TAB 4: 3D MODELS (ASSETBUNDLES) ========================

        private void BuildModelsTab(Transform parent)
        {
            var panel = ThaiUIFactory.CreatePanel(parent, "Tab_Models", new Color(0.08f, 0.10f, 0.14f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Left: Object Keys
            var left = ThaiUIFactory.CreatePanel(panel.transform, "ModelKeys", new Color(0.10f, 0.13f, 0.18f, 1f), new Vector2(0, 0), new Vector2(0.26f, 1), Vector2.zero, new Vector2(-6, 0));
            ThaiUIFactory.CreateScrollView(left.transform, out _modelKeysContent);

            // Middle: AssetBundle & Transform Inspector
            var mid = ThaiUIFactory.CreatePanel(panel.transform, "ModelEditor", new Color(0.10f, 0.13f, 0.18f, 1f), new Vector2(0.26f, 0), new Vector2(0.64f, 1), new Vector2(6, 0), new Vector2(-6, 0));
            ThaiUIFactory.CreateScrollView(mid.transform, out _modelEditorContent);

            // Right: Live 3D Preview
            var right = ThaiUIFactory.CreatePanel(panel.transform, "ModelPreview", new Color(0.09f, 0.12f, 0.17f, 1f), new Vector2(0.64f, 0), new Vector2(1, 1), new Vector2(6, 0), Vector2.zero);
            var rvlg = right.AddComponent<VerticalLayoutGroup>();
            rvlg.padding = new RectOffset(12, 12, 12, 12);
            rvlg.spacing = 8;
            rvlg.childControlWidth = true;
            rvlg.childControlHeight = true;

            var pLabel = ThaiUIFactory.CreateText(right.transform, "ตัวอย่างโมเดล 3D แบบเรียลไทม์ (Live 3D Preview)", 17, new Color(0.98f, 0.85f, 0.30f), TextAnchor.MiddleCenter, FontStyle.Bold);
            pLabel.gameObject.AddComponent<LayoutElement>().preferredHeight = 32;

            var rawImgGo = new GameObject("PreviewRawImage");
            rawImgGo.transform.SetParent(right.transform, false);
            var rawImg = rawImgGo.AddComponent<RawImage>();
            rawImg.texture = _previewStage.PreviewTexture;
            rawImgGo.AddComponent<LayoutElement>().flexibleHeight = 1;

            ThaiUIFactory.CreateToggle(right.transform, "หมุนโมเดลอัตโนมัติ (Auto Rotate)", true, v => _previewStage.AutoRotate = v);

            _tabPanels[3] = panel;
        }

        private void RebuildModelKeysList()
        {
            ClearChildren(_modelKeysContent);
            AddSectionHeader(_modelKeysContent, "เลือก Object ในเกม");

            var allKeys = new List<string>(StandardModelKeys.AllStandardKeys);
            foreach (var ov in _config.ModelOverrides)
            {
                if (!string.IsNullOrWhiteSpace(ov.ObjectKey) && !allKeys.Contains(ov.ObjectKey))
                    allKeys.Add(ov.ObjectKey);
            }

            foreach (var key in allKeys)
            {
                string k = key;
                var ov = _config.GetModelOverride(k);
                string tag = (ov != null && ov.HasBundleAssigned) ? " ★" : "";
                Color col = (k == _selectedModelKey) ? new Color(0.20f, 0.50f, 0.78f) : new Color(0.16f, 0.19f, 0.26f);

                ThaiUIFactory.CreateButton(_modelKeysContent, StandardModelKeys.GetDisplayName(k) + tag, col, () =>
                {
                    _selectedModelKey = k;
                    RebuildModelKeysList();
                    RebuildModelEditor();
                    _previewStage?.ShowModel(_config, _selectedModelKey);
                }, 14, 38);
            }
        }

        private void RebuildModelEditor()
        {
            ClearChildren(_modelEditorContent);
            var ov = _config.GetOrCreateModelOverride(_selectedModelKey);

            AddSectionHeader(_modelEditorContent, $"ตั้งค่าโมเดล: {StandardModelKeys.GetDisplayName(_selectedModelKey)}");
            AddStringField(_modelEditorContent, "ชื่อไฟล์ AssetBundle (ใน SharedData/AssetBundles):", ov.BundleFileName, v =>
            {
                ov.BundleFileName = v.Trim();
                _previewStage?.ShowModel(_config, _selectedModelKey);
            });
            AddStringField(_modelEditorContent, "ชื่อ Asset / Prefab ภายใน Bundle:", ov.AssetName, v =>
            {
                ov.AssetName = v.Trim();
                _previewStage?.ShowModel(_config, _selectedModelKey);
            });

            // Transform fine-tuning
            AddFloatField(_modelEditorContent, "Scale X:", ov.Scale.x, v => { ov.Scale.x = v; _previewStage?.ShowModel(_config, _selectedModelKey); });
            AddFloatField(_modelEditorContent, "Scale Y:", ov.Scale.y, v => { ov.Scale.y = v; _previewStage?.ShowModel(_config, _selectedModelKey); });
            AddFloatField(_modelEditorContent, "Scale Z:", ov.Scale.z, v => { ov.Scale.z = v; _previewStage?.ShowModel(_config, _selectedModelKey); });
            AddFloatField(_modelEditorContent, "Offset Y (ความสูง):", ov.PositionOffset.y, v => { ov.PositionOffset.y = v; _previewStage?.ShowModel(_config, _selectedModelKey); });
            AddFloatField(_modelEditorContent, "Rotation Y (มุมหมุน):", ov.RotationEuler.y, v => { ov.RotationEuler.y = v; _previewStage?.ShowModel(_config, _selectedModelKey); });

            var actionRow = CreateRow(_modelEditorContent, 40);
            ThaiUIFactory.CreateButton(actionRow, "อัปเดตพรีวิว 3D", new Color(0.18f, 0.54f, 0.34f), () =>
            {
                AssetBundleModelLoader.UnloadAll(false);
                _previewStage?.ShowModel(_config, _selectedModelKey);
                RebuildModelEditor();
            }, 14, 38);
            ThaiUIFactory.CreateButton(actionRow, "รีเซ็ตเป็นโมเดลเริ่มต้น", new Color(0.58f, 0.24f, 0.24f), () =>
            {
                ov.BundleFileName = "";
                ov.AssetName = "";
                ov.Scale = Vector3.one;
                ov.PositionOffset = Vector3.zero;
                ov.RotationEuler = Vector3.zero;
                RebuildModelKeysList();
                RebuildModelEditor();
                _previewStage?.ShowModel(_config, _selectedModelKey);
            }, 14, 38);

            // List discovered .bundle files in SharedData/AssetBundles
            AddSectionHeader(_modelEditorContent, "ไฟล์ AssetBundle ที่พบใน SharedData/AssetBundles:");
            var bundles = ConfigStorageService.ListAvailableAssetBundles();
            if (bundles.Count == 0)
            {
                var hint = ThaiUIFactory.CreateText(_modelEditorContent,
                    $"ยังไม่พบไฟล์ .bundle ใน:\n{ConfigStorageService.GetAssetBundlesDirectory()}\n(สร้างได้จากเมนู Tools > Monopoly > AssetBundle Builder ใน Unity Editor)",
                    14, new Color(0.78f, 0.80f, 0.85f));
                hint.gameObject.AddComponent<LayoutElement>().preferredHeight = 68;
            }
            else
            {
                foreach (var bName in bundles)
                {
                    string bn = bName;
                    bool isSel = string.Equals(ov.BundleFileName, bn, StringComparison.OrdinalIgnoreCase);
                    ThaiUIFactory.CreateButton(_modelEditorContent, "📦 " + bn, isSel ? new Color(0.20f, 0.55f, 0.35f) : new Color(0.18f, 0.22f, 0.30f), () =>
                    {
                        ov.BundleFileName = bn;
                        RebuildModelEditor();
                    }, 14, 34);
                }
            }

            // If a bundle is selected, list all Prefabs/Assets inside it for 1-click assignment!
            if (!string.IsNullOrWhiteSpace(ov.BundleFileName))
            {
                var assets = AssetBundleModelLoader.ListAssetNamesInBundle(ov.BundleFileName);
                if (assets.Length > 0)
                {
                    AddSectionHeader(_modelEditorContent, $"Assets ภายใน '{ov.BundleFileName}' (คลิกเพื่อใช้งาน):");
                    foreach (var assetPath in assets)
                    {
                        string ap = assetPath;
                        bool isSel = string.Equals(ov.AssetName, ap, StringComparison.OrdinalIgnoreCase);
                        ThaiUIFactory.CreateButton(_modelEditorContent, "🧊 " + ap, isSel ? new Color(0.20f, 0.50f, 0.78f) : new Color(0.16f, 0.20f, 0.26f), () =>
                        {
                            ov.AssetName = ap;
                            RebuildModelKeysList();
                            RebuildModelEditor();
                            _previewStage?.ShowModel(_config, _selectedModelKey);
                        }, 13, 32);
                    }
                }
            }
        }

        // ======================== SAVE / RELOAD / RESET ========================

        private void OnSaveClicked()
        {
            ConfigStorageService.SaveConfig(_config);
            SetStatus($"บันทึก config.json เรียบร้อยแล้วที่ {ConfigStorageService.GetConfigFilePath()} — เปิดเกมหรือกด 'โหลดค่าจาก Admin ใหม่' เพื่อใช้งานทันที!");
        }

        private void OnReloadClicked()
        {
            AssetBundleModelLoader.UnloadAll(false);
            _config = ConfigStorageService.LoadConfig();
            RefreshAllTabs();
            _previewStage?.ShowModel(_config, _selectedModelKey);
            SetStatus("โหลดข้อมูลจาก config.json ใหม่เรียบร้อยแล้ว");
        }

        private void OnResetClicked()
        {
            _config = DefaultThaiConfigFactory.Create();
            ConfigStorageService.SaveConfig(_config);
            RefreshAllTabs();
            _previewStage?.ShowModel(_config, _selectedModelKey);
            SetStatus("รีเซ็ตเป็นค่าเริ่มต้นเกมเศรษฐีประเทศไทยเรียบร้อยแล้ว");
        }

        private void SetStatus(string msg)
        {
            if (_statusText != null) _statusText.text = msg;
        }

        // ======================== FORM HELPERS ========================

        private void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }

        private Transform CreateRow(Transform parent, float height)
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

        private void AddSectionHeader(Transform parent, string title)
        {
            var txt = ThaiUIFactory.CreateText(parent, title, 18, new Color(0.98f, 0.85f, 0.30f), TextAnchor.MiddleLeft, FontStyle.Bold);
            txt.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
        }

        private void AddStringField(Transform parent, string label, string value, Action<string> onChanged)
        {
            var row = CreateRow(parent, 38);
            var lbl = ThaiUIFactory.CreateText(row, label, 15, Color.white, TextAnchor.MiddleLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.55f;
            var input = ThaiUIFactory.CreateInputField(row, value, "", 36);
            input.gameObject.GetComponent<LayoutElement>().flexibleWidth = 0.45f;
            input.onEndEdit.AddListener(v => onChanged?.Invoke(v));
        }

        private void AddIntField(Transform parent, string label, int value, Action<int> onChanged)
        {
            var row = CreateRow(parent, 38);
            var lbl = ThaiUIFactory.CreateText(row, label, 15, Color.white, TextAnchor.MiddleLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.60f;
            var input = ThaiUIFactory.CreateInputField(row, value.ToString(), "0", 36, InputField.ContentType.IntegerNumber);
            input.gameObject.GetComponent<LayoutElement>().flexibleWidth = 0.40f;
            input.onEndEdit.AddListener(v => { if (int.TryParse(v, out int parsed)) onChanged?.Invoke(parsed); });
        }

        private void AddFloatField(Transform parent, string label, float value, Action<float> onChanged)
        {
            var row = CreateRow(parent, 38);
            var lbl = ThaiUIFactory.CreateText(row, label, 15, Color.white, TextAnchor.MiddleLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.60f;
            var input = ThaiUIFactory.CreateInputField(row, value.ToString("0.##"), "1.0", 36, InputField.ContentType.DecimalNumber);
            input.gameObject.GetComponent<LayoutElement>().flexibleWidth = 0.40f;
            input.onEndEdit.AddListener(v => { if (float.TryParse(v, out float parsed)) onChanged?.Invoke(parsed); });
        }
    }
}
