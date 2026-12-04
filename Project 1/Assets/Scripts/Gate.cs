using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Opens when every target in the list has been hit
public class Gate : MonoBehaviour
{
    public Target[] targets;
    public GameObject door;
    public float openDistance = 4.2f;
    public float openSpeed = 3.5f;
    public bool isOpen;
    public AudioClip openSound;

    private AudioSource gateAudio;
    private float distanceMoved;

    // Start is called before the first frame update
    void Start()
    {
        gateAudio = GetComponent<AudioSource>();
    }

    // Update is called once per frame
    void Update()
    {
        if (!isOpen && AllTargetsHit())
        {
            isOpen = true;
            gateAudio.PlayOneShot(openSound, 1.0f);
        }

        // Slide the door down into the ground
        if (isOpen && distanceMoved < openDistance)
        {
            door.transform.Translate(Vector3.down * openSpeed * Time.deltaTime);
            distanceMoved += openSpeed * Time.deltaTime;
        }
    }

    bool AllTargetsHit()
    {
        for (int i = 0; i < targets.Length; i++)
        {
            if (!targets[i].isHit)
            {
                return false;
            }
        }
        return true;
    }
}
