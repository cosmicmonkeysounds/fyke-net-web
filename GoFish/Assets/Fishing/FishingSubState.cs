using UnityEngine;

namespace Fishing
{
    /// <summary>
    /// Base class for fishing sub-states (Waiting, Casting).
    /// </summary>
    public abstract class FishingSubState : MonoBehaviour
    {
        protected FishingController _controller;

        /// <summary>
        /// Initialize the sub-state with its parent controller.
        /// </summary>
        public virtual void Initialize(FishingController controller)
        {
            _controller = controller;
        }

        /// <summary>
        /// Called when entering this sub-state.
        /// </summary>
        public abstract void Enter();

        /// <summary>
        /// Called when exiting this sub-state.
        /// </summary>
        public abstract void Exit();

        /// <summary>
        /// Called every frame while in this sub-state.
        /// </summary>
        public virtual void Tick() { }

        /// <summary>
        /// Called in LateUpdate while in this sub-state.
        /// </summary>
        public virtual void LateTick() { }
    }
}
