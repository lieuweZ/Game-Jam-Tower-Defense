using System;

[Serializable]
public class WaveSettings
{
    public int TotalEnemies = 10;
    public float Duration = 10f;
    public EnemySettings[] _enemies;
}
