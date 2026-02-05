using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Score
{
    /// <summary>
    /// Manages the global eel score, syncing with a remote server.
    /// Falls back to local score of 0 if connection fails.
    /// </summary>
    public class GlobalScoreManager : MonoBehaviour
    {
        [Header("API Configuration")]
        [SerializeField] private string _apiUrl = "https://johnjaniganmills.ca/eels/score_api.php";
        [SerializeField] private float _requestTimeout = 10f;

        [Header("Debug")]
        [SerializeField] private bool _logResponses = true;

        private int _cachedScore;
        private bool _isConnected;
        private bool _isFetching;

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

        // Events
        public event Action<int> OnScoreUpdated;
        public event Action<bool> OnConnectionStatusChanged;
        public event Action<string> OnError;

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
            // Fetch initial score on start
            FetchScore();
        }

        /// <summary>
        /// Fetch the current global score from the server.
        /// </summary>
        public void FetchScore(Action<int> onComplete = null)
        {
            StartCoroutine(FetchScoreCoroutine(onComplete));
        }

        /// <summary>
        /// Add to the global score (e.g., when an eel is caught).
        /// </summary>
        public void AddScore(int amount, Action<int> onComplete = null)
        {
            StartCoroutine(AddScoreCoroutine(amount, onComplete));
        }

        /// <summary>
        /// Set the global score to a specific value.
        /// </summary>
        public void SetScore(int score, Action<int> onComplete = null)
        {
            StartCoroutine(SetScoreCoroutine(score, onComplete));
        }

        private IEnumerator FetchScoreCoroutine(Action<int> onComplete)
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
                    HandleError($"Failed to fetch score: {request.error}");
                }
            }

            _isFetching = false;
            onComplete?.Invoke(_cachedScore);
        }

        private IEnumerator AddScoreCoroutine(int amount, Action<int> onComplete)
        {
            if (_isFetching) yield break;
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
            if (_isFetching) yield break;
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
                ScoreResponse response = JsonUtility.FromJson<ScoreResponse>(json);

                if (response.success)
                {
                    _cachedScore = response.score;

                    if (!_isConnected)
                    {
                        _isConnected = true;
                        OnConnectionStatusChanged?.Invoke(true);
                    }

                    OnScoreUpdated?.Invoke(_cachedScore);
                }
                else
                {
                    HandleError($"API error: {response.error}");
                }
            }
            catch (Exception e)
            {
                HandleError($"Failed to parse response: {e.Message}");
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
        private class ScoreResponse
        {
            public int score;
            public bool success;
            public string error;
        }
    }
}
