using System.Collections;
using UnityEngine;

public class RoomAmbientManager : MonoBehaviour
{
    public static RoomAmbientManager Instance { get; private set; }

    private AudioSource _sourceA;
    private AudioSource _sourceB;
    private AudioSource _currentSource;

    private Coroutine _loopCoroutine;
    private Coroutine _fadeCoroutine;

    private AudioClip _activeClip;
    private float _masterFade = 0f;
    private float _targetVolume = 0.2f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        _sourceA = CreateAudioSource();
        _sourceB = CreateAudioSource();
        _currentSource = _sourceA;
    }

    private AudioSource CreateAudioSource()
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false; // Циклом керуємо самі, щоб робити ранній старт
        src.spatialBlend = 0f; // 2D фоновий звук
        src.volume = 0f;
        return src;
    }

    public void PlayRoomAmbient(AudioClip clip, float volume, float fadeInDuration, float overlapSeconds)
    {
        if (clip == null) return;

        _activeClip = clip;
        _targetVolume = Mathf.Clamp01(volume);

        if (_loopCoroutine != null)
            StopCoroutine(_loopCoroutine);

        _sourceA.Stop();
        _sourceB.Stop();

        _loopCoroutine = StartCoroutine(OverlapLoopRoutine(clip, overlapSeconds));

        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);

        _fadeCoroutine = StartCoroutine(FadeMasterRoutine(1f, fadeInDuration, stopAfterFade: false));
    }

    public void StopRoomAmbient(AudioClip clip, float fadeOutDuration)
    {
        // Якщо нова кімната вже ввімкнула свій звук — не перебиваємо його
        if (_activeClip != clip) return;

        _activeClip = null;

        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);

        _fadeCoroutine = StartCoroutine(FadeMasterRoutine(0f, fadeOutDuration, stopAfterFade: true));
    }

    private IEnumerator OverlapLoopRoutine(AudioClip clip, float overlapSeconds)
    {
        // Захист, щоб перекриття не було більшим за сам кліп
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
                // Плавний перехід між хвостом старого циклу і початком нового
                float t = 0f;
                while (t < safeOverlap)
                {
                    t += Time.deltaTime;
                    float k = t / safeOverlap;
                    _currentSource.volume = k * _targetVolume * _masterFade;
                    prevSource.volume = (1f - k) * _targetVolume * _masterFade;
                    yield return null;
                }
                prevSource.Stop();
                prevSource.volume = 0f;
            }
            else
            {
                _currentSource.volume = _targetVolume * _masterFade;
            }

            // Чекаємо до моменту, коли треба запускати наступний цикл
            float elapsed = safeOverlap;
            while (elapsed < waitTime)
            {
                elapsed += Time.deltaTime;
                _currentSource.volume = _targetVolume * _masterFade;
                yield return null;
            }
        }
    }

    private IEnumerator FadeMasterRoutine(float targetFade, float duration, bool stopAfterFade)
    {
        float startFade = _masterFade;

        if (duration <= 0.01f)
        {
            _masterFade = targetFade;
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _masterFade = Mathf.Lerp(startFade, targetFade, elapsed / duration);
                yield return null;
            }
            _masterFade = targetFade;
        }

        if (stopAfterFade)
        {
            if (_loopCoroutine != null)
            {
                StopCoroutine(_loopCoroutine);
                _loopCoroutine = null;
            }

            _sourceA.Stop();
            _sourceB.Stop();
            _sourceA.volume = 0f;
            _sourceB.volume = 0f;
        }
    }
}