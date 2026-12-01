using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class DoorEscapeCutscene : MonoBehaviour
{
    [Header("Посилання на системи")]
    [SerializeField] private PipeLeakManager pipeLeakManager;
    [SerializeField] private RoomFloodController roomFloodController;
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private PlayerPickup playerPickup;
    [SerializeField] private PickableItem keyItem;

    [Header("Активація нової кімнати на старті")]
    [Tooltip("Перетягни сюди об'єкт room, який має увімкнутися на початку кат-сцени")]
    [SerializeField] private GameObject roomToActivateOnStart;
    [Tooltip("Додаткові об'єкти, які також мають увімкнутися на старті")]
    [SerializeField] private GameObject[] extraObjectsToActivateOnStart;

    [Header("Приховування UI та вимкнення взаємодії")]
    [SerializeField] private GameObject crosshairObject;
    [Tooltip("Перетягни сюди скрипти взаємодії/Raycast з PlayerCapsule або MainCamera")]
    [SerializeField] private MonoBehaviour[] interactionScriptsToDisable;

    [Header("Приховування підводного UI (необов'язково)")]
    [Tooltip("Перетягни сюди UnderwaterPanel та об'єкт Oxygen із Canvas")]
    [SerializeField] private GameObject[] underwaterAndOxygenUi;

    [Header("Попередження (якщо вода ще не зійшла)")]
    [SerializeField] private TMP_Text warningText;
    [SerializeField] private string waterWarningMessage = "Can't open it yet — the water needs to drain first";
    [SerializeField] private float warningDuration = 3f;

    [Header("Двері, ключ та труби")]
    [SerializeField] private Transform doorPivot;
    [SerializeField] private float doorOpenLocalY = -46.817f;
    [SerializeField] private float doorOpenDuration = 1.0f;
    [SerializeField] private Transform keyLockSlot;
    [SerializeField] private Transform keyAnchor;
    [SerializeField] private Vector3 keyTurnAxis = Vector3.forward;
    [SerializeField] private float keyInsertDuration = 0.9f;
    [SerializeField] private float keyTurnDuration = 1.3f;

    [Header("Тряска труб і посилений прорив")]
    [SerializeField] private Transform pipesRoot;
    [SerializeField] private float pipeShakeDuration = 2.0f;
    [SerializeField] private float pipeShakeMagnitude = 0.015f;
    [SerializeField] private float burstDelayBetweenLeaks = 0.3f;
    [SerializeField] private float burstPressureMultiplier = 2.5f;
    [SerializeField] private float cutsceneFloodRiseSpeed = 0.125f;
    [SerializeField] private float pipesLookAroundAngle = 5f;
    [SerializeField] private GameObject[] cutsceneBursts;

    [Header("Звуки кат-сцени")]
    [SerializeField] private AudioSource cutsceneAudioSource;
    [SerializeField] private AudioClip keyInsertSound;
    [SerializeField, Range(0f, 1f)] private float keyInsertVolume = 1f;
    [SerializeField] private AudioClip pipeShakeSound;
    [SerializeField, Range(0f, 1f)] private float pipeShakeVolume = 1f;
    [SerializeField] private AudioClip waterBurstSound;
    [SerializeField, Range(0f, 1f)] private float waterBurstVolume = 1f;
    [SerializeField] private AudioClip doorOpenSound;
    [SerializeField, Range(0f, 1f)] private float doorOpenVolume = 1f;
    [SerializeField] private AudioClip slideSound;
    [SerializeField, Range(0f, 1f)] private float slideVolume = 1f;
    [SerializeField] private AudioClip doorCloseSound;
    [SerializeField, Range(0f, 1f)] private float doorCloseVolume = 1f;

    [Header("Підміна стін (поки гравець лежить відвернутим)")]
    [SerializeField] private GameObject[] objectsToDisableOnSwap;
    [SerializeField] private GameObject[] objectsToEnableOnSwap;

    [Header("Точки камери (локальні координати MainCamera)")]
    [SerializeField] private Vector3 lockCamPos = new Vector3(-0.756393f, 1.229401f, 1.075984f);
    [SerializeField] private Vector3 lockCamRot = new Vector3(37.399f, -29.092f, -0.58f);

    [SerializeField] private Vector3 pipesLookPos = new Vector3(-0.7897311f, 1.234901f, 1.101889f);
    [SerializeField] private Vector3 pipesLookRot = new Vector3(4.703f, 155.91f, -0.043f);

    [SerializeField] private Vector3 scaredCamPos = new Vector3(-1.130946f, 1.229713f, 0.9304928f);
    [SerializeField] private Vector3 scaredCamRot = new Vector3(10f, -29.478f, -0.557f);

    [SerializeField] private Vector3 finalCamPos = new Vector3(-2.084886f, 1.23851f, 2.289835f);
    [SerializeField] private Vector3 finalCamRot = new Vector3(11.002f, -29.303f, -0.131f);

    [Header("Ледь помітне похитування камери (тільки замок і труби)")]
    [SerializeField] private float idleSwayPitchAmplitude = 0.35f;
    [SerializeField] private float idleSwayYawAmplitude = 0.22f;
    [SerializeField] private float idleSwayFrequency = 1.15f;

    [Header("Стрибок і падіння в наступну кімнату")]
    [SerializeField] private float diveDuration = 0.85f;
    [SerializeField] private float diveArcHeight = 0.35f;
    [Range(0.4f, 0.9f)]
    [Tooltip("На якій частині шляху гравець приземляється (решту проскользує по підлозі)")]
    [SerializeField] private float diveLandingProgress = 0.68f;
    [SerializeField] private float slideDuration = 0.55f;
    [SerializeField] private float fallenCameraDropY = 0.75f;
    [SerializeField] private float fallenRollZ = 18f;
    [SerializeField] private float lieDownPause = 0.9f;
    [SerializeField] private float standUpDuration = 1.7f;

    [Tooltip("Перетягни сюди LeftHoldPoint і RightHoldPoint із MainCamera")]
    [SerializeField] private Transform[] handHoldPoints;

#if UNITY_EDITOR
    [Header("Тестування (тільки в Editor)")]
    [SerializeField] private bool enableDebugKey = true;

    [ContextMenu("▶ Запустити кат-сцену зараз")]
    public void DebugStartCutscene()
    {
        if (!Application.isPlaying || _cutsceneStarted) return;
        _cutsceneStarted = true;
        StartCoroutine(CutsceneRoutine());
    }
#endif

    private HoverOutline _hoverOutline;
    private Coroutine _warningCoroutine;
    private Coroutine _idleSwayCoroutine;
    private readonly List<GameObject> _deferredDisable = new List<GameObject>();
    private bool _cutsceneStarted = false;

    private void Awake()
    {
        if (doorPivot == null) doorPivot = transform;

        if (cutsceneAudioSource == null)
            cutsceneAudioSource = GetComponent<AudioSource>();

        if (cutsceneAudioSource == null)
        {
            cutsceneAudioSource = gameObject.AddComponent<AudioSource>();
            cutsceneAudioSource.playOnAwake = false;
            cutsceneAudioSource.loop = false;
            cutsceneAudioSource.spatialBlend = 0f; // 2D для чіткого звучання під час кат-сцени
        }

        _hoverOutline = GetComponent<HoverOutline>();
        if (_hoverOutline == null && doorPivot != null)
        {
            _hoverOutline = doorPivot.GetComponentInChildren<HoverOutline>();
            if (_hoverOutline == null)
                _hoverOutline = doorPivot.GetComponentInParent<HoverOutline>();
        }

        if (warningText != null) warningText.gameObject.SetActive(false);
    }

    private void PlayCutsceneSound(AudioClip clip, float volume, bool stopPrevious = false)
    {
        if (cutsceneAudioSource == null) return;

        if (stopPrevious)
            cutsceneAudioSource.Stop();

        if (clip != null)
            cutsceneAudioSource.PlayOneShot(clip, volume);
    }

    private void SilenceOldRoomAudio()
    {
        if (pipeLeakManager != null)
        {
            pipeLeakManager.StopSpawningNewLeaks();
            StopAllAudioSourcesInHierarchy(pipeLeakManager.transform);
            pipeLeakManager.enabled = false;
        }

        if (roomFloodController != null)
        {
            StopAllAudioSourcesInHierarchy(roomFloodController.transform);
            roomFloodController.enabled = false;
        }

        if (objectsToDisableOnSwap != null)
        {
            for (int i = 0; i < objectsToDisableOnSwap.Length; i++)
            {
                if (objectsToDisableOnSwap[i] != null)
                    StopAllAudioSourcesInHierarchy(objectsToDisableOnSwap[i].transform);
            }
        }
    }

    private void StopAllAudioSourcesInHierarchy(Transform root)
    {
        if (root == null) return;

        AudioSource[] sources = root.GetComponentsInChildren<AudioSource>(true);
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource src = sources[i];
            if (src == null || src == cutsceneAudioSource) continue;

            src.Stop();
            src.volume = 0f;
            src.enabled = false;
        }
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (enableDebugKey && !_cutsceneStarted && WasDebugKeyPressed())
        {
            DebugStartCutscene();
            return;
        }
#endif

        if (_cutsceneStarted) return;
        if (_hoverOutline == null || !_hoverOutline.IsHighlighted) return;
        if (!WasInteractPressed()) return;

        if (playerPickup != null && keyItem != null && !playerPickup.IsHolding(keyItem))
            return;

        bool leaksActive = pipeLeakManager != null && pipeLeakManager.HasActiveLeaks;
        bool waterNotDrained = roomFloodController != null && !roomFloodController.IsDrained;

        if (leaksActive || waterNotDrained)
        {
            ShowWarning();
            return;
        }

        _cutsceneStarted = true;
        StartCoroutine(CutsceneRoutine());
    }

    private void HideHeldItemsExceptKey()
    {
        if (handHoldPoints == null) return;

        for (int i = 0; i < handHoldPoints.Length; i++)
        {
            Transform holdPoint = handHoldPoints[i];
            if (holdPoint == null) continue;

            // Проходимо з кінця, бо ReleaseItem може змінити ієрархію
            for (int j = holdPoint.childCount - 1; j >= 0; j--)
            {
                Transform child = holdPoint.GetChild(j);

                // Ключ не чіпаємо — він потрібен для анімації замка
                if (keyItem != null && (child == keyItem.transform || keyItem.transform.IsChildOf(child)))
                    continue;

                if (playerPickup != null && child.TryGetComponent(out PickableItem item))
                    playerPickup.ReleaseItem(item);

                child.gameObject.SetActive(false);
            }
        }
    }

    private void ShowWarning()
    {
        if (warningText == null) return;

        if (_warningCoroutine != null)
            StopCoroutine(_warningCoroutine);

        _warningCoroutine = StartCoroutine(WarningRoutine());
    }

    private IEnumerator WarningRoutine()
    {
        warningText.text = waterWarningMessage;
        warningText.gameObject.SetActive(true);
        yield return new WaitForSeconds(warningDuration);
        warningText.gameObject.SetActive(false);
        _warningCoroutine = null;
    }

    private void HideUnderwaterUi()
    {
        if (underwaterAndOxygenUi == null) return;

        for (int i = 0; i < underwaterAndOxygenUi.Length; i++)
        {
            if (underwaterAndOxygenUi[i] != null)
                underwaterAndOxygenUi[i].SetActive(false);
        }
    }

    private void SetInteractionEnabled(bool isEnabled)
    {
        if (playerPickup != null)
            playerPickup.enabled = isEnabled;

        if (interactionScriptsToDisable != null)
        {
            for (int i = 0; i < interactionScriptsToDisable.Length; i++)
            {
                if (interactionScriptsToDisable[i] != null)
                    interactionScriptsToDisable[i].enabled = isEnabled;
            }
        }

        if (crosshairObject != null)
        {
            crosshairObject.SetActive(isEnabled);
            foreach (Graphic g in crosshairObject.GetComponentsInChildren<Graphic>(true))
                g.enabled = isEnabled;
        }

        if (!isEnabled)
        {
            foreach (HoverOutline outline in FindObjectsOfType<HoverOutline>())
                outline.SetHighlighted(false);

            if (keyItem != null && keyItem.TryGetComponent(out HoverOutline keyOutline))
                keyOutline.enabled = false;
        }
    }

    private float GetBurstsTotalDuration()
    {
        if (cutsceneBursts == null || burstDelayBetweenLeaks <= 0f)
            return 0f;

        int validBursts = 0;
        for (int i = 0; i < cutsceneBursts.Length; i++)
        {
            if (cutsceneBursts[i] != null)
                validBursts++;
        }

        return validBursts * burstDelayBetweenLeaks;
    }

    private IEnumerator PipesLookAroundRoutine(Transform playerTr, float totalDuration)
    {
        if (totalDuration <= 0.01f) yield break;

        Quaternion baseYaw = playerTr.localRotation;
        Quaternion leftYaw = baseYaw * Quaternion.Euler(0f, -pipesLookAroundAngle, 0f);
        Quaternion rightYaw = baseYaw * Quaternion.Euler(0f, pipesLookAroundAngle, 0f);

        // 40% часу — поворот із центру на -5°, 60% часу — плавний прохід із -5° до +5°
        float firstPhase = totalDuration * 0.4f;
        float secondPhase = totalDuration * 0.6f;

        float elapsed = 0f;
        while (elapsed < firstPhase)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / firstPhase));
            playerTr.localRotation = Quaternion.Slerp(baseYaw, leftYaw, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < secondPhase)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / secondPhase));
            playerTr.localRotation = Quaternion.Slerp(leftYaw, rightYaw, t);
            yield return null;
        }

        playerTr.localRotation = rightYaw;
    }

    private IEnumerator CutsceneRoutine()
    {
        // Вимикаємо всю взаємодію, центральну точку та ховери
        SetInteractionEnabled(false);
        HideHeldItemsExceptKey();

        // 0. Активуємо нову кімнату та додаткові об'єкти на старті анімації
        if (roomToActivateOnStart != null)
            roomToActivateOnStart.SetActive(true);

        if (extraObjectsToActivateOnStart != null)
        {
            for (int i = 0; i < extraObjectsToActivateOnStart.Length; i++)
            {
                if (extraObjectsToActivateOnStart[i] != null)
                    extraObjectsToActivateOnStart[i].SetActive(true);
            }
        }

        // Запам'ятовуємо нормальну швидкість гравця до підняття води
        float savedMoveSpeed = playerController.MoveSpeed;
        float savedSprintSpeed = playerController.SprintSpeed;
        float savedJumpHeight = playerController.JumpHeight;

        HideUnderwaterUi();

        if (warningText != null)
            warningText.gameObject.SetActive(false);

        if (_hoverOutline != null)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }

        CharacterController cc = playerController.GetComponent<CharacterController>();
        Transform playerTr = playerController.transform;
        Transform camRoot = playerController.CinemachineCameraTarget.transform;

        playerController.SetCrouching(false);
        playerController.enabled = false;
        if (cc != null) cc.enabled = false;

        // 1. Підхід до замка
        yield return MoveCameraPose(playerTr, camRoot, lockCamPos, lockCamRot, 1.4f);

        // 2. Вставляння та прокручування ключа на 360° (звук 1 спрацьовує всередині після вставляння)
        StartIdleSway(camRoot);
        yield return InsertAndTurnKeyRoutine();
        StopIdleSway();

        // 3. Плавний розворот до труб
        yield return MoveCameraPose(playerTr, camRoot, pipesLookPos, pipesLookRot, 1.5f);

        // 4. Звук 2 перед тряскою труб -> тряска -> Звук 3 (вода) і прориви
        StartIdleSway(camRoot);
        PlayCutsceneSound(pipeShakeSound, pipeShakeVolume);
        yield return ShakePipesRoutine();

        PlayCutsceneSound(waterBurstSound, waterBurstVolume);

        if (roomFloodController != null)
            roomFloodController.SetCutsceneRiseSpeed(cutsceneFloodRiseSpeed);

        float burstsDuration = GetBurstsTotalDuration();
        Coroutine lookAroundCoroutine = StartCoroutine(PipesLookAroundRoutine(playerTr, burstsDuration));

        yield return TriggerCutsceneBurstsRoutine();

        if (lookAroundCoroutine != null)
            StopCoroutine(lookAroundCoroutine);
        StopIdleSway();

        // 5. Гравець лякається й відступає до дверей
        yield return MoveCameraPose(playerTr, camRoot, scaredCamPos, scaredCamRot, 0.9f);

        // Прикріплюємо слот із ключем до дверей уже ПІСЛЯ повороту,
        // щоб ключ поїхав разом із дверима й зник разом зі старою кімнатою
        if (keyLockSlot != null && doorPivot != null)
            keyLockSlot.SetParent(doorPivot, true);

        // 6. Звук 4 перед самим відкриттям дверей -> відкриття дверей
        PlayCutsceneSound(doorOpenSound, doorOpenVolume);
        yield return OpenDoorRoutine();

        // 7. Застрибування в наступну кімнату (приземлення раніше фінальної точки)
        Vector3 fallenPos = finalCamPos - new Vector3(0f, fallenCameraDropY, 0f);
        Vector3 landingPos = Vector3.Lerp(scaredCamPos, finalCamPos, diveLandingProgress);
        landingPos.y = fallenPos.y;

        Vector3 landingRot = new Vector3(finalCamRot.x + 16f, finalCamRot.y, fallenRollZ * 0.7f);
        Vector3 fallenRot = new Vector3(finalCamRot.x + 10f, finalCamRot.y, fallenRollZ);

        yield return DiveCameraPose(playerTr, camRoot, landingPos, landingRot, diveDuration, diveArcHeight);

        // 7.5. Звук 5 перед скользінням -> проскользування по підлозі
        PlayCutsceneSound(slideSound, slideVolume);
        yield return SlideOnFloorRoutine(playerTr, camRoot, fallenPos, fallenRot, slideDuration);

        // 8. Звук 6 (закриття дверей) одразу після скользіння -> гасимо звуки старої кімнати та підміняємо її
        PlayCutsceneSound(doorCloseSound, doorCloseVolume, stopPrevious: true);
        SilenceOldRoomAudio();
        SwapRoomMeshes();
        HideUnderwaterUi();
        yield return new WaitForSeconds(lieDownPause);

        // 9. Вставання у фінальну точку
        yield return MoveCameraPose(playerTr, camRoot, finalCamPos, finalCamRot, standUpDuration);

        // Скидаємо нахил Z камери та повертаємо нормальну швидкість руху
        camRoot.localRotation = Quaternion.Euler(finalCamRot.x, 0f, 0f);

        playerController.MoveSpeed = savedMoveSpeed;
        playerController.SprintSpeed = savedSprintSpeed;
        playerController.JumpHeight = savedJumpHeight;

        Physics.SyncTransforms();
        playerController.SyncRotationFromTransforms();
        if (cc != null) cc.enabled = true;
        playerController.enabled = true;

        // Повертаємо взаємодію та центральну точку
        SetInteractionEnabled(true);

        // Вимикаємо відкладені об'єкти (самі двері / стару кімнату з ключем) вже після завершення корутини
        for (int i = 0; i < _deferredDisable.Count; i++)
        {
            if (_deferredDisable[i] != null)
                _deferredDisable[i].SetActive(false);
        }
    }

    private IEnumerator TriggerCutsceneBurstsRoutine()
    {
        if (cutsceneBursts == null) yield break;

        for (int i = 0; i < cutsceneBursts.Length; i++)
        {
            GameObject burst = cutsceneBursts[i];
            if (burst == null) continue;

            burst.SetActive(true);

            foreach (ParticleSystem ps in burst.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.startSpeedMultiplier *= burstPressureMultiplier;

                var emission = ps.emission;
                emission.rateOverTimeMultiplier *= burstPressureMultiplier;

                ps.Play();
            }

            yield return new WaitForSeconds(burstDelayBetweenLeaks);
        }
    }

    private void StartIdleSway(Transform camRoot)
    {
        StopIdleSway();
        _idleSwayCoroutine = StartCoroutine(IdleCameraSwayRoutine(camRoot));
    }

    private void StopIdleSway()
    {
        if (_idleSwayCoroutine != null)
        {
            StopCoroutine(_idleSwayCoroutine);
            _idleSwayCoroutine = null;
        }
    }

    private IEnumerator IdleCameraSwayRoutine(Transform camRoot)
    {
        Quaternion baseRot = camRoot.localRotation;
        float elapsed = 0f;

        while (true)
        {
            elapsed += Time.deltaTime;
            float blend = Mathf.Clamp01(elapsed / 0.35f);

            float pitchOffset = Mathf.Sin(elapsed * idleSwayFrequency) * idleSwayPitchAmplitude * blend;
            float yawOffset = Mathf.Sin(elapsed * (idleSwayFrequency * 0.67f) + 1.1f) * idleSwayYawAmplitude * blend;

            camRoot.localRotation = baseRot * Quaternion.Euler(pitchOffset, yawOffset, 0f);
            yield return null;
        }
    }

    private IEnumerator InsertAndTurnKeyRoutine()
    {
        if (keyItem == null || keyLockSlot == null) yield break;

        Transform targetParent = keyAnchor != null ? keyAnchor : keyLockSlot;

        if (playerPickup != null)
            playerPickup.ReleaseItem(keyItem);

        keyItem.enabled = false;
        keyItem.transform.SetParent(targetParent, true);

        Vector3 startPos = keyItem.transform.localPosition;
        Quaternion startRot = keyItem.transform.localRotation;
        float elapsed = 0f;

        while (elapsed < keyInsertDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / keyInsertDuration);
            keyItem.transform.localPosition = Vector3.Lerp(startPos, Vector3.zero, t);
            keyItem.transform.localRotation = Quaternion.Slerp(startRot, Quaternion.identity, t);
            yield return null;
        }

        keyItem.transform.localPosition = Vector3.zero;
        keyItem.transform.localRotation = Quaternion.identity;

        // Звук 1: ключ вставився в замок
        PlayCutsceneSound(keyInsertSound, keyInsertVolume);

        Quaternion slotStartRot = keyLockSlot.localRotation;
        elapsed = 0f;
        while (elapsed < keyTurnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / keyTurnDuration);
            keyLockSlot.localRotation = slotStartRot * Quaternion.AngleAxis(360f * t, keyTurnAxis);
            yield return null;
        }

        keyLockSlot.localRotation = slotStartRot;
    }

    private IEnumerator ShakePipesRoutine()
    {
        if (pipesRoot == null)
        {
            yield return new WaitForSeconds(pipeShakeDuration);
            yield break;
        }

        Vector3 originalPos = pipesRoot.localPosition;
        float elapsed = 0f;

        while (elapsed < pipeShakeDuration)
        {
            elapsed += Time.deltaTime;
            Vector3 offset = Random.insideUnitSphere * pipeShakeMagnitude;
            pipesRoot.localPosition = originalPos + offset;
            yield return null;
        }

        pipesRoot.localPosition = originalPos;
    }

    private IEnumerator OpenDoorRoutine()
    {
        if (doorPivot == null) yield break;

        Quaternion startRot = doorPivot.localRotation;
        Vector3 startEuler = doorPivot.localEulerAngles;
        Quaternion targetRot = Quaternion.Euler(startEuler.x, doorOpenLocalY, startEuler.z);

        float elapsed = 0f;
        while (elapsed < doorOpenDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / doorOpenDuration);
            doorPivot.localRotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }

        doorPivot.localRotation = targetRot;
    }

    private void SwapRoomMeshes()
    {
        _deferredDisable.Clear();

        if (objectsToDisableOnSwap != null)
        {
            for (int i = 0; i < objectsToDisableOnSwap.Length; i++)
            {
                GameObject obj = objectsToDisableOnSwap[i];
                if (obj == null) continue;

                // Не вимикаємо об'єкт із цим скриптом або його батька до кінця корутини
                if (obj == gameObject || transform.IsChildOf(obj.transform))
                {
                    foreach (Renderer r in obj.GetComponentsInChildren<Renderer>(true))
                        r.enabled = false;
                    foreach (Collider c in obj.GetComponentsInChildren<Collider>(true))
                        c.enabled = false;

                    _deferredDisable.Add(obj);
                }
                else
                {
                    obj.SetActive(false);
                }
            }
        }

        if (objectsToEnableOnSwap != null)
        {
            for (int i = 0; i < objectsToEnableOnSwap.Length; i++)
            {
                if (objectsToEnableOnSwap[i] != null)
                    objectsToEnableOnSwap[i].SetActive(true);
            }
        }
    }

    private IEnumerator MoveCameraPose(Transform playerTr, Transform camRoot, Vector3 targetCamLocalPos, Vector3 targetCamEuler, float duration)
    {
        Vector3 startPlayerPos = playerTr.localPosition;
        Vector3 targetPlayerPos = targetCamLocalPos - new Vector3(0f, camRoot.localPosition.y, 0f);

        Quaternion startYaw = playerTr.localRotation;
        Quaternion targetYaw = Quaternion.Euler(0f, targetCamEuler.y, 0f);

        Quaternion startPitch = camRoot.localRotation;
        Quaternion targetPitch = Quaternion.Euler(targetCamEuler.x, 0f, targetCamEuler.z);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);

            playerTr.localPosition = Vector3.Lerp(startPlayerPos, targetPlayerPos, t);
            playerTr.localRotation = Quaternion.Slerp(startYaw, targetYaw, t);
            camRoot.localRotation = Quaternion.Slerp(startPitch, targetPitch, t);
            yield return null;
        }

        playerTr.localPosition = targetPlayerPos;
        playerTr.localRotation = targetYaw;
        camRoot.localRotation = targetPitch;
    }

    private IEnumerator DiveCameraPose(Transform playerTr, Transform camRoot, Vector3 targetCamLocalPos, Vector3 targetCamEuler, float duration, float arcHeight)
    {
        Vector3 startPlayerPos = playerTr.localPosition;
        Vector3 targetPlayerPos = targetCamLocalPos - new Vector3(0f, camRoot.localPosition.y, 0f);

        Quaternion startYaw = playerTr.localRotation;
        Quaternion targetYaw = Quaternion.Euler(0f, targetCamEuler.y, 0f);

        Quaternion startPitch = camRoot.localRotation;
        Quaternion targetPitch = Quaternion.Euler(targetCamEuler.x, 0f, targetCamEuler.z);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            Vector3 pos = Vector3.Lerp(startPlayerPos, targetPlayerPos, smoothT);
            pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

            playerTr.localPosition = pos;
            playerTr.localRotation = Quaternion.Slerp(startYaw, targetYaw, smoothT);
            camRoot.localRotation = Quaternion.Slerp(startPitch, targetPitch, smoothT);
            yield return null;
        }

        playerTr.localPosition = targetPlayerPos;
        playerTr.localRotation = targetYaw;
        camRoot.localRotation = targetPitch;
    }

    private IEnumerator SlideOnFloorRoutine(Transform playerTr, Transform camRoot, Vector3 targetCamLocalPos, Vector3 targetCamEuler, float duration)
    {
        Vector3 startPlayerPos = playerTr.localPosition;
        Vector3 targetPlayerPos = targetCamLocalPos - new Vector3(0f, camRoot.localPosition.y, 0f);

        Quaternion startYaw = playerTr.localRotation;
        Quaternion targetYaw = Quaternion.Euler(0f, targetCamEuler.y, 0f);

        Quaternion startPitch = camRoot.localRotation;
        Quaternion targetPitch = Quaternion.Euler(targetCamEuler.x, 0f, targetCamEuler.z);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Cubic Ease-Out: швидкий старт після приземлення і плавне гальмування об підлогу
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            playerTr.localPosition = Vector3.Lerp(startPlayerPos, targetPlayerPos, easeOut);
            playerTr.localRotation = Quaternion.Slerp(startYaw, targetYaw, easeOut);
            camRoot.localRotation = Quaternion.Slerp(startPitch, targetPitch, easeOut);
            yield return null;
        }

        playerTr.localPosition = targetPlayerPos;
        playerTr.localRotation = targetYaw;
        camRoot.localRotation = targetPitch;
    }

    private bool WasInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            return true;
#endif
        return Input.GetKeyDown(KeyCode.E);
    }

#if UNITY_EDITOR
    private bool WasDebugKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            return true;
#endif
        return Input.GetKeyDown(KeyCode.F9);
    }
#endif
}