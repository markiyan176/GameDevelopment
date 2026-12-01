using System.Collections.Generic;
using UnityEngine;

public class RoomFloodController : MonoBehaviour
{
    [Header("Об'єкт води та рівні висоти (Y)")]
    [SerializeField] private Transform waterPlane;
    [SerializeField] private float minWaterY = -0.1f; // Нижче підлоги
    [SerializeField] private float maxWaterY = 2.2f;  // Рівень стелі / утоплення

    [Header("Прориви (ті самі 4 LeakPoint)")]
    [SerializeField] private List<GameObject> leakPoints = new List<GameObject>();

    [Header("Швидкість")]
    [SerializeField] private float riseSpeedPerLeak = 0.03f; // Метрів/сек за 1 активний прорив
    [SerializeField] private float drainSpeed = 0.05f;       // Швидкість спаду, коли всі труби закручені (0 = не спадає)

    [Header("Анімація хвиль (по колу)")]
    [SerializeField] private Renderer waterRenderer;
    [SerializeField] private Renderer undersideWaterRenderer;
    [SerializeField] private float rippleSpeed = 1.2f;   // Швидкість обертання по колу
    [SerializeField] private float rippleRadius = 0.05f; // Радіус коливань (чим менше, тим ніжніші хвилі)

    [Header("Підводний звук та ізоляція інших звуків")]
    [Tooltip("Опціонально: якщо не задано, візьметься Camera.main або AudioListener")]
    [SerializeField] private Transform underwaterTarget;
    [SerializeField] private AudioClip underwaterSound;
    [SerializeField, Range(0f, 1f)] private float underwaterSoundVolume = 0.8f;
    [Tooltip("Загальна гучність усіх інших звуків у грі під водою (0 = повна тиша, окрім підводного звуку)")]
    [SerializeField, Range(0f, 1f)] private float underwaterMasterVolume = 0.15f;
    [SerializeField] private float underwaterFadeDuration = 0.25f;

    private float _currentY;
    private bool _forceCutsceneFlood = false;
    private float _cutsceneRiseSpeed = 0f;

    private AudioSource _underwaterSource;
    private bool _wasUnderwater = false;
    private bool _isFadingMaster = false;
    private float _baseVolumeBeforeDive = 1f;
    private float _currentMasterScale = 1f;
    private float _currentUnderwaterGain = 0f;

    private void Awake()
    {
        _underwaterSource = gameObject.AddComponent<AudioSource>();
        _underwaterSource.playOnAwake = false;
        _underwaterSource.loop = true;
        _underwaterSource.spatialBlend = 0f;
        _underwaterSource.ignoreListenerVolume = true;
        _underwaterSource.volume = 0f;

        _currentY = minWaterY;
        ApplyWaterHeight();
    }

    private void Start()
    {
        _baseVolumeBeforeDive = Mathf.Clamp01(AudioListener.volume);
        _currentMasterScale = 1f;
        _currentUnderwaterGain = 0f;
        _wasUnderwater = false;
        _isFadingMaster = false;

        if (_underwaterSource != null)
        {
            _underwaterSource.volume = 0f;
            _underwaterSource.Stop();
        }
    }

    private void OnDisable()
    {
        RestoreNormalAudioImmediate();
    }

    private void OnDestroy()
    {
        RestoreNormalAudioImmediate();
    }

    private void Update()
    {
        int activeLeaks = CountActiveLeaks();

        if (_forceCutsceneFlood)
        {
            _currentY += _cutsceneRiseSpeed * Time.deltaTime;
        }
        else
        {
            if (activeLeaks > 0)
                _currentY += activeLeaks * riseSpeedPerLeak * Time.deltaTime;
            else if (drainSpeed > 0f)
                _currentY -= drainSpeed * Time.deltaTime;
        }

        _currentY = Mathf.Clamp(_currentY, minWaterY, maxWaterY);
        ApplyWaterHeight();
        AnimateRipples();
        UpdateUnderwaterAudio();
    }

    public bool IsDrained => _currentY <= minWaterY + 0.01f;

