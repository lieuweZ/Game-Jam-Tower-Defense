using UnityEngine;

[System.Serializable]
public class DecorationData
{
    public Sprite sprite;
    [Tooltip("Kans dat deze decoratie spawn (bijv. 0.2 = 20% kans)")]
    [Range(0f, 1f)]
    public float spawnChance = 0.2f;
    public string name = "Decoration";
}
