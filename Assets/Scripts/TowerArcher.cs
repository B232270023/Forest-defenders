using UnityEngine;

public class TowerArcher : TowerBase
{
    [Header("Archer Specific Settings")]
    [SerializeField] private ArrowProjectile arrowPrefab;
    [SerializeField, Min(0)] private int arrowPoolPrewarm = 20;
    [SerializeField, Min(1)] private int arrowPoolMaxSize = 160;
    [Header("Ranged SFX")]
    [SerializeField] private AudioClip shotSound;
    [SerializeField, Range(0f, 1f)] private float shotVolume = 0.34f;
    [SerializeField, Range(0.95f, 1.05f)] private float minShotPitch = 0.95f;
    [SerializeField, Range(0.95f, 1.05f)] private float maxShotPitch = 1.05f;
    private const int MaxConcurrentShotVoices = 8;
    private static readonly float[] shotVoiceEndTimes = new float[MaxConcurrentShotVoices];


    private ArcherIdleAnimation animationDriver;
    private CombatObjectPool objectPool;

    [Header("Level 2 Upgrade Settings")]
    [SerializeField, Min(0)] private int firstUpgradeCost = 20;
    [SerializeField, Min(0f), UnityEngine.Serialization.FormerlySerializedAs("firstUpgradeDamageBonus"), Tooltip("Damage value after the first upgrade.")] private float firstUpgradeDamageTarget = 0.8f;
    [SerializeField, Min(0f)] private float rangeUpgradeBonus = 0.5f;
    private int upgradeLevel;

    public int UpgradeLevel => upgradeLevel;
    public bool CanUpgrade => upgradeLevel < 1;
    public int NextUpgradeCost => CanUpgrade ? firstUpgradeCost : 0;
    public float UpgradeDamageIncrease => CanUpgrade ? Mathf.Max(0f, firstUpgradeDamageTarget - damage) : 0f;
    public float UpgradeRangeIncrease => CanUpgrade ? Mathf.Max(0f, rangeUpgradeBonus) : 0f;
    public float NextUpgradeDamage => CanUpgrade ? Mathf.Max(damage, firstUpgradeDamageTarget) : damage;
    public float NextUpgradeAttackSpeed => attackSpeed;
    public float NextUpgradeRange => attackRange + UpgradeRangeIncrease;

    public bool ApplyNextUpgrade()
    {
        if (!CanUpgrade) return false;

        damage = NextUpgradeDamage;
        attackRange += Mathf.Max(0f, rangeUpgradeBonus);
        upgradeLevel = 1;
        return true;
    }
    [SerializeField] private AudioSource shotAudioSource;

    protected override void Awake()
    {
        base.Awake();
        animationDriver = GetComponent<ArcherIdleAnimation>();
        shotAudioSource = GetComponent<AudioSource>();
        objectPool = CombatObjectPool.GetOrCreate();
        if (arrowPrefab != null)
            objectPool.ConfigureArrowPool(arrowPrefab, arrowPoolPrewarm, arrowPoolMaxSize);
    }

    protected override void Attack(Enemy target)
    {
        if (target == null || arrowPrefab == null)
            return;

        animationDriver?.PlayAttack();

        if (objectPool == null)
            objectPool = CombatObjectPool.GetOrCreate();
        objectPool.ConfigureArrowPool(arrowPrefab, arrowPoolPrewarm, arrowPoolMaxSize);

        Transform spawnTransform = attackPoint != null ? attackPoint : transform;
        ArrowProjectile arrow = objectPool.GetArrow();
        if (arrow == null)
            return;

        arrow.transform.SetPositionAndRotation(spawnTransform.position, Quaternion.identity);
        arrow.Initialize(target, damage);
        arrow.gameObject.SetActive(true);
        PlayShotSound();
    }

    private void PlayShotSound()
    {
        if (shotSound == null || shotAudioSource == null || shotVolume <= 0f)
            return;

        float now = Time.unscaledTime;
        int voiceSlot = -1;
        for (int i = 0; i < shotVoiceEndTimes.Length; i++)
        {
            if (shotVoiceEndTimes[i] <= now)
            {
                voiceSlot = i;
                break;
            }
        }

        if (voiceSlot < 0)
            return;

        float pitch = Random.Range(minShotPitch, maxShotPitch);
        shotAudioSource.pitch = pitch;
        shotAudioSource.PlayOneShot(shotSound, shotVolume);
        shotVoiceEndTimes[voiceSlot] = now + shotSound.length / Mathf.Max(0.01f, pitch);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetShotVoiceLimiter()
    {
        System.Array.Clear(shotVoiceEndTimes, 0, shotVoiceEndTimes.Length);
    }
}
