using UnityEngine;

namespace Framework.StateMachine
{
    public abstract class BaseState : MonoBehaviour, IState
    {
        [SerializeField] protected StateData _data;

        public virtual StateData Data
        {
            get => _data;
            protected set
            {
                Debug.Log($"[BaseState] Setting State Data on {transform.name}: {value}");
                _data = value;
            }
        }

        public IStateMachine StateMachine { get; protected set; }

        /// <summary>
        /// Initializes the state with a reference to its state machine.
        /// Called by the state machine when the state is added.
        /// </summary>
        public virtual void Initialize (IStateMachine stateMachine)
        {
            StateMachine = stateMachine;

            if (_data != null)
            {
                _data.Register(this);
            }
        }

        /// <summary>
        /// Called when the state is entered.
        /// Override OnEnter for custom enter logic.
        /// </summary>
        public virtual void Enter()
        {
            Debug.Log($"[BaseState] Entering state: {GetType().Name}");
            OnEnter();
            _data?.NotifyEntered();
        }

        /// <summary>
        /// Called when the state is exited.
        /// Override OnExit for custom exit logic.
        /// </summary>
        public virtual void Exit()
        {
            Debug.Log($"[BaseState] Exiting state: {GetType().Name}");
            OnExit();
            _data?.NotifyExited();
        }

        /// <summary>
        /// Override this method to add custom enter logic.
        /// </summary>
        protected virtual void OnEnter() { }

        /// <summary>
        /// Override this method to add custom exit logic.
        /// </summary>
        protected virtual void OnExit() { }

        protected virtual void OnDestroy()
        {
            _data?.Unregister();
        }
    }
}