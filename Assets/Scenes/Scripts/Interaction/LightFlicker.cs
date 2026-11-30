using UnityEngine;

[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    [Header("Яскравість")]
    [SerializeField] private float minIntensity = 0.1f;
    [SerializeField] private float maxIntensity = 2f;

    [Header("Частота блимання (в секундах)")]
    [SerializeField] private float minDelay = 0.05f;
    [SerializeField] private float maxDelay = 0.25f;

    [Tooltip("Плавність переходу (0 = різке перемикання, вище = плавніше)")]
    [SerializeField] private float smoothSpeed = 0f;

    private Light _light;
    private float _targetIntensity;
    private float _timer;

    private void Awake()
    {
        _light = GetComponent<Light>();
        _targetIntensity = maxIntensity;
    }

    private void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer <= 0f)
        {
            _targetIntensity = Random.Range(minIntensity, maxIntensity);
            _timer = Random.Range(minDelay, maxDelay);
        }

        if (smoothSpeed > 0f)
            _light.intensity = Mathf.Lerp(_light.intensity, _targetIntensity, Time.deltaTime * smoothSpeed);
        else
            _light.intensity = _targetIntensity;
    }
}