using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyPatrolPath : MonoBehaviour
{
    private List<Vector3> navMeshPatrolPositions = new List<Vector3>();
    private int activeIndex = -1;

    [HideInInspector] public bool occupied = false;

    void Awake()
    {
        Transform[] patrolPoints = transform.GetComponentsInChildren<Transform>();
        foreach (Transform t in patrolPoints)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(t.position, out hit, 20.0f, NavMesh.AllAreas))
            {
                navMeshPatrolPositions.Add(hit.position);
            }
        }
    }

    public Vector3 AdvancePatrolPosition()
    {
        activeIndex = (activeIndex + 1) % navMeshPatrolPositions.Count;
        return navMeshPatrolPositions[activeIndex];
    }

    public Vector3 PeekNextPatrolPosition()
    {
        return navMeshPatrolPositions[(activeIndex + 1) % navMeshPatrolPositions.Count];
    }
}
