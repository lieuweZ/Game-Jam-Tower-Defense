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

    public bool SpendCoins(int amount)
    {
        if (amount > currentCoins)
        {
            return false;
        }

        currentCoins -= amount;
        OnCurrencyChanged?.Invoke(currentCoins);
        return true;
    }

    public void AddCoins(int amount)
    {
        currentCoins += amount;
        OnCurrencyChanged?.Invoke(currentCoins);
    }
}
