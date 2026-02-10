using System.Collections;
using UnityEngine;
using Creatures;
using Score;

namespace Fishing
{
    /// <summary>
    /// Casting sub-state: Active fishing with hook following mouse, catching eels.
    /// </summary>
    public class CastingState : FishingSubState
    {
        [Header("Movement")]
        [SerializeField] private float _followSpeed = 15f;
        [SerializeField] private float _catchingFollowSpeed = 12f;
        [SerializeField] private float _reelingFollowSpeed = 8f;
        [SerializeField] private float _boundaryPushback = 0.5f;

        [Header("Catching")]
        [SerializeField] private string _eelTag = "Eel";
        [SerializeField] private float _catchRadius = 0.5f;
        [SerializeField] private float _eelPullStrength = 0.5f;

        [Header("Catch Animation")]
        [SerializeField] private float _catchAnimationDuration = 1f;

        private enum CastingMode { Idle, Catching, Reeling }
        private CastingMode _mode = CastingMode.Idle;

        private BaseCreature _hookedEel;
        private Transform _hookedPoint;
        private bool _playingCatchAnimation;

        private static readonly Collider2D[] _overlapResults = new Collider2D[10];

        public override void Enter()
        {
            Debug.Log("[CastingState] Enter");

            // Set hook to underwater idle mode (shows 3-sprite combo, inactive sprites)
            // FishingLine will automatically enable via Hook.OnModeChanged
            if (_controller.Hook != null)
            {
                _controller.Hook.SetUnderwaterMode(active: false);
            }

            // Enable camera scrolling
            if (_controller.CameraPanController != null)
            {
                _controller.CameraPanController.enabled = true;
            }

            // Hide cursor
            Cursor.visible = false;

            _mode = CastingMode.Idle;
            _hookedEel = null;
            _hookedPoint = null;
            _playingCatchAnimation = false;
        }

        public override void Exit()
        {
            Debug.Log("[CastingState] Exit");

            // Release any hooked eel
            if (_hookedEel != null)
            {
                ReleaseEel(escaped: true);
            }
        }

        public override void Tick()
        {
            if (_playingCatchAnimation) return;

            HandleInput();
            MoveHookTowardMouse();

            if (_mode == CastingMode.Catching)
            {
                CheckForEelCatch();
            }
            else if (_mode == CastingMode.Reeling)
            {
                CheckHookedEelState();
            }
        }

        public override void LateTick()
        {
            if (_playingCatchAnimation) return;

            if (_hookedEel != null)
            {
                ConstrainHookedEel();
            }
        }

