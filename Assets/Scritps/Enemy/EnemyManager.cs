using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class EnemyManager : MonoBehaviour
{
    public static EnemyManager Instance { get; private set; }

    [SerializeField] private Mesh _enemyMesh;
    [SerializeField] private Material _baseEnemyMaterial;
    [SerializeField] private List<WaveSettings> _waves = new List<WaveSettings>();
    [SerializeField] private float _spawnDistance = 12f;
    [SerializeField] private float _delayBetweenWaves = 3f;
    [SerializeField] private float _wiggleInterval = 0.25f;
    [SerializeField] private float _wiggleAmount = 12f;

    public event Action<int> OnWaveStarted;
    public event Action<EnemySettings> OnEnemyDied;

    private const int MAX_ENEMIES = 500000;
    private EnemyData[] _enemies = new EnemyData[MAX_ENEMIES];
    private int _currentEnemyCount = 0;
    public int CurrentEnemyCount => _currentEnemyCount;
    public EnemyData[] ActiveEnemies => _enemies;
    public int ActiveEnemyCount() => _currentEnemyCount;

    private Dictionary<int, Material> _materialsByIndex = new Dictionary<int, Material>();
    private Dictionary<int, Mesh> _meshesByIndex = new Dictionary<int, Mesh>();
    private Vector3[] _cachedScales;
    
    private const int BATCH_SIZE = 1023;
    private Matrix4x4[][][] _batchedMatrices; // [type][batch][matrix]
    private int[][] _batchCounts; // [type][batch]
    private int[] _totalBatchesPerType;
    private int _maxBatchesPerType;

    private float _timeSinceLastSpawn = 0f;
    private float _currentWaveTimer = 0f;
    private int _currentWaveIndex = 0;
    private int _enemiesSpawnedThisWave = 0;
    private bool _isInDelayBetweenWaves = false;
    private float _delayTimer = 0f;
    private float _spawnInterval;
    
    private Camera _mainCamera;
    private float _extendedHalfWidth;
    private float _extendedHalfHeight;
    private readonly Vector2 _targetPosition = Vector2.zero;
    private int _enemySettingsCount;
    private List<EnemySettings> _allEnemySettings = new List<EnemySettings>();
    private Dictionary<EnemySettings, int> _enemySettingsToIndex = new Dictionary<EnemySettings, int>();
    
    private Quaternion _wiggleRotationPositive;
    private Quaternion _wiggleRotationNegative;
    
    private float _cosWiggle;
    private float _sinWiggle;

    private static float FastInvSqrt(float x)
    {
        float xhalf = 0.5f * x;
        int i = System.BitConverter.SingleToInt32Bits(x);
        i = 0x5f3759df - (i >> 1);
        x = System.BitConverter.Int32BitsToSingle(i);
        x = x * (1.5f - xhalf * x * x);
        return x;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        _mainCamera = Camera.main;
        
        CollectAllEnemySettings();
        _enemySettingsCount = _allEnemySettings.Count;

        if (_enemySettingsCount == 0 || _baseEnemyMaterial == null)
        {
            Debug.LogError("EnemyManager: Missing Settings or Material!");
            return;
        }

        if (_waves.Count == 0)
            _waves.Add(new WaveSettings { TotalEnemies = 100, Duration = 10f });

        CacheCameraBounds();
        CacheSpawnInterval();
        InitializeRenderingBatches();
        CacheWiggleRotations();
    }
    
    private void CollectAllEnemySettings()
    {
        _allEnemySettings.Clear();
        _enemySettingsToIndex.Clear();
        
        foreach (var wave in _waves)
        {
            if (wave._enemies == null || wave._enemies.Length == 0)
                continue;
                
            foreach (var enemySetting in wave._enemies)
            {
                if (enemySetting != null && !_enemySettingsToIndex.ContainsKey(enemySetting))
                {
                    _enemySettingsToIndex[enemySetting] = _allEnemySettings.Count;
                    _allEnemySettings.Add(enemySetting);
                }
            }
        }
    }
    
    private void CacheWiggleRotations()
    {
        _wiggleRotationPositive = Quaternion.Euler(0, 0, _wiggleAmount);
        _wiggleRotationNegative = Quaternion.Euler(0, 0, -_wiggleAmount);
        
        float wiggleRad = _wiggleAmount * Mathf.Deg2Rad;
        _cosWiggle = Mathf.Cos(wiggleRad);
        _sinWiggle = Mathf.Sin(wiggleRad);
    }

    private void InitializeRenderingBatches()
    {
        _maxBatchesPerType = (MAX_ENEMIES + BATCH_SIZE - 1) / BATCH_SIZE;
        
        _batchedMatrices = new Matrix4x4[_enemySettingsCount][][];
        _batchCounts = new int[_enemySettingsCount][];
        _totalBatchesPerType = new int[_enemySettingsCount];
        _cachedScales = new Vector3[_enemySettingsCount];

        for (int i = 0; i < _enemySettingsCount; i++)
        {
            _batchedMatrices[i] = new Matrix4x4[_maxBatchesPerType][];
            _batchCounts[i] = new int[_maxBatchesPerType];
            
            for (int b = 0; b < _maxBatchesPerType; b++)
                _batchedMatrices[i][b] = new Matrix4x4[BATCH_SIZE];
                
            Material mat = new Material(_baseEnemyMaterial)
            {
                enableInstancing = true
            };

            _cachedScales[i] = new Vector3(1f, 1f, 1f);
            
            Sprite sprite = _allEnemySettings[i].Sprite;
            if (sprite == null)
            {
                _meshesByIndex[i] = _enemyMesh != null ? _enemyMesh : CreateQuadMesh();
                _materialsByIndex[i] = mat;
                continue;
            }

            Texture2D tex = sprite.texture;
            
            Mesh spriteMesh = new Mesh();
            spriteMesh.vertices = System.Array.ConvertAll(sprite.vertices, v => (Vector3)v);
            spriteMesh.uv = sprite.uv;
            spriteMesh.triangles = System.Array.ConvertAll(sprite.triangles, t => (int)t);
            spriteMesh.RecalculateNormals();
            spriteMesh.RecalculateBounds();
            
            _meshesByIndex[i] = spriteMesh;

            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            
            _materialsByIndex[i] = mat;
        }
    }

    private Mesh CreateQuadMesh()
    {
        Mesh mesh = new Mesh
        {
            vertices = new Vector3[] {
                new Vector3(-0.5f, -0.5f, 0),
                new Vector3(0.5f, -0.5f, 0),
                new Vector3(-0.5f, 0.5f, 0),
                new Vector3(0.5f, 0.5f, 0)
            },
            uv = new Vector2[] {
                new Vector2(0, 0),
                new Vector2(1, 0),
                new Vector2(0, 1),
                new Vector2(1, 1)
            },
            triangles = new int[] { 0, 2, 1, 2, 3, 1 }
        };
        mesh.RecalculateNormals();
        return mesh;
    }

    private void Update()
    {
        if (_enemySettingsCount == 0) return;

        float deltaTime = Time.deltaTime;
        
        ProcessSpawning(deltaTime);

        for (int t = 0; t < _enemySettingsCount; t++)
        {
            _totalBatchesPerType[t] = 0;
            Array.Clear(_batchCounts[t], 0, _batchCounts[t].Length);
        }

        for (int i = _currentEnemyCount - 1; i >= 0; i--)
        {
            ref EnemyData enemy = ref _enemies[i];
            
            float absX = enemy.PositionX >= 0 ? enemy.PositionX : -enemy.PositionX;
            float absY = enemy.PositionY >= 0 ? enemy.PositionY : -enemy.PositionY;
            
            if (absX < 0.5f && absY < 0.5f)
            {
                KillEnemy(i);
                continue;
            }

            float distanceToMove = enemy.Speed * deltaTime;
            enemy.PositionX += enemy.DirectionX * distanceToMove;
            enemy.PositionY += enemy.DirectionY * distanceToMove;

            enemy.WiggleTimer += deltaTime;
            if (enemy.WiggleTimer >= _wiggleInterval)
            {
                enemy.IsWiggleFlipped = !enemy.IsWiggleFlipped;
                enemy.RotationAngle = enemy.IsWiggleFlipped ? _wiggleAmount : -_wiggleAmount;
                enemy.WiggleTimer -= _wiggleInterval;
            }

            float cos = enemy.IsWiggleFlipped ? _cosWiggle : _cosWiggle;
            float sin = enemy.IsWiggleFlipped ? _sinWiggle : -_sinWiggle;
            
            int typeIndex = enemy.SettingsIndex;
            int batchIndex = _totalBatchesPerType[typeIndex];
            int indexInBatch = _batchCounts[typeIndex][batchIndex];
            
            ref Matrix4x4 matrix = ref _batchedMatrices[typeIndex][batchIndex][indexInBatch];
            matrix.m00 = cos;
            matrix.m01 = -sin;
            matrix.m02 = 0f;
            matrix.m03 = enemy.PositionX;
            
            matrix.m10 = sin;
            matrix.m11 = cos;
            matrix.m12 = 0f;
            matrix.m13 = enemy.PositionY;
            
            matrix.m20 = 0f;
            matrix.m21 = 0f;
            matrix.m22 = 1f;
            matrix.m23 = 0f;
            
            matrix.m30 = 0f;
            matrix.m31 = 0f;
            matrix.m32 = 0f;
            matrix.m33 = 1f;
            
            _batchCounts[typeIndex][batchIndex]++;
            
            if (_batchCounts[typeIndex][batchIndex] >= BATCH_SIZE)
                _totalBatchesPerType[typeIndex]++;
        }

        DrawAllEnemies();
    }

    private void DrawAllEnemies()
    {
        for (int typeIndex = 0; typeIndex < _enemySettingsCount; typeIndex++)
        {
            int totalBatches = _totalBatchesPerType[typeIndex];
            int lastBatchCount = _batchCounts[typeIndex][totalBatches];
            
            if (totalBatches == 0 && lastBatchCount == 0) continue;

            Material mat = _materialsByIndex[typeIndex];
            Mesh mesh = _meshesByIndex[typeIndex];

            for (int batchIndex = 0; batchIndex < totalBatches; batchIndex++)
                Graphics.DrawMeshInstanced(mesh, 0, mat, _batchedMatrices[typeIndex][batchIndex], BATCH_SIZE);
            
            if (lastBatchCount > 0)
                Graphics.DrawMeshInstanced(mesh, 0, mat, _batchedMatrices[typeIndex][totalBatches], lastBatchCount);
        }
    }

    private void ProcessSpawning(float deltaTime)
    {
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
        if (_currentEnemyCount >= MAX_ENEMIES) 
            return;

        WaveSettings currentWave = _waves[_currentWaveIndex];
        if (currentWave._enemies == null || currentWave._enemies.Length == 0)
            return;
            
        EnemySettings settings = currentWave._enemies[Random.Range(0, currentWave._enemies.Length)];
            
        if (!_enemySettingsToIndex.TryGetValue(settings, out int randomSettingIndex))
            return;

        Vector2 spawnPos = GetRandomSpawnPositionOutsideCamera();
        
        float dx = -spawnPos.x;
        float dy = -spawnPos.y;
        float distSq = dx * dx + dy * dy;
        float invDist = FastInvSqrt(distSq);
        float dirX = dx * invDist;
        float dirY = dy * invDist;
        
        _enemies[_currentEnemyCount] = new EnemyData
        {
            PositionX = spawnPos.x,
            PositionY = spawnPos.y,
            DirectionX = dirX,
            DirectionY = dirY,
            Speed = settings.Speed,
            WiggleTimer = 0f,
            IsWiggleFlipped = Random.value > 0.5f,
            RotationAngle = 0f,
            SettingsIndex = randomSettingIndex,
            Scale = _cachedScales[randomSettingIndex]
        };

        _currentEnemyCount++;
        _enemiesSpawnedThisWave++;
    }

    private void KillEnemy(int arrayIndex)
    {
        _currentEnemyCount--;
        OnEnemyDied?.Invoke(_allEnemySettings[_enemies[arrayIndex].SettingsIndex]);

        if (arrayIndex != _currentEnemyCount)
            _enemies[arrayIndex] = _enemies[_currentEnemyCount];
    }

    private void CacheCameraBounds()
    {
        float cameraHeight = _mainCamera.orthographicSize * 2f;
        float cameraWidth = cameraHeight * _mainCamera.aspect;
        _extendedHalfWidth = (cameraWidth / 2f) + _spawnDistance;
        _extendedHalfHeight = (cameraHeight / 2f) + _spawnDistance;
    }

    private void CacheSpawnInterval()
    {
        if (_waves.Count == 0) return;
        
        WaveSettings wave = _waves[_currentWaveIndex];
        _spawnInterval = (wave.Duration > 0 && wave.TotalEnemies > 0) ? (1f / (wave.TotalEnemies / wave.Duration)) : 1f;
    }

    private Vector2 GetRandomSpawnPositionOutsideCamera()
    {
        float side = Random.value * 2f;
        
        if (side < 1f)
        {
            float x = Random.Range(-_extendedHalfWidth, _extendedHalfWidth);
            float y = side < 0.5f ? _extendedHalfHeight : -_extendedHalfHeight;
            return new Vector2(x, y);
        }
        else
        {
            float x = side < 1.5f ? _extendedHalfWidth : -_extendedHalfWidth;
            float y = Random.Range(-_extendedHalfHeight, _extendedHalfHeight);
            return new Vector2(x, y);
        }
    }
}
