using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Minnow creature - faster, tighter wobble, farther Z range (5-8).
    /// </summary>
    public class Minnow : BaseCreature
    {
        [Header("Minnow Settings")]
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
        }

        public override void Spawn()
        {
            base.Spawn();

            // Reset minnow-specific state if needed
            if (Movement != null)
            {
                Movement.SetWobbleEnabled(true);
            }
        }
    }
}