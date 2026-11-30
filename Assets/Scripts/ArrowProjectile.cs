using UnityEngine;

public class ArrowProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private float speed = 15f;
    [SerializeField] private float hitRadius = 0.2f;
    [SerializeField] private int sortingOrder = 20;
    [SerializeField, Min(0.1f)] private float maximumLifetime = 8f;

    private Enemy targetEnemy;
    private IDamageable targetDamageable;
    private Vector3 lastKnownPosition;
    private float damage = 1f;
    private float expiresAt;
    private int targetSpawnVersion;
    private bool initialized;
    private bool isLeased;
    private bool returnRequested;
    private CombatObjectPool pool;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        EnsureRenderer();
    }

    private void EnsureRenderer()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.sortingOrder = sortingOrder;
        }
    }

    internal void AttachPool(CombatObjectPool owner)
    {
        pool = owner;
    }

    internal void OnPoolTaken()
    {
        isLeased = true;
        returnRequested = false;
        initialized = false;
    }

    public void Initialize(Enemy target, float projectileDamage)
    {
        targetEnemy = target;
        targetDamageable = target;
        targetSpawnVersion = target != null ? target.SpawnVersion : 0;
        damage = projectileDamage;
        lastKnownPosition = target != null ? target.TargetPosition : transform.position;
        expiresAt = Time.time + maximumLifetime;
        initialized = target != null;
        returnRequested = false;
        EnsureRenderer();
    }

    public void Initialize(IDamageable target, Vector3 initialTargetPosition, float projectileDamage)
    {
        targetDamageable = target;
        targetEnemy = target as Enemy;
        targetSpawnVersion = targetEnemy != null ? targetEnemy.SpawnVersion : 0;
        damage = projectileDamage;
        lastKnownPosition = initialTargetPosition;
        expiresAt = Time.time + maximumLifetime;
        initialized = target != null;
        returnRequested = false;
        EnsureRenderer();
    }

    private void Update()
    {
        if (!initialized || returnRequested)
            return;

        if (Time.time >= expiresAt)
        {
            ReturnToPool();
            return;
        }

        Vector3 targetPosition = lastKnownPosition;
        if (targetEnemy != null)
        {
            if (targetEnemy.IsSpawnVersionCurrent(targetSpawnVersion) && !targetEnemy.IsDead)
            {
                lastKnownPosition = targetEnemy.TargetPosition;
                targetPosition = lastKnownPosition;
            }
            else
            {
                targetEnemy = null;
                targetDamageable = null;
            }
        }
        else if (targetDamageable != null && !targetDamageable.IsDead)
        {
            lastKnownPosition = targetDamageable.TargetPosition;
            targetPosition = lastKnownPosition;
        }

        Vector3 direction = targetPosition - transform.position;
        float distanceSquared = direction.sqrMagnitude;
        float distanceThisFrame = speed * Time.deltaTime;
        if (distanceSquared > 0.000001f)
        {
            float distance = Mathf.Sqrt(distanceSquared);
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            if (distance <= distanceThisFrame || distance <= hitRadius)
            {
                HitTarget();
                return;
            }

            transform.position += direction * (distanceThisFrame / distance);
        }
        else
        {
            HitTarget();
        }
    }

    private void HitTarget()
    {
        if (targetEnemy != null &&
            targetEnemy.IsSpawnVersionCurrent(targetSpawnVersion) &&
            !targetEnemy.IsDead)
        {
            targetEnemy.TakeDamage(damage);
        }
        else if (targetDamageable != null && !targetDamageable.IsDead)
        {
            targetDamageable.TakeDamage(damage);
        }

        ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (pool != null)
            pool.ReleaseArrow(this);
        else if (!returnRequested)
        {
            returnRequested = true;
            gameObject.SetActive(false);
        }
    }

    internal bool TryMarkReturnedToPool()
    {
        if (!isLeased || returnRequested)
            return false;

        returnRequested = true;
        return true;
    }

    internal void OnPoolReleased()
    {
        initialized = false;
        isLeased = false;
        returnRequested = true;
        targetEnemy = null;
        targetDamageable = null;
        lastKnownPosition = Vector3.zero;
        damage = 0f;
        expiresAt = 0f;
        targetSpawnVersion = 0;
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.SetParent(pool.transform, false);
        gameObject.SetActive(false);
    }
}
