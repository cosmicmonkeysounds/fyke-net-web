using System.Collections;
using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Controls vertical camera panning based on hook position.
    /// When hook is in top/bottom 25% of screen, camera pans in that direction.
    /// Bounds are derived from a reference sprite.
    /// </summary>
    public class CameraPanController : MonoBehaviour
    {
        [Header("Play Area Reference")]
        [SerializeField] private SpriteRenderer _playAreaSprite;

        [Header("Hook Reference")]
        [SerializeField] private Transform _hookTransform;

        [Header("Bound Margins")]
        [SerializeField] private float _topMargin = 0f;
        [SerializeField] private float _bottomMargin = 0f;

        [Header("Water Line")]
        [SerializeField] private float _waterLineOffset = 0f;

        [Header("Panning Settings")]
        [SerializeField] private float _maxPanSpeed = 10f;
        [SerializeField] private float _edgeZonePercent = 0.25f;

        [Header("Cursor Lock")]
        [SerializeField] private bool _lockCursor = true;

        private Camera _camera;
        private float _minY;
        private float _maxY;
        private float _playAreaZ;
        private bool _boundsInitialized;

        public float MinY => _minY;
        public float MaxY => _maxY;
        public float CameraY => transform.position.y;
        public SpriteRenderer PlayAreaSprite => _playAreaSprite;

        /// <summary>
        /// The Y position of the water line (top of play area + offset).
        /// Eels caught above this line are considered successfully caught.
        /// </summary>
        public float WaterLineY
        {
            get
            {
                if (_playAreaSprite == null) return 0f;
                return _playAreaSprite.bounds.max.y + _waterLineOffset;
            }
        }

        /// <summary>
        /// Get the visible height at the play area's Z depth.
        /// </summary>
        public float CameraHeight
        {
            get
            {
                if (_camera == null) return 10f;

                EnsurePlayAreaZ();

                if (_camera.orthographic)
                {
                    return _camera.orthographicSize * 2f;
                }
                else
                {
                    // Perspective: calculate visible height at play area Z
                    // Distance should be positive (camera at negative Z looking at positive Z)
                    float distance = Mathf.Abs(_playAreaZ - _camera.transform.position.z);
                    if (distance < 0.01f) distance = 10f; // Safety fallback

                    float halfFovRad = _camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                    return 2f * distance * Mathf.Tan(halfFovRad);
                }
            }
        }

        /// <summary>
        /// Get the visible width at the play area's Z depth.
        /// </summary>
        public float CameraWidth
        {
            get
            {
                if (_camera == null) return 10f;
                return CameraHeight * _camera.aspect;
            }
        }

        /// <summary>
        /// Get the left edge of the camera view at the play area Z depth.
        /// </summary>
        public float CameraLeftEdge
        {
            get
            {
                EnsurePlayAreaZ();
                return _camera != null ? _camera.transform.position.x - CameraWidth / 2f : -5f;
            }
        }

        /// <summary>
        /// Get the right edge of the camera view at the play area Z depth.
        /// </summary>
        public float CameraRightEdge
        {
            get
            {
                EnsurePlayAreaZ();
                return _camera != null ? _camera.transform.position.x + CameraWidth / 2f : 5f;
            }
        }

        /// <summary>
        /// Ensure _playAreaZ is set for camera calculations.
        /// </summary>
        private void EnsurePlayAreaZ()
        {
            if (_playAreaZ == 0f && _playAreaSprite != null)
            {
                _playAreaZ = _playAreaSprite.transform.position.z;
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
            // Wait a frame to ensure all transforms are finalized
            StartCoroutine(InitializeBoundsDelayed());

            if (_lockCursor)
            {
                Cursor.lockState = CursorLockMode.Confined;
            }
        }

        private IEnumerator InitializeBoundsDelayed()
        {
            // Wait one frame for all transforms to finalize
            yield return null;

            CalculateBounds();
            _boundsInitialized = true;

            // Clamp initial camera position to bounds
            Vector3 pos = transform.position;
            pos.y = Mathf.Clamp(pos.y, _minY, _maxY);
            transform.position = pos;
        }

        /// <summary>
        /// Recalculate bounds from the play area sprite.
        /// </summary>
        public void CalculateBounds()
        {
            if (_playAreaSprite == null)
            {
                Debug.LogWarning("CameraPanController: No play area sprite assigned, using defaults.");
                _minY = -50f;
                _maxY = 50f;
                _playAreaZ = 0f;
                return;
            }

            if (_camera == null)
            {
                Debug.LogWarning("CameraPanController: No camera found, using defaults.");
                _minY = -50f;
                _maxY = 50f;
                _playAreaZ = 0f;
                return;
            }

            // Get play area Z for perspective calculations
            _playAreaZ = _playAreaSprite.transform.position.z;

            Bounds spriteBounds = _playAreaSprite.bounds;

            // Get visible height at the play area's Z depth
            float cameraHeight = CameraHeight;
            float halfCameraHeight = cameraHeight / 2f;

            // Camera center Y bounds: camera must stay inside so the view doesn't exceed sprite
            // When camera.y = _minY, bottom of camera view = spriteBounds.min.y + _bottomMargin
            // When camera.y = _maxY, top of camera view = spriteBounds.max.y - _topMargin
            _minY = spriteBounds.min.y + halfCameraHeight + _bottomMargin;
            _maxY = spriteBounds.max.y - halfCameraHeight - _topMargin;

            // Ensure min doesn't exceed max (sprite smaller than camera view)
            if (_minY > _maxY)
            {
                float center = (spriteBounds.min.y + spriteBounds.max.y) / 2f;
                _minY = center;
                _maxY = center;
            }
        }

        private void LateUpdate()
        {
            // Don't pan until bounds are initialized
            if (!_boundsInitialized) return;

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

            // Convert hook world position to screen position
            Vector3 hookScreenPos = _camera.WorldToScreenPoint(_hookTransform.position);
            float hookScreenY = hookScreenPos.y;
            float screenHeight = Screen.height;
            float normalizedY = hookScreenY / screenHeight;

            float edgeSize = _edgeZonePercent;

            // Bottom zone: 0 to edgeSize (0.25)
            if (normalizedY < edgeSize)
            {
                // At 0% = -1 (fastest down), at 25% = 0 (no movement)
                float zoneProgress = normalizedY / edgeSize;
                return -(1f - zoneProgress);
            }
            // Top zone: (1 - edgeSize) to 1
            else if (normalizedY > (1f - edgeSize))
            {
                // At 75% = 0 (no movement), at 100% = 1 (fastest up)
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

        private void OnValidate()
        {
            // Recalculate bounds when margins change in editor
            if (Application.isPlaying && _boundsInitialized)
            {
                CalculateBounds();
            }
        }

        /// <summary>
        /// Force recalculation of bounds. Call this if the play area sprite changes at runtime.
        /// </summary>
        public void RefreshBounds()
        {
            CalculateBounds();
        }

        private void OnDrawGizmosSelected()
        {
            if (_playAreaSprite == null) return;

            // Recalculate for gizmo drawing in editor
            if (!Application.isPlaying)
            {
                _camera = GetComponent<Camera>();
                if (_camera == null) _camera = Camera.main;
                _playAreaZ = _playAreaSprite.transform.position.z;
                CalculateBounds();
            }

            Bounds spriteBounds = _playAreaSprite.bounds;

            // Draw sprite bounds (green)
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(spriteBounds.center, spriteBounds.size);

            // Draw water line (blue)
            Gizmos.color = Color.blue;
            float waterY = spriteBounds.max.y + _waterLineOffset;
            Gizmos.DrawLine(
                new Vector3(spriteBounds.min.x, waterY, _playAreaZ),
                new Vector3(spriteBounds.max.x, waterY, _playAreaZ)
            );

            // Draw camera Y bounds (cyan) - the range the camera center can move in
            Gizmos.color = Color.cyan;
            float centerY = (_minY + _maxY) / 2f;
            float height = _maxY - _minY;
            Vector3 center = new Vector3(transform.position.x, centerY, _playAreaZ);
            Gizmos.DrawWireCube(center, new Vector3(1f, height, 0.1f));

            // Draw horizontal lines at min/max camera Y positions
            Gizmos.color = Color.red;
            float lineWidth = 5f;
            Gizmos.DrawLine(
                new Vector3(transform.position.x - lineWidth, _minY, _playAreaZ),
                new Vector3(transform.position.x + lineWidth, _minY, _playAreaZ)
            );
            Gizmos.DrawLine(
                new Vector3(transform.position.x - lineWidth, _maxY, _playAreaZ),
                new Vector3(transform.position.x + lineWidth, _maxY, _playAreaZ)
            );

            // Draw current camera view at play area Z (yellow)
            if (_camera != null)
            {
                Gizmos.color = Color.yellow;
                float viewHeight = CameraHeight;
                Vector3 viewCenter = new Vector3(transform.position.x, transform.position.y, _playAreaZ);
                Gizmos.DrawWireCube(viewCenter, new Vector3(2f, viewHeight, 0.1f));

                // Draw lines showing where camera view bottom/top would be at min/max positions
                Gizmos.color = new Color(1f, 0.5f, 0f, 0.7f); // Orange
                float halfViewHeight = viewHeight / 2f;

                // At _minY, bottom of camera view
                Gizmos.DrawLine(
                    new Vector3(transform.position.x - lineWidth * 0.5f, _minY - halfViewHeight, _playAreaZ),
                    new Vector3(transform.position.x + lineWidth * 0.5f, _minY - halfViewHeight, _playAreaZ)
                );
                // At _maxY, top of camera view
                Gizmos.DrawLine(
                    new Vector3(transform.position.x - lineWidth * 0.5f, _maxY + halfViewHeight, _playAreaZ),
                    new Vector3(transform.position.x + lineWidth * 0.5f, _maxY + halfViewHeight, _playAreaZ)
                );
            }
        }
    }
}
