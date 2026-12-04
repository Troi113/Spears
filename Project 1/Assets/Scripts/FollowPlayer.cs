using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Keeps the camera above and behind the player
public class FollowPlayer : MonoBehaviour
{
    public GameObject player;
    public Vector3 offset = new Vector3(0, 12, -7.5f);

    // LateUpdate runs after the player has moved
    void LateUpdate()
    {
        transform.position = player.transform.position + offset;
    }
}
