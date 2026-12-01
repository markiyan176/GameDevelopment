using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ChestBreachController : MonoBehaviour
{
    [Serializable]
    public class KeyIconEntry
    {
        public KeyCode key;
        public Sprite icon;
        [Tooltip("Залиш 0, 0 для стандартного розміру слота. Для Space вкажи, наприклад, 170 x 85")]
        public Vector2 customSize = Vector2.zero;
        [Tooltip("Пропорційний масштаб слота (1 = стандарт, 1.5 = у півтора раза більший)")]
        public float customScale = 1f;
    }

    [Serializable]
    public class KeyVisualSlot
    {
        public GameObject root;
        public Image iconImage;
        public Image fillImage;
        [HideInInspector] public Vector2 baseAnchoredPos;
    }

    private const int LevelsCount = 3;
    private const int StepsPerLevel = 5;
    private const int TotalSteps = LevelsCount * StepsPerLevel; // 15

    [Header("Лом та контролер гравця")]
    [SerializeField] private CrowbarBreachAttach crowbarAttach;
    [SerializeField] private MonoBehaviour playerController;
    [SerializeField] private Behaviour movementScriptToLock;
    [SerializeField] private bool fallbackPlayerCrouching = true;
    [SerializeField] private string crouchBoolMemberName = "IsCrouching";
    [SerializeField] private string setCrouchMethodName = "SetCrouching";

    [Header("Анімація відкриття кришки та колайдери")]
    [SerializeField] private Transform coverTransform;
    [SerializeField] private Vector3 coverOpenLocalEuler = new Vector3(-80f, 0f, 0f);
    [SerializeField] private Vector3 coverOpenLocalPositionOffset = Vector3.zero;
    [SerializeField] private float coverOpenDuration = 0.8f;
    [Tooltip("Перетягни сюди BoxCollider скрині, який заважає підібрати предмет усередині після відкриття")]
    [SerializeField] private Collider[] collidersToDisableOnUnlock;

    [Header("Звуки")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip stepCompleteSound;
    [SerializeField, Range(0f, 1f)] private float stepCompleteVolume = 1f;
    [SerializeField] private AudioClip chestOpenSound;
    [SerializeField, Range(0f, 1f)] private float chestOpenVolume = 1f;

    [Header("Таймінги та відкат прогресу")]
    [SerializeField] private float requiredHoldDuration = 0.5f;
    [SerializeField] private float rollbackSpeedPerSecond = 0.65f;

    [Header("UI прогресу та зони клавіш")]
    [SerializeField] private GameObject breachUiRoot;
    [SerializeField] private Image totalProgressFill;
    [Tooltip("Сіра зона KeyComboContainer, у межах якої рандомно з'являються іконки")]
    [SerializeField] private RectTransform keySpawnArea;
    [SerializeField] private List<KeyVisualSlot> keySlots = new List<KeyVisualSlot>(4);
    [Tooltip("Стандартний розмір квадратних кнопок (як у KeySlot)")]
    [SerializeField] private Vector2 defaultSlotSize = new Vector2(85f, 85f);
    [SerializeField] private bool syncSpriteToFillImage = false;

    [Header("Розкидання іконок та плавання")]
    [SerializeField] private Vector2 spawnPadding = new Vector2(95f, 55f);
    [SerializeField] private float floatAmplitudeY = 4f;
    [SerializeField] private float floatAmplitudeX = 2.5f;
    [SerializeField] private float floatFrequency = 3.2f;

    [Header("Готові іконки клавіш (пул для рандому)")]
    [SerializeField] private List<KeyIconEntry> keyIcons = new List<KeyIconEntry>
    {
        new KeyIconEntry { key = KeyCode.Q },
        new KeyIconEntry { key = KeyCode.R },
        new KeyIconEntry { key = KeyCode.F },
        new KeyIconEntry { key = KeyCode.Z },
        new KeyIconEntry { key = KeyCode.X },
        new KeyIconEntry { key = KeyCode.C },
        new KeyIconEntry { key = KeyCode.V },
        new KeyIconEntry { key = KeyCode.Space, customSize = new Vector2(170f, 85f) }
    };

    private HoverOutline _hoverOutline;
    private PropertyInfo _crouchProp;
    private FieldInfo _crouchField;
    private MethodInfo _setCrouchMethod;

    private readonly List<KeyIconEntry[]> _generatedCombinations = new List<KeyIconEntry[]>(TotalSteps);
    private readonly float[] _slotProgress = new float[4];
    private readonly bool[] _requiresRelease = new bool[4];

    private int _currentStepIndex = 0;
    private float _currentStepProgress = 0f;
    private bool _isBreaching = false;
    private bool _isUnlocked = false;

    private Vector3 _coverClosedLocalPos;
    private Quaternion _coverClosedLocalRot;
    private Coroutine _openCoverCoroutine;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        _hoverOutline = GetComponent<HoverOutline>();
        CachePlayerCrouchReflection();

        if (coverTransform != null)
        {
            _coverClosedLocalPos = coverTransform.localPosition;
            _coverClosedLocalRot = coverTransform.localRotation;
        }

        if (breachUiRoot != null)
            breachUiRoot.SetActive(false);

        GenerateAllCombinations();
        UpdateProgressUI();
    }

    private void CachePlayerCrouchReflection()
    {
        if (playerController == null) return;

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        Type t = playerController.GetType();

        if (!string.IsNullOrEmpty(crouchBoolMemberName))
        {
            _crouchProp = t.GetProperty(crouchBoolMemberName, flags);
            if (_crouchProp != null && _crouchProp.PropertyType != typeof(bool))
                _crouchProp = null;

            _crouchField = t.GetField(crouchBoolMemberName, flags);
            if (_crouchField != null && _crouchField.FieldType != typeof(bool))
                _crouchField = null;
        }

        if (!string.IsNullOrEmpty(setCrouchMethodName))
        {
            _setCrouchMethod = t.GetMethod(setCrouchMethodName, flags, null, new[] { typeof(bool) }, null);
        }
    }

    private void Update()
    {
        if (_isUnlocked) return;

        if (!_isBreaching)
        {
            bool isCrouching = IsPlayerCrouching();

            if (_hoverOutline != null)
            {
                _hoverOutline.enabled = isCrouching;
                if (!isCrouching && _hoverOutline.IsHighlighted)
                    _hoverOutline.SetHighlighted(false);
            }

            bool isHovered = _hoverOutline != null && _hoverOutline.IsHighlighted;
            if (isHovered && isCrouching && WasInteractPressed())
            {
                StartBreach();
            }
            return;
        }

        if (WasCancelPressed())
        {
            CancelBreachByEscape();
            return;
        }

        ProcessCurrentStepHold();
        AnimateKeySlots();
        UpdateProgressUI();
    }

    private void StartBreach()
    {
        _isBreaching = true;
        ResetSlotProgress();

        if (_hoverOutline != null)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }

        SetPlayerCrouchState(true);
        SetMovementLocked(true);

        if (crowbarAttach != null)
            crowbarAttach.AttachToChestSlot();

        if (breachUiRoot != null)
            breachUiRoot.SetActive(true);

        RefreshActiveKeySlotsForCurrentStep();
        UpdateProgressUI();
    }

    private void ProcessCurrentStepHold()
    {
        if (_currentStepIndex < 0 || _currentStepIndex >= _generatedCombinations.Count)
            return;

        KeyIconEntry[] requiredCombo = _generatedCombinations[_currentStepIndex];
        int count = Mathf.Min(requiredCombo.Length, _slotProgress.Length);
        if (count == 0) return;

        float fillDelta = Time.deltaTime / Mathf.Max(0.05f, requiredHoldDuration);
        float rollbackDelta = rollbackSpeedPerSecond * Time.deltaTime;

        float sumProgress = 0f;
        bool allCompleted = true;

        for (int i = 0; i < count; i++)
        {
            bool isHeld = IsKeyHeld(requiredCombo[i].key);

            if (_requiresRelease[i])
            {
                if (!isHeld)
                    _requiresRelease[i] = false;
            }
            else if (isHeld)
            {
                _slotProgress[i] = Mathf.Clamp01(_slotProgress[i] + fillDelta);
            }
            else if (_slotProgress[i] > 0f)
            {
                _slotProgress[i] = Mathf.Max(0f, _slotProgress[i] - rollbackDelta);
            }

            sumProgress += _slotProgress[i];
            if (_slotProgress[i] < 1f)
                allCompleted = false;
        }

        _currentStepProgress = sumProgress / count;

        if (allCompleted)
        {
            ResetSlotProgress();
            _currentStepIndex++;

            if (_currentStepIndex >= TotalSteps)
            {
                CompleteUnlock();
                return;
            }

            PlaySound(stepCompleteSound, stepCompleteVolume);
            RefreshActiveKeySlotsForCurrentStep();
        }
    }

    private void ResetSlotProgress()
    {
        _currentStepProgress = 0f;
        for (int i = 0; i < _slotProgress.Length; i++)
        {
            _slotProgress[i] = 0f;
            _requiresRelease[i] = false;
        }
    }

    private void CancelBreachByEscape()
    {
        _isBreaching = false;
        ResetSlotProgress();

        if (breachUiRoot != null)
            breachUiRoot.SetActive(false);

        if (crowbarAttach != null)
            crowbarAttach.DetachFromChestSlot(restoreHandTransform: true);

        SetMovementLocked(false);
        SetPlayerCrouchState(false);
        UpdateProgressUI();
    }

    private void CompleteUnlock()
    {
        _isBreaching = false;
        _isUnlocked = true;
        _currentStepIndex = TotalSteps;
        ResetSlotProgress();

        PlaySound(chestOpenSound, chestOpenVolume);

        PipeLeakManager leakManager = FindObjectOfType<PipeLeakManager>();
        if (leakManager != null)
            leakManager.StopSpawningNewLeaks();

        if (breachUiRoot != null)
            breachUiRoot.SetActive(false);

        if (_hoverOutline != null)
        {
            _hoverOutline.SetHighlighted(false);
            _hoverOutline.enabled = false;
        }

        if (collidersToDisableOnUnlock != null)
        {
            for (int i = 0; i < collidersToDisableOnUnlock.Length; i++)
            {
                if (collidersToDisableOnUnlock[i] != null)
                    collidersToDisableOnUnlock[i].enabled = false;
            }
        }

        if (crowbarAttach != null)
        {
            crowbarAttach.LeaveInactiveBesideChest();

            PickableItem crowbarItem = crowbarAttach.GetComponent<PickableItem>();
            PlayerPickup pickup = FindObjectOfType<PlayerPickup>();
            if (pickup != null && crowbarItem != null)
                pickup.ReleaseItem(crowbarItem);
        }

        SetMovementLocked(false);
        SetPlayerCrouchState(false);
        UpdateProgressUI();

        if (_openCoverCoroutine != null)
            StopCoroutine(_openCoverCoroutine);

        _openCoverCoroutine = StartCoroutine(OpenCoverRoutine());
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, volume);
    }

    private IEnumerator OpenCoverRoutine()
    {
        if (coverTransform == null) yield break;

        Vector3 targetPos = _coverClosedLocalPos + coverOpenLocalPositionOffset;
        Quaternion targetRot = Quaternion.Euler(coverOpenLocalEuler);

        float duration = Mathf.Max(0.05f, coverOpenDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

            coverTransform.localPosition = Vector3.Lerp(_coverClosedLocalPos, targetPos, t);
            coverTransform.localRotation = Quaternion.Slerp(_coverClosedLocalRot, targetRot, t);
            yield return null;
        }

        coverTransform.localPosition = targetPos;
        coverTransform.localRotation = targetRot;
        _openCoverCoroutine = null;
    }

    private void GenerateAllCombinations()
    {
        _generatedCombinations.Clear();

        if (keyIcons == null || keyIcons.Count < 4)
            return;

        for (int step = 0; step < TotalSteps; step++)
        {
            int levelIndex = step / StepsPerLevel; // 0 -> 2, 1 -> 3, 2 -> 4 клавіші
            int comboSize = Mathf.Clamp(levelIndex + 2, 2, 4);

            List<KeyIconEntry> pool = new List<KeyIconEntry>(keyIcons);
            KeyIconEntry[] combo = new KeyIconEntry[comboSize];

            for (int i = 0; i < comboSize && pool.Count > 0; i++)
            {
                int randIdx = UnityEngine.Random.Range(0, pool.Count);
                combo[i] = pool[randIdx];
                pool.RemoveAt(randIdx);
            }

            _generatedCombinations.Add(combo);
        }
    }

    private void RefreshActiveKeySlotsForCurrentStep()
    {
        if (_currentStepIndex < 0 || _currentStepIndex >= _generatedCombinations.Count)
            return;

        KeyIconEntry[] combo = _generatedCombinations[_currentStepIndex];
        List<Rect> usedRects = new List<Rect>(combo.Length);

        for (int i = 0; i < keySlots.Count; i++)
        {
            KeyVisualSlot slot = keySlots[i];
            if (slot == null) continue;

            bool active = i < combo.Length;
            if (slot.root != null)
                slot.root.SetActive(active);

            if (active)
            {
                if (i < _requiresRelease.Length)
                    _requiresRelease[i] = IsKeyHeld(combo[i].key);

                Sprite keySprite = combo[i].icon;

                if (slot.iconImage != null && keySprite != null)
                    slot.iconImage.sprite = keySprite;

                if (slot.fillImage != null)
                {
                    if (syncSpriteToFillImage && keySprite != null)
                        slot.fillImage.sprite = keySprite;

                    slot.fillImage.fillAmount = _slotProgress[i];
                }

                if (slot.root != null && slot.root.TryGetComponent(out RectTransform rt))
                {
                    Vector2 targetSize = combo[i].customSize != Vector2.zero
                        ? combo[i].customSize
                        : defaultSlotSize;
                    rt.sizeDelta = targetSize;

                    float scale = combo[i].customScale > 0f ? combo[i].customScale : 1f;
                    rt.localScale = new Vector3(scale, scale, 1f);

                    Vector2 visualSize = targetSize * scale;
                    Vector2 pos = PickRandomNonOverlappingPosition(usedRects, visualSize);

                    // Зберігаємо реальний прямокутник слота (+ запас 20 пікселів між кнопками)
                    const float margin = 20f;
                    Vector2 paddedSize = visualSize + new Vector2(margin, margin);
                    usedRects.Add(new Rect(pos - paddedSize * 0.5f, paddedSize));

                    slot.baseAnchoredPos = pos;
                    rt.anchoredPosition = pos;
                }
            }
        }
    }

    private Vector2 PickRandomNonOverlappingPosition(List<Rect> existingRects, Vector2 visualSize)
    {
        if (keySpawnArea == null)
            return Vector2.zero;

        Rect area = keySpawnArea.rect;
        float halfW = Mathf.Max(10f, area.width * 0.5f - visualSize.x * 0.5f - 15f);
        float halfH = Mathf.Max(10f, area.height * 0.5f - visualSize.y * 0.5f - 15f);

        Vector2 bestCandidate = Vector2.zero;

        for (int attempt = 0; attempt < 60; attempt++)
        {
            Vector2 candidate = new Vector2(
                UnityEngine.Random.Range(-halfW, halfW),
                UnityEngine.Random.Range(-halfH, halfH)
            );

            Rect candidateRect = new Rect(candidate - visualSize * 0.5f, visualSize);

            bool overlaps = false;
            for (int i = 0; i < existingRects.Count; i++)
            {
                if (candidateRect.Overlaps(existingRects[i]))
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
                return candidate;

            bestCandidate = candidate;
        }

        return bestCandidate;
    }

    private void AnimateKeySlots()
    {
        for (int i = 0; i < keySlots.Count; i++)
        {
            KeyVisualSlot slot = keySlots[i];
            if (slot == null || slot.root == null || !slot.root.activeSelf) continue;

            if (slot.root.TryGetComponent(out RectTransform rt))
            {
                float phase = i * 1.15f;
                float offsetX = Mathf.Sin(Time.time * floatFrequency + phase) * floatAmplitudeX;
                float offsetY = Mathf.Cos(Time.time * (floatFrequency * 1.2f) + phase) * floatAmplitudeY;
                rt.anchoredPosition = slot.baseAnchoredPos + new Vector2(offsetX, offsetY);
            }

            if (slot.fillImage != null)
                slot.fillImage.fillAmount = _slotProgress[i];
        }
    }

    private void UpdateProgressUI()
    {
        float normalizedTotal = _isUnlocked
            ? 1f
            : Mathf.Clamp01((_currentStepIndex + _currentStepProgress) / TotalSteps);

        if (totalProgressFill != null)
            totalProgressFill.fillAmount = normalizedTotal;
    }

    private bool IsPlayerCrouching()
    {
        if (playerController != null)
        {
            if (_crouchProp != null) return (bool)_crouchProp.GetValue(playerController);
            if (_crouchField != null) return (bool)_crouchField.GetValue(playerController);
        }
        return fallbackPlayerCrouching;
    }

    private void SetPlayerCrouchState(bool crouch)
    {
        if (playerController != null && _setCrouchMethod != null)
        {
            _setCrouchMethod.Invoke(playerController, new object[] { crouch });
            return;
        }

        if (!crouch)
            fallbackPlayerCrouching = false;
    }

    private void SetMovementLocked(bool locked)
    {
        if (movementScriptToLock != null)
            movementScriptToLock.enabled = !locked;
    }

    private bool IsKeyHeld(KeyCode key)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            switch (key)
            {
                case KeyCode.Q: return Keyboard.current.qKey.isPressed;
                case KeyCode.E: return Keyboard.current.eKey.isPressed;
                case KeyCode.F: return Keyboard.current.fKey.isPressed;
                case KeyCode.R: return Keyboard.current.rKey.isPressed;
                case KeyCode.T: return Keyboard.current.tKey.isPressed;
                case KeyCode.Z: return Keyboard.current.zKey.isPressed;
                case KeyCode.X: return Keyboard.current.xKey.isPressed;
                case KeyCode.C: return Keyboard.current.cKey.isPressed;
                case KeyCode.V: return Keyboard.current.vKey.isPressed;
                case KeyCode.Space: return Keyboard.current.spaceKey.isPressed;
            }
        }
#endif
        return Input.GetKey(key);
    }

    private bool WasInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            return true;
#endif
        return Input.GetKeyDown(KeyCode.E);
    }

    private bool WasCancelPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            return true;
#endif
        return Input.GetKeyDown(KeyCode.Escape);
    }
}