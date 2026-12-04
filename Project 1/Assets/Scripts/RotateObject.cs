using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Spins and bobs an object (gems, hearts, the goal crystal)
public class RotateObject : MonoBehaviour
{
    public float rotationSpeed = 90.0f;
    public float bobHeight = 0.15f;
    public float bobSpeed = 2.0f;

    private Vector3 startPos;

    // Start is called before the first frame update
    void Start()
    {
        startPos = transform.localPosition;
    }

    // Update is called once per frame
    void Update()
    {
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        transform.localPosition = startPos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
    }
}
