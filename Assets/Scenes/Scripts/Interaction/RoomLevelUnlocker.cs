using UnityEngine;

public class RoomLevelUnlocker : MonoBehaviour
{
    [Tooltip("Номер рівня, який відповідає цій кімнаті (наприклад, 2, 3 або 4)")]
    [SerializeField] private int levelNumber = 2;

    private void OnEnable()
    {
        LevelSelectManager.UnlockLevel(levelNumber);
    }
}