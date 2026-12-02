using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Kicker_Controls_Right : MonoBehaviour
{
    [SerializeField]
    private float left;
    [SerializeField]
    private float right;
    [SerializeField]
    private float speed = 1.5F;

    private Touch lastID;

    void Start()
    {
        
    }


    void Update()
    {
        foreach (Touch t in Input.touches)
        {
            if (t.rawPosition.x > (Screen.width / 2))
            {

                float v = speed * t.deltaPosition.x * GameVariables.invertedRotation;
                transform.Rotate(v, 0, 0);

                float h = -0.035F * t.deltaPosition.y * GameVariables.invertedMovement;
                if (transform.position.x + h > left)
                {
                    return;
                }
                if (transform.position.x + h < right)
                {
                    return;
                }
                transform.position = transform.position + new Vector3(h, 0, 0);
            }
        }

        if (!Input.touchSupported && Input.GetMouseButton(0))
        {
            float v = speed * Input.GetAxis("Mouse X") * 5;
            transform.Rotate(v, 0, 0);

            float h = -0.35F * Input.GetAxis("Mouse Y");
            if (transform.position.x + h > left)
            {
                return;
            }
            if (transform.position.x + h < right)
            {
                return;
            }
            transform.position = transform.position + new Vector3(h, 0, 0);
        }
    }
}
