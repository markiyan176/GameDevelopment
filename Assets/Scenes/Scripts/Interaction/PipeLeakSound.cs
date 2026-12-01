using System.Collections;
using UnityEngine;

public class PipeLeakSound : MonoBehaviour
{
    [Header("Звук прориву")]
    [SerializeField] private AudioClip leakClip;
    [SerializeField] [Range(0f, 1f)] private float volume = 0.5f;

    [Header("Плавна поява та перекриття циклу (сек)")]
    [SerializeField] private float fadeInDuration = 0.25f;
    [Tooltip("За скільки секунд до кінця файлу почнеться наступне коло")]
    [SerializeField] private float loopOverlapSeconds = 0.5f;

    [Header("3D налаштування звуку")]
    [SerializeField] [Range(0f, 1f)] private float spatialBlend = 1f;
    [SerializeField] private float minDistance = 1f;
    [SerializeField] private float maxDistance = 12f;

    private AudioSource _sourceA;
    private AudioSource _sourceB;
    private AudioSource _currentSource;

    private Coroutine _loopCoroutine;
    private Coroutine _fadeCoroutine;
    private float _masterFade = 0f;

    private void Awake()
    {
        _sourceA = CreateAudioSource();
        _sourceB = CreateAudioSource();
        _currentSource = _sourceA;
    }

    private AudioSource CreateAudioSource()
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = spatialBlend;
        src.minDistance = minDistance;
        src.maxDistance = maxDistance;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.volume = 0f;
        return src;
    }

    private void OnEnable()
    {
        if (leakClip == null) return;

        _masterFade = 0f;
        _sourceA.Stop();
        _sourceB.Stop();
        _sourceA.volume = 0f;
        _sourceB.volume = 0f;

        _loopCoroutine = StartCoroutine(OverlapLoopRoutine(leakClip, loopOverlapSeconds));
        _fadeCoroutine = StartCoroutine(FadeInRoutine(fadeInDuration));
    }

    private void OnDisable()
    {
        if (_loopCoroutine != null)
        {
            StopCoroutine(_loopCoroutine);
            _loopCoroutine = null;
        }

        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }

        if (_sourceA != null)
        {
            _sourceA.Stop();
            _sourceA.volume = 0f;
        }

        if (_sourceB != null)
        {
            _sourceB.Stop();
            _sourceB.volume = 0f;
        }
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
                    t += Time.deltaTime;
                    float k = t / safeOverlap;
                    _currentSource.volume = k * volume * _masterFade;
                    prevSource.volume = (1f - k) * volume * _masterFade;
                    yield return null;
                }

                prevSource.Stop();
                prevSource.volume = 0f;
            }
            else
            {
                _currentSource.volume = volume * _masterFade;
            }

            float elapsed = safeOverlap;
            while (elapsed < waitTime)
            {
                elapsed += Time.deltaTime;
                _currentSource.volume = volume * _masterFade;
                yield return null;
            }
        }
    }

    private IEnumerator FadeInRoutine(float duration)
    {
        if (duration <= 0.01f)
        {
            _masterFade = 1f;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _masterFade = Mathf.Lerp(0f, 1f, elapsed / duration);
            yield return null;
        }

        _masterFade = 1f;
    }
}