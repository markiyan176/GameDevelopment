using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using StarterAssets;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class FinalDoorCutscene : MonoBehaviour
{
    [Header("Системи та ключ")]
    [SerializeField] private PlayerPickup playerPickup;
    [SerializeField] private PickableItem keyItem;
    [SerializeField] private bool hideKeyOnUse = true;

    [Header("Гравець")]
    [SerializeField] private Transform playerCapsule;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private FirstPersonController firstPersonController;
    [SerializeField] private Transform cameraRoot;
    [SerializeField] private MonoBehaviour[] scriptsToDisable;

    [Header("Початкові координати PlayerCapsule (перед дверима)")]
    [SerializeField] private Vector3 playerStartPosition = new Vector3(-14.89f, -3.769f, 16.666f);
    [SerializeField] private float playerStartYaw = -29.189f;
    [SerializeField] private float cameraStartPitch = 0f;
    [SerializeField] private float teleportDuration = 0.8f;

    [Header("Двері")]
    [SerializeField] private Transform doorTransform;
    [SerializeField] private Vector3 doorClosedEuler = new Vector3(0f, 55.191f, 0f);
    [SerializeField] private Vector3 doorOpenEuler = new Vector3(0f, -46.15f, 0f);
    [SerializeField] private float doorOpenDuration = 1.6f;

    [Header("Кінцеві координати PlayerCapsule (кроки після відкриття дверей)")]
    [SerializeField] private Vector3 playerEndPosition = new Vector3(-16.09f, -3.769f, 18.8f);
    [SerializeField] private float playerEndYaw = -29.189f;
    [SerializeField] private float cameraEndPitch = 0f;
    [SerializeField] private float walkDuration = 2.2f;
    [SerializeField] private float stepBobFrequency = 6.5f;
    [SerializeField] private float stepBobAmplitude = 0.045f;

    [Header("Засліплення світлом (білий екран)")]
    [SerializeField] private Image whiteFlashImage;
    [SerializeField] private float flashStartDelay = 0.6f;
    [SerializeField] private float flashFadeDuration = 1.8f;
    [SerializeField] private float holdWhiteBeforeCredits = 0.8f;

    [Header("Титри (вибери UI-панель АБО назву сцени)")]
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private string creditsSceneName = "";

    [Header("Звуки")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip doorOpenSound;

    [Header("Кімната, яку приховати на білому екрані")]
    [SerializeField] private GameObject roomToHide;

    private HoverOutline _hoverOutline;
    private bool _cutsceneStarted;

    private void Awake()
    {
        if (doorTransform == null)
            doorTransform = transform;

        _hoverOutline = GetComponent<HoverOutline>();
        if (_hoverOutline == null && doorTransform != null)
        {
            _hoverOutline = doorTransform.GetComponentInChildren<HoverOutline>();
            if (_hoverOutline == null)
                _hoverOutline = doorTransform.GetComponentInParent<HoverOutline>();
        }
    }

    private void Start()
    {
        if (firstPersonController == null && playerCapsule != null)
            firstPersonController = playerCapsule.GetComponent<FirstPersonController>();

        if (characterController == null && playerCapsule != null)
            characterController = playerCapsule.GetComponent<CharacterController>();

        if (playerPickup == null && playerCapsule != null)
            playerPickup = playerCapsule.GetComponent<PlayerPickup>();

        if (cameraRoot == null && firstPersonController != null && firstPersonController.CinemachineCameraTarget != null)
            cameraRoot = firstPersonController.CinemachineCameraTarget.transform;

        if (whiteFlashImage != null)
        {
            Color c = whiteFlashImage.color;
            c.a = 0f;
            whiteFlashImage.color = c;
            whiteFlashImage.gameObject.SetActive(false);
        }

        if (creditsPanel != null)
            creditsPanel.SetActive(false);
    }

    private void Update()
    {
        if (_cutsceneStarted || Time.timeScale == 0f || playerCapsule == null) return;
        if (_hoverOutline == null || !_hoverOutline.IsHighlighted) return;
        if (!WasInteractPressed()) return;

        if (playerPickup != null && keyItem != null && !playerPickup.IsHolding(keyItem))
            return;

        _cutsceneStarted = true;

        // Ключ зникає з рук одразу в момент натискання E
        if (hideKeyOnUse && keyItem != null)
        {
            if (playerPickup != null)
                playerPickup.ReleaseItem(keyItem);

            keyItem.gameObject.SetActive(false);
        }

        StartCoroutine(PlayFinalCutscene());
    }

    private IEnumerator PlayFinalCutscene()
    {
        if (_hoverOutline != null)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }

        SetPlayerControl(false);

        // 1. Плавна телепортація гравця в початкову точку перед дверима
        Vector3 startPos = playerCapsule.localPosition;
        Quaternion startRot = playerCapsule.localRotation;
        Quaternion targetStartRot = Quaternion.Euler(0f, playerStartYaw, 0f);

        Quaternion camStartRot = cameraRoot != null ? cameraRoot.localRotation : Quaternion.identity;
        Quaternion camTargetStartRot = Quaternion.Euler(cameraStartPitch, 0f, 0f);

        float elapsed = 0f;
        while (elapsed < teleportDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.01f, teleportDuration));

            playerCapsule.localPosition = Vector3.Lerp(startPos, playerStartPosition, t);
            playerCapsule.localRotation = Quaternion.Slerp(startRot, targetStartRot, t);

            if (cameraRoot != null)
                cameraRoot.localRotation = Quaternion.Slerp(camStartRot, camTargetStartRot, t);

            yield return null;
        }

        playerCapsule.localPosition = playerStartPosition;
        playerCapsule.localRotation = targetStartRot;
        if (cameraRoot != null)
            cameraRoot.localRotation = camTargetStartRot;

        // 2. Плавне відкривання дверей (гравець стоїть і чекає)
        if (audioSource != null && doorOpenSound != null)
            audioSource.PlayOneShot(doorOpenSound);

        Quaternion doorStart = Quaternion.Euler(doorClosedEuler);
        Quaternion doorEnd = Quaternion.Euler(doorOpenEuler);

        elapsed = 0f;
        while (elapsed < doorOpenDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.01f, doorOpenDuration));
            doorTransform.localRotation = Quaternion.Slerp(doorStart, doorEnd, t);
            yield return null;
        }
        doorTransform.localRotation = doorEnd;

        // 3. Кроки до кінцевої точки (ПІСЛЯ відкриття дверей) + засліплення білим світлом
        Coroutine flashRoutine = StartCoroutine(WhiteFlashRoutine());

        // Запускаємо плавне затихання фонового звуку одразу, поки екран біліє
        if (roomToHide != null)
        {
            RoomAmbientZone ambientZone = roomToHide.GetComponent<RoomAmbientZone>();
            if (ambientZone != null)
                ambientZone.enabled = false;
        }

        Vector3 walkStartPos = playerCapsule.localPosition;
        Quaternion walkStartRot = playerCapsule.localRotation;
        Quaternion walkEndRot = Quaternion.Euler(0f, playerEndYaw, 0f);

        Quaternion camWalkStartRot = cameraRoot != null ? cameraRoot.localRotation : Quaternion.identity;
        Quaternion camWalkEndRot = Quaternion.Euler(cameraEndPitch, 0f, 0f);

        Vector3 initialCamLocalPos = cameraRoot != null ? cameraRoot.localPosition : Vector3.zero;

        elapsed = 0f;
        while (elapsed < walkDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, walkDuration));

            playerCapsule.localPosition = Vector3.Lerp(walkStartPos, playerEndPosition, t);
            playerCapsule.localRotation = Quaternion.Slerp(walkStartRot, walkEndRot, t);

            if (cameraRoot != null)
            {
                cameraRoot.localRotation = Quaternion.Slerp(camWalkStartRot, camWalkEndRot, t);
                float bobOffset = Mathf.Sin(elapsed * stepBobFrequency) * stepBobAmplitude;
                cameraRoot.localPosition = initialCamLocalPos + new Vector3(0f, bobOffset, 0f);
            }

            yield return null;
        }

        playerCapsule.localPosition = playerEndPosition;
        playerCapsule.localRotation = walkEndRot;
        if (cameraRoot != null)
        {
            cameraRoot.localPosition = initialCamLocalPos;
            cameraRoot.localRotation = camWalkEndRot;
        }

        yield return flashRoutine;

        bool isScriptInsideRoom = roomToHide != null && transform.IsChildOf(roomToHide.transform);

        if (roomToHide != null && !isScriptInsideRoom)
            roomToHide.SetActive(false);

        if (holdWhiteBeforeCredits > 0f)
            yield return new WaitForSeconds(holdWhiteBeforeCredits);

        // 4. Запуск титрів
        if (!string.IsNullOrEmpty(creditsSceneName))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(creditsSceneName);
        }
        else if (creditsPanel != null)
        {
            creditsPanel.SetActive(true);

            // Якщо скрипт усередині кімнати — ховаємо її тепер, коли титри вже активні
            if (isScriptInsideRoom && roomToHide != null)
                roomToHide.SetActive(false);
        }
    }

    private IEnumerator WhiteFlashRoutine()
    {
        if (whiteFlashImage == null) yield break;

        if (flashStartDelay > 0f)
            yield return new WaitForSeconds(flashStartDelay);

        whiteFlashImage.gameObject.SetActive(true);
        Color c = whiteFlashImage.color;
        c.a = 0f;
        whiteFlashImage.color = c;

        float elapsed = 0f;
        while (elapsed < flashFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.01f, flashFadeDuration));
            c.a = t;
            whiteFlashImage.color = c;
            yield return null;
        }

        c.a = 1f;
        whiteFlashImage.color = c;
    }

    private void SetPlayerControl(bool state)
    {
        if (characterController != null)
            characterController.enabled = state;

        if (firstPersonController != null)
            firstPersonController.enabled = state;

        if (scriptsToDisable == null) return;
        foreach (MonoBehaviour script in scriptsToDisable)
        {
            if (script != null)
                script.enabled = state;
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