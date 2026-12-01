using UnityEngine;
using UnityEngine.Events;

public class ClockPuzzle : MonoBehaviour
{
    [Header("Стрілки твого годинника")]
    [SerializeField] private ClockHand hourHand;
    [SerializeField] private ClockHand minuteHand;

    [Header("Правильна комбінація (індекси 0..11, де 0 = верх, далі за годинниковою)")]
    [Range(0, 11)]
    [SerializeField] private int targetHourStep = 0;

    [Range(0, 11)]
    [SerializeField] private int targetMinuteStep = 0;

    [Header("Затримка перед зарахуванням")]
    [Tooltip("Скільки секунд правильний час має протриматися незмінним")]
    [SerializeField] private float holdDuration = 3f;

    [Tooltip("Заблокувати стрілки та вимкнути ховер після вирішення")]
    [SerializeField] private bool lockHandsOnSolve = true;

    [Header("Звуки")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip handMoveSound;
    [SerializeField] [Range(0f, 1f)] private float handMoveVolume = 1f;

    [SerializeField] private AudioSource doorAudioSource;
    [SerializeField] private AudioClip doorOpenSound;
    [SerializeField] [Range(0f, 1f)] private float doorOpenVolume = 1f;

    [Header("Об'єкти після вирішення")]
    [SerializeField] private GameObject objectToAppear;
    [SerializeField] private bool hideObjectOnStart = true;
    [SerializeField] private GameObject objectToDisappear;

    [Header("Що відбувається після вирішення")]
    public UnityEvent onSolved;

    private float holdTimer;
    private bool isSolved;
    private int lastHourStep;
    private int lastMinuteStep;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (hideObjectOnStart && objectToAppear != null)
            objectToAppear.SetActive(false);
    }

    private void Start()
    {
        if (hourHand != null)
            lastHourStep = hourHand.CurrentStepIndex;

        if (minuteHand != null)
            lastMinuteStep = minuteHand.CurrentStepIndex;
    }

    private void Update()
    {
        if (isSolved || hourHand == null || minuteHand == null) return;

        // Перевіряємо, чи змінилася позиція будь-якої зі стрілок
        if (hourHand.CurrentStepIndex != lastHourStep)
        {
            lastHourStep = hourHand.CurrentStepIndex;
            PlaySound(handMoveSound, handMoveVolume);
        }

        if (minuteHand.CurrentStepIndex != lastMinuteStep)
        {
            lastMinuteStep = minuteHand.CurrentStepIndex;
            PlaySound(handMoveSound, handMoveVolume);
        }

        bool isCorrect = hourHand.CurrentStepIndex == targetHourStep
                      && minuteHand.CurrentStepIndex == targetMinuteStep;

        if (isCorrect)
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= holdDuration)
            {
                Solve();
            }
        }
        else
        {
            holdTimer = 0f;
        }
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, volume);
    }

    private void Solve()
    {
        isSolved = true;

        if (lockHandsOnSolve)
        {
            LockHand(hourHand);
            LockHand(minuteHand);
        }

        if (objectToAppear != null)
            objectToAppear.SetActive(true);

        if (objectToDisappear != null)
            objectToDisappear.SetActive(false);

        if (doorAudioSource != null && doorOpenSound != null)
            doorAudioSource.PlayOneShot(doorOpenSound, doorOpenVolume);
        else
            PlaySound(doorOpenSound, doorOpenVolume);

        onSolved?.Invoke();
    }

    private void LockHand(ClockHand hand)
    {
        if (hand == null) return;

        hand.enabled = false;

        HoverOutline outline = hand.GetComponent<HoverOutline>();
        if (outline == null)
            outline = hand.GetComponentInParent<HoverOutline>();

        if (outline != null)
        {
            outline.SetHighlighted(false);
            outline.enabled = false;
        }
    }
}