using UnityEngine;
using TMPro;

namespace Score
{
    /// <summary>
    /// Displays the global eel score using TextMeshPro.
    /// </summary>
    public class ScoreDisplay : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text _scoreText;

        [Header("Format")]
        [SerializeField] private string _scoreFormat = "Eels: {0}";
        [SerializeField] private string _offlineFormat = "Eels: {0} (offline)";

        private void OnEnable()
        {
            if (GlobalScoreManager.Instance != null)
            {
                GlobalScoreManager.Instance.OnScoreUpdated += UpdateDisplay;
                GlobalScoreManager.Instance.OnConnectionStatusChanged += OnConnectionChanged;
                UpdateDisplay(GlobalScoreManager.Instance.CurrentScore);
            }
        }

        private void OnDisable()
        {
            if (GlobalScoreManager.Instance != null)
            {
                GlobalScoreManager.Instance.OnScoreUpdated -= UpdateDisplay;
                GlobalScoreManager.Instance.OnConnectionStatusChanged -= OnConnectionChanged;
            }
        }

        private void UpdateDisplay(int score)
        {
            if (_scoreText == null) return;

            bool isConnected = GlobalScoreManager.Instance != null && GlobalScoreManager.Instance.IsConnected;
            string format = isConnected ? _scoreFormat : _offlineFormat;
            _scoreText.text = string.Format(format, score);
        }

        private void OnConnectionChanged(bool connected)
        {
            if (GlobalScoreManager.Instance != null)
            {
                UpdateDisplay(GlobalScoreManager.Instance.CurrentScore);
            }
        }
    }
}
