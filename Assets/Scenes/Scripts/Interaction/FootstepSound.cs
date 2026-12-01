using UnityEngine;

public class FootstepSound : MonoBehaviour
{
    [Header("Звук кроку")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip stepClip;

    [Header("Швидкість та кроки")]
    [Tooltip("Мінімальна швидкість (м/с), нижче якої звуки кроків не грають")]
    [SerializeField] private float minMoveSpeed = 0.25f;
    [Tooltip("Пройдена дистанція (у метрах) на один крок — менше значення = частіші кроки")]
    [SerializeField] private float stepDistance = 1.9f;
    [Tooltip("Запобіжник від занадто частих кроків (сек)")]
    [SerializeField] private float minTimeBetweenSteps = 0.22f;

    [Header("Варіативність (щоб не звучало як робот)")]
    [SerializeField] [Range(0f, 0.2f)] private float pitchRandomness = 0.06f;
    [SerializeField] [Range(0f, 0.3f)] private float volumeRandomness = 0.08f;

    private CharacterController _characterController;
    private Rigidbody _rigidbody;
    private Vector3 _lastPosition;
    private float _distanceAccumulator;
    private float _timeSinceLastStep;
    private float _baseVolume;
    private bool _hasLastPosition;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        _characterController = GetComponent<CharacterController>();
        _rigidbody = GetComponent<Rigidbody>();

        if (audioSource != null)
            _baseVolume = audioSource.volume;

        _lastPosition = transform.position;
        _hasLastPosition = true;
    }

    private void OnEnable()
    {
        _lastPosition = transform.position;
        _hasLastPosition = true;
        _distanceAccumulator = 0f;
        _timeSinceLastStep = minTimeBetweenSteps;
    }

    private void Update()
    {
        _timeSinceLastStep += Time.deltaTime;

        if (!_hasLastPosition)
        {
            _lastPosition = transform.position;
            _hasLastPosition = true;
            return;
        }

        Vector3 currentPos = transform.position;
        float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);

        // Реальне зміщення в горизонтальній площині (XZ)
        Vector3 horizontalDelta = new Vector3(currentPos.x - _lastPosition.x, 0f, currentPos.z - _lastPosition.z);
        float movedDistance = horizontalDelta.magnitude;
        float currentSpeed = movedDistance / deltaTime;

        _lastPosition = currentPos;

        bool isGrounded = IsPlayerGrounded();

        // Якщо гравець у повітрі або швидкість надто мала (наприклад, уперся в стіну чи стоїть) — скидаємо накопичення
        if (!isGrounded || currentSpeed < minMoveSpeed)
        {
            _distanceAccumulator = Mathf.MoveTowards(_distanceAccumulator, 0f, Time.deltaTime * 2f);
            return;
        }

        // Що вища швидкість, то швидше накопичується дистанція до наступного кроку;
        // що нижча швидкість — то рідше звучать кроки
        _distanceAccumulator += movedDistance;

        if (_distanceAccumulator >= stepDistance && _timeSinceLastStep >= minTimeBetweenSteps)
        {
            PlayStep();
            _distanceAccumulator %= stepDistance;
            _timeSinceLastStep = 0f;
        }
    }

    private void PlayStep()
    {
        if (audioSource == null || stepClip == null) return;

        audioSource.pitch = 1f + Random.Range(-pitchRandomness, pitchRandomness);
        float vol = Mathf.Clamp01(_baseVolume + Random.Range(-volumeRandomness, volumeRandomness));
        audioSource.PlayOneShot(stepClip, vol);
    }

    private bool IsPlayerGrounded()
    {
        if (_characterController != null)
            return _characterController.isGrounded;

        if (_rigidbody != null)
            return Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 1.2f);

        return Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 1.2f);
    }
}