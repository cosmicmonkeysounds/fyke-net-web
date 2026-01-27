using System.Collections.Generic;
using UnityEngine;

namespace Framework.StateMachine
{
    public abstract class BaseStateMachine : MonoBehaviour, IStateMachine
    {
        [SerializeField] protected StateMachineData _data;
        [SerializeField] protected StateData _initialState;

        private readonly Dictionary<StateData, IState> _statesByData = new Dictionary<StateData, IState>();

        public virtual StateMachineData Data
        {
            get => _data;
            protected set
            {
                Debug.Log($"[BaseStateMachine] Setting StateMachine Data on {transform.name}: {value}");
                _data = value;
            }
        }

        public IState CurrentState { get; protected set; }

        protected virtual void Awake()
        {
            Register();
            InitializeStates();
        }

        protected virtual void Start()
        {
            if (_initialState != null)
            {
                TransitionTo(_initialState);
            }
        }

        protected virtual void OnDestroy()
        {
            Unregister();
        }

        /// <summary>
        /// Registers this state machine with its data object.
        /// </summary>
        protected virtual void Register()
        {
            _data?.Register(this);
        }

        /// <summary>
        /// Unregisters this state machine from its data object.
        /// </summary>
        protected virtual void Unregister()
        {
            _data?.Unregister();
        }

        /// <summary>
        /// Initializes all child states. Override to customize state discovery.
        /// </summary>
        protected virtual void InitializeStates()
        {
            var states = GetComponentsInChildren<IState>(true);

            foreach (var state in states)
            {
                if (state is BaseState baseState)
                {
                    baseState.Initialize(this);

                    if (baseState.Data != null)
                    {
                        _statesByData[baseState.Data] = state;
                    }
                }
            }

            Debug.Log($"[BaseStateMachine] Initialized {states.Length} states on {transform.name}");
        }

        /// <summary>
        /// Transitions to the specified state.
        /// </summary>
        public virtual void TransitionTo(IState state)
        {
            if (state == null)
            {
                Debug.LogWarning("[BaseStateMachine] Cannot transition to null state");
                return;
            }

            if (CurrentState == state)
            {
                Debug.LogWarning($"[BaseStateMachine] Already in state: {state.GetType().Name}");
                return;
            }

            // Exit current state
            if (CurrentState != null)
            {
                CurrentState.Exit();
                _data?.NotifyStateExited(CurrentState);
            }

            // Enter new state
            CurrentState = state;
            CurrentState.Enter();
            _data?.NotifyStateEntered(CurrentState);
        }

        /// <summary>
        /// Transitions to the state associated with the given StateData.
        /// </summary>
        public virtual void TransitionTo(StateData stateData)
        {
            if (stateData == null)
            {
                Debug.LogWarning("[BaseStateMachine] Cannot transition to null state data");
                return;
            }

            if (_statesByData.TryGetValue(stateData, out var state))
            {
                TransitionTo(state);
            }
            else if (stateData.Instance != null)
            {
                // Fallback: use the state registered on the data object
                TransitionTo(stateData.Instance);
            }
            else
            {
                Debug.LogWarning($"[BaseStateMachine] No state found for StateData: {stateData.name}");
            }
        }
    }
}