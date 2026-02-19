using UnityEngine;

public class UIManager : MonoBehaviour
{
    [SerializeField]
    private CentralTower _centralTower;
    [SerializeField]
    private EnemyManager _enemyManager;

    public GameObject _gameOverPanel;

    public GameObject _winPanel;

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
        Debug.Log("ShowGameOverPanel called");
        _gameOverPanel.SetActive(true);
        _winPanel.SetActive(false);
    }

    private void ShowWinPanel()
    {
        _gameOverPanel.SetActive(false);
        _winPanel.SetActive(true);
    }
}
