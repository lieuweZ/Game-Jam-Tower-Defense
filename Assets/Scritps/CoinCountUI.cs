using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class CoinCountUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private Image coinIcon;
    [SerializeField] private Sprite coinSprite;

    private void Start()
    {
        // Set the sprite for the coin icon
        if (coinIcon != null && coinSprite != null)
        {
            coinIcon.sprite = coinSprite;
        }

        // Subscribe to the event
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCurrencyChanged += UpdateCoinDisplay;
            UpdateCoinDisplay(CurrencyManager.Instance.CurrentCoins);
        }
        else
        {
            Debug.LogWarning("CurrencyManager Instance is null in CoinCountUI Start!");
        }
    }

    private void OnDestroy()
    {
        // Unsubscribe from the event
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCurrencyChanged -= UpdateCoinDisplay;
        }
    }

    private void UpdateCoinDisplay(int amount)
    {
        if (coinText != null)
        {
            coinText.text = $"{amount}";
        }
        else
        {
            Debug.LogWarning("CoinText is not assigned in CoinCountUI!");
        }
    }
}