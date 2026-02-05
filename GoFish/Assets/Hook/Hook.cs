using UnityEngine;
using Creatures;
using Score;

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
        /// <summary>Hook is completely inactive and hidden.</summary>
        Inactive,
        /// <summary>Hook follows mouse, not clicking, using idle sprites.</summary>
        Idle,
        /// <summary>Click held, actively trying to catch, using active sprites.</summary>
        Catching,
        /// <summary>Click held with fish hooked, reeling in, using active sprites.</summary>
        Reeling
    }

    /// <summary>
    /// Controls the fishing hook, managing sprite states, mouse tracking, and eel catching.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class Hook : MonoBehaviour
    {
        [Header("Hook Components")]
        [SerializeField] private SpriteRenderer _barbRenderer;
        [SerializeField] private SpriteRenderer _wireRenderer;
        [SerializeField] private SpriteRenderer _ballRenderer;
        [SerializeField] private Transform _lineAnchor;
        [SerializeField] private Transform _mouseAnchor;

        [Header("Sprite States")]
        [SerializeField] private SpriteStatePair _barbSprites;
        [SerializeField] private SpriteStatePair _ballSprites;

        [Header("Movement")]
        [SerializeField] private float _followSpeed = 15f;
        [SerializeField] private float _catchingFollowSpeed = 12f;
        [SerializeField] private float _reelingFollowSpeed = 8f;
        [SerializeField] private float _boundaryPushback = 0.5f;

        [Header("Bounds Reference")]
        [SerializeField] private CameraPanController _cameraController;

        [Header("Catching")]
        [SerializeField] private string _eelTag = "Eel";
        [SerializeField] private float _catchRadius = 0.5f;
        [SerializeField] private float _hookedEelMaxDistance = 1.5f;
        [SerializeField] private float _eelPullStrength = 0.5f;
        [SerializeField] private float _hookPointSnapSpeed = 25f;

        private Rigidbody2D _rb;
        private Camera _camera;
        private HookMode _currentMode = HookMode.Inactive;
        private bool _fishingModeActive;

        // Initial transform state
        private float _initialZ;
        private Vector3 _initialScale;

        // Hooked eel state
        private BaseCreature _hookedEel;
        private Transform _hookedPoint;

        // Cached for overlap checks
        private static readonly Collider2D[] _overlapResults = new Collider2D[10];

        /// <summary>
        /// Current hook mode.
        /// </summary>
        public HookMode CurrentMode => _currentMode;

        /// <summary>
        /// Whether fishing mode is active (hook visible and following mouse).
        /// </summary>
        public bool IsFishingActive => _fishingModeActive;

        /// <summary>
        /// Whether actively trying to catch (click held).
        /// </summary>
        public bool IsCatching => _currentMode == HookMode.Catching || _currentMode == HookMode.Reeling;

        /// <summary>
        /// Whether an eel is currently hooked.
        /// </summary>
        public bool HasHookedEel => _hookedEel != null;

        /// <summary>
        /// The anchor point where the fishing line attaches.
        /// </summary>
        public Transform LineAnchor => _lineAnchor;

        /// <summary>
        /// The position of the line anchor in world space.
        /// </summary>
        public Vector3 LineAnchorPosition => _lineAnchor != null ? _lineAnchor.position : transform.position;

        // Events
        public System.Action<BaseCreature> OnEelHooked;
        public System.Action<BaseCreature> OnEelEscaped;
        public System.Action<BaseCreature> OnEelCaught;
        public System.Action<HookMode> OnModeChanged;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.bodyType = RigidbodyType2D.Kinematic; // We control position directly
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            _camera = Camera.main;

            // Store initial depth and scale for reference
            _initialZ = transform.position.z;
            _initialScale = transform.localScale;
        }

        private void Start()
        {
            // Confine cursor to window
            Cursor.lockState = CursorLockMode.Confined;

            SetupBounds();
            // Start in fishing mode for now (as per requirements)
            EnterFishingMode();
        }

        private void SetupBounds()
        {
            if (_cameraController == null)
            {
                _cameraController = FindFirstObjectByType<CameraPanController>();
            }
        }

        /// <summary>
        /// Get current bounds based on camera position (updates with camera scroll).
        /// </summary>
        private void GetCurrentBounds(out float minX, out float maxX, out float minY, out float maxY)
        {
            if (_cameraController != null)
            {
                // X bounds are fixed (camera doesn't pan horizontally)
                minX = _cameraController.CameraLeftEdge;
                maxX = _cameraController.CameraRightEdge;

                // Y bounds follow the camera (updates when camera scrolls)
                float cameraY = _camera.transform.position.y;
                float halfHeight = _cameraController.CameraHeight / 2f;
                minY = cameraY - halfHeight;
                maxY = cameraY + halfHeight;
            }
            else
            {
                // Fallback defaults
                minX = -10f;
                maxX = 10f;
                minY = _camera.transform.position.y - 5f;
                maxY = _camera.transform.position.y + 5f;
            }
        }

        private void Update()
        {
            if (!_fishingModeActive) return;

            HandleInput();

            // Update mouse anchor to track raw mouse position
            if (_mouseAnchor != null)
            {
                _mouseAnchor.position = GetMouseWorldPosition();
            }

            // Move hook toward mouse position
            MoveHookTowardMouse();

            // Check for eel catches using manual overlap (more reliable than physics callbacks)
            if (_currentMode == HookMode.Catching)
            {
                CheckForEelCatch();
            }
            else if (_currentMode == HookMode.Reeling)
            {
                CheckHookedEelState();
            }
        }

        private void CheckForEelCatch()
        {
            if (_hookedEel != null) return;

            // Use overlap circle to find eels (ignores Z depth, non-allocating)
            int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, _catchRadius, _overlapResults);

            for (int i = 0; i < hitCount; i++)
            {
                var hit = _overlapResults[i];
                if (hit.CompareTag(_eelTag))
                {
                    BaseCreature eel = hit.GetComponent<BaseCreature>();
                    if (eel != null)
                    {
                        HookEel(eel);
                        return;
                    }
                }
            }
        }

        private void MoveHookTowardMouse()
        {
            Vector3 mousePos = GetMouseWorldPosition();
            Vector3 hookPos = transform.position;

            // Get speed based on mode
            float speed = _currentMode switch
            {
                HookMode.Reeling => _reelingFollowSpeed,
                HookMode.Catching => _catchingFollowSpeed,
                _ => _followSpeed
            };

            // Calculate target position (mouse position, possibly pulled by eel)
            Vector3 targetPos = mousePos;

            // If we have a hooked eel, it pulls the hook toward itself
            if (_hookedEel != null)
            {
                Vector3 eelPos = _hookedEel.transform.position;
                Vector3 eelPull = (eelPos - hookPos) * _eelPullStrength;
                targetPos += eelPull;
            }

            // Move toward target
            Vector3 newPos = Vector3.MoveTowards(hookPos, targetPos, speed * Time.deltaTime);

            // Apply soft boundary constraints
            GetCurrentBounds(out float minX, out float maxX, out float minY, out float maxY);

            // Soft pushback from boundaries
            float margin = 0.5f;
            if (newPos.x < minX + margin)
            {
                float penetration = (minX + margin) - newPos.x;
                newPos.x += penetration * _boundaryPushback;
            }
            else if (newPos.x > maxX - margin)
            {
                float penetration = newPos.x - (maxX - margin);
                newPos.x -= penetration * _boundaryPushback;
            }

            if (newPos.y < minY + margin)
            {
                float penetration = (minY + margin) - newPos.y;
                newPos.y += penetration * _boundaryPushback;
            }
            else if (newPos.y > maxY - margin)
            {
                float penetration = newPos.y - (maxY - margin);
                newPos.y -= penetration * _boundaryPushback;
            }

            // Hard clamp as safety
            newPos.x = Mathf.Clamp(newPos.x, minX, maxX);
            newPos.y = Mathf.Clamp(newPos.y, minY, maxY);

            // Preserve initial Z depth
            newPos.z = _initialZ;

            // Update position directly (kinematic rigidbody)
            transform.position = newPos;
            _rb.position = newPos;
        }


        private void LateUpdate()
        {
            // Keep hooked eel attached to hook
            if (_hookedEel != null)
            {
                ConstrainHookedEel();
            }
        }

        private void ConstrainHookedEel()
        {
            if (_hookedPoint == null || _camera == null) return;

            // The hook point on the fish should visually align with the hook on screen
            // Account for perspective parallax by projecting through screen space

            Vector3 hookPos = transform.position;
            float eelZ = _hookedEel.transform.position.z;

            // Convert hook position to screen space
            Vector3 hookScreenPos = _camera.WorldToScreenPoint(hookPos);

            // Project that screen position to the eel's Z depth
            // This accounts for perspective parallax
            Vector3 targetScreenPos = new Vector3(hookScreenPos.x, hookScreenPos.y, Mathf.Abs(_camera.transform.position.z - eelZ));
            Vector3 targetWorldPos = _camera.ScreenToWorldPoint(targetScreenPos);

            // Calculate the offset from hook point to eel center (local to the eel)
            Vector3 hookPointLocalOffset = _hookedEel.transform.InverseTransformPoint(_hookedPoint.position);

            // Position the eel so its hook point is at the target world position
            // Account for the hook point's local offset and any scale differences
            Vector3 hookPointWorldOffset = _hookedEel.transform.TransformVector(hookPointLocalOffset);
            Vector3 newEelPos = targetWorldPos - hookPointWorldOffset + _hookedEel.transform.position - _hookedPoint.position;

            // Simpler approach: just offset the eel by how far the hook point needs to move
            Vector3 hookPointToTarget = targetWorldPos - _hookedPoint.position;
            newEelPos = _hookedEel.transform.position + hookPointToTarget;

            // Preserve the eel's Z depth
            newEelPos.z = eelZ;

            _hookedEel.transform.position = newEelPos;

            // Also update the eel's rigidbody if it has one
            if (_hookedEel.Movement != null && _hookedEel.Movement.Rigidbody != null)
            {
                _hookedEel.Movement.Rigidbody.position = newEelPos;
            }
        }

        private void HandleInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                // Start catching mode
                SetMode(HookMode.Catching);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                // Release hooked eel if we have one (manual release, not forced escape)
                if (_hookedEel != null)
                {
                    ReleaseEel(escaped: false);
                }

                // Return to idle mode
                SetMode(HookMode.Idle);
            }
        }


        private Vector3 GetMouseWorldPosition()
        {
            Vector3 mousePos = Input.mousePosition;
            mousePos.z = Mathf.Abs(_camera.transform.position.z);
            return _camera.ScreenToWorldPoint(mousePos);
        }

        private void CheckHookedEelState()
        {
            if (_hookedEel == null) return;

            GetCurrentBounds(out float minX, out float maxX, out _, out _);

            // Check if eel reached X bounds (escaped)
            float eelX = _hookedEel.transform.position.x;
            if (eelX <= minX || eelX >= maxX)
            {
                ReleaseEel(escaped: true);
            }

            // Player must manually release above water line to catch
            // (handled in ReleaseEel when mouse button is released)
        }

        private void HookEel(BaseCreature eel)
        {
            _hookedEel = eel;

            // Find the nearest hook point on the eel
            Vector3 hookPos = _mouseAnchor != null ? _mouseAnchor.position : transform.position;
            if (eel is Eel eelComponent)
            {
                _hookedPoint = eelComponent.GetNearestHookPoint(hookPos);
            }
            else
            {
                _hookedPoint = eel.transform;
            }

            // Snap hook to visually align with the hook point (accounting for perspective)
            // Project hook point's screen position to the hook's Z depth
            Vector3 hookPointScreenPos = _camera.WorldToScreenPoint(_hookedPoint.position);
            Vector3 snapScreenPos = new Vector3(hookPointScreenPos.x, hookPointScreenPos.y, Mathf.Abs(_camera.transform.position.z - _initialZ));
            Vector3 snapPos = _camera.ScreenToWorldPoint(snapScreenPos);
            snapPos.z = _initialZ;

            transform.position = snapPos;
            _rb.position = snapPos;

            // Switch to reeling mode
            SetMode(HookMode.Reeling);

            // Eel keeps swimming (fighting) - don't stop its movement
            // The eel will pull the hook as it tries to escape

            Debug.Log($"Hooked eel: {eel.name}");
            OnEelHooked?.Invoke(eel);
        }

        private void ReleaseEel(bool escaped)
        {
            if (_hookedEel == null) return;

            // Check if above water line (only counts if player manually released)
            float waterLineY = _cameraController != null ? _cameraController.WaterLineY : 0f;
            bool aboveWaterLine = transform.position.y >= waterLineY;

            // If player manually released above water line, it's a catch!
            if (!escaped && aboveWaterLine)
            {
                CatchEel();
                return;
            }

            // Otherwise, eel escapes
            BaseCreature eel = _hookedEel;
            _hookedEel = null;
            _hookedPoint = null;

            // Return to idle mode (or catching if still holding click)
            SetMode(Input.GetMouseButton(0) ? HookMode.Catching : HookMode.Idle);

            // Eel escapes - make it evade away from hook
            eel.Evade(transform.position, 5f);
            Debug.Log($"Eel escaped: {eel.name}");
            OnEelEscaped?.Invoke(eel);
        }

        private void CatchEel()
        {
            if (_hookedEel == null) return;

            BaseCreature eel = _hookedEel;
            _hookedEel = null;
            _hookedPoint = null;

            // Return to idle mode
            SetMode(HookMode.Idle);

            Debug.Log($"Caught eel: {eel.name}!");
            OnEelCaught?.Invoke(eel);

            // Increment global score
            if (GlobalScoreManager.Instance != null)
            {
                GlobalScoreManager.Instance.AddScore(1);
            }

            // Deactivate the caught eel
            eel.gameObject.SetActive(false);
        }

        /// <summary>
        /// Enter fishing mode - hook becomes visible and follows mouse.
        /// </summary>
        public void EnterFishingMode()
        {
            _fishingModeActive = true;
            Cursor.visible = false;
            SetMode(HookMode.Idle);
        }

        /// <summary>
        /// Exit fishing mode - hook becomes invisible.
        /// </summary>
        public void ExitFishingMode()
        {
            // Release any hooked eel
            if (_hookedEel != null)
            {
                ReleaseEel(escaped: true);
            }

            _fishingModeActive = false;
            Cursor.visible = true; // Show cursor but keep confined
            SetMode(HookMode.Inactive);
        }

        /// <summary>
        /// Set the hook mode, updating sprites accordingly.
        /// </summary>
        private void SetMode(HookMode mode)
        {
            if (_currentMode == mode) return;

            _currentMode = mode;
            UpdateSprites();
            OnModeChanged?.Invoke(mode);
        }

        private void UpdateSprites()
        {
            bool visible = _currentMode != HookMode.Inactive;
            bool useActiveSprites = _currentMode == HookMode.Catching || _currentMode == HookMode.Reeling;

            // Set visibility
            if (_barbRenderer != null) _barbRenderer.enabled = visible;
            if (_wireRenderer != null) _wireRenderer.enabled = visible;
            if (_ballRenderer != null) _ballRenderer.enabled = visible;

            if (!visible) return;

            // Set sprite states
            if (_barbRenderer != null && _barbSprites.inactiveSprite != null && _barbSprites.activeSprite != null)
            {
                _barbRenderer.sprite = useActiveSprites ? _barbSprites.activeSprite : _barbSprites.inactiveSprite;
            }

            if (_ballRenderer != null && _ballSprites.inactiveSprite != null && _ballSprites.activeSprite != null)
            {
                _ballRenderer.sprite = useActiveSprites ? _ballSprites.activeSprite : _ballSprites.inactiveSprite;
            }
        }

        private void OnValidate()
        {
            UpdateSprites();
        }

        private void OnDestroy()
        {
            // Restore cursor state
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private void OnDrawGizmosSelected()
        {
            // Draw catch radius
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _catchRadius);

            // Draw line anchor position
            if (_lineAnchor != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(_lineAnchor.position, 0.1f);
                Gizmos.DrawLine(transform.position, _lineAnchor.position);
            }

            // Draw mouse anchor position
            if (_mouseAnchor != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(_mouseAnchor.position, 0.1f);
            }

            // Draw bounds (only during play mode when camera is available)
            if (Application.isPlaying && _camera != null)
            {
                GetCurrentBounds(out float minX, out float maxX, out float minY, out float maxY);

                Gizmos.color = Color.cyan;
                Vector3 center = new Vector3((minX + maxX) / 2f, (minY + maxY) / 2f, 0f);
                Vector3 size = new Vector3(maxX - minX, maxY - minY, 0.1f);
                Gizmos.DrawWireCube(center, size);

                // Draw surface line (top of bounds = catch zone)
                Gizmos.color = Color.green;
                Gizmos.DrawLine(new Vector3(minX, maxY - 0.5f, 0f), new Vector3(maxX, maxY - 0.5f, 0f));
            }
        }
    }
}
