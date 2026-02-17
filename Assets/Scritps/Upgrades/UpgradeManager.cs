using UnityEngine;
using System.Collections.Generic;

public class UpgradeManager : MonoBehaviour
{
    public Currency currency;

    private Dictionary<string, int> levels = new Dictionary<string, int>();

    public void BuyUpgrade(UpgradeDefinition upgrade, TowerStats tower)
    {
        int level = GetLevel(upgrade);

        if (level >= upgrade.maxLevel)
        {
            Debug.Log("Max level bereikt");
            return;
        }

        if (upgrade.costs == null || upgrade.costs.Length <= level)
        {
            Debug.Log("Costs zijn niet goed ingevuld");
            return;
        }

        int cost = upgrade.costs[level];

        if (!currency.Spend(cost))
        {
            Debug.Log("Niet genoeg gold");
            return;
        }

        levels[upgrade.upgradeName] = level + 1;

        ApplyUpgrade(upgrade, tower);

        Debug.Log("Upgrade gekocht: " + upgrade.upgradeName + " level " + (level + 1));
    }

    private int GetLevel(UpgradeDefinition upgrade)
    {
        if (!levels.ContainsKey(upgrade.upgradeName))
            levels.Add(upgrade.upgradeName, 0);

        return levels[upgrade.upgradeName];
    }

    private void ApplyUpgrade(UpgradeDefinition upgrade, TowerStats tower)
    {
        if (upgrade.type == UpgradeType.Tower)
        {
            tower.AddDamage(upgrade.damageAdd);
            tower.AddRange(upgrade.rangeAdd);
            tower.AddFireRate(upgrade.fireRateAdd);
        }
    }
}