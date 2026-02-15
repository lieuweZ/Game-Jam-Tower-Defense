using UnityEngine;
using System;

public class HealthSystem : MonoBehaviour
{
    public Action OnDeath;
    public Action OnDamage;

    [SerializeField]
    private int _maxHP;

    // [SerializeField]  private float _destroyDelayInSeconds;
    public int CurrentHP { get; private set; }
    private bool _isDead;
    private void Awake()
    {
        CurrentHP = _maxHP;
    }

    public void TakeDamage(int amount)
    {
        CurrentHP = Mathf.Clamp(CurrentHP - amount, 0, _maxHP);
        Debug.Log("GameObject gets damage:" + gameObject.name);
        OnDamage?.Invoke();

        if (CurrentHP <= 0)
            Die();
    }

    private void Die()
    {
        if (_isDead)
            return;

        _isDead = true;
        OnDeath?.Invoke();
        Destroy(gameObject);
        Debug.Log("GameObject dies:" + gameObject.name);
    }
}
