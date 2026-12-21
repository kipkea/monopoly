using System.Collections;
using System.Collections.Generic;
using Monopoly.Game.Core;
using Monopoly.Shared.Config;
using Monopoly.Shared.Models;
using Monopoly.Shared.Storage;
using Monopoly.Shared.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Monopoly.Game.Board
{
    public class BoardVisualizer : MonoBehaviour
    {
        private Transform _boardRoot;
        private readonly Vector3[] _tilePositions = new Vector3[40];
        private readonly Quaternion[] _tileRotations = new Quaternion[40];
        private readonly Transform[] _tileRoots = new Transform[40];
        private readonly Renderer[] _ownerIndicators = new Renderer[40];
        private readonly List<GameObject>[] _buildingInstances = new List<GameObject>[40];
        private readonly GameObject[] _tokenInstances = new GameObject[4];
        private GameObject _dice1Obj;
        private GameObject _dice2Obj;
        private GameConfig _activeConfig;

        public Vector3 GetTileWorldPosition(int index) => _tilePositions[Mathf.Clamp(index, 0, 39)];

        public void RebuildBoard(GameConfig config, GameSnapshot state)
        {
            _activeConfig = config;
            if (_boardRoot != null) Destroy(_boardRoot.gameObject);

            _boardRoot = new GameObject("MonopolyBoardRoot").transform;
            _boardRoot.SetParent(transform, false);

            // 1. Board Base & Centerpiece (loaded from AssetBundle if configured, else procedural)
            AssetBundleModelLoader.InstantiateModel(config, StandardModelKeys.BoardBase, _boardRoot, Color.white);
            AssetBundleModelLoader.InstantiateModel(config, StandardModelKeys.BoardCenterpiece, _boardRoot, Color.yellow);

            // 2. Build 40 Tiles around the 11x11 square perimeter
            ComputeTileLayout();
            for (int i = 0; i < 40; i++)
            {
                _buildingInstances[i] = new List<GameObject>();
                BuildTile(i, config);
            }

            // 3. Spawn 4 Player Tokens
            for (int p = 0; p < 4; p++)
            {
                string tokenKey = $"Token_Player{p}";
                var tokenHolder = new GameObject($"PlayerTokenHolder_{p}");
                tokenHolder.transform.SetParent(_boardRoot, false);
                AssetBundleModelLoader.InstantiateModel(config, tokenKey, tokenHolder.transform, PlayerState.PlayerColors[p]);
                _tokenInstances[p] = tokenHolder;
            }

            // 4. Spawn 2 Dice
            _dice1Obj = new GameObject("Dice1Holder");
            _dice1Obj.transform.SetParent(_boardRoot, false);
            _dice1Obj.transform.localPosition = new Vector3(-0.7f, 0.35f, -2.0f);
            AssetBundleModelLoader.InstantiateModel(config, StandardModelKeys.Dice, _dice1Obj.transform, Color.white);

            _dice2Obj = new GameObject("Dice2Holder");
            _dice2Obj.transform.SetParent(_boardRoot, false);
            _dice2Obj.transform.localPosition = new Vector3(0.7f, 0.35f, -2.0f);
            AssetBundleModelLoader.InstantiateModel(config, StandardModelKeys.Dice, _dice2Obj.transform, Color.white);

            if (state != null)
            {
                SyncAllTokensImmediate(state);
                RefreshPropertyVisuals(config, state);
            }
        }

        private void ComputeTileLayout()
        {
            // Board spans -5.25 to +5.25 along X and Z (corner centers at +-5.25, 9 standard tiles of width 1.0 between -4.0 and +4.0)
            const float cornerCoord = 5.25f;

            for (int i = 0; i < 40; i++)
            {
                if (i == 0)
                {
                    _tilePositions[i] = new Vector3(cornerCoord, 0f, -cornerCoord);
                    _tileRotations[i] = Quaternion.Euler(0, 0, 0);
                }
                else if (i < 10)
                {
                    float x = 4.0f - (i - 1) * 1.0f;
                    _tilePositions[i] = new Vector3(x, 0f, -cornerCoord);
                    _tileRotations[i] = Quaternion.Euler(0, 0, 0);
                }
                else if (i == 10)
                {
                    _tilePositions[i] = new Vector3(-cornerCoord, 0f, -cornerCoord);
                    _tileRotations[i] = Quaternion.Euler(0, 90, 0);
                }
                else if (i < 20)
                {
                    float z = -4.0f + (i - 11) * 1.0f;
                    _tilePositions[i] = new Vector3(-cornerCoord, 0f, z);
                    _tileRotations[i] = Quaternion.Euler(0, 90, 0);
                }
                else if (i == 20)
                {
                    _tilePositions[i] = new Vector3(-cornerCoord, 0f, cornerCoord);
                    _tileRotations[i] = Quaternion.Euler(0, 180, 0);
                }
                else if (i < 30)
                {
                    float x = -4.0f + (i - 21) * 1.0f;
                    _tilePositions[i] = new Vector3(x, 0f, cornerCoord);
                    _tileRotations[i] = Quaternion.Euler(0, 180, 0);
                }
                else if (i == 30)
                {
                    _tilePositions[i] = new Vector3(cornerCoord, 0f, cornerCoord);
                    _tileRotations[i] = Quaternion.Euler(0, 270, 0);
                }
                else
                {
                    float z = 4.0f - (i - 31) * 1.0f;
                    _tilePositions[i] = new Vector3(cornerCoord, 0f, z);
                    _tileRotations[i] = Quaternion.Euler(0, 270, 0);
                }
            }
        }

        private void BuildTile(int index, GameConfig config)
        {
            var tile = config.Tiles[index];
            bool isCorner = (index % 10 == 0);

            var root = new GameObject($"Tile_{index:00}_{tile.Name}").transform;
            root.SetParent(_boardRoot, false);
            root.localPosition = _tilePositions[index];
            root.localRotation = _tileRotations[index];
            _tileRoots[index] = root;

            string baseKey = isCorner ? StandardModelKeys.TileCorner : StandardModelKeys.TileStandard;
            AssetBundleModelLoader.InstantiateModel(config, baseKey, root, tile.GetGroupColor());

            // Color header strip for properties/transports/utilities
            if (!isCorner && tile.ColorGroup != ColorGroup.None)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "ColorStrip";
                strip.transform.SetParent(root, false);
                strip.transform.localScale = new Vector3(0.94f, 0.04f, 0.28f);
                strip.transform.localPosition = new Vector3(0f, 0.13f, 0.56f);
                strip.GetComponent<Renderer>().sharedMaterial = ProceduralModelFactory.CreateMaterial(tile.GetGroupColor(), 0.3f, 0f);
            }

            // Owner indicator bar at outer edge
            if (!isCorner && (tile.Type == TileType.Property || tile.Type == TileType.Transport || tile.Type == TileType.Utility))
            {
                var ownerBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ownerBar.name = "OwnerIndicator";
                ownerBar.transform.SetParent(root, false);
                ownerBar.transform.localScale = new Vector3(0.90f, 0.04f, 0.10f);
                ownerBar.transform.localPosition = new Vector3(0f, 0.13f, -0.66f);
                var rend = ownerBar.GetComponent<Renderer>();
                rend.sharedMaterial = ProceduralModelFactory.CreateMaterial(new Color(0.8f, 0.8f, 0.8f), 0.2f, 0f);
                ownerBar.SetActive(false);
                _ownerIndicators[index] = rend;
            }

            // Optional per-tile custom 3D landmark model from Admin AssetBundle
            if (!string.IsNullOrWhiteSpace(tile.CustomModelKey))
            {
                var landmarkHolder = new GameObject($"Landmark_{index}");
                landmarkHolder.transform.SetParent(root, false);
                landmarkHolder.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                AssetBundleModelLoader.InstantiateModel(config, tile.CustomModelKey, landmarkHolder.transform, tile.GetGroupColor());
            }

            // World-space Thai label on top of tile
            CreateTileLabel(root, tile, config.Rules.CurrencySymbol, isCorner);
        }

        private void CreateTileLabel(Transform tileRoot, TileConfig tile, string currency, bool isCorner)
        {
            var canvasGo = new GameObject("TileLabelCanvas");
            canvasGo.transform.SetParent(tileRoot, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0.145f, isCorner ? 0f : -0.05f);
            canvasGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = isCorner ? new Vector2(140, 140) : new Vector2(92, 110);
            rt.localScale = Vector3.one * 0.01f;

            string priceLine = tile.Price > 0 ? $"\n{currency}{tile.Price:N0}" :
                               tile.TaxAmount > 0 ? $"\n-{currency}{tile.TaxAmount:N0}" : "";

            var txt = ThaiUIFactory.CreateText(
                canvasGo.transform,
                tile.Name + priceLine,
                isCorner ? 18 : 15,
                new Color(0.10f, 0.12f, 0.16f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(4, 4);
            trt.offsetMax = new Vector2(-4, -4);
        }

        public void SyncAllTokensImmediate(GameSnapshot state)
        {
            if (state == null || _tokenInstances[0] == null) return;
            for (int p = 0; p < 4; p++)
            {
                var player = state.Players[p];
                bool visible = player.IsActive && !player.IsBankrupt;
                _tokenInstances[p].SetActive(visible);
                if (visible)
                    _tokenInstances[p].transform.localPosition = GetTokenSlotPosition(p, player.TileIndex);
            }
        }

        public IEnumerator AnimateTokenStep(int playerId, int targetTileIndex)
        {
            if (_tokenInstances[playerId] == null) yield break;
            Vector3 start = _tokenInstances[playerId].transform.localPosition;
            Vector3 end = GetTokenSlotPosition(playerId, targetTileIndex);
            float duration = 0.14f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                Vector3 pos = Vector3.Lerp(start, end, p);
                pos.y += Mathf.Sin(p * Mathf.PI) * 0.45f;
                _tokenInstances[playerId].transform.localPosition = pos;
                yield return null;
            }
            _tokenInstances[playerId].transform.localPosition = end;
        }

        public IEnumerator AnimateDiceRoll(int d1, int d2)
        {
            if (_dice1Obj == null || _dice2Obj == null)
            {
                yield return new WaitForSeconds(0.45f);
                yield break;
            }

            float duration = 0.55f;
            float elapsed = 0f;
            Vector3 p1 = new Vector3(-0.7f, 0.35f, -2.0f);
            Vector3 p2 = new Vector3(0.7f, 0.35f, -2.0f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float bounce = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f)) * (1f - u) * 1.4f;
                _dice1Obj.transform.localPosition = p1 + Vector3.up * bounce;
                _dice2Obj.transform.localPosition = p2 + Vector3.up * bounce;
                _dice1Obj.transform.Rotate(540f * Time.deltaTime, 420f * Time.deltaTime, 310f * Time.deltaTime);
                _dice2Obj.transform.Rotate(-480f * Time.deltaTime, 510f * Time.deltaTime, -360f * Time.deltaTime);
                yield return null;
            }

            _dice1Obj.transform.localPosition = p1;
            _dice2Obj.transform.localPosition = p2;
            _dice1Obj.transform.localRotation = Quaternion.Euler(0, d1 * 60f, 0);
            _dice2Obj.transform.localRotation = Quaternion.Euler(0, d2 * 60f, 0);
        }

        public void RefreshPropertyVisuals(GameConfig config, GameSnapshot state)
        {
            if (config == null || state == null || _tileRoots[0] == null) return;

            for (int i = 0; i < 40; i++)
            {
                var prop = state.Properties[i];

                // Update owner indicator bar
                if (_ownerIndicators[i] != null)
                {
                    if (prop.OwnerId >= 0)
                    {
                        _ownerIndicators[i].gameObject.SetActive(true);
                        Color c = PlayerState.PlayerColors[prop.OwnerId];
                        if (prop.IsMortgaged) c = Color.Lerp(c, Color.gray, 0.7f);
                        _ownerIndicators[i].sharedMaterial = ProceduralModelFactory.CreateMaterial(c, 0.3f, 0f);
                    }
                    else
                    {
                        _ownerIndicators[i].gameObject.SetActive(false);
                    }
                }

                // Clear old houses/hotels
                if (_buildingInstances[i] != null)
                {
                    foreach (var go in _buildingInstances[i])
                        if (go != null) Destroy(go);
                    _buildingInstances[i].Clear();

                    if (prop.HouseCount >= 5)
                    {
                        var hotel = AssetBundleModelLoader.InstantiateModel(config, StandardModelKeys.Hotel, _tileRoots[i], Color.red);
                        hotel.transform.localPosition += new Vector3(0f, 0.16f, 0.56f);
                        _buildingInstances[i].Add(hotel);
                    }
                    else
                    {
                        for (int h = 0; h < prop.HouseCount; h++)
                        {
                            float xOff = -0.30f + h * 0.20f;
                            var house = AssetBundleModelLoader.InstantiateModel(config, StandardModelKeys.House, _tileRoots[i], Color.green);
                            house.transform.localPosition += new Vector3(xOff, 0.16f, 0.56f);
                            _buildingInstances[i].Add(house);
                        }
                    }
                }
            }
        }

        private Vector3 GetTokenSlotPosition(int playerId, int tileIndex)
        {
            Vector3 center = _tilePositions[Mathf.Clamp(tileIndex, 0, 39)];
            float ox = (playerId % 2 == 0) ? -0.24f : 0.24f;
            float oz = (playerId < 2) ? -0.24f : 0.24f;
            return center + new Vector3(ox, 0.12f, oz);
        }
    }
}
