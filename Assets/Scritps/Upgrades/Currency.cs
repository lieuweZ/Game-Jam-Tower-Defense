using UnityEngine;

public class Currency : MonoBehaviour
{
    public int gold = 500;

    public bool Spend(int amount)
    {
        if (gold < amount)
        {
            Debug.Log("Niet genoeg gold");
            return false;
        }

        gold -= amount;
        Debug.Log("Gold over: " + gold);
        return true;
    }
}