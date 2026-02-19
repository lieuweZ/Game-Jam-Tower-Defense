using UnityEngine;
using System;

public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    [SerializeField] private int startingCoins = 100;
    [SerializeField] private AudioClip coinSound;

    private int currentCoins;

    private AudioSource _audioSource;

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

        _audioSource = GetComponent<AudioSource>();
        _audioSource.clip = coinSound;
        _audioSource.playOnAwake = false;
    }

    public bool SpendCoins(int amount)
    {
        if (amount > currentCoins)
        {
            return false;
        }

        currentCoins -= amount;
        OnCurrencyChanged?.Invoke(currentCoins);
        _audioSource.Play();
        return true;
    }

    public void AddCoins(int amount)
    {
        currentCoins += amount;
        OnCurrencyChanged?.Invoke(currentCoins);
    }
}
