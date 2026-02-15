using UnityEngine;

[CreateAssetMenu(fileName = "Enemy Setting", menuName = "Enemies/EnemySetting", order = 1)]
public class EnemySettings : ScriptableObject
{
    [SerializeField] private float _speed;
    [SerializeField] private float _damage;
    [SerializeField] private int _health;
    [SerializeField] private int _worth;
    [SerializeField] private Sprite _sprite;
    
    public float Speed => _speed;
    public float Damage => _damage;
    public int Health => _health;
    public int Worth => _worth;
    public Sprite Sprite => _sprite;
}
