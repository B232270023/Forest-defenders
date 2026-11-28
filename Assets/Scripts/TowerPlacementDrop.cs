using UnityEngine;

internal sealed class TowerPlacementDrop : MonoBehaviour
{
    private const float DropTime = .46f;
    private const float SettleTime = .19f;
    private const float DustTime = .34f;
    private const int PuffCount = 7;
    private static Sprite dustSprite;

    private SpriteRenderer original;
    private SpriteRenderer falling;
    private GameObject dustRoot;
    private SpriteRenderer[] dust;
    private Vector3 ground;
    private float dropHeight;
    private float dustSpread;
    private float elapsed;
    private bool hiddenOriginal;

    public static void Play(SpriteRenderer renderer, Vector3 groundPosition, float radius)
    {
        if (renderer == null || renderer.sprite == null || !renderer.enabled) return;
        var effect = renderer.gameObject.AddComponent<TowerPlacementDrop>();
        effect.Setup(renderer, groundPosition, radius);
    }

    private void Setup(SpriteRenderer renderer, Vector3 groundPosition, float radius)
    {
        original = renderer;
        ground = groundPosition;
        dropHeight = Mathf.Clamp(original.bounds.size.y * 2.0f, 1.15f, 2.7f);
        dustSpread = Mathf.Clamp(radius, .3f, 1.4f);
        var visual = new GameObject("Placement Drop Visual");
        visual.transform.SetParent(renderer.transform, false);
        falling = visual.AddComponent<SpriteRenderer>();
        falling.sharedMaterial = renderer.sharedMaterial;
        falling.sortingLayerID = renderer.sortingLayerID;
        falling.sortingOrder = renderer.sortingOrder;
        falling.maskInteraction = renderer.maskInteraction;
        falling.spriteSortPoint = renderer.spriteSortPoint;
        ApplyPose(dropHeight, Vector3.one);
        original.forceRenderingOff = true;
        hiddenOriginal = true;
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f) return;
        elapsed += Time.unscaledDeltaTime;
        if (elapsed < DropTime)
        {
            float travel = elapsed / DropTime;
            float descent = Mathf.Pow(travel, 2.3f);
            ApplyPose(dropHeight * (1f - descent), Vector3.one);
            return;
        }

        if (dust == null) CreateDust();
        float impactAge = elapsed - DropTime;
        if (falling != null)
        {
            if (impactAge < SettleTime)
            {
                float t = impactAge / SettleTime;
                float bounce = Mathf.Sin(t * Mathf.PI) * (1f - t);
                float squash = Mathf.Pow(1f - t, 2f) * .13f;
                ApplyPose(bounce * .10f, new Vector3(1f + squash * .55f, 1f - squash, 1f));
            }
            else RestoreVisual();
        }

        float dustProgress = Mathf.Clamp01(impactAge / DustTime);
        UpdateDust(dustProgress);
        if (dustProgress >= 1f)
        {
            ClearDust();
            Destroy(this);
        }
    }

    private void ApplyPose(float lift, Vector3 scale)
    {
        falling.sprite = original.sprite;
        falling.color = original.color;
        falling.flipX = original.flipX;
        falling.flipY = original.flipY;
        falling.transform.position = original.transform.position + Vector3.up * lift;
        falling.transform.localScale = scale;
    }

    private void CreateDust()
    {
        dustRoot = new GameObject("Tower Landing Dust");
        dustRoot.transform.position = ground;
        dust = new SpriteRenderer[PuffCount];
        for (int i = 0; i < dust.Length; i++)
        {
            var puff = new GameObject("Dust Puff");
            puff.transform.SetParent(dustRoot.transform, false);
            var renderer = puff.AddComponent<SpriteRenderer>();
            renderer.sprite = GetDustSprite();
            renderer.sharedMaterial = original.sharedMaterial;
            renderer.sortingLayerID = original.sortingLayerID;
            renderer.sortingOrder = original.sortingOrder + (i % 2 == 0 ? -1 : 1);
            dust[i] = renderer;
        }
    }

    private void UpdateDust(float progress)
    {
        float drift = 1f - (1f - progress) * (1f - progress);
        for (int i = 0; i < dust.Length; i++)
        {
            float angle = (i + .25f) * Mathf.PI * 2f / dust.Length;
            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * .47f, 0f);
            float spread = dustSpread * (.38f + drift * (1.10f + i % 3 * .17f));
            dust[i].transform.localPosition = direction * spread + Vector3.up * (.03f + drift * .11f);
            float size = .09f + i % 3 * .035f + .09f * drift;
            dust[i].transform.localScale = Vector3.one * size;
            dust[i].color = new Color(.94f, .81f, .58f, .73f * (1f - progress) * (1f - progress));
        }
    }

    private static Sprite GetDustSprite()
    {
        if (dustSprite != null) return dustSprite;
        const int size = 8;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Tower Landing Dust Texture",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        string[] rows = { "........", "..++++..", ".+####+.", "+######+", "+######+", ".+####+.", "..++++..", "........" };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            char mark = rows[y][x];
            byte alpha = mark == '#' ? (byte)255 : mark == '+' ? (byte)138 : (byte)0;
            pixels[y * size + x] = new Color32(255, 246, 222, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        dustSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        return dustSprite;
    }

    private void RestoreVisual()
    {
        if (hiddenOriginal && original != null) original.forceRenderingOff = false;
        hiddenOriginal = false;
        if (falling == null) return;
        falling.enabled = false;
        Destroy(falling.gameObject);
        falling = null;
    }

    private void ClearDust()
    {
        if (dustRoot == null) return;
        dustRoot.SetActive(false);
        Destroy(dustRoot);
        dustRoot = null;
    }

    private void OnDisable()
    {
        RestoreVisual();
        ClearDust();
    }
}
