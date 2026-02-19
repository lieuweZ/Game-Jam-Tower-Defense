using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class UpgradePanel : MonoBehaviour
{
    public static UpgradePanel Instance { get; private set; }

    [SerializeField] private GameObject _panel;
    [SerializeField] private float _lerpDuration = 0.3f;
    [SerializeField] private float _slideOffset = 600f; // Adjust as needed for your canvas size
    private RectTransform _panelRect;
    private Coroutine _slideCoroutine;
    private Vector2 _visiblePosition;
    private Vector2 _hiddenPosition;
    [SerializeField] private Button _toggleButton;

    private Text _buttonText;

    public bool IsActive => _panel != null && _panel.activeSelf;

    private void Awake()
    {
        Instance = this;
        _panel.SetActive(false);
        _panelRect = _panel.GetComponent<RectTransform>();
        // Store the visible position (anchored to middle right)
        _visiblePosition = _panelRect.anchoredPosition;
        // Calculate the hidden position (offscreen to the right)
        _hiddenPosition = new Vector2(_visiblePosition.x + _slideOffset, _visiblePosition.y);
        if (_toggleButton != null)
            _toggleButton.onClick.AddListener(Toggle);
        _buttonText = _toggleButton.GetComponentInChildren<Text>();
    }

    public void Show()
    {
        if (_slideCoroutine != null)
            StopCoroutine(_slideCoroutine);
        _panel.SetActive(true);
        _buttonText.text = "Close Upgrades";
        _slideCoroutine = StartCoroutine(SlidePanel(true));
    }

    public void Hide()
    {
        if (_slideCoroutine != null)
            StopCoroutine(_slideCoroutine);
        _buttonText.text = "Upgrades";
        _slideCoroutine = StartCoroutine(SlidePanel(false));
    }

    public void Toggle()
    {
        if (IsActive)
            Hide();
        else
            Show();
    }

    private IEnumerator SlidePanel(bool show)
    {
        float elapsed = 0f;
        Vector2 start = show ? _hiddenPosition : _visiblePosition;
        Vector2 end = show ? _visiblePosition : _hiddenPosition;
        // Set panel to start position
        _panelRect.anchoredPosition = start;
        while (elapsed < _lerpDuration)
        {
            float t = elapsed / _lerpDuration;
            _panelRect.anchoredPosition = Vector2.Lerp(start, end, t);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        _panelRect.anchoredPosition = end;
        if (!show)
            _panel.SetActive(false);
    }
}