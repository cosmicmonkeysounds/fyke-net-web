using System.Collections;
using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Base class for all creatures with procedurally generated swimming behavior.
    /// Simulates movement even while inactive.
    /// </summary>
    public abstract class BaseCreature : MonoBehaviour, ICreature
    {
        [Header("Behavior Configuration")]
        [SerializeField] protected FishBehaviorConfig _behaviorConfig = new FishBehaviorConfig();

        [Header("Movement Settings")]
        [SerializeField] private float _arrivalDistance = 0.5f;
        [SerializeField] private float _spriteHeight = 1f;

        private FishMovement _movement;
        private Coroutine _behaviorCoroutine;

        // Swimming bounds
        private float _boundMinX;
        private float _boundMaxX;
        private float _boundMinY;
        private float _boundMaxY;
        private bool _boundsSet;

        // Path state
        private float _pathStartX;
        private float _pathEndX;
        private float _currentProgressX;
        private bool _movingRight;

        // Simulation state (persists while inactive)
        private Vector3 _simulatedPosition;
        private Vector3 _currentTarget;
        private bool _isWaiting;
        private float _waitEndTime;
        private int _remainingProgressCount;
        private float _despawnTime;
        private bool _hasSimulationState;
        private float _moveSpeed = 3f; // Approximate speed for simulation

        // State preservation
        private bool _hasSavedState;
        private Vector3 _savedPosition;
        private Vector2 _savedVelocity;
        private bool _savedFacingRight;
        private float _savedWobblePhase;

        public FishMovement Movement => _movement;
        public bool IsActive => gameObject.activeSelf;
        public bool HasSavedState => _hasSavedState;
        public FishBehaviorConfig BehaviorConfig => _behaviorConfig;

        protected virtual void Awake()
        {
            _movement = GetComponent<FishMovement>();
            if (_movement == null)
            {
                _movement = gameObject.AddComponent<FishMovement>();
            }
        }

        /// <summary>
        /// Set the swimming bounds and initial direction. Called before first activation.
        /// </summary>
        public void SetSwimmingBounds(float minX, float maxX, float minY, float maxY, Vector3 initialTarget)
        {
            _boundMinX = minX;
            _boundMaxX = maxX;
            _boundMinY = minY;
            _boundMaxY = maxY;
            _boundsSet = true;

            _movingRight = initialTarget.x > transform.position.x;
            _pathStartX = transform.position.x;
            _pathEndX = _movingRight ? maxX : minX;
            _currentProgressX = _pathStartX;

            _simulatedPosition = transform.position;
            _currentTarget = initialTarget;
            _remainingProgressCount = _behaviorConfig.GetRandomProgressCount();
            _hasSimulationState = true;
        }

        /// <summary>
        /// Set the approximate move speed for offline simulation.
        /// </summary>
        public void SetSimulationSpeed(float speed)
        {
            _moveSpeed = speed;
        }

        public virtual void Spawn()
        {
            // Simulate forward if we have state and time has passed
            if (_hasSimulationState && _despawnTime > 0)
            {
                float elapsedTime = Time.time - _despawnTime;
                if (elapsedTime > 0)
                {
                    SimulateOffline(elapsedTime);
                }
            }

            // Apply simulated position
            if (_hasSimulationState)
            {
                transform.position = _simulatedPosition;
                if (_movement != null)
                {
                    _movement.Teleport(_simulatedPosition);
                }
            }

            gameObject.SetActive(true);

            if (_hasSavedState)
            {
                RestoreMovementState();
            }

            if (_boundsSet)
            {
                StartBehavior();
            }
        }

        public virtual void Despawn()
        {
            SaveState();
            StopBehavior();

            // Save current simulation state
            _simulatedPosition = transform.position;
            _despawnTime = Time.time;

            gameObject.SetActive(false);
        }

        /// <summary>
        /// Simulate fish movement offline for the given duration.
        /// </summary>
        private void SimulateOffline(float duration)
        {
            float timeRemaining = duration;
            int maxIterations = 1000; // Safety limit
            int iterations = 0;

            while (timeRemaining > 0 && iterations < maxIterations)
            {
                iterations++;

                if (_isWaiting)
                {
                    // Waiting - check if wait is complete
                    float waitRemaining = _waitEndTime - (_despawnTime + (duration - timeRemaining));
                    if (waitRemaining <= 0)
                    {
                        _isWaiting = false;
                        timeRemaining += waitRemaining; // Add back any overflow
                    }
                    else if (waitRemaining >= timeRemaining)
                    {
                        // Still waiting when time runs out
                        _waitEndTime = Time.time + (waitRemaining - timeRemaining);
                        return;
                    }
                    else
                    {
                        timeRemaining -= waitRemaining;
                        _isWaiting = false;
                    }
                }
                else
                {
                    // Moving toward target
                    float distanceToTarget = Vector3.Distance(_simulatedPosition, _currentTarget);
                    float travelTime = distanceToTarget / _moveSpeed;

                    if (travelTime <= timeRemaining)
                    {
                        // Reach target
                        _simulatedPosition = _currentTarget;
                        _currentProgressX = _simulatedPosition.x;
                        timeRemaining -= travelTime;

                        _remainingProgressCount--;

                        // Check if should wait
                        if (_behaviorConfig.ShouldWait())
                        {
                            float waitDuration = _behaviorConfig.GetRandomWaitDuration();
                            _isWaiting = true;
                            _waitEndTime = Time.time + waitDuration - timeRemaining;

                            if (waitDuration >= timeRemaining)
                            {
                                _waitEndTime = Time.time + (waitDuration - timeRemaining);
                                return;
                            }
                            timeRemaining -= waitDuration;
                            _isWaiting = false;
                        }

                        // Pick next target or turn around
                        if (_remainingProgressCount <= 0)
                        {
                            // Turn around
                            _movingRight = !_movingRight;
                            _pathStartX = _simulatedPosition.x;
                            _pathEndX = _movingRight ? _boundMaxX : _boundMinX;
                            _currentProgressX = _pathStartX;
                            _remainingProgressCount = _behaviorConfig.GetRandomProgressCount();
                        }

                        // Calculate next target
                        CalculateNextTarget();
                    }
                    else
                    {
                        // Move partially toward target
                        Vector3 direction = (_currentTarget - _simulatedPosition).normalized;
                        _simulatedPosition += direction * _moveSpeed * timeRemaining;
                        // Clamp to bounds
                        _simulatedPosition.x = Mathf.Clamp(_simulatedPosition.x, _boundMinX, _boundMaxX);
                        _simulatedPosition.y = Mathf.Clamp(_simulatedPosition.y, _boundMinY, _boundMaxY);
                        _currentProgressX = _simulatedPosition.x;
                        return;
                    }
                }
            }
        }

        private void CalculateNextTarget()
        {
            float progressAmount = _behaviorConfig.GetRandomProgressAmount();
            float totalDistance = Mathf.Abs(_pathEndX - _pathStartX);
            float direction = Mathf.Sign(_pathEndX - _pathStartX);
            float moveDistance = totalDistance * progressAmount;

            float targetX = _currentProgressX + (moveDistance * direction);
            // Clamp target X to swimming bounds
            targetX = Mathf.Clamp(targetX, _boundMinX, _boundMaxX);

            float targetY = _simulatedPosition.y + _behaviorConfig.GetRandomYVariation();
            targetY = Mathf.Clamp(targetY, _boundMinY, _boundMaxY);

            // Try to avoid overlapping with other fish at similar Z depth
            if (FishSpawnManager.Instance != null)
            {
                targetY = FishSpawnManager.Instance.GetNonOverlappingY(
                    targetY,
                    _simulatedPosition.z,
                    _spriteHeight,
                    this
                );
            }

            _currentTarget = new Vector3(targetX, targetY, _simulatedPosition.z);
        }

        /// <summary>
        /// Force the fish to evade from a position.
        /// </summary>
        public void Evade(Vector3 position, float distance = 3f)
        {
            StopBehavior();

            Vector3 awayDir = (transform.position - position).normalized;
            if (awayDir.magnitude < 0.01f)
            {
                awayDir = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f).normalized;
            }

            Vector3 evadeTarget = transform.position + awayDir * distance;
            evadeTarget.x = Mathf.Clamp(evadeTarget.x, _boundMinX, _boundMaxX);
            evadeTarget.y = Mathf.Clamp(evadeTarget.y, _boundMinY, _boundMaxY);

            StartCoroutine(EvadeRoutine(evadeTarget));
        }

        private IEnumerator EvadeRoutine(Vector3 target)
        {
            _movement?.MoveTo(target);

            while (gameObject.activeSelf)
            {
                float distance = Vector2.Distance(transform.position, target);
                if (distance < _arrivalDistance)
                {
                    break;
                }
                yield return null;
            }

            _currentProgressX = transform.position.x;
            _simulatedPosition = transform.position;
            StartBehavior();
        }

        private void StartBehavior()
        {
            if (_behaviorCoroutine != null)
            {
                StopCoroutine(_behaviorCoroutine);
            }
            _behaviorCoroutine = StartCoroutine(BehaviorRoutine());
        }

        private void StopBehavior()
        {
            if (_behaviorCoroutine != null)
            {
                StopCoroutine(_behaviorCoroutine);
                _behaviorCoroutine = null;
            }
            _movement?.StopMoving();
        }

        private IEnumerator BehaviorRoutine()
        {
            while (gameObject.activeSelf)
            {
                // Check if we're resuming a wait
                if (_isWaiting)
                {
                    float waitRemaining = _waitEndTime - Time.time;
                    if (waitRemaining > 0)
                    {
                        yield return new WaitForSeconds(waitRemaining);
                    }
                    _isWaiting = false;

                    if (!gameObject.activeSelf)
                        yield break;
                }

                // Continue with remaining progress count or start new path
                while (_remainingProgressCount > 0 && gameObject.activeSelf)
                {
                    // Move to current target
                    _movement?.MoveTo(_currentTarget);

                    while (gameObject.activeSelf)
                    {
                        float dist = Vector2.Distance(transform.position, _currentTarget);
                        if (dist < _arrivalDistance)
                        {
                            break;
                        }
                        yield return null;
                    }

                    if (!gameObject.activeSelf)
                        yield break;

                    _currentProgressX = transform.position.x;
                    _simulatedPosition = transform.position;
                    _movement?.StopMoving();

                    _remainingProgressCount--;

                    // Check if should wait
                    if (_behaviorConfig.ShouldWait())
                    {
                        float waitTime = _behaviorConfig.GetRandomWaitDuration();
                        _isWaiting = true;
                        _waitEndTime = Time.time + waitTime;
                        yield return new WaitForSeconds(waitTime);
                        _isWaiting = false;

                        if (!gameObject.activeSelf)
                            yield break;
                    }

                    // Calculate next target if more progress remaining
                    if (_remainingProgressCount > 0)
                    {
                        CalculateNextTarget();
                    }
                }

                // Path complete - turn around
                _movingRight = !_movingRight;
                _pathStartX = transform.position.x;
                _pathEndX = _movingRight ? _boundMaxX : _boundMinX;
                _currentProgressX = _pathStartX;
                _remainingProgressCount = _behaviorConfig.GetRandomProgressCount();
                CalculateNextTarget();

                yield return null;
            }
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
                _hasSavedState = true;
            }
        }

        private void RestoreMovementState()
        {
            if (_movement != null && _hasSavedState)
            {
                // Only restore velocity and facing, position comes from simulation
                _movement.SetVelocity(_savedVelocity);
                _movement.SetFacingDirection(_savedFacingRight);
            }
            _hasSavedState = false;
        }

        public void ClearSavedState()
        {
            _hasSavedState = false;
            _hasSimulationState = false;
        }

        protected virtual void OnDisable()
        {
            StopBehavior();
        }
    }
}
