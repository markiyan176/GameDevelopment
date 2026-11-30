using UnityEngine;
using TMPro;

public class ArcadeScreenUI : MonoBehaviour
{
    [Header("Елементи UI")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text counterText;

    [Header("Екрани (перемикання після 4 монет)")]
    [SerializeField] private GameObject initialPanel;
    [SerializeField] private GameObject rewardScreen;

    [Header("Налаштування")]
    [SerializeField] private string defaultMessage = "I Need Coins";
    [SerializeField] private int requiredCoins = 4;

    private int _currentCoins = 0;

    public int CurrentCoins => _currentCoins;
    public bool IsComplete => _currentCoins >= requiredCoins;

    private void Awake()
    {
        if (messageText != null)
            messageText.text = defaultMessage;

        if (initialPanel != null)
            initialPanel.SetActive(true);

        if (rewardScreen != null)
            rewardScreen.SetActive(false);

        UpdateCounterUI();
    }

    public void AddCoin()
    {
        if (_currentCoins >= requiredCoins) return;

        _currentCoins++;
        UpdateCounterUI();
        CheckCompletion();
    }

    public void SetCoins(int amount)
    {
        _currentCoins = Mathf.Clamp(amount, 0, requiredCoins);
        UpdateCounterUI();
        CheckCompletion();
    }

    public void SetMessage(string newMessage)
    {
        if (messageText != null)
            messageText.text = newMessage;
    }

    private void UpdateCounterUI()
    {
        if (counterText != null)
            counterText.text = $"{_currentCoins} / {requiredCoins}";
    }

    private void CheckCompletion()
    {
        if (!IsComplete) return;

        if (initialPanel != null)
            initialPanel.SetActive(false);

        if (rewardScreen != null)
            rewardScreen.SetActive(true);
    }
}