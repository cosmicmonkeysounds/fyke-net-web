using System.Collections.Generic;
using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Base interface for movement forces that can be applied to a creature.
    /// </summary>
    public interface IMovementForce
    {
        bool IsActive { get; }
        Vector2 CalculateForce(Vector2 currentPosition, Vector2 currentVelocity);
    }

    /// <summary>
    /// Interpolates toward a target point with configurable strength.
    /// </summary>
    [System.Serializable]
    public class PointForce : IMovementForce
    {
        [SerializeField] private float _strength = 5f;
        [SerializeField] private float _arrivalThreshold = 0.1f;

        private Vector2 _targetPoint;
        private bool _isActive;

        public bool IsActive => _isActive;
        public Vector2 TargetPoint => _targetPoint;
        public float Strength { get => _strength; set => _strength = value; }
        public float ArrivalThreshold { get => _arrivalThreshold; set => _arrivalThreshold = value; }

        public void SetTarget(Vector2 target)
        {
            _targetPoint = target;
            _isActive = true;
        }

        public void ClearTarget()
        {
            _isActive = false;
        }

        public Vector2 CalculateForce(Vector2 currentPosition, Vector2 currentVelocity)
        {
            if (!_isActive) return Vector2.zero;

            Vector2 toTarget = _targetPoint - currentPosition;
            float distance = toTarget.magnitude;

            if (distance < _arrivalThreshold)
            {
                _isActive = false;
                return -currentVelocity * _strength; // Damping to stop at target
            }

            // Smooth interpolation force toward target
            return toTarget.normalized * _strength;
        }
    }

    /// <summary>
    /// Adds oscillating wobble perpendicular to movement direction for fish-like swimming.
    /// </summary>
    [System.Serializable]
    public class WobbleForce : IMovementForce
    {
        [SerializeField] private float _amplitude = 0.5f;
        [SerializeField] private float _frequency = 3f;
        [SerializeField] private float _minSpeedForWobble = 0.1f;

        private float _phase;
        private bool _isActive = true;

        public bool IsActive => _isActive;
        public float Phase => _phase;
        public float Amplitude { get => _amplitude; set => _amplitude = value; }
        public float Frequency { get => _frequency; set => _frequency = value; }

        public void SetActive(bool active) => _isActive = active;
        public void ResetPhase() => _phase = 0f;
        public void SetPhase(float phase) => _phase = phase;

        public Vector2 CalculateForce(Vector2 currentPosition, Vector2 currentVelocity)
        {
            if (!_isActive) return Vector2.zero;

            float speed = currentVelocity.magnitude;
            if (speed < _minSpeedForWobble) return Vector2.zero;

            // Advance phase based on time
            _phase += Time.fixedDeltaTime * _frequency * Mathf.PI * 2f;

            // Calculate perpendicular direction (rotate velocity 90 degrees)
            Vector2 perpendicular = new Vector2(-currentVelocity.y, currentVelocity.x).normalized;

            // Sinusoidal wobble perpendicular to movement
            float wobbleStrength = Mathf.Sin(_phase) * _amplitude;

            // Scale wobble with speed for more natural motion
            wobbleStrength *= Mathf.Clamp01(speed);

            return perpendicular * wobbleStrength;
        }
    }

    /// <summary>
    /// Snapshot of movement state for save/restore.
    /// </summary>
    public struct MovementState
    {
        public Vector3 position;
        public Vector2 velocity;
        public bool facingRight;
        public float wobblePhase;
        public Vector2 targetPoint;
        public bool hasTarget;
    }

    /// <summary>
    /// Manages movement forces and applies them to a Rigidbody2D.
    /// Handles sprite flipping based on movement direction.
    /// </summary>
    public class FishMovement : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private Transform _spriteTransform;

        [Header("Movement")]
        [SerializeField] private float _maxSpeed = 5f;
        [SerializeField] private float _drag = 2f;

        [Header("Forces")]
        [SerializeField] private PointForce _pointForce = new PointForce();
        [SerializeField] private WobbleForce _wobbleForce = new WobbleForce();

        private Rigidbody2D _rb;
        private List<IMovementForce> _customForces = new List<IMovementForce>();
        private bool _facingRight = true;

        // Initial sprite rotation (the "right-facing" direction from prefab)
        private float _baseYRotation;

        public PointForce PointForce => _pointForce;
        public WobbleForce WobbleForce => _wobbleForce;
        public Rigidbody2D Rigidbody => _rb;
        public bool FacingRight => _facingRight;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();

            if (_rb == null)
            {
                _rb = gameObject.AddComponent<Rigidbody2D>();
            }

            // Configure rigidbody for 2D fish movement
            _rb.gravityScale = 0f;
            _rb.drag = _drag;
            _rb.angularDrag = 1f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            // Default sprite transform to this transform if not set
            if (_spriteTransform == null)
            {
                _spriteTransform = transform;
            }

            // Save the initial Y rotation as the "right-facing" baseline
            _baseYRotation = _spriteTransform.localEulerAngles.y;
        }

        private void FixedUpdate()
        {
            Vector2 totalForce = Vector2.zero;
            Vector2 currentPos = _rb.position;
            Vector2 currentVel = _rb.velocity;

            // Calculate point force
            totalForce += _pointForce.CalculateForce(currentPos, currentVel);

            // Calculate wobble force
            totalForce += _wobbleForce.CalculateForce(currentPos, currentVel);

            // Calculate custom forces
            foreach (var force in _customForces)
            {
                if (force.IsActive)
                {
                    totalForce += force.CalculateForce(currentPos, currentVel);
                }
            }

            // Apply force
            _rb.AddForce(totalForce);

            // Clamp velocity
            if (_rb.velocity.magnitude > _maxSpeed)
            {
                _rb.velocity = _rb.velocity.normalized * _maxSpeed;
            }

            // Update sprite facing direction
            UpdateFacing();
        }

        private void UpdateFacing()
        {
            float horizontalVelocity = _rb.velocity.x;
            const float threshold = 0.01f;

            if (horizontalVelocity > threshold && !_facingRight)
            {
                SetFacing(true);
            }
            else if (horizontalVelocity < -threshold && _facingRight)
            {
                SetFacing(false);
            }
        }

        private void SetFacing(bool faceRight)
        {
            _facingRight = faceRight;

            // Flip sprite by adding 180 degrees to the base rotation
            Vector3 rotation = _spriteTransform.localEulerAngles;
            rotation.y = faceRight ? _baseYRotation : _baseYRotation + 180f;
            _spriteTransform.localEulerAngles = rotation;
        }

        /// <summary>
        /// Move toward a target point.
        /// </summary>
        public void MoveTo(Vector2 target)
        {
            _pointForce.SetTarget(target);
        }

        /// <summary>
        /// Stop moving toward any target.
        /// </summary>
        public void StopMoving()
        {
            _pointForce.ClearTarget();
        }

        /// <summary>
        /// Enable or disable the wobble effect.
        /// </summary>
        public void SetWobbleEnabled(bool enabled)
        {
            _wobbleForce.SetActive(enabled);
        }

        /// <summary>
        /// Add a custom force to the movement system.
        /// </summary>
        public void AddForce(IMovementForce force)
        {
            if (!_customForces.Contains(force))
            {
                _customForces.Add(force);
            }
        }

        /// <summary>
        /// Remove a custom force from the movement system.
        /// </summary>
        public void RemoveForce(IMovementForce force)
        {
            _customForces.Remove(force);
        }

        /// <summary>
        /// Apply an instant impulse force.
        /// </summary>
        public void ApplyImpulse(Vector2 impulse)
        {
            _rb.AddForce(impulse, ForceMode2D.Impulse);
        }

        /// <summary>
        /// Immediately set facing direction.
        /// </summary>
        public void SetFacingDirection(bool faceRight)
        {
            SetFacing(faceRight);
        }

        /// <summary>
        /// Save current movement state for later restoration.
        /// </summary>
        public MovementState SaveState()
        {
            return new MovementState
            {
                position = transform.position,
                velocity = _rb != null ? _rb.velocity : Vector2.zero,
                facingRight = _facingRight,
                wobblePhase = _wobbleForce.Phase,
                targetPoint = _pointForce.TargetPoint,
                hasTarget = _pointForce.IsActive
            };
        }

        /// <summary>
        /// Restore movement state from a previous save.
        /// </summary>
        public void RestoreState(MovementState state)
        {
            // Set transform position for immediate visual update
            transform.position = state.position;

            // Teleport the rigidbody directly to avoid interpolation
            if (_rb != null)
            {
                // Use MovePosition for clean teleport, then set velocity
                _rb.position = state.position;
                _rb.velocity = state.velocity;
            }

            _facingRight = state.facingRight;
            SetFacing(state.facingRight);

            _wobbleForce.SetPhase(state.wobblePhase);

            if (state.hasTarget)
            {
                _pointForce.SetTarget(state.targetPoint);
            }
            else
            {
                _pointForce.ClearTarget();
            }
        }

        /// <summary>
        /// Set velocity directly (used when restoring state).
        /// </summary>
        public void SetVelocity(Vector2 velocity)
        {
            if (_rb != null)
            {
                _rb.velocity = velocity;
            }
        }

        /// <summary>
        /// Teleport to a position instantly (no interpolation).
        /// </summary>
        public void Teleport(Vector3 position)
        {
            transform.position = position;

            if (_rb != null)
            {
                _rb.position = position;
                _rb.velocity = Vector2.zero;
            }
        }
    }
}