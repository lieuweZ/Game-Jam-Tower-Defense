using UnityEngine;
using UnityEngine.UI;

public class UpgradePanel : MonoBehaviour
{
    public static UpgradePanel Instance { get; private set; }

    [SerializeField] private GameObject _panel;
    [SerializeField] private Button _toggleButton;

    public bool IsActive => _panel != null && _panel.activeSelf;

    private void Awake()
    {
        Instance = this;
        _panel.SetActive(false);

        if (_toggleButton != null)
            _toggleButton.onClick.AddListener(Toggle);
    }

    public void Show()
    {
        _panel.SetActive(true);
    }

    public void Hide()
    {
        _panel.SetActive(false);
    }

    public void Toggle()
    {
        _panel.SetActive(!_panel.activeSelf);
    }
}