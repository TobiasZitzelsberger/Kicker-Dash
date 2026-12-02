using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Camera_Behavior : MonoBehaviour
{
    private Vector3 old_pos;

    [SerializeField] private GameObject ball;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {

        Vector3 ballPosition = transform.position;
        //camPos.x = transform.position.x;
        ballPosition.z = ball.transform.position.z;
        transform.position = Vector3.MoveTowards(transform.position, ballPosition, 0.2f);
    }
}
