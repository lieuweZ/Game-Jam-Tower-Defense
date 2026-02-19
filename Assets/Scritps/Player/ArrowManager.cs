using UnityEngine;

public class ArrowManager : MonoBehaviour
{
    public static ArrowManager Instance { get; private set; }

    [SerializeField] private AudioClip _arrowShootSound;
    [SerializeField] private Sprite _arrowSprite;
    [SerializeField] private Material _baseArrowMaterial;
    [SerializeField] private float _arrowSpeed = 20f;
    [SerializeField] private float _arrowLifetime = 5f;
    [SerializeField] private float _hitRadius = 0.5f;
    [SerializeField] private float _spriteRotationOffset = -90f;

    private const int MAX_ARROWS = 10000;
    private ArrowData[] _arrows = new ArrowData[MAX_ARROWS];
    private int _currentArrowCount;

    private const int BATCH_SIZE = 1023;
    private Matrix4x4[][] _batchedMatrices;
    private Material _arrowMaterial;
    private Mesh _arrowMesh;

    private AudioSource _audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        InitializeRendering();
    }

    private void InitializeRendering()
    {
        int maxBatches = (MAX_ARROWS + BATCH_SIZE - 1) / BATCH_SIZE;
        _batchedMatrices = new Matrix4x4[maxBatches][];
        for (int b = 0; b < maxBatches; b++)
            _batchedMatrices[b] = new Matrix4x4[BATCH_SIZE];

        _arrowMaterial = new Material(_baseArrowMaterial) { enableInstancing = true };

        if (_arrowSprite != null)
        {
            Mesh spriteMesh = new Mesh();
            spriteMesh.vertices = System.Array.ConvertAll(_arrowSprite.vertices, v => (Vector3)v);
            spriteMesh.uv = _arrowSprite.uv;
            spriteMesh.triangles = System.Array.ConvertAll(_arrowSprite.triangles, t => (int)t);
            spriteMesh.RecalculateNormals();
            spriteMesh.RecalculateBounds();

            _arrowMesh = spriteMesh;
            _arrowMaterial.SetTexture("_BaseMap", _arrowSprite.texture);
            _arrowMaterial.SetColor("_BaseColor", Color.white);
        }
        else
        {
            _arrowMesh = CreateDefaultArrowMesh();
        }
    }

    private Mesh CreateDefaultArrowMesh()
    {
        Mesh mesh = new Mesh
        {
            vertices = new Vector3[]
            {
                new(-0.1f, -0.3f, 0), new(0.1f, -0.3f, 0),
                new(-0.1f, 0.3f, 0), new(0.1f, 0.3f, 0)
            },
            uv = new Vector2[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) },
            triangles = new int[] { 0, 2, 1, 2, 3, 1 }
        };
        mesh.RecalculateNormals();
        return mesh;
    }

    public void SpawnArrow(float fromX, float fromY, float dirX, float dirY, int targetEnemyId, int targetEnemyIndex, int damage)
    {
        if (_currentArrowCount >= MAX_ARROWS) return;

        ref ArrowData arrow = ref _arrows[_currentArrowCount];
        arrow.PositionX = fromX;
        arrow.PositionY = fromY;
        arrow.DirectionX = dirX;
        arrow.DirectionY = dirY;
        arrow.Speed = _arrowSpeed;
        arrow.LifetimeRemaining = _arrowLifetime;
        arrow.TargetEnemyId = targetEnemyId;
        arrow.TargetEnemyIndex = targetEnemyIndex;
        arrow.Damage = damage;

        // Play arrow shoot sound
        if (_arrowShootSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(_arrowShootSound);
        }
        _currentArrowCount++;
    }

    private void Update()
    {
        if (_currentArrowCount == 0) return;

        float dt = Time.deltaTime;
        EnemyData[] enemies = EnemyManager.Instance.ActiveEnemies;
        float hitRadiusSq = _hitRadius * _hitRadius;
        float offsetRad = _spriteRotationOffset * Mathf.Deg2Rad;

        int fullBatchCount = 0;
        int lastBatchCount = 0;

        for (int i = _currentArrowCount - 1; i >= 0; i--)
        {
            ref ArrowData arrow = ref _arrows[i];

            arrow.LifetimeRemaining -= dt;
            if (arrow.LifetimeRemaining <= 0f)
            {
                RemoveArrow(i);
                continue;
            }

            int idx = EnemyManager.Instance.FindEnemyByUniqueId(arrow.TargetEnemyId, arrow.TargetEnemyIndex);
            if (idx >= 0)
            {
                arrow.TargetEnemyIndex = idx;
                float dx = enemies[idx].PositionX - arrow.PositionX;
                float dy = enemies[idx].PositionY - arrow.PositionY;
                float distSq = dx * dx + dy * dy;

                // Hit detection
                if (distSq <= hitRadiusSq)
                {
                    EnemyManager.Instance.DamageEnemy(idx, arrow.Damage);
                    RemoveArrow(i);
                    continue;
                }

                float invDist = 1f / Mathf.Sqrt(distSq);
                arrow.DirectionX = dx * invDist;
                arrow.DirectionY = dy * invDist;
            }
            else
            {
                RemoveArrow(i);
                continue;
            }

            arrow.PositionX += arrow.DirectionX * arrow.Speed * dt;
            arrow.PositionY += arrow.DirectionY * arrow.Speed * dt;

            float angle = Mathf.Atan2(arrow.DirectionY, arrow.DirectionX) + offsetRad;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            ref Matrix4x4 matrix = ref _batchedMatrices[fullBatchCount][lastBatchCount];
            matrix.m00 = cos;  matrix.m01 = -sin; matrix.m02 = 0f; matrix.m03 = arrow.PositionX;
            matrix.m10 = sin;  matrix.m11 = cos;  matrix.m12 = 0f; matrix.m13 = arrow.PositionY;
            matrix.m20 = 0f;   matrix.m21 = 0f;   matrix.m22 = 1f; matrix.m23 = 0f;
            matrix.m30 = 0f;   matrix.m31 = 0f;   matrix.m32 = 0f; matrix.m33 = 1f;

            lastBatchCount++;
            if (lastBatchCount >= BATCH_SIZE)
            {
                lastBatchCount = 0;
                fullBatchCount++;
            }
        }

        for (int b = 0; b < fullBatchCount; b++)
            Graphics.DrawMeshInstanced(_arrowMesh, 0, _arrowMaterial, _batchedMatrices[b], BATCH_SIZE);

        if (lastBatchCount > 0)
            Graphics.DrawMeshInstanced(_arrowMesh, 0, _arrowMaterial, _batchedMatrices[fullBatchCount], lastBatchCount);
    }

    private void RemoveArrow(int index)
    {
        _currentArrowCount--;
        if (index != _currentArrowCount)
        {
            _arrows[index] = _arrows[_currentArrowCount];
        }
    }
}
