using UnityEngine;

namespace Hook
{
    /// <summary>
    /// Sprite pair for inactive/active states.
    /// </summary>
    [System.Serializable]
    public class SpriteStatePair
    {
        public Sprite inactiveSprite;
        public Sprite activeSprite;
    }

    /// <summary>
    /// Hook operating modes.
    /// </summary>
    public enum HookMode
    {
        /// <summary>Surface mode - single sprite at water line (Waiting state).</summary>
        Surface,
        /// <summary>Underwater idle - 3-sprite combo, inactive sprites.</summary>
        UnderwaterIdle,
        /// <summary>Underwater catching - 3-sprite combo, active sprites.</summary>
        UnderwaterCatching,
        /// <summary>Underwater reeling - 3-sprite combo, active sprites (fish hooked).</summary>
        UnderwaterReeling
    }

    /// <summary>
    /// Visual component for the fishing hook.
    /// Manages both surface sprite (waiting) and underwater sprites (casting).
    /// Responds to mode changes autonomously.
    /// </summary>
    public class Hook : MonoBehaviour
    {
        [Header("Surface Hook (Waiting State)")]
        [SerializeField] private SpriteRenderer _surfaceSprite;

        [Header("Underwater Hook (Casting State)")]
        [SerializeField] private SpriteRenderer _barbRenderer;
        [SerializeField] private SpriteRenderer _wireRenderer;
        [SerializeField] private SpriteRenderer _ballRenderer;

        [Header("Sprite States")]
        [SerializeField] private SpriteStatePair _barbSprites;
        [SerializeField] private SpriteStatePair _ballSprites;

        [Header("Anchors")]
        [SerializeField] private Transform _lineAnchor;

        private HookMode _currentMode = HookMode.Surface;

        /// <summary>
        /// Current hook mode.
        /// </summary>
        public HookMode CurrentMode => _currentMode;

        /// <summary>
        /// Whether the hook is in surface mode (waiting state).
        /// </summary>
        public bool IsSurfaceMode => _currentMode == HookMode.Surface;

        /// <summary>
        /// Whether the hook is in any underwater mode (casting state).
        /// </summary>
        public bool IsUnderwaterMode => _currentMode != HookMode.Surface;

        /// <summary>
        /// Whether the hook is actively catching or reeling.
        /// </summary>
        public bool IsActive => _currentMode == HookMode.UnderwaterCatching || _currentMode == HookMode.UnderwaterReeling;

        /// <summary>
        /// The anchor point where the fishing line attaches.
        /// </summary>
        public Transform LineAnchor => _lineAnchor;

        /// <summary>
        /// The position of the line anchor in world space.
        /// </summary>
        public Vector3 LineAnchorPosition => _lineAnchor != null ? _lineAnchor.position : transform.position;

        // Event fired when mode changes
        public event System.Action<HookMode> OnModeChanged;

        /// <summary>
        /// Set the hook mode. Updates all sprites automatically.
        /// </summary>
        public void SetMode(HookMode mode)
        {
            if (_currentMode == mode) return;

            _currentMode = mode;
            UpdateSprites();
            OnModeChanged?.Invoke(mode);
        }

        /// <summary>
        /// Switch to surface mode (waiting state).
        /// </summary>
        public void SetSurfaceMode()
        {
            SetMode(HookMode.Surface);
        }

        /// <summary>
        /// Switch to underwater mode with specified active state.
        /// </summary>
        public void SetUnderwaterMode(bool active)
        {
            SetMode(active ? HookMode.UnderwaterCatching : HookMode.UnderwaterIdle);
        }

        /// <summary>
        /// Set underwater hook to catching mode.
        /// </summary>
        public void SetCatching()
        {
            if (_currentMode == HookMode.Surface) return;
            SetMode(HookMode.UnderwaterCatching);
        }

        /// <summary>
        /// Set underwater hook to reeling mode (fish hooked).
        /// </summary>
        public void SetReeling()
        {
            if (_currentMode == HookMode.Surface) return;
            SetMode(HookMode.UnderwaterReeling);
        }

        /// <summary>
        /// Set underwater hook to idle mode.
        /// </summary>
        public void SetIdle()
        {
            if (_currentMode == HookMode.Surface) return;
            SetMode(HookMode.UnderwaterIdle);
        }

        private void UpdateSprites()
        {
            bool showSurface = _currentMode == HookMode.Surface;
            bool showUnderwater = !showSurface;
            bool useActiveSprites = _currentMode == HookMode.UnderwaterCatching ||
                                    _currentMode == HookMode.UnderwaterReeling;

            // Surface sprite
            if (_surfaceSprite != null)
                _surfaceSprite.enabled = showSurface;

            // Underwater sprites
            if (_barbRenderer != null)
                _barbRenderer.enabled = showUnderwater;
            if (_wireRenderer != null)
                _wireRenderer.enabled = showUnderwater;
            if (_ballRenderer != null)
                _ballRenderer.enabled = showUnderwater;

            if (!showUnderwater) return;

            // Set sprite states for underwater mode
            if (_barbRenderer != null && _barbSprites.inactiveSprite != null && _barbSprites.activeSprite != null)
            {
                _barbRenderer.sprite = useActiveSprites ? _barbSprites.activeSprite : _barbSprites.inactiveSprite;
            }

            if (_ballRenderer != null && _ballSprites.inactiveSprite != null && _ballSprites.activeSprite != null)
            {
                _ballRenderer.sprite = useActiveSprites ? _ballSprites.activeSprite : _ballSprites.inactiveSprite;
            }
        }

        private void Awake()
        {
            // Initialize to current mode
            UpdateSprites();
        }

        private void OnValidate()
        {
            UpdateSprites();
        }

        private void OnDrawGizmosSelected()
        {
            // Draw line anchor position
            if (_lineAnchor != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(_lineAnchor.position, 0.1f);
                Gizmos.DrawLine(transform.position, _lineAnchor.position);
            }
        }
    }
}
