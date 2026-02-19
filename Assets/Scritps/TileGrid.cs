using UnityEngine;

public class TileGrid : MonoBehaviour
{
    [Header("Grid Settings")]
    [SerializeField] private int _width = 4;
    [SerializeField] private int _height = 4;
    [Tooltip("Grootte van elke tile (breed en hoog)")]
    [SerializeField] private float _tileSize = 1f;

    [Header("Tile Prefabs")]
    [SerializeField] private Tile _groundTile;

    [Header("Decorations")]
    [SerializeField] private DecorationData[] _decorations;

    [Header("Camera")]
    [SerializeField] private Transform _cam;

    public int Width => _width;
    public int Height => _height;
    public float TileSize => _tileSize;
    // GridOrigin is de linkeronderhoek van de grid (voor gecentreerde grid)
    public Vector2 GridOrigin => new Vector2(
        -(_width * _tileSize) / 2f + _tileSize / 2f,
        -(_height * _tileSize) / 2f + _tileSize / 2f
    );

    private void Start()
    {
        // Controleer dat alles toegewezen is
        if (_groundTile == null || _cam == null)
        {
            Debug.LogError("Assign all references in the Inspector!");
            return;
        }

        GenerateGrid();
        
        // Bereken dezelfde offset voor decoraties
        float offsetX = -(_width * _tileSize) / 2f + _tileSize / 2f;
        float offsetY = -(_height * _tileSize) / 2f + _tileSize / 2f;
        Vector2 gridOffset = new Vector2(offsetX, offsetY);
        
        Decoration.PlaceDecorations(_decorations, _width, _height, _tileSize, this.transform, gridOffset);
    }

    private void GenerateGrid()
    {
        // Bereken de offset om de grid te centreren rond (0,0)
        float offsetX = -(_width * _tileSize) / 2f + _tileSize / 2f;
        float offsetY = -(_height * _tileSize) / 2f + _tileSize / 2f;

        // Loop over de hele grid
        for (int x = 0; x < _width; x++)
        {
            for (int y = 0; y < _height; y++)
            {
                // Bereken de positie gecentreerd rond (0,0)
                Vector3 spawnPosition = new Vector3(
                    x * _tileSize + offsetX,
                    y * _tileSize + offsetY,
                    0
                );

                Tile spawnedTile = Instantiate(
                    _groundTile,
                    spawnPosition,
                    Quaternion.identity,
                    this.transform  // Zet als child van TileGrid
                );

                spawnedTile.name = $"Tile_{x}_{y}";
            }
        }

        // Camera nu gecentreerd op (0,0)
        _cam.position = new Vector3(0, 0, -10);
    }
}