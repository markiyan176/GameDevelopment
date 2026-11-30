using UnityEngine;

public class CrowbarBreachAttach : MonoBehaviour
{
    [Header("Прив'язка до слота в скрині")]
    [Tooltip("Твій дочірній Empty всередині скрині, куди вставляється лом")]
    [SerializeField] private Transform insertedSlot;

    [Tooltip("Посилання на PickableItem на цьому ж ломі (підтягнеться автоматично, якщо залишити порожнім)")]
    [SerializeField] private PickableItem pickableItem;

    [Tooltip("Локальна позиція лому всередині insertedSlot після натискання E")]
    [SerializeField] private Vector3 localPositionOffset = Vector3.zero;

    [Tooltip("Локальний поворот (Euler) лому всередині insertedSlot після натискання E")]
    [SerializeField] private Vector3 localEulerOffset = Vector3.zero;

    [Tooltip("Локальний масштаб лому всередині insertedSlot")]
    [SerializeField] private Vector3 localScaleOverride = Vector3.one;

    [SerializeField] private bool applyLocalScale = false;

    [Header("Фізика")]
    [SerializeField] private bool disableRigidbodyWhileAttached = true;

    private Transform _handParent;
    private Vector3 _handLocalPos;
    private Quaternion _handLocalRot;
    private Vector3 _handLocalScale;
    private bool _hasCapturedHandTransform;

    private Rigidbody _rb;
    private bool _wasKinematic;
    private bool _usedGravity;

    private bool _isAttached;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        if (pickableItem == null)
            pickableItem = GetComponent<PickableItem>();
    }

    public void AttachToChestSlot()
    {
        if (insertedSlot == null) return;

        _handParent = transform.parent;
        _handLocalPos = transform.localPosition;
        _handLocalRot = transform.localRotation;
        _handLocalScale = transform.localScale;
        _hasCapturedHandTransform = true;

        if (pickableItem != null)
            pickableItem.enabled = false;

        if (disableRigidbodyWhileAttached && _rb != null)
        {
            _wasKinematic = _rb.isKinematic;
            _usedGravity = _rb.useGravity;
            _rb.isKinematic = true;
            _rb.useGravity = false;
        }

        transform.SetParent(insertedSlot, worldPositionStays: false);
        transform.localPosition = localPositionOffset;
        transform.localRotation = Quaternion.Euler(localEulerOffset);

        if (applyLocalScale)
            transform.localScale = localScaleOverride;

        _isAttached = true;
        gameObject.SetActive(true);
    }

    public void DetachFromChestSlot(bool restoreHandTransform = true)
    {
        _isAttached = false;

        if (restoreHandTransform && _hasCapturedHandTransform)
        {
            transform.SetParent(_handParent, worldPositionStays: false);
            transform.localPosition = _handLocalPos;
            transform.localRotation = _handLocalRot;
            transform.localScale = _handLocalScale;
        }

        if (disableRigidbodyWhileAttached && _rb != null)
        {
            _rb.isKinematic = _wasKinematic;
            _rb.useGravity = _usedGravity;
        }

        if (pickableItem != null)
            pickableItem.enabled = true;
    }

    public void LeaveInactiveBesideChest()
    {
        _isAttached = false;

        transform.localPosition = localPositionOffset;
        transform.localRotation = Quaternion.Euler(localEulerOffset);

        if (pickableItem != null)
            pickableItem.enabled = false;

        if (TryGetComponent(out HoverOutline crowbarHover))
            crowbarHover.enabled = false;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying && _isAttached && insertedSlot != null)
        {
            transform.localPosition = localPositionOffset;
            transform.localRotation = Quaternion.Euler(localEulerOffset);
            if (applyLocalScale)
                transform.localScale = localScaleOverride;
        }
    }
#endif
}