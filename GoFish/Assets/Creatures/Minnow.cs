using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Minnow creature - faster, tighter movements.
    /// 50% chance to wait after progress, shorter waits, more progress steps.
    /// </summary>
    public class Minnow : BaseCreature
    {
        [Header("Minnow Movement")]
        [SerializeField] private float _minnowSpeed = 5f;
        [SerializeField] private float _minnowWobbleAmplitude = 0.3f;
        [SerializeField] private float _minnowWobbleFrequency = 5f;

        protected override void Awake()
        {
            base.Awake();

            // Configure minnow-specific movement
            if (Movement != null)
            {
                Movement.PointForce.Strength = _minnowSpeed;
                Movement.WobbleForce.Amplitude = _minnowWobbleAmplitude;
                Movement.WobbleForce.Frequency = _minnowWobbleFrequency;
            }

            // Set simulation speed to match actual movement
            SetSimulationSpeed(_minnowSpeed * 0.8f); // Slightly slower due to wobble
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
