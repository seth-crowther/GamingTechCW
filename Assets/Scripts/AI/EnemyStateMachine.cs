using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyStateMachine : StateMachine<EnemyStateMachine>
{
    public enum EnemyStateName
    {
        IDLE,
        PATROL,
        ATTACK,
        LOOK_AROUND
    }

    public class EnemyIdleState : IState
    {
        public int GetIndex() { return (int)EnemyStateName.IDLE; }
        public void EnterState(EnemyStateMachine stateMachine) { }
        public void UpdateState(EnemyStateMachine stateMachine, float deltaTime) { }
        public void FixedUpdateState(EnemyStateMachine stateMachine, float deltaTime) { }
        public void ExitState(EnemyStateMachine stateMachine) { }
    }

    public class EnemyPatrolState : IState
    {
        public int GetIndex() { return (int)EnemyStateName.PATROL; }

        public void EnterState(EnemyStateMachine stateMachine)
        {
            stateMachine.agent.SetDestination(stateMachine.assignedPatrolPath.PeekNextPatrolPosition());
        }

        public void UpdateState(EnemyStateMachine stateMachine, float deltaTime)
        {
            if (stateMachine.IsPlayerInLineOfSight())
            {
                stateMachine.ChangeState((int)EnemyStateName.ATTACK);
                return;
            }

            if (stateMachine.agent.remainingDistance < 0.1f)
            {
                // When reached destination
                stateMachine.agent.SetDestination(stateMachine.assignedPatrolPath.AdvancePatrolPosition());
                stateMachine.RandomEvaluateState();
            }
        }

        public void FixedUpdateState(EnemyStateMachine stateMachine, float deltaTime) { }

        public void ExitState(EnemyStateMachine stateMachine)
        {
            stateMachine.assignedPatrolPath.occupied = false;
            stateMachine.agent.ResetPath();
        }
    }

    public class EnemyAttackState : IState
    {
        public int GetIndex() { return (int)EnemyStateName.ATTACK; }

        public void EnterState(EnemyStateMachine stateMachine) 
        { 
            stateMachine.agent.stoppingDistance = 4.0f;
        }

        public void UpdateState(EnemyStateMachine stateMachine, float deltaTime) 
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(stateMachine.playerTransform.position, out hit, 10.0f, NavMesh.AllAreas))
            {
                stateMachine.agent.SetDestination(hit.position);
            }

            Vector3 launchAngle = stateMachine.GetLaunchVectorToHitPlayer();
            if (launchAngle != Vector3.zero)
            {
                stateMachine.spellManager.TryShoot(launchAngle);
            }
        }
        public void FixedUpdateState(EnemyStateMachine stateMachine, float deltaTime) { }

        public void ExitState(EnemyStateMachine stateMachine) 
        { 
            stateMachine.agent.stoppingDistance = 0.0f;
        }
    }

    public class EnemyLookAroundState : IState
    {
        private DateTime lastTimeStateEvaluated;
        private float timeBetweenStateEvaluation = 5.0f;

        public int GetIndex() { return (int)EnemyStateName.LOOK_AROUND; }
        public void EnterState(EnemyStateMachine stateMachine) 
        {
            lastTimeStateEvaluated = DateTime.Now;
        }
        public void UpdateState(EnemyStateMachine stateMachine, float deltaTime) 
        {
            if (stateMachine.IsPlayerInLineOfSight())
            {
                stateMachine.ChangeState((int)EnemyStateName.ATTACK);
                return;
            }

            stateMachine.transform.Rotate(new Vector3(0, stateMachine.lookAroundSpeed * Time.deltaTime, 0));

            TimeSpan elapsedTime = DateTime.Now - lastTimeStateEvaluated;
            if (elapsedTime.TotalSeconds > timeBetweenStateEvaluation)
            {
                stateMachine.RandomEvaluateState();
                lastTimeStateEvaluated = DateTime.Now;
            }
        }
        public void FixedUpdateState(EnemyStateMachine stateMachine, float deltaTime) { }
        public void ExitState(EnemyStateMachine stateMachine) { }
    }

    // Components
    [HideInInspector] public NavMeshAgent agent;
    [HideInInspector] public SpellManager spellManager;

    // LOS Config
    [HideInInspector] public Transform playerTransform;
    public float lineOfSightConeDistance = 20.0f;
    public float lineOfSightConeAngle = 10.0f;
    public float lookAroundSpeed = 10.0f;

    [HideInInspector] public EnemyPatrolPath assignedPatrolPath;

    private Dictionary<EnemyStateName, float> randomStateWeights = new Dictionary<EnemyStateName, float>()
    {
        { EnemyStateName.PATROL, 3.0f },
        { EnemyStateName.LOOK_AROUND, 1.0f }
    };

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        playerTransform = FindAnyObjectByType<Player>().transform;
        spellManager = GetComponent<SpellManager>();

        AddState(new EnemyIdleState());
        AddState(new EnemyPatrolState());
        AddState(new EnemyAttackState());
        AddState(new EnemyLookAroundState());

        ChangeState((int)EnemyStateName.IDLE);
    }

    public void RandomEvaluateState()
    {
        EnemyStateName newState = GetRandomState();

        // Don't do anything if we re-evaluate to the same state
        if (newState != (EnemyStateName)currentState.GetIndex())
            ChangeState((int)newState);
    }

    public EnemyStateName GetRandomState()
    {
        float totalWeight = 0f;

        foreach (var kvp in randomStateWeights)
            totalWeight += kvp.Value;

        float pick = UnityEngine.Random.value * totalWeight;
        float cumulative = 0f;

        foreach (var kvp in randomStateWeights)
        {
            cumulative += kvp.Value;
            if (pick <= cumulative)
                return kvp.Key;
        }

        return EnemyStateName.IDLE;
    }

    public bool IsPlayerInLineOfSight()
    {
        Vector3 toPoint = playerTransform.position - transform.position;
        float distance = toPoint.magnitude;
        if (distance > lineOfSightConeDistance) return false;

        float cosAngle = Mathf.Cos(lineOfSightConeAngle * Mathf.Deg2Rad);
        float dot = Vector3.Dot(transform.forward, toPoint.normalized);

        return dot >= cosAngle;
    }

    public Vector3 GetLaunchVectorToHitPlayer()
    {
        Projectile proj = spellManager.GetCurrentProjectile();
        if (proj == null) return Vector3.zero;

        float launchSpeed = proj.shootForce / proj.mass;

        Vector3 asCrowFlies = playerTransform.position - proj.transform.position;
        Vector3 horizontal = new Vector3(asCrowFlies.x, 0.0f, asCrowFlies.z);
        float R = horizontal.magnitude;
        float H = asCrowFlies.y;

        float launchSpeedSquared = launchSpeed * launchSpeed;
        float g = Physics.gravity.magnitude;

        float discriminant = launchSpeedSquared * launchSpeedSquared - g * (g * R * R + 2.0f * H * launchSpeedSquared);
        if (discriminant < 0) return Vector3.zero;

        float sqrtDiscriminant = Mathf.Sqrt(Mathf.Max(0, discriminant));
        float numeratorLow = launchSpeedSquared - sqrtDiscriminant;
        float numeratorHigh = launchSpeedSquared + sqrtDiscriminant;
        float denominator = g * R;

        float thetaLow = Mathf.Atan2(numeratorLow, denominator);
        float thetaHigh = Mathf.Atan2(numeratorHigh, denominator);

        float lowAngleDeg = thetaLow * Mathf.Rad2Deg;
        horizontal.Normalize();

        Vector3 lowDirection = Mathf.Cos(thetaLow) * horizontal + Mathf.Sin(thetaLow) * Vector3.up;
        return lowDirection.normalized;
    }
}
