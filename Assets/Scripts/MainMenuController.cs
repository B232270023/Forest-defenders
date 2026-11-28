using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class MainMenuController : MonoBehaviour
{
    private const string levelSelectionSceneName = "LevelSelect";
    [SerializeField] private Canvas menuCanvas;
    [SerializeField] private RectTransform menuSafeAreaRoot;
    [SerializeField] private RectTransform titlePanel;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private RectTransform[] menuButtonRects;
    [SerializeField] private TMP_Text[] menuButtonLabels;
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private GameObject settingsOverlay;
    [SerializeField] private RectTransform settingsSafeAreaRoot;
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField] private TMP_Text settingsTitle;
    [SerializeField] private TMP_Text soundLabel;
    [SerializeField] private TMP_Text volumePercentLabel;
    [SerializeField] private Slider soundVolumeSlider;
    [SerializeField] private Button settingsReturnButton;

    private Rect lastSafeArea;
    private int lastScreenWidth;
    private int lastScreenHeight;
    private float lastCanvasScale;
    private bool hasLayout;

    private void Awake()
    {
        ConfigureLandscapeOrientation();
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (playButton != null) playButton.onClick.AddListener(OpenLevelSelection);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (exitButton != null) exitButton.onClick.AddListener(ExitGame);
        if (settingsReturnButton != null) settingsReturnButton.onClick.AddListener(CloseSettings);
        if (soundVolumeSlider != null) soundVolumeSlider.onValueChanged.AddListener(SetSoundVolume);

        float volume = Mathf.Clamp01(PlayerPrefs.GetFloat("ForestDefendersSoundVolume", 0.8f));
        if (soundVolumeSlider != null) soundVolumeSlider.SetValueWithoutNotify(volume);
        ApplySoundVolume(volume);

        if (settingsOverlay != null) settingsOverlay.SetActive(false);
        RefreshResponsiveLayout(true);
    }

    private void OnDestroy()
    {
        if (playButton != null) playButton.onClick.RemoveListener(OpenLevelSelection);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
        if (exitButton != null) exitButton.onClick.RemoveListener(ExitGame);
        if (settingsReturnButton != null) settingsReturnButton.onClick.RemoveListener(CloseSettings);
        if (soundVolumeSlider != null) soundVolumeSlider.onValueChanged.RemoveListener(SetSoundVolume);
    }

    private void Update()
    {
        RefreshResponsiveLayout(false);
    }

    private static void ConfigureLandscapeOrientation()
    {
        if (!Application.isMobilePlatform)
            return;

        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;
    }

    private void RefreshResponsiveLayout(bool force)
    {
        if (menuSafeAreaRoot == null || settingsSafeAreaRoot == null || menuCanvas == null ||
            Screen.width <= 0 || Screen.height <= 0)
            return;

        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f)
            safe = new Rect(0f, 0f, Screen.width, Screen.height);

        float canvasScale = Mathf.Max(0.01f, menuCanvas.scaleFactor);
        if (!force && hasLayout && safe == lastSafeArea && Screen.width == lastScreenWidth &&
            Screen.height == lastScreenHeight && Mathf.Approximately(canvasScale, lastCanvasScale))
            return;

        lastSafeArea = safe;
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
        lastCanvasScale = canvasScale;
        hasLayout = true;

        Vector2 anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        Vector2 anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        menuSafeAreaRoot.anchorMin = anchorMin;
        menuSafeAreaRoot.anchorMax = anchorMax;
        menuSafeAreaRoot.offsetMin = Vector2.zero;
        menuSafeAreaRoot.offsetMax = Vector2.zero;
        settingsSafeAreaRoot.anchorMin = anchorMin;
        settingsSafeAreaRoot.anchorMax = anchorMax;
        settingsSafeAreaRoot.offsetMin = Vector2.zero;
        settingsSafeAreaRoot.offsetMax = Vector2.zero;

        Canvas.ForceUpdateCanvases();
        float safeWidth = Mathf.Max(1f, menuSafeAreaRoot.rect.width);
        float safeHeight = Mathf.Max(1f, menuSafeAreaRoot.rect.height);

        if (titlePanel != null)
        {
            titlePanel.anchorMin = titlePanel.anchorMax = new Vector2(.5f,.77f);
            titlePanel.sizeDelta = new Vector2(Mathf.Min(930f, safeWidth * .91f), Mathf.Min(158f, safeHeight * .18f));
        }
        if (titleLabel != null)
        {
            titleLabel.fontSize = Mathf.Clamp(safeHeight * .067f, 28f, 72f);
            titleLabel.fontSizeMin = titleLabel.fontSize * .55f;
            titleLabel.fontSizeMax = titleLabel.fontSize;
        }

        for (int i = 0; i < menuButtonRects.Length; i++)
        {
            RectTransform buttonRect = menuButtonRects[i];
            if (buttonRect == null) continue;
            bool primary = i == 0;
            float anchorY = i == 0 ? .532f : i == 1 ? .427f : .332f;
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(.5f, anchorY);
            buttonRect.anchoredPosition = Vector2.zero;
            float width = Mathf.Min(primary ? 520f : 446f, safeWidth * .76f);
            float height = Mathf.Min(primary ? 96f : 76f, safeHeight * .085f);
            buttonRect.sizeDelta = new Vector2(width, height);
            if (i < menuButtonLabels.Length && menuButtonLabels[i] != null)
            {
                float fontSize = Mathf.Clamp(height * .48f, 18f, primary ? 43f : 35f);
                menuButtonLabels[i].fontSize = fontSize;
                menuButtonLabels[i].fontSizeMin = fontSize * .73f;
                menuButtonLabels[i].fontSizeMax = fontSize;
            }
        }

        if (settingsPanel != null)
            settingsPanel.sizeDelta = new Vector2(Mathf.Min(760f, safeWidth * 0.88f), Mathf.Min(460f, safeHeight * 0.84f));
        float settingsFont = Mathf.Clamp(safeHeight * 0.045f, 26f, 48f);
        if (settingsTitle != null) settingsTitle.fontSize = settingsFont;
        if (soundLabel != null) soundLabel.fontSize = Mathf.Clamp(safeHeight * 0.03f, 18f, 32f);
        if (volumePercentLabel != null) volumePercentLabel.fontSize = Mathf.Clamp(safeHeight * 0.026f, 16f, 28f);
    }

    public void OpenLevelSelection()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (!Application.CanStreamedLevelBeLoaded(levelSelectionSceneName))
        {
            Debug.LogError("Level Selection scene is not enabled in Build Settings: " + levelSelectionSceneName);
            return;
        }
        SceneManager.LoadScene(levelSelectionSceneName, LoadSceneMode.Single);
    }

    public void OpenSettings()
    {
        if (settingsOverlay == null) return;
        RefreshResponsiveLayout(true);
        settingsOverlay.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsOverlay != null) settingsOverlay.SetActive(false);
    }

    private void SetSoundVolume(float value)
    {
        value = Mathf.Clamp01(value);
        ApplySoundVolume(value);
        PlayerPrefs.SetFloat("ForestDefendersSoundVolume", value);
        PlayerPrefs.Save();
    }

    private void ApplySoundVolume(float value)
    {
        AudioListener.volume = value;
        if (volumePercentLabel != null)
            volumePercentLabel.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    public void ExitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Application.Quit();
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#endif
    }
}
