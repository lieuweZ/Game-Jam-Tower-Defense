using UnityEngine;

public class TileGrid : MonoBehaviour
{
    [Header("Grid Settings")]
    [SerializeField] private int _width;
    [SerializeField] private int _height;

    [Header("Tile Prefabs")]
    [SerializeField] private Tile _groundTile;
    [SerializeField] private Tile _treeTile;

    [Header("Camera")]
    [SerializeField] private Transform _cam;

    private void Start()
    {
        // Controleer dat alles toegewezen is
        if (_groundTile == null || _treeTile == null || _cam == null)
        {
            Debug.LogError("Assign all references in the Inspector!");
            return;
        }

        GenerateGrid();
    }

    private void GenerateGrid()
    {
        int halfWidth = _width / 2;
        int halfHeight = _height / 2;

        // Loop over 4 kwadranten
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
                        Tile randomTile = Random.Range(0, 6) == 3 ? _treeTile : _groundTile;

                        Tile spawnedTile = Instantiate(
                            randomTile,
                            new Vector3(x + xOffset, y + yOffset, 0),
                            Quaternion.identity
                        );

                        spawnedTile.name = $"Grid{gridX}{gridY}_Tile_{x}_{y}";
                    }
                }
            }
        }

        // Positioneer camera in het midden van de volledige grid
        _cam.position = new Vector3(_width / 2f - 0.5f, _height / 2f - 0.5f, -10);
    }
}