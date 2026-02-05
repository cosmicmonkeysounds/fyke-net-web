using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Eel creature - slower, more sinuous movement.
    /// 80% chance to wait after progress, longer waits, fewer progress steps.
    /// </summary>
    public class Eel : BaseCreature
    {
        [Header("Eel Movement")]
        [SerializeField] private float _eelSpeed = 3f;
        [SerializeField] private float _eelWobbleAmplitude = 0.8f;
        [SerializeField] private float _eelWobbleFrequency = 2f;

        [Header("Hook Points")]
        [SerializeField] private Transform[] _hookPoints;

        /// <summary>
        /// Get the hook point nearest to the given world position.
        /// Returns the eel's transform if no hook points are defined.
        /// </summary>
        public Transform GetNearestHookPoint(Vector3 position)
        {
            if (_hookPoints == null || _hookPoints.Length == 0)
            {
                return transform;
            }

            Transform nearest = _hookPoints[0];
            float nearestDist = float.MaxValue;

            foreach (var point in _hookPoints)
            {
                if (point == null) continue;

                // Use X-Y distance only (ignore Z for depth)
                Vector2 pointXY = new Vector2(point.position.x, point.position.y);
                Vector2 posXY = new Vector2(position.x, position.y);
                float dist = Vector2.Distance(pointXY, posXY);

                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = point;
                }
            }

            return nearest ?? transform;
        }

        protected override void Awake()
        {
            base.Awake();

            // Configure eel-specific movement
            if (Movement != null)
            {
                Movement.PointForce.Strength = _eelSpeed;
                Movement.WobbleForce.Amplitude = _eelWobbleAmplitude;
                Movement.WobbleForce.Frequency = _eelWobbleFrequency;
            }

            // Set simulation speed to match actual movement
            SetSimulationSpeed(_eelSpeed * 0.8f); // Slightly slower due to wobble
        }

        public override void Spawn()
        {
            base.Spawn();

            if (Movement != null)
            {
                Movement.SetWobbleEnabled(true);
            }
        }
    }
}
