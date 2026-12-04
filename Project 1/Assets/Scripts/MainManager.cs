using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Keeps the score and health alive between scenes (data persistence)
public class MainManager : MonoBehaviour
{
    public static MainManager Instance;

    public int score;
    public int health;
    public int maxHealth = 5;

    private void Awake()
    {
        // Only one MainManager is allowed to exist
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        NewGame();
    }

    // Reset the score and health for a brand new game
    public void NewGame()
    {
        score = 0;
        health = maxHealth;
    }
}
