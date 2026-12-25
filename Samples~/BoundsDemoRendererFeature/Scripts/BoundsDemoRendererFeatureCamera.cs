using UnityEngine;

namespace MUD.Modules.BoundsBox.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class BoundsDemoRendererFeatureCamera : MonoBehaviour
    {
        [Tooltip("中键拖动平移时是否反向。")]
        [SerializeField] bool invertPan = false;
        [Tooltip("滚轮缩放速度倍率（默认 8）。")]
        [SerializeField] float zoomSpeed = 8f;
        [Tooltip("正交相机最小视野（默认 2）。")]
        [SerializeField] float minOrthographicSize = 2f;
        [Tooltip("正交相机最大视野（默认 40）。")]
        [SerializeField] float maxOrthographicSize = 40f;
        [Tooltip("重置相机视角的按键（默认 R）。")]
        [SerializeField] KeyCode resetKey = KeyCode.R;

        Camera _cam;
        Vector3 _lastMouse;
        bool _dragging;
        Vector3 _initialPos;
        float _initialSize;
        bool _hasInitial;

        void Awake() { _cam = GetComponent<Camera>(); Cache(); Ensure(); }
        void OnEnable() { if (_cam == null) _cam = GetComponent<Camera>(); Cache(); }
        void Update() { if (_cam == null) return; Ensure(); Pan(); Zoom(); ResetView(); }

        void Cache()
        {
            if (_hasInitial || _cam == null) return;
            _initialPos = _cam.transform.position;
            _initialSize = Mathf.Max(0.01f, _cam.orthographicSize);
            _hasInitial = true;
        }

        void Ensure()
        {
            _cam.orthographic = true;
            _cam.orthographicSize = Mathf.Clamp(_cam.orthographicSize, minOrthographicSize, maxOrthographicSize);
        }

        void Pan()
        {
            if (UnityEngine.Input.GetMouseButtonDown(2)) { _dragging = true; _lastMouse = UnityEngine.Input.mousePosition; }
            if (UnityEngine.Input.GetMouseButtonUp(2)) _dragging = false;
            if (!_dragging || !UnityEngine.Input.GetMouseButton(2)) return;
            var delta = UnityEngine.Input.mousePosition - _lastMouse;
            _lastMouse = UnityEngine.Input.mousePosition;
            float wpp = (_cam.orthographicSize * 2f) / Mathf.Max(1f, Screen.height);
            var move = -(_cam.transform.right * delta.x + _cam.transform.up * delta.y) * wpp;
            if (invertPan) move = -move;
            _cam.transform.position += move;
        }

        void Zoom()
        {
            float s = UnityEngine.Input.mouseScrollDelta.y;
            if (Mathf.Abs(s) < 0.0001f) return;
            float size = _cam.orthographicSize * Mathf.Clamp(1f - (s * zoomSpeed * 0.02f), 0.5f, 1.5f);
            _cam.orthographicSize = Mathf.Clamp(size, minOrthographicSize, maxOrthographicSize);
        }

        void ResetView()
        {
            if (UnityEngine.Input.GetKeyDown(resetKey) && _hasInitial)
            {
                _cam.transform.position = _initialPos;
                _cam.orthographicSize = _initialSize;
            }
        }
    }
}
