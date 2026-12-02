using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Ball_Audio : MonoBehaviour
{
    [SerializeField] AudioClip fastrollingClip;
    [SerializeField] AudioClip slowrollingClip;
    [SerializeField] AudioClip thudClip;
    
    [Tooltip("Minimum time between two thud sounds in seconds (was 20 frames = 0.33 s at 60 FPS).")]
    [SerializeField] float thudCooldown = 0.33f;

    private Vector3 oldPos;
    private float nextThudTime;

    void Start()
    {
        oldPos = transform.position;
    }

    void Update()
    {
        float oldX = Mathf.Abs(oldPos.x);
        float oldZ = Mathf.Abs(oldPos.z);
        float newX = Mathf.Abs(transform.position.x);
        float newZ = Mathf.Abs(transform.position.z);

        if (Mathf.Abs(oldX - newX) > 0.15f || Mathf.Abs(oldZ - newZ) > 0.15f)
        {
            //if (!GetComponent<AudioSource>().isPlaying)
                //GetComponent<AudioSource>().PlayOneShot(slowrollingClip);
        }
        else if ((Mathf.Abs(oldX - newX) > 0.01f || Mathf.Abs(oldZ - newZ) > 0.01f)
            && (Mathf.Abs(oldX - newX) < 0.15f || Mathf.Abs(oldZ - newZ) < 0.15f))
        {
            //if (!GetComponent<AudioSource>().isPlaying)
                //GetComponent<AudioSource>().PlayOneShot(slowrollingClip, 0.65f);
        }
        else
            GetComponent<AudioSource>().Stop();

        oldPos = transform.position;
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Time based instead of frame based, so it sounds the same at 60 and 144 FPS.
        if (Time.time >= nextThudTime)
        {
            GetComponent<AudioSource>().PlayOneShot(thudClip, 0.8f);
            nextThudTime = Time.time + thudCooldown;
        }
    }
}
