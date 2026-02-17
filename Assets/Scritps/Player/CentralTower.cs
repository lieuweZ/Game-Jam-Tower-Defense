using UnityEngine;

public class CentralTower : MonoBehaviour
{
    [Header("Attack Stats")]
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _attackRange = 8f;
    [SerializeField] private float _timeBetweenAttacks = 0.2f;

    [Header("Rotation")]
    [SerializeField] private float _rotationSpeed = 250f;
    [SerializeField] private float _adjustRotate = -45f;

    [Header("References")]
    [SerializeField] private Transform _towerSprite;
    [SerializeField] private Transform _firePoint;
    [SerializeField] private LayerMask _enemyLayer;

    private Transform _currentTarget;
    private float _attackTimer;

    private void Update()
    {
        EnemyData[] enemies = EnemyManager.Instance.ActiveEnemies;
        int l = enemies.Length;

        for (int i = 0; i < l; i++)
        {
            Vector2 pos = new(enemies[i].PositionX, enemies[i].PositionY);
            if (Vector2.Distance(Vector2.zero, pos) > _attackRange)
            {
                // get bullet from bullet pool
                GameObject bullet = BulletPool.Instance.GetBullet();

                if (bullet != null)
                {
                    // If there is a bullet, set bullet to firepoint pos;
                    bullet.transform.position = _firePoint.position;

                    // Correct rotation by -90 degrees, because bullet sprite points upwards by default
                    Quaternion correctedRotation = _firePoint.rotation * Quaternion.Euler(0, 0, _adjustRotate);
                    bullet.transform.rotation = correctedRotation;

                    // Give target and damage to bullet;
                    bullet.GetComponent<Bullet>().Initialize(_currentTarget, _damage);
                }
            }
        }

        return;

        FindTarget();

        if (_currentTarget != null)
        {
            float targetAngle = RotateTowardsTarget();

            if (IsAimingAtTarget(targetAngle))
            {
                ShootTimer();
            }
        }
    }

    private void FindTarget()
    {
        Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, _attackRange, _enemyLayer);

        if (enemies.Length > 0)
        {
            // get first enemy
            _currentTarget = enemies[0].transform;
        }
        else
        {
            _currentTarget = null;
        }
    }

    private float RotateTowardsTarget()
    {
        Vector2 direction = _currentTarget.position - _towerSprite.position;
        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // Smooth rotation
        float currentAngle = _towerSprite.eulerAngles.z;
        float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, _rotationSpeed * Time.deltaTime);

        _towerSprite.rotation = Quaternion.Euler(0, 0, newAngle);
        return targetAngle;
    }

    private bool IsAimingAtTarget(float targetAngle)
    {
        float currentAngle = _towerSprite.eulerAngles.z;
        return Mathf.Abs(Mathf.DeltaAngle(currentAngle, targetAngle)) < 5f;
    }

    private void ShootTimer()
    {
        // Count up timer, shoots when timer reaches _timeBetweenAttacks.
        // //After shooting reset timer and repeat process.
        _attackTimer += Time.deltaTime;

        if (_attackTimer >= _timeBetweenAttacks)
        {
            Shoot();
            _attackTimer = 0f;
        }
    }

    private void Shoot()
    {
        // get bullet from bullet pool
        GameObject bullet = BulletPool.Instance.GetBullet();

        if (bullet != null)
        {
            // If there is a bullet, set bullet to firepoint pos;
            bullet.transform.position = _firePoint.position;

            // Correct rotation by -90 degrees, because bullet sprite points upwards by default
            Quaternion correctedRotation = _firePoint.rotation * Quaternion.Euler(0, 0, _adjustRotate);
            bullet.transform.rotation = correctedRotation;

            // Give target and damage to bullet;
            bullet.GetComponent<Bullet>().Initialize(_currentTarget, _damage);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _attackRange);
    }
}
