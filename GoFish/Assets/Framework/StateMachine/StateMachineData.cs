using System;
using Framework.Data;
using UnityEngine;

namespace Framework.StateMachine
{
    [CreateAssetMenu(fileName = "New State Machine Data", menuName = "Framework/State Machine/State Machine Data", order = 1)]
    public class StateMachineData : DataAsset<IStateMachine>
    {
        /// <summary>
        /// Alias for Instance to maintain API compatibility.
        /// </summary>
        public IStateMachine StateMachine => Instance;

        /// <summary>
        /// The current state of the state machine.
        /// </summary>
        public IState CurrentState => Instance?.CurrentState;

        /// <summary>
        /// The data object of the current state, if available.
        /// </summary>
        public StateData CurrentStateData => CurrentState?.Data;

        /// <summary>
        /// Invoked when a state has been entered.
        /// </summary>
        public event Action<IState> StateEntered;

        /// <summary>
        /// Invoked when a state has been exited.
        /// </summary>
        public event Action<IState> StateExited;

        /// <summary>
        /// Triggers a transition to the specified state via its data object.
        /// </summary>
        public void TransitionTo(StateData stateData)
        {
            if (Instance == null)
            {
                Debug.LogWarning($"[StateMachineData] Cannot transition - no state machine registered on {name}");
                return;
            }

            Instance.TransitionTo(stateData);
        }

        /// <summary>
        /// Called by the state machine to notify that a state has been entered.
        /// </summary>
        internal void NotifyStateEntered(IState state)
        {
            StateEntered?.Invoke(state);
        }

        /// <summary>
        /// Called by the state machine to notify that a state has been exited.
        /// </summary>
        internal void NotifyStateExited(IState state)
        {
            StateExited?.Invoke(state);
        }
    }
}