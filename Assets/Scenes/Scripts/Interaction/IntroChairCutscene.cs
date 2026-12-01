using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class IntroChairCutscene : MonoBehaviour
{
    public static bool IsCutsceneActive { get; private set; }

    [Header("Пробудження (відкривання очей)")]
    [SerializeField] private GameObject getUpObject;
    [SerializeField] private RectTransform topEyelid;
    [SerializeField] private RectTransform bottomEyelid;
    [SerializeField] private Image wakeUpFade;
    [SerializeField] private float initialBlackDelay = 0.4f;
    [SerializeField] private float firstOpenDuration = 1.0f;
    [SerializeField] private float halfOpenPause = 0.35f;
    [SerializeField] private float closeDuration = 0.45f;
    [SerializeField] private float closedPause = 0.3f;
    [SerializeField] private float finalOpenDuration = 1.2f;

    [Header("Гравець")]
    [SerializeField] private Transform playerCapsule;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private FirstPersonController firstPersonController;
    [SerializeField] private Transform cameraRoot;
    [SerializeField] private MonoBehaviour[] scriptsToDisable;

    [Header("Огляд сидячи")]
    [SerializeField] private float maxYawAngle = 45f;
    [SerializeField] private float maxPitchAngle = 30f;

    [Header("Точки позицій")]
    [SerializeField] private Transform seatPoint;
    [SerializeField] private Transform standPoint;

    [Header("Шнурок / Мотузка")]
    [SerializeField] private Rigidbody ropeRigidbody;
    [SerializeField] private float ropeDropForce = 2f;
    [SerializeField] private float ropeDisappearDelay = 3f;

    [Header("Звук визволення (утримання E)")]
    [SerializeField] private AudioSource ropeAudioSource;
    [SerializeField] private AudioClip ropeStrainSound;
    [SerializeField] [Range(0f, 1f)] private float ropeSoundVolume = 1f;

    [Header("Утримання E та тряска")]
    [SerializeField] private float holdDuration = 1.5f;
    [SerializeField] private float shakePositionAmount = 0.035f;
    [SerializeField] private float shakeRollAngle = 4.5f;
    [SerializeField] private float shakeSpeed = 28f;
    [SerializeField] private float shakeReturnSpeed = 5f;

    [Header("Налаштування катсцени")]
    [SerializeField] private float delayBeforeStandUp = 0.35f;
    [SerializeField] private float standUpDuration = 1.1f;

    [Header("UI (необов'язково)")]
    [SerializeField] private GameObject pressEPrompt;
    [SerializeField] private PlayerTutorial playerTutorial;

    private StarterAssetsInputs _input;
#if ENABLE_INPUT_SYSTEM
    private PlayerInput _playerInput;
#endif

    private bool _canLook;
    private bool _canUntie;
    private bool _isStandingUp;
    private float _holdTimer;
    private float _shakeWeight;

    private float _targetYaw;
    private float _currentYaw;
    private float _yawVelocity;
    private float _targetPitch;
    private float _currentPitch;
    private float _pitchVelocity;

    private Vector3 _initialCameraLocalPos;
    private Vector3 _currentShakePos;
    private float _currentShakeRoll;
    private float _currentShakePitch;

    private const float _threshold = 0.01f;

    private bool IsCurrentDeviceMouse
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            return _playerInput != null && _playerInput.currentControlScheme == "KeyboardMouse";
#else
            return true;
#endif
        }
    }

    private void Start()
    {
        if (ropeAudioSource == null)
            ropeAudioSource = GetComponent<AudioSource>();

        if (getUpObject != null)
            getUpObject.SetActive(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (OxygenDeathHandler.ShouldSkipIntro)
        {
            IsCutsceneActive = false;

            if (getUpObject != null) getUpObject.SetActive(false);
            if (topEyelid != null) topEyelid.gameObject.SetActive(false);
            if (bottomEyelid != null) bottomEyelid.gameObject.SetActive(false);
            if (wakeUpFade != null) wakeUpFade.gameObject.SetActive(false);
            if (pressEPrompt != null) pressEPrompt.SetActive(false);
            if (ropeRigidbody != null) ropeRigidbody.gameObject.SetActive(false);

            if (firstPersonController == null && playerCapsule != null)
                firstPersonController = playerCapsule.GetComponent<FirstPersonController>();

            SetPlayerControl(true);
            enabled = false;
            return;
        }

        IsCutsceneActive = true;

        if (firstPersonController == null && playerCapsule != null)
            firstPersonController = playerCapsule.GetComponent<FirstPersonController>();

        if (playerCapsule != null)
        {
            _input = playerCapsule.GetComponent<StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM
            _playerInput = playerCapsule.GetComponent<PlayerInput>();
#endif
        }

        if (cameraRoot == null && firstPersonController != null && firstPersonController.CinemachineCameraTarget != null)
            cameraRoot = firstPersonController.CinemachineCameraTarget.transform;

        SetPlayerControl(false);

        if (playerCapsule != null && seatPoint != null)
        {
            playerCapsule.position = seatPoint.position;
            playerCapsule.rotation = seatPoint.rotation;
        }

        if (cameraRoot != null)
        {
            _initialCameraLocalPos = cameraRoot.localPosition;
            cameraRoot.localRotation = Quaternion.identity;
        }

        if (ropeRigidbody != null)
        {
            ropeRigidbody.isKinematic = true;
        }

        if (pressEPrompt != null)
            pressEPrompt.SetActive(false);

        StartCoroutine(IntroFlowRoutine());
    }

    private void OnDestroy()
    {
        StopRopeSound();
        IsCutsceneActive = false;
    }

    private IEnumerator IntroFlowRoutine()
    {
        _canLook = false;
        _canUntie = false;

        if (topEyelid != null || bottomEyelid != null || wakeUpFade != null)
        {
            yield return StartCoroutine(WakeUpRoutine());
        }

        _canLook = true;

        if (playerTutorial != null)
        {
            yield return StartCoroutine(playerTutorial.RunLookStep());

            _canUntie = true;
            playerTutorial.ShowUntieStep();
        }
        else
        {
            _canUntie = true;
            if (pressEPrompt != null)
                pressEPrompt.SetActive(true);
        }
    }

    private IEnumerator WakeUpRoutine()
    {
        if (topEyelid != null) topEyelid.gameObject.SetActive(true);
        if (bottomEyelid != null) bottomEyelid.gameObject.SetActive(true);
        if (wakeUpFade != null) wakeUpFade.gameObject.SetActive(true);

        SetEyeOpenness(0f);
        yield return new WaitForSeconds(initialBlackDelay);

        yield return AnimateEyes(0f, 0.5f, firstOpenDuration);
        yield return new WaitForSeconds(halfOpenPause);

        yield return AnimateEyes(0.5f, 0f, closeDuration);
        yield return new WaitForSeconds(closedPause);

        yield return AnimateEyes(0f, 1f, finalOpenDuration);

        if (topEyelid != null) topEyelid.gameObject.SetActive(false);
        if (bottomEyelid != null) bottomEyelid.gameObject.SetActive(false);
        if (wakeUpFade != null) wakeUpFade.gameObject.SetActive(false);
    }

    private IEnumerator AnimateEyes(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.01f, duration));
            SetEyeOpenness(Mathf.Lerp(from, to, t));
            yield return null;
        }
        SetEyeOpenness(to);
    }

    private void SetEyeOpenness(float openness)
    {
        openness = Mathf.Clamp01(openness);

        if (topEyelid != null)
        {
            topEyelid.anchorMin = new Vector2(0f, Mathf.Lerp(0.5f, 1f, openness));
            topEyelid.anchorMax = new Vector2(1f, 1f);
            topEyelid.offsetMin = Vector2.zero;
            topEyelid.offsetMax = Vector2.zero;
        }

        if (bottomEyelid != null)
        {
            bottomEyelid.anchorMin = new Vector2(0f, 0f);
            bottomEyelid.anchorMax = new Vector2(1f, Mathf.Lerp(0.5f, 0f, openness));
            bottomEyelid.offsetMin = Vector2.zero;
            bottomEyelid.offsetMax = Vector2.zero;
        }

        if (wakeUpFade != null)
        {
            Color c = wakeUpFade.color;
            c.a = Mathf.Lerp(0.85f, 0f, openness);
            wakeUpFade.color = c;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            StopRopeSound();
            return;
        }

        if (!_canUntie || _isStandingUp) return;

        HandleUntieHold();
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;
        if (!_canLook || _isStandingUp) return;

        HandleSeatedLook();
        ApplyCameraTransform();
    }

    private void HandleSeatedLook()
    {
        if (cameraRoot == null || _input == null) return;

        float rotationSpeed = firstPersonController != null ? firstPersonController.RotationSpeed : 1.0f;
        float smoothTime = firstPersonController != null ? firstPersonController.CameraSmoothTime : 0.035f;

        bool hasInput = IsCurrentDeviceMouse
            ? _input.look.sqrMagnitude > 0f
            : _input.look.sqrMagnitude >= _threshold;

        if (hasInput)
        {
            float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;

            _targetPitch += _input.look.y * rotationSpeed * deltaTimeMultiplier;
            _targetYaw += _input.look.x * rotationSpeed * deltaTimeMultiplier;

            _targetPitch = Mathf.Clamp(_targetPitch, -maxPitchAngle, maxPitchAngle);
            _targetYaw = Mathf.Clamp(_targetYaw, -maxYawAngle, maxYawAngle);
        }

        if (smoothTime > 0f)
        {
            _currentPitch = Mathf.SmoothDamp(_currentPitch, _targetPitch, ref _pitchVelocity, smoothTime);
            _currentYaw = Mathf.SmoothDamp(_currentYaw, _targetYaw, ref _yawVelocity, smoothTime);
        }
        else
        {
            _currentPitch = _targetPitch;
            _currentYaw = _targetYaw;
        }
    }

    private void HandleUntieHold()
    {
        bool holdingE = IsEHeld();

        if (holdingE)
        {
            PlayRopeSound();

            _holdTimer += Time.deltaTime;
            _shakeWeight = Mathf.MoveTowards(_shakeWeight, 1f, Time.deltaTime * 6f);

            if (playerTutorial != null)
                playerTutorial.SetUntieProgress(_holdTimer / holdDuration);

            if (_holdTimer >= holdDuration)
            {
                StopRopeSound();
                StartCoroutine(StandUpRoutine());
            }
        }
        else
        {
            StopRopeSound();

            float returnFactor = 1f - Mathf.Exp(-shakeReturnSpeed * Time.deltaTime);
            _holdTimer = Mathf.Lerp(_holdTimer, 0f, returnFactor);
            if (_holdTimer < 0.01f) _holdTimer = 0f;

            _shakeWeight = Mathf.Lerp(_shakeWeight, 0f, returnFactor);

            if (playerTutorial != null)
                playerTutorial.SetUntieProgress(_holdTimer / holdDuration);
        }
    }

    private void PlayRopeSound()
    {
        if (ropeAudioSource == null || ropeStrainSound == null) return;

        if (ropeAudioSource.clip != ropeStrainSound)
            ropeAudioSource.clip = ropeStrainSound;

        ropeAudioSource.loop = true;
        ropeAudioSource.volume = ropeSoundVolume;

        if (!ropeAudioSource.isPlaying)
            ropeAudioSource.Play();
    }

    private void StopRopeSound()
    {
        if (ropeAudioSource != null && ropeAudioSource.isPlaying)
            ropeAudioSource.Stop();
    }

    private void ApplyCameraTransform()
    {
        if (cameraRoot == null) return;

        Vector3 targetShakePos = Vector3.zero;
        float targetShakeRoll = 0f;
        float targetShakePitch = 0f;

        if (_shakeWeight > 0.001f)
        {
            float t = Time.time * shakeSpeed;
            float progressBoost = Mathf.Lerp(0.6f, 1.3f, _holdTimer / holdDuration) * _shakeWeight;

            float offsetX = (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 2f * shakePositionAmount * progressBoost;
            float offsetY = (Mathf.PerlinNoise(0.2f, t) - 0.5f) * 2f * shakePositionAmount * progressBoost;

            targetShakePos = new Vector3(offsetX, offsetY, 0f);
            targetShakeRoll = Mathf.Sin(t * 0.85f) * shakeRollAngle * progressBoost;
            targetShakePitch = Mathf.Cos(t * 1.1f) * (shakeRollAngle * 0.4f) * progressBoost;
        }

        float smoothFactor = 1f - Mathf.Exp(-shakeReturnSpeed * 2f * Time.deltaTime);
        _currentShakePos = Vector3.Lerp(_currentShakePos, targetShakePos, smoothFactor);
        _currentShakeRoll = Mathf.Lerp(_currentShakeRoll, targetShakeRoll, smoothFactor);
        _currentShakePitch = Mathf.Lerp(_currentShakePitch, targetShakePitch, smoothFactor);

        cameraRoot.localPosition = _initialCameraLocalPos + _currentShakePos;
        cameraRoot.localRotation = Quaternion.Euler(_currentPitch + _currentShakePitch, _currentYaw, _currentShakeRoll);
    }

    private IEnumerator StandUpRoutine()
    {
        _isStandingUp = true;
        _canUntie = false;
        StopRopeSound();

        if (pressEPrompt != null)
            pressEPrompt.SetActive(false);

        if (playerTutorial != null)
            playerTutorial.HideCurrentStep();

        if (ropeRigidbody != null)
        {
            ropeRigidbody.isKinematic = false;
            ropeRigidbody.useGravity = true;
            Vector3 dropDir = (seatPoint != null ? seatPoint.forward : transform.forward) + Vector3.up * 0.25f;
            ropeRigidbody.AddForce(dropDir.normalized * ropeDropForce, ForceMode.Impulse);

            Destroy(ropeRigidbody.gameObject, ropeDisappearDelay);
        }

        float pauseElapsed = 0f;
        Vector3 camStartPos = cameraRoot != null ? cameraRoot.localPosition : Vector3.zero;
        Quaternion camStartRot = cameraRoot != null ? cameraRoot.localRotation : Quaternion.identity;

        while (pauseElapsed < delayBeforeStandUp)
        {
            pauseElapsed += Time.deltaTime;
            if (cameraRoot != null)
            {
                float k = Mathf.SmoothStep(0f, 1f, pauseElapsed / Mathf.Max(0.01f, delayBeforeStandUp));
                cameraRoot.localPosition = Vector3.Lerp(camStartPos, _initialCameraLocalPos, k);
                cameraRoot.localRotation = Quaternion.Slerp(camStartRot, Quaternion.Euler(_currentPitch, _currentYaw, 0f), k);
            }
            yield return null;
        }

        if (playerCapsule != null && seatPoint != null && standPoint != null)
        {
            float elapsed = 0f;
            Vector3 startPos = playerCapsule.position;
            Quaternion startRot = playerCapsule.rotation;
            Quaternion camRotBeforeStand = cameraRoot != null ? cameraRoot.localRotation : Quaternion.identity;

            while (elapsed < standUpDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / standUpDuration);

                playerCapsule.position = Vector3.Lerp(startPos, standPoint.position, t);
                playerCapsule.rotation = Quaternion.Slerp(startRot, standPoint.rotation, t);

                if (cameraRoot != null)
                {
                    cameraRoot.localPosition = _initialCameraLocalPos;
                    cameraRoot.localRotation = Quaternion.Slerp(camRotBeforeStand, Quaternion.identity, t);
                }
                yield return null;
            }

            playerCapsule.position = standPoint.position;
            playerCapsule.rotation = standPoint.rotation;

            if (cameraRoot != null)
            {
                cameraRoot.localPosition = _initialCameraLocalPos;
                cameraRoot.localRotation = Quaternion.identity;
            }
        }

        IsCutsceneActive = false;
        SetPlayerControl(true);

        if (playerTutorial != null)
            playerTutorial.StartWasdStep();

        enabled = false;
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

    private bool IsEHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.isPressed;
#else
        return Input.GetKey(KeyCode.E);
#endif
    }
}