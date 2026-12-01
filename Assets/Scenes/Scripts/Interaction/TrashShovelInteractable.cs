using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(HoverOutline))]
public class TrashShovelInteractable : MonoBehaviour
{
    [Header("Посилання на гравця та лопату")]
    [SerializeField] private PlayerPickup playerPickup;
    [SerializeField] private PickableItem shovelItem;

    [Header("UI підказка та заповнення E")]
    [Tooltip("Об'єкт підказки 'E' (наприклад, TutorialPanel або його дублікат)")]
    [SerializeField] private GameObject interactPromptObject;
    [Tooltip("Image з типом Filled (HoldFilled)")]
    [SerializeField] private Image holdFillImage;

    [Header("Звук під час утримання E")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip holdSound;
    [Tooltip("Інтервал між повтореннями звуку (сек), поки затиснута E")]
    [SerializeField] private float soundInterval = 0.35f;
    [Tooltip("Чи грати звук під час короткої паузи між етапами")]
    [SerializeField] private bool playSoundDuringPause = false;

    [Header("Налаштування 3 етапів прибирання")]
    [SerializeField] private int totalStages = 3;
    [Tooltip("Тривалість одного зачерпування (зменшення на 1/3)")]
    [SerializeField] private float scoopDuration = 0.7f;
    [Tooltip("Коротка пауза між етапами")]
    [SerializeField] private float stagePauseDuration = 0.35f;
    [Tooltip("Швидкість повернення сміття в початковий розмір при відпусканні E")]
    [SerializeField] private float scaleResetSpeed = 8f;

    [Header("Анімація лопати (локальний зсув у руці)")]
    [SerializeField] private Vector3 scoopPositionOffset = new Vector3(0f, -0.12f, 0.22f);
    [SerializeField] private Vector3 scoopRotationOffset = new Vector3(32f, 0f, -10f);
    [SerializeField] private float shovelReturnSpeed = 10f;

    private HoverOutline _hoverOutline;
    private Vector3 _initialScale;

    private int _currentStage = 0;
    private float _stageTimer = 0f;
    private bool _inPause = false;
    private float _pauseTimer = 0f;
    private bool _isCleared = false;
    private bool _isFinishing = false;

    private float _soundTimer = 0f;
    private float _lastSoundPlayTime = -999f;

    private bool _isShoveling = false;
    private bool _hasCachedShovelPose = false;
    private Vector3 _shovelBaseLocalPos;
    private Quaternion _shovelBaseLocalRot;

    private void Awake()
    {
        _hoverOutline = GetComponent<HoverOutline>();
        _initialScale = transform.localScale;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        if (holdFillImage != null)
            holdFillImage.fillAmount = 0f;
    }

    private void Update()
    {
        if (_isCleared || _isFinishing) return;

        bool isHoldingShovel = playerPickup != null && shovelItem != null && playerPickup.IsHolding(shovelItem);
        bool isLookingAtTrash = _hoverOutline != null && _hoverOutline.IsHighlighted;
        bool isHoldingE = IsInteractHeld();

        if (!_isShoveling)
        {
            bool canStart = isHoldingShovel && isLookingAtTrash;

            if (interactPromptObject != null && interactPromptObject.activeSelf != canStart)
                interactPromptObject.SetActive(canStart);

            if (canStart && isHoldingE)
            {
                StartShoveling();
            }
            else
            {
                ResetTransformsSmoothly();
            }
            return;
        }

        if (isHoldingE && isHoldingShovel)
        {
            if (interactPromptObject != null && !interactPromptObject.activeSelf)
                interactPromptObject.SetActive(true);

            ProcessHoldSound();
            ProcessShoveling();
        }
        else
        {
            CancelShoveling();
        }
    }

    private void StartShoveling()
    {
        _isShoveling = true;
        _currentStage = 0;
        _stageTimer = 0f;
        _inPause = false;
        _pauseTimer = 0f;
        _soundTimer = 0f;
        transform.localScale = _initialScale;

        if (shovelItem != null && !_hasCachedShovelPose)
        {
            _shovelBaseLocalPos = shovelItem.transform.localPosition;
            _shovelBaseLocalRot = shovelItem.transform.localRotation;
            _hasCachedShovelPose = true;
        }
    }

    private void CancelShoveling()
    {
        _isShoveling = false;
        _currentStage = 0;
        _stageTimer = 0f;
        _inPause = false;
        _pauseTimer = 0f;
        _soundTimer = 0f;

        if (holdFillImage != null)
            holdFillImage.fillAmount = 0f;
    }

    private void ProcessHoldSound()
    {
        if (audioSource == null || holdSound == null) return;
        if (_inPause && !playSoundDuringPause) return;

        _soundTimer -= Time.deltaTime;
        if (_soundTimer <= 0f)
        {
            TriggerSound();
            _soundTimer = Mathf.Max(0.05f, soundInterval);
        }
    }

    private void TriggerSound()
    {
        if (audioSource == null || holdSound == null) return;

        audioSource.PlayOneShot(holdSound);
        _lastSoundPlayTime = Time.time;
    }

    private void ResetTransformsSmoothly()
    {
        if (Vector3.Distance(transform.localScale, _initialScale) > 0.001f)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _initialScale, Time.deltaTime * scaleResetSpeed);
        }
        else
        {
            transform.localScale = _initialScale;
        }

