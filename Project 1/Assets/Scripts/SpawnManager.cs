using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Spawns boulders from the pool at random positions along its X axis
public class SpawnManager : MonoBehaviour
{
    public ObjectPool boulderPool;
    public float startDelay = 1.0f;
    public float spawnInterval = 2.2f;
    public float spawnRangeX = 3.5f;

    // Start is called before the first frame update
    void Start()
    {
        InvokeRepeating("SpawnBoulder", startDelay, spawnInterval);
    }

    void SpawnBoulder()
    {
        GameObject boulder = boulderPool.GetPooledObject();
        if (boulder != null)
        {
            Vector3 spawnPos = transform.position + transform.right * Random.Range(-spawnRangeX, spawnRangeX);
            boulder.transform.position = spawnPos;
            boulder.transform.rotation = transform.rotation;
            boulder.SetActive(true);
        }
    }
}
