using UnityEngine;

public class BaseEnemy : MonoBehaviour
{
    [SerializeField] private float _wiggleInterval = 0.25f;
    [SerializeField] private float _wiggleAmount = 12f;
    
    private EnemySettings _settings;
    private EnemySpawner _spawner;
    
    private SpriteRenderer _renderer;
    private Transform _transform;
    private Transform _spriteTransform;
    
    private readonly Vector2 _targetPosition = Vector2.zero;
    
    private Vector2 _currentPosition;
    private float _currentSpeed;
    
    private float _wiggleTimer;
    private bool _isWiggleFlipped;
    
    public int ActiveListIndex { get; set; }

    private void Awake()
    {
        _transform = transform;
        _currentPosition = _transform.position;
        
        _renderer = GetComponentInChildren<SpriteRenderer>();
        _spriteTransform = _renderer.transform;

        _isWiggleFlipped = Random.value > 0.5f;
    }

    public void Initialize(EnemySettings settings, EnemySpawner spawner)
    {
        _settings = settings;
        _spawner = spawner;
        _renderer.sprite = _settings.Sprite;
        _currentPosition = _transform.position;
        _currentSpeed = _settings.Speed;
    }
    
    public void ManualUpdate(float deltaTime)
    {
        Vector2 direction = (_targetPosition - _currentPosition);
        float directionMagnitude = Mathf.Sqrt(direction.x * direction.x + direction.y * direction.y);
        float distance = _currentSpeed * deltaTime;
        
        if (directionMagnitude > distance)
        {
            float scale = distance / directionMagnitude;
            _currentPosition.x += direction.x * scale;
            _currentPosition.y += direction.y * scale;
            _transform.position = _currentPosition;
        }
        else
        {
            _currentPosition = _targetPosition;
            _transform.position = _currentPosition;
            Die();
            return;
        }

        _wiggleTimer += deltaTime;
        if (!(_wiggleTimer >= _wiggleInterval)) 
            return;
        
        ApplyWiggle();
        _wiggleTimer -= _wiggleInterval;
    }

    private void ApplyWiggle()
    {
        _isWiggleFlipped = !_isWiggleFlipped;
        float angle = _isWiggleFlipped ? _wiggleAmount : -_wiggleAmount;
        float halfAngleRad = angle * Mathf.Deg2Rad * 0.5f;
        _spriteTransform.localRotation = new Quaternion(0, 0, halfAngleRad, 1f);
    }

    private void Die()
    {
        _spawner.ReturnEnemyToPool(this);
    }
}
