using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Enemy_Goalkeeper_AI : MonoBehaviour
{
    [SerializeField]
    private GameObject ball;
    [SerializeField]
    private int kicking_strength;
    [SerializeField]
    private float left;
    [SerializeField]
    private float right;
    [SerializeField]
    private float movement_speed;

    private float distance;

    void Awake()
    {
        // Lets shots, abilities and the "armed" glow see this rod as an opponent rod.
        if (GetComponent<RodVelocityTracker>() == null)
            gameObject.AddComponent<RodVelocityTracker>();
    }

    // Start is called before the first frame update
    void Start()
    {
        movement_speed *= GameVariables.difficulty;
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 pos1 = transform.position;
        Vector3 pos2 = transform.position;
        pos2.x = ball.transform.position.x;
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
            transform.position = Vector3.MoveTowards(pos1, pos2, Time.deltaTime * movement_speed);
        }
    }

    void OnCollisionEnter(Collision col)
    {
        if (col.gameObject.name == "Ball")
        {
            // Calculate Angle Between the collision point and the player
            Vector3 dir = col.contacts[0].point - transform.position;
            // We then get the opposite (-Vector3) and normalize it
            dir = -dir.normalized;

            if (Mathf.Abs(dir.x) < 0.1F)
                dir.x = dir.x * 10;
            if (Mathf.Abs(dir.z) < 0.1F)
                dir.z = dir.z * 10;
            dir.y = 0;
            col.gameObject.GetComponent<Rigidbody>().AddForce(dir * kicking_strength);
        }
    }
}
