using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PipeLeakManager : MonoBehaviour
{
    [Header("Список проривів (перетягни 4 LeakPoint)")]
    [SerializeField] private List<GameObject> leakPoints = new List<GameObject>();

    [Header("Налаштування таймера")]
    [SerializeField] private float spawnInterval = 5f;
    [SerializeField] private bool disableAllOnStart = true;
    [SerializeField] private bool startOnAwake = false;

    private readonly List<GameObject> _inactiveLeaks = new List<GameObject>();
    private bool _leaksStarted = false;
    private bool _spawningStopped = false;
    private Coroutine _spawnCoroutine;

    public bool HasActiveLeaks
    {
        get
        {
            foreach (GameObject leak in leakPoints)
            {
                if (leak != null && leak.activeInHierarchy)
                    return true;
            }
            return false;
        }
    }

    private void Start()
    {
        if (disableAllOnStart)
        {
            foreach (GameObject leak in leakPoints)
            {
                if (leak != null)
                    leak.SetActive(false);
            }
        }

        if (startOnAwake)
            StartLeaks();
    }

    public void StartLeaks()
    {
        if (_leaksStarted || _spawningStopped) return;
        _leaksStarted = true;
        _spawnCoroutine = StartCoroutine(SpawnLeaksRoutine());
    }

    public void StopSpawningNewLeaks()
    {
        _spawningStopped = true;
        if (_spawnCoroutine != null)
        {
            StopCoroutine(_spawnCoroutine);
            _spawnCoroutine = null;
        }
    }

    public IEnumerator TriggerCutsceneBurstsRoutine(float delayBetweenLeaks, float pressureMultiplier)
    {
        StopSpawningNewLeaks();

        for (int i = 0; i < leakPoints.Count; i++)
        {
            GameObject leak = leakPoints[i];
            if (leak == null) continue;

            leak.SetActive(true);

            ParticleSystem[] particles = leak.GetComponentsInChildren<ParticleSystem>(true);
            for (int p = 0; p < particles.Length; p++)
            {
                var main = particles[p].main;
                main.startSpeedMultiplier *= pressureMultiplier;

                var emission = particles[p].emission;
                emission.rateOverTimeMultiplier *= pressureMultiplier;
            }

            if (delayBetweenLeaks > 0f)
                yield return new WaitForSeconds(delayBetweenLeaks);
        }
    }

    private IEnumerator SpawnLeaksRoutine()
    {
        while (!_spawningStopped)
        {
            // Чекаємо завершення катсцени розв'язування перед відліком таймера
            while (IntroChairCutscene.IsCutsceneActive)
            {
                if (_spawningStopped) yield break;
                yield return null;
            }

            yield return new WaitForSeconds(spawnInterval);
            if (_spawningStopped) yield break;

            // Додаткова перевірка на випадок, якщо катсцена активна
            if (IntroChairCutscene.IsCutsceneActive)
                continue;

            _inactiveLeaks.Clear();
            foreach (GameObject leak in leakPoints)
            {
                if (leak != null && !leak.activeSelf)
                    _inactiveLeaks.Add(leak);
            }

            if (_inactiveLeaks.Count > 0)
            {
                int randomIndex = Random.Range(0, _inactiveLeaks.Count);
                _inactiveLeaks[randomIndex].SetActive(true);
            }
        }
    }
}