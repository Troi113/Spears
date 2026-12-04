using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Swinging hammer obstacle. This object's position is the top of the swing
public class Pendulum : MonoBehaviour
{
    public float swingAngle = 55.0f;
    public float swingSpeed = 2.2f;
    public float startOffset;

    private Rigidbody pendulumRb;
    private Quaternion startRotation;

    // Start is called before the first frame update
    void Start()
    {
        pendulumRb = GetComponent<Rigidbody>();
        startRotation = transform.rotation;
    }

    void FixedUpdate()
    {
        float angle = swingAngle * Mathf.Sin(Time.timeSinceLevelLoad * swingSpeed + startOffset);
        pendulumRb.MoveRotation(startRotation * Quaternion.Euler(0, 0, angle));
    }
}
