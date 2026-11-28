using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }
    private TowerBase selectedTower;
    private GameObject towerInfoPanel;
    private TextMeshProUGUI towerInfoTitle;
    private TextMeshProUGUI towerInfoDamage;
    private TextMeshProUGUI towerInfoSpeed;
    private TextMeshProUGUI towerInfoRange;
    private TextMeshProUGUI towerInfoSellText;
    private Button towerInfoUpgradeButton;
    private TextMeshProUGUI towerInfoUpgradeText;

    [Header("UI Elements")]
    [SerializeField] private TextMeshProUGUI waveText;
    [SerializeField] private TextMeshProUGUI livesText;
    [SerializeField] private TextMeshProUGUI goldText;
    private TextMeshProUGUI escapedText;
    [SerializeField] private TextMeshProUGUI debugText;
    [SerializeField] private TextMeshProUGUI towerAttackText;

    [Header("Debug Settings")]
    [SerializeField] private bool showDebug = true;
    [SerializeField] private int maxDebugLines = 8;

    private List<string> debugMessages = new List<string>();
    private EnemySpawner enemySpawner;
    private GameManager gameManager;
    private TextMeshProUGUI speedButtonText;
    private static readonly float[] GameSpeedMultipliers = { 1f, 2f, 5f };
    private int gameSpeedIndex;
    private readonly StringBuilder towerInfoBuilder = new StringBuilder(256);
    private TowerBase[] cachedTowers = System.Array.Empty<TowerBase>();
    private float nextUiRefreshTime;
    private float nextTowerScanTime;
    private int lastWaveDisplayed = -1;
    private int lastTotalWavesDisplayed = -1;
    private int lastLivesDisplayed = int.MinValue;
    private int lastGoldDisplayed = int.MinValue;
    private int lastEscapedDisplayed = int.MinValue;
    private bool IsLevel2Scene => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Level2";

    private void Awake()
    {
        Instance = this;
        // UIManager is already placed in the scene, so it is a reliable
        // fallback for creating the game state manager.
        if (GameManager.Instance == null && FindAnyObjectByType<GameManager>() == null)
        {
            new GameObject("GameManager").AddComponent<GameManager>();
        }
    }

    private void Start()
    {
        enemySpawner = FindAnyObjectByType<EnemySpawner>();
        gameManager = FindAnyObjectByType<GameManager>();
        if (waveText == null && GameObject.Find("WaveText") != null)
            waveText = GameObject.Find("WaveText").GetComponent<TextMeshProUGUI>();
        if (livesText == null && GameObject.Find("EnemyLives") != null)
            livesText = GameObject.Find("EnemyLives").GetComponent<TextMeshProUGUI>();
        EnsureGoldText();
        CreateFantasyHud();
        CreateSpeedButton();

        if (enemySpawner != null)
        {
            enemySpawner.OnWaveStarted += UpdateWaveUI;
        }

        Application.logMessageReceived += LogCallback;
        UpdateAllUI();
    }

    private void OnDestroy()
    {
        if (enemySpawner != null)
        {
            enemySpawner.OnWaveStarted -= UpdateWaveUI;
        }

        Application.logMessageReceived -= LogCallback;
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (gameManager != null && (gameManager.IsGameOver || gameManager.IsPaused)) return;
        float now = Time.unscaledTime;
        if (now >= nextUiRefreshTime)
        {
            nextUiRefreshTime = now + 0.1f;
            UpdateAllUI();
        }

        if (now >= nextTowerScanTime)
        {
            nextTowerScanTime = now + 0.5f;
            UpdateTowerAttackUI();
        }
    }

    private void UpdateAllUI()
    {
        UpdateWaveUI(enemySpawner != null ? enemySpawner.GetCurrentWaveIndex() : 1);
        UpdateLivesUI();
        UpdateGoldUI();
        UpdateEscapedUI();
        UpdateTowerInfoUpgradeButton();
    }

    private void UpdateTowerAttackUI()
    {
        if (towerAttackText == null)
            return;

        cachedTowers = FindObjectsByType<TowerBase>();
        towerInfoBuilder.Clear();
        foreach (TowerBase tower in cachedTowers)
        {
            if (tower != null && tower.IsAttacking && tower.CurrentTarget != null)
                towerInfoBuilder.Append(tower.gameObject.name).Append(" -> Enemy\n");
        }

        string currentText = towerInfoBuilder.ToString();
        if (towerAttackText.text != currentText)
            towerAttackText.text = currentText;
    }

    private void UpdateWaveUI(int waveNumber)
    {
        if (waveText == null || enemySpawner == null)
            return;

        int currentWave = enemySpawner.GetCurrentWaveIndex();
        int total = enemySpawner.TotalWaves;
        if (currentWave == lastWaveDisplayed && total == lastTotalWavesDisplayed)
            return;

        lastWaveDisplayed = currentWave;
        lastTotalWavesDisplayed = total;
        waveText.text = currentWave.ToString("00") + " / " + total.ToString("00");
    }

    private void UpdateLivesUI()
    {
        if (livesText == null)
            return;

        int lives = enemySpawner != null ? enemySpawner.EnemiesRemaining : 0;
        if (lives == lastLivesDisplayed)
            return;

        lastLivesDisplayed = lives;
        livesText.text = lives.ToString();
    }

    private void UpdateEscapedUI()
    {
        GameManager state = gameManager != null ? gameManager : GameManager.Instance;
        if (escapedText == null || state == null || state.EscapedEnemyCount == lastEscapedDisplayed) return;
        lastEscapedDisplayed = state.EscapedEnemyCount;
        escapedText.text = "BASE  " + state.EscapedEnemyCount + " / " + state.MaxEscapedEnemies;
    }

    private void UpdateGoldUI()
    {
        if (goldText == null || gameManager == null)
            return;

        int gold = gameManager.Gold;
        if (gold == lastGoldDisplayed)
            return;

        lastGoldDisplayed = gold;
        goldText.text = gold.ToString();
    }

    private void EnsureGoldText()
    {
        if (goldText != null) return;

        GameObject existingGoldText = GameObject.Find("GoldText");
        if (existingGoldText != null)
        {
            goldText = existingGoldText.GetComponent<TextMeshProUGUI>();
            if (goldText != null) return;
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        TextMeshProUGUI template = waveText != null ? waveText : livesText;
        if (canvas == null || template == null) return;

        GameObject goldObject = new GameObject("GoldText", typeof(RectTransform), typeof(TextMeshProUGUI));
        goldObject.transform.SetParent(canvas.transform, false);

        RectTransform rect = goldObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.one;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-25f, -25f);
        rect.sizeDelta = new Vector2(300f, 70f);

        goldText = goldObject.GetComponent<TextMeshProUGUI>();
        goldText.font = template.font;
        goldText.fontSize = 30;
        goldText.alignment = TextAlignmentOptions.TopRight;
        goldText.color = new Color(1f, 0.85f, 0.2f, 1f);
    }

    private void CreateFantasyHud()
    {
        if (waveText == null || livesText == null || goldText == null) return;

        Canvas canvas = FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .FirstOrDefault(candidate => candidate != null && candidate.renderMode == RenderMode.ScreenSpaceOverlay);
        if (canvas == null) return;

        GameObject frame = new GameObject("FantasyHudPanel", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(canvas.transform, false);
        RectTransform frameRect = frame.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0f, 1f);
        frameRect.anchorMax = new Vector2(0f, 1f);
        frameRect.pivot = new Vector2(0f, 1f);
        frameRect.anchoredPosition = new Vector2(16f, -16f);
        frameRect.sizeDelta = new Vector2(510f, 68f);
        Image frameImage = frame.GetComponent<Image>();
        frameImage.color = new Color(0.58f, 0.36f, 0.16f, 0.98f);
        frameImage.raycastTarget = false;

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(frame.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = new Vector2(2f, 2f);
        panelRect.offsetMax = new Vector2(-2f, -2f);
        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.12f, 0.09f, 0.065f, 0.97f);
        panelImage.raycastTarget = false;

        CreateHudText("LivesLabel", panel.transform, waveText, "<color=#F25B52>♥</color>  LIVES", new Vector2(22f, -8f), new Vector2(130f, 16f), 11f, new Color(0.83f, 0.68f, 0.49f, 1f), TextAlignmentOptions.Left);
        CreateHudText("GoldLabel", panel.transform, waveText, "<color=#FFD15A>◉</color>  GOLD", new Vector2(190f, -8f), new Vector2(130f, 16f), 11f, new Color(0.83f, 0.68f, 0.49f, 1f), TextAlignmentOptions.Left);
        CreateHudText("WaveLabel", panel.transform, waveText, "<color=#E8DDC3>✦</color>  WAVE", new Vector2(360f, -8f), new Vector2(130f, 16f), 11f, new Color(0.83f, 0.68f, 0.49f, 1f), TextAlignmentOptions.Left);

        ConfigureHudValue(livesText, panel.transform, "LivesValue", new Vector2(22f, -26f), new Vector2(130f, 31f), 24f, new Color(0.97f, 0.93f, 0.82f, 1f));
        ConfigureHudValue(goldText, panel.transform, "GoldValue", new Vector2(190f, -26f), new Vector2(130f, 31f), 24f, new Color(0.97f, 0.93f, 0.82f, 1f));
        ConfigureHudValue(waveText, panel.transform, "WaveValue", new Vector2(360f, -26f), new Vector2(130f, 31f), 24f, new Color(0.97f, 0.93f, 0.82f, 1f));

        CreateHudDivider(panel.transform, 170f);
        CreateHudDivider(panel.transform, 340f);
        CreateHudCorner(panel.transform, new Vector2(4f, -4f));
        CreateHudCorner(panel.transform, new Vector2(-4f, -4f), true);
        CreateHudCorner(panel.transform, new Vector2(4f, 4f), false, true);
        CreateHudCorner(panel.transform, new Vector2(-4f, 4f), true, true);
        CreateEscapedCounter(canvas.transform, waveText);
    }

    private void CreateEscapedCounter(Transform parent, TextMeshProUGUI template)
    {
        GameObject frame = new GameObject("EscapedCounterFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
        frame.transform.SetParent(parent, false);
        RectTransform rect = frame.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(16f, -92f);
        rect.sizeDelta = new Vector2(220f, 38f);
        Image image = frame.GetComponent<Image>();
        image.color = new Color(0.12f, 0.09f, 0.065f, 0.97f);
        image.raycastTarget = false;
        Outline outline = frame.GetComponent<Outline>();
        outline.effectColor = new Color(0.76f, 0.5f, 0.23f, 1f);
        outline.effectDistance = new Vector2(2f, -2f);
        escapedText = CreateHudText("EscapedValue", frame.transform, template, "BASE  0 / 2", new Vector2(0f, 0f), new Vector2(210f, 34f), 17f, new Color(1f, 0.82f, 0.49f, 1f), TextAlignmentOptions.Center);
        escapedText.rectTransform.anchorMin = Vector2.zero;
        escapedText.rectTransform.anchorMax = Vector2.one;
        escapedText.rectTransform.offsetMin = new Vector2(5f, 2f);
        escapedText.rectTransform.offsetMax = new Vector2(-5f, -2f);
    }

    private static TextMeshProUGUI CreateHudText(string objectName, Transform parent, TextMeshProUGUI template, string value, Vector2 position, Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment)
    {
        GameObject labelObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(position.x < 0f ? 1f : 0f, position.y > 0f ? 0f : 1f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(position.x < 0f ? 1f : 0f, position.y > 0f ? 0f : 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        if (template != null) label.font = template.font;
        label.text = value;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    private static void ConfigureHudValue(TextMeshProUGUI text, Transform parent, string objectName, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        text.transform.SetParent(parent, false);
        text.gameObject.name = objectName;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.alignment = TextAlignmentOptions.Left;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
    }

    private static void CreateHudDivider(Transform parent, float xPosition)
    {
        GameObject divider = new GameObject("HudDivider", typeof(RectTransform), typeof(Image));
        divider.transform.SetParent(parent, false);
        RectTransform rect = divider.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(xPosition, 0f);
        rect.sizeDelta = new Vector2(1f, 42f);
        Image image = divider.GetComponent<Image>();
        image.color = new Color(0.58f, 0.4f, 0.22f, 0.9f);
        image.raycastTarget = false;
    }

    private static void CreateHudCorner(Transform parent, Vector2 position, bool right = false, bool bottom = false)
    {
        GameObject corner = new GameObject("HudCorner", typeof(RectTransform), typeof(Image));
        corner.transform.SetParent(parent, false);
        RectTransform rect = corner.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(right ? 1f : 0f, bottom ? 0f : 1f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(right ? 1f : 0f, bottom ? 0f : 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(4f, 4f);
        Image image = corner.GetComponent<Image>();
        image.color = new Color(0.92f, 0.68f, 0.31f, 1f);
        image.raycastTarget = false;
    }
    public void ShowTowerInfo(TowerBase tower)
    {
        if (tower == null) return;
        if (selectedTower != null && selectedTower != tower)
            selectedTower.SetSelectedRangeVisible(false);
        selectedTower = tower;
        HideTowerUpgradePreview();
        selectedTower.SetSelectedRangeVisible(true);
        if (towerInfoPanel == null) CreateTowerInfoPanel();
        if (towerInfoPanel == null) return;

        towerInfoPanel.SetActive(true);
        towerInfoTitle.text = tower.DisplayName;
        towerInfoDamage.text = "DAMAGE     " + tower.Damage.ToString("0.##");
        towerInfoSpeed.text = "ATTACK SPEED     " + tower.AttackSpeed.ToString("0.##") + " / sec";
        towerInfoRange.text = "RANGE     " + tower.AttackRange.ToString("0.##") + " tiles";
        towerInfoSellText.text = "SELL   +" + tower.SellValue + "G";
        UpdateTowerInfoUpgradeButton();
    }

    public void CloseTowerInfo()
    {
        if (selectedTower != null)
            selectedTower.SetSelectedRangeVisible(false);
        selectedTower = null;
        HideTowerUpgradePreview();
        if (towerInfoPanel != null) towerInfoPanel.SetActive(false);
    }

    private void UpgradeSelectedTower()
    {
        if (!IsLevel2Scene || !(selectedTower is TowerArcher archer) || !archer.CanUpgrade) return;
        if (gameManager == null) gameManager = GameManager.Instance;
        int cost = archer.NextUpgradeCost;
        if (gameManager == null || !gameManager.SpendGold(cost))
        {
            UpdateTowerInfoUpgradeButton();
            return;
        }

        if (!archer.ApplyNextUpgrade())
        {
            gameManager.AddGold(cost);
            return;
        }

        ShowTowerInfo(archer);
    }

    private void UpdateTowerInfoUpgradeButton()
    {
        if (towerInfoUpgradeButton == null) return;
        TowerArcher archer = selectedTower as TowerArcher;
        bool shouldShow = IsLevel2Scene && archer != null && towerInfoPanel != null && towerInfoPanel.activeSelf;
        if (towerInfoUpgradeButton.gameObject.activeSelf != shouldShow)
            towerInfoUpgradeButton.gameObject.SetActive(shouldShow);
        if (!shouldShow)
        {
            HideTowerUpgradePreview();
            return;
        }

        if (!archer.CanUpgrade)
        {
            HideTowerUpgradePreview();
            towerInfoUpgradeText.text = "MAX TIER";
            towerInfoUpgradeButton.interactable = false;
            return;
        }

        int cost = archer.NextUpgradeCost;
        int gold = gameManager != null ? gameManager.Gold : GameManager.Instance != null ? GameManager.Instance.Gold : 0;
        int tier = archer.UpgradeLevel + 1;
        towerInfoUpgradeText.text = "UPGRADE " + (tier == 1 ? "I" : "II") + "\n" + cost + "G";
        towerInfoUpgradeButton.interactable = gold >= cost;
    }

    private void SellSelectedTower()
    {
        if (selectedTower != null && TowerPlacementManager.Instance != null)
        {
            TowerPlacementManager.Instance.SellTower(selectedTower);
        }
    }

    private void CreateTowerInfoPanel()
    {
        Canvas canvas = FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .FirstOrDefault(candidate => candidate != null && candidate.renderMode == RenderMode.ScreenSpaceOverlay);
        if (canvas == null) return;

        towerInfoPanel = new GameObject("TowerInfoPanel", typeof(RectTransform), typeof(Image), typeof(Outline));
        towerInfoPanel.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = towerInfoPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.zero;
        panelRect.pivot = Vector2.zero;
        panelRect.anchoredPosition = new Vector2(16f, 16f);
        panelRect.sizeDelta = new Vector2(264f, 214f);
        Image panelImage = towerInfoPanel.GetComponent<Image>();
        panelImage.color = new Color(0.14f, 0.095f, 0.065f, 0.97f);
        panelImage.raycastTarget = true;
        Outline panelOutline = towerInfoPanel.GetComponent<Outline>();
        panelOutline.effectColor = new Color(0.76f, 0.5f, 0.23f, 1f);
        panelOutline.effectDistance = new Vector2(3f, -3f);

        TextMeshProUGUI template = waveText != null ? waveText : livesText;
        towerInfoTitle = CreateHudText("TowerTitle", towerInfoPanel.transform, template, "Tower", new Vector2(14f, -10f), new Vector2(190f, 28f), 18f, new Color(1f, 0.82f, 0.49f, 1f), TextAlignmentOptions.Left);
        towerInfoDamage = CreateHudText("TowerDamage", towerInfoPanel.transform, template, "DAMAGE", new Vector2(14f, -50f), new Vector2(236f, 24f), 15f, new Color(0.97f, 0.93f, 0.82f, 1f), TextAlignmentOptions.Left);
        towerInfoSpeed = CreateHudText("TowerAttackSpeed", towerInfoPanel.transform, template, "ATTACK SPEED", new Vector2(14f, -79f), new Vector2(236f, 24f), 15f, new Color(0.97f, 0.93f, 0.82f, 1f), TextAlignmentOptions.Left);
        towerInfoRange = CreateHudText("TowerRange", towerInfoPanel.transform, template, "RANGE", new Vector2(14f, -108f), new Vector2(236f, 24f), 15f, new Color(0.97f, 0.93f, 0.82f, 1f), TextAlignmentOptions.Left);

        GameObject closeObject = new GameObject("CloseTowerInfo", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        closeObject.transform.SetParent(towerInfoPanel.transform, false);
        RectTransform closeRect = closeObject.GetComponent<RectTransform>();
        closeRect.anchorMin = Vector2.one;
        closeRect.anchorMax = Vector2.one;
        closeRect.pivot = Vector2.one;
        closeRect.anchoredPosition = new Vector2(-8f, -8f);
        closeRect.sizeDelta = new Vector2(28f, 28f);
        Image closeImage = closeObject.GetComponent<Image>();
        closeImage.color = new Color(0.36f, 0.14f, 0.1f, 1f);
        closeObject.GetComponent<Outline>().effectColor = new Color(0.78f, 0.52f, 0.24f, 1f);
        closeObject.GetComponent<Button>().onClick.AddListener(CloseTowerInfo);
        TextMeshProUGUI closeLabel = CreateHudText("CloseLabel", closeObject.transform, template, "X", Vector2.zero, new Vector2(28f, 28f), 17f, Color.white, TextAlignmentOptions.Center);
        closeLabel.rectTransform.anchorMin = Vector2.zero;
        closeLabel.rectTransform.anchorMax = Vector2.one;
        closeLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        closeLabel.rectTransform.anchoredPosition = Vector2.zero;
        closeLabel.rectTransform.sizeDelta = Vector2.zero;

        if (IsLevel2Scene)
        {
            GameObject upgradeObject = new GameObject("UpgradeTowerButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            upgradeObject.transform.SetParent(towerInfoPanel.transform, false);
            RectTransform upgradeRect = upgradeObject.GetComponent<RectTransform>();
            upgradeRect.anchorMin = Vector2.zero;
            upgradeRect.anchorMax = Vector2.zero;
            upgradeRect.pivot = Vector2.zero;
            upgradeRect.anchoredPosition = new Vector2(14f, 12f);
            upgradeRect.sizeDelta = new Vector2(114f, 42f);
            Image upgradeImage = upgradeObject.GetComponent<Image>();
            upgradeImage.color = new Color(0.18f, 0.34f, 0.1f, 1f);
            upgradeObject.GetComponent<Outline>().effectColor = new Color(0.78f, 0.52f, 0.24f, 1f);
            towerInfoUpgradeButton = upgradeObject.GetComponent<Button>();
            towerInfoUpgradeButton.onClick.AddListener(UpgradeSelectedTower);
            towerInfoUpgradeText = CreateHudText("UpgradeLabel", upgradeObject.transform, template, "UPGRADE I\n20G", Vector2.zero, new Vector2(114f, 42f), 13f, new Color(1f, 0.9f, 0.63f, 1f), TextAlignmentOptions.Center);
            towerInfoUpgradeText.rectTransform.anchorMin = Vector2.zero;
            towerInfoUpgradeText.rectTransform.anchorMax = Vector2.one;
            towerInfoUpgradeText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            towerInfoUpgradeText.rectTransform.anchoredPosition = Vector2.zero;
            towerInfoUpgradeText.rectTransform.sizeDelta = Vector2.zero;

            EventTrigger upgradeHover = upgradeObject.AddComponent<EventTrigger>();
            EventTrigger.Entry pointerEnter = new EventTrigger.Entry();
            pointerEnter.eventID = EventTriggerType.PointerEnter;
            pointerEnter.callback.AddListener(_ => ShowTowerUpgradePreview());
            upgradeHover.triggers.Add(pointerEnter);
            EventTrigger.Entry pointerExit = new EventTrigger.Entry();
            pointerExit.eventID = EventTriggerType.PointerExit;
            pointerExit.callback.AddListener(_ => HideTowerUpgradePreview());
            upgradeHover.triggers.Add(pointerExit);
            towerInfoUpgradeButton.gameObject.SetActive(false);
        }

        GameObject sellObject = new GameObject("SellTowerButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        sellObject.transform.SetParent(towerInfoPanel.transform, false);
        RectTransform sellRect = sellObject.GetComponent<RectTransform>();
        sellRect.anchorMin = Vector2.zero;
        sellRect.anchorMax = Vector2.zero;
        sellRect.pivot = Vector2.zero;
        sellRect.anchoredPosition = new Vector2(IsLevel2Scene ? 136f : 14f, 12f);
        sellRect.sizeDelta = new Vector2(IsLevel2Scene ? 114f : 236f, 42f);
        Image sellImage = sellObject.GetComponent<Image>();
        sellImage.color = new Color(0.35f, 0.15f, 0.09f, 1f);
        sellObject.GetComponent<Outline>().effectColor = new Color(0.78f, 0.52f, 0.24f, 1f);
        sellObject.GetComponent<Button>().onClick.AddListener(SellSelectedTower);
        towerInfoSellText = CreateHudText("SellLabel", sellObject.transform, template, "SELL", Vector2.zero, new Vector2(IsLevel2Scene ? 114f : 236f, 42f), IsLevel2Scene ? 14f : 16f, new Color(1f, 0.88f, 0.68f, 1f), TextAlignmentOptions.Center);
        towerInfoSellText.rectTransform.anchorMin = Vector2.zero;
        towerInfoSellText.rectTransform.anchorMax = Vector2.one;
        towerInfoSellText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        towerInfoSellText.rectTransform.anchoredPosition = Vector2.zero;
        towerInfoSellText.rectTransform.sizeDelta = Vector2.zero;

        towerInfoPanel.SetActive(false);
    }
    private void ShowTowerUpgradePreview()
    {
        TowerArcher archer = selectedTower as TowerArcher;
        if (archer == null || !archer.CanUpgrade || towerInfoPanel == null || !towerInfoPanel.activeSelf)
        {
            HideTowerUpgradePreview();
            return;
        }

        if (towerInfoDamage != null)
        {
            towerInfoDamage.text = "DAMAGE     " + FormatUpgradeStat(archer.Damage) + " → <color=#7BE38C>" + FormatUpgradeStat(archer.NextUpgradeDamage) + "</color>";
        }

        if (towerInfoRange != null)
        {
            towerInfoRange.text = "RANGE     " + FormatUpgradeStat(archer.AttackRange) + " → <color=#7BE38C>" + FormatUpgradeStat(archer.NextUpgradeRange) + "</color> tiles";
        }
    }

    private void HideTowerUpgradePreview()
    {
        if (selectedTower == null)
            return;

        if (towerInfoDamage != null)
            towerInfoDamage.text = "DAMAGE     " + selectedTower.Damage.ToString("0.##");
        if (towerInfoRange != null)
            towerInfoRange.text = "RANGE     " + selectedTower.AttackRange.ToString("0.##") + " tiles";
    }

    private static string FormatUpgradeStat(float value)
    {
        return value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }

    private void CreateSpeedButton()
    {
        Canvas canvas = FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .FirstOrDefault(candidate => candidate != null && candidate.renderMode == RenderMode.ScreenSpaceOverlay);
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("SpeedControlCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
        }

        TextMeshProUGUI template = waveText != null ? waveText : livesText;
        GameObject buttonObject = new GameObject("SpeedButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(canvas.transform, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(1f, 0f);
        buttonRect.anchorMax = new Vector2(1f, 0f);
        buttonRect.pivot = new Vector2(1f, 0f);
        buttonRect.anchoredPosition = new Vector2(-16f, 16f);
        buttonRect.sizeDelta = new Vector2(116f, 50f);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.16f, 0.11f, 0.075f, 0.98f);
        Outline buttonOutline = buttonObject.AddComponent<Outline>();
        buttonOutline.effectColor = new Color(0.78f, 0.52f, 0.24f, 1f);
        buttonOutline.effectDistance = new Vector2(2f, -2f);
        buttonObject.GetComponent<Button>().onClick.AddListener(ToggleGameSpeed);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        speedButtonText = labelObject.GetComponent<TextMeshProUGUI>();
        if (template != null) speedButtonText.font = template.font;
        speedButtonText.fontSize = 18f;
        speedButtonText.alignment = TextAlignmentOptions.Center;
        speedButtonText.color = new Color(1f, 0.82f, 0.45f, 1f);
        speedButtonText.fontStyle = FontStyles.Bold;
        UpdateSpeedButtonLabel();
    }

    private void ToggleGameSpeed()
    {
        if (gameManager != null && (gameManager.IsPaused || gameManager.IsGameOver)) return;
        gameSpeedIndex = (gameSpeedIndex + 1) % GameSpeedMultipliers.Length;
        Time.timeScale = GameSpeedMultipliers[gameSpeedIndex];
        UpdateSpeedButtonLabel();
    }

    public void ResetGameSpeed()
    {
        gameSpeedIndex = 0;
        Time.timeScale = 1f;
        UpdateSpeedButtonLabel();
    }

    private void UpdateSpeedButtonLabel()
    {
        if (speedButtonText != null)
        {
            speedButtonText.text = "SPEED  " + GameSpeedMultipliers[gameSpeedIndex].ToString("0") + "X";
        }
    }

    private void LogCallback(string condition, string stackTrace, LogType type)
    {
        if (!showDebug) return;

        if (type == LogType.Log || type == LogType.Warning)
        {
            string message = "[" + type.ToString().Substring(0, 1) + "] " + condition;

            if (debugMessages.Count >= maxDebugLines)
            {
                debugMessages.RemoveAt(0);
            }

            debugMessages.Add(message);
            UpdateDebugUI();
        }
    }

    private void UpdateDebugUI()
    {
        if (debugText == null || !showDebug) return;

        string output = "";
        foreach (var msg in debugMessages)
        {
            output += msg + "\n";
        }

        debugText.text = output;
    }

    public void SetDebugVisibility(bool visible)
    {
        showDebug = visible;
        if (debugText != null)
        {
            debugText.enabled = visible;
        }
    }
}
