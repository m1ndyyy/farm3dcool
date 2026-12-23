using Farm3D.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Farm3D.Core
{
    /// <summary>
    /// Orthographic farm camera inspired by Project Zomboid:
    /// fixed 30 degree pitch, 90 degree yaw steps, wheel zoom and middle-mouse pan.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        private const float Pitch = 30f;
        private const float Distance = 80f;
        private const float FollowSmooth = 0.2f;
        private const float MinZoom = 5f;
        private const float MaxZoom = 25f;
        private const float RotateStep = 90f;

        private Transform _target;
        private Camera _camera;
        private float _yaw = 45f;
        private float _targetYaw = 45f;
        private float _yawVelocity;
        private float _zoom = 14f;
        private float _targetZoom = 14f;
        private float _zoomVelocity;
        private Vector3 _focus;
        private Vector3 _focusVelocity;
        private Vector3 _panOffset;
        private float _lastPanTime;
        private bool _panning;
        private Vector3 _lastMousePosition;

        public float Yaw => _yaw;
        public float Zoom => _zoom;

        /// <summary>
        /// Ground point the camera is centred on right now: the followed
        /// target plus the manual pan. Systems that hide roofs and other
        /// cover check this point, so the view is never blocked.
        /// </summary>
        public Vector3 FocusPoint => _focus + _panOffset;
        public bool IsOrthographic => _camera != null && _camera.orthographic;
        public Camera Camera => _camera;

        public void Restore(float yaw, float zoom)
        {
            // Legacy showcase saves used a straight-on view. Resume at the
            // closest diagonal, including when a save caught a Q/E turn.
            _yaw = 45f + RotateStep * Mathf.Floor(Mathf.Repeat(yaw, 360f) / RotateStep);
            _targetYaw = _yaw;
            _yawVelocity = 0f;
            _zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
            _targetZoom = _zoom;
            _zoomVelocity = 0f;
            _panOffset = Vector3.zero;

            if (_camera != null)
            {
                _camera.orthographicSize = _zoom;
            }

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        public static CameraRig Create(Transform parent, Transform target)
        {
            var go = new GameObject("CameraRig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CameraRig>();
            rig.Build(target);
            return rig;
        }

        public void SetTarget(Transform target)
        {
            _target = target;
        }

        private void Build(Transform target)
        {
            _target = target;
            _focus = target != null ? target.position : Vector3.zero;
            _focus.y = 0f;

            transform.position = _focus;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(transform, false);

            float pitchRad = Pitch * Mathf.Deg2Rad;
            cameraGo.transform.localPosition = new Vector3(
                0f,
                Distance * Mathf.Sin(pitchRad),
                -Distance * Mathf.Cos(pitchRad));
            cameraGo.transform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);

            _camera = cameraGo.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = _zoom;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 400f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.62f, 0.76f, 0.88f);
            _camera.allowHDR = false;
            _camera.allowMSAA = true;

            cameraGo.AddComponent<AudioListener>();
        }

        private void LateUpdate()
        {
            if (UIManager.IsModalOpen)
            {
                return;
            }

            HandleRotation();
            HandleZoom();
            HandlePan();
            FollowTarget();

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            transform.position = _focus + _panOffset;
        }

        private void HandleRotation()
        {
            if (Input.GetKeyDown(KeyCode.Q))
            {
                _targetYaw -= RotateStep;
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                _targetYaw += RotateStep;
            }

            _yaw = Mathf.SmoothDampAngle(_yaw, _targetYaw, ref _yawVelocity, 0.2f);
        }

        private void HandleZoom()
        {
            if (IsPointerOverUI())
            {
                return;
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _targetZoom = Mathf.Clamp(_targetZoom - scroll * 1.5f, MinZoom, MaxZoom);
            }

            _zoom = Mathf.SmoothDamp(_zoom, _targetZoom, ref _zoomVelocity, 0.12f);
            _camera.orthographicSize = _zoom;
        }

        private void HandlePan()
        {
            bool overUI = IsPointerOverUI();
            Vector3 mouse = Input.mousePosition;

            if (!overUI && Input.GetMouseButtonDown(2))
            {
                _panning = true;
                _lastMousePosition = mouse;
            }

            if (Input.GetMouseButtonUp(2))
            {
                _panning = false;
            }

            if (_panning && !overUI)
            {
                Vector3 delta = mouse - _lastMousePosition;
                _lastMousePosition = mouse;

                float worldPerPixel = (_camera.orthographicSize * 2f) / Mathf.Max(Screen.height, 1);
                Vector3 right = transform.right;
                Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                _panOffset -= (right * delta.x + forward * delta.y) * worldPerPixel;
                _panOffset = Vector3.ClampMagnitude(_panOffset, 100f);
                _lastPanTime = Time.unscaledTime;
            }

            Vector3 arrow = Vector3.zero;
            if (Input.GetKey(KeyCode.LeftArrow)) arrow.x -= 1f;
            if (Input.GetKey(KeyCode.RightArrow)) arrow.x += 1f;
            if (Input.GetKey(KeyCode.DownArrow)) arrow.z -= 1f;
            if (Input.GetKey(KeyCode.UpArrow)) arrow.z += 1f;

            if (arrow.sqrMagnitude > 0.01f)
            {
                Vector3 right = transform.right;
                Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                _panOffset += (right * arrow.x + forward * arrow.z) * (_zoom * 0.8f) * Time.unscaledDeltaTime;
                _panOffset = Vector3.ClampMagnitude(_panOffset, 100f);
                _lastPanTime = Time.unscaledTime;
            }

            if (Input.GetKeyDown(KeyCode.C))
            {
                _panOffset = Vector3.zero;
            }
            else if (Time.unscaledTime - _lastPanTime > 2.5f)
            {
                _panOffset = Vector3.Lerp(_panOffset, Vector3.zero, Time.unscaledDeltaTime * 2f);
            }
        }

        private void FollowTarget()
        {
            Vector3 desired = _target != null ? _target.position : _focus;
            desired.y = 0f;
            _focus = Vector3.SmoothDamp(_focus, desired, ref _focusVelocity, FollowSmooth);
        }

        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
