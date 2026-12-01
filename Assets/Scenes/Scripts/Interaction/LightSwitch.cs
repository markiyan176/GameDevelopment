using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class LightSwitch : MonoBehaviour
{
    [Header("Рухомий важіль (дочірній об'єкт)")]
    [SerializeField] private Transform leverTransform;

    [Header("Положення важеля: Увімкнено")]
    [SerializeField] private float onPosY = -16.8f;
    [SerializeField] private float onRotX = 0f;

    [Header("Положення важеля: Вимкнено")]
    [SerializeField] private float offPosY = 3.36f;
    [SerializeField] private float offRotX = 62.77f;

    [Header("Взаємодія та швидкість")]
    [SerializeField] private float switchSpeed = 14f;

#if ENABLE_INPUT_SYSTEM
    [SerializeField] private Key interactKey = Key.E;
#else
    [SerializeField] private KeyCode interactKey = KeyCode.E;
#endif

    [Header("Поточна кімната (вмикається, коли Is On = true)")]
    [SerializeField] private GameObject[] lightObjects;
    [SerializeField] private Renderer[] lampRenderers;

    [Header("Сусідня / Reverse кімната (вмикається, коли Is On = false)")]
    [SerializeField] private GameObject[] reverseLightObjects;
    [SerializeField] private Renderer[] reverseLampRenderers;

    [Header("Кольори звичайних ламп (поточна та reverse)")]
    [SerializeField] private Color lampOnColor = Color.white;
    [SerializeField] private Color lampOffColor = new Color(0.22f, 0.22f, 0.22f, 1f);
    [SerializeField] private bool controlEmission = true;
    [ColorUsage(true, true)]
    [SerializeField] private Color lampOnEmission = Color.white;
    [ColorUsage(true, true)]
    [SerializeField] private Color lampOffEmission = Color.black;

    [Header("Червона лампочка біля вимикача (горить, коли світло вимкнено)")]
    [SerializeField] private GameObject[] indicatorLightObjects;

    [Header("Звуки вимикача")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip switchOnSound;
    [SerializeField] private AudioClip switchOffSound;
    [SerializeField] [Range(0f, 1f)] private float soundVolume = 1f;

    [Header("Стартовий стан")]
    [SerializeField] private bool isOn = true;

    private Vector3 baseLocalPos;
    private Vector3 baseLocalEuler;
    private Vector3 targetLocalPos;
    private Quaternion targetLocalRot;
    private HoverOutline hoverOutline;

    private readonly List<Material> lampMaterials = new List<Material>();
    private readonly List<Material> reverseLampMaterials = new List<Material>();

    private void Awake()
    {
        if (leverTransform == null)
            leverTransform = transform;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        hoverOutline = GetComponent<HoverOutline>();
        if (hoverOutline == null)
            hoverOutline = GetComponentInParent<HoverOutline>();

        baseLocalPos = leverTransform.localPosition;
        baseLocalEuler = leverTransform.localEulerAngles;

        CacheMaterials(lampRenderers, lampMaterials);
        CacheMaterials(reverseLampRenderers, reverseLampMaterials);

        ApplyState(instant: true);
    }

    private void Update()
    {
        leverTransform.localPosition = Vector3.Lerp(
            leverTransform.localPosition, targetLocalPos, Time.deltaTime * switchSpeed);

        leverTransform.localRotation = Quaternion.Slerp(
            leverTransform.localRotation, targetLocalRot, Time.deltaTime * switchSpeed);

        if (hoverOutline != null && hoverOutline.IsHighlighted && IsInteractPressed())
        {
            Toggle();
        }
    }

    public void Toggle()
    {
        isOn = !isOn;
        ApplyState(instant: false);
        PlaySwitchSound();
    }

    private void PlaySwitchSound()
    {
        if (audioSource == null) return;

        AudioClip clipToPlay = isOn ? switchOnSound : switchOffSound;
        if (clipToPlay != null)
            audioSource.PlayOneShot(clipToPlay, soundVolume);
    }

    private void CacheMaterials(Renderer[] renderers, List<Material> targetList)
    {
        if (renderers == null) return;

        foreach (Renderer rend in renderers)
        {
            if (rend == null) continue;

            Material[] mats = rend.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null)
                    targetList.Add(mats[i]);
            }
        }
    }

    private void ApplyState(bool instant)
    {
        float targetY = isOn ? onPosY : offPosY;
        float targetRotX = isOn ? onRotX : offRotX;

        targetLocalPos = new Vector3(baseLocalPos.x, targetY, baseLocalPos.z);
        targetLocalRot = Quaternion.Euler(targetRotX, baseLocalEuler.y, baseLocalEuler.z);

        if (instant)
        {
            leverTransform.localPosition = targetLocalPos;
            leverTransform.localRotation = targetLocalRot;
        }

        // 1. Поточна кімната
        SetLightsActive(lightObjects, isOn);
        UpdateMaterialsVisuals(lampMaterials, isOn, lampOnColor, lampOffColor, lampOnEmission, lampOffEmission);

        // 2. Сусідня (Reverse) кімната — працює навпаки (!isOn)
        SetLightsActive(reverseLightObjects, !isOn);
        UpdateMaterialsVisuals(reverseLampMaterials, !isOn, lampOnColor, lampOffColor, lampOnEmission, lampOffEmission);

        // 3. Червона лампочка біля вимикача — горить, коли в поточній кімнаті темно (!isOn)
        SetLightsActive(indicatorLightObjects, !isOn);
    }

    private void SetLightsActive(GameObject[] objects, bool active)
    {
        if (objects == null) return;

        foreach (GameObject obj in objects)
        {
            if (obj != null)
                obj.SetActive(active);
        }
    }

    private void UpdateMaterialsVisuals(
        List<Material> materials,
        bool active,
        Color onColor,
        Color offColor,
        Color onEmission,
        Color offEmission)
    {
        Color targetColor = active ? onColor : offColor;
        Color targetEmission = active ? onEmission : offEmission;

        foreach (Material mat in materials)
        {
            if (mat == null) continue;

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", targetColor);
            if (mat.HasProperty("baseColorFactor"))
                mat.SetColor("baseColorFactor", targetColor);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", targetColor);

            if (controlEmission)
            {
                if (mat.HasProperty("_EmissionColor"))
                {
                    if (active) mat.EnableKeyword("_EMISSION");
                    else mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", targetEmission);
                }
                if (mat.HasProperty("emissiveFactor"))
                {
                    mat.SetColor("emissiveFactor", targetEmission);
                }
            }
        }
    }

    private bool IsInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame;
#else
        return Input.GetKeyDown(interactKey);
#endif
    }

    private void OnDestroy()
    {
        DestroyMaterials(lampMaterials);
        DestroyMaterials(reverseLampMaterials);
    }

    private void DestroyMaterials(List<Material> materials)
    {
        foreach (Material mat in materials)
        {
            if (mat != null)
                Destroy(mat);
        }
    }
}