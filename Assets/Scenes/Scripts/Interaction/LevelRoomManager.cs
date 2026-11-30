using System;
using System.Collections.Generic;
using UnityEngine;
using StarterAssets;

[DefaultExecutionOrder(-100)]
public class LevelRoomManager : MonoBehaviour
{
    [Serializable]
    public class LevelData
    {
        public string levelName;
        public Transform spawnPoint;
        public List<GameObject> rooms = new List<GameObject>();
    }

    [Header("Налаштування рівнів (Element 0 = Рівень 1, Element 1 = Рівень 2...)")]
    [SerializeField] private List<LevelData> levels = new List<LevelData>();

    [Header("Скрипти, які активні ТІЛЬКИ на 1-му рівні")]
    [SerializeField] private List<MonoBehaviour> level1OnlyScripts = new List<MonoBehaviour>();

    [Header("UI, який має бути активний одразу на рівнях 2+ (наприклад, приціл)")]
    [SerializeField] private GameObject crosshairUI;

    [Header("Гравець")]
    [SerializeField] private Transform player;

    private void Awake()
    {
        if (levels == null || levels.Count == 0)
            return;

        int selectedLevel = PlayerPrefs.GetInt("SelectedLevel", 1);
        int levelIndex = Mathf.Clamp(selectedLevel - 1, 0, levels.Count - 1);


        // 1. Вимикаємо ВСІ кімнати з усіх рівнів
        foreach (LevelData level in levels)
        {
            if (level.rooms == null) continue;

            foreach (GameObject room in level.rooms)
            {
                if (room != null)
                {
                    room.SetActive(false);
                }
            }
        }

        // 2. Вмикаємо ТІЛЬКИ кімнати обраного рівня
        LevelData activeLevel = levels[levelIndex];
        if (activeLevel.rooms != null)
        {
            foreach (GameObject room in activeLevel.rooms)
            {
                if (room != null)
                {
                    room.SetActive(true);
                }
            }
        }

        // 3. Вмикаємо скрипти зі списку лише на 1-му рівні
        bool isFirstLevel = (selectedLevel == 1);
        foreach (MonoBehaviour script in level1OnlyScripts)
        {
            if (script != null)
            {
                script.enabled = isFirstLevel;
            }
        }

        // 4. Телепортуємо гравця на точку спавну обраного рівня
        MovePlayerToSpawn(activeLevel.spawnPoint);
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Застосовуємо збережену гучність
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);

        if (player != null)
        {
            FirstPersonController fpc = player.GetComponent<FirstPersonController>();
            if (fpc != null)
            {
                float sensitivityMultiplier = Mathf.Clamp(PlayerPrefs.GetFloat("MouseSensitivity", 1f), 0.5f, 1.5f);
                fpc.RotationSpeed *= sensitivityMultiplier;
            }
        }

        // На рівнях 2+ вмикаємо приціл одразу (на 1-му його увімкне кат-сцена)
        int selectedLevel = PlayerPrefs.GetInt("SelectedLevel", 1);
        if (selectedLevel != 1 && crosshairUI != null)
        {
            if (crosshairUI.transform.parent != null)
                crosshairUI.transform.parent.gameObject.SetActive(true);

            crosshairUI.SetActive(true);
        }
    }

    private void MovePlayerToSpawn(Transform spawnPoint)
    {
        if (player == null || spawnPoint == null)
            return;

        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;

        player.position = spawnPoint.position;
        player.rotation = spawnPoint.rotation;

        if (controller != null) controller.enabled = true;
    }
}