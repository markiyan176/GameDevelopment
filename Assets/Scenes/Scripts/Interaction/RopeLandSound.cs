using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AudioSource))]
public class RopeLandSound : MonoBehaviour
{
    [Header("Звук падіння мотузки")]
    [SerializeField] private AudioClip landSound;

    [Header("Цільовий об'єкт (тригер)")]
    [Tooltip("Конкретний об'єкт (наприклад, підлога або ящик), до якого має торкнутися мотузка")]
    [SerializeField] private GameObject targetObject;

    [Header("Налаштування")]
    [Tooltip("Грати звук лише один раз за падіння")]
    [SerializeField] private bool playOnlyOnce = true;

    private AudioSource _audioSource;
    private bool _wasTouchingTargetOnEnable;
    private bool _hasPlayed;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.loop = false;
    }

    private void OnEnable()
    {
        _hasPlayed = false;
        _wasTouchingTargetOnEnable = IsCurrentlyTouchingTarget();
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryPlayLandingSound(collision.gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryPlayLandingSound(other.gameObject);
    }

    private void TryPlayLandingSound(GameObject otherObject)
    {
        if (targetObject == null || _audioSource == null || landSound == null) return;
        if (playOnlyOnce && _hasPlayed) return;

        bool isTarget = otherObject == targetObject || otherObject.transform.IsChildOf(targetObject.transform);
        if (!isTarget) return;

        if (_wasTouchingTargetOnEnable)
        {
            _wasTouchingTargetOnEnable = false;
            return;
        }

        _audioSource.PlayOneShot(landSound);
        _hasPlayed = true;
    }

    private bool IsCurrentlyTouchingTarget()
    {
        if (targetObject == null) return false;

        Collider[] myColliders = GetComponentsInChildren<Collider>();
        Collider[] targetColliders = targetObject.GetComponentsInChildren<Collider>();

        foreach (Collider myCol in myColliders)
        {
            if (myCol == null || !myCol.enabled) continue;

            foreach (Collider targetCol in targetColliders)
            {
                if (targetCol == null || !targetCol.enabled) continue;

                if (Physics.ComputePenetration(
                    myCol, myCol.transform.position, myCol.transform.rotation,
                    targetCol, targetCol.transform.position, targetCol.transform.rotation,
                    out _, out _))
                {
                    return true;
                }
            }
        }

        return false;
    }
}