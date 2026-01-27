using System;
using Framework.Data;
using UnityEngine;

namespace Framework.StateMachine
{
    [CreateAssetMenu(fileName = "New State Data", menuName = "Framework/State Machine/State Data", order = 0)]
    public class StateData : DataAsset<IState>
    {
        /// <summary>
        /// Invoked when the state has been entered.
        /// </summary>
        public event Action Entered;

        /// <summary>
        /// Invoked when the state has been exited.
        /// </summary>
        public event Action Exited;

        /// <summary>
        /// Triggers the Enter method on the registered state.
        /// </summary>
        public void Enter()
        {
            if (Instance == null)
            {
                Debug.LogWarning($"[StateData] Cannot enter - no state registered on {name}");
                return;
            }

            Instance.Enter();
        }

        /// <summary>
        /// Triggers the Exit method on the registered state.
        /// </summary>
        public void Exit()
        {
            if (Instance == null)
            {
                Debug.LogWarning($"[StateData] Cannot exit - no state registered on {name}");
                return;
            }

            Instance.Exit();
        }

        /// <summary>
        /// Called by the state to notify that it has entered.
        /// </summary>
        internal void NotifyEntered()
        {
            Entered?.Invoke();
        }

        /// <summary>
        /// Called by the state to notify that it has exited.
        /// </summary>
        internal void NotifyExited()
        {
            Exited?.Invoke();
        }
    }
}