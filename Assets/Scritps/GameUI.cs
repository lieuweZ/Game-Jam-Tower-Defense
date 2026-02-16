using System;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [SerializeField] private Text _fpsText;
    [SerializeField] private Text _enemyCountText;
    [SerializeField] private EnemyManager _enemyManager;
    [SerializeField] private float _fpsUpdateInterval = 0.5f;
    
    private float _fpsTimer = 0f;
    private int _frameCount = 0;
    private float _fps = 0f;

    private void Update()
    {
        UpdateFPS();
        UpdateEnemyCount();
    }

    private void UpdateFPS()
    {
        _frameCount++;
        _fpsTimer += Time.unscaledDeltaTime;

        if (!(_fpsTimer >= _fpsUpdateInterval)) 
            return;
        
        _fps = _frameCount / _fpsTimer;
        _frameCount = 0;
        _fpsTimer = 0f;

        _fpsText.text = $"FPS: {_fps:F0}";
    }

    private void UpdateEnemyCount()
    {
        _enemyCountText.text = $"{_enemyManager.CurrentEnemyCount}";
    }
}
