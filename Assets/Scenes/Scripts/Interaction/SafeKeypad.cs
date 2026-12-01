using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(HoverOutline))]
public class SafeKeypad : MonoBehaviour
{
    [Header("Налаштування пароля")]
    [SerializeField] private string correctCode = "973";
    [SerializeField] private int maxDigits = 3;

    [Header("UI панель і дисплей")]
    [Tooltip("Перетягни сюди об'єкт ATMUI")]
    [SerializeField] private GameObject keypadPanel;
    [Tooltip("Перетягни сюди Text (TMP) всередині Display")]
    [SerializeField] private TMP_Text displayText;

    [Header("Кнопки цифр")]
    [SerializeField] private Button btn1;
    [SerializeField] private Button btn2;
    [SerializeField] private Button btn3;
    [SerializeField] private Button btn4;
    [SerializeField] private Button btn5;
    [SerializeField] private Button btn6;
    [SerializeField] private Button btn7;
    [SerializeField] private Button btn8;
    [SerializeField] private Button btn9;
    [SerializeField] private Button btn0; // необов'язково

    [Header("Функціональні кнопки")]
    [SerializeField] private Button btnCancel;
    [SerializeField] private Button btnEnter;
    [SerializeField] private Button btnClear;

    [Header("Звуки")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip buttonClickSound;
    [SerializeField, Range(0f, 1f)] private float buttonClickVolume = 1f;
    [SerializeField] private AudioClip unlockSound;
    [SerializeField, Range(0f, 1f)] private float unlockVolume = 1f;

    [Header("Керування гравцем (необов'язково)")]
    [Tooltip("Скрипти руху/камери гравця, які треба вимкнути під час вводу коду")]
    [SerializeField] private MonoBehaviour[] scriptsToDisableWhileOpen;

    [Header("Підказка E (необов'язково)")]
    [SerializeField] private GameObject interactPromptObject;

    [Header("Анімація відкриття")]
    [Tooltip("Перетягни сюди об'єкт (кришку/дверцята), який має рухатися")]
    [SerializeField] private Transform animatedObject;
    [SerializeField] private Vector3 openLocalPosition = new Vector3(0f, 1.36f, 0.21f);
    [SerializeField] private Vector3 openLocalRotation = new Vector3(-27.825f, 0f, 0f);
    [SerializeField] private float animationDuration = 1.0f;

    private HoverOutline _hoverOutline;
    private string _currentInput = "";
    private bool _isOpen = false;
    private bool _isUnlocked = false;

    private void Awake()
    {
        _hoverOutline = GetComponent<HoverOutline>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
        }

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        if (keypadPanel != null)
            keypadPanel.SetActive(false);

        BindButtons();
    }

    private void BindButtons()
    {
        BindDigit(btn1, "1");
        BindDigit(btn2, "2");
        BindDigit(btn3, "3");
        BindDigit(btn4, "4");
        BindDigit(btn5, "5");
        BindDigit(btn6, "6");
        BindDigit(btn7, "7");
        BindDigit(btn8, "8");
        BindDigit(btn9, "9");
        BindDigit(btn0, "0");

        if (btnCancel != null) btnCancel.onClick.AddListener(OnCancelPressed);
        if (btnEnter != null) btnEnter.onClick.AddListener(OnEnterPressed);
        if (btnClear != null) btnClear.onClick.AddListener(OnClearPressed);
    }

    private void BindDigit(Button button, string digit)
    {
        if (button != null)
            button.onClick.AddListener(() => OnDigitPressed(digit));
    }

    private void Update()
    {
        if (_isUnlocked) return;

        if (_isOpen)
        {
            if (WasClosePressed())
                CloseKeypad();
            return;
        }

        bool isLookingAtSafe = _hoverOutline != null && _hoverOutline.enabled && _hoverOutline.IsHighlighted;

        if (interactPromptObject != null && interactPromptObject.activeSelf != isLookingAtSafe)
            interactPromptObject.SetActive(isLookingAtSafe);

        if (isLookingAtSafe && WasInteractPressed())
        {
            OpenKeypad();
        }
    }

    public void OpenKeypad()
    {
        _isOpen = true;
        _currentInput = "";
        UpdateDisplay();

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        if (keypadPanel != null)
            keypadPanel.SetActive(true);

        SetPlayerScriptsEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseKeypad()
    {
        _isOpen = false;

        if (keypadPanel != null)
            keypadPanel.SetActive(false);

        SetPlayerScriptsEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OnDigitPressed(string digit)
    {
        PlaySound(buttonClickSound, buttonClickVolume);

        if (_currentInput.Length >= maxDigits) return;

        _currentInput += digit;
        UpdateDisplay();
    }

    public void OnCancelPressed()
    {
        PlaySound(buttonClickSound, buttonClickVolume);

        if (_currentInput.Length == 0) return;

        _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
        UpdateDisplay();
    }

    public void OnClearPressed()
    {
        PlaySound(buttonClickSound, buttonClickVolume);

        _currentInput = "";
        UpdateDisplay();
    }

    public void OnEnterPressed()
    {
        if (_currentInput == correctCode)
        {
            PlaySound(unlockSound, unlockVolume);

            _isUnlocked = true;
            CloseKeypad();

            if (interactPromptObject != null)
                interactPromptObject.SetActive(false);

            if (_hoverOutline != null)
            {
                _hoverOutline.SetHighlighted(false);
                _hoverOutline.enabled = false;
            }

            if (animatedObject != null)
                StartCoroutine(AnimateOpen());
        }
        else
        {
            PlaySound(buttonClickSound, buttonClickVolume);

            _currentInput = "";
            UpdateDisplay();
        }
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, volume);
    }

    private IEnumerator AnimateOpen()
    {
        Vector3 startPos = animatedObject.localPosition;
        Quaternion startRot = animatedObject.localRotation;
        Quaternion targetRot = Quaternion.Euler(openLocalRotation);

        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / animationDuration));

            animatedObject.localPosition = Vector3.Lerp(startPos, openLocalPosition, t);
            animatedObject.localRotation = Quaternion.Slerp(startRot, targetRot, t);

            yield return null;
        }

        animatedObject.localPosition = openLocalPosition;
        animatedObject.localRotation = targetRot;
    }

    private void UpdateDisplay()
    {
        if (displayText != null)
            displayText.text = _currentInput;
    }

    private void SetPlayerScriptsEnabled(bool enabledState)
    {
        if (scriptsToDisableWhileOpen == null) return;

        for (int i = 0; i < scriptsToDisableWhileOpen.Length; i++)
        {
            if (scriptsToDisableWhileOpen[i] != null)
                scriptsToDisableWhileOpen[i].enabled = enabledState;
        }
    }

    private bool WasInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            return true;
#endif
        return Input.GetKeyDown(KeyCode.E);
    }

    private bool WasClosePressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            return true;
#endif
        return Input.GetKeyDown(KeyCode.Escape);
    }
}