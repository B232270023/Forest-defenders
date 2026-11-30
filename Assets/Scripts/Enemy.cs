using UnityEngine;
using TMPro;

[RequireComponent(typeof(Collider2D))]
public class Enemy : MonoBehaviour, IDamageable
{
    private const float HealthBarVisibleDuration = 2f;

    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 1f;
    [SerializeField] private int goldReward = 5;
    private float _currentHealth;
    [SerializeField] private HealthBar healthBar;
    [SerializeField] private bool showWorldHealthBar = true;

    [Header("Visual Settings")]
    [SerializeField, Range(1f, 1.5f)] private float visualScaleMultiplier = 1.1f;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 1f;
    [SerializeField] private Transform[] pathPoints = null;
    [SerializeField] private int currentWaypointIndex = 0;
    [SerializeField] private bool reachedEnd = false;

    [Header("Targeting Info")]
    [SerializeField] private float distanceTraveled = 0f;

    private CombatObjectPool pool;
    private EnemyAnimationDriver animationDriver;
    private SpriteRenderer spriteRenderer;
    private bool isPoolManaged;
    private bool isPooled;
    private bool returnRequested;
    private bool completionReported;
    private int spawnVersion;

    public float CurrentHealth => _currentHealth;
    public float MaxHealth => maxHealth;
    public int GoldReward => goldReward;
    public bool IsDead => _currentHealth <= 0f || reachedEnd;
    public float DistanceTraveled => distanceTraveled;
    public Vector3 TargetPosition => transform.position;
    public float MoveSpeed => moveSpeed;
    public int SpawnVersion => spawnVersion;

    public delegate void EnemyDiedHandler(Enemy enemy);
    public event EnemyDiedHandler OnEnemyDied;

    public delegate void EnemyReachedEndHandler(Enemy enemy);
    public event EnemyReachedEndHandler OnReachedEnd;

    private void Awake()
    {
        if (maxHealth <= 0f)
            maxHealth = 1f;

        _currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (healthBar == null)
            healthBar = GetComponentInChildren<HealthBar>(true);
        animationDriver = GetComponent<EnemyAnimationDriver>();
        EnsureSpriteIsVisible();
        UpdateHealthBar();
        if (healthBar != null)
            healthBar.Hide();
    }

    private void OnValidate()
    {
        EnsureSpriteIsVisible();
    }

    private void EnsureSpriteIsVisible()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            return;

        spriteRenderer.enabled = true;
        spriteRenderer.sortingOrder = 10;
        spriteRenderer.transform.localScale = Vector3.one * Mathf.Max(1f, visualScaleMultiplier);
    }

    private void Update()
    {
        if ((GameManager.Instance != null && GameManager.Instance.IsGameOver) || pathPoints == null || pathPoints.Length == 0 || IsDead || completionReported)
            return;

        if (currentWaypointIndex >= pathPoints.Length)
        {
            ReachedEnd();
            return;
        }

        Transform targetPoint = pathPoints[currentWaypointIndex];
        if (targetPoint == null)
        {
            currentWaypointIndex++;
            return;
        }

        Vector3 previousPosition = transform.position;
        Vector3 nextPosition = Vector3.MoveTowards(previousPosition, targetPoint.position, moveSpeed * Time.deltaTime);
        transform.position = nextPosition;
        distanceTraveled += (nextPosition - previousPosition).magnitude;

        if ((nextPosition - targetPoint.position).sqrMagnitude <= 0.0025f)
            currentWaypointIndex++;
    }

    public void Initialize(Transform[] waypoints, float speed, int health)
    {
        spawnVersion++;
        pathPoints = waypoints;
        moveSpeed = Mathf.Max(0.1f, speed);
        maxHealth = Mathf.Max(0.1f, health);
        _currentHealth = maxHealth;
        currentWaypointIndex = 0;
        distanceTraveled = 0f;
        reachedEnd = false;
        completionReported = false;
        returnRequested = false;

        if (healthBar == null)
            healthBar = GetComponentInChildren<HealthBar>(true);
        if (healthBar != null)
        {
            healthBar.Hide();
            UpdateHealthBar();
        }

        if (animationDriver == null)
            animationDriver = GetComponent<EnemyAnimationDriver>();
        animationDriver?.ResetForReuse();
    }

    public bool IsSpawnVersionCurrent(int version)
    {
        return spawnVersion == version && !completionReported && !returnRequested && gameObject.activeInHierarchy;
    }

    internal void AttachPool(CombatObjectPool owner)
    {
        pool = owner;
        isPoolManaged = true;
    }

    internal void OnPoolTaken()
    {
        isPooled = false;
        returnRequested = false;
        completionReported = false;
        OnEnemyDied = null;
        OnReachedEnd = null;
    }

    internal bool TryMarkReturnedToPool()
    {
        if (!isPoolManaged || isPooled || returnRequested)
            return false;

        returnRequested = true;
        return true;
    }

    internal void OnPoolReleased()
    {
        isPooled = true;
        returnRequested = true;
        completionReported = true;
        pathPoints = null;
        currentWaypointIndex = 0;
        distanceTraveled = 0f;
        reachedEnd = false;
        _currentHealth = 0f;
        OnEnemyDied = null;
        OnReachedEnd = null;

        if (healthBar != null)
            healthBar.Hide();
        animationDriver?.ResetForReuse();
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void SetSpeed(float speed)
    {
        moveSpeed = Mathf.Max(0.1f, speed);
    }

    public void ShowDamageNumber(float amount)
    {
        CombatObjectPool manager = pool != null ? pool : CombatObjectPool.GetOrCreate();
        int sortingLayerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
        int sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder + 20 : 30;
        manager.ShowDamageNumber(amount, transform.position + new Vector3(0f, 0.55f, 0f), sortingLayerId, sortingOrder);
        if (showWorldHealthBar && healthBar != null)
            healthBar.ShowFor(HealthBarVisibleDuration);
    }

    private void UpdateHealthBar()
    {
        if (healthBar != null)
            healthBar.SetHealth(_currentHealth, maxHealth);
    }

    public void SetDistanceTraveled(float distance)
    {
        distanceTraveled = distance;
    }

    public void TakeDamage(float amount)
    {
        if ((GameManager.Instance != null && GameManager.Instance.IsGameOver) || IsDead || completionReported || returnRequested || amount <= 0f || float.IsNaN(amount))
            return;

        float damageDealt = Mathf.Min(amount, _currentHealth);
        if (damageDealt <= 0f)
            return;

        _currentHealth = Mathf.Max(0f, _currentHealth - damageDealt);
        ShowDamageNumber(damageDealt);
        UpdateHealthBar();

        if (_currentHealth <= 0f)
        {
            _currentHealth = 0f;
            Die();
        }
    }

    private void ReachedEnd()
    {
        if (reachedEnd || completionReported || returnRequested)
            return;

        reachedEnd = true;
        completionReported = true;
        OnReachedEnd?.Invoke(this);
    }

    private void Die()
    {
        if (completionReported || returnRequested)
            return;

        completionReported = true;
        OnEnemyDied?.Invoke(this);
    }
}
