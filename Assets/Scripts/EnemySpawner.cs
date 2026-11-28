using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Serializable]
    private class WaveGroup
    {
        public Enemy enemyPrefab;
        [Min(0)] public int count = 4;
        [Min(0.1f)] public float speed = 1f;
        [Min(1)] public int health = 1;
        [Min(0f)] public float spawnInterval = 0.9f;
        public string previewLabel;
    }

    [Serializable]
    private class LevelWave
    {
        public string waveName = "Wave";
        public WaveGroup[] groups;
    }

    public event Action<int> OnWaveStarted;
    public event Action<int, int> OnEnemiesRemainingChanged;

    [Header("Wave Setup")]
    [SerializeField] private int totalWaves = 5;
    [SerializeField] private float timeBetweenWaves = 2f;
    [SerializeField] private float timeBetweenSpawns = 1f;

    [Header("Enemy Prefab")]
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField, Min(0)] private int enemyPoolPrewarm = 16;
    [SerializeField, Min(1)] private int enemyPoolMaxSize = 128;
    [SerializeField, Min(0)] private int damageNumberPoolPrewarm = 12;
    [SerializeField, Min(1)] private int damageNumberPoolMaxSize = 96;

    [Header("Path")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private bool autoCreateWaypoints = true;

    [Header("Legacy Single-Type Wave Data")]
    [SerializeField] private int[] enemiesPerWave = { 5, 10, 14, 18, 22 };
    [SerializeField] private float[] enemySpeedPerWave = { 1f, 1.2f, 1.5f, 2f, 2.5f };
    [SerializeField] private int[] enemyHealthPerWave = { 1, 1, 1, 1, 1 };

    [Header("Configured Mixed Waves (optional)")]
    [SerializeField] private LevelWave[] levelWaves;

    private readonly HashSet<Enemy> activeWaveEnemies = new HashSet<Enemy>();
    private CombatObjectPool objectPool;
    private int currentWaveIndex;
    private int enemiesRemainingInWave;
    private int currentWaveTotal;
    private bool stopRequested;

    private bool HasConfiguredWaves => levelWaves != null && levelWaves.Length > 0;
    public int CurrentWaveIndex => currentWaveIndex + 1;
    public int TotalWaves => HasConfiguredWaves ? levelWaves.Length : totalWaves;
    public int EnemiesRemaining => enemiesRemainingInWave;

    private void Awake()
    {
        objectPool = CombatObjectPool.GetOrCreate();
    }

    private void Start()
    {
        stopRequested = false;
        EnsureWaypointsExist();
        ConfigurePools();
        if (GameManager.Instance == null || !GameManager.Instance.IsGameOver)
            StartCoroutine(RunWaves());
    }

    private void ConfigurePools()
    {
        if (objectPool == null)
            objectPool = CombatObjectPool.GetOrCreate();

        if (HasConfiguredWaves)
        {
            for (int waveIndex = 0; waveIndex < levelWaves.Length; waveIndex++)
            {
                WaveGroup[] groups = levelWaves[waveIndex].groups;
                if (groups == null) continue;
                for (int groupIndex = 0; groupIndex < groups.Length; groupIndex++)
                {
                    Enemy prefab = groups[groupIndex].enemyPrefab;
                    if (prefab != null)
                        objectPool.ConfigureEnemyPool(prefab, enemyPoolPrewarm, enemyPoolMaxSize);
                }
            }
        }
        else
        {
            objectPool.ConfigureEnemyPool(enemyPrefab, enemyPoolPrewarm, enemyPoolMaxSize);
        }

        objectPool.ConfigureDamageNumberPool(damageNumberPoolPrewarm, damageNumberPoolMaxSize);
    }

    private void EnsureWaypointsExist()
    {
        if (!autoCreateWaypoints || (waypoints != null && waypoints.Length > 0))
            return;

        Transform[] generatedWaypoints = new Transform[4];
        Vector3[] positions =
        {
            new Vector3(-6f, 0f, 0f),
            new Vector3(-2f, 2f, 0f),
            new Vector3(2f, 1f, 0f),
            new Vector3(6f, 0f, 0f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject waypointObject = new GameObject("Waypoint_" + (i + 1));
            waypointObject.transform.SetParent(transform, false);
            waypointObject.transform.position = positions[i];
            generatedWaypoints[i] = waypointObject.transform;
        }

        waypoints = generatedWaypoints;
    }

    private IEnumerator RunWaves()
    {
        int waveCount = TotalWaves;
        for (int waveIndex = 0; waveIndex < waveCount; waveIndex++)
        {
            if (stopRequested || (GameManager.Instance != null && GameManager.Instance.IsGameOver))
                yield break;

            currentWaveIndex = waveIndex;
            string waveName = HasConfiguredWaves && !string.IsNullOrWhiteSpace(levelWaves[waveIndex].waveName)
                ? " (" + levelWaves[waveIndex].waveName + ")"
                : string.Empty;
            Debug.Log("Starting Wave " + (waveIndex + 1) + " of " + waveCount + waveName);

            yield return StartCoroutine(SpawnWave(waveIndex));
            if (stopRequested) yield break;
            yield return StartCoroutine(WaitForWaveComplete());
            if (stopRequested) yield break;
            if (waveIndex < waveCount - 1)
            {
                var encounter = GetComponent<Level2Encounter>();
                if (encounter != null && HasConfiguredWaves)
                    yield return encounter.ShowUpcomingWave(waveIndex + 2, DescribeWave(levelWaves[waveIndex + 1]), timeBetweenWaves);
                else
                    yield return new WaitForSeconds(timeBetweenWaves);
            }
        }

        if (!stopRequested && GameManager.Instance != null && !GameManager.Instance.IsGameOver)
            GameManager.Instance.RegisterVictory();
    }

    private static string DescribeWave(LevelWave wave)
    {
        var summary = new List<string>();
        foreach (var group in wave.groups)
        {
            if (group == null || group.count <= 0 || group.enemyPrefab == null)
                continue;
            string label = string.IsNullOrWhiteSpace(group.previewLabel)
                ? group.enemyPrefab.name.Replace("Enemy_", "").Replace('_', ' ').ToUpperInvariant()
                : group.previewLabel;
            summary.Add(group.count + " " + label);
        }
        return string.Join("  ·  ", summary);
    }

    private IEnumerator WaitForWaveComplete()
    {
        while (enemiesRemainingInWave > 0)
            yield return new WaitForSeconds(0.1f);

        yield return new WaitForSeconds(0.5f);
    }

    private IEnumerator SpawnWave(int waveIndex)
    {
        if (stopRequested || (GameManager.Instance != null && GameManager.Instance.IsGameOver))
            yield break;

        if (waypoints == null || waypoints.Length == 0)
        {
            enemiesRemainingInWave = 0;
            currentWaveTotal = 0;
            OnEnemiesRemainingChanged?.Invoke(0, 0);
            Debug.LogWarning("Enemy path is missing; skipped this wave.");
            yield break;
        }

        if (HasConfiguredWaves)
        {
            yield return StartCoroutine(SpawnConfiguredWave(levelWaves[waveIndex]));
            yield break;
        }

        if (enemyPrefab == null)
        {
            enemiesRemainingInWave = 0;
            currentWaveTotal = 0;
            OnEnemiesRemainingChanged?.Invoke(0, 0);
            Debug.LogWarning("Enemy prefab is missing; skipped this wave.");
            yield break;
        }

        int enemyCount = waveIndex < enemiesPerWave.Length ? Mathf.Max(0, enemiesPerWave[waveIndex]) : 5;
        float speed = waveIndex < enemySpeedPerWave.Length ? enemySpeedPerWave[waveIndex] : 1f;
        int health = waveIndex < enemyHealthPerWave.Length ? Mathf.Max(1, enemyHealthPerWave[waveIndex]) : 1;

        enemiesRemainingInWave = enemyCount;
        currentWaveTotal = enemyCount;
        OnWaveStarted?.Invoke(CurrentWaveIndex);
        OnEnemiesRemainingChanged?.Invoke(enemiesRemainingInWave, currentWaveTotal);

        for (int i = 0; i < enemyCount; i++)
        {
            if (stopRequested || (GameManager.Instance != null && GameManager.Instance.IsGameOver))
                yield break;
            if (!SpawnEnemy(enemyPrefab, speed, health))
            {
                enemiesRemainingInWave = Mathf.Max(0, enemiesRemainingInWave - 1);
                OnEnemiesRemainingChanged?.Invoke(enemiesRemainingInWave, currentWaveTotal);
            }

            if (i < enemyCount - 1)
                yield return new WaitForSeconds(timeBetweenSpawns);
        }
    }

    private IEnumerator SpawnConfiguredWave(LevelWave wave)
    {
        int plannedCount = 0;
        if (wave.groups != null)
        {
            for (int i = 0; i < wave.groups.Length; i++)
            {
                WaveGroup group = wave.groups[i];
                if (group != null && group.enemyPrefab != null)
                    plannedCount += Mathf.Max(0, group.count);
            }
        }

        enemiesRemainingInWave = plannedCount;
        currentWaveTotal = plannedCount;
        OnWaveStarted?.Invoke(CurrentWaveIndex);
        OnEnemiesRemainingChanged?.Invoke(enemiesRemainingInWave, currentWaveTotal);

        if (plannedCount == 0)
        {
            Debug.LogWarning("Wave " + CurrentWaveIndex + " has no valid enemy groups.");
            yield break;
        }

        for (int groupIndex = 0; groupIndex < wave.groups.Length; groupIndex++)
        {
            WaveGroup group = wave.groups[groupIndex];
            if (group == null || group.enemyPrefab == null || group.count <= 0)
                continue;

            float spawnInterval = group.spawnInterval > 0f ? group.spawnInterval : timeBetweenSpawns;
            for (int i = 0; i < group.count; i++)
            {
                if (stopRequested || (GameManager.Instance != null && GameManager.Instance.IsGameOver))
                    yield break;

                if (!SpawnEnemy(group.enemyPrefab, group.speed, group.health))
                {
                    enemiesRemainingInWave = Mathf.Max(0, enemiesRemainingInWave - 1);
                    OnEnemiesRemainingChanged?.Invoke(enemiesRemainingInWave, currentWaveTotal);
                }

                if (i < group.count - 1)
                    yield return new WaitForSeconds(spawnInterval);
            }
        }
    }

    private bool SpawnEnemy(Enemy prefab, float speed, int health)
    {
        if (stopRequested || (GameManager.Instance != null && GameManager.Instance.IsGameOver) ||
            prefab == null || waypoints == null || waypoints.Length == 0)
            return false;

        ConfigurePools();
        Enemy enemy = objectPool.GetEnemy(prefab);
        if (enemy == null)
            return false;

        enemy.transform.SetPositionAndRotation(waypoints[0].position, Quaternion.identity);
        enemy.Initialize(waypoints, speed, health);
        enemy.OnEnemyDied += HandleEnemyDefeated;
        enemy.OnReachedEnd += HandleEnemyReachedEnd;
        activeWaveEnemies.Add(enemy);
        enemy.gameObject.SetActive(true);
        return true;
    }

    private void HandleEnemyDefeated(Enemy enemy)
    {
        if (stopRequested || (GameManager.Instance != null && GameManager.Instance.IsGameOver)) return;
        if (!CompleteEnemy(enemy))
            return;

        if (GameManager.Instance != null)
            GameManager.Instance.AddGold(enemy.GoldReward);
        objectPool.ReleaseEnemy(enemy);
    }

    private void HandleEnemyReachedEnd(Enemy enemy)
    {
        if (stopRequested) return;
        if (!CompleteEnemy(enemy))
            return;

        if (GameManager.Instance != null)
            GameManager.Instance.RegisterEnemyReachedEnd(enemy);
        objectPool.ReleaseEnemy(enemy);
    }

    private bool CompleteEnemy(Enemy enemy)
    {
        if (enemy == null || !activeWaveEnemies.Remove(enemy))
            return false;

        enemy.OnEnemyDied -= HandleEnemyDefeated;
        enemy.OnReachedEnd -= HandleEnemyReachedEnd;
        enemiesRemainingInWave = Mathf.Max(0, enemiesRemainingInWave - 1);
        OnEnemiesRemainingChanged?.Invoke(enemiesRemainingInWave, currentWaveTotal);
        return true;
    }

    public void StopForDefeat()
    {
        if (stopRequested) return;
        stopRequested = true;
        StopAllCoroutines();
        GetComponent<Level2Encounter>()?.HideWavePreview();
        List<Enemy> remaining = new List<Enemy>(activeWaveEnemies);
        activeWaveEnemies.Clear();
        for (int i = 0; i < remaining.Count; i++)
        {
            Enemy enemy = remaining[i];
            if (enemy == null) continue;
            enemy.OnEnemyDied -= HandleEnemyDefeated;
            enemy.OnReachedEnd -= HandleEnemyReachedEnd;
            if (objectPool != null) objectPool.ReleaseEnemy(enemy);
        }
        enemiesRemainingInWave = 0;
        OnEnemiesRemainingChanged?.Invoke(0, currentWaveTotal);
    }

    public int GetCurrentWaveIndex()
    {
        return CurrentWaveIndex;
    }

    private void OnDestroy()
    {
        foreach (Enemy enemy in activeWaveEnemies)
        {
            if (enemy == null)
                continue;

            enemy.OnEnemyDied -= HandleEnemyDefeated;
            enemy.OnReachedEnd -= HandleEnemyReachedEnd;
        }
        activeWaveEnemies.Clear();
    }

    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length < 2)
            return;

        Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
                continue;

            Gizmos.DrawWireSphere(waypoints[i].position, 0.3f);
            if (i < waypoints.Length - 1 && waypoints[i + 1] != null)
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);

            if (i == 0)
                Gizmos.color = Color.green;
            if (i == waypoints.Length - 1)
                Gizmos.color = Color.red;
            Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
        }
    }
}
