using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Configuration for density-based fish spawning.
    /// </summary>
    [System.Serializable]
    public class FishDensityConfig
    {
        public GameObject prefab;

        [Tooltip("Density curve: X = depth (0=top, 1=bottom), Y = relative density")]
        public AnimationCurve densityCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f);

        [Tooltip("Multiplier for the density curve")]
        public float densityMultiplier = 1f;

        [Tooltip("Z depth range for this fish type")]
        public Vector2 zRange = new Vector2(3f, 6f);

        [Tooltip("Base sprite height for spacing calculations")]
        public float spriteHeight = 1f;
    }

    /// <summary>
    /// Manages fish spawning with density-based distribution.
    /// </summary>
    public class FishSpawnManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CameraPanController _cameraController;
        [SerializeField] private Camera _camera;

        [Header("Fish Types")]
        [SerializeField] private FishDensityConfig _eelConfig = new FishDensityConfig
        {
            densityCurve = new AnimationCurve(
                new Keyframe(0f, 0.2f),  // Few eels at top
                new Keyframe(0.5f, 0.5f),
                new Keyframe(1f, 1f)      // Most eels at bottom
            ),
            densityMultiplier = 1f,
            zRange = new Vector2(3f, 6f),
            spriteHeight = 1.5f
        };

        [SerializeField] private FishDensityConfig _minnowConfig = new FishDensityConfig
        {
            densityCurve = new AnimationCurve(
                new Keyframe(0f, 1f),     // Most minnows at top
                new Keyframe(0.5f, 0.8f),
                new Keyframe(1f, 0.3f)    // Fewer minnows at bottom
            ),
            densityMultiplier = 1.5f,
            zRange = new Vector2(5f, 8f),
            spriteHeight = 0.5f
        };

        [Header("Density Settings")]
        [Tooltip("Base number of spawn attempts across the play area")]
        [SerializeField] private int _baseSpawnAttempts = 50;

        [Tooltip("Minimum spacing between fish as multiplier of sprite height")]
        [SerializeField] private float _separationMultiplier = 1.5f;

        [Tooltip("Z difference threshold to consider fish 'close' in depth")]
        [SerializeField] private float _zProximityThreshold = 2f;

        [Header("Play Area Margins")]
        [SerializeField] private float _playAreaTopMargin = 1f;
        [SerializeField] private float _playAreaBottomMargin = 1f;
        [SerializeField] private float _playAreaLeftMargin = 0f;
        [SerializeField] private float _playAreaRightMargin = 0f;

        [Header("Spawn Settings")]
        [SerializeField] private float _spawnOffsetX = 3f;
        [SerializeField] private float _activationBuffer = 2f;

        // Calculated bounds
        private float _playMinX;
        private float _playMaxX;
        private float _playMinY;
        private float _playMaxY;
        private float _playAreaZ;

        // All fish in the scene
        private List<BaseCreature> _allFish = new List<BaseCreature>();
        private Transform _fishContainer;

        // Static instance for fish to query
        private static FishSpawnManager _instance;
        public static FishSpawnManager Instance => _instance;

        private void Awake()
        {
            _instance = this;
        }

        private void Start()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_cameraController == null)
            {
                _cameraController = FindFirstObjectByType<CameraPanController>();
            }

            _fishContainer = new GameObject("Fish").transform;

            // Wait a frame for CameraPanController to initialize bounds, then spawn
            StartCoroutine(InitializeDelayed());
        }

        private IEnumerator InitializeDelayed()
        {
            // Wait two frames to ensure CameraPanController has initialized
            yield return null;
            yield return null;

            CalculateBoundsFromSprite();
            SpawnAllFish();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void CalculateBoundsFromSprite()
        {
            if (_cameraController == null || _cameraController.PlayAreaSprite == null)
            {
                Debug.LogWarning("FishSpawnManager: No play area sprite found, using defaults.");
                _playMinX = -10f;
                _playMaxX = 10f;
                _playMinY = -50f;
                _playMaxY = 50f;
                _playAreaZ = 0f;
                return;
            }

            Bounds spriteBounds = _cameraController.PlayAreaSprite.bounds;
            _playAreaZ = _cameraController.PlayAreaSprite.transform.position.z;

            // Use camera visible width for horizontal bounds (at play area Z)
            _playMinX = _cameraController.CameraLeftEdge + _playAreaLeftMargin;
            _playMaxX = _cameraController.CameraRightEdge - _playAreaRightMargin;

            // Use sprite bounds for vertical bounds (camera pans vertically)
            _playMinY = spriteBounds.min.y + _playAreaBottomMargin;
            _playMaxY = spriteBounds.max.y - _playAreaTopMargin;
        }

        /// <summary>
        /// Get the visible X bounds at a specific Z depth (accounts for perspective).
        /// </summary>
        private void GetVisibleXBoundsAtZ(float z, out float minX, out float maxX)
        {
            if (_camera == null || _camera.orthographic)
            {
                // Orthographic: same bounds at all depths
                minX = _playMinX;
                maxX = _playMaxX;
                return;
            }

            // Perspective: calculate visible width at this Z depth
            float cameraZ = _camera.transform.position.z;
            float cameraX = _camera.transform.position.x;
            float distance = Mathf.Abs(z - cameraZ);

            if (distance < 0.01f)
            {
                minX = _playMinX;
                maxX = _playMaxX;
                return;
            }

            float halfFovRad = _camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float visibleHeight = 2f * distance * Mathf.Tan(halfFovRad);
            float visibleWidth = visibleHeight * _camera.aspect;
            float halfWidth = visibleWidth / 2f;

            minX = cameraX - halfWidth + _playAreaLeftMargin;
            maxX = cameraX + halfWidth - _playAreaRightMargin;
        }

        private void SpawnAllFish()
        {
            // Track placed positions for spacing
            List<FishPlacement> placements = new List<FishPlacement>();

            // Sample points along the depth
            for (int i = 0; i < _baseSpawnAttempts; i++)
            {
                // Depth from 0 (top) to 1 (bottom)
                float depth = (float)i / (_baseSpawnAttempts - 1);
                float y = Mathf.Lerp(_playMaxY, _playMinY, depth); // Top to bottom

                // Try to spawn eel at this depth
                TrySpawnFishAtDepth(_eelConfig, depth, y, placements, "Eel");

                // Try to spawn minnow at this depth
                TrySpawnFishAtDepth(_minnowConfig, depth, y, placements, "Minnow");
            }

            Debug.Log($"FishSpawnManager: Spawned {_allFish.Count} fish total");
        }

        private void TrySpawnFishAtDepth(FishDensityConfig config, float depth, float baseY, List<FishPlacement> placements, string namePrefix)
        {
            if (config.prefab == null) return;

            // Sample the density curve
            float density = config.densityCurve.Evaluate(depth) * config.densityMultiplier;

            // Use density as spawn probability
            if (Random.value > density) return;

            // Pick Z within range
            float z = Random.Range(config.zRange.x, config.zRange.y);

            // Calculate apparent height at this Z
            float apparentHeight = GetApparentSizeAtZ(z, config.spriteHeight);
            float minSeparation = apparentHeight * _separationMultiplier;

            // Check if we can place here without overlapping
            float y = FindNonOverlappingY(baseY, z, minSeparation, config.spriteHeight, placements);

            // If the adjusted Y is too far from base, skip this spawn
            if (Mathf.Abs(y - baseY) > apparentHeight * 2f)
            {
                return;
            }

            // Get visible X bounds at this Z depth and pick random X within
            GetVisibleXBoundsAtZ(z, out float minX, out float maxX);
            float x = Random.Range(minX, maxX);

            // Record placement
            placements.Add(new FishPlacement
            {
                y = y,
                z = z,
                apparentHeight = apparentHeight
            });

            // Create the fish
            int index = _allFish.Count;
            CreateFish(config, new Vector3(x, y, z), $"{namePrefix}_{index}");
        }

        private struct FishPlacement
        {
            public float y;
            public float z;
            public float apparentHeight;
        }

        private float FindNonOverlappingY(float preferredY, float z, float minSeparation, float spriteHeight, List<FishPlacement> placements)
        {
            float bestY = preferredY;
            int maxAttempts = 10;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                bool hasOverlap = false;

                foreach (var placement in placements)
                {
                    // Only check fish close in Z
                    if (Mathf.Abs(placement.z - z) > _zProximityThreshold)
                        continue;

                    float combinedSeparation = (minSeparation + placement.apparentHeight) * 0.5f;
                    float yDistance = Mathf.Abs(bestY - placement.y);

                    if (yDistance < combinedSeparation)
                    {
                        hasOverlap = true;

                        // Try to move away from this fish
                        if (bestY > placement.y)
                        {
                            bestY = placement.y + combinedSeparation;
                        }
                        else
                        {
                            bestY = placement.y - combinedSeparation;
                        }

                        bestY = Mathf.Clamp(bestY, _playMinY, _playMaxY);
                        break;
                    }
                }

                if (!hasOverlap)
                    break;
            }

            return bestY;
        }

        private void CreateFish(FishDensityConfig config, Vector3 position, string fishName)
        {
            GameObject go = Instantiate(config.prefab, position, Quaternion.identity, _fishContainer);
            go.name = fishName;

            BaseCreature creature = go.GetComponent<BaseCreature>();
            if (creature == null)
            {
                Debug.LogError($"Prefab {config.prefab.name} missing BaseCreature component!");
                Destroy(go);
                return;
            }

            FishMovement movement = go.GetComponent<FishMovement>();
            if (movement == null)
            {
                movement = go.AddComponent<FishMovement>();
            }

            // Get visible X bounds at this fish's Z depth (perspective-correct)
            GetVisibleXBoundsAtZ(position.z, out float fishMinX, out float fishMaxX);

            // Random initial direction - initial target is off-screen to bring fish in
            bool movingRight = Random.value > 0.5f;
            float targetX = movingRight ? fishMaxX : fishMinX;
            float targetY = position.y + Random.Range(-2f, 2f);
            targetY = Mathf.Clamp(targetY, _playMinY, _playMaxY);
            Vector3 target = new Vector3(targetX, targetY, position.z);

            go.SetActive(false);

            // Swimming bounds are the visible area - fish turn around at screen edges
            creature.SetSwimmingBounds(
                fishMinX,
                fishMaxX,
                _playMinY,
                _playMaxY,
                target
            );

            _allFish.Add(creature);
        }

        private void Update()
        {
            if (_camera == null) return;

            float cameraY = _camera.transform.position.y;
            float cameraZ = _camera.transform.position.z;

            foreach (var fish in _allFish)
            {
                if (fish == null) continue;

                float fishY = fish.transform.position.y;
                float fishZ = fish.transform.position.z;

                float distanceFromCamera = fishZ - cameraZ;
                float visibleHalfHeight = GetVisibleHalfHeightAtDistance(distanceFromCamera);

                float viewMinY = cameraY - visibleHalfHeight - _activationBuffer;
                float viewMaxY = cameraY + visibleHalfHeight + _activationBuffer;

                bool shouldBeActive = fishY >= viewMinY && fishY <= viewMaxY;

                if (shouldBeActive && !fish.gameObject.activeSelf)
                {
                    fish.Spawn();
                }
                else if (!shouldBeActive && fish.gameObject.activeSelf)
                {
                    fish.Despawn();
                }
            }
        }

        /// <summary>
        /// Get apparent size of an object at a given Z depth.
        /// </summary>
        public float GetApparentSizeAtZ(float z, float actualSize)
        {
            if (_camera == null) return actualSize;

            if (_camera.orthographic)
            {
                return actualSize;
            }
            else
            {
                float cameraZ = _camera.transform.position.z;
                float distance = z - cameraZ;
                float referenceDistance = _playAreaZ - cameraZ;

                if (referenceDistance <= 0) return actualSize;

                return actualSize * (referenceDistance / Mathf.Max(0.1f, distance));
            }
        }

        /// <summary>
        /// Find a Y position that avoids other fish close in Z.
        /// </summary>
        public float GetNonOverlappingY(float preferredY, float z, float spriteHeight, BaseCreature excludeSelf)
        {
            float apparentHeight = GetApparentSizeAtZ(z, spriteHeight);
            float minSeparation = apparentHeight * _separationMultiplier;
            float bestY = preferredY;

            int maxAttempts = 5;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                bool hasOverlap = false;

                foreach (var fish in _allFish)
                {
                    if (fish == null || fish == excludeSelf || !fish.gameObject.activeSelf)
                        continue;

                    if (Mathf.Abs(fish.transform.position.z - z) > _zProximityThreshold)
                        continue;

                    float otherApparent = GetApparentSizeAtZ(fish.transform.position.z, spriteHeight);
                    float combinedSeparation = (minSeparation + otherApparent) * 0.5f;
                    float yDistance = Mathf.Abs(bestY - fish.transform.position.y);

                    if (yDistance < combinedSeparation)
                    {
                        hasOverlap = true;

                        if (bestY > fish.transform.position.y)
                        {
                            bestY = fish.transform.position.y + combinedSeparation;
                        }
                        else
                        {
                            bestY = fish.transform.position.y - combinedSeparation;
                        }

                        bestY = Mathf.Clamp(bestY, _playMinY, _playMaxY);
                        break;
                    }
                }

                if (!hasOverlap)
                    break;
            }

            return bestY;
        }

        private float GetVisibleHalfHeightAtDistance(float distance)
        {
            if (_camera.orthographic)
            {
                return _camera.orthographicSize;
            }
            else
            {
                float halfFovRad = _camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                return distance * Mathf.Tan(halfFovRad);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying)
            {
                // Get references for editor preview
                if (_camera == null) _camera = Camera.main;
                if (_cameraController == null) _cameraController = FindFirstObjectByType<CameraPanController>();

                if (_cameraController != null && _cameraController.PlayAreaSprite != null)
                {
                    CalculateBoundsFromSprite();
                }
            }

            // Draw play area
            Gizmos.color = Color.green;
            Vector3 center = new Vector3(
                (_playMinX + _playMaxX) / 2f,
                (_playMinY + _playMaxY) / 2f,
                _playAreaZ
            );
            Vector3 size = new Vector3(
                _playMaxX - _playMinX,
                _playMaxY - _playMinY,
                1
            );
            Gizmos.DrawWireCube(center, size);

            // Draw density gradient visualization
            if (_eelConfig.prefab != null || _minnowConfig.prefab != null)
            {
                float playHeight = _playMaxY - _playMinY;
                int steps = 20;

                for (int i = 0; i < steps; i++)
                {
                    float depth = (float)i / (steps - 1);
                    float y = Mathf.Lerp(_playMaxY, _playMinY, depth);

                    // Eel density (orange)
                    if (_eelConfig.prefab != null)
                    {
                        float eelDensity = _eelConfig.densityCurve.Evaluate(depth) * _eelConfig.densityMultiplier;
                        Gizmos.color = new Color(1f, 0.5f, 0f, eelDensity * 0.5f);
                        Gizmos.DrawCube(new Vector3(_playMinX - 1f, y, _playAreaZ), new Vector3(0.5f, playHeight / steps, 0.1f));
                    }

                    // Minnow density (blue)
                    if (_minnowConfig.prefab != null)
                    {
                        float minnowDensity = _minnowConfig.densityCurve.Evaluate(depth) * _minnowConfig.densityMultiplier;
                        Gizmos.color = new Color(0f, 0.5f, 1f, minnowDensity * 0.5f);
                        Gizmos.DrawCube(new Vector3(_playMaxX + 1f, y, _playAreaZ), new Vector3(0.5f, playHeight / steps, 0.1f));
                    }
                }
            }

            // Draw spawn zones at play area Z
            Gizmos.color = Color.yellow;
            float spawnZoneWidth = _spawnOffsetX;
            Vector3 leftSpawn = new Vector3(_playMinX - spawnZoneWidth / 2f, center.y, _playAreaZ);
            Vector3 rightSpawn = new Vector3(_playMaxX + spawnZoneWidth / 2f, center.y, _playAreaZ);
            Gizmos.DrawWireCube(leftSpawn, new Vector3(spawnZoneWidth, size.y, 1));
            Gizmos.DrawWireCube(rightSpawn, new Vector3(spawnZoneWidth, size.y, 1));

            // Draw depth-adjusted bounds for fish Z ranges
            if (_camera != null && !_camera.orthographic)
            {
                // Draw eel Z range bounds (orange)
                if (_eelConfig.prefab != null)
                {
                    DrawDepthBounds(_eelConfig.zRange.x, new Color(1f, 0.5f, 0f, 0.5f));
                    DrawDepthBounds(_eelConfig.zRange.y, new Color(1f, 0.5f, 0f, 0.3f));
                }

                // Draw minnow Z range bounds (blue)
                if (_minnowConfig.prefab != null)
                {
                    DrawDepthBounds(_minnowConfig.zRange.x, new Color(0f, 0.5f, 1f, 0.5f));
                    DrawDepthBounds(_minnowConfig.zRange.y, new Color(0f, 0.5f, 1f, 0.3f));
                }
            }
        }

        private void DrawDepthBounds(float z, Color color)
        {
            GetVisibleXBoundsAtZ(z, out float minX, out float maxX);
            Gizmos.color = color;
            Vector3 depthCenter = new Vector3(
                (minX + maxX) / 2f,
                (_playMinY + _playMaxY) / 2f,
                z
            );
            Vector3 depthSize = new Vector3(
                maxX - minX,
                _playMaxY - _playMinY,
                0.1f
            );
            Gizmos.DrawWireCube(depthCenter, depthSize);
        }
    }
}
