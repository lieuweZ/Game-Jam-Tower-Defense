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
    public Vector2 GridOrigin => Vector2.zero;

    private void Start()
    {
        // Controleer dat alles toegewezen is
        if (_groundTile == null || _cam == null)
        {
            Debug.LogError("Assign all references in the Inspector!");
            return;
        }

        GenerateGrid();
        Decoration.PlaceDecorations(_decorations, _width, _height, _tileSize, this.transform);
    }

    private void GenerateGrid()
    {
        // Een normale grid bestaat uit 4 kwadranten (2x2)
        // Elk kwadrant bevat een gelijk deel van de totale grid
        int halfWidth = _width / 2;
        int halfHeight = _height / 2;

        // Loop over 4 kwadranten (2x2 raster)
        for (int gridX = 0; gridX < 2; gridX++)
        {
            for (int gridY = 0; gridY < 2; gridY++)
            {
                int xOffset = gridX * halfWidth;
                int yOffset = gridY * halfHeight;

                for (int x = 0; x < halfWidth; x++)
                {
                    for (int y = 0; y < halfHeight; y++)
                    {
                        // Plaats alleen ground tiles
                        Vector3 spawnPosition = new Vector3(
                            (x + xOffset) * _tileSize,
                            (y + yOffset) * _tileSize,
                            0
                        );

                        Tile spawnedTile = Instantiate(
                            _groundTile,
                            spawnPosition,
                            Quaternion.identity,
                            this.transform  // Zet als child van TileGrid
                        );

                        spawnedTile.name = $"Grid{gridX}{gridY}_Tile_{x}_{y}";
                    }
                }
            }
        }

        _cam.position = new Vector3(_width / 2f - 0.5f, _height / 2f - 0.5f, -10);
    }
}