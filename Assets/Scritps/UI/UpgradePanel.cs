using UnityEngine;

public class UpgradePanel : MonoBehaviour
{
    public static UpgradePanel Instance { get; private set; }

    [SerializeField] private GameObject _panel;

    private void Awake()
    {
        Instance = this;
        _panel.SetActive(false);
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