using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public class WaveSettings
{
    public int TotalEnemies = 10;
    public float Duration = 10f;
}

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private GameObject _enemyPrefab;
    [SerializeField] private List<EnemySettings> _enemySettingsList = new List<EnemySettings>();
    [SerializeField] private List<WaveSettings> _waves = new List<WaveSettings>();
    [SerializeField] private float _spawnDistance = 12f;
    [SerializeField] private int _initialPoolSize = 20;
    [SerializeField] private int _poolExpansionSize = 5;
    [SerializeField] private float _delayBetweenWaves = 3f;
    
    public event Action<int> OnWaveStarted;
    public event Action OnEnemyDied;
    
    private int _currentEnemyCount = 0;
    private float _timeSinceLastSpawn = 0f;
    private float _currentWaveTimer = 0f;
    private int _currentWaveIndex = 0;
    private int _enemiesSpawnedThisWave = 0;
    private bool _isInDelayBetweenWaves = false;
    private float _delayTimer = 0f;
    private Camera _mainCamera;
    private Queue<BaseEnemy> _enemyPool = new Queue<BaseEnemy>();
    private List<BaseEnemy> _activeEnemies = new List<BaseEnemy>(5000);
    
    private float _spawnInterval;
    private float _cameraHalfWidth;
    private float _cameraHalfHeight;
    private float _extendedHalfWidth;
    private float _extendedHalfHeight;
    private int _enemySettingsCount;

    public int CurrentEnemyCount => _currentEnemyCount;

    private void Start()
    {
        _mainCamera = Camera.main;
        
        if (_enemySettingsList.Count == 0)
        {
            Debug.LogWarning("EnemySpawner: Enemy settings list is empty. No enemies will spawn.");
        }
        
        if (_waves.Count == 0)
        {
            Debug.LogWarning("EnemySpawner: No waves configured. Adding default wave.");
            _waves.Add(new WaveSettings { TotalEnemies = 100, Duration = 10f });
        }
        
        _enemySettingsCount = _enemySettingsList.Count;
        CacheCameraBounds();
        CacheSpawnInterval();
        InitializePool();
    }

    private void CacheCameraBounds()
    {
        float cameraHeight = _mainCamera.orthographicSize * 2f;
        float cameraWidth = cameraHeight * _mainCamera.aspect;
        _cameraHalfWidth = cameraWidth / 2f;
        _cameraHalfHeight = cameraHeight / 2f;
        _extendedHalfWidth = _cameraHalfWidth + _spawnDistance;
        _extendedHalfHeight = _cameraHalfHeight + _spawnDistance;
    }

    private void CacheSpawnInterval()
    {
        if (_waves.Count > 0)
        {
            WaveSettings wave = _waves[_currentWaveIndex];
            if (wave.Duration > 0 && wave.TotalEnemies > 0)
            {
                float enemiesPerSecond = wave.TotalEnemies / wave.Duration;
                _spawnInterval = 1f / enemiesPerSecond;
            }
            else
            {
                _spawnInterval = 1f;
            }
        }
    }

    private void InitializePool()
    {
        for (int i = 0; i < _initialPoolSize; i++)
        {
            BaseEnemy enemy = CreateNewEnemy();
            if (enemy != null)
            {
                enemy.gameObject.SetActive(false);
                _enemyPool.Enqueue(enemy);
            }
        }
    }

    private BaseEnemy CreateNewEnemy()
    {
        GameObject enemyObj = Instantiate(_enemyPrefab);
        return enemyObj.GetComponent<BaseEnemy>();
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        
        for (int i = _activeEnemies.Count - 1; i >= 0; i--)
        {
            _activeEnemies[i].ManualUpdate(deltaTime);
        }
        
        if (_enemySettingsCount == 0 || _waves.Count == 0) return;

        // Handle delay between waves
        if (_isInDelayBetweenWaves)
        {
            _delayTimer += deltaTime;
            if (_delayTimer >= _delayBetweenWaves)
            {
                _isInDelayBetweenWaves = false;
                _delayTimer = 0f;
                _currentWaveIndex++;
                _currentWaveTimer = 0f;
                _enemiesSpawnedThisWave = 0;
                CacheSpawnInterval();
                OnWaveStarted?.Invoke(_currentWaveIndex);
            }
            return;
        }

        _currentWaveTimer += deltaTime;
        WaveSettings currentWave = _waves[_currentWaveIndex];
        
        bool allEnemiesSpawned = _enemiesSpawnedThisWave >= currentWave.TotalEnemies;
        bool durationReached = currentWave.Duration > 0 && _currentWaveTimer >= currentWave.Duration;
        
        if (_currentWaveIndex < _waves.Count - 1 && (allEnemiesSpawned || durationReached))
        {
            _isInDelayBetweenWaves = true;
            return;
        }

        _timeSinceLastSpawn += deltaTime;
        
        while (_timeSinceLastSpawn >= _spawnInterval && _enemiesSpawnedThisWave < currentWave.TotalEnemies)
        {
            SpawnEnemy();
            _timeSinceLastSpawn -= _spawnInterval;
        }
    }

    private void SpawnEnemy()
    {
        Vector2 spawnPosition = GetRandomSpawnPositionOutsideCamera();

        BaseEnemy enemy = GetEnemyFromPool();
        
        EnemySettings randomSettings = _enemySettingsList[Random.Range(0, _enemySettingsCount)];
        
        enemy.transform.position = spawnPosition;
        enemy.gameObject.SetActive(true);
        enemy.Initialize(randomSettings, this);
        enemy.ActiveListIndex = _activeEnemies.Count;
        _activeEnemies.Add(enemy);
        _currentEnemyCount++;
        _enemiesSpawnedThisWave++;
    }

    private BaseEnemy GetEnemyFromPool()
    {
        if (_enemyPool.Count > 0)
        {
            return _enemyPool.Dequeue();
        }
        else
        {
            ExpandPool();
            return _enemyPool.Count > 0 ? _enemyPool.Dequeue() : CreateNewEnemy();
        }
    }

    private void ExpandPool()
    {
        for (int i = 0; i < _poolExpansionSize; i++)
        {
            BaseEnemy enemy = CreateNewEnemy();
            if (enemy != null)
            {
                enemy.gameObject.SetActive(false);
                _enemyPool.Enqueue(enemy);
            }
        }
    }

    private Vector2 GetRandomSpawnPositionOutsideCamera()
    {
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        
        Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        
        float tX = Mathf.Abs(direction.x) > 0.001f ? _extendedHalfWidth / Mathf.Abs(direction.x) : float.MaxValue;
        float tY = Mathf.Abs(direction.y) > 0.001f ? _extendedHalfHeight / Mathf.Abs(direction.y) : float.MaxValue;
        float t = Mathf.Min(tX, tY);
        
        return direction * t;
    }

    public void ReturnEnemyToPool(BaseEnemy enemy)
    {
        _currentEnemyCount--;
        OnEnemyDied?.Invoke();
        
        int index = enemy.ActiveListIndex;
        int lastIndex = _activeEnemies.Count - 1;
        
        if (index != lastIndex)
        {
            BaseEnemy lastEnemy = _activeEnemies[lastIndex];
            _activeEnemies[index] = lastEnemy;
            lastEnemy.ActiveListIndex = index;
        }
        
        _activeEnemies.RemoveAt(lastIndex);
        
        enemy.gameObject.SetActive(false);
        _enemyPool.Enqueue(enemy);
    }
}
