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

    private bool _isShoveling = false;
    private bool _hasCachedShovelPose = false;
    private Vector3 _shovelBaseLocalPos;
    private Quaternion _shovelBaseLocalRot;

    private void Awake()
    {
        _hoverOutline = GetComponent<HoverOutline>();
        _initialScale = transform.localScale;

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        if (holdFillImage != null)
            holdFillImage.fillAmount = 0f;
    }

    private void Update()
    {
        if (_isCleared) return;

        bool isHoldingShovel = playerPickup != null && shovelItem != null && playerPickup.IsHolding(shovelItem);
        bool isLookingAtTrash = _hoverOutline != null && _hoverOutline.IsHighlighted;
        bool isHoldingE = IsInteractHeld();

        // Якщо процес ще не почався — потрібен і погляд на сміття, і лопата, і натиснута E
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

        // Якщо процес вже йде — достатньо просто тримати E (наводитись знову не треба)
        if (isHoldingE && isHoldingShovel)
        {
            if (interactPromptObject != null && !interactPromptObject.activeSelf)
                interactPromptObject.SetActive(true);

            ProcessShoveling();
        }
        else
        {
            // Гравець відпустив E (або викинув лопату) — скидаємо прогрес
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

        if (holdFillImage != null)
            holdFillImage.fillAmount = 0f;
    }

    private void ResetTransformsSmoothly()
    {
        // Плавно повертаємо сміття у початковий Scale
        if (Vector3.Distance(transform.localScale, _initialScale) > 0.001f)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _initialScale, Time.deltaTime * scaleResetSpeed);
        }
        else
        {
            transform.localScale = _initialScale;
        }

        // Плавно повертаємо лопату у звичайне положення в руці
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

        // Поступове зменшення Scale на 1/3 на кожному етапі
        float startFactor = 1f - ((float)_currentStage / totalStages);
        float endFactor = 1f - ((float)(_currentStage + 1) / totalStages);
        transform.localScale = _initialScale * Mathf.Lerp(startFactor, endFactor, smoothT);

        // Заповнення іконки E
        if (holdFillImage != null)
            holdFillImage.fillAmount = (_currentStage + t) / totalStages;

        // Проста анімація лопати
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
                FinishClearing();
            }
            else
            {
                _inPause = true;
                _pauseTimer = 0f;
            }
        }
    }

    private void FinishClearing()
    {
        _isCleared = true;
        _isShoveling = false;
        _hasCachedShovelPose = false;

        // Звільняємо руку гравця і прибираємо лопату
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