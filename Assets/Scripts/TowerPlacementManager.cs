using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

public class TowerPlacementManager : MonoBehaviour
{
    public static TowerPlacementManager Instance { get; private set; }

    [Header("Grid & Tilemaps")]
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap buildableGrassTilemap;
    [SerializeField] private Tilemap roadTilemap;
    [SerializeField] private List<Tilemap> additionalNonBuildableTilemaps = new List<Tilemap>();
    [SerializeField] private LayerMask obstacleLayerMask;
    [SerializeField] private MeshFilter curvedPlacementRoad;
    [SerializeField, Min(0f)] private float towerClearance = 0.14f;

    [Header("Placement Configuration")]
    [SerializeField] private Transform towerParent;
    [SerializeField] private Camera mainCamera;

    [Header("Mobile Placement")]
    [SerializeField, Min(1)] private int mobilePlacementGridSize = 2;
    [SerializeField, Min(1f)] private float mobileTowerVisualScale = 2.2f;
    [SerializeField, Range(1f, 1.5f)] private float towerVisualScaleMultiplier = 1.1f;

    [Header("Preview Colors & Indicator")]
    [SerializeField] private Color validPreviewColor = new Color(0f, 1f, 0f, 0.7f);
    [SerializeField] private Color invalidPreviewColor = new Color(1f, 0.2f, 0.2f, 0.5f);

    private TowerData _currentSelectedTower;
    private GameObject _previewInstance;
    private SpriteRenderer _previewSpriteRenderer;
    private SpriteRenderer _placementFootprintRenderer;
    private static Sprite _placementFootprintSprite;
    private CurvedRoadPlacement _curvedPlacement;
    private readonly Dictionary<Vector3Int, float> _placedFootprints = new Dictionary<Vector3Int, float>();

    private HashSet<Vector3Int> _occupiedCells = new HashSet<Vector3Int>();
    private readonly HashSet<Vector3Int> _obstacleBlockedCells = new HashSet<Vector3Int>();
    private readonly Collider2D[] _obstacleOverlapResults = new Collider2D[4];
    private const float TowerLongPressDuration = 0.5f;
    private TowerBase _pointerPressedTower;
    private float _pointerPressedAt;
    private bool _towerInfoOpenedForPress;
    private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>();

