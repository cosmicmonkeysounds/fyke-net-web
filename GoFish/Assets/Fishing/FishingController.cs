using System;
using UnityEngine;
using Creatures;

namespace Fishing
{
    /// <summary>
    /// Main controller for the fishing mechanic.
    /// Manages sub-states (Waiting, Casting) and shared resources.
    /// </summary>
    public class FishingController : MonoBehaviour
    {
        [Header("Sub-States")]
        [SerializeField] private WaitingState _waitingState;
        [SerializeField] private CastingState _castingState;

        [Header("Hook")]
        [SerializeField] private global::Hook.Hook _hook;

        [Header("Camera")]
        [SerializeField] private Camera _camera;
        [SerializeField] private CameraPanController _cameraPanController;

        [Header("Settings")]
        [SerializeField] private float _hookInitialZ = 0f;

        private FishingSubState _currentState;
        private Rigidbody2D _hookRigidbody;

        // Properties for sub-states to access
        public global::Hook.Hook Hook => _hook;
        public Transform HookTransform => _hook != null ? _hook.transform : null;
        public Camera Camera => _camera;
        public CameraPanController CameraPanController => _cameraPanController;
        public Rigidbody2D HookRigidbody => _hookRigidbody;
        public float HookInitialZ => _hookInitialZ;

        public FishingSubState CurrentState => _currentState;
        public bool IsWaiting => _currentState == _waitingState;
        public bool IsCasting => _currentState == _castingState;

        // Events
        public event Action OnCastStarted;
        public event Action OnCastComplete;
        public event Action<BaseCreature> OnEelCaught;
        public event Action<BaseCreature> OnEelEscaped;

        private void Awake()
        {
            if (_hook != null)
            {
                _hookRigidbody = _hook.GetComponent<Rigidbody2D>();

                if (_hookRigidbody != null)
                {
                    _hookRigidbody.gravityScale = 0f;
                    _hookRigidbody.bodyType = RigidbodyType2D.Kinematic;
                    _hookRigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;
                }

                // Store initial Z
                _hookInitialZ = _hook.transform.position.z;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            // Initialize sub-states
            _waitingState?.Initialize(this);
            _castingState?.Initialize(this);
        }

        private void Start()
        {
            // Start in waiting state
            TransitionTo(_waitingState);
        }

        private void Update()
        {
            _currentState?.Tick();
        }

        private void LateUpdate()
        {
            _currentState?.LateTick();
        }

        /// <summary>
        /// Transition to a new sub-state.
        /// </summary>
        public void TransitionTo(FishingSubState newState)
        {
            if (newState == null || newState == _currentState) return;

            _currentState?.Exit();
            _currentState = newState;
            _currentState.Enter();

            Debug.Log($"[FishingController] Transitioned to {newState.GetType().Name}");
        }

        /// <summary>
        /// Start casting (called from WaitingState on click).
        /// </summary>
        public void StartCasting()
        {
            OnCastStarted?.Invoke();
            TransitionTo(_castingState);
        }

        /// <summary>
        /// Return to waiting (called from CastingState when eel is caught).
        /// </summary>
        public void ReturnToWaiting()
        {
            TransitionTo(_waitingState);
        }

        /// <summary>
        /// Notify that an eel was caught.
        /// </summary>
        public void NotifyEelCaught(BaseCreature eel)
        {
            OnEelCaught?.Invoke(eel);
        }

        /// <summary>
        /// Notify that an eel escaped.
        /// </summary>
        public void NotifyEelEscaped(BaseCreature eel)
        {
            OnEelEscaped?.Invoke(eel);
        }

        /// <summary>
        /// Set hook position directly.
        /// </summary>
        public void SetHookPosition(Vector3 position)
        {
            if (_hook != null)
            {
                _hook.transform.position = position;
                if (_hookRigidbody != null)
                {
                    _hookRigidbody.position = position;
                }
            }
        }

        /// <summary>
        /// Convert screen position to world position at a given Z depth.
        /// </summary>
        public Vector3 ScreenToWorldAtZ(Vector3 screenPos, float z)
        {
            screenPos.z = Mathf.Abs(_camera.transform.position.z - z);
            return _camera.ScreenToWorldPoint(screenPos);
        }

        /// <summary>
        /// Convert world position to screen position.
        /// </summary>
        public Vector3 WorldToScreen(Vector3 worldPos)
        {
            return _camera.WorldToScreenPoint(worldPos);
        }

        /// <summary>
        /// Get mouse position in world space at the hook's Z depth.
        /// </summary>
        public Vector3 GetMouseWorldPosition()
        {
            Vector3 mousePos = Input.mousePosition;
            return ScreenToWorldAtZ(mousePos, _hookInitialZ);
        }
    }
}
