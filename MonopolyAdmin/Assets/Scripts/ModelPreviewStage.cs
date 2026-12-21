using Monopoly.Shared.Config;
using Monopoly.Shared.Models;
using Monopoly.Shared.Storage;
using UnityEngine;

namespace Monopoly.Admin
{
    public class ModelPreviewStage : MonoBehaviour
    {
        public RenderTexture PreviewTexture { get; private set; }
        public bool AutoRotate { get; set; } = true;

        private Camera _previewCam;
        private Transform _turntable;
        private GameObject _currentModel;

        public void Initialize()
        {
            PreviewTexture = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32);
            PreviewTexture.Create();

            // Stage placed away from origin so it never interferes with anything else
            transform.position = new Vector3(0f, -50f, 0f);

            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "PreviewPedestal";
            pedestal.transform.SetParent(transform, false);
            pedestal.transform.localScale = new Vector3(2.8f, 0.12f, 2.8f);
            pedestal.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            pedestal.GetComponent<Renderer>().sharedMaterial = ProceduralModelFactory.CreateMaterial(new Color(0.18f, 0.22f, 0.28f), 0.5f, 0.2f);

            var ttGo = new GameObject("Turntable");
            ttGo.transform.SetParent(transform, false);
            _turntable = ttGo.transform;

            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0f, 2.6f, -4.5f);
            camGo.transform.LookAt(transform.position + new Vector3(0f, 0.6f, 0f));
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = new Color(0.09f, 0.12f, 0.17f, 1f);
            _previewCam.fieldOfView = 38f;
            _previewCam.targetTexture = PreviewTexture;

            var keyLightGo = new GameObject("PreviewLight");
            keyLightGo.transform.SetParent(transform, false);
            keyLightGo.transform.localRotation = Quaternion.Euler(45f, -35f, 0f);
            var l = keyLightGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.2f;
        }

        public void ShowModel(GameConfig config, string objectKey)
        {
            if (_currentModel != null) Destroy(_currentModel);
            _turntable.localRotation = Quaternion.identity;

            Color accent = new Color(0.25f, 0.68f, 0.95f);
            if (objectKey == StandardModelKeys.TokenPlayer0) accent = new Color(0.90f, 0.24f, 0.24f);
            else if (objectKey == StandardModelKeys.TokenPlayer1) accent = new Color(0.20f, 0.56f, 0.94f);
            else if (objectKey == StandardModelKeys.TokenPlayer2) accent = new Color(0.18f, 0.76f, 0.36f);
            else if (objectKey == StandardModelKeys.TokenPlayer3) accent = new Color(0.95f, 0.72f, 0.14f);

            _currentModel = AssetBundleModelLoader.InstantiateModel(config, objectKey, _turntable, accent);
            FitCameraToModel(_currentModel);
        }

        private void FitCameraToModel(GameObject model)
        {
            if (model == null || _previewCam == null) return;
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            float radius = Mathf.Max(0.8f, b.extents.magnitude);
            Vector3 center = b.center;
            _previewCam.transform.position = center + new Vector3(0f, radius * 1.15f, -radius * 2.4f);
            _previewCam.transform.LookAt(center);
        }

        private void Update()
        {
            if (AutoRotate && _turntable != null)
                _turntable.Rotate(0f, 28f * Time.deltaTime, 0f);
        }

        private void OnDestroy()
        {
            if (PreviewTexture != null)
            {
                PreviewTexture.Release();
                Destroy(PreviewTexture);
            }
        }
    }
}
