using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Configuration for procedurally generated fish behavior.
    /// </summary>
    [System.Serializable]
    public class FishBehaviorConfig
    {
        [Header("Progress Actions")]
        [Tooltip("Min/Max number of Progress actions per path")]
        [SerializeField] private Vector2Int _progressCountRange = new Vector2Int(2, 4);

        [Tooltip("Min/Max percentage (0-1) of path to travel per Progress")]
        [SerializeField] private Vector2 _progressAmountRange = new Vector2(0.2f, 0.4f);

        [Header("Wait Behavior")]
        [Tooltip("Chance (0-1) to Wait after each Progress. 0 = never wait, 1 = always wait")]
        [Range(0f, 1f)]
        [SerializeField] private float _waitChance = 0.5f;

        [Tooltip("Min/Max wait duration in seconds")]
        [SerializeField] private Vector2 _waitDurationRange = new Vector2(0.3f, 1f);

        [Header("Y Variation")]
        [Tooltip("Min/Max Y offset when selecting next target")]
        [SerializeField] private Vector2 _yVariationRange = new Vector2(-1f, 1f);

        // Public accessors
        public Vector2Int ProgressCountRange => _progressCountRange;
        public Vector2 ProgressAmountRange => _progressAmountRange;
        public float WaitChance => _waitChance;
        public Vector2 WaitDurationRange => _waitDurationRange;
        public Vector2 YVariationRange => _yVariationRange;

        /// <summary>
        /// Get a random progress count within the configured range.
        /// </summary>
        public int GetRandomProgressCount()
        {
            return Random.Range(_progressCountRange.x, _progressCountRange.y + 1);
        }

        /// <summary>
        /// Get a random progress amount (0-1) within the configured range.
        /// </summary>
        public float GetRandomProgressAmount()
        {
            return Random.Range(_progressAmountRange.x, _progressAmountRange.y);
        }

        /// <summary>
        /// Determine if fish should wait after a progress action.
        /// </summary>
        public bool ShouldWait()
        {
            return Random.value < _waitChance;
        }

        /// <summary>
        /// Get a random wait duration within the configured range.
        /// </summary>
        public float GetRandomWaitDuration()
        {
            return Random.Range(_waitDurationRange.x, _waitDurationRange.y);
        }

        /// <summary>
        /// Get a random Y variation within the configured range.
        /// </summary>
        public float GetRandomYVariation()
        {
            return Random.Range(_yVariationRange.x, _yVariationRange.y);
        }
    }
}
