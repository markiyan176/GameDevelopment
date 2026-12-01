using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Padlock : MonoBehaviour
{
    [Header("Взаємодія")]
#if ENABLE_INPUT_SYSTEM
    [SerializeField] private Key interactKey = Key.E;
#else
    [SerializeField] private KeyCode interactKey = KeyCode.E;
#endif

    [Header("Поведінка після відкриття")]
    [Tooltip("Чи забирати ключ із рук після відкриття замка")]
    [SerializeField] private bool consumeKey = true;

    [Tooltip("Сила легкого відштовхування від стіни, щоб колодка красиво впала")]
    [SerializeField] private float pushOutForce = 1.5f;

    [Tooltip("Через скільки секунд колодка зникне (0 = залишиться лежати на підлозі)")]
    [SerializeField] private float destroyAfterSeconds = 0f;

    [Header("Звуки")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip unlockSound;
    [SerializeField] private AudioClip fallHitSound;
    [SerializeField] [Range(0f, 1f)] private float soundVolume = 1f;
    [SerializeField] private float fallSoundYThreshold = -22.55f;

    [Header("Подія (наприклад, відкриття люка або звук)")]
    [SerializeField] private UnityEvent onUnlocked;

    private HoverOutline hoverOutline;
    private bool isUnlocked;
    private bool hasPlayedFallSound;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        hoverOutline = GetComponent<HoverOutline>();
        if (hoverOutline == null)
            hoverOutline = GetComponentInParent<HoverOutline>();
    }

    private void Update()
    {
        if (isUnlocked)
        {
            if (!hasPlayedFallSound && transform.position.y <= fallSoundYThreshold)
            {
                hasPlayedFallSound = true;
                PlaySound(fallHitSound);
            }
            return;
        }

        // Оскільки HoverOutline.RequiredItem = ключ, IsHighlighted == true лише коли ключ у руках
        if (hoverOutline != null && hoverOutline.IsHighlighted && IsInteractPressed())
        {
            Unlock();
        }
    }

    public void Unlock()
    {
        if (isUnlocked) return;
        isUnlocked = true;

        PlaySound(unlockSound);

        // 1. Вимикаємо ховер, щоб замок більше не підсвічувався
        if (hoverOutline != null)
        {
            hoverOutline.SetHighlighted(false);

            if (consumeKey && hoverOutline.RequiredItem != null)
            {
                Destroy(hoverOutline.RequiredItem.gameObject);
            }

            hoverOutline.enabled = false;
        }

        // 2. Від'єднуємо від стіни/люка (якщо колодка була дочірньою) і вмикаємо фізику
        transform.SetParent(null);

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();

        rb.isKinematic = false;
        rb.useGravity = true;

        // Легкий поштовх у бік камери + випадкове обертання для реалістичного падіння
        if (Camera.main != null)
        {
            Vector3 pushDir = (Camera.main.transform.position - transform.position).normalized;
            rb.AddForce(pushDir * pushOutForce, ForceMode.Impulse);
        }
        rb.AddTorque(Random.insideUnitSphere * 2f, ForceMode.Impulse);

        // 3. Запускаємо подію (можна прив'язати відкриття люка чи звук клацання)
        onUnlocked?.Invoke();

        // 4. Якщо задано час — прибираємо колодку
        if (destroyAfterSeconds > 0f)
        {
            Destroy(gameObject, destroyAfterSeconds);
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, soundVolume);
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