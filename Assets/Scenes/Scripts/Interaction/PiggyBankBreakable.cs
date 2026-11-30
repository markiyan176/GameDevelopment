using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(HoverOutline))]
public class PiggyBankBreakable : MonoBehaviour
{
    [Header("Посилання на гравця та молоток")]
    [SerializeField] private PlayerPickup playerPickup;
    [SerializeField] private PickableItem hammerItem;

    [Header("Об'єкти копілки")]
    [Tooltip("Ціла копілка (якщо залишити порожнім — вимкнеться сам об'єкт зі скриптом)")]
    [SerializeField] private GameObject intactPiggyBank;
    [Tooltip("Побита копілка (має бути вимкнена на старті сцени)")]
    [SerializeField] private GameObject brokenPiggyBank;

    [Header("Підказка E (необов'язково)")]
    [SerializeField] private GameObject interactPromptObject;

    private HoverOutline _hoverOutline;
    private bool _isBroken = false;

    private void Awake()
    {
        _hoverOutline = GetComponent<HoverOutline>();

        if (intactPiggyBank == null)
            intactPiggyBank = gameObject;

        if (brokenPiggyBank != null)
            brokenPiggyBank.SetActive(false);

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);
    }

    private void Update()
    {
        if (_isBroken) return;

        bool isHoldingHammer = playerPickup != null && hammerItem != null && playerPickup.IsHolding(hammerItem);
        bool isLookingAtPiggyBank = _hoverOutline != null && _hoverOutline.IsHighlighted;
        bool canBreak = isHoldingHammer && isLookingAtPiggyBank;

        if (interactPromptObject != null && interactPromptObject.activeSelf != canBreak)
            interactPromptObject.SetActive(canBreak);

        if (canBreak && WasInteractPressed())
        {
            BreakPiggyBank();
        }
    }

    private void BreakPiggyBank()
    {
        _isBroken = true;

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        if (_hoverOutline != null)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }

        // Звільняємо руку гравця і ховаємо молоток
        if (hammerItem != null)
        {
            if (playerPickup != null)
                playerPickup.ReleaseItem(hammerItem);

            hammerItem.gameObject.SetActive(false);
        }

        if (brokenPiggyBank != null)
            brokenPiggyBank.SetActive(true);

        if (intactPiggyBank != null)
            intactPiggyBank.SetActive(false);
    }

    private bool WasInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            return true;
#endif
        return Input.GetKeyDown(KeyCode.E);
    }
}