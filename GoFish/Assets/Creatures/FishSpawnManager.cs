using System.Collections.Generic;
using UnityEngine;

namespace Creatures
{
    /// <summary>
    /// Simplified fish spawn manager that pre-creates all fish at startup
    /// and activates/deactivates them based on camera scroll position.
    /// </summary>
    public class FishSpawnManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CameraPanController _cameraController;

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

        // All fish in the scene
        private List<BaseCreature> _allFish = new List<BaseCreature>();

        private Transform _eelContainer;
        private Transform _minnowContainer;

        private void Start()
        {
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
                return;
            }

            Bounds spriteBounds = _cameraController.PlayAreaSprite.bounds;

            _playMinX = spriteBounds.min.x + _playAreaLeftMargin;
            _playMaxX = spriteBounds.max.x - _playAreaRightMargin;
            _playMinY = spriteBounds.min.y + _playAreaBottomMargin;
            _playMaxY = spriteBounds.max.y - _playAreaTopMargin;
        }

        private void CreateAllFish()
        {
            // Create containers
            _eelContainer = new GameObject("Eels").transform;
            _eelContainer.SetParent(transform);

            _minnowContainer = new GameObject("Minnows").transform;
            _minnowContainer.SetParent(transform);

            float playHeight = _playMaxY - _playMinY;

            // Create eels distributed throughout the play area
            if (_eelPrefab != null)
            {
                for (int i = 0; i < _eelCount; i++)
                {
                    float t = (float)i / Mathf.Max(1, _eelCount - 1);
                    float baseY = Mathf.Lerp(_playMinY, _playMaxY, t);
                    baseY += Random.Range(-2f, 2f); // Add some variation

                    CreateFish(_eelPrefab, _eelContainer, baseY, _eelMinZ, _eelMaxZ, i);
                }
            }

            // Create minnows distributed throughout the play area
            if (_minnowPrefab != null)
            {
                for (int i = 0; i < _minnowCount; i++)
                {
                    float t = (float)i / Mathf.Max(1, _minnowCount - 1);
                    float baseY = Mathf.Lerp(_playMinY, _playMaxY, t);
                    baseY += Random.Range(-1f, 1f); // Add some variation

                    CreateFish(_minnowPrefab, _minnowContainer, baseY, _minnowMinZ, _minnowMaxZ, i);
                }
            }
        }

        private void CreateFish(GameObject prefab, Transform container, float yPos, float minZ, float maxZ, int index)
        {
            // Spawn on left or right side randomly
            bool fromLeft = Random.value > 0.5f;
            float spawnX = fromLeft ? _playMinX - _spawnOffsetX : _playMaxX + _spawnOffsetX;
            float z = Random.Range(minZ, maxZ);

            Vector3 position = new Vector3(spawnX, yPos, z);

            GameObject go = Instantiate(prefab, position, Quaternion.identity, container);
            go.name = $"{prefab.name}_{index}";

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

            // Calculate initial target (opposite side)
            float targetX = fromLeft ? _playMaxX + _spawnOffsetX : _playMinX - _spawnOffsetX;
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
            float cameraY = _cameraController != null ? _cameraController.CameraY : Camera.main.transform.position.y;
            float cameraHeight = _cameraController != null ? _cameraController.CameraHeight : 10f;

            float viewMinY = cameraY - (cameraHeight / 2f) - _activationBuffer;
            float viewMaxY = cameraY + (cameraHeight / 2f) + _activationBuffer;

            foreach (var fish in _allFish)
            {
                if (fish == null) continue;

                float fishY = fish.transform.position.y;
                bool shouldBeActive = fishY >= viewMinY && fishY <= viewMaxY;

                if (shouldBeActive && !fish.gameObject.activeSelf)
                {
                    // Activate
                    fish.Spawn();
                }
                else if (!shouldBeActive && fish.gameObject.activeSelf)
                {
                    // Deactivate
                    fish.Despawn();
                }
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
                0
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

            Vector3 leftSpawn = new Vector3(_playMinX - spawnZoneWidth / 2f, center.y, 0);
            Vector3 rightSpawn = new Vector3(_playMaxX + spawnZoneWidth / 2f, center.y, 0);

            Gizmos.DrawWireCube(leftSpawn, new Vector3(spawnZoneWidth, size.y, 1));
            Gizmos.DrawWireCube(rightSpawn, new Vector3(spawnZoneWidth, size.y, 1));

            // Draw activation zone
            if (_cameraController != null)
            {
                Gizmos.color = new Color(0f, 1f, 1f, 0.5f);
                float camY = _cameraController.CameraY;
                float camHeight = _cameraController.CameraHeight;
                float viewMinY = camY - (camHeight / 2f) - _activationBuffer;
                float viewMaxY = camY + (camHeight / 2f) + _activationBuffer;

                Vector3 viewCenter = new Vector3(center.x, (viewMinY + viewMaxY) / 2f, 0);
                Vector3 viewSize = new Vector3(size.x + _spawnOffsetX * 2, viewMaxY - viewMinY, 1);
                Gizmos.DrawWireCube(viewCenter, viewSize);
            }
        }
    }
}