        private void HandleInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                SetMode(CastingMode.Catching);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                if (_hookedEel != null)
                {
                    ReleaseEel(escaped: false);
                }
                SetMode(CastingMode.Idle);
            }
        }

        private void SetMode(CastingMode newMode)
        {
            if (_mode == newMode) return;
            _mode = newMode;

            // Update hook sprites based on mode
            if (_controller.Hook != null)
            {
                switch (_mode)
                {
                    case CastingMode.Idle:
                        _controller.Hook.SetIdle();
                        break;
                    case CastingMode.Catching:
                        _controller.Hook.SetCatching();
                        break;
                    case CastingMode.Reeling:
                        _controller.Hook.SetReeling();
                        break;
                }
            }
        }

        private void MoveHookTowardMouse()
        {
            Vector3 mousePos = _controller.GetMouseWorldPosition();
            Vector3 hookPos = _controller.HookTransform.position;

            float speed = _mode switch
            {
                CastingMode.Reeling => _reelingFollowSpeed,
                CastingMode.Catching => _catchingFollowSpeed,
                _ => _followSpeed
            };

            Vector3 targetPos = mousePos;

            // If we have a hooked eel, it pulls the hook toward itself
            if (_hookedEel != null)
            {
                Vector3 eelPos = _hookedEel.transform.position;
                Vector3 eelPull = (eelPos - hookPos) * _eelPullStrength;
                targetPos += eelPull;
            }

            Vector3 newPos = Vector3.MoveTowards(hookPos, targetPos, speed * Time.deltaTime);

            // Apply boundary constraints
            if (PlayArea.Instance != null)
            {
                PlayArea.Instance.GetPlayableBounds(out float minX, out float maxX, out float minY, out float maxY);

                // Soft pushback
                float margin = 0.5f;
                if (newPos.x < minX + margin)
                {
                    float penetration = (minX + margin) - newPos.x;
                    newPos.x += penetration * _boundaryPushback;
                }
                else if (newPos.x > maxX - margin)
                {
                    float penetration = newPos.x - (maxX - margin);
                    newPos.x -= penetration * _boundaryPushback;
                }

                if (newPos.y < minY + margin)
                {
                    float penetration = (minY + margin) - newPos.y;
                    newPos.y += penetration * _boundaryPushback;
                }
                else if (newPos.y > maxY - margin)
                {
                    float penetration = newPos.y - (maxY - margin);
                    newPos.y -= penetration * _boundaryPushback;
                }

                // Hard clamp
                newPos.x = Mathf.Clamp(newPos.x, minX, maxX);
                newPos.y = Mathf.Clamp(newPos.y, minY, maxY);
            }

            newPos.z = _controller.HookInitialZ;
            _controller.SetHookPosition(newPos);
        }

        private void CheckForEelCatch()
        {
            if (_hookedEel != null) return;

            int hitCount = Physics2D.OverlapCircleNonAlloc(
                _controller.HookTransform.position,
                _catchRadius,
                _overlapResults
            );

            for (int i = 0; i < hitCount; i++)
            {
                var hit = _overlapResults[i];
                if (hit.CompareTag(_eelTag))
                {
                    BaseCreature eel = hit.GetComponent<BaseCreature>();
                    if (eel != null)
                    {
                        HookEel(eel);
                        return;
                    }
                }
            }
        }

        private void HookEel(BaseCreature eel)
        {
            _hookedEel = eel;

            // Find nearest hook point
            Vector3 hookPos = _controller.HookTransform.position;
            if (eel is Eel eelComponent)
            {
                _hookedPoint = eelComponent.GetNearestHookPoint(hookPos);
            }
            else
            {
                _hookedPoint = eel.transform;
            }

            // Snap hook to visually align with hook point (accounting for perspective)
            Camera cam = _controller.Camera;
            Vector3 hookPointScreenPos = cam.WorldToScreenPoint(_hookedPoint.position);
            Vector3 snapPos = _controller.ScreenToWorldAtZ(hookPointScreenPos, _controller.HookInitialZ);
            snapPos.z = _controller.HookInitialZ;
            _controller.SetHookPosition(snapPos);

            SetMode(CastingMode.Reeling);

            Debug.Log($"[CastingState] Hooked eel: {eel.name}");
        }

        private void CheckHookedEelState()
        {
            if (_hookedEel == null) return;

            if (PlayArea.Instance == null) return;

            PlayArea.Instance.GetPlayableBounds(out float minX, out float maxX, out _, out _);

            // Check if eel reached X bounds (escaped)
            float eelX = _hookedEel.transform.position.x;
            if (eelX <= minX || eelX >= maxX)
            {
                ReleaseEel(escaped: true);
            }
        }

        private void ConstrainHookedEel()
        {
            if (_hookedPoint == null || _controller.Camera == null) return;

            Camera cam = _controller.Camera;
            Vector3 hookPos = _controller.HookTransform.position;
            float eelZ = _hookedEel.transform.position.z;

            // Convert hook position to screen space, project to eel's Z depth
            Vector3 hookScreenPos = cam.WorldToScreenPoint(hookPos);
            Vector3 targetWorldPos = _controller.ScreenToWorldAtZ(hookScreenPos, eelZ);

            // Move eel so hook point aligns with target
            Vector3 hookPointToTarget = targetWorldPos - _hookedPoint.position;
            Vector3 newEelPos = _hookedEel.transform.position + hookPointToTarget;
            newEelPos.z = eelZ;

            _hookedEel.transform.position = newEelPos;

            if (_hookedEel.Movement != null && _hookedEel.Movement.Rigidbody != null)
            {
                _hookedEel.Movement.Rigidbody.position = newEelPos;
            }
        }

        private void ReleaseEel(bool escaped)
        {
            if (_hookedEel == null) return;

            // Check if above water line (catch success)
            float waterLineY = PlayArea.Instance != null ? PlayArea.Instance.WaterLineY : 0f;
            bool aboveWaterLine = _controller.HookTransform.position.y >= waterLineY;

            if (!escaped && aboveWaterLine)
            {
                CatchEel();
                return;
            }

            // Eel escapes
            BaseCreature eel = _hookedEel;
            _hookedEel = null;
            _hookedPoint = null;
            SetMode(Input.GetMouseButton(0) ? CastingMode.Catching : CastingMode.Idle);

            eel.Evade(_controller.HookTransform.position, 5f);
            Debug.Log($"[CastingState] Eel escaped: {eel.name}");
            _controller.NotifyEelEscaped(eel);
        }

        private void CatchEel()
        {
            if (_hookedEel == null) return;

            BaseCreature eel = _hookedEel;
            _hookedEel = null;
            _hookedPoint = null;

            Debug.Log($"[CastingState] Caught eel: {eel.name}!");

            // Increment global score
            if (GlobalScoreManager.Instance != null)
            {
                GlobalScoreManager.Instance.AddScore(1);
            }

            _controller.NotifyEelCaught(eel);

            // Start catch animation
            StartCoroutine(CatchAnimationCoroutine(eel));
        }

        private IEnumerator CatchAnimationCoroutine(BaseCreature eel)
        {
            _playingCatchAnimation = true;

            // TODO: Play catch animation on eel
            // For now, just wait and hide the eel
            yield return new WaitForSeconds(_catchAnimationDuration);

            eel.gameObject.SetActive(false);

            _playingCatchAnimation = false;

            // Return to waiting state
            _controller.ReturnToWaiting();
        }

        private void OnDrawGizmosSelected()
        {
            if (_controller?.HookTransform != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(_controller.HookTransform.position, _catchRadius);
            }
        }
    }
}
