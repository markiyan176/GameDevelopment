using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ClockHand : MonoBehaviour
{
    [Header("Взаємодія")]
    [SerializeField] private bool useLeftMouseButton = true;
#if ENABLE_INPUT_SYSTEM
    [SerializeField] private Key interactKey = Key.E;
#else
    [SerializeField] private KeyCode interactKey = KeyCode.E;
#endif

    [Tooltip("Скрипти керування камерою/гравцем, які треба вимкнути, поки крутиш стрілку")]
    [SerializeField] private MonoBehaviour[] scriptsToDisableWhileDragging;

    [Header("12 фіксованих позицій Rotate Z (зверху за годинниковою)")]
    [SerializeField] private float[] snapAnglesZ = new float[]
    {
        -60.5f, -29.7f, 0.4f, 30f, 60.66f, 90.7f,
        120.4f, 150.2f, 180.4f, 211.2f, 240.8f, 271.2f
    };

    [Tooltip("Стартовий індекс (0 = верх, далі за годинниковою до 11)")]
    [Range(0, 11)]
    [SerializeField] private int startStepIndex = 0;

    [Header("Плавність та чутливість")]
    [SerializeField] private float rotateSpeed = 16f;
    [Tooltip("Мінімальна відстань курсора від центру годинника в пікселях")]
    [SerializeField] private float centerDeadzonePixels = 20f;

    [Header("Подія при зміні позиції (передає індекс 0..11)")]
    public UnityEvent<int> onStepChanged;

    public int CurrentStepIndex { get; private set; }

    private HoverOutline hoverOutline;
    private Camera mainCam;
    private Vector3 baseLocalEuler;
    private Quaternion targetLocalRot;
    private bool isDragging;

    private void Awake()
    {
        hoverOutline = GetComponent<HoverOutline>();
        if (hoverOutline == null)
            hoverOutline = GetComponentInParent<HoverOutline>();

        mainCam = Camera.main;
        baseLocalEuler = transform.localEulerAngles;

        SetStep(startStepIndex, instant: true);
    }

    private void Update()
    {
        // Плавний докрут до обраної поділки
        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetLocalRot,
            Time.deltaTime * rotateSpeed
        );

        // Початок перетягування: тільки коли активний ховер і натиснуто E
        if (!isDragging)
        {
            if (hoverOutline != null && hoverOutline.IsHighlighted && IsInteractPressed())
            {
                StartDragging();
            }
            return;
        }

        // Якщо відпустили E — завершуємо перетягування
        if (!IsInteractHeld())
        {
            StopDragging();
            return;
        }

        UpdateHandFromMouse();
    }

    private void StartDragging()
    {
        isDragging = true;
        HoverOutline.SuppressAllHover = true;

        SetPlayerControlEnabled(false);

        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;
    }

    private void StopDragging()
    {
        isDragging = false;
        HoverOutline.SuppressAllHover = false;

        SetPlayerControlEnabled(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void UpdateHandFromMouse()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null || snapAnglesZ == null || snapAnglesZ.Length == 0) return;

        // Центр годинника на екрані (pivot стрілки знаходиться в центрі циферблата)
        Vector3 pivotScreenPos = mainCam.WorldToScreenPoint(transform.position);
        Vector2 mousePos = GetMousePosition();
        Vector2 dir = mousePos - new Vector2(pivotScreenPos.x, pivotScreenPos.y);

        if (dir.sqrMagnitude < centerDeadzonePixels * centerDeadzonePixels)
            return;

        // Кут від 0° (зверху) до 360° за годинниковою стрілкою
        float angleClockwise = (Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 360f) % 360f;
        int stepCount = snapAnglesZ.Length;
        float stepAngle = 360f / stepCount;

        int newStep = Mathf.RoundToInt(angleClockwise / stepAngle) % stepCount;
        if (newStep != CurrentStepIndex)
        {
            SetStep(newStep, instant: false);
        }
    }

    public void SetStep(int index, bool instant)
    {
        if (snapAnglesZ == null || snapAnglesZ.Length == 0) return;

        CurrentStepIndex = ((index % snapAnglesZ.Length) + snapAnglesZ.Length) % snapAnglesZ.Length;
        targetLocalRot = Quaternion.Euler(baseLocalEuler.x, baseLocalEuler.y, snapAnglesZ[CurrentStepIndex]);

        if (instant)
        {
            transform.localRotation = targetLocalRot;
        }

        onStepChanged?.Invoke(CurrentStepIndex);
    }

    private void SetPlayerControlEnabled(bool enabledState)
    {
        if (scriptsToDisableWhileDragging == null) return;

        foreach (MonoBehaviour script in scriptsToDisableWhileDragging)
        {
            if (script != null)
                script.enabled = enabledState;
        }
    }

private bool IsInteractPressed()
    {
        if (useLeftMouseButton)
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame;
#else
        return Input.GetKeyDown(interactKey);
#endif
    }

    private bool IsInteractHeld()
    {
        if (useLeftMouseButton)
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[interactKey].isPressed;
#else
        return Input.GetKey(interactKey);
#endif
    }

    private Vector2 GetMousePosition()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    private void OnDisable()
    {
        if (isDragging)
            StopDragging();
    }
}