using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class PipeHintPulse : MonoBehaviour
{
    [Header("Налаштування пульсації")]
    [SerializeField] private Color pulseColor = Color.red;
    [SerializeField] private float pulseSpeed = 3.5f;
    
    [Header("Прозорість (Alpha)")]
    [SerializeField] private float minAlpha = 0.15f;
    [SerializeField] private float maxAlpha = 0.6f;

    [Header("Світіння (Emission)")]
    [SerializeField] private float minEmission = 0.3f;
    [SerializeField] private float maxEmission = 2.2f;

    [Header("Легка пульсація розміру")]
    [SerializeField] private bool pulseScale = true;
    [SerializeField] private float scaleAmount = 0.08f;

    private Renderer _renderer;
    private Material _matInstance;
    private Vector3 _baseScale;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();
        // Створюємо копію матеріалу, щоб кожна точка прориву могла пульсувати незалежно
        _matInstance = _renderer.material;
        _matInstance.EnableKeyword("_EMISSION");
        _baseScale = transform.localScale;
    }

    private void Update()
    {
        // Якщо HoverOutline додав другий матеріал — вважаємо, що зараз активний ховер
        bool isHovered = _renderer.sharedMaterials.Length > 1;

        if (isHovered)
        {
            Color solidCol = pulseColor;
            solidCol.a = 1f; // Повністю вимикаємо прозорість
            _matInstance.SetColor(BaseColorId, solidCol);
            _matInstance.SetColor(EmissionColorId, pulseColor * maxEmission);

            if (pulseScale)
                transform.localScale = _baseScale;

            return;
        }

        // Звичайна пульсація, коли ховер не активний
        float wave = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;

        Color baseCol = pulseColor;
        baseCol.a = Mathf.Lerp(minAlpha, maxAlpha, wave);
        _matInstance.SetColor(BaseColorId, baseCol);

        float emission = Mathf.Lerp(minEmission, maxEmission, wave);
        _matInstance.SetColor(EmissionColorId, pulseColor * emission);

        if (pulseScale)
        {
            float scaleMult = 1f + (wave * scaleAmount);
            transform.localScale = _baseScale * scaleMult;
        }
    }

    private void OnDestroy()
    {
        if (_matInstance != null)
            Destroy(_matInstance);
    }
}