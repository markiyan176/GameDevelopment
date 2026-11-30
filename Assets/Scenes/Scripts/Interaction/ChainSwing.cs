using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ChainSwing : MonoBehaviour
{
    [Header("Поштовх при русі")]
    [SerializeField] private float pushForce = 2.5f;
    [SerializeField] private float cooldown = 0.25f;

    [Header("Утримання на місці")]
    [Tooltip("Сила, яка не дає ланцюгу провалитися в капсулу (підбери мінімальну, щоб не відскакував)")]
    [SerializeField] private float holdForce = 12f;
    [Tooltip("Наскільки швидко ланцюг заспокоюється, коли впирається в тебе (0.5 - різко, 0.9 - плавно)")]
    [Range(0.5f, 0.98f)]
    [SerializeField] private float contactDamping = 0.8f;

    [Header("Фізика у воді")]
    [SerializeField] private Transform waterPlane; // Перетягни сюди FloodWater
    [Tooltip("Частка компенсації гравітації (0 = як у повітрі, 0.7 = повільне гойдання, 0.85 = дуже повільне)")]
    [Range(0f, 0.95f)]
    [SerializeField] private float waterBuoyancy = 0.7f;
    [Tooltip("Опір води обертанню (підбирай під бажану плавність зупинки)")]
    [SerializeField] private float underwaterAngularDrag = 0.3f;

    private Rigidbody _rb;
    private Collider _collider;
    private float _baseDrag;
    private float _baseAngularDrag;
    private float _lastPushTime;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _collider = GetComponent<Collider>();

        _baseDrag = _rb.drag;
        _baseAngularDrag = _rb.angularDrag;
    }

    private void FixedUpdate()
    {
        if (waterPlane == null) return;

        float bottomY = _collider != null ? _collider.bounds.min.y : transform.position.y;
        bool isTouchingWater = bottomY <= waterPlane.position.y;

        if (isTouchingWater)
        {
            // Частково компенсуємо гравітацію — це збільшує час руху від краю до краю
            _rb.AddForce(-Physics.gravity * waterBuoyancy, ForceMode.Acceleration);
            _rb.angularDrag = underwaterAngularDrag;
        }
        else
        {
            _rb.angularDrag = _baseAngularDrag;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time - _lastPushTime < cooldown) return;

        CharacterController player = other.GetComponentInParent<CharacterController>();
        if (player == null) return;

        // Штовхаємо ланцюг тільки якщо гравець реально рухається
        float playerSpeed = player.velocity.magnitude;
        if (playerSpeed < 0.2f) return;

        Vector3 chainPoint = _rb.worldCenterOfMass;
        Vector3 dir = chainPoint - player.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
            dir = player.transform.forward;

        float speedFactor = Mathf.Clamp(playerSpeed, 0.5f, 4f);
        _rb.AddForceAtPosition(dir.normalized * pushForce * speedFactor, chainPoint, ForceMode.Impulse);
        _lastPushTime = Time.time;
    }

    private void OnTriggerStay(Collider other)
    {
        CharacterController player = other.GetComponentInParent<CharacterController>();
        if (player == null) return;

        Vector3 chainPoint = _rb.worldCenterOfMass;
        Vector3 dir = chainPoint - player.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
            dir = player.transform.forward;
        dir.Normalize();

        // Гасимо розгойдування, щоб ланцюг не відскакував від капсули
        _rb.angularVelocity *= contactDamping;

        // Якщо ланцюг летить назад у гравця — зупиняємо цей рух і м'яко тримаємо
        float speedTowardsPlayer = Vector3.Dot(_rb.velocity, -dir);
        if (speedTowardsPlayer > 0f)
        {
            _rb.velocity += dir * speedTowardsPlayer;
        }

        _rb.AddForceAtPosition(dir * holdForce, chainPoint, ForceMode.Acceleration);
    }
}