    public bool IsInPlacementMode => _currentSelectedTower != null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (curvedPlacementRoad != null && curvedPlacementRoad.sharedMesh != null && buildableGrassTilemap != null)
        {
            int mask = obstacleLayerMask.value;
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            if (mask == 0 && obstacleLayer >= 0) mask = 1 << obstacleLayer;
            _curvedPlacement = new CurvedRoadPlacement(curvedPlacementRoad, buildableGrassTilemap, additionalNonBuildableTilemaps, mask);
        }
        else
        {
            CacheObstaclePlacementCells();
        }

    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            CancelPlacement();
            ResetTowerPointerInput();
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.IsPaused)
        {
            ResetTowerPointerInput();
            return;
        }
        if (!IsInPlacementMode)
        {
            HandleTowerPointerInput();
            return;
        }

        ResetTowerPointerInput();
        UpdatePlacementPreview();

        bool cancelPressed = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            cancelPressed = true;
        }

        if (cancelPressed)
        {
            CancelPlacement();
            return;
        }

        Vector2 pointerPosition;
        bool pressedThisFrame;
        bool isPressed;
        bool releasedThisFrame;
        if (TryGetPointerState(out pointerPosition, out pressedThisFrame, out isPressed, out releasedThisFrame) && pressedThisFrame &&
            !IsPointerOverUI(pointerPosition))
        {
            TryPlaceTower(pointerPosition);
        }
    }

    private void HandleTowerPointerInput()
    {
        Vector2 pointerPosition;
        bool pressedThisFrame;
        bool isPressed;
        bool releasedThisFrame;
        if (!TryGetPointerState(out pointerPosition, out pressedThisFrame, out isPressed, out releasedThisFrame))
        {
            ResetTowerPointerInput();
            return;
        }

        if (pressedThisFrame)
        {
            ResetTowerPointerInput();
            if (IsPointerOverUI(pointerPosition)) return;

            _pointerPressedTower = FindTowerAtPointer(ScreenToWorldPosition(pointerPosition));
            if (_pointerPressedTower != null) _pointerPressedAt = Time.unscaledTime;
        }

        if (_pointerPressedTower != null && isPressed && !_towerInfoOpenedForPress &&
            Time.unscaledTime - _pointerPressedAt >= TowerLongPressDuration)
        {
            _towerInfoOpenedForPress = true;
            if (UIManager.Instance != null) UIManager.Instance.ShowTowerInfo(_pointerPressedTower);
        }

        if (releasedThisFrame)
        {
            TowerBase releasedTower = _pointerPressedTower;
            bool infoWasOpened = _towerInfoOpenedForPress;
            ResetTowerPointerInput();
            if (releasedTower != null && !infoWasOpened && !IsInPlacementMode)
            {
                if (UIManager.Instance != null) UIManager.Instance.CloseTowerInfo();
            }
        }
        else if (_pointerPressedTower != null && !isPressed)
        {
            ResetTowerPointerInput();
        }
    }

    private bool TryGetPointerState(out Vector2 screenPosition, out bool pressedThisFrame, out bool isPressed, out bool releasedThisFrame)
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            var touch = touchscreen.primaryTouch;
            if (touch.press.isPressed || touch.press.wasPressedThisFrame || touch.press.wasReleasedThisFrame)
            {
                screenPosition = touch.position.ReadValue();
                pressedThisFrame = touch.press.wasPressedThisFrame;
                isPressed = touch.press.isPressed;
                releasedThisFrame = touch.press.wasReleasedThisFrame;
                return true;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            screenPosition = mouse.position.ReadValue();
            pressedThisFrame = mouse.leftButton.wasPressedThisFrame;
            isPressed = mouse.leftButton.isPressed;
            releasedThisFrame = mouse.leftButton.wasReleasedThisFrame;
            return true;
        }

        if (touchscreen != null)
        {
            screenPosition = touchscreen.primaryTouch.position.ReadValue();
            pressedThisFrame = false;
            isPressed = false;
            releasedThisFrame = false;
            return true;
        }

        screenPosition = Vector2.zero;
        pressedThisFrame = false;
        isPressed = false;
        releasedThisFrame = false;
        return false;
    }

    private bool IsPointerOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return false;

        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = screenPosition;
        _uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, _uiRaycastResults);
        return _uiRaycastResults.Count > 0;
    }

    private TowerBase FindTowerAtPointer(Vector3 pointerWorldPosition)
    {
        TowerBase[] towers = FindObjectsByType<TowerBase>(FindObjectsSortMode.None);
        TowerBase topTower = null;
        int topLayerValue = int.MinValue;
        int topSortingOrder = int.MinValue;

        foreach (TowerBase tower in towers)
        {
            if (tower == null || !tower.gameObject.activeInHierarchy) continue;
            SpriteRenderer[] renderers = tower.GetComponentsInChildren<SpriteRenderer>();
            foreach (SpriteRenderer spriteRenderer in renderers)
            {
                if (spriteRenderer == null || !spriteRenderer.enabled) continue;
                Bounds bounds = spriteRenderer.bounds;
                if (pointerWorldPosition.x < bounds.min.x || pointerWorldPosition.x > bounds.max.x ||
                    pointerWorldPosition.y < bounds.min.y || pointerWorldPosition.y > bounds.max.y) continue;

                int layerValue = SortingLayer.GetLayerValueFromID(spriteRenderer.sortingLayerID);
                if (topTower == null || layerValue > topLayerValue ||
                    (layerValue == topLayerValue && spriteRenderer.sortingOrder >= topSortingOrder))
                {
                    topTower = tower;
                    topLayerValue = layerValue;
                    topSortingOrder = spriteRenderer.sortingOrder;
                }
            }
        }

        return topTower;
    }

    private void ResetTowerPointerInput()
    {
        _pointerPressedTower = null;
        _pointerPressedAt = 0f;
        _towerInfoOpenedForPress = false;
    }
    public void SelectTowerToPlace(TowerData towerData)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
        if (towerData == null || towerData.TowerPrefab == null) return;

        // If clicking the currently selected tower again, toggle/cancel placement mode
        if (_currentSelectedTower == towerData)
        {
            CancelPlacement();
            return;
        }

        _currentSelectedTower = towerData;
        CreatePreviewInstance();
    }

    public void CancelPlacement()
    {
        _currentSelectedTower = null;
        DestroyPreviewInstance();
    }


    private void CreatePreviewInstance()
    {
        DestroyPreviewInstance();

        if (_currentSelectedTower == null || _currentSelectedTower.TowerPrefab == null) return;

        CreatePreviewInstanceForTower(_currentSelectedTower.TowerPrefab);
    }

    private int CurrentPlacementGridSize()
    {
        return _curvedPlacement == null && Touchscreen.current != null ? Mathf.Max(1, mobilePlacementGridSize) : 1;
    }

    private Vector3Int WorldToPlacementCell(Vector3 worldPosition)
    {
        if (_curvedPlacement != null) return CurvedRoadPlacement.GetCell(worldPosition);
        Vector3Int tileCell = grid.WorldToCell(worldPosition);
        int size = CurrentPlacementGridSize();
        return new Vector3Int(
            Mathf.FloorToInt(tileCell.x / (float)size) * size,
            Mathf.FloorToInt(tileCell.y / (float)size) * size,
            tileCell.z);
    }

    private Vector3 GetPlacementCellCenterWorld(Vector3Int anchorCell)
    {
        if (_curvedPlacement != null) return CurvedRoadPlacement.GetCenter(anchorCell);
        int size = CurrentPlacementGridSize();
        Vector3 first = buildableGrassTilemap != null
            ? buildableGrassTilemap.GetCellCenterWorld(anchorCell)
            : grid.GetCellCenterWorld(anchorCell);
        Vector3Int lastCell = anchorCell + new Vector3Int(size - 1, size - 1, 0);
        Vector3 last = buildableGrassTilemap != null
            ? buildableGrassTilemap.GetCellCenterWorld(lastCell)
            : grid.GetCellCenterWorld(lastCell);
        return (first + last) * 0.5f;
    }

    private void SetPlacementCellOccupancy(Vector3Int anchorCell, bool occupied, float radius = CurvedRoadPlacement.DefaultRadius)
    {
        if (_curvedPlacement != null)
        {
            if (occupied) _placedFootprints[anchorCell] = radius;
            else _placedFootprints.Remove(anchorCell);
            return;
        }

        int size = CurrentPlacementGridSize();
        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                Vector3Int cell = anchorCell + new Vector3Int(x, y, 0);
                if (occupied) _occupiedCells.Add(cell);
                else _occupiedCells.Remove(cell);
            }
        }
    }

    private static Sprite GetPlacementFootprintSprite()
    {
        if (_placementFootprintSprite != null) return _placementFootprintSprite;
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.name = "RuntimePlacementFootprintTexture";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixel(0, 0, Color.white);
        texture.Apply(false, true);
        _placementFootprintSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        _placementFootprintSprite.name = "RuntimePlacementFootprint";
        return _placementFootprintSprite;
    }

    private void CreatePlacementFootprintIndicator(SpriteRenderer prefabRenderer, float rootScale)
    {
        Vector3 cellX = grid.CellToWorld(Vector3Int.right) - grid.CellToWorld(Vector3Int.zero);
        Vector3 cellY = grid.CellToWorld(Vector3Int.up) - grid.CellToWorld(Vector3Int.zero);
        int size = CurrentPlacementGridSize();

        GameObject indicator = new GameObject("MobilePlacementCellFootprint");
        indicator.transform.SetParent(_previewInstance.transform, false);
        indicator.transform.localPosition = new Vector3(0f, 0f, 0.1f);
        indicator.transform.localScale = new Vector3(
            cellX.magnitude * size / rootScale,
            cellY.magnitude * size / rootScale,
            1f);

        _placementFootprintRenderer = indicator.AddComponent<SpriteRenderer>();
        _placementFootprintRenderer.sprite = GetPlacementFootprintSprite();
        _placementFootprintRenderer.color = new Color(0.25f, 1f, 0.25f, 0.18f);
        if (prefabRenderer != null)
        {
            _placementFootprintRenderer.sortingLayerID = prefabRenderer.sortingLayerID;
            _placementFootprintRenderer.sortingOrder = prefabRenderer.sortingOrder + 8;
        }
    }

    private void SetPlacementFootprintValidity(bool isValid)
    {
        if (_placementFootprintRenderer == null) return;
        _placementFootprintRenderer.color = isValid
            ? new Color(0.25f, 1f, 0.25f, 0.18f)
            : new Color(1f, 0.15f, 0.12f, 0.24f);
    }

    private void CreatePreviewInstanceForTower(Component towerComponent)
    {
        DestroyPreviewInstance();

        if (towerComponent == null) return;

        float visualScale = (CurrentPlacementGridSize() > 1 ? mobileTowerVisualScale : 1f) * towerVisualScaleMultiplier;
        _previewInstance = new GameObject("TowerPlacementPreview");
        _previewSpriteRenderer = _previewInstance.AddComponent<SpriteRenderer>();

        SpriteRenderer prefabSr = GetBestSpriteRenderer(towerComponent);
        if (prefabSr != null)
        {
            _previewSpriteRenderer.sprite = prefabSr.sprite;
            _previewInstance.transform.localScale = prefabSr.transform.lossyScale * visualScale;
            _previewSpriteRenderer.flipX = prefabSr.flipX;
            _previewSpriteRenderer.flipY = prefabSr.flipY;
            _previewSpriteRenderer.sortingLayerID = prefabSr.sortingLayerID;
            _previewSpriteRenderer.sortingOrder = prefabSr.sortingOrder + 10;
        }
        else
        {
            _previewInstance.transform.localScale = towerComponent.transform.lossyScale * visualScale;
        }
        _previewSpriteRenderer.color = validPreviewColor;

        _placementFootprintRenderer = null;
        if (CurrentPlacementGridSize() > 1) CreatePlacementFootprintIndicator(prefabSr, visualScale);
    }

    private static SpriteRenderer GetBestSpriteRenderer(Component component)
    {
        if (component == null)
        {
            return null;
        }

        SpriteRenderer rootRenderer = component.GetComponent<SpriteRenderer>();
        if (rootRenderer != null)
        {
            return rootRenderer;
        }

        return component.GetComponentInChildren<SpriteRenderer>();
    }

    private void DestroyPreviewInstance()
    {
        if (_previewInstance != null)
        {
            Destroy(_previewInstance);
            _previewInstance = null;
            _previewSpriteRenderer = null;
        }
    }

    private void UpdatePlacementPreview()
    {
        if (_previewInstance == null) return;

        Vector3 mouseWorldPos = GetPointerWorldPosition();
        
        // Strictly snap to 1 grid cell center
        Vector3Int cellPos = WorldToPlacementCell(mouseWorldPos);
        Vector3 snappedWorldPos = GetPlacementCellCenterWorld(cellPos);
        snappedWorldPos.z = 0f;

        _previewInstance.transform.position = snappedWorldPos;

        bool isValid = IsValidPlacementAnchor(cellPos);
        
        if (isValid)
        {
            _previewSpriteRenderer.color = validPreviewColor;
            SetPlacementFootprintValidity(true);
        }
        else
        {
            _previewSpriteRenderer.color = invalidPreviewColor;
            SetPlacementFootprintValidity(false);
        }
    }

    private void TryPlaceTower(Vector2 pointerScreenPosition)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            CancelPlacement();
            return;
        }

        Vector3 mouseWorldPos = ScreenToWorldPosition(pointerScreenPosition);
        Vector3Int cellPos = WorldToPlacementCell(mouseWorldPos);


        if (_currentSelectedTower == null)
        {
            return;
        }

        if (!IsValidPlacementAnchor(cellPos))
        {
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.SpendGold(_currentSelectedTower.Cost))
        {
            Debug.LogWarning("Not enough gold to place " + _currentSelectedTower.TowerName + ".");
            return;
        }

        Vector3 spawnPos = GetPlacementCellCenterWorld(cellPos);
        spawnPos.z = 0f;

        TowerBase newTower = Instantiate(_currentSelectedTower.TowerPrefab, spawnPos, Quaternion.identity, towerParent);
        newTower.SetPurchaseInfo(_currentSelectedTower.TowerName, _currentSelectedTower.Cost);

        SpriteRenderer towerRenderer = GetBestSpriteRenderer(newTower);
        if (towerRenderer != null)
        {
            float placedTowerScale = (CurrentPlacementGridSize() > 1 ? mobileTowerVisualScale : 1f) * towerVisualScaleMultiplier;
            towerRenderer.transform.localScale *= placedTowerScale;
            towerRenderer.sortingOrder = Mathf.Max(towerRenderer.sortingOrder, 10);
        }
        else
        {
            SpriteRenderer fallbackRenderer = newTower.gameObject.AddComponent<SpriteRenderer>();
            float placedTowerScale = (CurrentPlacementGridSize() > 1 ? mobileTowerVisualScale : 1f) * towerVisualScaleMultiplier;
            fallbackRenderer.transform.localScale = Vector3.one * placedTowerScale;
            fallbackRenderer.sortingOrder = 10;
            fallbackRenderer.color = Color.white;
            towerRenderer = fallbackRenderer;
        }

        SetPlacementCellOccupancy(cellPos, true, _currentSelectedTower.PlacementRadius);
        TowerPlacementDrop.Play(towerRenderer, spawnPos, _currentSelectedTower.PlacementRadius);
        CancelPlacement();
    }

    public void SellTower(TowerBase tower)
    {
        if ((GameManager.Instance != null && GameManager.Instance.IsGameOver) || tower == null) return;


        if (grid != null)
        {
            SetPlacementCellOccupancy(WorldToPlacementCell(tower.transform.position), false);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddGold(tower.SellValue);
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseTowerInfo();
        }

        Destroy(tower.gameObject);
    }
    private void CacheObstaclePlacementCells()
    {
        _obstacleBlockedCells.Clear();
        if (buildableGrassTilemap == null) return;

        int mask = obstacleLayerMask.value;
        if (mask == 0)
        {
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            if (obstacleLayer >= 0) mask = 1 << obstacleLayer;
        }
        if (mask == 0) return;

        Physics2D.SyncTransforms();
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(mask);
        filter.useTriggers = true;

        Vector3 origin = buildableGrassTilemap.CellToWorld(Vector3Int.zero);
        Vector2 cellSize = new Vector2(
            (buildableGrassTilemap.CellToWorld(Vector3Int.right) - origin).magnitude,
            (buildableGrassTilemap.CellToWorld(Vector3Int.up) - origin).magnitude);

        BoundsInt cells = buildableGrassTilemap.cellBounds;
        foreach (Vector3Int cell in cells.allPositionsWithin)
        {
            if (!buildableGrassTilemap.HasTile(cell)) continue;
            Vector3 center = buildableGrassTilemap.GetCellCenterWorld(cell);
            if (Physics2D.OverlapBox(center, cellSize, 0f, filter, _obstacleOverlapResults) > 0)
                _obstacleBlockedCells.Add(cell);
        }
    }

    public bool IsValidPlacementCell(Vector3Int cellPos)
    {
        if (_curvedPlacement != null)
            return IsValidPlacementAnchor(WorldToPlacementCell(grid.GetCellCenterWorld(cellPos)));
        return IsValidPlacementAnchor(cellPos);
    }

    private bool IsValidPlacementAnchor(Vector3Int cellPos)
    {
        if (_curvedPlacement != null)
        {
            float radius = _currentSelectedTower != null
                ? _currentSelectedTower.PlacementRadius
                : CurvedRoadPlacement.DefaultRadius;
            if (!_curvedPlacement.IsTerrainClear(cellPos, radius)) return false;

            Vector3 center = CurvedRoadPlacement.GetCenter(cellPos);
            foreach (var placed in _placedFootprints)
            {
                float minimumDistance = radius + placed.Value + towerClearance;
                float distanceSquared = (CurvedRoadPlacement.GetCenter(placed.Key) - center).sqrMagnitude;
                if (distanceSquared + 0.00001f < minimumDistance * minimumDistance) return false;
            }
            return true;
        }

        if (buildableGrassTilemap == null) return false;

        int size = CurrentPlacementGridSize();
        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                Vector3Int tileCell = cellPos + new Vector3Int(x, y, 0);
                if (!buildableGrassTilemap.HasTile(tileCell)) return false;
                if (roadTilemap != null && roadTilemap.HasTile(tileCell)) return false;
                if (_obstacleBlockedCells.Contains(tileCell)) return false;
                foreach (var nonBuildableMap in additionalNonBuildableTilemaps)
                {
                    if (nonBuildableMap != null && nonBuildableMap.HasTile(tileCell)) return false;
                }
                if (_occupiedCells.Contains(tileCell)) return false;
            }
        }
        return true;
    }

    private Vector3 GetPointerWorldPosition()
    {
        Vector2 screenPosition;
        bool pressedThisFrame;
        bool isPressed;
        bool releasedThisFrame;
        TryGetPointerState(out screenPosition, out pressedThisFrame, out isPressed, out releasedThisFrame);
        return ScreenToWorldPosition(screenPosition);
    }

    private Vector3 ScreenToWorldPosition(Vector2 screenPosition)
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return Vector3.zero;

        Vector3 screenPoint = new Vector3(screenPosition.x, screenPosition.y, -mainCamera.transform.position.z);
        return mainCamera.ScreenToWorldPoint(screenPoint);
    }
    public void RegisterOccupiedCell(Vector3Int cellPos)
    {
        Vector3Int anchor = WorldToPlacementCell(grid.GetCellCenterWorld(cellPos));
        SetPlacementCellOccupancy(anchor, true);
    }

    public void UnregisterOccupiedCell(Vector3Int cellPos)
    {
        Vector3Int anchor = WorldToPlacementCell(grid.GetCellCenterWorld(cellPos));
        SetPlacementCellOccupancy(anchor, false);
    }
}

