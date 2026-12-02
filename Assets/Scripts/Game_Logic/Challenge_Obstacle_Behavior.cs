using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Challenge_Obstacle_Behavior : MonoBehaviour
{
    [SerializeField]
    private float left;
    [SerializeField]
    private float right;
    [SerializeField]
    private float speed;

    private Vector3 target;
    void Start()
    {
        target = transform.position;
        target.x = left;
    }

    void FixedUpdate()
    {
        if (transform.position.x >= right)
            target.x = left;
        else if(transform.position.x <= left)
            target.x = right;

        transform.position = Vector3.MoveTowards(transform.position, target, speed);
    }
}
