using UnityEngine;

public static class LevelUnlockProgress
{
    private const string UnlockKeyPrefix = "ForestDefenders.LevelUnlocked.";

    public static bool IsUnlocked(LevelDefinition level)
    {
        if (level == null || level.LevelNumber < 1)
            return false;

        if (level.LevelNumber == 1)
            return true;

        for (int previousLevel = 1; previousLevel < level.LevelNumber; previousLevel++)
        {
            if (!HasCompleted(previousLevel))
                return false;
        }

        return true;
    }

    public static void SetUnlocked(int levelNumber, bool unlocked)
    {
        if (levelNumber < 1)
            return;

        PlayerPrefs.SetInt(UnlockKeyPrefix + levelNumber, unlocked ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static bool HasCompleted(int levelNumber)
    {
        return levelNumber > 0 && PlayerPrefs.GetInt("ForestDefenders.LevelCompleted." + levelNumber, 0) == 1;
    }

    public static void SetCompleted(int levelNumber, bool completed = true)
    {
        if (levelNumber <= 0)
            return;

        PlayerPrefs.SetInt("ForestDefenders.LevelCompleted." + levelNumber, completed ? 1 : 0);
        if (completed)
            SetUnlocked(levelNumber + 1, true);

        PlayerPrefs.Save();
    }
}
