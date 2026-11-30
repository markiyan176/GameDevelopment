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

    [Header("Об'єкти після вирішення")]
    [SerializeField] private GameObject objectToAppear;
    [SerializeField] private bool hideObjectOnStart = true;
    [SerializeField] private GameObject objectToDisappear;

    [Header("Що відбувається після вирішення")]
    public UnityEvent onSolved;

    private float holdTimer;
    private bool isSolved;

    private void Awake()
    {
        if (hideObjectOnStart && objectToAppear != null)
            objectToAppear.SetActive(false);
    }

    private void Update()
    {
        if (isSolved || hourHand == null || minuteHand == null) return;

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