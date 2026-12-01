using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(HoverOutline))]
[RequireComponent(typeof(PickableItem))]
public class CoinStringCuttable : MonoBehaviour
{
    [Header("Посилання на гравця та ножиці")]
    [SerializeField] private PlayerPickup playerPickup;
    [SerializeField] private PickableItem scissorsItem;

    [Header("Шнурок")]
    [SerializeField] private GameObject stringObject;

    [Header("Анімація падіння (локальні координати з Inspector)")]
    [SerializeField] private Vector3 landLocalPosition = new Vector3(-29.04f, 0.046f, 125.698f);
    [SerializeField] private Vector3 landLocalRotation = new Vector3(0f, -36.47f, 0f);
    [SerializeField] private float fallDuration = 0.45f;

    [Header("Звук")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip cutSound;
    [SerializeField] private AudioClip landSound;

    [Header("Підказка E (необов'язково)")]
    [SerializeField] private GameObject interactPromptObject;

    private HoverOutline _hoverOutline;
    private PickableItem _coinPickable;
    private Rigidbody _rb;
    private bool _isCut = false;

    private void Awake()
    {
        _hoverOutline = GetComponent<HoverOutline>();
        _coinPickable = GetComponent<PickableItem>();
        _rb = GetComponent<Rigidbody>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // Якщо на монеті залишився Rigidbody — вимикаємо фізику, щоб вона не провалювалася
        if (_rb != null)
        {
            _rb.isKinematic = true;
            _rb.useGravity = false;
        }

        // Блокуємо підбір і вимикаємо ховер на старті
        _coinPickable.SetLocked(true);
        _hoverOutline.SetHighlighted(false);
        _hoverOutline.enabled = false;

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);
    }

    private void Update()
    {
        if (_isCut) return;

        bool isHoldingScissors = playerPickup != null && scissorsItem != null && playerPickup.IsHolding(scissorsItem);

        // Вмикаємо HoverOutline тільки коли в руках ножиці
        if (_hoverOutline.enabled != isHoldingScissors)
        {
            if (!isHoldingScissors)
                _hoverOutline.SetHighlighted(false);

            _hoverOutline.enabled = isHoldingScissors;
        }

        bool isLookingAtCoin = isHoldingScissors && _hoverOutline.IsHighlighted;

        if (interactPromptObject != null && interactPromptObject.activeSelf != isLookingAtCoin)
            interactPromptObject.SetActive(isLookingAtCoin);

        if (isLookingAtCoin && WasInteractPressed())
        {
            StartCoroutine(CutAndLandRoutine());
        }
    }

    private IEnumerator CutAndLandRoutine()
    {
        _isCut = true;

        if (audioSource != null && cutSound != null)
            audioSource.PlayOneShot(cutSound);

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        // Вимикаємо ховер на час падіння
        _hoverOutline.SetHighlighted(false);
        _hoverOutline.enabled = false;

        // 1. Зникає шнурок
        if (stringObject != null)
            stringObject.SetActive(false);

        // 2. Звільняємо руку і ховаємо ножиці
        if (scissorsItem != null)
        {
            if (playerPickup != null)
                playerPickup.ReleaseItem(scissorsItem);

            scissorsItem.gameObject.SetActive(false);
        }

        // 3. Анімація падіння в цільові координати
        Vector3 startPos = transform.localPosition;
        Quaternion startRot = transform.localRotation;
        Quaternion targetRot = Quaternion.Euler(landLocalRotation);

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fallDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easeIn = t * t; // прискорення, як при падінні

            transform.localPosition = Vector3.Lerp(startPos, landLocalPosition, easeIn);
            transform.localRotation = Quaternion.Slerp(startRot, targetRot, easeIn);
            yield return null;
        }

        transform.localPosition = landLocalPosition;
        transform.localRotation = targetRot;

        // Звук у момент падіння монетки
        if (audioSource != null && landSound != null)
            audioSource.PlayOneShot(landSound);

        // 4. Після приземлення вмикаємо ховер і дозволяємо підбір
        _hoverOutline.enabled = true;
        _coinPickable.SetLocked(false);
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