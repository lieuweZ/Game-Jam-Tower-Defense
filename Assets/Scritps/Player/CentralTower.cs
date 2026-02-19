using UnityEngine;
using UnityEngine.InputSystem;

public class CentralTower : MonoBehaviour
{
    [Header("Attack Stats")]
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _attackRange = 8f;
    [SerializeField] private float _fireRate = 10f;

    [Header("References")]
    [SerializeField] private Transform _towerSprite;
    [SerializeField] private Transform _firePoint;

    private float _fireTimer;
    private int _nextTargetOffset;
    private bool _subscribedToUpgrades;

    private void OnEnable()
    {
        SubscribeToUpgrades();
    }

    private void Start()
    {
        SubscribeToUpgrades();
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

    private void HandleUpgrade(UpgradeDefinition upgrade, int level)
    {
        if (upgrade.type == UpgradeType.Tower)
        {
            _fireRate += upgrade.fireRateAdd;
            _damage += (int)upgrade.damageAdd;
            Debug.Log($"Upgrade applied! FireRate: {_fireRate}, Damage: {_damage}");
        }
    }

    private void Update()
    {
        SubscribeToUpgrades();

        // Press Enter to toggle upgrade panel
        if (Keyboard.current != null && 
            (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
        {
            if (UpgradePanel.Instance != null)
                UpgradePanel.Instance.Toggle();
        }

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

            // Re-find target each shot since previous target is now marked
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
