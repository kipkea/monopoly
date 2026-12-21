using UnityEngine;

namespace Monopoly.Game.View
{
    public class CameraViewController : MonoBehaviour
    {
        public bool Is2DMode { get; private set; } = false;

        private Camera _cam;
        private Vector3 _pivot = Vector3.zero;
        private float _yaw = 0f;
        private float _pitch = 48f;
        private float _distance = 17.5f;
        private float _orthoSize = 7.2f;

        private Vector3 _targetPos;
        private Quaternion _targetRot;

        public void Initialize(Camera cam)
        {
            _cam = cam;
            ApplyCameraImmediate();
        }

        public void Toggle2D3D()
        {
            Set2DMode(!Is2DMode);
        }

        public void Set2DMode(bool enable2D)
        {
            Is2DMode = enable2D;
            if (_cam == null) return;

            _cam.orthographic = Is2DMode;
            if (Is2DMode)
            {
                _cam.orthographicSize = _orthoSize;
            }
            else
            {
                _cam.fieldOfView = 45f;
            }
        }

        public void ResetView()
        {
            _pivot = Vector3.zero;
            _yaw = 0f;
            _pitch = 48f;
            _distance = 17.5f;
            _orthoSize = 7.2f;
        }

        private void Update()
        {
            if (_cam == null) return;

            if (Input.GetKeyDown(KeyCode.V))
                Toggle2D3D();

            HandleMouseAndKeyboardInput();
            UpdateCameraTransform();
        }

        private void HandleMouseAndKeyboardInput()
        {
            // Scroll Zoom
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                if (Is2DMode)
                {
                    _orthoSize = Mathf.Clamp(_orthoSize - scroll * 4f, 3.5f, 11f);
                    _cam.orthographicSize = _orthoSize;
                }
                else
                {
                    _distance = Mathf.Clamp(_distance - scroll * 8f, 7f, 28f);
                }
            }

            // Right Mouse Drag: Orbit in 3D, Pan in 2D
            if (Input.GetMouseButton(1))
            {
                float dx = Input.GetAxis("Mouse X");
                float dy = Input.GetAxis("Mouse Y");

                if (Is2DMode)
                {
                    _pivot += new Vector3(-dx * 0.45f, 0f, -dy * 0.45f);
                    _pivot.x = Mathf.Clamp(_pivot.x, -5f, 5f);
                    _pivot.z = Mathf.Clamp(_pivot.z, -5f, 5f);
                }
                else
                {
                    _yaw += dx * 3.5f;
                    _pitch = Mathf.Clamp(_pitch - dy * 2.5f, 20f, 82f);
                }
            }

            // Middle Mouse Drag: Pan in 3D
            if (Input.GetMouseButton(2))
            {
                float dx = Input.GetAxis("Mouse X");
                float dy = Input.GetAxis("Mouse Y");
                Vector3 right = _cam.transform.right;
                right.y = 0;
                right.Normalize();
                Vector3 fwd = Vector3.Cross(right, Vector3.up);
                _pivot += (-right * dx + fwd * dy) * 0.4f;
                _pivot.x = Mathf.Clamp(_pivot.x, -5f, 5f);
                _pivot.z = Mathf.Clamp(_pivot.z, -5f, 5f);
            }
        }

        private void UpdateCameraTransform()
        {
            if (Is2DMode)
            {
                _targetPos = new Vector3(_pivot.x, 18f, _pivot.z);
                _targetRot = Quaternion.Euler(90f, 0f, 0f);
            }
            else
            {
                Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
                _targetPos = _pivot + rot * new Vector3(0f, 0f, -_distance);
                _targetRot = Quaternion.LookRotation(_pivot - _targetPos, Vector3.up);
            }

            _cam.transform.position = Vector3.Lerp(_cam.transform.position, _targetPos, Time.deltaTime * 10f);
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation, _targetRot, Time.deltaTime * 10f);
        }

        private void ApplyCameraImmediate()
        {
            if (_cam == null) return;
            _cam.orthographic = Is2DMode;
            _cam.fieldOfView = 45f;
            _cam.orthographicSize = _orthoSize;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            _cam.transform.position = _pivot + rot * new Vector3(0f, 0f, -_distance);
            _cam.transform.LookAt(_pivot);
        }
    }
}
