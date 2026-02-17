using System.Collections.Generic;
using UnityEngine;

public class BulletPool : MonoBehaviour
{
    public static BulletPool Instance;

    public GameObject bulletPrefab;
    public int poolSize = 30;

    private List<GameObject> pool = new List<GameObject>();

    void Awake()
    {
        Instance = this;

        // Fill the pool with inactive bullets on startup
        for (int i = 0; i < poolSize; i++)
        {
            GameObject bullet = Instantiate(bulletPrefab);
            bullet.SetActive(false);
            pool.Add(bullet);
        }
    }

    // Set bullet from pool active and return it
    public GameObject GetBullet()
    {
        foreach (GameObject bullet in pool)
        {
            if (!bullet.activeSelf)
            {
                bullet.SetActive(true);
                return bullet;
            }
        }
        return null;
    }

    // Put bullet back in pool
    public void ReturnBullet(GameObject bullet)
    {
        bullet.SetActive(false);
    }
}
