using System.Collections;
using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Base class for all creatures with swimming AI behavior.
    /// Handles spawn/despawn and swim-wait-turn pattern.
    /// Saves and restores state when deactivated/activated.
    /// </summary>
    public abstract class BaseCreature : MonoBehaviour, ICreature
    {
        [Header("Swimming AI")]
        [SerializeField] private float _waitTimeMin = 0.5f;
        [SerializeField] private float _waitTimeMax = 2f;
        [SerializeField] private float _yVariation = 3f;
        [SerializeField] private float _arrivalDistance = 1f;

        private FishMovement _movement;
        private Coroutine _swimCoroutine;

        // Swimming bounds
        private float _boundMinX;
        private float _boundMaxX;
        private float _boundMinY;
        private float _boundMaxY;
        private Vector3 _initialTarget;
        private bool _boundsSet;

        // Current state
        private Vector3 _currentTarget;
        private bool _isSwimming;
        private bool _movingRight;

        // State preservation
        private bool _hasSavedState;
        private Vector3 _savedPosition;
        private Vector2 _savedVelocity;
        private bool _savedFacingRight;
        private float _savedWobblePhase;
        private Vector3 _savedTarget;
        private bool _savedMovingRight;
        private bool _savedIsWaiting;
        private float _savedWaitTimeRemaining;

        // Wait state tracking
        private bool _isWaiting;
        private float _waitStartTime;
        private float _totalWaitTime;

        public FishMovement Movement => _movement;
        public bool IsActive => gameObject.activeSelf;
        public bool HasSavedState => _hasSavedState;

        protected virtual void Awake()
        {
            _movement = GetComponent<FishMovement>();
            if (_movement == null)
            {
                _movement = gameObject.AddComponent<FishMovement>();
            }
        }

        /// <summary>
        /// Set the swimming bounds and initial target. Called before first activation.
        /// </summary>
        public void SetSwimmingBounds(float minX, float maxX, float minY, float maxY, Vector3 initialTarget)
        {
            _boundMinX = minX;
            _boundMaxX = maxX;
            _boundMinY = minY;
            _boundMaxY = maxY;
            _initialTarget = initialTarget;
            _boundsSet = true;
        }

        public virtual void Spawn()
        {
            gameObject.SetActive(true);

            // Restore state if we have it
            if (_hasSavedState)
            {
                RestoreState();
            }
            else if (_boundsSet)
            {
                // First activation - start swimming to initial target
                _currentTarget = _initialTarget;
                _movingRight = _initialTarget.x > transform.position.x;
                StartSwimmingInternal();
            }
        }

        public virtual void Despawn()
        {
            SaveState();
            StopSwimmingInternal();
            gameObject.SetActive(false);
        }

        private void SaveState()
        {
            if (_movement != null)
            {
                var state = _movement.SaveState();
                _savedPosition = state.position;
                _savedVelocity = state.velocity;
                _savedFacingRight = state.facingRight;
                _savedWobblePhase = state.wobblePhase;
            }
            else
            {
                _savedPosition = transform.position;
                _savedVelocity = Vector2.zero;
            }

            _savedTarget = _currentTarget;
            _savedMovingRight = _movingRight;
            _savedIsWaiting = _isWaiting;
            _savedWaitTimeRemaining = _isWaiting ? Mathf.Max(0, _totalWaitTime - (Time.time - _waitStartTime)) : 0f;

            _hasSavedState = true;
        }

        private void RestoreState()
        {
            // Restore movement state
            if (_movement != null)
            {
                var state = new MovementState
                {
                    position = _savedPosition,
                    velocity = _savedVelocity,
                    facingRight = _savedFacingRight,
                    wobblePhase = _savedWobblePhase,
                    targetPoint = _savedTarget,
                    hasTarget = true
                };
                _movement.RestoreState(state);
            }

            _currentTarget = _savedTarget;
            _movingRight = _savedMovingRight;

            // Resume swimming
            if (_swimCoroutine != null)
            {
                StopCoroutine(_swimCoroutine);
            }

            _swimCoroutine = StartCoroutine(SwimRoutineResume(_savedIsWaiting, _savedWaitTimeRemaining));

            _hasSavedState = false;
        }

        public void ClearSavedState()
        {
            _hasSavedState = false;
        }

        private void StartSwimmingInternal()
        {
            if (_swimCoroutine != null)
            {
                StopCoroutine(_swimCoroutine);
            }
            _swimCoroutine = StartCoroutine(SwimRoutine());
        }

        private void StopSwimmingInternal()
        {
            if (_swimCoroutine != null)
            {
                StopCoroutine(_swimCoroutine);
                _swimCoroutine = null;
            }

            _isSwimming = false;
            _isWaiting = false;

            if (_movement != null)
            {
                _movement.StopMoving();
            }
        }

        private IEnumerator SwimRoutine()
        {
            _isSwimming = true;
            _isWaiting = false;

            while (_isSwimming && gameObject.activeSelf)
            {
                // Move toward current target
                _movement.MoveTo(_currentTarget);

                // Wait until we reach the target
                while (_isSwimming && gameObject.activeSelf)
                {
                    float distance = Vector2.Distance(transform.position, _currentTarget);
                    if (distance < _arrivalDistance)
                    {
                        break;
                    }
                    yield return null;
                }

                if (!_isSwimming || !gameObject.activeSelf)
                    yield break;

                // Stop and wait
                _movement.StopMoving();

                _totalWaitTime = Random.Range(_waitTimeMin, _waitTimeMax);
                _waitStartTime = Time.time;
                _isWaiting = true;

                yield return new WaitForSeconds(_totalWaitTime);

                _isWaiting = false;

                if (!_isSwimming || !gameObject.activeSelf)
                    yield break;

                // Pick new target on opposite side
                _movingRight = !_movingRight;
                _currentTarget = CalculateNextTarget();
            }
        }

        private IEnumerator SwimRoutineResume(bool wasWaiting, float waitTimeRemaining)
        {
            _isSwimming = true;

            // If we were waiting, finish the wait
            if (wasWaiting && waitTimeRemaining > 0)
            {
                _isWaiting = true;
                _totalWaitTime = waitTimeRemaining;
                _waitStartTime = Time.time;

                yield return new WaitForSeconds(waitTimeRemaining);

                _isWaiting = false;

                if (!_isSwimming || !gameObject.activeSelf)
                    yield break;

                // Pick new target and continue
                _movingRight = !_movingRight;
                _currentTarget = CalculateNextTarget();
            }

            // Continue with normal swim loop
            while (_isSwimming && gameObject.activeSelf)
            {
                _movement.MoveTo(_currentTarget);

                while (_isSwimming && gameObject.activeSelf)
                {
                    float distance = Vector2.Distance(transform.position, _currentTarget);
                    if (distance < _arrivalDistance)
                    {
                        break;
                    }
                    yield return null;
                }

                if (!_isSwimming || !gameObject.activeSelf)
                    yield break;

                _movement.StopMoving();

                _totalWaitTime = Random.Range(_waitTimeMin, _waitTimeMax);
                _waitStartTime = Time.time;
                _isWaiting = true;

                yield return new WaitForSeconds(_totalWaitTime);

                _isWaiting = false;

                if (!_isSwimming || !gameObject.activeSelf)
                    yield break;

                _movingRight = !_movingRight;
                _currentTarget = CalculateNextTarget();
            }
        }

        private Vector3 CalculateNextTarget()
        {
            float targetX = _movingRight ? _boundMaxX : _boundMinX;
            float targetY = transform.position.y + Random.Range(-_yVariation, _yVariation);
            targetY = Mathf.Clamp(targetY, _boundMinY, _boundMaxY);
            float targetZ = transform.position.z;

            return new Vector3(targetX, targetY, targetZ);
        }

        protected virtual void OnDisable()
        {
            StopSwimmingInternal();
        }
    }
}