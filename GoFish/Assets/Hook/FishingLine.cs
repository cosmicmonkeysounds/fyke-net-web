using UnityEngine;

namespace Hook
{
    /// <summary>
    /// Renders the fishing line from a start point to the hook's line anchor.
    /// Automatically enables/disables based on Hook mode.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class FishingLine : MonoBehaviour
    {
        [Header("Line Endpoints")]
        [SerializeField] private Transform _startPoint;
        [SerializeField] private Hook _hook;

        [Header("Line Settings")]
        [SerializeField] private float _lineWidth = 0.05f;
        [SerializeField] private Color _lineColor = Color.white;
        [SerializeField] private int _segmentCount = 20;

        [Header("Line Physics")]
        [SerializeField] private float _slack = 0.5f;
        [SerializeField] private float _swaySpeed = 1f;
        [SerializeField] private float _swayAmount = 0.1f;

        private LineRenderer _lineRenderer;
        private Vector3[] _linePoints;
        private float _swayPhase;

        public Transform StartPoint
        {
            get => _startPoint;
            set => _startPoint = value;
        }

        public Hook TargetHook
        {
            get => _hook;
            set
            {
                // Unsubscribe from old hook
                if (_hook != null)
                    _hook.OnModeChanged -= OnHookModeChanged;

                _hook = value;

                // Subscribe to new hook
                if (_hook != null)
                {
                    _hook.OnModeChanged += OnHookModeChanged;
                    OnHookModeChanged(_hook.CurrentMode);
                }
            }
        }

        private void Awake()
        {
            _lineRenderer = GetComponent<LineRenderer>();
            SetupLineRenderer();
            _linePoints = new Vector3[_segmentCount];
        }

        private void Start()
        {
            // Subscribe to hook mode changes
            if (_hook != null)
            {
                _hook.OnModeChanged += OnHookModeChanged;
                // Initialize based on current hook mode
                OnHookModeChanged(_hook.CurrentMode);
            }
        }

        private void OnDestroy()
        {
            // Unsubscribe from hook
            if (_hook != null)
                _hook.OnModeChanged -= OnHookModeChanged;
        }

        private void OnHookModeChanged(HookMode mode)
        {
            // Line is only visible in underwater modes
            bool showLine = mode != HookMode.Surface;
            _lineRenderer.enabled = showLine;
        }

        private void SetupLineRenderer()
        {
            _lineRenderer.positionCount = _segmentCount;
            _lineRenderer.startWidth = _lineWidth;
            _lineRenderer.endWidth = _lineWidth;
            _lineRenderer.startColor = _lineColor;
            _lineRenderer.endColor = _lineColor;
            _lineRenderer.useWorldSpace = true;
        }

        private void Update()
        {
            if (_startPoint == null || _hook == null) return;
            if (!_lineRenderer.enabled) return;

            _swayPhase += Time.deltaTime * _swaySpeed;
            UpdateLinePoints();
            _lineRenderer.SetPositions(_linePoints);
        }

        private void UpdateLinePoints()
        {
            Vector3 start = _startPoint.position;
            Vector3 end = _hook.LineAnchorPosition;

            for (int i = 0; i < _segmentCount; i++)
            {
                float t = (float)i / (_segmentCount - 1);

                // Base position: linear interpolation
                Vector3 point = Vector3.Lerp(start, end, t);

                // Add slack (catenary-like curve)
                float slackFactor = Mathf.Sin(t * Mathf.PI) * _slack;
                point.y -= slackFactor;

                // Add subtle sway
                float sway = Mathf.Sin(_swayPhase + t * Mathf.PI * 2f) * _swayAmount * (1f - Mathf.Abs(t - 0.5f) * 2f);
                point.x += sway;

                _linePoints[i] = point;
            }
        }

        /// <summary>
        /// Set the slack amount (how much the line droops).
        /// </summary>
        public void SetSlack(float slack)
        {
            _slack = slack;
        }

        /// <summary>
        /// Set line visual properties.
        /// </summary>
        public void SetLineAppearance(float width, Color color)
        {
            _lineWidth = width;
            _lineColor = color;

            if (_lineRenderer != null)
            {
                _lineRenderer.startWidth = width;
                _lineRenderer.endWidth = width;
                _lineRenderer.startColor = color;
                _lineRenderer.endColor = color;
            }
        }

        private void OnValidate()
        {
            if (_lineRenderer == null)
            {
                _lineRenderer = GetComponent<LineRenderer>();
            }

            if (_lineRenderer != null)
            {
                SetupLineRenderer();
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_startPoint == null || _hook == null) return;

            // Draw line path preview
            Gizmos.color = Color.cyan;
            Vector3 start = _startPoint.position;
            Vector3 end = _hook.LineAnchorPosition;

            Vector3 prev = start;
            for (int i = 1; i <= 10; i++)
            {
                float t = (float)i / 10;
                Vector3 point = Vector3.Lerp(start, end, t);
                point.y -= Mathf.Sin(t * Mathf.PI) * _slack;
                Gizmos.DrawLine(prev, point);
                prev = point;
            }

            // Draw endpoints
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(start, 0.1f);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(end, 0.1f);
        }
    }
}
