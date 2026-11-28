using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MainMenuForestAmbience : MonoBehaviour
{
    [SerializeField] private Image waterfall;
    [SerializeField] private Sprite[] waterFrames;
    [SerializeField] private Sprite fireflySprite;

    private readonly Vector2[] homes =
    {
        new Vector2(.076f,.67f), new Vector2(.118f,.76f), new Vector2(.173f,.71f),
        new Vector2(.227f,.81f), new Vector2(.092f,.39f), new Vector2(.166f,.32f),
        new Vector2(.895f,.71f), new Vector2(.930f,.79f), new Vector2(.841f,.77f),
        new Vector2(.890f,.48f), new Vector2(.947f,.52f), new Vector2(.873f,.35f)
    };
    private Image[] fireflies;
    private int displayedFrame = -1;

    private void Awake()
    {
        if (fireflySprite == null) return;
        fireflies = new Image[homes.Length];
        for (int i = 0; i < homes.Length; i++)
        {
            var dot = new GameObject("Forest Firefly", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(transform, false);
            var image = dot.GetComponent<Image>();
            image.sprite = fireflySprite;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = homes[i];
            image.rectTransform.sizeDelta = Vector2.one * (i % 3 == 0 ? 12f : 8f);
            fireflies[i] = image;
        }
    }

    private void Update()
    {
        float time = Time.unscaledTime;
        if (waterfall != null && waterFrames != null && waterFrames.Length > 0)
        {
            int next = Mathf.FloorToInt(time * 8f) % waterFrames.Length;
            if (next != displayedFrame)
            {
                waterfall.sprite = waterFrames[next];
                displayedFrame = next;
            }
        }
        if (fireflies == null) return;
        for (int i = 0; i < fireflies.Length; i++)
        {
            float phase = time * (.68f + i % 4 * .11f) + i * 2.38f;
            var image = fireflies[i];
            image.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(phase)*20f, Mathf.Cos(phase*.76f)*15f);
            float alpha = Mathf.Pow(.5f+.5f*Mathf.Sin(phase*1.14f), 3f) * .64f;
            image.color = i % 4 == 0 ? new Color(.68f,.64f,1f,alpha) : new Color(.45f,.91f,1f,alpha);
        }
    }
}
