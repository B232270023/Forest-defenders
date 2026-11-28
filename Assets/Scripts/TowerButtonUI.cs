using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TowerButtonUI : MonoBehaviour
{
    [Header("Tower Reference")]
    [SerializeField] private TowerData towerData;

    [Header("UI Components")]
    [SerializeField] private UnityEngine.UI.Image iconImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private UnityEngine.UI.Button button;

    private void Awake()
    {
        if (button == null)
        {
            button = GetComponent<UnityEngine.UI.Button>();
        }

        if (button != null)
        {
            button.onClick.AddListener(OnButtonClicked);
        }
    }

    private void Start()
    {
        SetupUI();
    }

    public void Setup(TowerData data)
    {
        towerData = data;
        SetupUI();
    }

    private void SetupUI()
    {
        if (towerData == null) return;

        if (iconImage != null && towerData.TowerIcon != null)
        {
            iconImage.sprite = towerData.TowerIcon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
        }

        if (nameText != null)
        {
            nameText.text = costText == null
                ? towerData.TowerName + "\n<color=#FFD36A>" + towerData.Cost + "G</color>"
                : towerData.TowerName;
            nameText.fontSize = 17f;
            nameText.fontStyle = FontStyles.Bold;
            nameText.color = new Color(0.97f, 0.92f, 0.82f, 1f);
            nameText.alignment = TextAlignmentOptions.Center;
        }

        if (costText != null)
        {
            costText.text = towerData.Cost > 0 ? $"{towerData.Cost}G" : "";
            costText.color = new Color(1f, 0.8f, 0.3f, 1f);
            costText.fontStyle = FontStyles.Bold;
            costText.alignment = TextAlignmentOptions.Center;
        }

        Image cardImage = GetComponent<Image>();
        if (cardImage != null)
        {
            cardImage.color = new Color(0.16f, 0.11f, 0.075f, 0.98f);
            Outline border = GetComponent<Outline>();
            if (border == null) border = gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.78f, 0.52f, 0.24f, 1f);
            border.effectDistance = new Vector2(2f, -2f);
        }

        if (button != null)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.86f, 0.62f, 1f);
            colors.pressedColor = new Color(0.78f, 0.58f, 0.34f, 1f);
            button.colors = colors;
        }
    }
    private void OnButtonClicked()
    {
        if (towerData == null) return;

        if (TowerPlacementManager.Instance != null)
        {
            TowerPlacementManager.Instance.SelectTowerToPlace(towerData);
        }
        else
        {
            Debug.LogWarning("TowerPlacementManager instance not found in scene!");
        }
    }
}
