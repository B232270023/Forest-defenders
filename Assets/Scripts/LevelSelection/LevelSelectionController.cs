using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class LevelSelectionController : MonoBehaviour
{
    [SerializeField] private LevelDefinition[] levelDefinitions;
    [SerializeField] private LevelCardView levelCardPrefab;
    [SerializeField] private RectTransform cardsRoot;
    [SerializeField] private RectTransform safeAreaRoot;
    [SerializeField] private RectTransform headerPanel;
    [SerializeField] private RectTransform backButtonRect;
    [SerializeField] private Button backButton;
    [SerializeField] private Sprite fallbackPreview;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private readonly List<LevelCardView> spawnedCards = new List<LevelCardView>(5);
    private Rect lastSafeArea;
    private int lastWidth;
    private int lastHeight;
    private Vector2 lastRootSize;

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (backButton != null)
            backButton.onClick.AddListener(ReturnToMainMenu);
        BuildCards();
        UpdateLayout(true);
    }

    private void Update()
    {
        UpdateLayout(false);
    }

    private void OnDestroy()
    {
        if (backButton != null)
            backButton.onClick.RemoveListener(ReturnToMainMenu);
    }

    private void BuildCards()
    {
        if (levelCardPrefab == null || cardsRoot == null)
            return;

        foreach (Transform child in cardsRoot)
            Destroy(child.gameObject);
        spawnedCards.Clear();

        LevelDefinition[] source = levelDefinitions;
        if (source == null || !source.Any(level => level != null))
            source = Resources.LoadAll<LevelDefinition>("Levels");
        LevelDefinition[] ordered = source.Where(level => level != null).OrderBy(level => level.LevelNumber).Take(5).ToArray();
        for (int i = 0; i < ordered.Length; i++)
        {
            LevelCardView card = Instantiate(levelCardPrefab, cardsRoot, false);
            card.name = "LevelCard_" + ordered[i].LevelNumber.ToString("00");
            card.Configure(ordered[i], LevelUnlockProgress.IsUnlocked(ordered[i]), fallbackPreview, LaunchLevel);
            spawnedCards.Add(card);
        }
    }

    private void UpdateLayout(bool force)
    {
        if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
            return;

        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f)
            safe = new Rect(0f, 0f, Screen.width, Screen.height);

        Vector2 rootSize = safeAreaRoot.rect.size;
        if (!force && safe == lastSafeArea && Screen.width == lastWidth && Screen.height == lastHeight &&
            (rootSize - lastRootSize).sqrMagnitude < 0.5f)
            return;

        lastSafeArea = safe;
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        lastRootSize = rootSize;

        safeAreaRoot.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        safeAreaRoot.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        safeAreaRoot.offsetMin = Vector2.zero;
        safeAreaRoot.offsetMax = Vector2.zero;
        Canvas.ForceUpdateCanvases();

        float width = Mathf.Max(1f, safeAreaRoot.rect.width);
        float height = Mathf.Max(1f, safeAreaRoot.rect.height);
        float fit = Mathf.Min(width / 1920f, height / 1080f);

        for (int i = 0; i < spawnedCards.Count; i++)
        {
            RectTransform card = spawnedCards[i].transform as RectTransform;
            if (card == null)
                continue;

            int row = i < 3 ? 0 : 1;
            int column = row == 0 ? i : i - 3;
            float x = row == 0 ? (column - 1) * 520f : (column == 0 ? -260f : 260f);
            float y = row == 0 ? 175f : -233f;
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(x * fit, y * fit);
            card.sizeDelta = new Vector2(480f * fit, 390f * fit);
        }

        if (headerPanel != null)
        {
            headerPanel.anchorMin = headerPanel.anchorMax = new Vector2(0.5f, 1f);
            headerPanel.pivot = new Vector2(0.5f, 1f);
            headerPanel.anchoredPosition = new Vector2(0f, -34f * fit);
            headerPanel.sizeDelta = new Vector2(Mathf.Min(880f, width * 0.72f), 116f * fit);
        }

        if (backButtonRect != null)
        {
            backButtonRect.anchorMin = backButtonRect.anchorMax = new Vector2(0f, 0f);
            backButtonRect.pivot = new Vector2(0f, 0f);
            backButtonRect.anchoredPosition = new Vector2(34f * fit, 28f * fit);
            backButtonRect.sizeDelta = new Vector2(245f * fit, 66f * fit);
        }
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError("Main Menu scene is not enabled in Build Settings: " + mainMenuSceneName);
            return;
        }

        SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
    }

    private void LaunchLevel(LevelDefinition level)
    {
        if (level == null || !level.AvailableForLaunch || !LevelUnlockProgress.IsUnlocked(level))
            return;
        if (!Application.CanStreamedLevelBeLoaded(level.SceneName))
        {
            Debug.LogError("Level scene is not enabled in Build Settings: " + level.SceneName);
            return;
        }

        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(level.SceneName, LoadSceneMode.Single);
    }
}
