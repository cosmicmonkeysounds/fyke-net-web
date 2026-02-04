using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Eel creature - slower, more sinuous movement, deeper Z range (3-6).
    /// </summary>
    public class Eel : BaseCreature
    {
        [Header("Eel Settings")]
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
        }

        public override void Spawn()
        {
            base.Spawn();

            // Reset eel-specific state if needed
            if (Movement != null)
            {
                Movement.SetWobbleEnabled(true);
            }
        }
    }
}