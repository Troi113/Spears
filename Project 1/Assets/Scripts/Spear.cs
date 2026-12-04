using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The projectile. Flies forward when enabled, then sticks or goes back to the pool
public class Spear : MonoBehaviour
{
    public float speed = 24.0f;
    public float flyTime = 2.5f;
    public float stuckTime = 1.5f;
    public ParticleSystem hitParticle;

    private Rigidbody spearRb;
    private Collider spearCollider;
    private TrailRenderer trail;
    private Collider playerCollider;
    private Quaternion flyRotation;
    private float timer;
    private bool isFlying;

    // Awake is used instead of Start because pooled objects are launched the moment they are enabled
    void Awake()
    {
        spearRb = GetComponent<Rigidbody>();
        spearCollider = GetComponent<Collider>();
        trail = GetComponentInChildren<TrailRenderer>();
        playerCollider = GameObject.Find("Player").GetComponent<Collider>();
    }

    // Called every time the pool hands this spear out
    void OnEnable()
    {
        flyRotation = transform.rotation;
        spearCollider.enabled = true;
        spearRb.isKinematic = false;
        Physics.IgnoreCollision(spearCollider, playerCollider, true);
        spearRb.linearVelocity = transform.forward * speed;
        timer = flyTime;
        isFlying = true;
        trail.Clear();
    }

    // Update is called once per frame
    void Update()
    {
        // Go back to the pool when time runs out
        timer -= Time.deltaTime;
        if (timer < 0)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isFlying)
        {
            return;
        }

        isFlying = false;
        Vector3 hitPosition = collision.contacts[0].point;
        Instantiate(hitParticle, hitPosition, hitParticle.transform.rotation);

        if (collision.rigidbody == null && !collision.gameObject.CompareTag("Crate"))
        {
            // Stick into walls and floors for a moment
            spearRb.isKinematic = true;
            spearCollider.enabled = false;
            transform.position = hitPosition - flyRotation * Vector3.forward * 0.6f;
            transform.rotation = flyRotation;
            timer = stuckTime;
        }
        else
        {
            // Hit something that moves or breaks - disappear on the next frame
            timer = 0;
        }
    }
}
