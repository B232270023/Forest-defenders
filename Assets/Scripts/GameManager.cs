using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    [Header("Game State")]
    [SerializeField] private int playerLives = 20;
    [SerializeField] private int gold = 20;
    [SerializeField, Min(1)] private int maxEscapedEnemies = 2;
    [SerializeField, HideInInspector] private int escapedEnemyCount;
    [Header("Wave UI")]
    [SerializeField] private TextMeshProUGUI waveText;
    [SerializeField] private TextMeshProUGUI lifeText;
    [SerializeField] private TextMeshProUGUI goldText;
    [Header("References")]
    [SerializeField] private EnemySpawner enemySpawner;
    private readonly Dictionary<Enemy, int> registeredEscapes = new Dictionary<Enemy, int>();
    [Header("Level Settings")]
    [SerializeField] private string levelDisplayName = "Level 1";
    [SerializeField] private AudioClip levelMusicTrack;
    private const string LevelMusicVolumeKey = "ForestDefendersLevelMusicVolume";
    private AudioSource levelMusicSource;
    private GameObject pauseSettingsControls;
    private Slider levelMusicSlider;
    private TextMeshProUGUI levelMusicValueLabel;
    private bool isPaused;
    private GameObject pauseOverlay;
    private RectTransform pauseSafeAreaRect;
    private RectTransform pauseCardRect;
    private RectTransform pauseMenuButtonRect;
    private RectTransform[] pauseButtonRects;
    private TextMeshProUGUI pauseTitleText;
    private TextMeshProUGUI pauseSubtitleText;
    private TextMeshProUGUI[] pauseButtonLabels;
    private RectTransform pauseWoodHeaderRect;
    private RectTransform pauseTopRuleRect;
    private RectTransform pauseBottomRuleRect;
    private Canvas pauseCanvas;
    private Button pauseMenuButton;
    private Rect lastPauseSafeArea;
    private int lastPauseScreenWidth;
    private int lastPauseScreenHeight;
    private float lastPauseScaleFactor;
    private bool hasPauseLayout;
    private bool isGameOver;
    private bool gameOverVictory;
    private bool sceneInitialized;
    private int startingPlayerLives;
    private int startingGold;
    private GameObject gameOverPanel;
    private RectTransform safeAreaRect;
    private RectTransform defeatCardRect;
    private Rect lastSafeArea;
    private int lastScreenWidth;
    private int lastScreenHeight;
    public bool IsGameOver => isGameOver;
    public bool IsPaused => isPaused;
    public string LevelDisplayName => string.IsNullOrWhiteSpace(levelDisplayName) ? "Level 1" : levelDisplayName;
    public bool IsDefeated => isGameOver && escapedEnemyCount >= maxEscapedEnemies;
    public int PlayerLives => playerLives;
    public int Gold => gold;
    public int EscapedEnemyCount => escapedEnemyCount;
    public int MaxEscapedEnemies => maxEscapedEnemies;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateGameManager()
    {
        if (Instance != null || FindAnyObjectByType<GameManager>() != null)
            return;
        if (FindAnyObjectByType<EnemySpawner>() != null)
            new GameObject("GameManager").AddComponent<GameManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        maxEscapedEnemies = Mathf.Max(1, maxEscapedEnemies);
        startingPlayerLives = Mathf.Max(0, playerLives);
        startingGold = Mathf.Max(0, gold);
        ResetLevelState();
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        InitializeSceneReferences();
        StartLevelMusic();
    }

    private void Update()
    {
        if (gameOverPanel != null)
            UpdateDefeatLayout();
        if (pauseOverlay != null)
            UpdatePauseLayout();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (enemySpawner != null)
            enemySpawner.OnWaveStarted -= HandleWaveStarted;
        if (Instance == this)
            Instance = null;
    }

    private void ResetLevelState()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        isPaused = false;
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
        if (pauseMenuButton != null) pauseMenuButton.gameObject.SetActive(true);
        if (UIManager.Instance != null) UIManager.Instance.ResetGameSpeed();
        escapedEnemyCount = 0;
        registeredEscapes.Clear();
        playerLives = startingPlayerLives;
        gold = startingGold;
        isGameOver = false;
        gameOverVictory = false;
    }

    private void InitializeSceneReferences()
    {
        if (enemySpawner == null)
            enemySpawner = FindAnyObjectByType<EnemySpawner>();
        if (enemySpawner != null)
        {
            enemySpawner.OnWaveStarted -= HandleWaveStarted;
            enemySpawner.OnWaveStarted += HandleWaveStarted;
        }
        CreateRuntimeUI();
        CreatePauseMenuUI();
        UpdateHUD();
        sceneInitialized = true;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (sceneInitialized)
            ResetLevelState();
        enemySpawner = null;
        waveText = null;
        lifeText = null;
        goldText = null;
        gameOverPanel = null;
        pauseOverlay = null;
        pauseMenuButton = null;
        pauseCanvas = null;
        pauseSafeAreaRect = null;
        pauseCardRect = null;
        pauseMenuButtonRect = null;
        pauseButtonRects = null;
        pauseButtonLabels = null;
        safeAreaRect = null;
        defeatCardRect = null;
        InitializeSceneReferences();
    }

    private void HandleWaveStarted(int waveNumber) { UpdateHUD(); }

    public bool RegisterEnemyReachedEnd(Enemy escapedEnemy)
    {
        if (isGameOver || escapedEnemy == null)
            return false;
        int spawnVersion = escapedEnemy.SpawnVersion;
        if (registeredEscapes.TryGetValue(escapedEnemy, out int previousVersion) && previousVersion == spawnVersion)
            return false;
        registeredEscapes[escapedEnemy] = spawnVersion;
        escapedEnemyCount++;
        playerLives = Mathf.Max(0, playerLives - 1);
        UpdateHUD();
        if (escapedEnemyCount >= maxEscapedEnemies)
            TriggerDefeat();
        return true;
    }

    public void AddGold(int amount)
    {
        if (isGameOver || amount <= 0) return;
        gold += amount;
        UpdateHUD();
    }

    public bool SpendGold(int amount)
    {
        if (isGameOver || amount < 0 || gold < amount) return false;
        gold -= amount;
        UpdateHUD();
        return true;
    }

    public void UpdateHUD()
    {
        if (waveText != null)
        {
            int currentWave = enemySpawner != null ? enemySpawner.GetCurrentWaveIndex() : 1;
            int totalWaves = enemySpawner != null ? enemySpawner.TotalWaves : 5;
            waveText.text = "Wave: " + currentWave + "/" + totalWaves;
        }
        if (lifeText != null) lifeText.text = "Lives: " + playerLives;
        if (goldText != null) goldText.text = "Gold: " + gold;
    }

    public void RegisterVictory()
    {
        if (isGameOver) return;
        TriggerGameOver(true);
    }

    private void TriggerDefeat()
    {
        if (isGameOver) return;
        isGameOver = true;
        ClosePauseForGameOver();
        if (enemySpawner != null) enemySpawner.StopForDefeat();
        if (CombatObjectPool.Instance != null)
        {
            CombatObjectPool.Instance.ReleaseAllActiveArrows();
            CombatObjectPool.Instance.ReleaseAllActiveDamageNumbers();
        }
        DisableGameplayButtons();
        StopTowerPresentation();
        Time.timeScale = 0f;
        ShowGameOverUI(false);
        Debug.Log(LevelDisplayName + " defeat: " + escapedEnemyCount + " enemies reached the base.");
    }

    private void TriggerGameOver(bool victory)
    {
        if (isGameOver) return;
        isGameOver = true;
        gameOverVictory = victory;
        if (victory)
        {
            LevelDefinition currentLevel = FindCurrentLevelDefinition();
            if (currentLevel != null)
            {
                LevelUnlockProgress.SetCompleted(currentLevel.LevelNumber);
                Debug.Log(currentLevel.DisplayName + " completed; next level progress updated.");
            }
            else
            {
                Debug.LogWarning("Victory could not be linked to a LevelDefinition for scene: " + SceneManager.GetActiveScene().name);
            }
        }
        ClosePauseForGameOver();
        if (!victory && enemySpawner != null) enemySpawner.StopForDefeat();
        if (!victory && CombatObjectPool.Instance != null)
        {
            CombatObjectPool.Instance.ReleaseAllActiveArrows();
            CombatObjectPool.Instance.ReleaseAllActiveDamageNumbers();
        }
        DisableGameplayButtons();
        StopTowerPresentation();
        Time.timeScale = 0f;
        ShowGameOverUI(victory);
    }

    private static void StopTowerPresentation()
    {
        TowerArcher[] towers = FindObjectsByType<TowerArcher>();
        for (int i = 0; i < towers.Length; i++)
        {
            if (towers[i] == null) continue;
            Animator animator = towers[i].GetComponent<Animator>();
            if (animator != null) animator.speed = 0f;
            AudioSource source = towers[i].GetComponent<AudioSource>();
            if (source != null) source.Stop();
        }
    }

    private static void DisableGameplayButtons()
    {
        Button[] buttons = FindObjectsByType<Button>();
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] != null) buttons[i].interactable = false;
    }

    private void CreateRuntimeUI()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
    }

    private void CreatePauseMenuUI()
    {
        if (pauseOverlay != null)
            return;

        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
            return;

        pauseCanvas = canvas;
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) canvas.sortingOrder = Mathf.Max(canvas.sortingOrder, 101);
        TextMeshProUGUI template = FindAnyObjectByType<TextMeshProUGUI>();

        GameObject menuButtonObject = new GameObject("PauseMenuButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        menuButtonObject.transform.SetParent(canvas.transform, false);
        pauseMenuButtonRect = menuButtonObject.GetComponent<RectTransform>();
        pauseMenuButtonRect.anchorMin = pauseMenuButtonRect.anchorMax = Vector2.one;
        pauseMenuButtonRect.pivot = Vector2.one;

        Image menuButtonImage = menuButtonObject.GetComponent<Image>();
        menuButtonImage.color = new Color(0.16f, 0.11f, 0.075f, 0.98f);
        menuButtonImage.raycastTarget = true;
        Outline menuButtonOutline = menuButtonObject.GetComponent<Outline>();
        menuButtonOutline.effectColor = new Color(0.78f, 0.52f, 0.24f, 1f);
        menuButtonOutline.effectDistance = new Vector2(2f, -2f);

        pauseMenuButton = menuButtonObject.GetComponent<Button>();
        pauseMenuButton.targetGraphic = menuButtonImage;
        pauseMenuButton.transition = Selectable.Transition.ColorTint;
        ColorBlock menuColors = pauseMenuButton.colors;
        menuColors.normalColor = Color.white;
        menuColors.highlightedColor = new Color(1f, 0.86f, 0.62f, 1f);
        menuColors.pressedColor = new Color(0.78f, 0.58f, 0.34f, 1f);
        menuColors.selectedColor = menuColors.highlightedColor;
        menuColors.fadeDuration = 0.08f;
        pauseMenuButton.colors = menuColors;
        pauseMenuButton.onClick.AddListener(PauseGame);

        TextMeshProUGUI menuLabel = CreateText("Label", menuButtonObject.transform, template, 18f);
        menuLabel.rectTransform.anchorMin = Vector2.zero;
        menuLabel.rectTransform.anchorMax = Vector2.one;
        menuLabel.rectTransform.offsetMin = menuLabel.rectTransform.offsetMax = Vector2.zero;
        menuLabel.text = "MENU";
        menuLabel.alignment = TextAlignmentOptions.Center;
        menuLabel.fontStyle = FontStyles.Bold;
        menuLabel.color = new Color(1f, 0.82f, 0.45f, 1f);
        menuLabel.raycastTarget = false;
        menuLabel.enableWordWrapping = false;

        pauseOverlay = new GameObject("PauseOverlay", typeof(RectTransform), typeof(Image));
        pauseOverlay.transform.SetParent(canvas.transform, false);
        pauseOverlay.transform.SetAsLastSibling();
        RectTransform overlayRect = pauseOverlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = overlayRect.offsetMax = Vector2.zero;
        Image overlayImage = pauseOverlay.GetComponent<Image>();
        overlayImage.color = new Color32(6, 9, 15, 188);
        overlayImage.raycastTarget = true;

        GameObject safeRoot = new GameObject("PauseSafeAreaContent", typeof(RectTransform));
        safeRoot.transform.SetParent(pauseOverlay.transform, false);
        pauseSafeAreaRect = safeRoot.GetComponent<RectTransform>();
        pauseSafeAreaRect.anchorMin = Vector2.zero;
        pauseSafeAreaRect.anchorMax = Vector2.one;
        pauseSafeAreaRect.offsetMin = pauseSafeAreaRect.offsetMax = Vector2.zero;

        GameObject card = new GameObject("PauseCard", typeof(RectTransform), typeof(Image), typeof(Outline));
        card.transform.SetParent(safeRoot.transform, false);
        pauseCardRect = card.GetComponent<RectTransform>();
        pauseCardRect.anchorMin = pauseCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        pauseCardRect.pivot = new Vector2(0.5f, 0.5f);

        Image cardImage = card.GetComponent<Image>();
        cardImage.color = new Color32(42, 29, 20, 255);
        cardImage.raycastTarget = true;
        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color32(193, 139, 62, 255);
        cardOutline.effectDistance = new Vector2(4f, -4f);

        GameObject inset = new GameObject("DarkMetalInset", typeof(RectTransform), typeof(Image), typeof(Outline));
        inset.transform.SetParent(card.transform, false);
        RectTransform insetRect = inset.GetComponent<RectTransform>();
        insetRect.anchorMin = Vector2.zero;
        insetRect.anchorMax = Vector2.one;
        insetRect.offsetMin = new Vector2(8f, 8f);
        insetRect.offsetMax = new Vector2(-8f, -8f);
        Image insetImage = inset.GetComponent<Image>();
        insetImage.color = new Color32(24, 22, 19, 255);
        insetImage.raycastTarget = false;
        Outline insetOutline = inset.GetComponent<Outline>();
        insetOutline.effectColor = new Color32(91, 65, 38, 255);
        insetOutline.effectDistance = new Vector2(1f, -1f);

        CreateAccent(card.transform, "PauseWoodHeader", new Vector2(0f, 0.91f), new Vector2(0.88f, 0.022f), new Color32(114, 69, 34, 255));
        CreateAccent(card.transform, "PauseTopGoldRule", new Vector2(0f, 0.86f), new Vector2(0.78f, 0.006f), new Color32(193, 139, 62, 255));
        CreateAccent(card.transform, "PauseBottomGoldRule", new Vector2(0f, 0.09f), new Vector2(0.78f, 0.006f), new Color32(116, 78, 42, 255));
        pauseWoodHeaderRect = card.transform.Find("PauseWoodHeader").GetComponent<RectTransform>();
        pauseTopRuleRect = card.transform.Find("PauseTopGoldRule").GetComponent<RectTransform>();
        pauseBottomRuleRect = card.transform.Find("PauseBottomGoldRule").GetComponent<RectTransform>();

        pauseTitleText = CreateText("PauseTitle", card.transform, template, 36f);
        SetHorizontalTextLayout(pauseTitleText, 0.78f, 54f);
        pauseTitleText.text = "GAME PAUSED";
        pauseTitleText.alignment = TextAlignmentOptions.Center;
        pauseTitleText.fontStyle = FontStyles.Bold;
        pauseTitleText.color = new Color32(238, 204, 143, 255);
        pauseTitleText.outlineColor = new Color32(24, 14, 8, 255);
        pauseTitleText.outlineWidth = 0.15f;
        pauseTitleText.raycastTarget = false;

        pauseSubtitleText = CreateText("PauseLevelLabel", card.transform, template, 20f);
        SetHorizontalTextLayout(pauseSubtitleText, 0.67f, 32f);
        pauseSubtitleText.text = levelDisplayName;
        pauseSubtitleText.alignment = TextAlignmentOptions.Center;
        pauseSubtitleText.fontStyle = FontStyles.Bold;
        pauseSubtitleText.color = new Color32(213, 174, 111, 255);
        pauseSubtitleText.raycastTarget = false;

        bool hasMusicSettings = levelMusicTrack != null;
        int buttonCount = hasMusicSettings ? 5 : 3;
        pauseButtonRects = new RectTransform[buttonCount];
        pauseButtonLabels = new TextMeshProUGUI[buttonCount];
        Button resumeButton = CreatePauseActionButton("ResumeButton", "RESUME", 0, hasMusicSettings ? .56f : .57f, 22f, template, true);
        Button restartButton = CreatePauseActionButton("PauseRestartButton", "RESTART", 1, hasMusicSettings ? .43f : .38f, 22f, template, true);
        Button mainScreenButton = CreatePauseActionButton("MainScreenButton", "MAIN SCREEN", 2, hasMusicSettings ? .17f : .19f, 17f, template, true);
        resumeButton.onClick.AddListener(ResumeGame);
        restartButton.onClick.AddListener(RestartGame);
        mainScreenButton.onClick.AddListener(ReturnToMainMenu);
        if (hasMusicSettings)
        {
            Button settingsButton = CreatePauseActionButton("PauseSettingsButton", "SETTINGS", 3, .30f, 22f, template, true);
            Button backButton = CreatePauseActionButton("PauseSettingsBackButton", "BACK", 4, .24f, 22f, template, true);
            CreateMusicSettingsUI(template);
            settingsButton.onClick.AddListener(() => ShowPauseSettings(true));
            backButton.onClick.AddListener(() => ShowPauseSettings(false));
            ShowPauseSettings(false);
        }

        pauseOverlay.SetActive(false);
        UpdatePauseLayout();
    }

    private Button CreatePauseActionButton(string objectName, string labelText, int slot, float y, float fontSize, TextMeshProUGUI template, bool interactable)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        buttonObject.transform.SetParent(pauseCardRect, false);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.16f, y);
        buttonRect.anchorMax = new Vector2(0.84f, y);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(0f, 64f);
        pauseButtonRects[slot] = buttonRect;

        Image image = buttonObject.GetComponent<Image>();
        image.color = interactable ? new Color32(49, 111, 52, 255) : new Color32(69, 57, 43, 255);
        image.raycastTarget = true;
        Outline outline = buttonObject.GetComponent<Outline>();
        outline.effectColor = interactable ? new Color32(222, 170, 79, 255) : new Color32(125, 99, 63, 255);
        outline.effectDistance = new Vector2(3f, -3f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.interactable = interactable;
        ColorBlock colors = button.colors;
        colors.normalColor = interactable ? new Color32(66, 132, 58, 255) : new Color32(74, 66, 55, 255);
        colors.highlightedColor = new Color32(91, 164, 71, 255);
        colors.pressedColor = new Color32(43, 91, 43, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color32(68, 61, 51, 255);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        TextMeshProUGUI label = CreateText(objectName + "Label", buttonObject.transform, template, fontSize);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.text = labelText;
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.color = interactable ? new Color32(255, 244, 225, 255) : new Color32(190, 177, 152, 255);
        label.raycastTarget = false;
        label.enableWordWrapping = true;
        pauseButtonLabels[slot] = label;
        return button;
    }

    internal void PlayEncounterMusicAccent(AudioClip accent)
    {
        if (accent != null && levelMusicSource != null)
            levelMusicSource.PlayOneShot(accent, .8f);
    }

    private void StartLevelMusic()
    {
        if (levelMusicTrack == null) return;
        levelMusicSource = gameObject.AddComponent<AudioSource>();
        levelMusicSource.clip = levelMusicTrack;
        levelMusicSource.playOnAwake = false;
        levelMusicSource.loop = true;
        levelMusicSource.spatialBlend = 0f;
        levelMusicSource.ignoreListenerPause = true;
        ApplyLevelMusicVolume(GetLevelMusicVolume());
        levelMusicSource.Play();
    }

    private static float GetLevelMusicVolume() =>
        Mathf.Clamp01(PlayerPrefs.GetFloat(LevelMusicVolumeKey, 0.75f));

    private void ApplyLevelMusicVolume(float value)
    {
        value = Mathf.Clamp01(value);
        if (levelMusicSource != null) levelMusicSource.volume = value * 0.48f;
        if (levelMusicValueLabel != null) levelMusicValueLabel.text = "MUSIC VOLUME  " + Mathf.RoundToInt(value * 100f) + "%";
    }

    private void CreateMusicSettingsUI(TextMeshProUGUI template)
    {
        pauseSettingsControls = new GameObject("MusicSettings", typeof(RectTransform));
        pauseSettingsControls.transform.SetParent(pauseCardRect, false);
        var root = (RectTransform)pauseSettingsControls.transform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        levelMusicValueLabel = CreateText("MusicVolumeLabel", root, template, 22f);
        SetHorizontalTextLayout(levelMusicValueLabel, .61f, 40f);
        levelMusicValueLabel.alignment = TextAlignmentOptions.Center;
        levelMusicValueLabel.color = new Color32(229, 192, 132, 255);
        levelMusicValueLabel.raycastTarget = false;

        var sliderObject = new GameObject("MusicVolumeSlider", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(root, false);
        var sliderRect = (RectTransform)sliderObject.transform;
        sliderRect.anchorMin = new Vector2(.18f, .43f);
        sliderRect.anchorMax = new Vector2(.82f, .52f);
        sliderRect.offsetMin = sliderRect.offsetMax = Vector2.zero;

        var track = CreateMusicSliderImage("Track", sliderRect, new Color32(75, 55, 38, 255));
        track.rectTransform.anchorMin = new Vector2(0f, .32f);
        track.rectTransform.anchorMax = new Vector2(1f, .68f);
        track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;
        var fill = CreateMusicSliderImage("Fill", track.rectTransform, new Color32(118, 164, 84, 255));
        var handleArea = CreateMusicSliderImage("Handle Area", sliderRect, Color.clear);
        handleArea.raycastTarget = false;
        handleArea.rectTransform.anchorMin = Vector2.zero;
        handleArea.rectTransform.anchorMax = Vector2.one;
        handleArea.rectTransform.offsetMin = new Vector2(10f, 0);
        handleArea.rectTransform.offsetMax = new Vector2(-10f, 0);
        var handle = CreateMusicSliderImage("Handle", handleArea.rectTransform, new Color32(242, 192, 104, 255));
        handle.rectTransform.anchorMin = new Vector2(.5f, .12f);
        handle.rectTransform.anchorMax = new Vector2(.5f, .88f);
        handle.rectTransform.sizeDelta = new Vector2(20f, 0f);

        levelMusicSlider = sliderObject.GetComponent<Slider>();
        levelMusicSlider.direction = Slider.Direction.LeftToRight;
        levelMusicSlider.fillRect = fill.rectTransform;
        levelMusicSlider.handleRect = handle.rectTransform;
        levelMusicSlider.targetGraphic = handle;
        levelMusicSlider.minValue = 0;
        levelMusicSlider.maxValue = 1;
        levelMusicSlider.SetValueWithoutNotify(GetLevelMusicVolume());
        levelMusicSlider.onValueChanged.AddListener(value =>
        {
            ApplyLevelMusicVolume(value);
            PlayerPrefs.SetFloat(LevelMusicVolumeKey, value);
        });
        ApplyLevelMusicVolume(levelMusicSlider.value);
    }

    private static Image CreateMusicSliderImage(string name, Transform parent, Color color)
    {
        var child = new GameObject(name, typeof(RectTransform), typeof(Image));
        child.transform.SetParent(parent, false);
        var image = child.GetComponent<Image>();
        image.color = color;
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return image;
    }

    private void ShowPauseSettings(bool visible)
    {
        if (pauseSettingsControls == null) return;
        pauseSettingsControls.SetActive(visible);
        for (int i = 0; i < pauseButtonRects.Length; i++)
            pauseButtonRects[i].gameObject.SetActive(i == 4 ? visible : !visible);
        pauseTitleText.text = visible ? "SETTINGS" : "GAME PAUSED";
        pauseSubtitleText.gameObject.SetActive(!visible);
        if (visible)
        {
            levelMusicSlider.SetValueWithoutNotify(GetLevelMusicVolume());
            ApplyLevelMusicVolume(levelMusicSlider.value);
        }
        else
        {
            PlayerPrefs.Save();
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void PauseGame()
    {
        if (isGameOver || isPaused)
            return;
        if (pauseOverlay == null)
            CreatePauseMenuUI();
        if (pauseOverlay == null)
            return;

        isPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (pauseMenuButton != null)
            pauseMenuButton.gameObject.SetActive(false);
        ShowPauseSettings(false);
        pauseOverlay.SetActive(true);
        pauseOverlay.transform.SetAsLastSibling();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        UpdatePauseLayout();
    }

    private void ClosePauseForGameOver()
    {
        isPaused = false;
        AudioListener.pause = false;
        if (pauseOverlay != null)
            pauseOverlay.SetActive(false);
        if (pauseMenuButton != null)
            pauseMenuButton.gameObject.SetActive(false);
    }

    public void ResumeGame()
    {
        if (isGameOver || !isPaused)
            return;

        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (pauseOverlay != null)
            pauseOverlay.SetActive(false);
        if (pauseMenuButton != null)
            pauseMenuButton.gameObject.SetActive(true);
        if (UIManager.Instance != null)
            UIManager.Instance.ResetGameSpeed();
    }

    private void UpdatePauseLayout()
    {
        if (pauseSafeAreaRect == null || pauseCardRect == null || pauseCanvas == null || Screen.width <= 0 || Screen.height <= 0)
            return;

        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f)
            safe = new Rect(0f, 0f, Screen.width, Screen.height);
        float scale = Mathf.Max(0.01f, pauseCanvas.scaleFactor);
        if (hasPauseLayout && safe == lastPauseSafeArea && Screen.width == lastPauseScreenWidth &&
            Screen.height == lastPauseScreenHeight && Mathf.Approximately(scale, lastPauseScaleFactor))
            return;

        lastPauseSafeArea = safe;
        lastPauseScreenWidth = Screen.width;
        lastPauseScreenHeight = Screen.height;
        lastPauseScaleFactor = scale;
        hasPauseLayout = true;

        pauseSafeAreaRect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        pauseSafeAreaRect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        pauseSafeAreaRect.offsetMin = pauseSafeAreaRect.offsetMax = Vector2.zero;
        pauseMenuButtonRect.anchorMin = pauseMenuButtonRect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        pauseMenuButtonRect.pivot = Vector2.one;
        pauseMenuButtonRect.sizeDelta = new Vector2(132f / scale, 54f / scale);
        pauseMenuButtonRect.anchoredPosition = new Vector2(-16f / scale, -16f / scale);

        Canvas.ForceUpdateCanvases();
        float safeWidth = pauseSafeAreaRect.rect.width;
        float safeHeight = pauseSafeAreaRect.rect.height;
        pauseCardRect.sizeDelta = new Vector2(Mathf.Min(520f / scale, safeWidth * 0.90f), Mathf.Min(480f / scale, safeHeight * 0.90f));
        float buttonHeight = Mathf.Min(64f / scale, pauseCardRect.sizeDelta.y * (pauseSettingsControls != null ? .10f : .145f));
        for (int i = 0; i < pauseButtonRects.Length; i++)
            pauseButtonRects[i].sizeDelta = new Vector2(0f, buttonHeight);

        pauseTitleText.fontSize = 36f / scale;
        pauseTitleText.fontSizeMin = 27f / scale;
        pauseTitleText.fontSizeMax = 36f / scale;
        pauseSubtitleText.fontSize = 20f / scale;
        pauseSubtitleText.fontSizeMin = 15f / scale;
        pauseSubtitleText.fontSizeMax = 20f / scale;
        for (int i = 0; i < pauseButtonLabels.Length; i++)
        {
            float fontSize = (i == 2 ? 17f : 22f) / scale;
            pauseButtonLabels[i].fontSize = fontSize;
            pauseButtonLabels[i].fontSizeMin = fontSize * 0.72f;
            pauseButtonLabels[i].fontSizeMax = fontSize;
        }

        if (levelMusicValueLabel != null)
        {
            levelMusicValueLabel.fontSizeMin = 14f / scale;
            levelMusicValueLabel.fontSizeMax = 22f / scale;
        }

        TextMeshProUGUI menuLabel = pauseMenuButton.GetComponentInChildren<TextMeshProUGUI>();
        if (menuLabel != null)
        {
            menuLabel.fontSize = 18f / scale;
            menuLabel.fontSizeMin = 13f / scale;
            menuLabel.fontSizeMax = 18f / scale;
        }
        pauseWoodHeaderRect.sizeDelta = new Vector2(0f, 8f / scale);
        pauseTopRuleRect.sizeDelta = new Vector2(0f, 2f / scale);
        pauseBottomRuleRect.sizeDelta = new Vector2(0f, 2f / scale);
    }

    private void ShowGameOverUI(bool victory)
    {
        if (gameOverPanel != null) return;
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        TextMeshProUGUI template = FindAnyObjectByType<TextMeshProUGUI>();
        gameOverPanel = new GameObject(victory ? "VictoryOverlay" : "DefeatOverlay", typeof(RectTransform), typeof(Image));
        gameOverPanel.transform.SetParent(canvas.transform, false);
        gameOverPanel.transform.SetAsLastSibling();
        Image backdrop = gameOverPanel.GetComponent<Image>();
        backdrop.color = new Color32(6, 9, 15, 200);
        backdrop.raycastTarget = true;
        RectTransform rootRect = gameOverPanel.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;

        GameObject safeRoot = new GameObject("SafeAreaContent", typeof(RectTransform));
        safeRoot.transform.SetParent(gameOverPanel.transform, false);
        safeAreaRect = safeRoot.GetComponent<RectTransform>();
        safeAreaRect.anchorMin = Vector2.zero;
        safeAreaRect.anchorMax = Vector2.one;
        safeAreaRect.offsetMin = safeAreaRect.offsetMax = Vector2.zero;

        GameObject card = new GameObject("FantasyDefeatCard", typeof(RectTransform), typeof(Image), typeof(Outline));
        card.transform.SetParent(safeRoot.transform, false);
        defeatCardRect = card.GetComponent<RectTransform>();
        defeatCardRect.anchorMin = defeatCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        defeatCardRect.pivot = new Vector2(0.5f, 0.5f);
        defeatCardRect.sizeDelta = new Vector2(520f, victory ? 440f : 360f);
        card.GetComponent<Image>().color = new Color32(42, 29, 20, 255);
        card.GetComponent<Image>().raycastTarget = true;
        Outline frameOutline = card.GetComponent<Outline>();
        frameOutline.effectColor = new Color32(193, 139, 62, 255);
        frameOutline.effectDistance = new Vector2(4f, -4f);

        GameObject inner = new GameObject("DarkMetalInset", typeof(RectTransform), typeof(Image), typeof(Outline));
        inner.transform.SetParent(card.transform, false);
        RectTransform insetRect = inner.GetComponent<RectTransform>();
        insetRect.anchorMin = Vector2.zero;
        insetRect.anchorMax = Vector2.one;
        insetRect.offsetMin = new Vector2(8f, 8f);
        insetRect.offsetMax = new Vector2(-8f, -8f);
        inner.GetComponent<Image>().color = new Color32(24, 22, 19, 255);
        inner.GetComponent<Image>().raycastTarget = true;
        Outline insetOutline = inner.GetComponent<Outline>();
        insetOutline.effectColor = new Color32(91, 65, 38, 255);
        insetOutline.effectDistance = new Vector2(1f, -1f);

        CreateAccent(card.transform, "TopWoodHeader", new Vector2(0f, 0.86f), new Vector2(0.88f, 0.025f), new Color32(114, 69, 34, 255));
        CreateAccent(card.transform, "TopGoldRule", new Vector2(0f, 0.79f), new Vector2(0.78f, 0.006f), new Color32(193, 139, 62, 255));
        CreateAccent(card.transform, "BottomGoldRule", new Vector2(0f, victory ? 0.17f : 0.11f), new Vector2(0.78f, 0.006f), new Color32(116, 78, 42, 255));

        LevelDefinition currentLevel = FindCurrentLevelDefinition();
        TextMeshProUGUI eyebrow = CreateText("LevelLabel", card.transform, template, 16f);
        SetHorizontalTextLayout(eyebrow, 0.91f, 28f);
        eyebrow.text = currentLevel != null
            ? "LEVEL " + currentLevel.LevelNumber.ToString("00") + "  -  " + currentLevel.DisplayName.ToUpperInvariant()
            : LevelDisplayName.ToUpperInvariant();
        eyebrow.alignment = TextAlignmentOptions.Center;
        eyebrow.color = new Color32(213, 174, 111, 255);
        eyebrow.fontStyle = FontStyles.Bold;
        eyebrow.raycastTarget = false;

        TextMeshProUGUI title = CreateText("Title", card.transform, template, 56f);
        SetHorizontalTextLayout(title, victory ? 0.71f : 0.68f, 82f);
        title.text = victory ? "VICTORY!" : "YOU LOST";
        title.alignment = TextAlignmentOptions.Center;
        title.color = victory ? new Color32(226, 190, 102, 255) : new Color32(226, 76, 64, 255);
        title.fontStyle = FontStyles.Bold;
        title.outlineColor = new Color32(29, 12, 10, 255);
        title.outlineWidth = 0.18f;
        title.raycastTarget = false;

        TextMeshProUGUI message = CreateText("Message", card.transform, template, 25f);
        SetHorizontalTextLayout(message, victory ? 0.52f : 0.48f, 60f);
        if (victory)
            message.text = "You held the forest through every wave.";
        else
            message.text = escapedEnemyCount + (escapedEnemyCount == 1 ? " enemy reached your base." : " enemies reached your base.");
        message.alignment = TextAlignmentOptions.Center;
        message.color = new Color32(245, 232, 206, 255);
        message.raycastTarget = false;

        if (victory)
        {
            LevelDefinition nextLevel = FindNextPlayableLevel();
            CreateResultButton(card.transform, "NextLevelButton", nextLevel != null ? "NEXT LEVEL" : "COMING SOON", 0.41f, 46f, template, new Color32(49, 111, 52, 255), LoadNextLevel, nextLevel != null);
            CreateResultButton(card.transform, "RestartButton", "RESTART", 0.26f, 46f, template, new Color32(121, 83, 43, 255), RestartGame, true);
            CreateResultButton(card.transform, "MainMenuButton", "MAIN MENU", 0.11f, 46f, template, new Color32(73, 48, 32, 255), ReturnToMainMenu, true);
        }
        else
        {
            CreateResultButton(card.transform, "RestartButton", "RESTART", 0.25f, 66f, template, new Color32(49, 111, 52, 255), RestartGame, true);
        }

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        UpdateDefeatLayout();
    }

    private LevelDefinition FindCurrentLevelDefinition()
    {
        string activeSceneName = SceneManager.GetActiveScene().name;
        LevelDefinition[] definitions = Resources.LoadAll<LevelDefinition>("Levels");
        for (int i = 0; i < definitions.Length; i++)
        {
            if (definitions[i] != null && definitions[i].SceneName == activeSceneName)
                return definitions[i];
        }
        return null;
    }

    private LevelDefinition FindNextPlayableLevel()
    {
        LevelDefinition currentLevel = FindCurrentLevelDefinition();
        if (currentLevel == null) return null;
        int nextNumber = currentLevel.LevelNumber + 1;
        LevelDefinition[] definitions = Resources.LoadAll<LevelDefinition>("Levels");
        for (int i = 0; i < definitions.Length; i++)
        {
            LevelDefinition level = definitions[i];
            if (level != null && level.LevelNumber == nextNumber && level.AvailableForLaunch &&
                !string.IsNullOrWhiteSpace(level.SceneName) && LevelUnlockProgress.IsUnlocked(level))
                return level;
        }
        return null;
    }

    private void LoadNextLevel()
    {
        if (!isGameOver || !gameOverVictory) return;
        LevelDefinition nextLevel = FindNextPlayableLevel();
        if (nextLevel == null) return;
        if (!Application.CanStreamedLevelBeLoaded(nextLevel.SceneName))
        {
            Debug.LogError("Next level is not enabled in Build Settings: " + nextLevel.SceneName);
            return;
        }
        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (UIManager.Instance != null) UIManager.Instance.ResetGameSpeed();
        SceneManager.LoadScene(nextLevel.SceneName, LoadSceneMode.Single);
    }

    private Button CreateResultButton(Transform parent, string objectName, string labelText, float anchorY, float height, TextMeshProUGUI template, Color fillColor, UnityEngine.Events.UnityAction callback, bool interactable)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        buttonObject.transform.SetParent(parent, false);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.16f, anchorY);
        buttonRect.anchorMax = new Vector2(0.84f, anchorY);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(0f, height);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = fillColor;
        buttonImage.raycastTarget = true;
        Outline outline = buttonObject.GetComponent<Outline>();
        outline.effectColor = new Color32(222, 170, 79, 255);
        outline.effectDistance = new Vector2(3f, -3f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        button.transition = Selectable.Transition.ColorTint;
        button.interactable = interactable;
        ColorBlock colors = button.colors;
        colors.normalColor = fillColor;
        colors.highlightedColor = Color.Lerp(fillColor, new Color32(255, 239, 204, 255), 0.18f);
        colors.pressedColor = Color.Lerp(fillColor, Color.black, 0.22f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color32(74, 66, 55, 255);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        if (callback != null) button.onClick.AddListener(callback);

        TextMeshProUGUI label = CreateText(objectName + "Label", buttonObject.transform, template, 23f);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        label.text = labelText;
        label.alignment = TextAlignmentOptions.Center;
        label.color = interactable ? new Color32(255, 245, 220, 255) : new Color32(190, 177, 152, 255);
        label.fontStyle = FontStyles.Bold;
        label.raycastTarget = false;
        return button;
    }

    private void UpdateDefeatLayout()
    {
        if (safeAreaRect == null || defeatCardRect == null) return;
        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f)
            safe = new Rect(0f, 0f, Screen.width, Screen.height);
        if (safe != lastSafeArea || Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
        {
            lastSafeArea = safe;
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            safeAreaRect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            safeAreaRect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            safeAreaRect.offsetMin = safeAreaRect.offsetMax = Vector2.zero;
            float desiredHeight = gameOverVictory ? 440f : 360f;
            defeatCardRect.sizeDelta = new Vector2(Mathf.Min(520f, safeAreaRect.rect.width * 0.88f), Mathf.Min(desiredHeight, safeAreaRect.rect.height * 0.82f));
        }
    }

    private static void CreateAccent(Transform parent, string name, Vector2 anchor, Vector2 relativeSize, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.11f, anchor.y);
        rect.anchorMax = new Vector2(0.89f, anchor.y);
        rect.sizeDelta = new Vector2(0f, Mathf.Max(2f, 360f * relativeSize.y));
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, TextMeshProUGUI template, float fontSize)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        if (template != null)
        {
            text.font = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
        }
        text.fontSize = fontSize;
        text.color = Color.white;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Max(12f, fontSize * 0.72f);
        text.fontSizeMax = fontSize;
        text.enableWordWrapping = true;
        return text;
    }

    private static void SetHorizontalTextLayout(TextMeshProUGUI text, float y, float height)
    {
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.08f, y);
        rect.anchorMax = new Vector2(0.92f, y);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, height);
    }

    private static void SetTextLayout(TextMeshProUGUI text, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void ReturnToMainMenu()
    {
        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (UIManager.Instance != null) UIManager.Instance.ResetGameSpeed();
        const string mainMenuSceneName = "MainMenu";
        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError("Main Menu scene is not enabled in Build Settings: " + mainMenuSceneName);
            return;
        }
        SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
    }

    public void RestartGame()
    {
        if (!isGameOver && !isPaused) return;
        isPaused = false;
        AudioListener.pause = false;
        Time.timeScale = 1f;
        ResetLevelState();
        Scene active = SceneManager.GetActiveScene();
        if (active.buildIndex >= 0) SceneManager.LoadScene(active.buildIndex);
        else SceneManager.LoadScene(active.name);
    }
}
