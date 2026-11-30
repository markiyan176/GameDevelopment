using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using StarterAssets;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerTutorial : MonoBehaviour
{
    [Header("Гравець")]
    [SerializeField] private FirstPersonController firstPersonController;

    [Header("UI елементи")]
    [SerializeField] private CanvasGroup tutorialPanel;
    [SerializeField] private Image iconImage;
    [SerializeField] private Image holdFillImage;
    [SerializeField] private TMP_Text hintText;

    [Header("Іконки")]
    [SerializeField] private Sprite mouseIcon;
    [SerializeField] private Sprite wasdIcon;
    [SerializeField] private Sprite eKeyIcon;
    [SerializeField] private Sprite ctrlIcon;

    [Header("Налаштування")]
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float delayBetweenSteps = 0.4f;
    [SerializeField] private float requiredMouseMovement = 180f;
    [SerializeField] private float wasdHideDelay = 2f;
    [SerializeField] private float ctrlHideDelay = 1.5f;

    [Header("Параметри анімації")]
    [SerializeField] private float mouseSwingSpeed = 4f;
    [SerializeField] private float mouseSwingAmount = 25f;
    [Space(5)]
    [SerializeField] private float wasdPressSpeed = 8f;
    [SerializeField] private float wasdPressScaleAmount = 0.12f;
    [SerializeField] private float wasdScaleMultiplier = 1.45f;
    [Space(5)]
    [SerializeField] private float ctrlScaleMultiplier = 1f;

    [SerializeField] private PipeLeakManager pipeLeakManager;

    [Header("Блокування взаємодії під час навчання")]
    [Tooltip("Перетягни сюди PlayerPickup та скрипт Raycast/підсвітки")]
    [SerializeField] private MonoBehaviour[] interactionScriptsToDisable;

    private Sprite _activeSprite;
    private Vector3 _originalIconPos;
    private Vector3 _originalIconScale;
    private RectTransform _iconRect;
    private Coroutine _transitionRoutine;

    private bool _isMovementLocked;
    private Vector3 _lockedPosition;
    private CharacterController _characterController;
    private StarterAssetsInputs _starterInputs;


    private void Start()
    {
        if (OxygenDeathHandler.ShouldSkipIntro)
        {
            SetInteractionEnabled(true);
            if (pipeLeakManager != null)
                pipeLeakManager.StartLeaks();
            return;
        }

        SetInteractionEnabled(false);
    }

    private void SetInteractionEnabled(bool isEnabled)
    {
        if (interactionScriptsToDisable != null)
        {
            for (int i = 0; i < interactionScriptsToDisable.Length; i++)
            {
                if (interactionScriptsToDisable[i] != null)
                    interactionScriptsToDisable[i].enabled = isEnabled;
            }
        }

        if (!isEnabled)
        {
            foreach (HoverOutline outline in FindObjectsOfType<HoverOutline>())
                outline.SetHighlighted(false);
        }
    }

    private void Awake()
    {
        if (firstPersonController == null)
            firstPersonController = FindFirstObjectByType<FirstPersonController>();

        if (firstPersonController != null)
        {
            _characterController = firstPersonController.GetComponent<CharacterController>();
            _starterInputs = firstPersonController.GetComponent<StarterAssetsInputs>();
        }

        if (tutorialPanel != null)
        {
            tutorialPanel.alpha = 0f;
            tutorialPanel.gameObject.SetActive(false);
        }

        if (holdFillImage != null)
        {
            holdFillImage.fillAmount = 0f;
            holdFillImage.gameObject.SetActive(false);
        }

        if (iconImage != null)
        {
            _iconRect = iconImage.rectTransform;
            _originalIconPos = _iconRect.localPosition;
            _originalIconScale = _iconRect.localScale;
        }
    }

    private void Update()
    {
        if (_iconRect == null || _activeSprite == null || tutorialPanel == null || !tutorialPanel.gameObject.activeSelf)
            return;

        AnimateActiveIcon();
    }
    private void LateUpdate()
    {
        if (!_isMovementLocked || firstPersonController == null) return;

        if (_starterInputs != null)
            _starterInputs.move = Vector2.zero;

        Transform playerTransform = firstPersonController.transform;
        Vector3 currentPos = playerTransform.position;

        if (currentPos.x != _lockedPosition.x || currentPos.z != _lockedPosition.z)
        {
            if (_characterController != null) _characterController.enabled = false;
            playerTransform.position = new Vector3(_lockedPosition.x, currentPos.y, _lockedPosition.z);
            if (_characterController != null) _characterController.enabled = true;
        }
    }

    private void AnimateActiveIcon()
    {
        if (_activeSprite == mouseIcon)
        {
            float posX = Mathf.Sin(Time.time * mouseSwingSpeed) * mouseSwingAmount;
            _iconRect.localPosition = _originalIconPos + new Vector3(posX, 0f, 0f);
            _iconRect.localScale = _originalIconScale;
        }
        else if (_activeSprite == wasdIcon)
        {
            float scaleMultiplier = Mathf.Pow(Mathf.Cos(Time.time * wasdPressSpeed), 4f);
            float currentScale = (1f - (scaleMultiplier * wasdPressScaleAmount)) * wasdScaleMultiplier;

            _iconRect.localScale = _originalIconScale * currentScale;
            _iconRect.localPosition = _originalIconPos;
        }
        else if (_activeSprite == ctrlIcon)
        {
            float scaleMultiplier = Mathf.Pow(Mathf.Cos(Time.time * wasdPressSpeed), 4f);
            float currentScale = (1f - (scaleMultiplier * wasdPressScaleAmount)) * ctrlScaleMultiplier;

            _iconRect.localScale = _originalIconScale * currentScale;
            _iconRect.localPosition = _originalIconPos;
        }
        else if (_activeSprite == eKeyIcon)
        {
            _iconRect.localPosition = _originalIconPos;
            _iconRect.localScale = _originalIconScale;
        }
    }

    public void SetUntieProgress(float progress)
    {
        if (holdFillImage != null)
        {
            holdFillImage.fillAmount = Mathf.Clamp01(progress);
        }
    }

    public IEnumerator RunLookStep()
    {
        if (tutorialPanel != null)
            tutorialPanel.gameObject.SetActive(true);

        yield return ShowStep(mouseIcon, "Look around");

        float mouseMoved = 0f;
        while (mouseMoved < requiredMouseMovement)
        {
            mouseMoved += GetMouseDelta().magnitude;
            yield return null;
        }

        yield return HideStep();
        yield return new WaitForSeconds(delayBetweenSteps);
    }

    public void ShowUntieStep()
    {
        if (_transitionRoutine != null) StopCoroutine(_transitionRoutine);
        _transitionRoutine = StartCoroutine(ShowUntieRoutine());
    }

    private IEnumerator ShowUntieRoutine()
    {
        if (tutorialPanel != null)
            tutorialPanel.gameObject.SetActive(true);

        if (holdFillImage != null)
        {
            holdFillImage.fillAmount = 0f;
            holdFillImage.gameObject.SetActive(true);
        }

        yield return ShowStep(eKeyIcon, "Hold to untie");
    }

    public void HideCurrentStep()
    {
        if (_transitionRoutine != null) StopCoroutine(_transitionRoutine);
        _transitionRoutine = StartCoroutine(HideAndDisableRoutine());
    }

    private IEnumerator HideAndDisableRoutine()
    {
        yield return HideStep();

        if (holdFillImage != null)
        {
            holdFillImage.fillAmount = 0f;
            holdFillImage.gameObject.SetActive(false);
        }

        if (tutorialPanel != null)
            tutorialPanel.gameObject.SetActive(false);
    }

    public void StartWasdStep()
    {
        if (_transitionRoutine != null) StopCoroutine(_transitionRoutine);
        _transitionRoutine = StartCoroutine(WasdAndCrouchRoutine());
    }

    private IEnumerator WasdAndCrouchRoutine()
    {
        yield return new WaitForSeconds(delayBetweenSteps);

        if (tutorialPanel != null)
            tutorialPanel.gameObject.SetActive(true);

        if (holdFillImage != null)
            holdFillImage.gameObject.SetActive(false);

        // Крок 1: WASD
        yield return ShowStep(wasdIcon, "Use WASD to move");

        while (!IsKeyPressed(Key.W, KeyCode.W) &&
               !IsKeyPressed(Key.A, KeyCode.A) &&
               !IsKeyPressed(Key.S, KeyCode.S) &&
               !IsKeyPressed(Key.D, KeyCode.D))
        {
            yield return null;
        }

        yield return new WaitForSeconds(wasdHideDelay);
        yield return HideStep();

        // Крок 2: Ctrl (знерухомлюємо гравця, поки не натисне Ctrl)
        yield return new WaitForSeconds(delayBetweenSteps);
        SetMovementLocked(true);

        yield return ShowStep(ctrlIcon, "Press Ctrl to crouch");

        while (!IsKeyPressed(Key.LeftCtrl, KeyCode.LeftControl) &&
               !IsKeyPressed(Key.RightCtrl, KeyCode.RightControl))
        {
            yield return null;
        }
        if (_iconRect != null)
        {
            _iconRect.localPosition = _originalIconPos;
            _iconRect.localScale = _originalIconScale;
        }
        SetMovementLocked(false);

        yield return new WaitForSeconds(ctrlHideDelay);
        yield return HideStep();

        if (tutorialPanel != null)
            tutorialPanel.gameObject.SetActive(false);

        if (pipeLeakManager != null)
        pipeLeakManager.StartLeaks();

        SetInteractionEnabled(true);

        if (pipeLeakManager != null)
            pipeLeakManager.StartLeaks();
    }

    private void SetMovementLocked(bool locked)
    {
        if (firstPersonController == null) return;

        if (locked && !_isMovementLocked)
        {
            _lockedPosition = firstPersonController.transform.position;
            if (_starterInputs != null)
                _starterInputs.move = Vector2.zero;

            _isMovementLocked = true;
        }
        else if (!locked && _isMovementLocked)
        {
            _isMovementLocked = false;
        }
    }

    private IEnumerator ShowStep(Sprite icon, string text)
    {
        _activeSprite = icon;
        if (iconImage != null) iconImage.sprite = icon;
        if (hintText != null) hintText.text = text;

        if (_iconRect != null)
        {
            _iconRect.localPosition = _originalIconPos;
            _iconRect.localScale = _originalIconScale;
        }

        yield return Fade(tutorialPanel != null ? tutorialPanel.alpha : 0f, 1f);
    }

    private IEnumerator HideStep()
    {
        yield return Fade(tutorialPanel != null ? tutorialPanel.alpha : 1f, 0f);
        _activeSprite = null;
    }

    private IEnumerator Fade(float from, float to)
    {
        if (tutorialPanel == null) yield break;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            tutorialPanel.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            yield return null;
        }
        tutorialPanel.alpha = to;
    }

    private Vector2 GetMouseDelta()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 15f;
#endif
    }

    private bool IsKeyPressed(Key newKey, KeyCode oldKey)
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[newKey].isPressed;
#else
        return Input.GetKey(oldKey);
#endif
    }

    private void OnDisable()
    {
        SetMovementLocked(false);
        SetInteractionEnabled(true);
    }
}