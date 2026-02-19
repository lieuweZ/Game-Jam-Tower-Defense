
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CentralTower : MonoBehaviour
{
    [Header("Attack Stats")]
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _attackRange = 8f;
    [SerializeField] private float _fireRate = 10f;

    [Header("Health")]
    [SerializeField] private int _maxHealth = 100;

    [Header("References")]
    [SerializeField] private Transform _towerSprite;
    [SerializeField] private Transform _firePoint;
    [SerializeField] private SquareDamageZone _damageZone;

    [Header("UI")]
    [SerializeField] private Slider _healthBar;
    [SerializeField] private Text _healthText;

    [Header("Health Bar FX")]
    [SerializeField] private float _healthBarLerpSpeed = 8f;
    [SerializeField] private float _flashDuration = 0.1f;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => _maxHealth;
    public event Action OnDamaged;
    public event Action OnDeath;

    private float _fireTimer;
    private int _nextTargetOffset;
    private bool _subscribedToUpgrades;
    private bool _isDead;
    private float _displayedHealth;
    private float _flashTimer;
    private Image _healthBarFill;
    private Color _originalFillColor;

    private void OnEnable()
    {
        SubscribeToUpgrades();
    }

    private void Start()
    {
        SubscribeToUpgrades();

        CurrentHealth = _maxHealth;
        _displayedHealth = CurrentHealth;

        _healthBar.maxValue = _maxHealth;
        _healthBar.value = CurrentHealth;
        _healthText.text = $"Health: {CurrentHealth} / {_maxHealth}";

        _healthBarFill = _healthBar.fillRect.GetComponent<Image>();
        if (_healthBarFill != null)
            _originalFillColor = _healthBarFill.color;

        if (_damageZone != null)
            _damageZone.OnEnemyKilled += OnEnemyReachedZone;
    }

    private void SubscribeToUpgrades()
    {
        if (_subscribedToUpgrades) return;

        if (UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.OnUpgradePurchased += HandleUpgrade;
            _subscribedToUpgrades = true;
            Debug.Log("CentralTower subscribed to upgrades");
        }
    }

    private void OnDisable()
    {
        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.OnUpgradePurchased -= HandleUpgrade;
        _subscribedToUpgrades = false;
    }

    private void OnDestroy()
    {
        if (_damageZone != null)
            _damageZone.OnEnemyKilled -= OnEnemyReachedZone;
    }

    private void HandleUpgrade(UpgradeDefinition upgrade, int level)
    {
        if (upgrade.type == UpgradeType.Tower)
        {
            _fireRate += upgrade.fireRateAdd;
            _damage += (int)upgrade.damageAdd;
            Debug.Log($"Upgrade applied! FireRate: {_fireRate}, Damage: {_damage}");
        }

        if (upgrade.type == UpgradeType.TowerHealth)
        {
            _maxHealth += upgrade.healthAdd;
            CurrentHealth += upgrade.healthAdd;
            _healthBar.maxValue = _maxHealth;
            _healthText.text = $"Health: {CurrentHealth} / {_maxHealth}";
        }

        if (upgrade.type == UpgradeType.Heal)
        {
            CurrentHealth = Mathf.Min(CurrentHealth + upgrade.healthAdd, _maxHealth);
            _healthText.text = $"Health: {CurrentHealth} / {_maxHealth}";
            Debug.Log($"Healed! Health: {CurrentHealth} / {_maxHealth}");
        }
    }

    public void Heal(int amount)
    {
        if (_isDead || amount <= 0) return;

        CurrentHealth = Mathf.Min(CurrentHealth + amount, _maxHealth);
        _healthText.text = $"Health: {CurrentHealth} / {_maxHealth}";
    }

    private void OnEnemyReachedZone(EnemySettings enemy)
    {
        if (_isDead) return;

        int damage = Mathf.RoundToInt(enemy.Damage);
        if (damage <= 0) damage = 1;

        CurrentHealth -= damage;
        if (CurrentHealth < 0) CurrentHealth = 0;

        _healthText.text = $"Health: {CurrentHealth} / {_maxHealth}";

        _flashTimer = _flashDuration;
        if (_healthBarFill != null)
            _healthBarFill.color = Color.white;

        OnDamaged?.Invoke();

        if (CurrentHealth <= 0)
        {
            _isDead = true;
            Debug.Log("Tower died, invoking OnDeath");
            OnDeath?.Invoke();
        }
    }

    private void Update()
    {
        SubscribeToUpgrades();

        if (Keyboard.current != null && 
            (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
        {
            if (UpgradePanel.Instance != null)
                UpgradePanel.Instance.Toggle();
        }

        _displayedHealth = Mathf.Lerp(_displayedHealth, CurrentHealth, Time.deltaTime * _healthBarLerpSpeed);
        _healthBar.value = _displayedHealth;

        if (_flashTimer > 0f)
        {
            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f && _healthBarFill != null)
                _healthBarFill.color = _originalFillColor;
        }

        if (_isDead) return;

        EnemyData[] enemies = EnemyManager.Instance.ActiveEnemies;
        int enemyCount = EnemyManager.Instance.ActiveEnemyCount();

        if (enemyCount == 0) return;

        int targetIndex = FindNextTargetInRange(enemies, enemyCount);
        if (targetIndex < 0) return;

        float targetX = enemies[targetIndex].PositionX;
        float targetY = enemies[targetIndex].PositionY;

        RotateTowardsTarget(targetX, targetY);

        _fireTimer += Time.deltaTime;
        float fireInterval = 1f / _fireRate;
        while (_fireTimer >= fireInterval)
        {
            _fireTimer -= fireInterval;

            targetIndex = FindNextTargetInRange(enemies, enemyCount);
            if (targetIndex < 0) break;

            targetX = enemies[targetIndex].PositionX;
            targetY = enemies[targetIndex].PositionY;

            float fpX = _firePoint.position.x;
            float fpY = _firePoint.position.y;

            float dx = targetX - fpX;
            float dy = targetY - fpY;
            float distSq = dx * dx + dy * dy;

            if (distSq > 0.001f)
            {
                float invDist = 1f / Mathf.Sqrt(distSq);
                EnemyManager.Instance.MarkEnemy(targetIndex);
                int targetId = enemies[targetIndex].UniqueId;
                ArrowManager.Instance.SpawnArrow(fpX, fpY, dx * invDist, dy * invDist, targetId, targetIndex, _damage);
            }

            _nextTargetOffset++;
        }
    }

    private int FindNextTargetInRange(EnemyData[] enemies, int count)
    {
        float rangeSq = _attackRange * _attackRange;
        int start = _nextTargetOffset % count;

        for (int offset = 0; offset < count; offset++)
        {
            int i = (start + offset) % count;
            float ex = enemies[i].PositionX;
            float ey = enemies[i].PositionY;
            float distSq = ex * ex + ey * ey;

            if (distSq <= rangeSq && enemies[i].Health > 0 && !enemies[i].MarkedForDeath)
                return i;
        }

        return -1;
    }

    private void RotateTowardsTarget(float targetX, float targetY)
    {
        Vector2 towerPos = _towerSprite.position;
        float dx = targetX - towerPos.x;
        float dy = targetY - towerPos.y;
        float targetAngle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;

        _towerSprite.rotation = Quaternion.Euler(0, 0, targetAngle);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _attackRange);
    }
}
