using System.Collections.Generic;
using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Simplified fish spawn manager that pre-creates all fish at startup
    /// and activates/deactivates them based on camera scroll position.
    /// Accounts for perspective camera and Z-depth when calculating visibility.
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

        // Calculated bounds
        private float _playMinX;
        private float _playMaxX;
        private float _playMinY;
        private float _playMaxY;
        private float _playAreaZ;

        // All fish in the scene
        private List<BaseCreature> _allFish = new List<BaseCreature>();
        private Transform _fishContainer;

        private void Start()
        {
            // Create single parent for all fish
            _fishContainer = new GameObject("Fish").transform;
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_cameraController == null)
            {
                _cameraController = FindFirstObjectByType<CameraPanController>();
            }

            CalculateBoundsFromSprite();
            CreateAllFish();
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
            // Create eels distributed throughout the play area (no parent - global)
            if (_eelPrefab != null)
            {
                for (int i = 0; i < _eelCount; i++)
                {
                    float t = (float)i / Mathf.Max(1, _eelCount - 1);
                    float baseY = Mathf.Lerp(_playMinY, _playMaxY, t);
                    baseY += Random.Range(-2f, 2f);

                    CreateFish(_eelPrefab, baseY, _eelMinZ, _eelMaxZ, $"Eel_{i}");
                }
            }

            // Create minnows distributed throughout the play area (no parent - global)
            if (_minnowPrefab != null)
            {
                for (int i = 0; i < _minnowCount; i++)
                {
                    float t = (float)i / Mathf.Max(1, _minnowCount - 1);
                    float baseY = Mathf.Lerp(_playMinY, _playMaxY, t);
                    baseY += Random.Range(-1f, 1f);

                    CreateFish(_minnowPrefab, baseY, _minnowMinZ, _minnowMaxZ, $"Minnow_{i}");
                }
            }
        }

        private void CreateFish(GameObject prefab, float yPos, float minZ, float maxZ, string name)
        {
            // Spawn at random X position within play bounds
            float spawnX = Random.Range(_playMinX, _playMaxX);
            float z = Random.Range(minZ, maxZ);

            // Random initial direction
            bool movingRight = Random.value > 0.5f;

            Vector3 position = new Vector3(spawnX, yPos, z);

            // Instantiate under Fish container
            GameObject go = Instantiate(prefab, position, Quaternion.identity, _fishContainer);
            go.name = name;

            BaseCreature creature = go.GetComponent<BaseCreature>();
            if (creature == null)
            {
                Debug.LogError($"Prefab {prefab.name} missing BaseCreature component!");
                Destroy(go);
                return;
            }

            // Ensure it has FishMovement
            FishMovement movement = go.GetComponent<FishMovement>();
            if (movement == null)
            {
                movement = go.AddComponent<FishMovement>();
            }

            // Calculate initial target based on direction
            float targetX = movingRight ? _playMaxX + _spawnOffsetX : _playMinX - _spawnOffsetX;
            float targetY = yPos + Random.Range(-2f, 2f);
            targetY = Mathf.Clamp(targetY, _playMinY, _playMaxY);
            Vector3 target = new Vector3(targetX, targetY, z);

            // Start inactive - will be activated by Update if in range
            go.SetActive(false);

            // Store swimming parameters for when activated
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

                // Calculate visible height at this fish's Z depth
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
        /// Calculate the visible half-height at a given distance from camera.
        /// For perspective camera: halfHeight = distance * tan(fov/2)
        /// For orthographic camera: halfHeight = orthographicSize
        /// </summary>
        private float GetVisibleHalfHeightAtDistance(float distance)
        {
            if (_camera.orthographic)
            {
                return _camera.orthographicSize;
            }
            else
            {
                // Perspective: visible height depends on distance and FOV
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

            // Draw spawn zones
            Gizmos.color = Color.yellow;
            float spawnZoneWidth = _spawnOffsetX;

            Vector3 leftSpawn = new Vector3(_playMinX - spawnZoneWidth / 2f, center.y, _playAreaZ);
            Vector3 rightSpawn = new Vector3(_playMaxX + spawnZoneWidth / 2f, center.y, _playAreaZ);

            Gizmos.DrawWireCube(leftSpawn, new Vector3(spawnZoneWidth, size.y, 1));
            Gizmos.DrawWireCube(rightSpawn, new Vector3(spawnZoneWidth, size.y, 1));

            // Draw activation zones at different Z depths
            if (_camera != null)
            {
                float cameraY = _camera.transform.position.y;
                float cameraZ = _camera.transform.position.z;

                // Draw for eel Z range (average)
                float eelZ = (_eelMinZ + _eelMaxZ) / 2f;
                DrawActivationZone(cameraY, cameraZ, eelZ, new Color(1f, 0.5f, 0f, 0.3f));

                // Draw for minnow Z range (average)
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