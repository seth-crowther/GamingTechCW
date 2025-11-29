using System.Collections.Generic;
using UnityEngine;

public abstract class StateMachine<T> : MonoBehaviour where T : StateMachine<T>
{
    public interface IState
    {
        public int GetIndex();
        public void EnterState(T stateMachine);
        public void UpdateState(T stateMachine, float deltaTime);
        public void FixedUpdateState(T stateMachine, float deltaTime);
        public void ExitState(T stateMachine);
    }

    protected List<IState> states = new List<IState>();
    protected IState currentState;
    protected void AddState(IState newState) { states.Insert(newState.GetIndex(), newState); }

    public IState GetCurrentState() { return currentState; }

    private void Update()
    {
        currentState.UpdateState((T)this, Time.deltaTime);
    }
    private void FixedUpdate()
    {
        currentState.FixedUpdateState((T)this, Time.fixedDeltaTime);
    }

    public void ChangeState(int newStateIndex)
    {
        currentState?.ExitState((T)this);
        currentState = states[newStateIndex];
        currentState?.EnterState((T)this);
    }
}
