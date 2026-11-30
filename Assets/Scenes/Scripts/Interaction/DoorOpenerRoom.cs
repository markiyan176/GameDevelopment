using System.Collections;
using UnityEngine;

public class DoorOpener : MonoBehaviour
{
    [Header("Налаштування відкриття")]
    [Tooltip("Кут повороту по осі Y (спробуй 90 або -90, залежно від сторони)")]
    [SerializeField] private float openAngleY = 90f;
    [SerializeField] private float openDuration = 1.5f;

    [Header("Опціонально: звук відкриття")]
    [SerializeField] private AudioSource audioSource;

    private bool isOpened;

    // Цей метод ми викличемо з ClockPuzzle -> On Solved
    public void OpenDoor()
    {
        if (isOpened) return;
        isOpened = true;

        if (audioSource != null)
            audioSource.Play();

        StartCoroutine(RotateDoor());
    }

    private IEnumerator RotateDoor()
    {
        Quaternion startRot = transform.localRotation;
        Quaternion targetRot = startRot * Quaternion.Euler(0f, openAngleY, 0f);

        float elapsed = 0f;
        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / openDuration);
            transform.localRotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }

        transform.localRotation = targetRot;
    }
}