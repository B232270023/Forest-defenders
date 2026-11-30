using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CrystalGuardianBossHud : MonoBehaviour
{
    [SerializeField] private string bossDisplayName = "CRYSTAL GUARDIAN";

    private const int BossWave = 5;
    private Enemy boss;
    private EnemySpawner spawner;
    private Level2Encounter encounter;
    private bool armorBroken;
    private static readonly Color32 GoldHealth = new Color32(245, 190, 75, 255);
    private static readonly Color32 ExposedHealth = new Color32(105, 213, 247, 255);

    private static GameObject hudRoot;
    private static Image healthFill;
    private static TMP_Text bossNameText;
    private static Sprite solidSprite;

    private void Awake()
    {
        boss = GetComponent<Enemy>();
    }

    private void OnEnable()
    {
        HideLegacyAnnouncement();
        armorBroken = false;

        if (boss == null)
            boss = GetComponent<Enemy>();

        if (!IsBossWave())
        {
            HideHud();
            return;
        }

        encounter = spawner.GetComponent<Level2Encounter>();
        encounter?.BossArrived();
        EnsureHud();
        if (hudRoot == null)
            return;

        hudRoot.SetActive(true);
        UpdateHud();
    }

    private void LateUpdate()
    {
        if (!IsBossWave() || boss == null || !boss.isActiveAndEnabled || !boss.gameObject.activeInHierarchy)
        {
            HideHud();
            return;
        }

        if (!armorBroken && !boss.IsDead && boss.CurrentHealth <= boss.MaxHealth * .5f)
        {
            armorBroken = true;
            boss.SetSpeed(boss.MoveSpeed * 1.28f);
            encounter?.ShowArmorBreak(boss.transform.position);
        }
        UpdateHud();
    }

    private void OnDisable()
    {
        HideHud();
    }

    private bool IsBossWave()
    {
        if (spawner == null)
            spawner = Object.FindAnyObjectByType<EnemySpawner>();
        return spawner != null && spawner.CurrentWaveIndex == BossWave;
    }

    private static void HideLegacyAnnouncement()
    {
        GameObject oldBanner = GameObject.Find("BossArrivalBanner");
        if (oldBanner != null)
            oldBanner.SetActive(false);
    }

    private static void HideHud()
    {
        if (hudRoot != null)
            hudRoot.SetActive(false);
    }

    private void EnsureHud()
    {
        if (hudRoot != null && healthFill != null && bossNameText != null)
            return;

        hudRoot = null;
        healthFill = null;
        bossNameText = null;

        Canvas canvas = FindScreenCanvas();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("BossEncounterCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        hudRoot = CreatePanel(canvas.transform, "CrystalGuardianBossHealth", new Color32(147, 97, 38, 255));
        RectTransform hudRect = hudRoot.GetComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0.5f, 1f);
        hudRect.anchorMax = new Vector2(0.5f, 1f);
        hudRect.pivot = new Vector2(0.5f, 1f);
        hudRect.anchoredPosition = new Vector2(0f, -16f);
        hudRect.sizeDelta = new Vector2(480f, 76f);

        GameObject inner = CreatePanel(hudRoot.transform, "DarkMetalInset", new Color32(31, 25, 26, 255));
        SetStretch(inner.GetComponent<RectTransform>(), 3f);

        bossNameText = CreateText(inner.transform, "BossName", bossDisplayName, 23f,
            new Color32(255, 221, 148, 255), TextAlignmentOptions.Center);
        RectTransform titleRect = bossNameText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -4f);
        titleRect.sizeDelta = new Vector2(-24f, 29f);

        GameObject track = CreatePanel(inner.transform, "GoldHealthTrack", new Color32(78, 53, 29, 255));
        RectTransform trackRect = track.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = new Vector2(0f, 9f);
        trackRect.sizeDelta = new Vector2(-26f, 23f);

        GameObject fillObject = CreatePanel(track.transform, "GoldHealthFill", new Color32(245, 190, 75, 255));
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);
        healthFill = fillObject.GetComponent<Image>();
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        healthFill.fillAmount = 1f;

        hudRoot.SetActive(false);
    }

    private static Canvas FindScreenCanvas()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        for (int i = 0; i < canvases.Length; i++)
            if (canvases[i] != null && canvases[i].renderMode != RenderMode.WorldSpace)
                return canvases[i];
        return null;
    }

    private static GameObject CreatePanel(Transform parent, string objectName, Color color)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        Image image = panel.GetComponent<Image>();
        image.sprite = GetSolidSprite();
        image.color = color;
        image.raycastTarget = false;
        return panel;
    }

    private static Sprite GetSolidSprite()
    {
        if (solidSprite == null)
        {
            solidSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 1f);
            solidSprite.name = "RuntimeUISolidWhite";
            solidSprite.hideFlags = HideFlags.HideAndDontSave;
        }
        return solidSprite;
    }

    private static TMP_Text CreateText(Transform parent, string objectName, string value, float size,
        Color color, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null)
        {
            Canvas canvas = parent.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                TMP_Text[] existing = canvas.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < existing.Length; i++)
                    if (existing[i] != text && existing[i].font != null)
                    {
                        text.font = existing[i].font;
                        break;
                    }
            }
        }
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static void SetStretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private void UpdateHud()
    {
        if (boss == null || healthFill == null)
            return;

        float maximum = Mathf.Max(0.1f, boss.MaxHealth);
        float current = Mathf.Clamp(boss.CurrentHealth, 0f, maximum);
        healthFill.fillAmount = current / maximum;
        healthFill.color = armorBroken ? ExposedHealth : GoldHealth;
        bossNameText.text = bossDisplayName;
    }
}
