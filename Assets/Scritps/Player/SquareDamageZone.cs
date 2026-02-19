using System;
using UnityEngine;

public class SquareDamageZone : MonoBehaviour
{
    [SerializeField] private float _size = 1f;

    public Vector2 Center => transform.position;
    public float Size => _size;

    public event Action<EnemySettings> OnEnemyKilled;

    private void OnEnable()
    {
        if (EnemyManager.Instance != null)
            EnemyManager.Instance.RegisterDamageZone(this);
    }

    private void Start()
    {
        if (EnemyManager.Instance != null)
            EnemyManager.Instance.RegisterDamageZone(this);
    }

    private void OnDisable()
    {
        if (EnemyManager.Instance != null)
            EnemyManager.Instance.UnregisterDamageZone(this);
    }

    public void NotifyEnemyKilled(EnemySettings settings)
    {
        OnEnemyKilled?.Invoke(settings);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        Vector3 center = new Vector3(Center.x, Center.y, 0f);
        Vector3 size = new Vector3(_size, _size, 0f);
        Gizmos.DrawWireCube(center, size);
    }
}
