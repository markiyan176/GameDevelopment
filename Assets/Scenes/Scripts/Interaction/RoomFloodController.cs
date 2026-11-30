using System.Collections.Generic;
using UnityEngine;

public class RoomFloodController : MonoBehaviour
{
    [Header("Об'єкт води та рівні висоти (Y)")]
    [SerializeField] private Transform waterPlane;
    [SerializeField] private float minWaterY = -0.1f; // Нижче підлоги
    [SerializeField] private float maxWaterY = 2.2f;  // Рівень стелі / утоплення



    [Header("Прориви (ті самі 4 LeakPoint)")]
    [SerializeField] private List<GameObject> leakPoints = new List<GameObject>();

    [Header("Швидкість")]
    [SerializeField] private float riseSpeedPerLeak = 0.03f; // Метрів/сек за 1 активний прорив
    [SerializeField] private float drainSpeed = 0.05f;       // Швидкість спаду, коли всі труби закручені (0 = не спадає)

    [Header("Анімація хвиль (по колу)")]
    [SerializeField] private Renderer waterRenderer;
    [SerializeField] private Renderer undersideWaterRenderer;
    [SerializeField] private float rippleSpeed = 1.2f;   // Швидкість обертання по колу
    [SerializeField] private float rippleRadius = 0.05f; // Радіус коливань (чим менше, тим ніжніші хвилі)

    private float _currentY;
    private Vector2 _uvOffset;
    private bool _forceCutsceneFlood = false;
    private float _cutsceneRiseSpeed = 0f;

    private void Start()
    {
        _currentY = minWaterY;
        ApplyWaterHeight();
    }

    private void Update()
    {
        int activeLeaks = CountActiveLeaks();

        if (_forceCutsceneFlood)
        {
            _currentY += _cutsceneRiseSpeed * Time.deltaTime;
        }
        else
        {
            if (activeLeaks > 0)
                _currentY += activeLeaks * riseSpeedPerLeak * Time.deltaTime;
            else if (drainSpeed > 0f)
                _currentY -= drainSpeed * Time.deltaTime;
        }

        if (activeLeaks > 0)
        {
            _currentY += activeLeaks * riseSpeedPerLeak * Time.deltaTime;
        }
        else if (drainSpeed > 0f)
        {
            _currentY -= drainSpeed * Time.deltaTime;
        }

        _currentY = Mathf.Clamp(_currentY, minWaterY, maxWaterY);
        ApplyWaterHeight();
        AnimateRipples();
    }
    public bool IsDrained => _currentY <= minWaterY + 0.01f;

    private int CountActiveLeaks()
    {
        int count = 0;
        foreach (GameObject leak in leakPoints)
        {
            if (leak != null && leak.activeInHierarchy)
                count++;
        }
        return count;
    }

    private void ApplyWaterHeight()
    {
        if (waterPlane == null) return;

        Vector3 pos = waterPlane.localPosition;
        pos.y = _currentY;
        waterPlane.localPosition = pos;
    }

    private void AnimateRipples()
    {
        float angle = Time.time * rippleSpeed;
        Vector2 offset = new Vector2(
            Mathf.Cos(angle) * rippleRadius + rippleRadius,
            Mathf.Sin(angle) * rippleRadius + rippleRadius
        );

        if (waterRenderer != null)
            waterRenderer.material.mainTextureOffset = offset;

        if (undersideWaterRenderer != null)
            undersideWaterRenderer.material.mainTextureOffset = offset;
    }
    public void SetCutsceneRiseSpeed(float newRiseSpeedPerLeak)
    {
        _forceCutsceneFlood = true;
        _cutsceneRiseSpeed = newRiseSpeedPerLeak;
    }
}