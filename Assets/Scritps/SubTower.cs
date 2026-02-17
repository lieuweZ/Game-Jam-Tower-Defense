using UnityEngine;

public class SubTower : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] private int _maxHealth = 10;
    private int _currentHealth;

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => _maxHealth;
    public bool IsAlive => _currentHealth > 0;

    private void Awake()
    {
        _currentHealth = _maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (!IsAlive) return;

        _currentHealth -= damage;
        _currentHealth = Mathf.Max(0, _currentHealth);

        Debug.Log($"SubTower took {damage} damage. Health: {_currentHealth}/{_maxHealth}");

        if (!IsAlive)
        {
            OnDeath();
        }
    }

    public void Heal(int amount)
    {
        if (!IsAlive) return;

        _currentHealth += amount;
        _currentHealth = Mathf.Min(_currentHealth, _maxHealth);

        Debug.Log($"SubTower healed {amount}. Health: {_currentHealth}/{_maxHealth}");
    }

    private void OnDeath()
    {
        Debug.Log("SubTower destroyed!");
        Destroy(gameObject);
    }
}
