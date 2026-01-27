namespace Framework.StateMachine
{
    public interface IStateMachine
    {
        StateMachineData Data { get; }
        IState CurrentState { get; }
        void TransitionTo (IState state);
        void TransitionTo (StateData stateData);
    }
}