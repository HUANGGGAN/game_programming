using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyPoolSpawner : MonoBehaviour, IEnemySpawner
{
    public static EnemyPoolSpawner Instance { get; private set; }

    [Header("Pool Setup")]
    [SerializeField] private List<GameObject> enemyPrefabs = new List<GameObject>();
    [SerializeField] private int initialPoolSizePerType = 10;
    [SerializeField, Min(0)] private int totalEnemyCount = 100;

    // Dictionary tracking pooled instances per prefab type
    private Dictionary<GameObject, List<GameObject>> pools = new Dictionary<GameObject, List<GameObject>>();

    private readonly HashSet<GameObject> reserved = new HashSet<GameObject>();

    private void Awake()
    {
        Instance = this;
        InitializePools();
    }

    private void InitializePools()
    {
        foreach (GameObject prefab in enemyPrefabs) EnsurePool(prefab);
    }

    private void EnsurePool(GameObject prefab)
    {
        if (prefab == null || pools.ContainsKey(prefab)) return;
        if (prefab.GetComponent<EnemyChase>() == null || prefab.GetComponent<NavMeshAgent>() == null)
        {
            Debug.LogWarning($"[EnemyPoolSpawner] {prefab.name} needs EnemyChase and NavMeshAgent.", this);
            return;
        }
        List<GameObject> pool = new List<GameObject>();
        for (int i = 0; i < initialPoolSizePerType; i++) pool.Add(CreateNewEnemyInstance(prefab));
        pools.Add(prefab, pool);
    }

    private GameObject CreateNewEnemyInstance(GameObject prefab)
    {
        GameObject enemy = Instantiate(prefab, transform);
        enemy.SetActive(false);
        return enemy;
    }

    public List<GameObject> SpawnBatch(SpawnRequest request) => SpawnBatchInternal(request, false);
    public List<GameObject> ReserveBatch(SpawnRequest request) => SpawnBatchInternal(request, true);

    public bool ActivateReserved(GameObject enemy)
    {
        if (enemy == null || !reserved.Remove(enemy)) return false;
        enemy.SetActive(true);
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled && agent.Warp(enemy.transform.position)) return true;
        enemy.SetActive(false);
        return false;
    }

    public void CancelReserved(GameObject enemy)
    {
        if (enemy == null || !reserved.Remove(enemy)) return;
        enemy.SetActive(false);
    }

    private List<GameObject> SpawnBatchInternal(SpawnRequest request, bool deferred)
    {
        List<GameObject> spawnedEnemies = new List<GameObject>();
        if (request.totalPoint <= 0f || float.IsNaN(request.totalPoint) || float.IsInfinity(request.totalPoint))
            return spawnedEnemies;

        if (request.allowedPrefabs != null)
            foreach (GameObject prefab in request.allowedPrefabs) EnsurePool(prefab);

        int activeEnemyCount = reserved.Count;
        foreach (List<GameObject> pool in pools.Values)
        {
            foreach (GameObject enemy in pool)
            {
                if (enemy != null && enemy.activeInHierarchy)
                    activeEnemyCount++;
            }
        }
        if (activeEnemyCount >= totalEnemyCount)
            return spawnedEnemies;

        EnemySO DataFor(GameObject prefab) => request.enemyDataOverride != null ? request.enemyDataOverride(prefab) : null;
        float PointFor(GameObject prefab)
        {
            EnemySO data = DataFor(prefab);
            return data != null ? data.enemy_point : prefab.GetComponent<EnemyChase>().EnemyPoint;
        }
        float DifficultyFor(GameObject prefab)
        {
            EnemySO data = DataFor(prefab);
            return data != null ? data.enemy_difficulty : prefab.GetComponent<EnemyChase>().EnemyDifficulty;
        }
        List<GameObject> candidates = new List<GameObject>();
        foreach (GameObject prefab in pools.Keys)
        {
            if (request.allowedPrefabs != null && !ContainsPrefab(request.allowedPrefabs, prefab)) continue;
            if (PointFor(prefab) >= 0.01f && PointFor(prefab) <= request.totalPoint &&
                (request.ignoreDifficulty || DifficultyFor(prefab) <= request.currentDifficulty))
                candidates.Add(prefab);
        }

        float remainingPoints = request.totalPoint;
        while (candidates.Count > 0 && activeEnemyCount < totalEnemyCount)
        {
            candidates.RemoveAll(prefab => PointFor(prefab) > remainingPoints);
            if (candidates.Count == 0)
                break;

            GameObject prefab = candidates[Random.Range(0, candidates.Count)];
            if (!TryFindSpawnPoint(request, prefab, out Vector3 position))
            {
                candidates.Remove(prefab);
                continue;
            }

            GameObject enemy = GetInactiveObject(pools[prefab], prefab);
            enemy.transform.position = position;
            enemy.GetComponent<EnemyChase>().ConfigureSpawnStats(request.statMultiplier > 0f ? request.statMultiplier : 1f, DataFor(prefab));
            if (deferred)
            {
                reserved.Add(enemy);
                remainingPoints -= PointFor(prefab);
                spawnedEnemies.Add(enemy);
                activeEnemyCount++;
                continue;
            }
            enemy.SetActive(true);
            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (!agent.Warp(position))
            {
                enemy.SetActive(false);
                candidates.Remove(prefab);
                continue;
            }

            remainingPoints -= PointFor(prefab);
            spawnedEnemies.Add(enemy);
            activeEnemyCount++;
        }
        return spawnedEnemies;
    }

    private static bool ContainsPrefab(IReadOnlyList<GameObject> prefabs, GameObject prefab)
    {
        for (int i = 0; i < prefabs.Count; i++) if (prefabs[i] == prefab) return true;
        return false;
    }

    private bool TryFindSpawnPoint(SpawnRequest request, GameObject prefab, out Vector3 position)
    {
        position = default;
        NavMeshAgent agent = prefab.GetComponent<NavMeshAgent>();
        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
        if (!NavMesh.SamplePosition(request.centerPosition, out NavMeshHit centerHit, 2f, filter))
            return false;

        float minRadius = Mathf.Max(0f, request.minRadius);
        float maxRadius = Mathf.Max(minRadius, request.maxRadius);
        NavMeshPath path = new NavMeshPath();
        for (int attempt = 0; attempt < 20; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Mathf.Sqrt(Random.Range(minRadius * minRadius, maxRadius * maxRadius));
            Vector3 sample = request.centerPosition + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            if (!NavMesh.SamplePosition(sample, out NavMeshHit hit, 2f, filter))
                continue;

            float actualRadius = Vector2.Distance(hit.position, request.centerPosition);
            if (actualRadius < minRadius || actualRadius > maxRadius) continue;
            if (request.isPositionAllowed != null && !request.isPositionAllowed(prefab, hit.position)) continue;
            if (!NavMesh.CalculatePath(hit.position, centerHit.position, filter, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                continue;

            position = hit.position;
            return true;
        }
        return false;
    }

    public void DespawnInRect(Rect area)
    {
        foreach (List<GameObject> pool in pools.Values)
            foreach (GameObject enemy in pool)
                if (enemy != null && enemy.activeInHierarchy && area.Contains(enemy.transform.position))
                    Despawn(enemy);
    }

    public void DespawnAll()
    {
        foreach (List<GameObject> pool in pools.Values)
        {
            foreach (GameObject enemy in pool)
            {
                if (enemy != null && enemy.activeInHierarchy)
                    Despawn(enemy);
            }
        }
    }

    public void Despawn(GameObject enemy)
    {
        if (enemy == null)
            return;
        EnemyChase enemyComponent = enemy.GetComponent<EnemyChase>();
        if (enemyComponent != null)
        {
            enemyComponent.Despawn();
            return;
        }

        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }

        enemy.SetActive(false);
    }

    private GameObject GetInactiveObject(List<GameObject> pool, GameObject prefab)
    {
        foreach (GameObject enemy in pool)
        {
            if (!enemy.activeInHierarchy && !reserved.Contains(enemy))
            {
                return enemy;
            }
        }

        // Expand pool dynamically if empty
        GameObject newEnemy = CreateNewEnemyInstance(prefab);
        pool.Add(newEnemy);
        return newEnemy;
    }
}
