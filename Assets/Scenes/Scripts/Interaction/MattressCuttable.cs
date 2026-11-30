using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(HoverOutline))]
public class MattressCuttable : MonoBehaviour
{
    [Header("Посилання на гравця та ніж")]
    [SerializeField] private PlayerPickup playerPickup;
    [SerializeField] private PickableItem knifeItem;

    [Header("Об'єкти матрацу")]
    [Tooltip("Цілий матрац (якщо залишити порожнім — вимкнеться сам об'єкт зі скриптом)")]
    [SerializeField] private GameObject intactMattress;
    [Tooltip("Розрізаний матрац (має бути вимкнений на старті сцени)")]
    [SerializeField] private GameObject cutMattress;

    [Header("Підказка E (необов'язково)")]
    [SerializeField] private GameObject interactPromptObject;

    private HoverOutline _hoverOutline;
    private bool _isCut = false;

    private void Awake()
    {
        _hoverOutline = GetComponent<HoverOutline>();

        if (intactMattress == null)
            intactMattress = gameObject;

        if (cutMattress != null)
            cutMattress.SetActive(false);

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        if (_hoverOutline != null)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }
    }

    private void Update()
    {
        if (_isCut) return;

        bool isHoldingKnife = playerPickup != null && knifeItem != null && playerPickup.IsHolding(knifeItem);

        if (_hoverOutline != null && _hoverOutline.enabled != isHoldingKnife)
        {
            if (!isHoldingKnife)
                _hoverOutline.SetHighlighted(false);

            _hoverOutline.enabled = isHoldingKnife;
        }

        bool canCut = isHoldingKnife && _hoverOutline != null && _hoverOutline.IsHighlighted;

        if (interactPromptObject != null && interactPromptObject.activeSelf != canCut)
            interactPromptObject.SetActive(canCut);

        if (canCut && WasInteractPressed())
        {
            CutMattress();
        }
    }

    private void CutMattress()
    {
        _isCut = true;

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        if (_hoverOutline != null)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }

        // Звільняємо руку гравця і ховаємо ніж
        if (knifeItem != null)
        {
            if (playerPickup != null)
                playerPickup.ReleaseItem(knifeItem);

            knifeItem.gameObject.SetActive(false);
        }

        if (cutMattress != null)
            cutMattress.SetActive(true);

        if (intactMattress != null)
            intactMattress.SetActive(false);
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