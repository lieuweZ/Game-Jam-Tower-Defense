using UnityEngine;

public static class Decoration
{
    /// <summary>
    /// Plaatst decoraties op de grid
    /// </summary>
    public static void PlaceDecorations(DecorationData[] decorations, int width, int height, float tileSize, Transform parent = null)
    {
        if (decorations == null || decorations.Length == 0) return;

        // Loop door alle grid posities en plaats random decoraties
        // Begin bij 1 en eindig bij width/height - 1 om de randen vrij te houden
        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                // Probeer elke decoratie type te plaatsen
                foreach (DecorationData decoration in decorations)
                {
                    if (decoration.sprite == null) continue;

                    // Random kans om deze decoratie te plaatsen
                    if (Random.value < decoration.spawnChance)
                    {
                        CreateDecoration(decoration, x, y, tileSize, parent);
                        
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
    private static void CreateDecoration(DecorationData decoration, int x, int y, float tileSize, Transform parent = null)
    {
        // Maak een GameObject met SpriteRenderer voor de decoratie
        GameObject decorationObj = new GameObject($"{decoration.name}_{x}_{y}");
        
        // Zet als child van parent indien opgegeven
        if (parent != null)
        {
            decorationObj.transform.SetParent(parent);
        }
        
        // Positioneer in het midden van de tile, iets hoger (z = -0.1)
        decorationObj.transform.position = new Vector3(
            x * tileSize + tileSize / 2f,
            y * tileSize + tileSize / 2f,
            -0.1f
        );

        // Voeg SpriteRenderer toe en stel sprite in
        SpriteRenderer renderer = decorationObj.AddComponent<SpriteRenderer>();
        renderer.sprite = decoration.sprite;
        renderer.sortingOrder = 1; // Zorg dat decoraties boven tiles worden getekend
    }
}
