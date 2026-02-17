using UnityEngine;
using UnityEngine.InputSystem;

public class CurrencyTester : MonoBehaviour
{
    void Update()
    {
        if (CurrencyManager.Instance == null)
        {
            Debug.LogWarning("CurrencyManager instance not found in scene!");
            return;
        }

        // P key subtracts 10 coins
        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
        {
            CurrencyManager.Instance.SpendCoins(10);
        }

        // O key adds 10 coins
        if (Keyboard.current != null && Keyboard.current.oKey.wasPressedThisFrame)
        {
            CurrencyManager.Instance.AddCoins(10);
        }
    }

    // Method to be called by UI Button
    public void OnBuyButtonPressed()
    {
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.SpendCoins(10);

        }
    }
}
