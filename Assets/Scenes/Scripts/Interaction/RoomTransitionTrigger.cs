using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class RoomTransitionTrigger : MonoBehaviour
{
    [Header("Двері та минулі кімнати")]
    [Tooltip("Перетягни сюди об'єкт дверей (той самий, що крутиться при відкритті)")]
    [SerializeField] private Transform doorTransform;
    [Tooltip("Перетягни сюди батьківський об'єкт першої кімнати")]
    [SerializeField] private GameObject previousRoom1;
    [Tooltip("Перетягни сюди батьківський об'єкт другої кімнати")]
    [SerializeField] private GameObject previousRoom2;

    [Header("Налаштування закриття")]
    [SerializeField] private float closeDuration = 0.6f;
    [Tooltip("Якщо увімкнено — кімнати зникнуть після того, як двері повністю зачиняться")]
    [SerializeField] private bool hideRoomAfterDoorCloses = true;

    [Header("Звук закриття (необов'язково)")]
    [SerializeField] private AudioSource closeAudioSource;
    [SerializeField] private AudioClip latchClip; // звук клямки після закриття

    [Header("Хто активує тригер")]
    [SerializeField] private string playerTag = "Player";

    private Quaternion _closedLocalRotation;
    private bool _hasTriggered = false;

    private void Awake()
    {
        // Запам'ятовуємо початковий (зачинений) поворот дверей на старті гри
        if (doorTransform != null)
            _closedLocalRotation = doorTransform.localRotation;

        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null)
            col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_hasTriggered) return;

        // Перевіряємо, чи це гравець (за тегом або наявністю CharacterController)
        if (!other.CompareTag(playerTag) && other.GetComponent<CharacterController>() == null)
            return;

        _hasTriggered = true;
        StartCoroutine(CloseDoorAndHideRoomRoutine());
    }

    private IEnumerator CloseDoorAndHideRoomRoutine()
    {
        if (!hideRoomAfterDoorCloses)
            HideRooms();

        if (closeAudioSource != null && closeAudioSource.clip != null)
            closeAudioSource.Play();

        if (doorTransform != null)
        {
            Quaternion startRot = doorTransform.localRotation;
            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, closeDuration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                doorTransform.localRotation = Quaternion.Slerp(startRot, _closedLocalRotation, smoothT);
                yield return null;
            }

            doorTransform.localRotation = _closedLocalRotation;
        }

        // Звук клямки одразу після завершення анімації
        if (closeAudioSource != null && latchClip != null)
            closeAudioSource.PlayOneShot(latchClip);

        if (hideRoomAfterDoorCloses)
            HideRooms();
    }

    private void HideRooms()
    {
        if (previousRoom1 != null)
            previousRoom1.SetActive(false);

        if (previousRoom2 != null)
            previousRoom2.SetActive(false);
    }
}