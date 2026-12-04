using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Rotating bar obstacle
public class Spinner : MonoBehaviour
{
    public float rotationSpeed = 90.0f;

    private Rigidbody spinnerRb;

    // Start is called before the first frame update
    void Start()
    {
        spinnerRb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        Quaternion turn = Quaternion.Euler(0, rotationSpeed * Time.fixedDeltaTime, 0);
        spinnerRb.MoveRotation(spinnerRb.rotation * turn);
    }
}
