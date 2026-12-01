using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using StarterAssets;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseMenuManager : MonoBehaviour
{
    [Header("Назва сцени головного меню")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Панелі меню паузи")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Загрузочний екран")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private Slider loadingProgressBar;
    [SerializeField] private TMP_Text loadingPercentText; // необов'язково

    [Header("Налаштування (Settings)")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Slider sensitivitySlider;

    [Header("Гравець (щоб блокувати камеру та змінювати сенсу)")]
    [SerializeField] private FirstPersonController firstPersonController;

    [Header("Панелі об'єктів, які самі закриваються на Esc")]
    [SerializeField] private List<GameObject> blockingPanels = new List<GameObject>();

    private bool _isPaused;
    private bool _isTransitioning;
    private bool _wasBlockedLastFrame;
    private bool _wasControllerEnabledBeforePause;
    private float _baseRotationSpeed = 1f;

    private static int _escapeConsumedFrame = -1;

    public static void ConsumeEscape()
    {
        _escapeConsumedFrame = Time.frameCount;
    }

    private void Awake()
    {
        if (firstPersonController != null)
            _baseRotationSpeed = firstPersonController.RotationSpeed;
    }

    private void Start()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(false);

        Time.timeScale = 1f;
        _isPaused = false;
        _isTransitioning = false;

        InitSettingsSliders();
    }

    private void InitSettingsSliders()
    {
        float savedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("MasterVolume", 1f));
        AudioListener.volume = savedVolume;
        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.value = savedVolume;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        float savedSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("MouseSensitivity", 1f), 0.5f, 1.5f);
        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.5f;
            sensitivitySlider.maxValue = 1.5f;
            sensitivitySlider.value = savedSensitivity;
            sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        }
    }

    private void Update()
    {
        if (_isTransitioning) return;

        bool isCurrentlyBlocked = IsAnyBlockingPanelActive();

        if (IsEscapePressed())
        {
            if (_isPaused)
            {
                if (settingsPanel != null && settingsPanel.activeSelf)
                    CloseSettings();
                else
                    ResumeGame();
            }
            else if (!isCurrentlyBlocked && !_wasBlockedLastFrame && _escapeConsumedFrame != Time.frameCount)
            {
                PauseGame();
            }
        }

        _wasBlockedLastFrame = isCurrentlyBlocked;
    }

    private bool IsAnyBlockingPanelActive()
    {
        if (blockingPanels == null) return false;

        foreach (GameObject panel in blockingPanels)
        {
            if (panel != null && panel.activeInHierarchy)
                return true;
        }
        return false;
    }

    public void PauseGame()
    {
        if (_isTransitioning) return;

        _isPaused = true;

        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (firstPersonController != null)
        {
            _wasControllerEnabledBeforePause = firstPersonController.enabled;
            firstPersonController.enabled = false;
        }

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (_isTransitioning) return;

        _isPaused = false;

        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (firstPersonController != null)
            firstPersonController.enabled = _wasControllerEnabledBeforePause && !IntroChairCutscene.IsCutsceneActive;

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OpenSettings()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
    }

    public void ReturnToMainMenu()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        StartCoroutine(LoadMainMenuRoutine());
    }

    private IEnumerator LoadMainMenuRoutine()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (loadingPanel != null)
            loadingPanel.SetActive(true);

        if (loadingProgressBar != null)
            loadingProgressBar.value = 0f;

        if (loadingPercentText != null)
            loadingPercentText.text = "0%";

        Time.timeScale = 1f;

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(mainMenuSceneName);
        asyncLoad.allowSceneActivation = false;

        float displayedProgress = 0f;

        while (asyncLoad.progress < 0.9f || displayedProgress < 0.99f)
        {
            float targetProgress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, Time.unscaledDeltaTime * 1.5f);

            if (loadingProgressBar != null)
                loadingProgressBar.value = displayedProgress;

            if (loadingPercentText != null)
                loadingPercentText.text = $"{Mathf.RoundToInt(displayedProgress * 100f)}%";

            yield return null;
        }

        if (loadingProgressBar != null)
            loadingProgressBar.value = 1f;

        if (loadingPercentText != null)
            loadingPercentText.text = "100%";

        asyncLoad.allowSceneActivation = true;
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("MasterVolume", value);
        PlayerPrefs.Save();
    }

    public void SetSensitivity(float value)
    {
        float clampedValue = Mathf.Clamp(value, 0.5f, 1.5f);
        PlayerPrefs.SetFloat("MouseSensitivity", clampedValue);
        PlayerPrefs.Save();

        if (firstPersonController != null)
            firstPersonController.RotationSpeed = _baseRotationSpeed * clampedValue;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private bool IsEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}