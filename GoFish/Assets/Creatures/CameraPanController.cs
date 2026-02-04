using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Controls vertical camera panning based on cursor position.
    /// When cursor is in top/bottom 25% of screen, camera pans in that direction.
    /// Bounds are derived from a reference sprite.
    /// </summary>
    public class CameraPanController : MonoBehaviour
    {
        [Header("Play Area Reference")]
        [SerializeField] private SpriteRenderer _playAreaSprite;

        [Header("Bound Margins")]
        [SerializeField] private float _topMargin = 0f;
        [SerializeField] private float _bottomMargin = 0f;

        [Header("Panning Settings")]
        [SerializeField] private float _maxPanSpeed = 10f;
        [SerializeField] private float _edgeZonePercent = 0.25f;

        [Header("Cursor Lock")]
        [SerializeField] private bool _lockCursor = true;

        private Camera _camera;
        private float _minY;
        private float _maxY;
        private float _playAreaZ;

        public float MinY => _minY;
        public float MaxY => _maxY;
        public float CameraY => transform.position.y;
        public SpriteRenderer PlayAreaSprite => _playAreaSprite;

        /// <summary>
        /// Get the visible height at the play area's Z depth.
        /// </summary>
        public float CameraHeight
        {
            get
            {
                if (_camera == null) return 10f;

                if (_camera.orthographic)
                {
                    return _camera.orthographicSize * 2f;
                }
                else
                {
                    // Perspective: calculate visible height at play area Z
                    float distance = _playAreaZ - _camera.transform.position.z;
                    float halfFovRad = _camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                    return 2f * distance * Mathf.Tan(halfFovRad);
                }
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
            // Calculate bounds after Start so sprite positions are finalized
            CalculateBounds();

            // Clamp initial camera position to bounds
            Vector3 pos = transform.position;
            pos.y = Mathf.Clamp(pos.y, _minY, _maxY);
            transform.position = pos;

            Debug.Log($"CameraPanController: playAreaZ={_playAreaZ}, cameraZ={_camera.transform.position.z}, " +
                      $"distance={_playAreaZ - _camera.transform.position.z}, FOV={_camera.fieldOfView}, " +
                      $"cameraHeight={CameraHeight}, minY={_minY}, maxY={_maxY}, " +
                      $"spriteMin={_playAreaSprite.bounds.min.y}, spriteMax={_playAreaSprite.bounds.max.y}");

            if (_lockCursor)
            {
                Cursor.lockState = CursorLockMode.Confined;
            }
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

            // Get play area Z for perspective calculations
            _playAreaZ = _playAreaSprite.transform.position.z;

            Bounds spriteBounds = _playAreaSprite.bounds;

            // Camera bounds are inset by half the camera height so the camera stays within the sprite
            float halfCameraHeight = CameraHeight / 2f;

            _minY = spriteBounds.min.y + halfCameraHeight + _bottomMargin;
            _maxY = spriteBounds.max.y - halfCameraHeight - _topMargin;

            // Ensure min doesn't exceed max
            if (_minY > _maxY)
            {
                float center = (spriteBounds.min.y + spriteBounds.max.y) / 2f;
                _minY = center;
                _maxY = center;
            }
        }

        private void Update()
        {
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
        /// Returns -1 to 1 based on cursor position in edge zones.
        /// 0 = middle zone (no pan), positive = up, negative = down.
        /// </summary>
        private float CalculatePanDirection()
        {
            float mouseY = Input.mousePosition.y;
            float screenHeight = Screen.height;
            float normalizedY = mouseY / screenHeight;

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

            // Draw camera Y bounds
            Gizmos.color = Color.cyan;
            float centerY = (_minY + _maxY) / 2f;
            float height = _maxY - _minY;
            Vector3 center = new Vector3(transform.position.x, centerY, _playAreaZ);
            Gizmos.DrawWireCube(center, new Vector3(1f, height, 0.1f));

            // Draw current camera view at play area Z
            if (_camera != null)
            {
                Gizmos.color = Color.yellow;
                float viewHeight = CameraHeight;
                Vector3 viewCenter = new Vector3(transform.position.x, transform.position.y, _playAreaZ);
                Gizmos.DrawWireCube(viewCenter, new Vector3(2f, viewHeight, 0.1f));
            }
        }
    }
}
