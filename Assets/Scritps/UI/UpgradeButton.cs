using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeButton : MonoBehaviour
{
    [SerializeField] private string _upgradeName;
    [SerializeField] private Button _button;
    [SerializeField] private TextMeshProUGUI _buttonText;

    private UpgradeDefinition _upgrade;

    private void Start()
    {
        _button.onClick.AddListener(OnUpgradeButtonPressed);

        if (UpgradeData.Upgrades.TryGetValue(_upgradeName, out _upgrade))
        {
            UpdateButtonText();
        }
    }

    private void UpdateButtonText()
    {
        if (_buttonText == null || _upgrade == null) return;

        int currentLevel = UpgradeManager.Instance != null 
            ? UpgradeManager.Instance.GetLevel(_upgrade) 
            : 0;

        int cost = currentLevel < _upgrade.costs.Length 
            ? _upgrade.costs[currentLevel] 
            : 0;

        string displayName = _upgradeName.Replace("Tower", "");

        _buttonText.text = $"{currentLevel}/{_upgrade.maxLevel} Upgrade {displayName}\n{cost} diamonds";
    }

    public void OnUpgradeButtonPressed()
    {
        if (_upgrade == null) return;

        if (UpgradeManager.Instance == null) return;

        UpgradeManager.Instance.BuyUpgrade(_upgrade);
        UpdateButtonText();
    }
}   