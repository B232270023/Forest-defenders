using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    [SerializeField] private Image damageFillImage;

    private float visibleUntil;

    public void SetHealth(float currentHealth, float maxHealth)
    {
        if (fillImage == null)
        {
            Debug.LogWarning("HealthBar: Assign the Fill Image in the Inspector.", this);
            return;
        }

        float remainingHealth = maxHealth > 0f
            ? Mathf.Clamp01(currentHealth / maxHealth)
            : 0f;

        fillImage.type = Image.Type.Simple;
        SetSegment(fillImage.rectTransform, 0f, remainingHealth);

        EnsureDamageFillImage();
        if (damageFillImage != null)
        {
            damageFillImage.type = Image.Type.Simple;
            SetSegment(damageFillImage.rectTransform, remainingHealth, 1f);
            damageFillImage.enabled = remainingHealth < 1f;
        }
    }

    public void ShowFor(float duration)
    {
        visibleUntil = Time.time + duration;
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }
    }

    public void Hide()
    {
        visibleUntil = 0f;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (visibleUntil > 0f && Time.time >= visibleUntil)
        {
            Hide();
        }
    }

    private void EnsureDamageFillImage()
    {
        if (damageFillImage != null || fillImage == null || fillImage.transform.parent == null)
        {
            return;
        }

        GameObject damageObject = new GameObject("DamageFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        damageObject.transform.SetParent(fillImage.transform.parent, false);
        damageFillImage = damageObject.GetComponent<Image>();
        damageFillImage.color = new Color(0.9f, 0.12f, 0.1f, 1f);
        damageFillImage.raycastTarget = false;
        damageFillImage.enabled = false;
        damageObject.transform.SetAsLastSibling();
    }

    private static void SetSegment(RectTransform rect, float start, float end)
    {
        rect.anchorMin = new Vector2(start, 0f);
        rect.anchorMax = new Vector2(end, 1f);
        rect.pivot = new Vector2(start <= 0f ? 0f : 1f, 0.5f);
        rect.offsetMin = new Vector2(start <= 0f ? 1f : 0f, 1f);
        rect.offsetMax = new Vector2(end >= 1f ? -1f : 0f, -1f);
    }
}
