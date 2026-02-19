using UnityEngine;

public class UIManager : MonoBehaviour
{
    private CentralTower _centralTower;
    private EnemyManager _enemyManager;
    private GameObject _gameOverPanel;
    private GameObject _winPanel;

    private void OnEnable()
    {
        _centralTower.OnDeath += ShowGameOverPanel;
        _enemyManager.OnAllWavesCompleted += ShowWinPanel;
    }
    private void OnDisable()
    {
        _centralTower.OnDeath -= ShowGameOverPanel;
        _enemyManager.OnAllWavesCompleted -= ShowWinPanel;
    }

    private void ShowGameOverPanel()
    {
        _gameOverPanel.SetActive(true);
        _winPanel.SetActive(false);
    }

    private void ShowWinPanel()
    {
        _gameOverPanel.SetActive(false);
        _winPanel.SetActive(true);
    }
}
