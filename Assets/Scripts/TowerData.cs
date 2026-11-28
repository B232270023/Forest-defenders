using UnityEngine;

[CreateAssetMenu(fileName = "NewTowerData", menuName = "Tower Defense/Tower Data")]
public class TowerData : ScriptableObject
{
    [Header("Tower Identity")]
    [SerializeField] private string towerName = "Archer Tower";
    [SerializeField] private Sprite towerIcon;
    [SerializeField] private int cost = 10;

    [Header("Tower Prefab")]
    [SerializeField] private TowerBase towerPrefab;

    [Header("Placement")]
    [SerializeField, Min(0.1f)] private float placementRadius = 0.43f;

    public float PlacementRadius => Mathf.Max(0.1f, placementRadius);
    public string TowerName => towerName;
    public Sprite TowerIcon => towerIcon;
    public int Cost => cost;
    public TowerBase TowerPrefab => towerPrefab;
}
