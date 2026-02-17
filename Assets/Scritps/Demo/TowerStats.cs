using UnityEngine;

public class TowerStats : MonoBehaviour
{
    public float damage = 10f;
    public float range = 5f;
    public float fireRate = 1f;

    public void AddDamage(float amount)
    {
        damage += amount;
        Debug.Log("Damage is nu: " + damage);
    }

    public void AddRange(float amount)
    {
        range += amount;
        Debug.Log("Range is nu: " + range);
    }

    public void AddFireRate(float amount)
    {
        fireRate += amount;
        Debug.Log("FireRate is nu: " + fireRate);
    }
}