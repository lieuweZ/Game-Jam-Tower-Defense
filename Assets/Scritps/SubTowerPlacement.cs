using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class SubTowerPlacement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private TileGrid _tileGrid;
    [SerializeField] private GameObject _towerPrefab;
    [SerializeField] private Transform _towerParent;

    [Header("Grid Settings")]
    [SerializeField] private Vector2Int _gridSize = new Vector2Int(4, 4);
    [SerializeField] private float _tileSize = 1f;
    [SerializeField] private Vector2 _gridOrigin = Vector2.zero;

    [Header("Highlight")]
    [SerializeField] private Color _highlightColor = new Color(1f, 1f, 1f, 0.5f);
    [SerializeField] private Color _invalidColor = new Color(1f, 0f, 0f, 0.5f);

    private readonly HashSet<Vector2Int> _occupiedCells = new HashSet<Vector2Int>();
    private GameObject _highlightObject;
    private Renderer _highlightRenderer;
    private Vector2Int _currentHoverCell = new Vector2Int(-1, -1);
    private bool _isHoverValid = false;

    private void Awake()
    {
        if (_mainCamera == null)
        {
            _mainCamera = Camera.main;
        }

        if (_tileGrid == null)
        {
            _tileGrid = FindObjectOfType<TileGrid>();
        }

        if (_tileGrid != null)
        {
            _gridSize = new Vector2Int(_tileGrid.Width, _tileGrid.Height);
            _tileSize = _tileGrid.TileSize;
            _gridOrigin = _tileGrid.GridOrigin;
        }

        if (_towerParent == null)
        {
            _towerParent = transform;
        }

        CreateHighlight();
    }

    private void Update()
    {
        UpdateHoverHighlight();

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryPlaceTowerAtHoveredCell();
        }
    }

    private void CreateHighlight()
    {
        _highlightObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
        _highlightObject.name = "GridHighlight";
        _highlightObject.transform.SetParent(transform);
        _highlightObject.transform.localScale = new Vector3(_tileSize, _tileSize, 1f);
        
        _highlightRenderer = _highlightObject.GetComponent<Renderer>();
        
        // Create a simple colored material
        Material mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = _highlightColor;
        _highlightRenderer.material = mat;
        _highlightRenderer.sortingLayerName = "Default";
        
        // Remove collider from quad
        Destroy(_highlightObject.GetComponent<Collider>());
        
        _highlightObject.SetActive(false);
    }

    private void UpdateHoverHighlight()
    {
        if (_mainCamera == null || Mouse.current == null || _highlightObject == null)
        {
            return;
        }

        Vector3 mousePosition = Mouse.current.position.ReadValue();
        Vector3 worldPosition = _mainCamera.ScreenToWorldPoint(mousePosition);
        worldPosition.z = 0f;

        if (TryWorldToCell(worldPosition, out Vector2Int cell))
        {
            _currentHoverCell = cell;
            _isHoverValid = !_occupiedCells.Contains(cell);
            
            Vector3 cellWorldPos = CellToWorld(cell);
            _highlightObject.transform.position = cellWorldPos;
            _highlightRenderer.material.color = _isHoverValid ? _highlightColor : _invalidColor;
            _highlightObject.SetActive(true);
        }
        else
        {
            _highlightObject.SetActive(false);
            _isHoverValid = false;
        }
    }

    private void TryPlaceTowerAtHoveredCell()
    {
        if (!_isHoverValid || _towerPrefab == null)
        {
            return;
        }

        if (_occupiedCells.Add(_currentHoverCell))
        {
            RemoveDecorationsAtCell(_currentHoverCell);
            
            Vector3 towerPosition = CellToWorld(_currentHoverCell);
            GameObject tower = Instantiate(_towerPrefab, towerPosition, Quaternion.identity, _towerParent);
            
            // Zorg dat de toren een SubTower component heeft
            if (tower.GetComponent<SubTower>() == null)
            {
                tower.AddComponent<SubTower>();
            }
            
            // Zorg dat de toren boven decoraties wordt gerenderd
            SpriteRenderer[] renderers = tower.GetComponentsInChildren<SpriteRenderer>();
            foreach (SpriteRenderer renderer in renderers)
            {
                renderer.sortingOrder = 2;
            }
            
            _isHoverValid = false;
        }
    }

    private void RemoveDecorationsAtCell(Vector2Int cell)
    {
        if (_tileGrid == null) return;

        // Bereken de linkeronderhoek van de cel (decoraties staan daar)
        Vector3 cellCorner = new Vector3(
            _gridOrigin.x + cell.x * _tileSize,
            _gridOrigin.y + cell.y * _tileSize,
            0f
        );
        float checkRadius = _tileSize * 0.6f;

        // Zoek alle decoraties in de TileGrid parent
        Transform gridTransform = _tileGrid.transform;
        for (int i = gridTransform.childCount - 1; i >= 0; i--)
        {
            Transform child = gridTransform.GetChild(i);
            
            // Check of het een decoratie is op basis van de naam
            if (child.name.Contains("Decoration"))
            {
                Vector3 childPos = child.position;
                float distance = Vector2.Distance(
                    new Vector2(cellCorner.x, cellCorner.y),
                    new Vector2(childPos.x, childPos.y)
                );

                if (distance < checkRadius)
                {
                    Object.Destroy(child.gameObject);
                }
            }
        }
    }

    private bool TryWorldToCell(Vector3 worldPosition, out Vector2Int cell)
    {
        Vector2 local = new Vector2(worldPosition.x - _gridOrigin.x, worldPosition.y - _gridOrigin.y);

        int x = Mathf.RoundToInt(local.x / _tileSize);
        int y = Mathf.RoundToInt(local.y / _tileSize);

        cell = new Vector2Int(x, y);
        return x >= 0 && x < _gridSize.x && y >= 0 && y < _gridSize.y;
    }

    private Vector3 CellToWorld(Vector2Int cell)
    {
        return new Vector3(
            _gridOrigin.x + cell.x * _tileSize,
            _gridOrigin.y + cell.y * _tileSize,
            -1f
        );
    }
}
