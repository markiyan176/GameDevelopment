using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PipeLeakRepair : MonoBehaviour
{
    private class WaterLineData
    {
        public Transform Transform;
        public LineRenderer LineRenderer;
        public Behaviour ArcScript;

        private FieldInfo startSpeedField;
        private float initialStartSpeed;
        private bool hasStartSpeedField;

        private Vector3[] cachedPoints;
        private Vector3[] workingBuffer;

        public void Init(Transform target)
        {
            if (target == null) return;
            Transform = target;
            LineRenderer = target.GetComponentInChildren<LineRenderer>();

            if (LineRenderer != null)
            {
                ArcScript = LineRenderer.GetComponent("WaterStreamArc") as Behaviour;
                if (ArcScript != null)
                {
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    startSpeedField = ArcScript.GetType().GetField("startSpeed", flags)
                                      ?? ArcScript.GetType().GetField("StartSpeed", flags);

                    if (startSpeedField != null && startSpeedField.FieldType == typeof(float))
                    {
                        initialStartSpeed = (float)startSpeedField.GetValue(ArcScript);
                        hasStartSpeedField = true;
                    }
                }
            }
        }

        // Під час закручування зменшуємо лише швидкість вильоту — дуга стає коротшою, низ підтягується до труби
        public void SetArcPressure(float pressure, float minSpeedFactor)
        {
            if (!hasStartSpeedField || ArcScript == null) return;

            float speedMultiplier = Mathf.Lerp(minSpeedFactor, 1f, pressure);
            startSpeedField.SetValue(ArcScript, initialStartSpeed * speedMultiplier);
        }

        // Після 100%: заморожуємо дугу в поточному положенні
        public void PrepareForDrop()
        {
            if (LineRenderer == null) return;

            if (ArcScript != null)
                ArcScript.enabled = false;

            int count = LineRenderer.positionCount;
            if (count < 2)
            {
                cachedPoints = null;
                return;
            }

            cachedPoints = new Vector3[count];
            LineRenderer.GetPositions(cachedPoints);
            workingBuffer = new Vector3[count];
        }

        // Верхня точка плавно стікає по дузі до зафіксованої нижньої
        public void ApplyDrop(float t)
        {
            if (LineRenderer == null || cachedPoints == null || cachedPoints.Length < 2) return;

            float exactIndex = Mathf.Clamp01(t) * (cachedPoints.Length - 1);
            int startIndex = Mathf.FloorToInt(exactIndex);
            float frac = exactIndex - startIndex;

            if (startIndex >= cachedPoints.Length - 1)
            {
                LineRenderer.positionCount = 0;
                return;
            }

            int remaining = cachedPoints.Length - startIndex;
            for (int i = 0; i < remaining; i++)
            {
                workingBuffer[i] = cachedPoints[startIndex + i];
            }

            workingBuffer[0] = Vector3.Lerp(cachedPoints[startIndex], cachedPoints[startIndex + 1], frac);

            LineRenderer.positionCount = remaining;
            LineRenderer.SetPositions(workingBuffer);
        }

        public void ResetLine()
        {
            if (hasStartSpeedField && ArcScript != null)
                startSpeedField.SetValue(ArcScript, initialStartSpeed);

            if (ArcScript != null)
                ArcScript.enabled = true;
        }
    }

    [Header("Налаштування взаємодії")]
    [SerializeField] private float repairDuration = 4f;
    [SerializeField] private float progressReturnSpeed = 3f;

    [Header("UI: Приціл та заповнення E")]
    [SerializeField] private GameObject crosshairDot;   // CenterPoint
    [SerializeField] private GameObject holdEContainer; // Icon
    [SerializeField] private Sprite holdESprite;        // ButtonE
    [SerializeField] private Image holdEFillImage;      // HoldFilled (НЕ HoldMask!)

    [Header("UI: Підказка, якщо немає ключа")]
    [SerializeField] private TextMeshProUGUI hintText;  // HintText
    [SerializeField] private string missingToolMessage = "I need to find a wrench";
    [SerializeField] private float hintDuration = 2.5f;

    [Header("Вода та звук")]
    [SerializeField] private ParticleSystem waterParticles;
    [SerializeField] private ParticleSystem secondWaterParticles;
    [SerializeField] private Transform waterMeshTransform;
    [SerializeField] private Transform secondWaterMeshTransform;
    [SerializeField] private AudioSource waterAudio;
    [Tooltip("Мінімальна частка Start Speed перед самим перекриттям (наскільки близько низ підійде до труби)")]
    [SerializeField, Range(0.05f, 0.8f)] private float minStreamSpeedFactor = 0.2f;
    [Tooltip("Тривалість спадання верхньої точки води по дузі після 100% закручування (у секундах)")]
    [SerializeField] private float waterDropDuration = 0.45f;

    [Header("Звук ремонту (утримання E)")]
    [SerializeField] private AudioSource repairAudioSource;
    [SerializeField] private AudioClip repairSound;
    [SerializeField, Range(0f, 1f)] private float repairSoundVolume = 1f;

    [Header("Ключ (перетягни wrench_low__0 із Hierarchy)")]
    [SerializeField] private PickableItem requiredWrench;
    [SerializeField] private float wrenchSwingSpeed = 8f;
    [SerializeField] private float wrenchSwingAngle = 25f;
    [Tooltip("Локальна вісь ключа, навколо якої він крутиться на місці (наприклад, 0,0,1 або 0,1,0)")]
    [SerializeField] private Vector3 wrenchRotationAxis = new Vector3(0f, 0f, 1f);

    private HoverOutline hoverOutline;
    private Image holdEIconImage;
    private float repairProgress = 0f;
    private bool isRepaired = false;
    private bool isLookingAtPipe = false;
    private bool wasLookingAtPipe = false;
    private bool hadWrenchLastFrame = false;
    private bool isAnimatingWrench = false;
    private bool defaultsInitialized = false;

    private float initialStartSpeed;
    private float initialEmissionRate;
    private float secondInitialStartSpeed;
    private float secondInitialEmissionRate;
    private float initialAudioVolume;

    private readonly WaterLineData waterLineData = new WaterLineData();
    private readonly WaterLineData secondWaterLineData = new WaterLineData();

    private Coroutine hintCoroutine;
    private Coroutine waterDropCoroutine;

    private void Awake()
    {
        InitDefaults();
    }

    private void OnEnable()
    {
        InitDefaults();
        ResetLeak();
    }

    private void InitDefaults()
    {
        if (defaultsInitialized) return;

        hoverOutline = GetComponent<HoverOutline>();

        if (holdEContainer != null)
            holdEIconImage = holdEContainer.GetComponent<Image>();

        if (waterParticles != null)
        {
            initialStartSpeed = waterParticles.main.startSpeed.constant;
            initialEmissionRate = waterParticles.emission.rateOverTime.constant;
        }

        if (secondWaterParticles != null)
        {
            secondInitialStartSpeed = secondWaterParticles.main.startSpeed.constant;
            secondInitialEmissionRate = secondWaterParticles.emission.rateOverTime.constant;
        }

        waterLineData.Init(waterMeshTransform);
        secondWaterLineData.Init(secondWaterMeshTransform);

        if (waterAudio != null)
            initialAudioVolume = waterAudio.volume;

        if (repairAudioSource == null && repairSound != null)
        {
            repairAudioSource = gameObject.AddComponent<AudioSource>();
            repairAudioSource.playOnAwake = false;
            repairAudioSource.loop = true;
            repairAudioSource.spatialBlend = 1f;
            repairAudioSource.minDistance = 1f;
            repairAudioSource.maxDistance = 12f;
        }

        defaultsInitialized = true;
    }

    private void ResetLeak()
    {
        StopRepairSound();

        if (waterDropCoroutine != null)
        {
            StopCoroutine(waterDropCoroutine);
            waterDropCoroutine = null;
        }

        isRepaired = false;
        repairProgress = 0f;
        isLookingAtPipe = false;
        wasLookingAtPipe = false;
        hadWrenchLastFrame = false;
        isAnimatingWrench = false;

        waterLineData.ResetLine();
        secondWaterLineData.ResetLine();

        if (waterMeshTransform != null)
            waterMeshTransform.gameObject.SetActive(true);

        if (secondWaterMeshTransform != null)
            secondWaterMeshTransform.gameObject.SetActive(true);
        SetIndicatorVisible(true);
        UpdateWaterPressure(1f);

        if (waterParticles != null) waterParticles.Play();
        if (secondWaterParticles != null) secondWaterParticles.Play();
        if (waterAudio != null) waterAudio.Play();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            StopRepairSound();
            return;
        }

        if (isRepaired) return;

        bool hasWrench = requiredWrench != null && requiredWrench.IsHeld;

        CheckLookTarget(hasWrench);
        HandleInteraction(hasWrench);
    }

    private void CheckLookTarget(bool hasWrench)
    {
        isLookingAtPipe = hoverOutline != null && hoverOutline.IsHighlighted;

        if (isLookingAtPipe != wasLookingAtPipe || (isLookingAtPipe && hasWrench != hadWrenchLastFrame))
        {
            UpdateUI(isLookingAtPipe, hasWrench);
            wasLookingAtPipe = isLookingAtPipe;
            hadWrenchLastFrame = hasWrench;
        }
    }

    private void UpdateUI(bool looking, bool hasWrench)
    {
        if (!looking || !hasWrench)
        {
            if (crosshairDot != null) crosshairDot.SetActive(true);
            if (holdEContainer != null) holdEContainer.SetActive(false);
            return;
        }

        if (crosshairDot != null) crosshairDot.SetActive(false);
        if (hintText != null && hintCoroutine == null) hintText.gameObject.SetActive(false);

        if (holdEContainer != null)
        {
            EnsureParentVisible(holdEContainer.transform);
            holdEContainer.transform.localScale = Vector3.one;

            if (holdEIconImage != null && holdESprite != null)
                holdEIconImage.sprite = holdESprite;

            holdEContainer.SetActive(true);
        }

        if (holdEFillImage != null)
        {
            Transform current = holdEFillImage.transform;
            while (current != null && (holdEContainer == null || current != holdEContainer.transform))
            {
                current.gameObject.SetActive(true);
                current = current.parent;
            }

            holdEFillImage.fillAmount = repairProgress;
        }
    }

    private void HandleInteraction(bool hasWrench)
    {
        if (isLookingAtPipe && !hasWrench)
        {
            StopRepairSound();
            if (IsClickOrEPressed())
                ShowHint(missingToolMessage);
            return;
        }

        if (isLookingAtPipe && hasWrench && IsEHeld())
        {
            PlayRepairSound();

            repairProgress = Mathf.Clamp01(repairProgress + Time.deltaTime / repairDuration);

            if (holdEFillImage != null)
                holdEFillImage.fillAmount = repairProgress;

            transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.Self);

            isAnimatingWrench = true;
            AnimateWrench(true);
            UpdateWaterPressure(1f - repairProgress);

            if (repairProgress >= 1f)
            {
                isAnimatingWrench = false;
                CompleteRepair();
            }
        }
        else
        {
            StopRepairSound();

            if (isAnimatingWrench)
            {
                if (hasWrench)
                    AnimateWrench(false);

                if (requiredWrench == null || requiredWrench.AnimRotationOffset.sqrMagnitude < 0.01f)
                {
                    if (requiredWrench != null)
                    {
                        requiredWrench.AnimPositionOffset = Vector3.zero;
                        requiredWrench.AnimRotationOffset = Vector3.zero;
                    }
                    isAnimatingWrench = false;
                }
            }

            if (repairProgress > 0f)
            {
                float returnFactor = 1f - Mathf.Exp(-progressReturnSpeed * Time.deltaTime);
                repairProgress = Mathf.Lerp(repairProgress, 0f, returnFactor);
                if (repairProgress < 0.005f) repairProgress = 0f;

                if (holdEFillImage != null)
                    holdEFillImage.fillAmount = repairProgress;

                UpdateWaterPressure(1f - repairProgress);
            }
        }
    }

    private void PlayRepairSound()
    {
        if (repairAudioSource == null || repairSound == null) return;

        if (repairAudioSource.clip != repairSound)
            repairAudioSource.clip = repairSound;

        repairAudioSource.loop = true;
        repairAudioSource.volume = repairSoundVolume;

        if (!repairAudioSource.isPlaying)
            repairAudioSource.Play();
    }

    private void StopRepairSound()
    {
        if (repairAudioSource != null && repairAudioSource.isPlaying)
            repairAudioSource.Stop();
    }

    private void AnimateWrench(bool isWorking)
    {
        if (requiredWrench == null) return;

        requiredWrench.AnimPositionOffset = Vector3.zero;

        if (isWorking)
        {
            float wave = Mathf.Sin(Time.time * wrenchSwingSpeed);
            Vector3 targetRot = wrenchRotationAxis * (wave * wrenchSwingAngle);
            requiredWrench.AnimRotationOffset = Vector3.Lerp(requiredWrench.AnimRotationOffset, targetRot, Time.deltaTime * 12f);
        }
        else
        {
            requiredWrench.AnimRotationOffset = Vector3.Lerp(requiredWrench.AnimRotationOffset, Vector3.zero, Time.deltaTime * 10f);
        }
    }

    private void UpdateWaterPressure(float pressure)
    {
        if (waterParticles != null)
        {
            var main = waterParticles.main;
            main.startSpeed = initialStartSpeed * pressure;

            var emission = waterParticles.emission;
            emission.rateOverTime = initialEmissionRate * pressure;
        }

        if (secondWaterParticles != null)
        {
            var main = secondWaterParticles.main;
            main.startSpeed = secondInitialStartSpeed * pressure;

            var emission = secondWaterParticles.emission;
            emission.rateOverTime = secondInitialEmissionRate * pressure;
        }

        waterLineData.SetArcPressure(pressure, minStreamSpeedFactor);
        secondWaterLineData.SetArcPressure(pressure, minStreamSpeedFactor);

        if (waterAudio != null)
            waterAudio.volume = initialAudioVolume * pressure;
    }

    private void CompleteRepair()
    {
        isRepaired = true;
        StopRepairSound();

        if (waterParticles != null) waterParticles.Stop();
        if (secondWaterParticles != null) secondWaterParticles.Stop();

        if (crosshairDot != null) crosshairDot.SetActive(true);
        if (holdEContainer != null) holdEContainer.SetActive(false);
        if (hintText != null) hintText.gameObject.SetActive(false);

        if (requiredWrench != null)
        {
            requiredWrench.AnimPositionOffset = Vector3.zero;
            requiredWrench.AnimRotationOffset = Vector3.zero;
        }

        SetIndicatorVisible(false);
        waterDropCoroutine = StartCoroutine(DropWaterAndFinishRoutine());
    }

    private IEnumerator DropWaterAndFinishRoutine()
    {
        waterLineData.PrepareForDrop();
        secondWaterLineData.PrepareForDrop();

        float duration = Mathf.Max(0.01f, waterDropDuration);
        float startAudioVolume = waterAudio != null ? waterAudio.volume : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            waterLineData.ApplyDrop(t);
            secondWaterLineData.ApplyDrop(t);

            if (waterAudio != null)
                waterAudio.volume = Mathf.Lerp(startAudioVolume, 0f, t);

            yield return null;
        }

        if (waterMeshTransform != null) waterMeshTransform.gameObject.SetActive(false);
        if (secondWaterMeshTransform != null) secondWaterMeshTransform.gameObject.SetActive(false);
        if (waterAudio != null) waterAudio.Stop();

        waterDropCoroutine = null;

        if (transform.parent != null)
            transform.parent.gameObject.SetActive(false);
        else
            gameObject.SetActive(false);
    }

    private void SetIndicatorVisible(bool visible)
    {
        if (hoverOutline != null)
        {
            if (!visible) hoverOutline.SetHighlighted(false);
            hoverOutline.enabled = visible;
        }

        Transform root = transform.parent != null ? transform.parent : transform;

        foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = visible;
        }

        foreach (Renderer rend in root.GetComponentsInChildren<Renderer>(true))
        {
            // Не чіпаємо саму воду та її частинки, щоб вони встигли дограти анімацію
            if (IsWaterVisual(rend.transform)) continue;
            rend.enabled = visible;
        }
    }

    private bool IsWaterVisual(Transform t)
    {
        if (waterMeshTransform != null && (t == waterMeshTransform || t.IsChildOf(waterMeshTransform))) return true;
        if (secondWaterMeshTransform != null && (t == secondWaterMeshTransform || t.IsChildOf(secondWaterMeshTransform))) return true;
        if (waterParticles != null && (t == waterParticles.transform || t.IsChildOf(waterParticles.transform))) return true;
        if (secondWaterParticles != null && (t == secondWaterParticles.transform || t.IsChildOf(secondWaterParticles.transform))) return true;
        return false;
    }

    private void ShowHint(string message)
    {
        if (hintText == null) return;

        EnsureParentVisible(hintText.transform);

        if (hintCoroutine != null) StopCoroutine(hintCoroutine);
        hintCoroutine = StartCoroutine(HintRoutine(message));
    }

    private IEnumerator HintRoutine(string message)
    {
        hintText.text = message;
        hintText.gameObject.SetActive(true);
        yield return new WaitForSeconds(hintDuration);
        hintText.gameObject.SetActive(false);
        hintCoroutine = null;
    }

    private void EnsureParentVisible(Transform uiElement)
    {
        if (uiElement == null || uiElement.parent == null) return;

        uiElement.parent.gameObject.SetActive(true);
        CanvasGroup cg = uiElement.parent.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = 1f;
    }

    private bool IsEHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.isPressed;
#else
        return Input.GetKey(KeyCode.E);
#endif
    }

    private bool IsClickOrEPressed()
    {
#if ENABLE_INPUT_SYSTEM
        bool ePressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        return ePressed || mousePressed;
#else
        return Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0);
#endif
    }

    private void OnDisable()
    {
        StopRepairSound();

        if (isAnimatingWrench && requiredWrench != null)
        {
            requiredWrench.AnimPositionOffset = Vector3.zero;
            requiredWrench.AnimRotationOffset = Vector3.zero;
            isAnimatingWrench = false;
        }
    }
}