using TMPro;
using System.Globalization;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshPro))]
public sealed class DamageNumber : MonoBehaviour
{
    private const float Lifetime = 0.8f;
    private const float PopDuration = 0.14f;
    private const float SettleDuration = 0.1f;
    private const float FadeStart = 0.28f;
    private const float RiseDistance = 0.56f;
    private const float HorizontalJitter = 0.16f;

    private static readonly Color StandardDamageColor = new Color32(255, 112, 108, 255);

    private CombatObjectPool pool;
    private TextMeshPro text;
    private float elapsed;
    private float lifetime = Lifetime;
    private bool isLeased;
    private bool returnRequested;
    private Vector3 startPosition;
    private Vector3 baseScale = Vector3.one;
    private Color baseColor = StandardDamageColor;

    private void Awake()
    {
        text = GetComponent<TextMeshPro>();
    }

    internal void AttachPool(CombatObjectPool owner)
    {
        pool = owner;
    }

    internal void OnPoolTaken()
    {
        isLeased = true;
        returnRequested = false;
        elapsed = 0f;
        ResetVisualState();
    }

    public void Initialize(float amount, Vector3 worldPosition, int sortingLayerId = 0, int sortingOrder = 30)
    {
        if (text == null)
            text = GetComponent<TextMeshPro>();

        elapsed = 0f;
        lifetime = Lifetime;
        baseScale = Vector3.one;
        baseColor = StandardDamageColor;
        startPosition = worldPosition + new Vector3(
            Random.Range(-HorizontalJitter, HorizontalJitter),
            Random.Range(-0.025f, 0.035f),
            0f);

        transform.SetPositionAndRotation(startPosition, Quaternion.identity);
        transform.localScale = baseScale * 0.72f;

        text.enabled = true;
        text.text = "-" + amount.ToString("0.##", CultureInfo.InvariantCulture);
        text.color = baseColor;
        text.sortingLayerID = sortingLayerId;
        text.sortingOrder = sortingOrder;
    }

    private void Update()
    {
        if (!isLeased || returnRequested)
            return;

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / lifetime);
        float riseProgress = 1f - Mathf.Pow(1f - progress, 3f);
        transform.position = startPosition + Vector3.up * (RiseDistance * riseProgress);
        transform.localScale = baseScale * EvaluateScale();

        Color animatedColor = baseColor;
        animatedColor.a = EvaluateAlpha(progress);
        text.color = animatedColor;

        if (elapsed >= lifetime)
            pool?.ReleaseDamageNumber(this);
    }

    private float EvaluateScale()
    {
        if (elapsed < PopDuration)
        {
            float popProgress = Mathf.Clamp01(elapsed / PopDuration);
            float popEase = 1f - Mathf.Pow(1f - popProgress, 3f);
            return Mathf.Lerp(0.72f, 1.12f, popEase);
        }

        float settleProgress = Mathf.Clamp01((elapsed - PopDuration) / SettleDuration);
        return Mathf.Lerp(1.12f, 1f, Mathf.SmoothStep(0f, 1f, settleProgress));
    }

    private static float EvaluateAlpha(float progress)
    {
        float fadeProgress = Mathf.InverseLerp(FadeStart, 1f, progress);
        return 1f - Mathf.SmoothStep(0f, 1f, fadeProgress);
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
        isLeased = false;
        returnRequested = true;
        elapsed = 0f;
        lifetime = Lifetime;
        startPosition = Vector3.zero;
        baseScale = Vector3.one;
        baseColor = StandardDamageColor;
        ResetVisualState();

        if (pool != null)
            transform.SetParent(pool.transform, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        gameObject.SetActive(false);
    }

    private void ResetVisualState()
    {
        if (text == null)
            text = GetComponent<TextMeshPro>();

        if (text != null)
        {
            text.text = string.Empty;
            text.color = Color.white;
            text.enabled = true;
        }

        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
    }
}
