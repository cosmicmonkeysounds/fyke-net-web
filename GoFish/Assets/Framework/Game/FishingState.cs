using Framework.StateMachine;
using UnityEngine;
using Fishing;

namespace Framework.Game
{
    /// <summary>
    /// Main fishing game state.
    /// Manages the FishingController and its sub-states (Waiting, Casting).
    /// </summary>
    public class FishingState : BaseState
    {
        [Header("Fishing")]
        [SerializeField] private FishingController _fishingController;

        protected override void OnEnter()
        {
            Debug.Log("[FishingState] Entered fishing state");

            if (_fishingController != null)
            {
                _fishingController.gameObject.SetActive(true);
            }
        }

        protected override void OnExit()
        {
            Debug.Log("[FishingState] Exited fishing state");

            if (_fishingController != null)
            {
                _fishingController.gameObject.SetActive(false);
            }
        }
    }
}
