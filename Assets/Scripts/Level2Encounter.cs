using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class Level2Encounter : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] runeStones;
    [SerializeField] private Sprite[] runeFlashes;
    [SerializeField] private AudioClip guardianMusicAccent;
    [SerializeField] private float minimumPlanningSeconds = 3.5f;

    private static readonly int RunePulse = Animator.StringToHash("Base Layer.Rune Blue Pulse");
    private static readonly Color32 Cyan = new Color32(106, 224, 255, 255);
    private const float FlashDuration = 1.2f;
    private const float ShardDuration = .65f;

    private float flashAge = FlashDuration;
    private float shardAge = ShardDuration;
    private SpriteRenderer[] runeOverlays;
    private SpriteRenderer[] shards;
    private Sprite shardSprite;
    private Texture2D shardTexture;
    private Vector3 shardOrigin;
    private RectTransform preview;
    private TMP_Text previewTitle;
    private TMP_Text previewDetails;

    public void BossArrived()
    {
        if (runeOverlays == null && runeStones != null && runeFlashes != null)
        {
            int count = Mathf.Min(runeStones.Length, runeFlashes.Length);
            runeOverlays = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                var stone = runeStones[i];
                if (stone == null || runeFlashes[i] == null) continue;
                var overlay = new GameObject("Guardian Rune Flash");
                overlay.transform.SetParent(stone.transform, false);
                overlay.transform.position = stone.transform.position + Vector3.back * .0008f;
                var light = overlay.AddComponent<SpriteRenderer>();
                light.sprite = runeFlashes[i];
                light.sharedMaterial = stone.sharedMaterial;
                light.sortingLayerID = stone.sortingLayerID;
                light.sortingOrder = stone.sortingOrder;
                light.spriteSortPoint = SpriteSortPoint.Pivot;
                runeOverlays[i] = light;
            }
        }
        if (runeStones != null)
            foreach (var stone in runeStones)
                if (stone != null && stone.TryGetComponent<Animator>(out var animator) && animator.HasState(0, RunePulse))
                    animator.Play(RunePulse, 0, .45f);
        flashAge = 0f;
        DrawRuneFlash();
        GameManager.Instance?.PlayEncounterMusicAccent(guardianMusicAccent);
    }

    public void ShowArmorBreak(Vector3 origin)
    {
        if (shards == null) CreateShards();
        shardOrigin = origin + Vector3.up * .38f;
        shardAge = 0f;
        DrawShards();
    }

    public IEnumerator ShowUpcomingWave(int wave, string composition, float configuredWait)
    {
        EnsurePreview();
        float seconds = Mathf.Max(minimumPlanningSeconds, configuredWait);
        if (preview != null)
        {
            previewDetails.text = composition;
            preview.gameObject.SetActive(true);
        }

        int shown = -1;
        while (seconds > 0f)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver) break;
            int remaining = Mathf.CeilToInt(seconds);
            if (previewTitle != null && shown != remaining)
            {
                previewTitle.text = "NEXT WAVE  " + wave.ToString("00") + "   ·   " + remaining + "s";
                shown = remaining;
            }
            yield return null;
            if (Time.timeScale > 0f) seconds -= Time.unscaledDeltaTime;
        }
        HideWavePreview();
    }

    public void HideWavePreview()
    {
        if (preview != null) preview.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            HideWavePreview();
            if (flashAge < FlashDuration) { flashAge = FlashDuration; DrawRuneFlash(); }
            if (shardAge < ShardDuration) { shardAge = ShardDuration; DrawShards(); }
            return;
        }
        if (Time.timeScale <= 0f) return;
        if (flashAge < FlashDuration) { flashAge += Time.unscaledDeltaTime; DrawRuneFlash(); }
        if (shardAge < ShardDuration) { shardAge += Time.unscaledDeltaTime; DrawShards(); }
    }

    private void DrawRuneFlash()
    {
        if (runeOverlays == null) return;
        float t = Mathf.Clamp01(flashAge / FlashDuration);
        float alpha = t < .09f ? Mathf.Lerp(.40f, 1f, t/.09f) : Mathf.Pow(1f-(t-.09f)/.91f, 1.65f);
        foreach (var overlay in runeOverlays)
        {
            if (overlay == null) continue;
            overlay.enabled = t < 1f;
            overlay.color = new Color(1f, 1f, 1f, alpha);
        }
    }

    private void CreateShards()
    {
        shardTexture = new Texture2D(7, 9, TextureFormat.RGBA32, false);
        shardTexture.filterMode = FilterMode.Point;
        var pixels = new Color32[63];
        for (int y=1;y<8;y++)
        for (int x=1;x<6;x++)
            if (Mathf.Abs(x-3) * 1.35f + Mathf.Abs(y-4) * .73f < 3.05f)
                pixels[y*7+x] = x > 3 ? (Color32)new Color32(39,125,230,255) : Cyan;
        shardTexture.SetPixels32(pixels);
        shardTexture.Apply(false,true);
        shardSprite = Sprite.Create(shardTexture,new Rect(0,0,7,9),new Vector2(.5f,.5f),9f);
        shards = new SpriteRenderer[10];
        for (int i=0;i<shards.Length;i++)
        {
            var item = new GameObject("Guardian Armor Shard");
            item.transform.SetParent(transform, false);
            var sr = item.AddComponent<SpriteRenderer>();
            sr.sprite = shardSprite;
            sr.sortingOrder = 14;
            shards[i] = sr;
        }
    }

    private void DrawShards()
    {
        if (shards == null) return;
        float t = Mathf.Clamp01(shardAge / ShardDuration);
        for (int i=0;i<shards.Length;i++)
        {
            var sr = shards[i];
            sr.enabled = t < 1f;
            if (!sr.enabled) continue;
            float angle = i * (Mathf.PI * 2f / shards.Length);
            float distance = (1f - (1f-t)*(1f-t)) * (.6f + .16f * (i%4));
            var displacement = new Vector3(Mathf.Cos(angle) * distance,
                Mathf.Sin(angle) * distance * .55f + t * (.9f - t), 0f);
            sr.transform.position = shardOrigin + displacement;
            sr.transform.rotation = Quaternion.Euler(0f,0f,i*29f + (i%2==0 ? 1f : -1f)*t*165f);
            sr.transform.localScale = Vector3.one * (.13f + .045f*(i%3)) * (1f-.25f*t);
            sr.color = new Color(.83f, .97f, 1f, 1f-t*t);
        }
    }

    private void EnsurePreview()
    {
        if (preview != null) return;
        Canvas canvas = null;
        foreach (var item in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (item.isRootCanvas && item.renderMode != RenderMode.WorldSpace && (canvas == null || item.sortingOrder > canvas.sortingOrder))
                canvas = item;
        if (canvas == null) return;

        var root = new GameObject("Upcoming Wave", typeof(RectTransform), typeof(Image), typeof(Outline));
        preview = (RectTransform)root.transform;
        preview.SetParent(canvas.transform,false);
        preview.anchorMin = new Vector2(.25f,1f);
        preview.anchorMax = new Vector2(.75f,1f);
        preview.pivot = new Vector2(.5f,1f);
        preview.anchoredPosition = new Vector2(0f,-20f);
        preview.sizeDelta = new Vector2(0f,86f);
        var image = root.GetComponent<Image>();
        image.color = new Color32(24,29,35,239);
        image.raycastTarget = false;
        var outline = root.GetComponent<Outline>();
        outline.effectColor = new Color32(175,130,64,255);
        outline.effectDistance = new Vector2(2f,-2f);
        previewTitle = MakeText("Title", new Vector2(.03f,.53f), new Vector2(.97f,.95f), 24f, new Color32(242,202,124,255));
        previewDetails = MakeText("Enemy Counts", new Vector2(.025f,.09f), new Vector2(.975f,.52f), 21f, Cyan);
        root.SetActive(false);
    }

    private TMP_Text MakeText(string label, Vector2 min, Vector2 max, float size, Color color)
    {
        var child = new GameObject(label, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = (RectTransform)child.transform;
        rect.SetParent(preview,false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var text = child.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 12f;
        text.fontSizeMax = size;
        text.raycastTarget = false;
        return text;
    }

    private void OnDestroy()
    {
        if (preview != null) Destroy(preview.gameObject);
        if (runeOverlays != null)
            foreach (var overlay in runeOverlays)
                if (overlay != null) Destroy(overlay.gameObject);
        if (shardSprite != null) Destroy(shardSprite);
        if (shardTexture != null) Destroy(shardTexture);
    }
}
