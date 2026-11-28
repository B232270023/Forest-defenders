using UnityEngine;

public abstract class TowerBase : MonoBehaviour
{
    [Header("Base Tower Statistics")]
    [SerializeField] protected float damage = 1f;
    [SerializeField] protected float attackRange = 5f;
    [SerializeField] protected float attackSpeed = 1f;
    [SerializeField] protected float initialDelayAfterPlacement = 2f;
    [SerializeField] protected LayerMask targetLayer;
    [SerializeField] protected TargetingMode targetingMode = TargetingMode.First;
    [SerializeField] protected Transform attackPoint;

    [Header("Gizmo Visualization")]
    [SerializeField] protected bool showRangeGizmo = true;
    [SerializeField] protected Color rangeGizmoColor = new Color(0f, 1f, 0f, 0.25f);
    [SerializeField] protected Color selectedRangeGizmoColor = new Color(1f, 0f, 0f, 0.4f);

    [Header("Selected Range Indicator")]
    [SerializeField] private Color selectedRangeLineColor = new Color(0.18f, 0.68f, 1f, 0.9f);
    [SerializeField, Min(0.005f)] private float selectedRangeLineWidth = 0.035f;

    private const int SelectedRangeSegments = 96;
    private static Material selectedRangeSharedMaterial;
    private LineRenderer selectedRangeLine;
    private bool isSelectedRangeVisible;


    private static Collider2D[] overlapBuffer = new Collider2D[64];

    protected Enemy currentTarget;
    protected float attackTimer;

    private int currentTargetSpawnVersion;
    private int purchaseCost;
    private string towerDisplayName;

    public float Damage => damage;
    public float AttackRange => attackRange;
    public float AttackSpeed => attackSpeed;
    public float AttackCooldown => attackSpeed > 0f ? 1f / attackSpeed : float.MaxValue;
    public float InitialDelayAfterPlacement => initialDelayAfterPlacement;
    public TargetingMode TargetingMode => targetingMode;
    public Enemy CurrentTarget => currentTarget;
    public bool IsAttacking => currentTarget != null && currentTargetSpawnVersion == currentTarget.SpawnVersion && !currentTarget.IsDead;
    public string DisplayName => string.IsNullOrEmpty(towerDisplayName) ? gameObject.name.Replace("(Clone)", "").Trim() : towerDisplayName;
    public int SellValue => Mathf.Max(0, Mathf.FloorToInt(purchaseCost * 0.5f));

    public void SetPurchaseInfo(string displayName, int cost)
    {
        towerDisplayName = displayName;
        purchaseCost = Mathf.Max(0, cost);
    }

    public void SetSelectedRangeVisible(bool visible)
    {
        isSelectedRangeVisible = visible;
        if (!visible)
        {
            if (selectedRangeLine != null)
                selectedRangeLine.enabled = false;
            return;
        }

        if (selectedRangeLine == null)
            CreateSelectedRangeLine();

        if (selectedRangeLine == null)
            return;

        selectedRangeLine.enabled = true;
        UpdateSelectedRangeLine();
    }

    private void CreateSelectedRangeLine()
    {
        Material sharedMaterial = GetSelectedRangeMaterial();
        if (sharedMaterial == null)
        {
            Debug.LogWarning("No compatible sprite shader was found for the tower range indicator.", this);
            return;
        }

        GameObject indicatorObject = new GameObject("SelectedRangeIndicator");
        indicatorObject.transform.SetParent(transform, false);

        selectedRangeLine = indicatorObject.AddComponent<LineRenderer>();
        selectedRangeLine.useWorldSpace = true;
        selectedRangeLine.loop = true;
        selectedRangeLine.positionCount = SelectedRangeSegments;
        selectedRangeLine.startWidth = selectedRangeLineWidth;
        selectedRangeLine.endWidth = selectedRangeLineWidth;
        selectedRangeLine.startColor = selectedRangeLineColor;
        selectedRangeLine.endColor = selectedRangeLineColor;
        selectedRangeLine.alignment = LineAlignment.View;
        selectedRangeLine.textureMode = LineTextureMode.Stretch;
        selectedRangeLine.sharedMaterial = sharedMaterial;
        selectedRangeLine.enabled = false;

        UpdateSelectedRangeSorting();
    }

    private void UpdateSelectedRangeSorting()
    {
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        int bestLayerValue = int.MinValue;
        int bestLayerId = 0;
        int bestOrder = 10;
        bool foundRenderer = false;

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer spriteRenderer = renderers[i];
            if (spriteRenderer == null || !spriteRenderer.enabled)
                continue;

            int layerValue = SortingLayer.GetLayerValueFromID(spriteRenderer.sortingLayerID);
            if (!foundRenderer || layerValue > bestLayerValue ||
                (layerValue == bestLayerValue && spriteRenderer.sortingOrder > bestOrder))
            {
                foundRenderer = true;
                bestLayerValue = layerValue;
                bestLayerId = spriteRenderer.sortingLayerID;
                bestOrder = spriteRenderer.sortingOrder;
            }
        }

