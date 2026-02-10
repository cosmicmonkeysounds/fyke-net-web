using System.Collections;
using UnityEngine;
using Fishing;

namespace Creatures
{
    /// <summary>
    /// Controls vertical camera panning based on hook position.
    /// When hook is in top/bottom edge zones of screen, camera pans in that direction.
    /// Uses PlayArea for bounds.
    /// </summary>
    public class CameraPanController : MonoBehaviour
    {
        [Header("Hook Reference")]
        [SerializeField] private Transform _hookTransform;

        [Header("Panning Settings")]
        [SerializeField] private float _maxPanSpeed = 10f;
        [SerializeField] private float _edgeZonePercent = 0.25f;

        [Header("Cursor Lock")]
        [SerializeField] private bool _lockCursor = true;

        private Camera _camera;
        private float _minY;
        private float _maxY;
        private bool _boundsInitialized;

        public float MinY => _minY;
        public float MaxY => _maxY;
        public float CameraY => transform.position.y;

        /// <summary>
        /// Get the visible height at a given Z depth.
        /// </summary>
        public float GetCameraHeightAtZ(float z)
        {
            if (_camera == null) return 10f;

            if (_camera.orthographic)
            {
                return _camera.orthographicSize * 2f;
            }
            else
            {
                float distance = Mathf.Abs(z - _camera.transform.position.z);
                if (distance < 0.01f) distance = 10f;
                float halfFovRad = _camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                return 2f * distance * Mathf.Tan(halfFovRad);
            }
        }

        /// <summary>
        /// Get the visible width at a given Z depth.
        /// </summary>
        public float GetCameraWidthAtZ(float z)
        {
            return GetCameraHeightAtZ(z) * _camera.aspect;
        }

        /// <summary>
        /// Get the camera height at the play area depth.
        /// </summary>
        public float CameraHeight
        {
            get
            {
                float z = PlayArea.Instance != null ? PlayArea.Instance.Depth : 0f;
                return GetCameraHeightAtZ(z);
            }
        }

        /// <summary>
        /// Get camera left edge at play area depth.
        /// </summary>
        public float CameraLeftEdge
        {
            get
            {
                float z = PlayArea.Instance != null ? PlayArea.Instance.Depth : 0f;
                return _camera != null ? _camera.transform.position.x - GetCameraWidthAtZ(z) / 2f : -5f;
            }
        }

        /// <summary>
        /// Get camera right edge at play area depth.
        /// </summary>
        public float CameraRightEdge
        {
            get
            {
                float z = PlayArea.Instance != null ? PlayArea.Instance.Depth : 0f;
                return _camera != null ? _camera.transform.position.x + GetCameraWidthAtZ(z) / 2f : 5f;
            }
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
            {
                _camera = Camera.main;
            }
        }

        private void Start()
        {
            StartCoroutine(InitializeBoundsDelayed());

            if (_lockCursor)
            {
                Cursor.lockState = CursorLockMode.Confined;
            }
        }

        private IEnumerator InitializeBoundsDelayed()
        {
            yield return null;
            CalculateBounds();
            _boundsInitialized = true;

            Vector3 pos = transform.position;
            pos.y = Mathf.Clamp(pos.y, _minY, _maxY);
            transform.position = pos;
        }

        /// <summary>
        /// Recalculate bounds from PlayArea.
        /// </summary>
        public void CalculateBounds()
        {
            if (PlayArea.Instance == null)
            {
                Debug.LogWarning("CameraPanController: No PlayArea found, using defaults.");
                _minY = -50f;
                _maxY = 50f;
                return;
            }

            PlayArea.Instance.GetCameraYBounds(CameraHeight, out _minY, out _maxY);
        }

        private void LateUpdate()
        {
            if (!_boundsInitialized || !enabled) return;

            float panDirection = CalculatePanDirection();

            if (Mathf.Abs(panDirection) > 0.001f)
            {
                Vector3 pos = transform.position;
                pos.y += panDirection * _maxPanSpeed * Time.deltaTime;
                pos.y = Mathf.Clamp(pos.y, _minY, _maxY);
                transform.position = pos;
            }
        }

        /// <summary>
        /// Returns -1 to 1 based on hook position in edge zones.
        /// 0 = middle zone (no pan), positive = up, negative = down.
        /// </summary>
        private float CalculatePanDirection()
        {
            if (_hookTransform == null || _camera == null) return 0f;

            Vector3 hookScreenPos = _camera.WorldToScreenPoint(_hookTransform.position);
            float hookScreenY = hookScreenPos.y;
            float screenHeight = Screen.height;
            float normalizedY = hookScreenY / screenHeight;

            float edgeSize = _edgeZonePercent;

            // Bottom zone
            if (normalizedY < edgeSize)
            {
                float zoneProgress = normalizedY / edgeSize;
                return -(1f - zoneProgress);
            }
            // Top zone
            else if (normalizedY > (1f - edgeSize))
            {
                float zoneProgress = (normalizedY - (1f - edgeSize)) / edgeSize;
                return zoneProgress;
            }

            return 0f;
        }

        private void OnDestroy()
        {
            if (_lockCursor)
            {
                Cursor.lockState = CursorLockMode.None;
            }
        }

        /// <summary>
        /// Force recalculation of bounds.
        /// </summary>
        public void RefreshBounds()
        {
            CalculateBounds();
        }

        private void OnDrawGizmosSelected()
        {
            if (PlayArea.Instance == null) return;

            if (!Application.isPlaying)
            {
                _camera = GetComponent<Camera>();
                if (_camera == null) _camera = Camera.main;
                CalculateBounds();
            }

            float z = PlayArea.Instance.Depth;

            // Draw camera Y bounds
            Gizmos.color = Color.cyan;
            float centerY = (_minY + _maxY) / 2f;
            float height = _maxY - _minY;
            Vector3 center = new Vector3(transform.position.x, centerY, z);
            Gizmos.DrawWireCube(center, new Vector3(1f, height, 0.1f));

            // Draw horizontal lines at min/max camera Y
            Gizmos.color = Color.red;
            float lineWidth = 5f;
            Gizmos.DrawLine(
                new Vector3(transform.position.x - lineWidth, _minY, z),
                new Vector3(transform.position.x + lineWidth, _minY, z)
            );
            Gizmos.DrawLine(
                new Vector3(transform.position.x - lineWidth, _maxY, z),
                new Vector3(transform.position.x + lineWidth, _maxY, z)
            );
        }
    }
}
