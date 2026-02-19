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
    public event Action OnAllWavesCompleted;

    private const int MAX_ENEMIES = 1000000;
    private EnemyData[] _enemies = new EnemyData[MAX_ENEMIES];
    private int _currentEnemyCount = 0;
    public int CurrentEnemyCount => _currentEnemyCount;
    public EnemyData[] ActiveEnemies => _enemies;
    public int ActiveEnemyCount() => _currentEnemyCount;

    private int _nextUniqueId;

    public void DamageEnemy(int index, int damage)
    {
        if (index < 0 || index >= _currentEnemyCount) return;
        _enemies[index].Health -= damage;
    }

    public void MarkEnemy(int index)
    {
        if (index < 0 || index >= _currentEnemyCount) return;
        _enemies[index].MarkedForDeath = true;
    }

    public int FindEnemyByUniqueId(int uniqueId, int hintIndex)
    {
        if (hintIndex >= 0 && hintIndex < _currentEnemyCount && _enemies[hintIndex].UniqueId == uniqueId)
            return hintIndex;

        for (int i = 0; i < _currentEnemyCount; i++)
        {
            if (_enemies[i].UniqueId == uniqueId)
                return i;
        }

        return -1;
    }

    private Material[] _materialsByIndex;
    private Mesh[] _meshesByIndex;
    private Vector3[] _cachedScales;
    private int[][] _waveEnemyTypeIndices;

    private const int BATCH_SIZE = 1023;
    private Matrix4x4[][][] _batchedMatrices; // [type][batch][matrix]
    private int[] _fullBatchCountsPerType;
    private int[] _lastBatchCountsPerType;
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
    private float _extendedWidth;
    private float _extendedHeight;
    private readonly Vector2 _targetPosition = Vector2.zero;
    private int _enemySettingsCount;
    private List<EnemySettings> _allEnemySettings = new List<EnemySettings>();
    private Dictionary<EnemySettings, int> _enemySettingsToIndex = new Dictionary<EnemySettings, int>();

    private Quaternion _wiggleRotationPositive;
    private Quaternion _wiggleRotationNegative;

    private float _cosWiggle;
    private float _sinWiggle;

    private float[] _damageZoneCenterX = Array.Empty<float>();
    private float[] _damageZoneCenterY = Array.Empty<float>();
    private float[] _damageZoneHalfSize = Array.Empty<float>();
    private int _damageZoneCount;
    private List<SquareDamageZone> _registeredZones = new List<SquareDamageZone>();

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
        RebuildDamageZoneCache();
    }

    public void RegisterDamageZone(SquareDamageZone zone)
    {
        if (zone == null || _registeredZones.Contains(zone)) return;
        _registeredZones.Add(zone);
        RebuildDamageZoneCache();
    }

    public void UnregisterDamageZone(SquareDamageZone zone)
    {
        if (_registeredZones.Remove(zone))
            RebuildDamageZoneCache();
    }

    private void RebuildDamageZoneCache()
    {
        int count = _registeredZones.Count;
        if (count == 0)
        {
            _damageZoneCenterX = Array.Empty<float>();
            _damageZoneCenterY = Array.Empty<float>();
            _damageZoneHalfSize = Array.Empty<float>();
            _damageZoneCount = 0;
            return;
        }

        if (_damageZoneCenterX.Length < count)
        {
            _damageZoneCenterX = new float[count];
            _damageZoneCenterY = new float[count];
            _damageZoneHalfSize = new float[count];
        }

        int writeCount = 0;
        for (int i = 0; i < count; i++)
        {
            SquareDamageZone zone = _registeredZones[i];
            if (zone == null || zone.Size <= 0f)
                continue;

            _damageZoneCenterX[writeCount] = zone.Center.x;
            _damageZoneCenterY[writeCount] = zone.Center.y;
            _damageZoneHalfSize[writeCount] = zone.Size * 0.5f;
            writeCount++;
        }

        _damageZoneCount = writeCount;
    }

    private int FindKillZoneIndex(float enemyX, float enemyY)
    {
        if (_damageZoneCount == 0)
            return -1;

        for (int i = 0; i < _damageZoneCount; i++)
        {
            float dx = enemyX - _damageZoneCenterX[i];
            if (dx < 0f) dx = -dx;
            if (dx > _damageZoneHalfSize[i])
                continue;

            float dy = enemyY - _damageZoneCenterY[i];
            if (dy < 0f) dy = -dy;
            if (dy > _damageZoneHalfSize[i])
                continue;

            return i;
        }

        return -1;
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

        CacheWaveEnemyTypeIndices();
    }

    private void CacheWaveEnemyTypeIndices()
    {
        _waveEnemyTypeIndices = new int[_waves.Count][];

        for (int waveIndex = 0; waveIndex < _waves.Count; waveIndex++)
        {
            EnemySettings[] waveEnemies = _waves[waveIndex]._enemies;
            if (waveEnemies == null || waveEnemies.Length == 0)
            {
                _waveEnemyTypeIndices[waveIndex] = Array.Empty<int>();
                continue;
            }

            int[] indices = new int[waveEnemies.Length];
            int count = 0;

            for (int enemyIndex = 0; enemyIndex < waveEnemies.Length; enemyIndex++)
            {
                EnemySettings enemySetting = waveEnemies[enemyIndex];
                if (enemySetting == null) continue;

                if (_enemySettingsToIndex.TryGetValue(enemySetting, out int settingIndex))
                    indices[count++] = settingIndex;
            }

            if (count == indices.Length)
            {
                _waveEnemyTypeIndices[waveIndex] = indices;
            }
            else
            {
                int[] trimmed = new int[count];
                Array.Copy(indices, trimmed, count);
                _waveEnemyTypeIndices[waveIndex] = trimmed;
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

        _materialsByIndex = new Material[_enemySettingsCount];
        _meshesByIndex = new Mesh[_enemySettingsCount];
        _batchedMatrices = new Matrix4x4[_enemySettingsCount][][];
        _fullBatchCountsPerType = new int[_enemySettingsCount];
        _lastBatchCountsPerType = new int[_enemySettingsCount];
        _cachedScales = new Vector3[_enemySettingsCount];

        for (int i = 0; i < _enemySettingsCount; i++)
        {
            _batchedMatrices[i] = new Matrix4x4[_maxBatchesPerType][];

            for (int b = 0; b < _maxBatchesPerType; b++)
                _batchedMatrices[i][b] = new Matrix4x4[BATCH_SIZE];

            Material mat = new Material(_baseEnemyMaterial)
            {
                enableInstancing = true
            };
            
            // Gebruik Overlay render queue (4000) om zeker boven alle sprites te renderen
            // Sprite Transparent queue is 3000, we gaan naar 4000 (Overlay)
            mat.renderQueue = 4000;
            
            // Zet render type naar Transparent voor correcte blending
            mat.SetOverrideTag("RenderType", "Transparent");
            
            // Disable ZWrite en gebruik ZTest LEqual voor correcte transparantie
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.LessEqual);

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

        Array.Clear(_fullBatchCountsPerType, 0, _fullBatchCountsPerType.Length);
        Array.Clear(_lastBatchCountsPerType, 0, _lastBatchCountsPerType.Length);

        for (int i = _currentEnemyCount - 1; i >= 0; i--)
        {
            ref EnemyData enemy = ref _enemies[i];

            float distanceToMove = enemy.Speed * deltaTime;
            enemy.PositionX += enemy.DirectionX * distanceToMove;
            enemy.PositionY += enemy.DirectionY * distanceToMove;

            if (enemy.Health <= 0)
            {
                KillEnemy(i);
                continue;
            }

            int zoneIndex = FindKillZoneIndex(enemy.PositionX, enemy.PositionY);
            if (zoneIndex >= 0)
            {
                EnemySettings settings = _allEnemySettings[enemy.SettingsIndex];
                if (zoneIndex < _registeredZones.Count)
                    _registeredZones[zoneIndex].NotifyEnemyKilled(settings);
                KillEnemy(i);
                continue;
            }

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
            int batchIndex = _fullBatchCountsPerType[typeIndex];
            int indexInBatch = _lastBatchCountsPerType[typeIndex];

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
            matrix.m23 = 0f; // Z-positie op 0 (zelfde als decoraties, render queue bepaalt volgorde)

            matrix.m30 = 0f;
            matrix.m31 = 0f;
            matrix.m32 = 0f;
            matrix.m33 = 1f;

            indexInBatch++;
            if (indexInBatch >= BATCH_SIZE)
            {
                _lastBatchCountsPerType[typeIndex] = 0;
                _fullBatchCountsPerType[typeIndex] = batchIndex + 1;
            }
            else
            {
                _lastBatchCountsPerType[typeIndex] = indexInBatch;
            }
        }

        DrawAllEnemies();
    }

    private void DrawAllEnemies()
    {
        for (int typeIndex = 0; typeIndex < _enemySettingsCount; typeIndex++)
        {
            int totalBatches = _fullBatchCountsPerType[typeIndex];
            int lastBatchCount = _lastBatchCountsPerType[typeIndex];

            if (totalBatches == 0 && lastBatchCount == 0) continue;

            Material mat = _materialsByIndex[typeIndex];
            Mesh mesh = _meshesByIndex[typeIndex];
            Matrix4x4[][] typeMatrices = _batchedMatrices[typeIndex];

            // Render op layer 0 (default) met subMeshIndex 0 en camera null (alle cameras)
            // en gebruik layer = 0 (default layer)
            for (int batchIndex = 0; batchIndex < totalBatches; batchIndex++)
                Graphics.DrawMeshInstanced(mesh, 0, mat, typeMatrices[batchIndex], BATCH_SIZE, null, UnityEngine.Rendering.ShadowCastingMode.Off, false, 0);

            if (lastBatchCount > 0)
                Graphics.DrawMeshInstanced(mesh, 0, mat, typeMatrices[totalBatches], lastBatchCount, null, UnityEngine.Rendering.ShadowCastingMode.Off, false, 0);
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

        if (_currentWaveIndex == _waves.Count - 1 && allEnemiesSpawned && _currentEnemyCount == 0)
        {
            OnAllWavesCompleted?.Invoke();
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

        int[] currentWaveEnemyTypeIndices = _waveEnemyTypeIndices[_currentWaveIndex];
        int waveEnemyTypeCount = currentWaveEnemyTypeIndices.Length;
        if (waveEnemyTypeCount == 0)
            return;

        int randomSettingIndex = currentWaveEnemyTypeIndices[Random.Range(0, waveEnemyTypeCount)];
        EnemySettings settings = _allEnemySettings[randomSettingIndex];

        float spawnSample = Random.value;
        GetRandomSpawnPositionOutsideCamera(spawnSample, out float spawnX, out float spawnY);

        float dx = -spawnX;
        float dy = -spawnY;
        float distSq = dx * dx + dy * dy;
        float invDist = FastInvSqrt(distSq);
        float dirX = dx * invDist;
        float dirY = dy * invDist;

        float wiggleSeed = spawnSample * 1.6180339f;
        wiggleSeed -= Mathf.Floor(wiggleSeed);

        ref EnemyData enemy = ref _enemies[_currentEnemyCount];
        enemy.PositionX = spawnX;
        enemy.PositionY = spawnY;
        enemy.CurrentHealth = settings.Health;
        enemy.DirectionX = dirX;
        enemy.DirectionY = dirY;
        enemy.Speed = settings.Speed;
        enemy.WiggleTimer = 0f;
        enemy.IsWiggleFlipped = wiggleSeed > 0.5f;
        enemy.RotationAngle = 0f;
        enemy.SettingsIndex = randomSettingIndex;
        enemy.Scale = _cachedScales[randomSettingIndex];
        enemy.Health = settings.Health;
        enemy.UniqueId = _nextUniqueId++;
        enemy.MarkedForDeath = false;

        _currentEnemyCount++;
        _enemiesSpawnedThisWave++;
    }

    private void KillEnemy(int arrayIndex)
    {
        _currentEnemyCount--;
        EnemySettings settings = _allEnemySettings[_enemies[arrayIndex].SettingsIndex];
        OnEnemyDied?.Invoke(settings);
        CurrencyManager.Instance.AddCoins(settings.Worth);

        if (arrayIndex != _currentEnemyCount)
        {
            ref EnemyData destination = ref _enemies[arrayIndex];
            ref EnemyData source = ref _enemies[_currentEnemyCount];

            destination.PositionX = source.PositionX;
            destination.PositionY = source.PositionY;
            destination.CurrentHealth = source.CurrentHealth;
            destination.DirectionX = source.DirectionX;
            destination.DirectionY = source.DirectionY;
            destination.Speed = source.Speed;
            destination.WiggleTimer = source.WiggleTimer;
            destination.IsWiggleFlipped = source.IsWiggleFlipped;
            destination.RotationAngle = source.RotationAngle;
            destination.SettingsIndex = source.SettingsIndex;
            destination.Scale = source.Scale;
            destination.Health = source.Health;
            destination.UniqueId = source.UniqueId;
            destination.MarkedForDeath = source.MarkedForDeath;
        }
    }

    private void CacheCameraBounds()
    {
        float cameraHeight = _mainCamera.orthographicSize * 2f;
        float cameraWidth = cameraHeight * _mainCamera.aspect;
        _extendedHalfWidth = (cameraWidth / 2f) + _spawnDistance;
        _extendedHalfHeight = (cameraHeight / 2f) + _spawnDistance;
        _extendedWidth = _extendedHalfWidth * 2f;
        _extendedHeight = _extendedHalfHeight * 2f;
    }

    private void CacheSpawnInterval()
    {
        if (_waves.Count == 0) return;

        WaveSettings wave = _waves[_currentWaveIndex];
        _spawnInterval = (wave.Duration > 0 && wave.TotalEnemies > 0) ? (1f / (wave.TotalEnemies / wave.Duration)) : 1f;
    }

    private void GetRandomSpawnPositionOutsideCamera(float sample01, out float x, out float y)
    {
        float scaled = sample01 * 4f;
        int side = (int)scaled;
        if (side > 3) side = 3;
        float t = scaled - side;

        if (side == 0)
        {
            x = -_extendedHalfWidth + (_extendedWidth * t);
            y = _extendedHalfHeight;
            return;
        }

        if (side == 1)
        {
            x = -_extendedHalfWidth + (_extendedWidth * t);
            y = -_extendedHalfHeight;
            return;
        }

        if (side == 2)
        {
            x = _extendedHalfWidth;
            y = -_extendedHalfHeight + (_extendedHeight * t);
            return;
        }

        x = -_extendedHalfWidth;
        y = -_extendedHalfHeight + (_extendedHeight * t);
    }

    private void OnDrawGizmos()
    {
        if (_registeredZones == null || _registeredZones.Count == 0)
            return;

        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);

        for (int i = 0; i < _registeredZones.Count; i++)
        {
            SquareDamageZone zone = _registeredZones[i];
            if (zone == null || zone.Size <= 0f)
                continue;

            Vector3 center = new Vector3(zone.Center.x, zone.Center.y, 0f);
            Vector3 size = new Vector3(zone.Size, zone.Size, 0f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
