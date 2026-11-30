using UnityEngine;

public class PlayerHoverDetector : MonoBehaviour
{
    [Header("UI Приціл")]
    [SerializeField] private GameObject centerPoint;
    [SerializeField] private GameObject handIcon;

    [Header("Налаштування променя")]
    [Tooltip("Дистанція, з якої гравець може навестися на предмет")]
    public float InteractionDistance = 10f;

    [Tooltip("Невеликий радіус променя, щоб було легше цілитись у дрібні предмети (0 = точковий промінь)")]
    public float AimAssistRadius = 0.08f;

    [Tooltip("Шари об'єктів, з якими працює промінь")]
    public LayerMask InteractableLayers = ~0;

    [Tooltip("Камера гравця (якщо порожньо — візьме MainCamera автоматично)")]
    public Camera PlayerCamera;

    [Header("Debug")]
    public bool LogHitInConsole = true;

    private HoverOutline _currentTarget;
    public HoverOutline CurrentTarget => _currentTarget;

    private Collider _lastLoggedCollider;
    private readonly RaycastHit[] _hits = new RaycastHit[32];
    private PlayerPickup _playerPickup;

    private void Awake()
    {
        _playerPickup = GetComponent<PlayerPickup>();
    }

    private void Start()
    {
        SetReticleState(showDot: true, showHand: false);

        if (PlayerCamera == null)
            PlayerCamera = Camera.main;
    }

    private void Update()
    {
        if (HoverOutline.SuppressAllHover)
        {
            ClearCurrentHover();
            SetReticleState(showDot: false, showHand: false);
            return;
        }

        if (PlayerCamera == null) return;

        Ray ray = PlayerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        HoverOutline newTarget = FindTarget(ray, 0f, out Collider hitCollider);
        if (newTarget == null && AimAssistRadius > 0f)
        {
            HoverOutline assistTarget = FindTarget(ray, AimAssistRadius, out Collider assistCollider);
            if (assistTarget != null)
            {
                newTarget = assistTarget;
                hitCollider = assistCollider;
            }
        }

        if (newTarget != null && newTarget.RequiredItem != null)
        {
            if (_playerPickup == null || !_playerPickup.IsHolding(newTarget.RequiredItem))
                newTarget = null;
        }

        if (LogHitInConsole && hitCollider != _lastLoggedCollider)
            _lastLoggedCollider = hitCollider;

        if (newTarget != _currentTarget)
        {
            if (_currentTarget != null)
                _currentTarget.SetHighlighted(false);

            _currentTarget = newTarget;

            if (_currentTarget != null)
                _currentTarget.SetHighlighted(true);
        }

        bool isHovering = _currentTarget != null;
        SetReticleState(showDot: !isHovering, showHand: isHovering);
    }

    private void SetReticleState(bool showDot, bool showHand)
    {
        if (centerPoint != null && centerPoint.activeSelf != showDot)
            centerPoint.SetActive(showDot);

        if (handIcon != null && handIcon.activeSelf != showHand)
            handIcon.SetActive(showHand);
    }

    private HoverOutline FindTarget(Ray ray, float radius, out Collider closestCollider)
    {
        int hitCount = radius <= 0f
            ? Physics.RaycastNonAlloc(ray, _hits, InteractionDistance, InteractableLayers, QueryTriggerInteraction.Collide)
            : Physics.SphereCastNonAlloc(ray, radius, _hits, InteractionDistance, InteractableLayers, QueryTriggerInteraction.Collide);

        float closestDistance = float.MaxValue;
        HoverOutline closestOutline = null;
        closestCollider = null;

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = _hits[i].collider;
            if (col == null) continue;

            if (col.transform.IsChildOf(transform) || col.GetComponentInParent<CharacterController>() != null)
                continue;

            HoverOutline outline = col.GetComponentInParent<HoverOutline>();

            if (outline != null && !outline.enabled)
                outline = null;

            if (col.isTrigger && outline == null)
                continue;

            if (_hits[i].distance < closestDistance)
            {
                closestDistance = _hits[i].distance;
                closestOutline = outline;
                closestCollider = col;
            }
        }

        return closestOutline;
    }

    private void ClearCurrentHover()
    {
        if (_currentTarget != null)
        {
            _currentTarget.SetHighlighted(false);
            _currentTarget = null;
        }
    }

    private void OnDisable()
    {
        ClearCurrentHover();
        SetReticleState(showDot: false, showHand: false);
    }
}