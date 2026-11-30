using UnityEngine;

public enum HandPreference
{
    Any,
    Right,
    Left
}

public class PickableItem : MonoBehaviour
{
    [Header("Рука")]
    [Tooltip("У яку руку брати цей предмет (Any = у будь-яку вільну, спершу праву)")]
    public HandPreference PreferredHand = HandPreference.Any;

    [Header("Позиція в руці")]
    [Tooltip("Точне зміщення предмета відносно HoldPoint")]
    public Vector3 HeldPositionOffset = Vector3.zero;
    [Tooltip("Поворот предмета в руці (у градусах)")]
    public Vector3 HeldRotationOffset = Vector3.zero;
    [Tooltip("Множник розміру в руці (наприклад, 0.5 — зменшити удвічі)")]
    public float HeldScaleMultiplier = 0.5f;

    [Header("Анімація підбору")]
    [Tooltip("Швидкість плавного перельоту в руку (0 = миттєво)")]
    public float MoveToHandSpeed = 18f;

    [Header("Блокування підбору")]
    [SerializeField] private bool isLocked = false;

    public bool IsLocked => isLocked;

    public void SetLocked(bool locked)
    {
        isLocked = locked;
    }

    public bool IsHeld { get; private set; }

    [HideInInspector] public Vector3 AnimPositionOffset;
    [HideInInspector] public Vector3 AnimRotationOffset;

    private Collider[] _colliders;
    private Rigidbody _rb;
    private HoverOutline _outline;
    private Vector3 _baseLocalScale;
    private bool _isMovingToHand;

    private void Awake()
    {
        _colliders = GetComponentsInChildren<Collider>(true);
        _rb = GetComponent<Rigidbody>();
        _outline = GetComponent<HoverOutline>();
    }

    public void PickUp(Transform holdPoint)
    {
        if (IsHeld || holdPoint == null) return;
        IsHeld = true;

        if (_outline != null)
            _outline.SetHighlighted(false);

        for (int i = 0; i < _colliders.Length; i++)
        {
            if (_colliders[i] != null) _colliders[i].enabled = false;
        }

        if (_rb != null)
        {
            _rb.isKinematic = true;
            _rb.useGravity = false;
        }

        transform.SetParent(holdPoint, true);
        _baseLocalScale = transform.localScale;

        if (MoveToHandSpeed <= 0f)
        {
            ApplyHeldTransform();
            _isMovingToHand = false;
        }
        else
        {
            _isMovingToHand = true;
        }
    }

    private void LateUpdate()
    {
        if (!IsHeld) return;

        Vector3 targetScale = _baseLocalScale * HeldScaleMultiplier;
        Quaternion targetRot = Quaternion.Euler(HeldRotationOffset);

        if (_isMovingToHand)
        {
            float t = 1f - Mathf.Exp(-MoveToHandSpeed * Time.deltaTime);
            transform.localPosition = Vector3.Lerp(transform.localPosition, HeldPositionOffset, t);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, t);
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, t);

            if ((transform.localPosition - HeldPositionOffset).sqrMagnitude < 0.00001f &&
                Quaternion.Angle(transform.localRotation, targetRot) < 0.1f)
            {
                ApplyHeldTransform();
                _isMovingToHand = false;
            }
        }
        else
        {
            ApplyHeldTransform();
        }
    }

    private void ApplyHeldTransform()
    {
        transform.localPosition = HeldPositionOffset + AnimPositionOffset;
        transform.localRotation = Quaternion.Euler(HeldRotationOffset) * Quaternion.Euler(AnimRotationOffset);
        transform.localScale = _baseLocalScale * HeldScaleMultiplier;
    }
}