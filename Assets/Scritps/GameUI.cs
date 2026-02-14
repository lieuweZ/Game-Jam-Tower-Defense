using System;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [SerializeField] private Text _fpsText;
    [SerializeField] private Text _enemyCountText;
    [SerializeField] private EnemySpawner _enemySpawner;
    [SerializeField] private float _fpsUpdateInterval = 0.5f;
    
    private float _fpsTimer = 0f;
    private int _frameCount = 0;
    private float _fps = 0f;

    void Awake()
    {
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
    }

    private void Update()
    {
        UpdateFPS();
        UpdateEnemyCount();
    }

    private void UpdateFPS()
    {
        _frameCount++;
        _fpsTimer += Time.unscaledDeltaTime;

        if (_fpsTimer >= _fpsUpdateInterval)
        {
            _fps = _frameCount / _fpsTimer;
            _frameCount = 0;
            _fpsTimer = 0f;

            if (_fpsText != null)
            {
                _fpsText.text = $"FPS: {_fps:F0}";
            }
        }
    }

    private void UpdateEnemyCount()
    {
        if (_enemyCountText != null && _enemySpawner != null)
        {
            _enemyCountText.text = $"{_enemySpawner.CurrentEnemyCount}";
        }
    }
}
