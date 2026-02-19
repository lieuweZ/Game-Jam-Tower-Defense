using System;
using UnityEngine;

public class SubTower : MonoBehaviour
{
    [Header("Attack Stats")]
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _attackRange = 8f;
    [SerializeField] private float _fireRate = 5f;

    [Header("Health Stats")]
    [SerializeField] private int _maxHealth = 10;
    private int _currentHealth;
    public int CurrentHealth => _currentHealth;
    public int MaxHealth => _maxHealth;
    public bool IsAlive => _currentHealth > 0;

    [Header("References")]
    [SerializeField] private Transform _towerSprite;
    [SerializeField] private Transform _firePoint;
    [SerializeField] private SquareDamageZone _damageZone;

    public event Action OnDamaged;
    public event Action OnDeath;
    private float _fireTimer;
    private int _nextTargetOffset;
    private bool _isDead;
    
    // Grid positie voor placement tracking
    public Vector2Int GridCell { get; private set; }

    private void Awake()
    {
        _currentHealth = _maxHealth;
    }

    private void Start()
    {
        if (_damageZone != null)
            _damageZone.OnEnemyKilled += OnEnemyReachedZone;
    }

    private void OnDestroy()
    {
        if (_damageZone != null)
            _damageZone.OnEnemyKilled -= OnEnemyReachedZone;
    }

    /// <summary>
    /// Initialiseert de toren met automatische referenties
    /// </summary>
    public void Initialize(Vector3 placementPosition, float gridTileSize, Vector2Int gridCell = default)
    {
        GridCell = gridCell;
        // _towerSprite: gebruik de transform van het prefab zelf (of het eerste child met een SpriteRenderer)
        SpriteRenderer spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            _towerSprite = spriteRenderer.transform;
        }
        else
        {
            _towerSprite = transform;
        }

        // _firePoint: gebruik de plek waar de toren is neergezet (of maak een child object)
        Transform existingFirePoint = transform.Find("FirePoint");
        if (existingFirePoint != null)
        {
            _firePoint = existingFirePoint;
        }
        else
        {
            GameObject firePointObj = new GameObject("FirePoint");
            firePointObj.transform.SetParent(transform);
            firePointObj.transform.position = placementPosition;
            _firePoint = firePointObj.transform;
        }

        // _damageZone: maak een SquareDamageZone op de grid waar de toren staat
        SquareDamageZone existingZone = GetComponentInChildren<SquareDamageZone>();
        if (existingZone != null)
        {
            _damageZone = existingZone;
        }
        else
        {
            GameObject damageZoneObj = new GameObject("DamageZone");
            damageZoneObj.transform.SetParent(transform);
            damageZoneObj.transform.position = placementPosition;
            _damageZone = damageZoneObj.AddComponent<SquareDamageZone>();
            
            // Stel de grootte in via reflection omdat het een private field is
            var field = typeof(SquareDamageZone).GetField("_size", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(_damageZone, gridTileSize);
            }
        }

        Debug.Log($"SubTower geïnitialiseerd op positie {placementPosition}");
    }

    private void OnEnemyReachedZone(EnemySettings enemy)
    {
        if (_isDead) return;

        int damage = Mathf.RoundToInt(enemy.Damage);
        if (damage <= 0) damage = 1;

        _currentHealth -= damage;
        if (_currentHealth < 0) _currentHealth = 0;

        OnDamaged?.Invoke();

        if (_currentHealth <= 0)
        {
            _isDead = true;
            HandleDeath();
        }
    }

    private void HandleDeath()
    {
        OnDeath?.Invoke();
        Debug.Log("SubTower destroyed!");
        Destroy(gameObject);
    }

    private void Update()
    {
        if (!IsAlive) return;

        // Check of we nodig hebben voor schieten
        if (_firePoint == null || EnemyManager.Instance == null) return;

        EnemyData[] enemies = EnemyManager.Instance.ActiveEnemies;
        int enemyCount = EnemyManager.Instance.ActiveEnemyCount();

        if (enemyCount == 0) return;

        int targetIndex = FindNextTargetInRange(enemies, enemyCount);
        if (targetIndex < 0) return;

        float targetX = enemies[targetIndex].PositionX;
        float targetY = enemies[targetIndex].PositionY;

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

            // Bereken afstand vanaf de SubTower positie
            Vector2 towerPos = transform.position;
            float dx = ex - towerPos.x;
            float dy = ey - towerPos.y;
            float distSq = dx * dx + dy * dy;

            if (distSq <= rangeSq && enemies[i].Health > 0 && !enemies[i].MarkedForDeath)
                return i;
        }

        return -1;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _attackRange);
    }
}
