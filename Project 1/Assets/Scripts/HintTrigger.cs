using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Shows a tutorial hint the first time the player walks in
public class HintTrigger : MonoBehaviour
{
    public string message = "Hint";
    public float duration = 6.0f;

    private GameManager gameManager;
    private bool hasShown;

    // Start is called before the first frame update
    void Start()
    {
        gameManager = GameObject.Find("Game Manager").GetComponent<GameManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !hasShown)
        {
            hasShown = true;
            gameManager.ShowHint(message, duration);
        }
    }
}
