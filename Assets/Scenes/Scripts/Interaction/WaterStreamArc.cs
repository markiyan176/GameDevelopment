using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(LineRenderer))]
public class WaterStreamArc : MonoBehaviour
{
    [Header("Форма потоку")]
    [SerializeField] private int segments = 24;
    [SerializeField] private float startSpeed = 3.2f;
    [SerializeField] private float gravity = 9.81f;
    [SerializeField] private float streamTime = 0.75f; // Довжина дуги (час польоту)

    [Header("Анімація появи")]
    [SerializeField] private float appearDuration = 0.4f; // За скільки секунд струмінь долітає до кінця

    [Header("Обрізання по рівню води")]
    [SerializeField] private Transform waterPlane;       // Перетягни сюди FloodWater
    [SerializeField] private ParticleSystem waterSpray;  // Перетягни сюди сусідній WaterSpray

    private LineRenderer _line;
    private float _appearProgress = 1f;
    private bool _isAppearing = false;
    private ParticleSystem.Particle[] _particles;

    private void OnEnable()
    {
        if (Application.isPlaying)
        {
            _appearProgress = 0f;
            _isAppearing = true;
            UpdateArc(0f);
        }
        else
        {
            _appearProgress = 1f;
            _isAppearing = false;
            UpdateArc(1f);
        }
    }

    private void OnValidate()
    {
        UpdateArc(Application.isPlaying ? _appearProgress : 1f);
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            UpdateArc(1f);
            return;
        }

        if (_isAppearing)
        {
            _appearProgress += Time.deltaTime / Mathf.Max(0.01f, appearDuration);
            if (_appearProgress >= 1f)
            {
                _appearProgress = 1f;
                _isAppearing = false;
            }
        }

        if (_isAppearing || waterPlane != null)
        {
            UpdateArc(_appearProgress);
        }
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;
        ClipSprayParticles();
    }

    private void ClipSprayParticles()
    {
        if (waterSpray == null || waterPlane == null) return;

        int maxParticles = waterSpray.main.maxParticles;
        if (_particles == null || _particles.Length < maxParticles)
            _particles = new ParticleSystem.Particle[maxParticles];

        int aliveCount = waterSpray.GetParticles(_particles);
        if (aliveCount == 0) return;

        float waterY = waterPlane.position.y;
        bool isWorldSpace = waterSpray.main.simulationSpace == ParticleSystemSimulationSpace.World;
        bool modified = false;

        for (int i = 0; i < aliveCount; i++)
        {
            float worldY = isWorldSpace
                ? _particles[i].position.y
                : waterSpray.transform.TransformPoint(_particles[i].position).y;

            if (worldY <= waterY)
            {
                _particles[i].remainingLifetime = 0f;
                modified = true;
            }
        }

        if (modified)
        {
            waterSpray.SetParticles(_particles, aliveCount);
        }
    }

    public void UpdateArc(float progress = 1f)
    {
        if (_line == null) _line = GetComponent<LineRenderer>();

        bool isSubmerged = waterPlane != null && transform.position.y <= waterPlane.position.y;

        if (waterSpray != null)
        {
            var emission = waterSpray.emission;
            emission.enabled = !isSubmerged;
        }

        if (isSubmerged)
        {
            _line.enabled = false;
            return;
        }

        _line.enabled = true;

        int count = Mathf.Max(2, segments);
        _line.useWorldSpace = false;
        _line.positionCount = count;

        float currentStreamTime = streamTime * Mathf.Clamp01(progress);
        float waterY = waterPlane != null ? waterPlane.position.y : float.NegativeInfinity;

        bool hitWater = false;
        Vector3 hitLocalPos = Vector3.zero;
        Vector3 prevWorldPos = transform.position;

        for (int i = 0; i < count; i++)
        {
            if (hitWater)
            {
                _line.SetPosition(i, hitLocalPos);
                continue;
            }

            float t = (i / (float)(count - 1)) * currentStreamTime;
            float z = startSpeed * t;
            float y = -0.5f * gravity * t * t;
            Vector3 localPos = new Vector3(0f, y, z);

            if (waterPlane != null)
            {
                Vector3 worldPos = transform.TransformPoint(localPos);

                if (worldPos.y <= waterY)
                {
                    hitWater = true;

                    if (i > 0 && prevWorldPos.y > waterY)
                    {
                        float frac = (prevWorldPos.y - waterY) / (prevWorldPos.y - worldPos.y);
                        Vector3 exactHitWorld = Vector3.Lerp(prevWorldPos, worldPos, frac);
                        hitLocalPos = transform.InverseTransformPoint(exactHitWorld);
                    }
                    else
                    {
                        worldPos.y = waterY;
                        hitLocalPos = transform.InverseTransformPoint(worldPos);
                    }

                    _line.SetPosition(i, hitLocalPos);
                    continue;
                }

                prevWorldPos = worldPos;
            }

            _line.SetPosition(i, localPos);
        }
    }
}