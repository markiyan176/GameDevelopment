using UnityEngine;

public class RoomAmbientZone : MonoBehaviour
{
    [Header("Фоновий звук кімнати")]
    [SerializeField] private AudioClip ambientClip;
    [SerializeField] [Range(0f, 1f)] private float volume = 0.185f;

    [Header("Плавна поява та затихання (сек)")]
    [SerializeField] private float fadeInDuration = 1.5f;
    [SerializeField] private float fadeOutDuration = 1.5f;

    [Header("Ранній старт наступного Loop (сек до кінця файлу)")]
    [Tooltip("Наприклад, 0.5 означає, що новий цикл почнеться за 0.5 сек до кінця попереднього")]
    [SerializeField] private float loopOverlapSeconds = 0.5f;

    private bool _playedOnEnable;

    private void OnEnable()
    {
        _playedOnEnable = false;
        TryPlay();
    }

    private void Start()
    {
        // Якщо OnEnable спрацював раніше за RoomAmbientManager.Awake() — запускаємо тут
        if (!_playedOnEnable)
            TryPlay();
    }

    private void TryPlay()
    {
        if (RoomAmbientManager.Instance != null && ambientClip != null)
        {
            RoomAmbientManager.Instance.PlayRoomAmbient(ambientClip, volume, fadeInDuration, loopOverlapSeconds);
            _playedOnEnable = true;
        }
    }

    private void OnDisable()
    {
        _playedOnEnable = false;
        if (RoomAmbientManager.Instance != null && ambientClip != null)
            RoomAmbientManager.Instance.StopRoomAmbient(ambientClip, fadeOutDuration);
    }
}