using UnityEngine;

public class UpgradeTester : MonoBehaviour
{
    public UpgradeManager manager;
    public UpgradeDefinition upgrade;
    public TowerStats tower;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.U))
        {
            manager.BuyUpgrade(upgrade, tower);
        }
    }
}