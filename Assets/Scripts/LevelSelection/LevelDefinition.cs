using UnityEngine;

public enum LevelDevelopmentStatus
{
    Completed,
    InDevelopment
}

[CreateAssetMenu(fileName = "LevelDefinition", menuName = "Forest Defenders/Level Definition")]
public sealed class LevelDefinition : ScriptableObject
{
    [SerializeField, Min(1)] private int levelNumber = 1;
    [SerializeField] private string displayName = "Forest Gate";
    [SerializeField, TextArea(1, 3)] private string shortDescription = "Defend the forest road.";
    [SerializeField] private LevelDevelopmentStatus developmentStatus = LevelDevelopmentStatus.InDevelopment;
    [SerializeField] private bool availableForLaunch;
    [SerializeField] private string sceneName;
    [SerializeField] private Sprite previewImage;

    public int LevelNumber => levelNumber;
    public string DisplayName => displayName;
    public string ShortDescription => shortDescription;
    public LevelDevelopmentStatus DevelopmentStatus => developmentStatus;
    public bool AvailableForLaunch => availableForLaunch;
    public string SceneName => sceneName;
    public Sprite PreviewImage => previewImage;
}
