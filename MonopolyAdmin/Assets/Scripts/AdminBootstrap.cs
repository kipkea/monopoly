using Monopoly.Shared.UI;
using UnityEngine;

namespace Monopoly.Admin
{
    public class AdminBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.09f, 0.13f);

            var stageGo = new GameObject("ModelPreviewStage");
            var stage = stageGo.AddComponent<ModelPreviewStage>();
            stage.Initialize();

            var canvas = ThaiUIFactory.CreateCanvas("AdminCanvas", 10);
            var studio = canvas.gameObject.AddComponent<AdminStudioUI>();
            studio.Initialize(canvas, stage);
        }
    }
}
