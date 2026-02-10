using UnityEngine;

namespace Fishing
{
    /// <summary>
    /// Waiting sub-state: Surface hook visible at water line, no scrolling, click to cast.
    /// Camera is positioned so its bottom edge is at the water line.
    /// </summary>
    public class WaitingState : FishingSubState
    {
        [Header("Surface Position")]
        [SerializeField] private float _surfaceYOffset = 0.5f;

        private bool _isCasting;
        private float _castAnimationTime;
        private Vector3 _castStartPos;
        private Vector3 _castTargetPos;
        private float _castDuration = 0.5f;

        public override void Enter()
        {
            Debug.Log("[WaitingState] Enter");

            // Set hook to surface mode (shows surface sprite, hides underwater sprites)
            // FishingLine will automatically disable via Hook.OnModeChanged
            if (_controller.Hook != null)
            {
                _controller.Hook.SetSurfaceMode();
            }

            // Disable camera scrolling
            if (_controller.CameraPanController != null)
            {
                _controller.CameraPanController.enabled = false;
            }

            // Position camera so its bottom is at water line
            PositionCameraAtWaterLine();

            // Position hook at water surface
            PositionHookAtSurface();

            // Hide cursor
            Cursor.visible = false;

            _isCasting = false;
        }

        public override void Exit()
        {
            Debug.Log("[WaitingState] Exit");
        }

        public override void Tick()
        {
            if (_isCasting)
            {
                UpdateCastAnimation();
                return;
            }

            // Hook follows mouse horizontally at water surface
            UpdateHookPosition();

            // Check for click to start casting
            if (Input.GetMouseButtonDown(0))
            {
                StartCastAnimation();
            }
        }

        private void PositionCameraAtWaterLine()
        {
            if (PlayArea.Instance == null || _controller.Camera == null) return;

            float cameraY = PlayArea.Instance.GetWaitingStateCameraY(_controller.Camera);

            Vector3 camPos = _controller.Camera.transform.position;
            camPos.y = cameraY;
            _controller.Camera.transform.position = camPos;
        }

        private void PositionHookAtSurface()
        {
            if (PlayArea.Instance == null) return;

            float waterY = PlayArea.Instance.WaterLineY + _surfaceYOffset;
            Vector3 mouseWorld = _controller.GetMouseWorldPosition();

            Vector3 pos = new Vector3(mouseWorld.x, waterY, _controller.HookInitialZ);
            _controller.SetHookPosition(pos);
        }

        private void UpdateHookPosition()
        {
            if (PlayArea.Instance == null)
            {
                Debug.LogWarning("[WaitingState] PlayArea.Instance is null!");
                return;
            }

            if (_controller.Hook == null)
            {
                Debug.LogWarning("[WaitingState] Hook is null!");
                return;
            }

            float waterY = PlayArea.Instance.WaterLineY + _surfaceYOffset;
            Vector3 mouseWorld = _controller.GetMouseWorldPosition();

            // Clamp X to playable bounds
            PlayArea.Instance.GetPlayableBounds(out float minX, out float maxX, out _, out _);
            float clampedX = Mathf.Clamp(mouseWorld.x, minX, maxX);

            Vector3 pos = new Vector3(clampedX, waterY, _controller.HookInitialZ);
            _controller.SetHookPosition(pos);
        }

        private void StartCastAnimation()
        {
            _isCasting = true;
            _castAnimationTime = 0f;

            // Start position is current hook position
            _castStartPos = _controller.HookTransform.position;

            // Target position is off-screen to the left or right (random)
            float screenWidth = Screen.width;
            float screenHeight = Screen.height;

            bool castLeft = Random.value > 0.5f;
            float offScreenX = castLeft ? -screenWidth * 0.2f : screenWidth * 1.2f;
            float offScreenY = screenHeight * 1.2f;

            _castTargetPos = _controller.ScreenToWorldAtZ(new Vector3(offScreenX, offScreenY, 0f), _controller.HookInitialZ);

            Debug.Log($"[WaitingState] Starting cast animation: {_castStartPos} -> {_castTargetPos}");
        }

        private void UpdateCastAnimation()
        {
            _castAnimationTime += Time.deltaTime;
            float t = _castAnimationTime / _castDuration;

            if (t >= 1f)
            {
                // Cast animation complete - transition to casting state
                _controller.SetHookPosition(_castTargetPos);
                _isCasting = false;
                _controller.StartCasting();
                return;
            }

            // Ease out animation
            float easedT = 1f - Mathf.Pow(1f - t, 3f);
            Vector3 pos = Vector3.Lerp(_castStartPos, _castTargetPos, easedT);
            _controller.SetHookPosition(pos);
        }
    }
}
