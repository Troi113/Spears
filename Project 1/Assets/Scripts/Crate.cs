using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Blocks the path until a spear smashes it
public class Crate : MonoBehaviour
{
    public int pointValue = 25;
    public ParticleSystem explosionParticle;

    private GameManager gameManager;

    // Start is called before the first frame update
    void Start()
    {
        gameManager = GameObject.Find("Game Manager").GetComponent<GameManager>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Spear"))
        {
            Instantiate(explosionParticle, transform.position + Vector3.up, explosionParticle.transform.rotation);
            gameManager.UpdateScore(pointValue);
            Destroy(gameObject);
        }
    }
}
