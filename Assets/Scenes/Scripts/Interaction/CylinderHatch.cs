using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CylinderHatch : MonoBehaviour
{
    [Header("Взаємодія")]
#if ENABLE_INPUT_SYSTEM
    [SerializeField] private Key interactKey = Key.E;
#else
    [SerializeField] private KeyCode interactKey = KeyCode.E;
#endif

    [Header("Анімація відкриття")]
    [SerializeField] private Vector3 closedLocalEuler = new Vector3(0f, 0f, 0f);
    [SerializeField] private Vector3 openLocalEuler = new Vector3(0f, 109.1f, 0f);
    [SerializeField] private float openSpeed = 4f;

    [Header("Налаштування")]
    [Tooltip("Чи має люк бути заблокованим, поки не знята колодка")]
    [SerializeField] private bool startLocked = true;

    [Tooltip("Якщо false — відкриється один раз і вимкне ховер")]
    [SerializeField] private bool allowClose = false;

    private HoverOutline hoverOutline;
    private bool isUnlocked;
    private bool isOpen;
    private Quaternion targetLocalRot;

    private void Awake()
    {
        hoverOutline = GetComponent<HoverOutline>();
        if (hoverOutline == null)
            hoverOutline = GetComponentInParent<HoverOutline>();

        targetLocalRot = Quaternion.Euler(closedLocalEuler);
        transform.localRotation = targetLocalRot;

        isUnlocked = !startLocked;

        if (hoverOutline != null)
            hoverOutline.enabled = isUnlocked;
    }

    private void Update()
    {
        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetLocalRot,
            Time.deltaTime * openSpeed
        );

        if (!isUnlocked) return;

        if (hoverOutline != null && hoverOutline.IsHighlighted && IsInteractPressed())
        {
            ToggleOpen();
        }
    }

    // Цей метод викликаємо з Padlock -> On Unlocked
    public void Unlock()
    {
        if (isUnlocked) return;
        isUnlocked = true;

        if (hoverOutline != null)
            hoverOutline.enabled = true;
    }

    public void ToggleOpen()
    {
        if (isOpen && !allowClose) return;

        isOpen = !isOpen;
        targetLocalRot = Quaternion.Euler(isOpen ? openLocalEuler : closedLocalEuler);

        if (isOpen && !allowClose && hoverOutline != null)
        {
            hoverOutline.SetHighlighted(false);
            hoverOutline.enabled = false;
        }
    }

    private bool IsInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame;
#else
        return Input.GetKeyDown(interactKey);
#endif
    }
}