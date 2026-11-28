using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using TMPro;

public sealed class CombatObjectPool : MonoBehaviour
{
    private static CombatObjectPool instance;

    private readonly Dictionary<Enemy, ObjectPool<Enemy>> enemyPools = new Dictionary<Enemy, ObjectPool<Enemy>>();
    private readonly Dictionary<Enemy, ObjectPool<Enemy>> enemyPoolForInstance = new Dictionary<Enemy, ObjectPool<Enemy>>();
    private ObjectPool<Enemy> enemyPool;
    private ObjectPool<ArrowProjectile> arrowPool;
    private ObjectPool<DamageNumber> damageNumberPool;
    private Enemy enemyPrefab;
    private ArrowProjectile arrowPrefab;

    public static CombatObjectPool Instance => instance;
    public int EnemyCreatedCount
    {
        get
        {
            int total = 0;
            foreach (ObjectPool<Enemy> pool in enemyPools.Values) total += pool.CountAll;
            return total;
        }
    }
    public int ArrowCreatedCount => arrowPool != null ? arrowPool.CountAll : 0;
    public int DamageNumberCreatedCount => damageNumberPool != null ? damageNumberPool.CountAll : 0;
    public int ActiveEnemyCount
    {
        get
        {
            int total = 0;
            foreach (ObjectPool<Enemy> pool in enemyPools.Values) total += pool.CountActive;
            return total;
        }
    }
    public int ActiveArrowCount => arrowPool != null ? arrowPool.CountActive : 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    public static CombatObjectPool GetOrCreate()
    {
        if (instance != null)
            return instance;

        instance = FindAnyObjectByType<CombatObjectPool>();
        if (instance != null)
            return instance;

        var manager = new GameObject("CombatObjectPool");
        instance = manager.AddComponent<CombatObjectPool>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void OnDestroy()
    {
        foreach (ObjectPool<Enemy> pool in enemyPools.Values)
            pool?.Clear();
        arrowPool?.Clear();
        damageNumberPool?.Clear();
        enemyPools.Clear();
        enemyPoolForInstance.Clear();
        if (instance == this)
            instance = null;
    }

    public void ConfigureEnemyPool(Enemy prefab, int prewarmCount, int maxSize)
    {
        if (prefab == null || enemyPools.ContainsKey(prefab))
            return;

        int warm = Mathf.Max(0, prewarmCount);
        ObjectPool<Enemy> configuredPool = new ObjectPool<Enemy>(
            () => CreateEnemy(prefab),
            OnEnemyTaken,
            OnEnemyReleased,
            DestroyEnemy,
            true,
            Mathf.Max(1, warm),
            Mathf.Max(Mathf.Max(1, warm), maxSize));

        enemyPools.Add(prefab, configuredPool);
        if (enemyPool == null)
        {
            enemyPool = configuredPool;
            enemyPrefab = prefab;
        }
        Prewarm(configuredPool, warm);
    }

    public void ConfigureArrowPool(ArrowProjectile prefab, int prewarmCount, int maxSize)
    {
        if (prefab == null || (arrowPool != null && arrowPrefab == prefab))
            return;

        arrowPool?.Clear();
        arrowPrefab = prefab;
        int warm = Mathf.Max(0, prewarmCount);
        arrowPool = new ObjectPool<ArrowProjectile>(
            CreateArrow,
            OnArrowTaken,
            OnArrowReleased,
            DestroyArrow,
            true,
            Mathf.Max(1, warm),
            Mathf.Max(Mathf.Max(1, warm), maxSize));

        Prewarm(arrowPool, warm);
    }

    public void ConfigureDamageNumberPool(int prewarmCount, int maxSize)
    {
        if (damageNumberPool != null)
            return;

        int warm = Mathf.Max(0, prewarmCount);
        damageNumberPool = new ObjectPool<DamageNumber>(
            CreateDamageNumber,
            item => item.OnPoolTaken(),
            item => item.OnPoolReleased(),
            DestroyDamageNumber,
            true,
            Mathf.Max(1, warm),
            Mathf.Max(Mathf.Max(1, warm), maxSize));

        Prewarm(damageNumberPool, warm);
    }

    public Enemy GetEnemy()
    {
        if (enemyPrefab == null || enemyPool == null)
            return null;
        return GetEnemy(enemyPrefab);
    }

    public Enemy GetEnemy(Enemy prefab)
    {
        if (prefab == null)
            return null;

        if (!enemyPools.TryGetValue(prefab, out ObjectPool<Enemy> requestedPool))
        {
            ConfigureEnemyPool(prefab, 0, 32);
            enemyPools.TryGetValue(prefab, out requestedPool);
        }

        if (requestedPool == null)
            return null;

        Enemy enemy = requestedPool.Get();
        enemy.transform.SetParent(null, true);
        return enemy;
    }

    public void ReleaseEnemy(Enemy enemy)
    {
        if (enemy == null || !enemyPoolForInstance.TryGetValue(enemy, out ObjectPool<Enemy> owningPool) ||
            !enemy.TryMarkReturnedToPool())
            return;

        owningPool.Release(enemy);
    }

    public void ReleaseAllActiveEnemies()
    {
        Enemy[] active = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        for (int i = 0; i < active.Length; i++)
            ReleaseEnemy(active[i]);
    }

    public ArrowProjectile GetArrow()
    {
        if (arrowPool == null)
            return null;

        ArrowProjectile arrow = arrowPool.Get();
        arrow.transform.SetParent(null, true);
        return arrow;
    }

    public void ReleaseArrow(ArrowProjectile arrow)
    {
        if (arrow == null || arrowPool == null || !arrow.TryMarkReturnedToPool())
            return;
        arrowPool.Release(arrow);
    }

    public void ReleaseAllActiveArrows()
    {
        ArrowProjectile[] active = FindObjectsByType<ArrowProjectile>();
        for (int i = 0; i < active.Length; i++) ReleaseArrow(active[i]);
    }

    public void ReleaseAllActiveDamageNumbers()
    {
        DamageNumber[] active = FindObjectsByType<DamageNumber>();
        for (int i = 0; i < active.Length; i++) ReleaseDamageNumber(active[i]);
    }

    public void ShowDamageNumber(float amount, Vector3 worldPosition, int sortingLayerId = 0, int sortingOrder = 30)
    {
        if (damageNumberPool == null)
            ConfigureDamageNumberPool(12, 96);

        DamageNumber number = damageNumberPool.Get();
        number.transform.SetParent(null, true);
        number.Initialize(amount, worldPosition, sortingLayerId, sortingOrder);
        number.gameObject.SetActive(true);
    }

    public void ReleaseDamageNumber(DamageNumber number)
    {
        if (number == null || damageNumberPool == null || !number.TryMarkReturnedToPool())
            return;

        damageNumberPool.Release(number);
    }

    private Enemy CreateEnemy(Enemy prefab)
    {
        Enemy enemy = Instantiate(prefab, transform);
        enemy.AttachPool(this);
        enemyPoolForInstance.Add(enemy, enemyPools[prefab]);
        enemy.gameObject.SetActive(false);
        return enemy;
    }

    private void OnEnemyTaken(Enemy enemy)
    {
        enemy.OnPoolTaken();
    }

    private void OnEnemyReleased(Enemy enemy)
    {
        enemy.OnPoolReleased();
        enemy.transform.SetParent(transform, false);
        enemy.gameObject.SetActive(false);
    }

    private void DestroyEnemy(Enemy enemy)
    {
        if (enemy != null)
        {
            enemyPoolForInstance.Remove(enemy);
            Destroy(enemy.gameObject);
        }
    }

    private ArrowProjectile CreateArrow()
    {
        ArrowProjectile arrow = Instantiate(arrowPrefab, transform);
        arrow.AttachPool(this);
        arrow.gameObject.SetActive(false);
        return arrow;
    }

    private void OnArrowTaken(ArrowProjectile arrow)
    {
        arrow.OnPoolTaken();
    }

    private void OnArrowReleased(ArrowProjectile arrow)
    {
        arrow.OnPoolReleased();
        arrow.transform.SetParent(transform, false);
        arrow.gameObject.SetActive(false);
    }

    private void DestroyArrow(ArrowProjectile arrow)
    {
        if (arrow != null)
            Destroy(arrow.gameObject);
    }

    private DamageNumber CreateDamageNumber()
    {
        var go = new GameObject("DamageNumber", typeof(TextMeshPro));
        var text = go.GetComponent<TextMeshPro>();
        text.fontSize = 5f;
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(255, 112, 108, 255);
        text.outlineColor = new Color32(45, 12, 16, 255);
        text.outlineWidth = 0.3f;
        text.overflowMode = TextOverflowModes.Overflow;
        text.sortingOrder = 30;

        var number = go.AddComponent<DamageNumber>();
        number.AttachPool(this);
        go.transform.SetParent(transform, false);
        go.SetActive(false);
        return number;
    }

    private void DestroyDamageNumber(DamageNumber number)
    {
        if (number != null)
            Destroy(number.gameObject);
    }

    private static void Prewarm<T>(ObjectPool<T> pool, int count) where T : class
    {
        if (count <= 0)
            return;

        T[] items = new T[count];
        for (int i = 0; i < count; i++)
            items[i] = pool.Get();

        for (int i = 0; i < items.Length; i++)
            pool.Release(items[i]);
    }
}
