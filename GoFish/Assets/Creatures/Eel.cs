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
