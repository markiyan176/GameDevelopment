using UnityEngine;
using UnityEngine.UI;

public class UnderwaterUI : MonoBehaviour
{
    [Header("Посилання на сцену")]
    [SerializeField] private Transform playerCamera; // Main Camera або PlayerCameraRoot
    [SerializeField] private Transform waterPlane;   // Об'єкт FloodWater

    [Header("UI елементи")]
    [SerializeField] private GameObject underwaterPanel;
    [SerializeField] private CanvasGroup underwaterCanvasGroup;
    [SerializeField] private Slider oxygenSlider;
    [SerializeField] private float fadeSpeed = 5f;

    [Header("Кисень")]
    [SerializeField] private float maxOxygen = 10f;
    [SerializeField] private float oxygenRecoverySpeed = 3f;

    [Header("Дизайн шкали кисню")]
    [SerializeField] private Image oxygenFillImage; // Перетягни сюди об'єкт Fill
    [SerializeField] private Color normalColor = new Color(0.55f, 0.85f, 1f, 0.9f);
    [SerializeField] private Color lowColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private float lowOxygenThreshold = 0.3f;
    [SerializeField] private float lowPulseSpeed = 8f;

    [Header("Смерть від нестачі кисню")]
    [SerializeField] private OxygenDeathHandler oxygenDeathHandler;

    private float _currentOxygen;
    private bool _isDrowned;

    private void Awake()
    {
        if (underwaterCanvasGroup != null)
            underwaterCanvasGroup.alpha = 0f;

        if (underwaterPanel != null)
            underwaterPanel.SetActive(true);

        _currentOxygen = maxOxygen;
        _isDrowned = false;

        if (oxygenSlider != null)
            oxygenSlider.value = 1f;
    }

    private void Update()
    {
        if (playerCamera == null || waterPlane == null) return;

        bool isUnderwater = waterPlane.gameObject.activeInHierarchy &&
                            playerCamera.position.y < waterPlane.position.y;

        // 1. Плавна поява / зникнення інтерфейсу
        if (underwaterCanvasGroup != null)
        {
            float targetAlpha = isUnderwater ? 1f : 0f;
            underwaterCanvasGroup.alpha = Mathf.MoveTowards(
                underwaterCanvasGroup.alpha,
                targetAlpha,
                fadeSpeed * Time.deltaTime
            );
        }

        // 2. Логіка кисню (після смерті більше не відновлюємо)
        if (!_isDrowned)
        {
            if (isUnderwater)
            {
                _currentOxygen -= Time.deltaTime;
                if (_currentOxygen <= 0f)
                {
                    _currentOxygen = 0f;
                    OnDrowned();
                }
            }
            else
            {
                _currentOxygen = Mathf.Min(maxOxygen, _currentOxygen + oxygenRecoverySpeed * Time.deltaTime);
            }
        }

        float ratio = _currentOxygen / maxOxygen;

        if (oxygenSlider != null)
            oxygenSlider.value = ratio;

        if (oxygenFillImage != null)
        {
            if (ratio <= lowOxygenThreshold)
            {
                float pulse = (Mathf.Sin(Time.time * lowPulseSpeed) + 1f) * 0.5f;
                oxygenFillImage.color = Color.Lerp(lowColor * 0.6f, lowColor, pulse);
            }
            else
            {
                oxygenFillImage.color = Color.Lerp(lowColor, normalColor, (ratio - lowOxygenThreshold) / (1f - lowOxygenThreshold));
            }
        }
    }

    public void ForceClearUnderwater()
    {
        _currentOxygen = maxOxygen;
        _isDrowned = false;

        if (underwaterCanvasGroup != null)
            underwaterCanvasGroup.alpha = 0f;

        if (oxygenSlider != null)
            oxygenSlider.value = 1f;
    }

    private void OnDrowned()
    {
        if (_isDrowned) return;
        _isDrowned = true;

        if (oxygenDeathHandler != null)
            oxygenDeathHandler.TriggerDrowningDeath();
    }
}