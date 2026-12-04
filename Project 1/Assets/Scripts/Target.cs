using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A bullseye switch. Hit it with a spear to activate it (gates check isHit)
public class Target : MonoBehaviour
{
    public bool isHit;
    public int pointValue = 100;
    public Renderer[] ringRenderers;
    public Material hitMaterial;
    public ParticleSystem hitParticle;
    public AudioClip hitSound;

    private GameManager gameManager;
    private AudioSource targetAudio;

    // Start is called before the first frame update
    void Start()
    {
        gameManager = GameObject.Find("Game Manager").GetComponent<GameManager>();
        targetAudio = GetComponent<AudioSource>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Spear") && !isHit)
        {
            isHit = true;

            // Turn the rings green
            for (int i = 0; i < ringRenderers.Length; i++)
            {
                ringRenderers[i].material = hitMaterial;
            }

            Instantiate(hitParticle, collision.contacts[0].point, hitParticle.transform.rotation);
            targetAudio.PlayOneShot(hitSound, 1.0f);
            gameManager.UpdateScore(pointValue);

            // A moving target stops once it has been hit
            MoveBackAndForth mover = GetComponent<MoveBackAndForth>();
            if (mover != null)
            {
                mover.enabled = false;
            }
        }
    }
}
