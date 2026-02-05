using UnityEngine;
using TMPro;

namespace Score
{
    /// <summary>
    /// Displays the global eel score using TextMeshPro.
    /// Handles lid removal animation trigger.
    /// </summary>
    public class ScoreDisplay : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private Animator _animator;

        [Header("Format")]
        [SerializeField] private string _scoreFormat = "Eels: {0}";
        [SerializeField] private string _offlineFormat = "Eels: {0} (offline)";
        [SerializeField] private string _lockedFormat = "Eels: {0} (resetting...)";

        [Header("Animation")]
        [SerializeField] private string _lidRemovedTrigger = "LidRemoved";
        [SerializeField] private string _lidReplacedTrigger = "LidReplaced";

        private void OnEnable()
        {
            if (GlobalScoreManager.Instance != null)
            {
                GlobalScoreManager.Instance.OnScoreUpdated += UpdateDisplay;
                GlobalScoreManager.Instance.OnConnectionStatusChanged += OnConnectionChanged;
                GlobalScoreManager.Instance.OnLidRemoved += OnLidRemoved;
                GlobalScoreManager.Instance.OnLidReplaced += OnLidReplaced;
                UpdateDisplay(GlobalScoreManager.Instance.CurrentScore);
            }
        }

        private void OnDisable()
        {
            if (GlobalScoreManager.Instance != null)
            {
                GlobalScoreManager.Instance.OnScoreUpdated -= UpdateDisplay;
                GlobalScoreManager.Instance.OnConnectionStatusChanged -= OnConnectionChanged;
                GlobalScoreManager.Instance.OnLidRemoved -= OnLidRemoved;
                GlobalScoreManager.Instance.OnLidReplaced -= OnLidReplaced;
            }
        }

        private void UpdateDisplay(int score)
        {
            if (_scoreText == null) return;

            string format;
            if (GlobalScoreManager.Instance == null || !GlobalScoreManager.Instance.IsConnected)
            {
                format = _offlineFormat;
            }
            else if (GlobalScoreManager.Instance.IsLocked)
            {
                format = _lockedFormat;
            }
            else
            {
                format = _scoreFormat;
            }

            _scoreText.text = string.Format(format, score);
        }

        private void OnConnectionChanged(bool connected)
        {
            if (GlobalScoreManager.Instance != null)
            {
                UpdateDisplay(GlobalScoreManager.Instance.CurrentScore);
            }
        }

        private void OnLidRemoved()
        {
            Debug.Log("[ScoreDisplay] Lid removed - triggering animation");

            if (_animator != null && !string.IsNullOrEmpty(_lidRemovedTrigger))
            {
                _animator.SetTrigger(_lidRemovedTrigger);
            }

            // Update display to show locked state
            if (GlobalScoreManager.Instance != null)
            {
                UpdateDisplay(GlobalScoreManager.Instance.CurrentScore);
            }
        }

        private void OnLidReplaced()
        {
            Debug.Log("[ScoreDisplay] Lid replaced");

            if (_animator != null && !string.IsNullOrEmpty(_lidReplacedTrigger))
            {
                _animator.SetTrigger(_lidReplacedTrigger);
            }

            // Update display
            if (GlobalScoreManager.Instance != null)
            {
                UpdateDisplay(GlobalScoreManager.Instance.CurrentScore);
            }
        }
    }
}
