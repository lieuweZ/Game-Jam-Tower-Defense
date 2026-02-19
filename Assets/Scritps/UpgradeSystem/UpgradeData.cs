using System.Collections.Generic;
using System.Linq;

public static class UpgradeData
{
    public static readonly Dictionary<string, UpgradeDefinition> Upgrades = new()
    {
        ["TowerHealth"] = new UpgradeDefinition
        {
            upgradeName = "TowerHealth",
            type = UpgradeType.TowerHealth,
            maxLevel = 5,
            costs = new[] { 50, 100, 200, 400, 800 },
            healthAdd = 25
        },
        ["TowerFireRate"] = new UpgradeDefinition
        { 
            upgradeName = "TowerFireRate",
            type = UpgradeType.Tower,
            maxLevel = 10,
            costs = new[] { 20, 40, 60, 80, 100, 130, 160, 200, 250, 300 },
            fireRateAdd = 2f    
        },
        ["Heal"] = new UpgradeDefinition
        {
            upgradeName = "Heal",
            type = UpgradeType.Heal,
            maxLevel = 999,
            costs = Enumerable.Repeat(500, 999).ToArray(),
            healthAdd = 50      
        }
    };
}