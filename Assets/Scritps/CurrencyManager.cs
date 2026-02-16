using UnityEngine;
using System;

public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    [SerializeField] private int startingCoins = 100;

    private int currentCoins;
    public event Action<int> OnCurrencyChanged;

    public int CurrentCoins => currentCoins;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        currentCoins = startingCoins;
    }

    public bool TrySpendCoins(int amount)
    {
        if (amount > currentCoins)
        {
            Debug.LogWarning($"Purchase failed! Need {amount} coins, but only have {currentCoins}");
            return false;
        }

        currentCoins -= amount;
        OnCurrencyChanged?.Invoke(currentCoins);
        Debug.Log($"Spent {amount} coins. Current: {currentCoins}");
        return true;
    }

    public void AddCoins(int amount)
    {
        currentCoins += amount;
        OnCurrencyChanged?.Invoke(currentCoins);
        Debug.Log($"Added {amount} coins. Current: {currentCoins}");
    }
}
