using System.Collections.Generic;

public static class UpgradeData
{
    public static readonly Dictionary<string, UpgradeDefinition> Upgrades = new()
    {
        ["TowerHealth"] = new UpgradeDefinition
        {
            upgradeName = "TowerHealth",
            type = UpgradeType.TowerHealth,
            maxLevel = 5,
            costs = new[] { 10, 20, 30, 40, 50 },
            healthAdd = 25
        },
        ["TowerDamage"] = new UpgradeDefinition
        {
            upgradeName = "TowerDamage",
            type = UpgradeType.Tower,
            maxLevel = 5,
            costs = new[] { 15, 30, 50, 75, 100 },
            damageAdd = 10f
        },
        ["TowerFireRate"] = new UpgradeDefinition
        {
            upgradeName = "TowerFireRate",
            type = UpgradeType.Tower,
            maxLevel = 10,
            costs = new[] { 20, 40, 60, 80, 100, 130, 160, 200, 250, 300 },
            fireRateAdd = 2f
        }
    };
}