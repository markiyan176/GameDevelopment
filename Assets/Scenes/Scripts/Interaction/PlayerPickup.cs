using UnityEngine;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(PlayerHoverDetector))]
public class PlayerPickup : MonoBehaviour
{
    [Header("Точки рук (обидві необов'язкові)")]
    [FormerlySerializedAs("HoldPoint")]
    [Tooltip("Необов'язково: точка для правої руки")]
    public Transform RightHoldPoint;

    [Tooltip("Необов'язково: точка для лівої руки")]
    public Transform LeftHoldPoint;

#if ENABLE_INPUT_SYSTEM
    public Key PickupKey = Key.E;
#else
    public KeyCode PickupKey = KeyCode.E;
#endif

    private PlayerHoverDetector _hoverDetector;

    public PickableItem RightHeldItem { get; private set; }
    public PickableItem LeftHeldItem { get; private set; }

    // Залишено для сумісності зі скриптами, які читають HeldItem
    public PickableItem HeldItem => RightHeldItem != null ? RightHeldItem : LeftHeldItem;

    public bool IsHolding(PickableItem item)
    {
        return item != null && (RightHeldItem == item || LeftHeldItem == item);
    }

    public void ReleaseItem(PickableItem item)
    {
        if (item == null) return;
        if (RightHeldItem == item) RightHeldItem = null;
        if (LeftHeldItem == item) LeftHeldItem = null;
    }

    private void Awake()
    {
        _hoverDetector = GetComponent<PlayerHoverDetector>();
    }

    private void Update()
    {
        if (!WasPickupPressed()) return;

        HoverOutline target = _hoverDetector.CurrentTarget;
        if (target == null) return;

        PickableItem item = target.GetComponent<PickableItem>();
        if (item == null) item = target.GetComponentInParent<PickableItem>();
        if (item == null) item = target.GetComponentInChildren<PickableItem>();

        if (item == null || item.IsHeld || item.IsLocked) return;

        bool canUseRight = RightHoldPoint != null && RightHeldItem == null;
        bool canUseLeft = LeftHoldPoint != null && LeftHeldItem == null;

        bool pickRight = (item.PreferredHand == HandPreference.Right && canUseRight) ||
                         (item.PreferredHand == HandPreference.Any && canUseRight);

        bool pickLeft = (item.PreferredHand == HandPreference.Left && canUseLeft) ||
                        (item.PreferredHand == HandPreference.Any && !canUseRight && canUseLeft);

        if (pickRight)
        {
            RightHeldItem = item;
            item.PickUp(RightHoldPoint);
        }
        else if (pickLeft)
        {
            LeftHeldItem = item;
            item.PickUp(LeftHoldPoint);
        }
    }

    private bool WasPickupPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[PickupKey].wasPressedThisFrame;
#else
        return Input.GetKeyDown(PickupKey);
#endif
    }
}