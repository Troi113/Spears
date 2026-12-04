using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Spikes that pop up and drop on a timer. They only hurt while they are up
public class SpikeTrap : MonoBehaviour
{
    public GameObject spikes;
    public float startDelay;
    public float downTime = 1.6f;
    public float warningTime = 0.5f;
    public float upTime = 1.1f;
    public float downHeight = -0.55f;
    public float warningHeight = -0.2f;
    public float upHeight = 0.35f;
    public float moveSpeed = 8.0f;

    private Collider spikeCollider;
    private float targetHeight;

    // Start is called before the first frame update
    void Start()
    {
        spikeCollider = spikes.GetComponent<Collider>();
        spikeCollider.enabled = false;
        targetHeight = downHeight;
        StartCoroutine(SpikeRoutine());
    }

    // Update is called once per frame
    void Update()
    {
        // Slide the spikes toward the height the routine asked for
        Vector3 spikePos = spikes.transform.localPosition;
        spikePos.y = Mathf.MoveTowards(spikePos.y, targetHeight, moveSpeed * Time.deltaTime);
        spikes.transform.localPosition = spikePos;
    }

    IEnumerator SpikeRoutine()
    {
        yield return new WaitForSeconds(startDelay);

        while (true)
        {
            // Down and safe
            spikeCollider.enabled = false;
            targetHeight = downHeight;
            yield return new WaitForSeconds(downTime);

            // The tips poke out as a warning
            targetHeight = warningHeight;
            yield return new WaitForSeconds(warningTime);

            // Up and dangerous
            targetHeight = upHeight;
            spikeCollider.enabled = true;
            yield return new WaitForSeconds(upTime);
        }
    }
}
