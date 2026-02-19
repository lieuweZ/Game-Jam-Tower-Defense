using UnityEngine;

public static class Decoration
{
    /// <summary>
    /// Plaatst decoraties op de grid
    /// </summary>
    public static void PlaceDecorations(DecorationData[] decorations, int width, int height, float tileSize, Transform parent = null, Vector2 gridOffset = default)
    {
        if (decorations == null || decorations.Length == 0) return;

        // Loop door alle grid posities en plaats random decoraties
        // Begin bij 1 en eindig bij width/height - 1 om de randen vrij te houden
        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                // Skip de centrale tiles waar de CentralTower staat
                if (IsCentralTowerCell(x, y, width, height))
                    continue;
                
                // Probeer elke decoratie type te plaatsen
                foreach (DecorationData decoration in decorations)
                {
                    if (decoration.sprite == null) continue;

                    // Random kans om deze decoratie te plaatsen
                    if (Random.value < decoration.spawnChance)
                    {
                        CreateDecoration(decoration, x, y, tileSize, parent, gridOffset);
                        
                        // Stop na de eerste geplaatste decoratie op deze positie
                        break;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Maakt een decoratie GameObject aan op de opgegeven positie
    /// </summary>
    private static void CreateDecoration(DecorationData decoration, int x, int y, float tileSize, Transform parent = null, Vector2 gridOffset = default)
    {
        // Maak een GameObject met SpriteRenderer voor de decoratie
        GameObject decorationObj = new GameObject($"{decoration.name}_{x}_{y}");
        
        // Zet als child van parent indien opgegeven
        if (parent != null)
        {
            decorationObj.transform.SetParent(parent);
        }
        
        // Positioneer in de linkeronderhoek van de tile, gecentreerd rond (0,0)
        decorationObj.transform.position = new Vector3(
            x * tileSize + gridOffset.x,
            y * tileSize + gridOffset.y,
            0f
        );

        // Voeg SpriteRenderer toe en stel sprite in
        SpriteRenderer renderer = decorationObj.AddComponent<SpriteRenderer>();
        renderer.sprite = decoration.sprite;
        renderer.sortingOrder = 0; // Zelfde als tiles, zodat enemies (met hoge renderQueue) erboven renderen
    }
    
    /// <summary>
    /// Checkt of een cel in het centrum is waar de CentralTower staat
    /// </summary>
    public static bool IsCentralTowerCell(int x, int y, int width, int height)
    {
        // Voor een even grid size (bijv. 4x4): de middelste 2x2 tiles
        // Voor een oneven grid size (bijv. 5x5): de middelste 1 tile
        int halfWidth = width / 2;
        int halfHeight = height / 2;
        
        if (width % 2 == 0) // Even width
        {
            // Centrale 2 kolommen zijn index halfWidth-1 en halfWidth
            bool isInCenterX = (x == halfWidth - 1 || x == halfWidth);
            bool isInCenterY = (y == halfHeight - 1 || y == halfHeight);
            return isInCenterX && isInCenterY;
        }
        else // Oneven width
        {
            return x == halfWidth && y == halfHeight;
        }
    }
}
