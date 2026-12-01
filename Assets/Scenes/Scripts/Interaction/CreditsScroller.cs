using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CreditsScroller : MonoBehaviour
{
    [Header("Елементи титрів")]
    [SerializeField] private RectTransform creditsTextRect;
    [SerializeField] private Image backgroundImage;

    [Header("Плавна поява фону на старті")]
    [SerializeField] private float fadeInWhiteDuration = 1.0f;

    [Header("Налаштування руху")]
    [Tooltip("Скільки секунд титри їдуть знизу вгору")]
    [SerializeField] private float scrollDuration = 12f;
    [Tooltip("Запас знизу за межами екрана на старті")]
    [SerializeField] private float startOffset = 40f;
    [Tooltip("Запас зверху за межами екрана на фініші (збільш, якщо текст зупиняється рано)")]
    [SerializeField] private float endOffset = 150f;

    [Header("Затемнення в чорний")]
    [Tooltip("За скільки секунд ДО кінця руху починати затемнення (0 = після зупинки титрів)")]
    [SerializeField] private float fadeStartBeforeEnd = 1.5f;
    [SerializeField] private float fadeToBlackDuration = 1.5f;
    [SerializeField] private float holdBlackBeforeMenu = 0.4f;

    [Header("Фонова музика")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip creditsMusic;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;
    [SerializeField] private float musicFadeInDuration = 3.5f;
    [SerializeField] private float musicFadeOutDuration = 3.5f;
    [SerializeField] private bool loopMusic = true;

    [Header("Перехід у головне меню")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private RectTransform _panelRect;
    private Coroutine _musicFadeCoroutine;

    private void Awake()
    {
        _panelRect = GetComponent<RectTransform>();
        if (backgroundImage == null)
            backgroundImage = GetComponent<Image>();

        if (musicSource == null)
            musicSource = GetComponent<AudioSource>();

        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
        }
    }

    private void OnEnable()
    {
        StartCoroutine(PlayCreditsRoutine());
    }

    private void OnDisable()
    {
        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
            _musicFadeCoroutine = null;
        }

        if (musicSource != null && musicSource.isPlaying)
            musicSource.Stop();
    }

    private void StartCreditsMusic()
    {
        if (musicSource == null || creditsMusic == null) return;

        musicSource.clip = creditsMusic;
        musicSource.loop = loopMusic;
        musicSource.volume = 0f;
        musicSource.Play();

        if (_musicFadeCoroutine != null)
            StopCoroutine(_musicFadeCoroutine);

        _musicFadeCoroutine = StartCoroutine(FadeMusicRoutine(musicVolume, musicFadeInDuration, stopAfterFade: false));
    }

    private Coroutine StartMusicFadeOut()
    {
        if (musicSource == null || !musicSource.isPlaying) return null;

        if (_musicFadeCoroutine != null)
            StopCoroutine(_musicFadeCoroutine);

        _musicFadeCoroutine = StartCoroutine(FadeMusicRoutine(0f, musicFadeOutDuration, stopAfterFade: true));
        return _musicFadeCoroutine;
    }

    private IEnumerator FadeMusicRoutine(float targetVolume, float duration, bool stopAfterFade)
    {
        float startVolume = musicSource.volume;

        if (duration <= 0.01f)
        {
            musicSource.volume = targetVolume;
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Smootherstep (крива 5-го порядку) для максимально м'якого старту й затихання
                float smoothT = t * t * t * (t * (6f * t - 15f) + 10f);
                musicSource.volume = Mathf.Lerp(startVolume, targetVolume, smoothT);
                yield return null;
            }
            musicSource.volume = targetVolume;
        }

        if (stopAfterFade)
            musicSource.Stop();

        _musicFadeCoroutine = null;
    }

    private IEnumerator PlayCreditsRoutine()
    {
        // Запускаємо плавну появу музики одразу зі стартом титрів
        StartCreditsMusic();

        // Ховаємо текст за нижню межу до першого кадру, щоб не блимав по центру
        if (creditsTextRect != null)
        {
            Vector2 hiddenPos = creditsTextRect.anchoredPosition;
            hiddenPos.y = -10000f;
            creditsTextRect.anchoredPosition = hiddenPos;
        }

        // Плавна поява білого фону на старті
        if (backgroundImage != null)
        {
            Color startColor = Color.white;
            startColor.a = fadeInWhiteDuration > 0f ? 0f : 1f;
            backgroundImage.color = startColor;

            if (fadeInWhiteDuration > 0f)
            {
                float fadeElapsed = 0f;
                float fadeDur = Mathf.Max(0.01f, fadeInWhiteDuration);
                while (fadeElapsed < fadeDur)
                {
                    fadeElapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fadeElapsed / fadeDur));
                    Color c = Color.white;
                    c.a = t;
                    backgroundImage.color = c;
                    yield return null;
                }
                backgroundImage.color = Color.white;
            }
        }

        yield return null;
        Canvas.ForceUpdateCanvases();

        Coroutine fadeRoutine = null;
        Coroutine musicFadeOutRoutine = null;

        if (creditsTextRect != null && _panelRect != null)
        {
            TMP_Text tmp = creditsTextRect.GetComponent<TMP_Text>();
            if (tmp != null)
                tmp.ForceMeshUpdate();

            float panelHeight = _panelRect.rect.height;
            float textHeight = tmp != null
                ? Mathf.Max(creditsTextRect.rect.height, tmp.preferredHeight)
                : creditsTextRect.rect.height;

            float startY = -(panelHeight * 0.5f) - (textHeight * 0.5f) - startOffset;
            float endY = (panelHeight * 0.5f) + (textHeight * 0.5f) + endOffset;

            Vector2 pos = creditsTextRect.anchoredPosition;
            pos.y = startY;
            creditsTextRect.anchoredPosition = pos;

            float duration = Mathf.Max(0.01f, scrollDuration);
            float fadeTriggerTime = Mathf.Max(0f, duration - Mathf.Max(0f, fadeStartBeforeEnd));

            // Рахуємо, скільки часу ще триватиме сцена після кінця прокрутки, щоб музика згасла рівно перед меню
            float postScrollTime = Mathf.Max(0f, fadeToBlackDuration - Mathf.Max(0f, fadeStartBeforeEnd))
                                 + Mathf.Max(0f, holdBlackBeforeMenu);
            float musicFadeOutTriggerTime = Mathf.Max(0f, duration + postScrollTime - Mathf.Max(0f, musicFadeOutDuration));

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                pos = creditsTextRect.anchoredPosition;
                pos.y = Mathf.Lerp(startY, endY, t);
                creditsTextRect.anchoredPosition = pos;

                // Запускаємо затемнення у потрібний момент ще під час руху
                if (fadeRoutine == null && elapsed >= fadeTriggerTime)
                    fadeRoutine = StartCoroutine(FadeToBlackRoutine());

                // Запускаємо плавне затихання музики заздалегідь
                if (musicFadeOutRoutine == null && elapsed >= musicFadeOutTriggerTime)
                    musicFadeOutRoutine = StartMusicFadeOut();

                yield return null;
            }
        }

        // Якщо затемнення ще не стартувало — запускаємо зараз і чекаємо завершення
        if (fadeRoutine == null)
            fadeRoutine = StartCoroutine(FadeToBlackRoutine());

        if (musicFadeOutRoutine == null)
            musicFadeOutRoutine = StartMusicFadeOut();

        yield return fadeRoutine;

        if (holdBlackBeforeMenu > 0f)
            yield return new WaitForSeconds(holdBlackBeforeMenu);

        // Гарантуємо, що музика повністю дограла затихання перед зміною сцени
        if (musicFadeOutRoutine != null)
            yield return musicFadeOutRoutine;

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (!string.IsNullOrEmpty(mainMenuSceneName))
            SceneManager.LoadScene(mainMenuSceneName);
    }

    private IEnumerator FadeToBlackRoutine()
    {
        if (backgroundImage == null) yield break;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeToBlackDuration);
        Color initialColor = backgroundImage.color;
        initialColor.a = 1f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            backgroundImage.color = Color.Lerp(initialColor, Color.black, t);
            yield return null;
        }

        backgroundImage.color = Color.black;
    }
}