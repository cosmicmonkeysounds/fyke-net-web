using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Score
{
    /// <summary>
    /// Lid state from the physical installation.
    /// </summary>
    public enum LidState
    {
        On,
        Off,
        Unknown
    }

    /// <summary>
    /// Manages the global eel score, syncing with a remote server.
    /// Polls the server periodically to keep all active games in sync.
    /// Handles lid state changes from ESP32 and triggers animations.
    /// Falls back to local score of 0 if connection fails.
    /// </summary>
    public class GlobalScoreManager : MonoBehaviour
    {
        [Header("API Configuration")]
        [SerializeField] private string _apiUrl = "https://johnjaniganmills.ca/eels/score_api.php";
        [SerializeField] private float _requestTimeout = 10f;

        [Header("Polling")]
        [SerializeField] private bool _enablePolling = true;
        [SerializeField] private float _pollInterval = 2f;
        [SerializeField] private float _reconnectDelay = 5f;

        [Header("Debug")]
        [SerializeField] private bool _logResponses = true;
#if UNITY_EDITOR
        [SerializeField] private bool _enableSpacebarLidTest = true;
        private bool _spaceWasPressed;
#endif

        private int _cachedScore;
        private bool _isConnected;
        private bool _isFetching;
        private bool _isLocked;
        private float _lockRemainingMs;
        private LidState _lidState = LidState.Unknown;
        private Coroutine _pollingCoroutine;

        /// <summary>
        /// Current cached score (may be out of sync with server).
        /// </summary>
        public int CurrentScore => _cachedScore;

        /// <summary>
        /// Whether we have successfully connected to the server.
        /// </summary>
        public bool IsConnected => _isConnected;

        /// <summary>
        /// Whether a request is currently in progress.
        /// </summary>
        public bool IsBusy => _isFetching;

        /// <summary>
        /// Whether score modifications are currently locked (during animation).
        /// </summary>
        public bool IsLocked => _isLocked;

        /// <summary>
        /// Remaining lock time in milliseconds.
        /// </summary>
        public float LockRemainingMs => _lockRemainingMs;

        /// <summary>
        /// Current lid state from the physical installation.
        /// </summary>
        public LidState CurrentLidState => _lidState;

        // Events
        public event Action<int> OnScoreUpdated;
        public event Action<bool> OnConnectionStatusChanged;
        public event Action<string> OnError;
        public event Action<LidState> OnLidStateChanged;
        public event Action OnLidRemoved;  // Triggers reset animation
        public event Action OnLidReplaced;

        /// <summary>
        /// Singleton instance.
        /// </summary>
        public static GlobalScoreManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            // Start polling for score updates
            if (_enablePolling)
            {
                StartPolling();
            }
            else
            {
                // Just fetch once if polling disabled
                FetchState();
            }
        }

        private void OnDestroy()
        {
            StopPolling();
        }

        private void OnApplicationPause(bool paused)
        {
            // Stop polling when app is paused, resume when unpaused
            if (paused)
            {
                StopPolling();
            }
            else if (_enablePolling)
            {
                StartPolling();
            }
        }

#if UNITY_EDITOR
        private void Update()
        {
            if (!_enableSpacebarLidTest) return;

            // Spacebar pressed - send lid off
            if (Input.GetKeyDown(KeyCode.Space) && !_spaceWasPressed)
            {
                _spaceWasPressed = true;
                Debug.Log("[GlobalScoreManager] Editor: Spacebar pressed - sending lid OFF");
                SendLidState("off");
            }
            // Spacebar released - send lid on
            else if (Input.GetKeyUp(KeyCode.Space) && _spaceWasPressed)
            {
                _spaceWasPressed = false;
                Debug.Log("[GlobalScoreManager] Editor: Spacebar released - sending lid ON");
                SendLidState("on");
            }
        }

        private void SendLidState(string state)
        {
            StartCoroutine(SendLidStateCoroutine(state));
        }

        private IEnumerator SendLidStateCoroutine(string state)
        {
            string jsonBody = $"{{\"lid\":\"{state}\"}}";
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

            using (UnityWebRequest request = new UnityWebRequest(_apiUrl, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = (int)_requestTimeout;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    ProcessResponse(request.downloadHandler.text);
                }
                else
                {
                    Debug.LogWarning($"[GlobalScoreManager] Failed to send lid state: {request.error}");
                }
            }
        }
#endif

        /// <summary>
        /// Start polling the server for score updates.
        /// </summary>
        public void StartPolling()
        {
            if (_pollingCoroutine != null) return;
            _pollingCoroutine = StartCoroutine(PollingCoroutine());
        }

        /// <summary>
        /// Stop polling the server.
        /// </summary>
        public void StopPolling()
        {
            if (_pollingCoroutine != null)
            {
                StopCoroutine(_pollingCoroutine);
                _pollingCoroutine = null;
            }
        }

        private IEnumerator PollingCoroutine()
        {
            while (true)
            {
                // Fetch current state (non-blocking check)
                yield return FetchStateCoroutine(null);

                // Wait before next poll (longer delay if disconnected)
                float delay = _isConnected ? _pollInterval : _reconnectDelay;
                yield return new WaitForSeconds(delay);
            }
        }

        /// <summary>
        /// Fetch the current state from the server.
        /// </summary>
        public void FetchState(Action<int> onComplete = null)
        {
            StartCoroutine(FetchStateCoroutine(onComplete));
        }

        /// <summary>
        /// Add to the global score (e.g., when an eel is caught).
        /// Will fail silently if score is locked during animation.
        /// </summary>
        public void AddScore(int amount, Action<int> onComplete = null)
        {
            StartCoroutine(AddScoreCoroutine(amount, onComplete));
        }

        /// <summary>
        /// Set the global score to a specific value.
        /// Will fail silently if score is locked during animation.
        /// </summary>
        public void SetScore(int score, Action<int> onComplete = null)
        {
            StartCoroutine(SetScoreCoroutine(score, onComplete));
        }

        private IEnumerator FetchStateCoroutine(Action<int> onComplete)
        {
            if (_isFetching) yield break;
            _isFetching = true;

            using (UnityWebRequest request = UnityWebRequest.Get(_apiUrl))
            {
                request.timeout = (int)_requestTimeout;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    ProcessResponse(request.downloadHandler.text);
                }
                else
                {
                    HandleError($"Failed to fetch state: {request.error}");
                }
            }

            _isFetching = false;
            onComplete?.Invoke(_cachedScore);
        }

        private IEnumerator AddScoreCoroutine(int amount, Action<int> onComplete)
        {
            if (_isFetching)
            {
                onComplete?.Invoke(_cachedScore);
                yield break;
            }

            // Don't even try if we know we're locked
            if (_isLocked)
            {
                if (_logResponses)
                {
                    Debug.Log("[GlobalScoreManager] Score locked, skipping add");
                }
                onComplete?.Invoke(_cachedScore);
                yield break;
            }

            _isFetching = true;

            string jsonBody = $"{{\"add\":{amount}}}";
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

            using (UnityWebRequest request = new UnityWebRequest(_apiUrl, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = (int)_requestTimeout;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    ProcessResponse(request.downloadHandler.text);
                }
                else
                {
                    HandleError($"Failed to add score: {request.error}");
                    // Optimistically update local cache anyway
                    _cachedScore += amount;
                    OnScoreUpdated?.Invoke(_cachedScore);
                }
            }

            _isFetching = false;
            onComplete?.Invoke(_cachedScore);
        }

        private IEnumerator SetScoreCoroutine(int score, Action<int> onComplete)
        {
            if (_isFetching)
            {
                onComplete?.Invoke(_cachedScore);
                yield break;
            }

            // Don't even try if we know we're locked
            if (_isLocked)
            {
                if (_logResponses)
                {
                    Debug.Log("[GlobalScoreManager] Score locked, skipping set");
                }
                onComplete?.Invoke(_cachedScore);
                yield break;
            }

            _isFetching = true;

            string jsonBody = $"{{\"score\":{score}}}";
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

            using (UnityWebRequest request = new UnityWebRequest(_apiUrl, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = (int)_requestTimeout;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    ProcessResponse(request.downloadHandler.text);
                }
                else
                {
                    HandleError($"Failed to set score: {request.error}");
                    // Update local cache anyway
                    _cachedScore = score;
                    OnScoreUpdated?.Invoke(_cachedScore);
                }
            }

            _isFetching = false;
            onComplete?.Invoke(_cachedScore);
        }

        private void ProcessResponse(string json)
        {
            if (_logResponses)
            {
                Debug.Log($"[GlobalScoreManager] Response: {json}");
            }

            try
            {
                StateResponse response = JsonUtility.FromJson<StateResponse>(json);

                if (response.success)
                {
                    // Update connection status
                    if (!_isConnected)
                    {
                        _isConnected = true;
                        OnConnectionStatusChanged?.Invoke(true);
                    }

                    // Update score
                    if (_cachedScore != response.score)
                    {
                        _cachedScore = response.score;
                        OnScoreUpdated?.Invoke(_cachedScore);
                    }

                    // Update lock status
                    _isLocked = response.locked;
                    _lockRemainingMs = response.lockRemainingMs;

                    // Update lid state
                    LidState newLidState = ParseLidState(response.lid);
                    if (_lidState != newLidState)
                    {
                        LidState oldState = _lidState;
                        _lidState = newLidState;
                        OnLidStateChanged?.Invoke(_lidState);
                    }

                    // Handle events from server
                    if (!string.IsNullOrEmpty(response.eventType))
                    {
                        HandleServerEvent(response.eventType);
                    }
                }
                else
                {
                    // Not a fatal error - might just be locked
                    if (_logResponses)
                    {
                        Debug.Log($"[GlobalScoreManager] API response not success: {response.error}");
                    }

                    // Still update state from response
                    _isLocked = response.locked;
                    _lockRemainingMs = response.lockRemainingMs;

                    LidState newLidState = ParseLidState(response.lid);
                    if (_lidState != newLidState)
                    {
                        _lidState = newLidState;
                        OnLidStateChanged?.Invoke(_lidState);
                    }
                }
            }
            catch (Exception e)
            {
                HandleError($"Failed to parse response: {e.Message}");
            }
        }

        private LidState ParseLidState(string lid)
        {
            if (string.IsNullOrEmpty(lid)) return LidState.Unknown;

            return lid.ToLower() switch
            {
                "on" => LidState.On,
                "off" => LidState.Off,
                _ => LidState.Unknown
            };
        }

        private void HandleServerEvent(string eventType)
        {
            if (_logResponses)
            {
                Debug.Log($"[GlobalScoreManager] Server event: {eventType}");
            }

            switch (eventType)
            {
                case "lid_removed":
                    OnLidRemoved?.Invoke();
                    break;

                case "lid_replaced":
                    OnLidReplaced?.Invoke();
                    break;
            }
        }

        private void HandleError(string message)
        {
            Debug.LogWarning($"[GlobalScoreManager] {message}");

            if (_isConnected)
            {
                _isConnected = false;
                OnConnectionStatusChanged?.Invoke(false);
            }

            OnError?.Invoke(message);
        }

        [Serializable]
        private class StateResponse
        {
            public int score;
            public string lid;
            public bool locked;
            public float lockRemainingMs;
            public bool success;
            public string error;
            [SerializeField] private string @event;
            public string eventType => @event;
        }
    }
}