        selectedRangeLine.sortingLayerID = bestLayerId;
        selectedRangeLine.sortingOrder = foundRenderer ? bestOrder - 1 : 9;
    }

    private void UpdateSelectedRangeLine()
    {
        if (selectedRangeLine == null)
            return;

        Vector3 center = transform.position;
        float radius = Mathf.Max(0f, attackRange);
        for (int i = 0; i < SelectedRangeSegments; i++)
        {
            float angle = i * (Mathf.PI * 2f / SelectedRangeSegments);
            selectedRangeLine.SetPosition(i, new Vector3(
                center.x + Mathf.Cos(angle) * radius,
                center.y + Mathf.Sin(angle) * radius,
                center.z));
        }
    }

    private static Material GetSelectedRangeMaterial()
    {
        if (selectedRangeSharedMaterial != null)
            return selectedRangeSharedMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader == null)
            return null;

        selectedRangeSharedMaterial = new Material(shader);
        selectedRangeSharedMaterial.hideFlags = HideFlags.HideAndDontSave;
        return selectedRangeSharedMaterial;
    }

    protected virtual void Awake()
    {
        attackTimer = Mathf.Max(0f, initialDelayAfterPlacement);
    }
    protected virtual void LateUpdate()
    {
        if (isSelectedRangeVisible && selectedRangeLine != null && selectedRangeLine.enabled)
            UpdateSelectedRangeLine();
    }

    protected virtual void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
        UpdateCooldown();
        ValidateOrFindTarget();

        if (CanAttack())
        {
            Attack(currentTarget);
            ResetCooldown();
        }
    }

    protected virtual void UpdateCooldown()
    {
        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;
    }

    protected virtual bool CanAttack()
    {
        return currentTarget != null &&
               currentTargetSpawnVersion == currentTarget.SpawnVersion &&
               attackTimer <= 0f &&
               IsTargetValid(currentTarget);
    }

    protected virtual void ResetCooldown()
    {
        attackTimer = AttackCooldown;
    }

    protected virtual void ValidateOrFindTarget()
    {
        if (currentTarget != null && currentTargetSpawnVersion != currentTarget.SpawnVersion)
            currentTarget = null;

        if (!IsTargetValid(currentTarget))
        {
            currentTarget = FindTarget();
            currentTargetSpawnVersion = currentTarget != null ? currentTarget.SpawnVersion : 0;
        }
    }

    protected virtual bool IsTargetValid(Enemy target)
    {
        if (target == null || target.IsDead || !target.gameObject.activeInHierarchy)
            return false;

        Vector2 offset = (Vector2)(target.transform.position - transform.position);
        return offset.sqrMagnitude <= attackRange * attackRange;
    }

    protected virtual Enemy FindTarget()
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(targetLayer);
        filter.useTriggers = Physics2D.queriesHitTriggers;
        int hitCount = Physics2D.OverlapCircle(transform.position, attackRange, filter, overlapBuffer);
        if (hitCount == overlapBuffer.Length)
        {
            System.Array.Resize(ref overlapBuffer, overlapBuffer.Length * 2);
            hitCount = Physics2D.OverlapCircle(transform.position, attackRange, filter, overlapBuffer);
        }

        Enemy bestEnemy = null;
        float bestMetric = 0f;
        float rangeSquared = attackRange * attackRange;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = overlapBuffer[i];
            if (col == null)
                continue;

            Enemy enemy = col.GetComponentInParent<Enemy>();
            if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy)
                continue;

            Vector2 offset = (Vector2)(enemy.transform.position - transform.position);
            float distanceSquared = offset.sqrMagnitude;
            if (distanceSquared > rangeSquared)
                continue;

            float metric = GetTargetMetric(enemy, Mathf.Sqrt(distanceSquared));
            if (bestEnemy == null || IsBetterTarget(metric, bestMetric))
            {
                bestEnemy = enemy;
                bestMetric = metric;
            }
        }

        for (int i = 0; i < hitCount; i++)
            overlapBuffer[i] = null;

        return bestEnemy;
    }

    private float GetTargetMetric(Enemy enemy, float distanceToTower)
    {
        switch (targetingMode)
        {
            case TargetingMode.First:
                return enemy.DistanceTraveled;
            case TargetingMode.Last:
                return -enemy.DistanceTraveled;
            case TargetingMode.Closest:
                return -distanceToTower;
            case TargetingMode.Strongest:
                return enemy.CurrentHealth;
            default:
                return enemy.DistanceTraveled;
        }
    }

    private bool IsBetterTarget(float candidateMetric, float currentBestMetric)
    {
        return candidateMetric > currentBestMetric;
    }

    protected abstract void Attack(Enemy target);

    protected virtual void OnDrawGizmos()
    {
        if (showRangeGizmo)
        {
            Gizmos.color = rangeGizmoColor;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }

        if (currentTarget != null && !currentTarget.IsDead)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
            Gizmos.DrawLine(transform.position, currentTarget.transform.position);
        }
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = selectedRangeGizmoColor;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}