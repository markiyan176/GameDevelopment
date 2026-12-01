using UnityEngine;
using UnityEngine.UI;

public class LevelSelectManager : MonoBehaviour
{
    private const string UnlockedLevelKey = "UnlockedLevel";

    [Header("Кнопки рівнів по порядку (Level 1, Level 2, Level 3, Level 4)")]
    [SerializeField] private Button[] levelButtons;

    private void OnEnable()
    {
        RefreshButtons();
    }

    public void RefreshButtons()
    {
        int unlockedLevel = PlayerPrefs.GetInt(UnlockedLevelKey, 1);

        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (levelButtons[i] != null)
            {
                levelButtons[i].interactable = (i + 1) <= unlockedLevel;
            }
        }
    }

    public static void UnlockLevel(int levelNumber)
    {
        int currentUnlocked = PlayerPrefs.GetInt(UnlockedLevelKey, 1);

        if (levelNumber > currentUnlocked)
        {
            PlayerPrefs.SetInt(UnlockedLevelKey, levelNumber);
            PlayerPrefs.Save();
        }
    }

    [ContextMenu("Reset Progress")]
    public void ResetProgress()
    {
        PlayerPrefs.SetInt(UnlockedLevelKey, 1);
        PlayerPrefs.Save();
        RefreshButtons();
    }
}