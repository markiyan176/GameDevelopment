using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(HoverOutline))]
public class ArcadeCoinReceiver : MonoBehaviour
{
    [Header("Посилання")]
    [SerializeField] private PlayerPickup playerPickup;
    [SerializeField] private ArcadeScreenUI arcadeScreenUI;

    [Header("Монети, які приймає автомат")]
    [SerializeField] private PickableItem[] acceptedCoins;

    [Header("Анімація закидання монети")]
    [Tooltip("Батьківський об'єкт, у якому знімались координати Coin4 (1) (наприклад, roomPlay)")]
    [SerializeField] private Transform coinAnimationParent;
    [SerializeField] private Vector3 startLocalPosition = new Vector3(-47.61f, 8.28f, 8.43f);
    [SerializeField] private Vector3 startLocalRotation = new Vector3(1.982f, -89.197f, -87.828f);
    [SerializeField] private Vector3 endLocalPosition = new Vector3(-52.62f, 8.11f, 8.5f);
    [SerializeField] private Vector3 endLocalRotation = new Vector3(1.982f, -89.197f, -87.828f);
    [SerializeField] private Vector3 coinLocalScale = Vector3.one;
    [SerializeField] private float insertDuration = 0.4f;

    [Header("Звук")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip coinInsertSound;
    [SerializeField] private AudioClip completeSound;
    [SerializeField] private AudioClip knifeEjectSound;
    [SerializeField, Range(0f, 1f)] private float knifeEjectVolume = 1f;

    [Header("Нагорода: виліт ножа після 4 монет")]
    [SerializeField] private PickableItem rewardKnife;
    [SerializeField] private Vector3 knifeStartLocalPosition = new Vector3(-53.45f, 0.31f, 6.42f);
    [SerializeField] private Vector3 knifeStartLocalRotation = new Vector3(0f, 89.326f, 180f);
    [SerializeField] private Vector3 knifeEndLocalPosition = new Vector3(-47.53f, 0.31f, 6.42f);
    [SerializeField] private Vector3 knifeEndLocalRotation = new Vector3(0f, 114.03f, 180f);
    [SerializeField] private float knifeEjectDuration = 0.5f;
    [Tooltip("Висота підльоту (постав 0, якщо ніж має просто виїхати по підлозі)")]
    [SerializeField] private float knifeArcHeight = 0.25f;

    [Header("Підказка E (необов'язково)")]
    [SerializeField] private GameObject interactPromptObject;

    private HoverOutline _hoverOutline;
    private bool _isInserting = false;
    private bool _knifeEjected = false;

    private void Awake()
    {
        _hoverOutline = GetComponent<HoverOutline>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (_hoverOutline != null)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }

        if (interactPromptObject != null)
            interactPromptObject.SetActive(false);

        // Ховаємо ніж на старті, поки не закинуті всі 4 монети
        if (rewardKnife != null)
            rewardKnife.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (_isInserting || (arcadeScreenUI != null && arcadeScreenUI.IsComplete))
        {
            DisableHoverAndPrompt();
            return;
        }

        PickableItem heldCoin = GetHeldAcceptedCoin();
        bool isHoldingAnyCoin = heldCoin != null;

        if (_hoverOutline != null && _hoverOutline.enabled != isHoldingAnyCoin)
        {
            if (!isHoldingAnyCoin)
                _hoverOutline.SetHighlighted(false);

            _hoverOutline.enabled = isHoldingAnyCoin;
        }

        bool canInsert = isHoldingAnyCoin && _hoverOutline != null && _hoverOutline.IsHighlighted;

        if (interactPromptObject != null && interactPromptObject.activeSelf != canInsert)
            interactPromptObject.SetActive(canInsert);

        if (canInsert && WasInteractPressed())
        {
            StartCoroutine(InsertCoinRoutine(heldCoin));
        }
    }

    private PickableItem GetHeldAcceptedCoin()
    {
        if (playerPickup == null || acceptedCoins == null) return null;

        for (int i = 0; i < acceptedCoins.Length; i++)
        {
            PickableItem coin = acceptedCoins[i];
            if (coin != null && playerPickup.IsHolding(coin))
                return coin;
        }

        return null;
    }

