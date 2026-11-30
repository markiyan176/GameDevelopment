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

    [Header("Керування гравцем (необов'язково)")]
    [Tooltip("Скрипти руху/камери гравця, які треба вимкнути під час вводу коду")]
    [SerializeField] private MonoBehaviour[] scriptsToDisableWhileOpen;

    [Header("Підказка E (необов'язково)")]
    [SerializeField] private GameObject interactPromptObject;

    private HoverOutline _hoverOutline;
    private string _currentInput = "";
    private bool _isOpen = false;
    private bool _isUnlocked = false;

    private void Awake()
    {
        _hoverOutline = GetComponent<HoverOutline>();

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
        if (_currentInput.Length >= maxDigits) return;

        _currentInput += digit;
        UpdateDisplay();
    }

    public void OnCancelPressed()
    {
        if (_currentInput.Length == 0) return;

        _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
        UpdateDisplay();
    }

    public void OnClearPressed()
    {
        _currentInput = "";
        UpdateDisplay();
    }

    public void OnEnterPressed()
    {
        if (_currentInput == correctCode)
        {
            _isUnlocked = true;
            CloseKeypad();

            if (interactPromptObject != null)
                interactPromptObject.SetActive(false);

            if (_hoverOutline != null)
            {
                _hoverOutline.SetHighlighted(false);
                _hoverOutline.enabled = false;
            }
        }
        else
        {
            _currentInput = "";
            UpdateDisplay();
        }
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