        if (_hasCachedShovelPose && shovelItem != null)
        {
            Transform shovelTr = shovelItem.transform;
            shovelTr.localPosition = Vector3.Lerp(shovelTr.localPosition, _shovelBaseLocalPos, Time.deltaTime * shovelReturnSpeed);
            shovelTr.localRotation = Quaternion.Slerp(shovelTr.localRotation, _shovelBaseLocalRot, Time.deltaTime * shovelReturnSpeed);

            if (Vector3.Distance(shovelTr.localPosition, _shovelBaseLocalPos) < 0.002f)
            {
                shovelTr.localPosition = _shovelBaseLocalPos;
                shovelTr.localRotation = _shovelBaseLocalRot;
                _hasCachedShovelPose = false;
            }
        }
    }

    private void ProcessShoveling()
    {
        if (_inPause)
        {
            _pauseTimer += Time.deltaTime;

            if (_hasCachedShovelPose && shovelItem != null)
            {
                shovelItem.transform.localPosition = Vector3.Lerp(
                    shovelItem.transform.localPosition, _shovelBaseLocalPos, Time.deltaTime * shovelReturnSpeed);
                shovelItem.transform.localRotation = Quaternion.Slerp(
                    shovelItem.transform.localRotation, _shovelBaseLocalRot, Time.deltaTime * shovelReturnSpeed);
            }

            if (_pauseTimer >= stagePauseDuration)
            {
                _inPause = false;
                _pauseTimer = 0f;
            }
            return;
        }

        _stageTimer += Time.deltaTime;
        float t = Mathf.Clamp01(_stageTimer / scoopDuration);
        float smoothT = Mathf.SmoothStep(0f, 1f, t);

        float startFactor = 1f - ((float)_currentStage / totalStages);
        float endFactor = 1f - ((float)(_currentStage + 1) / totalStages);
        transform.localScale = _initialScale * Mathf.Lerp(startFactor, endFactor, smoothT);

        if (holdFillImage != null)
            holdFillImage.fillAmount = (_currentStage + t) / totalStages;

        if (_hasCachedShovelPose && shovelItem != null)
        {
            float swing = Mathf.Sin(t * Mathf.PI);
            shovelItem.transform.localPosition = _shovelBaseLocalPos + scoopPositionOffset * swing;
            shovelItem.transform.localRotation = _shovelBaseLocalRot * Quaternion.Euler(scoopRotationOffset * swing);
        }

        if (_stageTimer >= scoopDuration)
        {
            _currentStage++;
            _stageTimer = 0f;

            if (_currentStage >= totalStages)
            {
                StartCoroutine(FinishClearingRoutine());
            }
            else
            {
                _inPause = true;
                _pauseTimer = 0f;
            }
        }
    }

    private IEnumerator FinishClearingRoutine()
    {
        _isFinishing = true;
        _isShoveling = false;
        _hasCachedShovelPose = false;

        // Гарантуємо, що останній звук прозвучить на фіналі, якщо він ще не грає
        float remainingSoundTime = 0f;
        if (audioSource != null && holdSound != null)
        {
            float elapsedSinceLastPlay = Time.time - _lastSoundPlayTime;
            if (elapsedSinceLastPlay >= holdSound.length)
            {
                TriggerSound();
                remainingSoundTime = holdSound.length;
            }
            else
            {
                remainingSoundTime = Mathf.Max(0f, holdSound.length - elapsedSinceLastPlay);
            }
        }

        // Відпускаємо лопату та ховаємо UI одразу, щоб гравець бачив завершення дії
        if (shovelItem != null)
        {
            if (playerPickup != null)
                playerPickup.ReleaseItem(shovelItem);

            shovelItem.gameObject.SetActive(false);
        }

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        if (holdFillImage != null)
            holdFillImage.fillAmount = 0f;

        if (_hoverOutline != null)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }

        // Ховаємо рендерери й колайдери сміття, але сам об'єкт залишаємо увімкненим до кінця звуку
        foreach (Renderer rend in GetComponentsInChildren<Renderer>())
            rend.enabled = false;

        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        if (remainingSoundTime > 0f)
            yield return new WaitForSeconds(remainingSoundTime);

        _isCleared = true;
        _isFinishing = false;
        gameObject.SetActive(false);
    }

    private bool IsInteractHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.isPressed)
            return true;
#endif
        return Input.GetKey(KeyCode.E);
    }
}