namespace Framework.StateMachine
{
    public interface IState
    {
        StateData Data { get; }
        IStateMachine StateMachine { get; }
        void Enter();
        void Exit();
    }
}