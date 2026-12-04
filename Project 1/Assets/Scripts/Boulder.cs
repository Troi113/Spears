using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Rolling hazard. Starts rolling when the pool enables it and breaks when a spear hits it
public class Boulder : MonoBehaviour
{
    public float speed = 6.0f;
    public float lifeTime = 4.0f;
    public float lowerBound = -3.0f;
    public int pointValue = 10;
    public ParticleSystem explosionParticle;

    private Rigidbody boulderRb;
    private GameManager gameManager;
    private float timer;

    // Awake is used instead of Start because pooled objects start rolling the moment they are enabled
    void Awake()
    {
        boulderRb = GetComponent<Rigidbody>();
        gameManager = GameObject.Find("Game Manager").GetComponent<GameManager>();
    }

    // Called every time the pool hands this boulder out
    void OnEnable()
    {
        boulderRb.linearVelocity = transform.forward * speed;
        boulderRb.angularVelocity = Vector3.zero;
        timer = lifeTime;
    }

    // Update is called once per frame
    void Update()
    {
        // Crumble after rolling for a while
        timer -= Time.deltaTime;
        if (timer < 0)
        {
            Instantiate(explosionParticle, transform.position, explosionParticle.transform.rotation);
            gameObject.SetActive(false);
        }

        // Go back to the pool if it falls off the course
        if (transform.position.y < lowerBound)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Spear"))
        {
            Instantiate(explosionParticle, transform.position, explosionParticle.transform.rotation);
            gameManager.UpdateScore(pointValue);
            gameObject.SetActive(false);
        }
    }
}
