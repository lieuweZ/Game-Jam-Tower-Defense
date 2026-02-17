using UnityEngine;

[CreateAssetMenu(menuName = "Upgrades/Upgrade")]
public class UpgradeDefinition : ScriptableObject
{
    public string upgradeName;
    public UpgradeType type;

    public int maxLevel = 5;
    public int[] costs;

    public float damageAdd;
    public float rangeAdd;
    public float fireRateAdd;

    public int healthAdd;
}