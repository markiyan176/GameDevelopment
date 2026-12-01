using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Назва ігрової сцени")]
    [SerializeField] private string gameSceneName = "SampleScene";

    [Header("Панелі меню")]
    [SerializeField] private GameObject menuBackground;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Загрузочний екран")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private Slider loadingProgressBar;
    [SerializeField] private TMP_Text loadingPercentText; // необов'язково

    [Header("Налаштування (Settings)")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Slider sensitivitySlider;

    [Header("Фонова музика")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;
    [SerializeField] private float musicFadeInDuration = 1.5f;
    [SerializeField] private float musicFadeOutDuration = 1.0f;
    [Tooltip("За скільки секунд до кінця треку почнеться накладання наступного кола")]
    [SerializeField] private float loopOverlapSeconds = 1.0f;

    [Header("Звук кнопок")]
    [SerializeField] private AudioClip buttonClickSound;
    [SerializeField, Range(0f, 1f)] private float buttonClickVolume = 1f;

    private AudioSource _sourceA;
    private AudioSource _sourceB;
    private AudioSource _currentSource;
    private AudioSource _sfxSource;

    private Coroutine _loopCoroutine;
    private Coroutine _fadeCoroutine;
    private float _masterFade = 0f;
    private bool _isTransitioning = false;

    private void Awake()
    {
        _sourceA = CreateAudioSource();
        _sourceB = CreateAudioSource();
        _currentSource = _sourceA;

        _sfxSource = CreateAudioSource();
        _sfxSource.volume = 1f;
    }

    private AudioSource CreateAudioSource()
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        src.volume = 0f;
        return src;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Вмикаємо фон меню, навіть якщо він був вимкнений у редакторі
        if (menuBackground != null)
            menuBackground.SetActive(true);

        // Завантажуємо збережену гучність (0..1, за замовчуванням 1 = 100%)
        float savedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("MasterVolume", 1f));
        AudioListener.volume = savedVolume;
        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.value = savedVolume;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        // Завантажуємо множник чутливості (0.5 = -50%, 1.0 = дефолт, 1.5 = +50%)
        float savedSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("MouseSensitivity", 1f), 0.5f, 1.5f);
        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.5f;
            sensitivitySlider.maxValue = 1.5f;
            sensitivitySlider.value = savedSensitivity;
            sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        }

        if (loadingPanel != null)
            loadingPanel.SetActive(false);

        BindAllButtonsSound();
        ShowMainMenu();
        StartMenuMusic();
    }

    private void BindAllButtonsSound()
    {
        // Знаходимо всі Button у сцені, включно з вимкненими панелями (Slider не зачіпає)
        Button[] allButtons = FindObjectsOfType<Button>(true);
        for (int i = 0; i < allButtons.Length; i++)
        {
            if (allButtons[i] != null)
                allButtons[i].onClick.AddListener(PlayButtonClickSound);
        }
    }

    public void PlayButtonClickSound()
    {
        if (_sfxSource != null && buttonClickSound != null)
            _sfxSource.PlayOneShot(buttonClickSound, buttonClickVolume);
    }

    private void StartMenuMusic()
    {
        if (menuMusic == null) return;

        _masterFade = 0f;
        _loopCoroutine = StartCoroutine(OverlapLoopRoutine(menuMusic, loopOverlapSeconds));
        _fadeCoroutine = StartCoroutine(FadeMasterRoutine(1f, musicFadeInDuration));
    }

    private IEnumerator OverlapLoopRoutine(AudioClip clip, float overlapSeconds)
    {
        float safeOverlap = Mathf.Clamp(overlapSeconds, 0f, clip.length * 0.45f);
        float waitTime = Mathf.Max(0.05f, clip.length - safeOverlap);

        while (true)
        {
            AudioSource nextSource = (_currentSource == _sourceA) ? _sourceB : _sourceA;
            AudioSource prevSource = _currentSource;
            _currentSource = nextSource;

            _currentSource.clip = clip;
            _currentSource.Play();

            if (safeOverlap > 0.01f && prevSource.isPlaying)
            {
                float t = 0f;
                while (t < safeOverlap)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / safeOverlap);
                    _currentSource.volume = k * musicVolume * _masterFade;
                    prevSource.volume = (1f - k) * musicVolume * _masterFade;
                    yield return null;
                }

                prevSource.Stop();
                prevSource.volume = 0f;
            }
            else
            {
                _currentSource.volume = musicVolume * _masterFade;
            }

            float elapsed = safeOverlap;
            while (elapsed < waitTime)
            {
                elapsed += Time.unscaledDeltaTime;
                _currentSource.volume = musicVolume * _masterFade;
                yield return null;
            }
        }
    }

    private IEnumerator FadeMasterRoutine(float targetFade, float duration)
    {
        float startFade = _masterFade;

        if (duration <= 0.01f)
        {
            _masterFade = targetFade;
            ApplyCurrentVolume();
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            _masterFade = Mathf.Lerp(startFade, targetFade, t);
            ApplyCurrentVolume();
            yield return null;
        }

        _masterFade = targetFade;
        ApplyCurrentVolume();
    }

    private void ApplyCurrentVolume()
    {
        if (_currentSource != null && _currentSource.isPlaying)
            _currentSource.volume = musicVolume * _masterFade;
    }

    private IEnumerator FadeOutMusicAndStop()
    {
        if (menuMusic == null) yield break;

        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);

        yield return StartCoroutine(FadeMasterRoutine(0f, musicFadeOutDuration));

        if (_loopCoroutine != null)
        {
            StopCoroutine(_loopCoroutine);
            _loopCoroutine = null;
        }

        if (_sourceA != null) _sourceA.Stop();
        if (_sourceB != null) _sourceB.Stop();
    }

    public void LoadLevelByIndex(int levelIndex)
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        PlayerPrefs.SetInt("SelectedLevel", levelIndex);
        PlayerPrefs.Save();

        StartCoroutine(LoadSceneWithFadeRoutine());
    }

    private IEnumerator LoadSceneWithFadeRoutine()
    {
        if (loadingPanel != null)
            loadingPanel.SetActive(true);

        if (loadingProgressBar != null)
            loadingProgressBar.value = 0f;

        if (loadingPercentText != null)
            loadingPercentText.text = "0%";

        // Запускаємо затихання музики паралельно із завантаженням сцени
        Coroutine musicFade = StartCoroutine(FadeOutMusicAndStop());

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(gameSceneName);
        asyncLoad.allowSceneActivation = false;

        float displayedProgress = 0f;

        // Unity вантажить сцену до 0.9, а останні 0.1 — це активація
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

        // Чекаємо, поки музика повністю дограє затихання
        yield return musicFade;

        asyncLoad.allowSceneActivation = true;
    }

    public void ShowMainMenu()
    {
        if (menuBackground != null) menuBackground.SetActive(true);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void OpenLevelSelect()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void OpenSettings()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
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
    }

    public void ExitGame()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        StartCoroutine(ExitWithFadeRoutine());
    }

    private IEnumerator ExitWithFadeRoutine()
    {
        yield return StartCoroutine(FadeOutMusicAndStop());
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}