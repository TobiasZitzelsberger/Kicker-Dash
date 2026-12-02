using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy_Defense_AI : MonoBehaviour
{
    [SerializeField]
    private List<GameObject> enemies;
    [SerializeField]
    private GameObject ball;

    [SerializeField]
    private float left;
    [SerializeField]
    private float right;
    [SerializeField]
    private float movement_speed;
    [SerializeField]
    private Quaternion forward_rotation;
    [SerializeField]
    private Quaternion backwards_rotation;
    [SerializeField]
    private Quaternion normal_rotation;
    [SerializeField]
    private float turningRate = 60f;

    private Rigidbody rb;

    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, 0, 0);
        movement_speed *= GameVariables.difficulty;
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 pos1 = transform.position;
        Vector3 pos2 = transform.position;
        pos2.x = ball.transform.position.x;
        pos2.x -= 3f;
        if (pos2.x < left) 
            pos2.x += 6f;
        //Move to x position of ball
        if (pos2.x < right && pos2.x > left)
            transform.position = Vector3.MoveTowards(pos1, pos2, Time.deltaTime * movement_speed); 
        else if (pos2.x > right)
        {
            pos2.x = right;
            transform.position = Vector3.MoveTowards(pos1, pos2, Time.deltaTime * movement_speed);
        }
        else if (pos2.x < left)
        {
            pos2.x = left;
        }
        
        if (transform.position.z < ball.transform.position.z - 1.0f) //rotate to to 90 degree position if ball is in behind
        {
            rb.constraints = RigidbodyConstraints.None;
            rb.constraints = RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezePositionY;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, forward_rotation, turningRate * Time.deltaTime);
        }
        else if (transform.position.z > ball.transform.position.z + 3.5f) //rotate to upright position if ball is in front
        {
            rb.constraints = RigidbodyConstraints.None;
            rb.constraints = RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezePositionY;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, normal_rotation, turningRate * Time.deltaTime);
        }
    }

    void FixedUpdate()
    {
        foreach (GameObject o in enemies)
        {
            float distance = Vector3.Distance(ball.transform.position, o.transform.position);
            if (distance < 3.15F && transform.position.z > ball.transform.position.z - 2.0f)  //Add torque when ball is in reach
            {
                rb.constraints = RigidbodyConstraints.None;
                rb.constraints = RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezePositionY;
                Vector3 t = new Vector3(-800 * GameVariables.difficulty, 0, 0);
                rb.AddRelativeTorque(t);
            }
            else if (rb.rotation.x < 0.05f && rb.rotation.x > -0.05f) //lock rotation after ball is gone
            {
                
                rb.constraints = RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ;
            }
        }
    }
}
