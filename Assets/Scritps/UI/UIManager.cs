using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [SerializeField]
    private CentralTower _centralTower;
    [SerializeField]
    private EnemyManager _enemyManager;

    public GameObject _gameOverPanel;
    public GameObject _winPanel;

    private bool _isGameOver = false;

    [Header("Wave & Enemy UI")]
    [SerializeField] private Text _waveText;
    [SerializeField] private Text _enemyText;

    private void OnEnable()
    {
        _centralTower.OnDeath += ShowGameOverPanel;
        _enemyManager.OnAllWavesCompleted += ShowWinPanel;
        _enemyManager.OnWaveStarted += UpdateWaveText;
    }
    private void OnDisable()
    {
        _centralTower.OnDeath -= ShowGameOverPanel;
        _enemyManager.OnAllWavesCompleted -= ShowWinPanel;
        _enemyManager.OnWaveStarted -= UpdateWaveText;
    }

    private void UpdateWaveText(int waveIndex)
    {
        if (_waveText != null)
            _waveText.text = $"Wave: {waveIndex + 1:00}";
    }

    private void UpdateEnemyText()
    {
        if (_enemyText != null)
            _enemyText.text = $"Enemies: {_enemyManager.CurrentEnemyCount}";
    }

    private void Update()
    {
        UpdateEnemyText();
    }

    private void ShowGameOverPanel()
    {
        _isGameOver = true;
        Time.timeScale = 0f;
        Debug.Log("ShowGameOverPanel called");
        _gameOverPanel.SetActive(true);
        _winPanel.SetActive(false);
    }

    private void ShowWinPanel()
    {
        if (_isGameOver)
            return;
        Time.timeScale = 0f;
        _gameOverPanel.SetActive(false);
        _winPanel.SetActive(true);
    }
}
