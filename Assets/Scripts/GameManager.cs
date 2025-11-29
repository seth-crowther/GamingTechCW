using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("Enemy Spawn Config")]
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private float spawnChanceInterval = 2.5f;
    [SerializeField, Range(0.0f, 1.0f)] private float baseSpawnChance = 0.5f;
    private float adjustedSpawnChance;
    [SerializeField] private LayerMask obstructionMask;

    [Header("Swap Patrol Config")]
    [SerializeField] private float swapPatrolChanceInterval = 5.0f;
    [SerializeField, Range(0.0f, 1.0f)] private float swapPatrolChance = 0.8f; 

    EnemyPatrolPath[] enemyPatrolPaths;
    HashSet<GameObject> allEnemies = new HashSet<GameObject>();

    [Header("Day-Night Cycle Config")]
    [SerializeField] private Light directionalLight;
    [SerializeField] private LightingPreset preset;
    private float timeOfDay;

    void Start()
    {
        adjustedSpawnChance = baseSpawnChance;

        InvokeRepeating(nameof(TrySpawnNewEnemies), 0.0f, spawnChanceInterval);
        InvokeRepeating(nameof(TrySwapPatrols), 0.0f, swapPatrolChanceInterval);

        SpawnEnemies(true);
    }

    private void Update()
    {
        if (preset == null) return;

        timeOfDay += Time.deltaTime;
        timeOfDay %= 24;
        UpdateLighting(timeOfDay / 24);

        // Increase spawn rate of enemies at night
        if (timeOfDay < 6 || timeOfDay > 18)
        {
            adjustedSpawnChance = baseSpawnChance + 0.2f;
        }
        else
        {
            adjustedSpawnChance = baseSpawnChance;
        }
    }

    void SpawnEnemies(bool initialSpawns)
    {
        enemyPatrolPaths = FindObjectsByType<EnemyPatrolPath>(FindObjectsSortMode.None);

        for (int i = 0; i < enemyPatrolPaths.Length; i++)
        {
            if (enemyPatrolPaths[i].occupied) continue;

            // If not the initial spawns, do some more checks before spawning
            if (!initialSpawns)
            {
                if (UnityEngine.Random.value > adjustedSpawnChance) continue;

                Vector3 possibleSpawnPoint = enemyPatrolPaths[i].PeekNextPatrolPosition();
                if (IsVisible(possibleSpawnPoint)) continue; // Don't spawn an enemy in the player's view
            }

            // Spawn enemy
            GameObject newEnemy = Instantiate(enemyPrefab);

            // Configure state machine
            EnemyStateMachine enemySM = newEnemy.GetComponent<EnemyStateMachine>();
            enemySM.assignedPatrolPath = enemyPatrolPaths[i];
            enemySM.ChangeState((int)EnemyStateMachine.EnemyStateName.PATROL);
            enemySM.agent.Warp(enemyPatrolPaths[i].PeekNextPatrolPosition());

            // Keep track of spawned enemy
            newEnemy.GetComponent<Enemy>().onEnemyDeath += HandleEnemyDeath;
            allEnemies.Add(newEnemy);
        }
    }

    void TrySwapPatrols()
    {
        Debug.Log("Trying to swap patrols");

        HashSet<GameObject> enemiesNotSwapped = new HashSet<GameObject>(allEnemies);
        HashSet<GameObject> swappedEnemies = new HashSet<GameObject>();

        GameObject[] enemiesToSwap = GetRandomPairOfPatrollingEnemies(enemiesNotSwapped);
        while (enemiesToSwap[0] != null && enemiesToSwap[1] != null)
        {
            swappedEnemies.Add(enemiesToSwap[0]);
            swappedEnemies.Add(enemiesToSwap[1]);

            // Check if we actually want to swap the paths
            if (UnityEngine.Random.value > swapPatrolChance) continue;

            Debug.Log("Swapping patrols");

            EnemyStateMachine enemySM0 = enemiesToSwap[0].GetComponent<EnemyStateMachine>();
            EnemyStateMachine enemySM1 = enemiesToSwap[1].GetComponent<EnemyStateMachine>();

            EnemyPatrolPath patrolPath0 = enemySM0.assignedPatrolPath;
            enemySM0.assignedPatrolPath = enemySM1.assignedPatrolPath;
            enemySM1.assignedPatrolPath = patrolPath0;

            enemiesNotSwapped.ExceptWith(swappedEnemies);
            enemiesToSwap = GetRandomPairOfPatrollingEnemies(enemiesNotSwapped);
        }
    }

    GameObject[] GetRandomPairOfPatrollingEnemies(HashSet<GameObject> enemies)
    {
        GameObject[] toReturn = new GameObject[2] { null, null };

        foreach (GameObject enemy in enemies)
        {
            EnemyStateMachine enemySM = enemy.GetComponent<EnemyStateMachine>();
            if (enemySM.GetCurrentState().GetIndex() == (int)EnemyStateMachine.EnemyStateName.PATROL)
            {
                if (toReturn[0] == null)
                {
                    toReturn[0] = enemy;
                }
                else if (toReturn[1] == null)
                {
                    toReturn[1] = enemy;
                }

                if (toReturn[0] != null &&  toReturn[1] != null)
                {
                    return toReturn;
                }
            }
        }

        return toReturn;
    }

    void TrySpawnNewEnemies()
    {
        if (allEnemies.Count >= enemyPatrolPaths.Length) return;
        SpawnEnemies(false);
    }

    bool IsVisible(Vector3 worldPos)
    {
        Vector3 viewportPos = Camera.main.WorldToViewportPoint(worldPos);

        bool insideFrustum =
            viewportPos.z > 0.0f &&
            viewportPos.x >= 0.0f && viewportPos.x <= 1.0f &&
            viewportPos.y >= 0.0f && viewportPos.y <= 1.0f;

        if (!insideFrustum) return false;

        Vector3 camPos = Camera.main.transform.position;
        Vector3 dir = worldPos - camPos;
        float dist = dir.magnitude;

        if (Physics.Raycast(camPos, dir.normalized, out RaycastHit hit, dist, obstructionMask))
        {
            return false;
        }

        return true;
    }

    void UpdateLighting(float timePercent)
    {
        RenderSettings.ambientLight = preset.ambientColor.Evaluate(timePercent);
        RenderSettings.fogColor = preset.fogColor.Evaluate(timePercent);

        if (directionalLight != null)
        {
            directionalLight.color = preset.directionalColor.Evaluate(timePercent);
            directionalLight.transform.localRotation = Quaternion.Euler(new Vector3((timePercent * 360.0f) - 90.0f, 170.0f, 170.0f));
        }
    }

    void HandleEnemyDeath(GameObject enemy)
    {
        allEnemies.Remove(enemy);
        Destroy(enemy);
    }
}