    private bool IsTargetUnderwater()
    {
        if (waterPlane == null) return false;

        // Якщо вода ще на мінімальному рівні (фактично відсутня) — під водою бути не можемо
        if (_currentY <= minWaterY + 0.02f) return false;

        Transform target = underwaterTarget;
        if (target == null && Camera.main != null)
            target = Camera.main.transform;

        if (target == null)
        {
            AudioListener listener = FindObjectOfType<AudioListener>();
            if (listener != null) target = listener.transform;
        }

        if (target == null) return false;

        float waterWorldY = waterPlane.position.y;
        return target.position.y < waterWorldY;
    }

    private void UpdateUnderwaterAudio()
    {
        bool isUnderwater = IsTargetUnderwater();

        if (isUnderwater && !_wasUnderwater)
        {
            _baseVolumeBeforeDive = Mathf.Clamp01(AudioListener.volume);
            _wasUnderwater = true;
            _isFadingMaster = true;

            if (underwaterSound != null && _underwaterSource != null)
            {
                _underwaterSource.clip = underwaterSound;
                if (!_underwaterSource.isPlaying)
                    _underwaterSource.Play();
            }
        }
        else if (!isUnderwater && _wasUnderwater)
        {
            _wasUnderwater = false;
            _isFadingMaster = true;
        }

        float targetMasterScale = isUnderwater ? underwaterMasterVolume : 1f;
        float targetUnderwaterGain = isUnderwater ? 1f : 0f;

        float step = underwaterFadeDuration > 0.001f
            ? Time.unscaledDeltaTime / underwaterFadeDuration
            : 1f;

        _currentMasterScale = Mathf.MoveTowards(_currentMasterScale, targetMasterScale, step);
        _currentUnderwaterGain = Mathf.MoveTowards(_currentUnderwaterGain, targetUnderwaterGain, step);

        if (_underwaterSource != null)
        {
            _underwaterSource.volume = underwaterSoundVolume * _currentUnderwaterGain;
            if (!isUnderwater && _currentUnderwaterGain <= 0.001f && _underwaterSource.isPlaying)
                _underwaterSource.Stop();
        }

        if (_isFadingMaster)
        {
            AudioListener.volume = Mathf.Clamp01(_baseVolumeBeforeDive * _currentMasterScale);

            if (!isUnderwater && Mathf.Abs(_currentMasterScale - 1f) <= 0.0001f)
            {
                _currentMasterScale = 1f;
                AudioListener.volume = _baseVolumeBeforeDive;
                _isFadingMaster = false;
            }
        }
    }

    private void RestoreNormalAudioImmediate()
    {
        if (_isFadingMaster || _wasUnderwater)
            AudioListener.volume = _baseVolumeBeforeDive;

        _wasUnderwater = false;
        _isFadingMaster = false;
        _currentMasterScale = 1f;
        _currentUnderwaterGain = 0f;

        if (_underwaterSource != null && _underwaterSource.isPlaying)
        {
            _underwaterSource.Stop();
            _underwaterSource.volume = 0f;
        }
    }

    private int CountActiveLeaks()
    {
        int count = 0;
        foreach (GameObject leak in leakPoints)
        {
            if (leak != null && leak.activeInHierarchy)
                count++;
        }
        return count;
    }

    private void ApplyWaterHeight()
    {
        if (waterPlane == null) return;

        Vector3 pos = waterPlane.localPosition;
        pos.y = _currentY;
        waterPlane.localPosition = pos;
    }

    private void AnimateRipples()
    {
        float angle = Time.time * rippleSpeed;
        Vector2 offset = new Vector2(
            Mathf.Cos(angle) * rippleRadius + rippleRadius,
            Mathf.Sin(angle) * rippleRadius + rippleRadius
        );

        if (waterRenderer != null)
            waterRenderer.material.mainTextureOffset = offset;

        if (undersideWaterRenderer != null)
            undersideWaterRenderer.material.mainTextureOffset = offset;
    }

    public void SetCutsceneRiseSpeed(float newRiseSpeedPerLeak)
    {
        _forceCutsceneFlood = true;
        _cutsceneRiseSpeed = newRiseSpeedPerLeak;
    }
}