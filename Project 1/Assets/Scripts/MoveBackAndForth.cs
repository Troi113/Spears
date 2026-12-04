using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Slides a kinematic Rigidbody between its start position and start + moveOffset
// Used by moving platforms, crushers and moving targets
public class MoveBackAndForth : MonoBehaviour
{
    public Vector3 moveOffset = new Vector3(4, 0, 0);
    public float tripTime = 2.0f;
    public float startDelay;
    public Vector3 velocity;

    private Rigidbody moverRb;
    private Vector3 startPos;

    // Start is called before the first frame update
    void Start()
    {
        moverRb = GetComponent<Rigidbody>();
        startPos = transform.position;
    }

    void FixedUpdate()
    {
        // PingPong goes 0 -> 1 -> 0 over and over
        float progress = Mathf.PingPong((Time.timeSinceLevelLoad + startDelay) / tripTime, 1);
        progress = Mathf.SmoothStep(0, 1, progress);
        Vector3 nextPos = startPos + moveOffset * progress;

        velocity = (nextPos - moverRb.position) / Time.fixedDeltaTime;
        moverRb.MovePosition(nextPos);
    }

    private void OnDisable()
    {
        velocity = Vector3.zero;
    }
}
