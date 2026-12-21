using Monopoly.Game.Board;
using Monopoly.Game.Core;
using Monopoly.Game.Network;
using Monopoly.Game.UI;
using Monopoly.Game.View;
using Monopoly.Shared.UI;
using UnityEngine;

namespace Monopoly.Game
{
    public class GameBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Application.runInBackground = true;

            // 1. Setup Main Camera + 2D/3D Controller
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.16f);

            var camCtrl = cam.gameObject.AddComponent<CameraViewController>();
            camCtrl.Initialize(cam);

            // 2. Ensure Directional Light
            if (FindFirstObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Directional Light");
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.15f;
                l.color = new Color(1f, 0.97f, 0.92f);
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            // 3. Create Core Managers
            var gmGo = new GameObject("MonopolyGameManager");
            var gm = gmGo.AddComponent<MonopolyGameManager>();

            var boardGo = new GameObject("BoardVisualizer");
            var board = boardGo.AddComponent<BoardVisualizer>();
            gm.Board = board;
            board.RebuildBoard(gm.Config, gm.State);

            var netGo = new GameObject("MonopolyNetworkManager");
            var lan = netGo.AddComponent<LanDiscoveryService>();
            var net = netGo.AddComponent<MonopolyNetworkManager>();
            net.GameManager = gm;
            net.LanDiscovery = lan;
            net.InitializeNetworkComponents();
            gm.NetManager = net;

            // 4. Create UI Canvas, Main Menu & Game HUD
            var canvas = ThaiUIFactory.CreateCanvas("MonopolyCanvas", 10);

            var menu = canvas.gameObject.AddComponent<MainMenuUI>();
            menu.Initialize(canvas, gm, net, lan);

            var hud = canvas.gameObject.AddComponent<GameHUD>();
            hud.Initialize(canvas, gm, net, camCtrl);
        }
    }
}