    private IEnumerator InsertCoinRoutine(PickableItem coin)
    {
        _isInserting = true;
        DisableHoverAndPrompt();

        // 1. Звільняємо руку і вимикаємо PickableItem, щоб монету не тягнуло назад у руку
        playerPickup.ReleaseItem(coin);
        coin.SetLocked(true);
        coin.enabled = false;

        HoverOutline coinHover = coin.GetComponent<HoverOutline>();
        if (coinHover != null)
        {
            coinHover.SetHighlighted(false);
            coinHover.enabled = false;
        }

        Rigidbody coinRb = coin.GetComponent<Rigidbody>();
        if (coinRb != null)
        {
            coinRb.isKinematic = true;
            coinRb.useGravity = false;
        }

        // 2. Переносимо монету в ту ж систему координат, де ти знімав позицію Coin4 (1)
        coin.transform.SetParent(coinAnimationParent, false);
        coin.transform.localPosition = startLocalPosition;
        coin.transform.localRotation = Quaternion.Euler(startLocalRotation);
        coin.transform.localScale = coinLocalScale;

        // 2.5. Звук закидання монетки
        if (audioSource != null && coinInsertSound != null)
            audioSource.PlayOneShot(coinInsertSound);

        // 3. Плавно переміщуємо в слот
        Quaternion startRot = Quaternion.Euler(startLocalRotation);
        Quaternion endRot = Quaternion.Euler(endLocalRotation);
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, insertDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            coin.transform.localPosition = Vector3.Lerp(startLocalPosition, endLocalPosition, smoothT);
            coin.transform.localRotation = Quaternion.Slerp(startRot, endRot, smoothT);
            yield return null;
        }

        coin.transform.localPosition = endLocalPosition;
        coin.transform.localRotation = endRot;

        // 4. Ховаємо монету й оновлюємо рахунок на екрані
        coin.gameObject.SetActive(false);

        if (arcadeScreenUI != null)
            arcadeScreenUI.AddCoin();

        // 5. Якщо це була остання монета — програємо звук, чекаємо його завершення і викидаємо ніж
        if (!_knifeEjected && arcadeScreenUI != null && arcadeScreenUI.IsComplete && rewardKnife != null)
        {
            _knifeEjected = true;

            if (audioSource != null && completeSound != null)
            {
                audioSource.PlayOneShot(completeSound);
                yield return new WaitForSeconds(completeSound.length);
            }

            yield return StartCoroutine(EjectKnifeRoutine());
        }

        _isInserting = false;
    }

    private IEnumerator EjectKnifeRoutine()
    {
        rewardKnife.gameObject.SetActive(true);
        rewardKnife.SetLocked(true);

        if (audioSource != null && knifeEjectSound != null)
            audioSource.PlayOneShot(knifeEjectSound, knifeEjectVolume);

        HoverOutline knifeHover = rewardKnife.GetComponent<HoverOutline>();
        if (knifeHover != null)
        {
            knifeHover.SetHighlighted(false);
            knifeHover.enabled = false;
        }

        Rigidbody knifeRb = rewardKnife.GetComponent<Rigidbody>();
        if (knifeRb != null)
        {
            knifeRb.isKinematic = true;
            knifeRb.useGravity = false;
        }

        Quaternion startRot = Quaternion.Euler(knifeStartLocalRotation);
        Quaternion endRot = Quaternion.Euler(knifeEndLocalRotation);

        rewardKnife.transform.localPosition = knifeStartLocalPosition;
        rewardKnife.transform.localRotation = startRot;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, knifeEjectDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            Vector3 pos = Vector3.Lerp(knifeStartLocalPosition, knifeEndLocalPosition, smoothT);
            pos.y += Mathf.Sin(t * Mathf.PI) * knifeArcHeight;

            rewardKnife.transform.localPosition = pos;
            rewardKnife.transform.localRotation = Quaternion.Slerp(startRot, endRot, smoothT);
            yield return null;
        }

        rewardKnife.transform.localPosition = knifeEndLocalPosition;
        rewardKnife.transform.localRotation = endRot;

        // Після приземлення дозволяємо підібрати ніж
        if (knifeHover != null)
            knifeHover.enabled = true;

        rewardKnife.SetLocked(false);
    }

    private void DisableHoverAndPrompt()
    {
        if (interactPromptObject != null && interactPromptObject.activeSelf)
            interactPromptObject.SetActive(false);

        if (_hoverOutline != null && _hoverOutline.enabled)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }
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