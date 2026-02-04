using System.Collections.Generic;
using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Manages fish spawning with spatial awareness to avoid overlapping.
    /// </summary>
    public class FishSpawnManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CameraPanController _cameraController;
        [SerializeField] private Camera _camera;

        [Header("Prefabs")]
        [SerializeField] private GameObject _eelPrefab;
        [SerializeField] private GameObject _minnowPrefab;

        [Header("Fish Counts")]
        [SerializeField] private int _eelCount = 10;
        [SerializeField] private int _minnowCount = 20;

        [Header("Play Area Margins")]
        [SerializeField] private float _playAreaTopMargin = 1f;
        [SerializeField] private float _playAreaBottomMargin = 1f;
        [SerializeField] private float _playAreaLeftMargin = 0f;
        [SerializeField] private float _playAreaRightMargin = 0f;

        [Header("Spawn Settings")]
        [SerializeField] private float _spawnOffsetX = 3f;
        [SerializeField] private float _activationBuffer = 2f;

        [Header("Z Depth Ranges")]
        [SerializeField] private float _eelMinZ = 3f;
        [SerializeField] private float _eelMaxZ = 6f;
        [SerializeField] private float _minnowMinZ = 5f;
        [SerializeField] private float _minnowMaxZ = 8f;

        [Header("Spacing")]
        [Tooltip("Base sprite height for separation calculation")]
        [SerializeField] private float _baseSpriteHeight = 1f;
        [Tooltip("Minimum separation multiplier (1 = exactly sprite height)")]
        [SerializeField] private float _separationMultiplier = 1.5f;
        [Tooltip("Z difference threshold to consider fish 'close' in depth")]
        [SerializeField] private float _zProximityThreshold = 2f;
        [Tooltip("Randomness added to Y placement (0-1)")]
        [SerializeField] private float _placementRandomness = 0.3f;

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

            CalculateBoundsFromSprite();

            _fishContainer = new GameObject("Fish").transform;

            CreateAllFish();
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

            _playMinX = spriteBounds.min.x + _playAreaLeftMargin;
            _playMaxX = spriteBounds.max.x - _playAreaRightMargin;
            _playMinY = spriteBounds.min.y + _playAreaBottomMargin;
            _playMaxY = spriteBounds.max.y - _playAreaTopMargin;
            _playAreaZ = _cameraController.PlayAreaSprite.transform.position.z;
        }

        private void CreateAllFish()
        {
            // Track placed positions for spacing
            List<FishPlacement> placements = new List<FishPlacement>();

            // Create eels first (fewer, closer to camera)
            if (_eelPrefab != null)
            {
                CreateFishGroup(_eelPrefab, _eelCount, _eelMinZ, _eelMaxZ, "Eel", placements);
            }

            // Create minnows
            if (_minnowPrefab != null)
            {
                CreateFishGroup(_minnowPrefab, _minnowCount, _minnowMinZ, _minnowMaxZ, "Minnow", placements);
            }
        }

        private struct FishPlacement
        {
            public float y;
            public float z;
            public float apparentHeight;
        }

        private void CreateFishGroup(GameObject prefab, int count, float minZ, float maxZ, string namePrefix, List<FishPlacement> placements)
        {
            float playHeight = _playMaxY - _playMinY;

            // Distribute Z values evenly with some randomness
            for (int i = 0; i < count; i++)
            {
                // Base Y from even distribution
                float t = (float)i / Mathf.Max(1, count - 1);
                float baseY = Mathf.Lerp(_playMinY, _playMaxY, t);

                // Pick Z with some distribution
                float zT = (float)i / Mathf.Max(1, count - 1);
                float baseZ = Mathf.Lerp(minZ, maxZ, zT);
                float z = baseZ + Random.Range(-0.5f, 0.5f);
                z = Mathf.Clamp(z, minZ, maxZ);

                // Calculate apparent height at this Z
                float apparentHeight = GetApparentSizeAtZ(z, _baseSpriteHeight);
                float minSeparation = apparentHeight * _separationMultiplier;

                // Find a Y position that doesn't overlap with nearby fish
                float y = FindNonOverlappingY(baseY, z, minSeparation, placements);

                // Add randomness
                float randomOffset = Random.Range(-1f, 1f) * apparentHeight * _placementRandomness;
                y = Mathf.Clamp(y + randomOffset, _playMinY, _playMaxY);

                // Random X within play area
                float x = Random.Range(_playMinX, _playMaxX);

                // Record placement
                placements.Add(new FishPlacement
                {
                    y = y,
                    z = z,
                    apparentHeight = apparentHeight
                });

                // Create the fish
                CreateFish(prefab, new Vector3(x, y, z), $"{namePrefix}_{i}");
            }
        }

        private float FindNonOverlappingY(float preferredY, float z, float minSeparation, List<FishPlacement> placements)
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

        private void CreateFish(GameObject prefab, Vector3 position, string name)
        {
            GameObject go = Instantiate(prefab, position, Quaternion.identity, _fishContainer);
            go.name = name;

            BaseCreature creature = go.GetComponent<BaseCreature>();
            if (creature == null)
            {
                Debug.LogError($"Prefab {prefab.name} missing BaseCreature component!");
                Destroy(go);
                return;
            }

            FishMovement movement = go.GetComponent<FishMovement>();
            if (movement == null)
            {
                movement = go.AddComponent<FishMovement>();
            }

            // Random initial direction
            bool movingRight = Random.value > 0.5f;
            float targetX = movingRight ? _playMaxX + _spawnOffsetX : _playMinX - _spawnOffsetX;
            float targetY = position.y + Random.Range(-2f, 2f);
            targetY = Mathf.Clamp(targetY, _playMinY, _playMaxY);
            Vector3 target = new Vector3(targetX, targetY, position.z);

            go.SetActive(false);

            creature.SetSwimmingBounds(
                _playMinX - _spawnOffsetX,
                _playMaxX + _spawnOffsetX,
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

                // Objects further away appear smaller
                return actualSize * (referenceDistance / Mathf.Max(0.1f, distance));
            }
        }

        /// <summary>
        /// Find a Y position that avoids other fish close in Z.
        /// Called by fish when planning paths.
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

                    // Only check fish close in Z
                    if (Mathf.Abs(fish.transform.position.z - z) > _zProximityThreshold)
                        continue;

                    float otherApparent = GetApparentSizeAtZ(fish.transform.position.z, spriteHeight);
                    float combinedSeparation = (minSeparation + otherApparent) * 0.5f;
                    float yDistance = Mathf.Abs(bestY - fish.transform.position.y);

                    if (yDistance < combinedSeparation)
                    {
                        hasOverlap = true;

                        // Move away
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
            if (!Application.isPlaying && _cameraController != null && _cameraController.PlayAreaSprite != null)
            {
                CalculateBoundsFromSprite();
            }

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

            Gizmos.color = Color.yellow;
            float spawnZoneWidth = _spawnOffsetX;
            Vector3 leftSpawn = new Vector3(_playMinX - spawnZoneWidth / 2f, center.y, _playAreaZ);
            Vector3 rightSpawn = new Vector3(_playMaxX + spawnZoneWidth / 2f, center.y, _playAreaZ);
            Gizmos.DrawWireCube(leftSpawn, new Vector3(spawnZoneWidth, size.y, 1));
            Gizmos.DrawWireCube(rightSpawn, new Vector3(spawnZoneWidth, size.y, 1));

            if (_camera != null)
            {
                float cameraY = _camera.transform.position.y;
                float cameraZ = _camera.transform.position.z;

                float eelZ = (_eelMinZ + _eelMaxZ) / 2f;
                DrawActivationZone(cameraY, cameraZ, eelZ, new Color(1f, 0.5f, 0f, 0.3f));

                float minnowZ = (_minnowMinZ + _minnowMaxZ) / 2f;
                DrawActivationZone(cameraY, cameraZ, minnowZ, new Color(0f, 0.5f, 1f, 0.3f));
            }
        }

        private void DrawActivationZone(float cameraY, float cameraZ, float targetZ, Color color)
        {
            Gizmos.color = color;

            float distance = targetZ - cameraZ;
            float halfHeight = GetVisibleHalfHeightAtDistance(distance);

            float viewMinY = cameraY - halfHeight - _activationBuffer;
            float viewMaxY = cameraY + halfHeight + _activationBuffer;

            Vector3 viewCenter = new Vector3(
                (_playMinX + _playMaxX) / 2f,
                (viewMinY + viewMaxY) / 2f,
                targetZ
            );
            Vector3 viewSize = new Vector3(
                _playMaxX - _playMinX + _spawnOffsetX * 2,
                viewMaxY - viewMinY,
                0.1f
            );
            Gizmos.DrawWireCube(viewCenter, viewSize);
        }
    }
}
