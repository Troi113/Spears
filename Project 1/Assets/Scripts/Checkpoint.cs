using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Marks where the player comes back after falling
public class Checkpoint : MonoBehaviour
{
    public bool isActivated;
    public Transform respawnPoint;
    public GameObject flag;
    public Material activeMaterial;

    // Called by the player the first time they walk through
    public void Activate()
    {
        isActivated = true;
        flag.GetComponent<Renderer>().material = activeMaterial;
    }
}
