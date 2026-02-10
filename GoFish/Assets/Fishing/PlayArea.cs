using UnityEngine;

namespace Fishing
{
    /// <summary>
    /// Defines the play area bounds and water line.
    /// Extracted from CameraPanController for better separation of concerns.
    /// </summary>
    public class PlayArea : MonoBehaviour
    {
        [Header("Sprites")]
        [SerializeField] private SpriteRenderer _backgroundSprite;
        [SerializeField] private SpriteRenderer _waterSprite;

        [Header("Water Line")]
        [SerializeField] private float _waterLineOffset = 0f;

        [Header("Margins")]
        [SerializeField] private float _topMargin = 0f;
        [SerializeField] private float _bottomMargin = 0f;
        [SerializeField] private float _leftMargin = 0f;
        [SerializeField] private float _rightMargin = 0f;

        /// <summary>
        /// The Y position of the water line (top of water sprite + offset).
        /// </summary>
        public float WaterLineY
        {
            get
            {
                if (_waterSprite == null) return 0f;
                return _waterSprite.bounds.max.y + _waterLineOffset;
            }
        }

        /// <summary>
        /// The bounds of the background sprite.
        /// </summary>
        public Bounds BackgroundBounds => _backgroundSprite != null ? _backgroundSprite.bounds : default;

        /// <summary>
        /// The bounds of the water sprite.
        /// </summary>
        public Bounds WaterBounds => _waterSprite != null ? _waterSprite.bounds : default;

        /// <summary>
        /// The Z depth of the play area (from background sprite).
        /// </summary>
        public float Depth => _backgroundSprite != null ? _backgroundSprite.transform.position.z : 0f;

        /// <summary>
        /// Get the playable bounds with margins applied.
        /// </summary>
        public void GetPlayableBounds(out float minX, out float maxX, out float minY, out float maxY)
        {
            if (_waterSprite == null)
            {
                minX = -10f;
                maxX = 10f;
                minY = -50f;
                maxY = 0f;
                return;
            }

            Bounds bounds = _waterSprite.bounds;
            minX = bounds.min.x + _leftMargin;
            maxX = bounds.max.x - _rightMargin;
            minY = bounds.min.y + _bottomMargin;
            maxY = bounds.max.y - _topMargin;
        }

        /// <summary>
        /// Get camera Y bounds (where camera center can be positioned).
        /// </summary>
        public void GetCameraYBounds(float cameraHeight, out float minY, out float maxY)
        {
            if (_waterSprite == null)
            {
                minY = -50f;
                maxY = 50f;
                return;
            }

            Bounds bounds = _waterSprite.bounds;
            float halfHeight = cameraHeight / 2f;

            minY = bounds.min.y + halfHeight + _bottomMargin;
            maxY = bounds.max.y - halfHeight - _topMargin;

            // Ensure min doesn't exceed max
            if (minY > maxY)
            {
                float center = (bounds.min.y + bounds.max.y) / 2f;
                minY = center;
                maxY = center;
            }
        }

        /// <summary>
        /// Get the camera Y position where its bottom edge aligns with the water line.
        /// Accounts for perspective by using visible height at play area depth.
        /// </summary>
        public float GetWaitingStateCameraY(Camera camera)
        {
            if (camera == null) return WaterLineY;

            float visibleHeight;
            if (camera.orthographic)
            {
                visibleHeight = camera.orthographicSize * 2f;
            }
            else
            {
                // Calculate visible height at play area depth
                float distance = Mathf.Abs(Depth - camera.transform.position.z);
                float halfFovRad = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                visibleHeight = 2f * distance * Mathf.Tan(halfFovRad);
            }

            // Camera center should be half the visible height above the water line
            return WaterLineY + (visibleHeight / 2f);
        }

        /// <summary>
        /// Singleton instance for easy access.
        /// </summary>
        public static PlayArea Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Multiple PlayArea instances found!");
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnDrawGizmosSelected()
        {
            // Draw water line
            if (_waterSprite != null)
            {
                Gizmos.color = Color.blue;
                float waterY = WaterLineY;
                Bounds bounds = _waterSprite.bounds;
                Gizmos.DrawLine(
                    new Vector3(bounds.min.x, waterY, Depth),
                    new Vector3(bounds.max.x, waterY, Depth)
                );
            }

            // Draw playable bounds
            GetPlayableBounds(out float minX, out float maxX, out float minY, out float maxY);
            Gizmos.color = Color.green;
            Vector3 center = new Vector3((minX + maxX) / 2f, (minY + maxY) / 2f, Depth);
            Vector3 size = new Vector3(maxX - minX, maxY - minY, 0.1f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
