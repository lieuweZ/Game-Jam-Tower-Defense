using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 15f;
    private Transform target;
    private int damage;

    public void Initialize(Transform _target, int _damage)
    {
        target = _target;
        damage = _damage;
    }

    void Update()
    {
        if (target == null)
        {
            BulletPool.Instance.ReturnBullet(gameObject);
            return;
        }
        else

            MoveTowardsTarget();
            CheckHit();
    }

    private void MoveTowardsTarget()
    {
        transform.position = Vector2.MoveTowards(transform.position, target.position, speed * Time.deltaTime);
    }

    private void CheckHit()
    {
        // Check if bullet hits target in a certain range
        if (Vector2.Distance(transform.position, target.position) < 0.2f)
        {
            HitTarget();
        }
    }

    void HitTarget()
    {
        HealthSystem health = target.GetComponent<HealthSystem>();
        if (health != null)
        {
            health.TakeDamage(damage);
        }

        BulletPool.Instance.ReturnBullet(gameObject);
    }
}
