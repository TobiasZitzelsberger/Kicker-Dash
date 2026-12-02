using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Ball_Audio : MonoBehaviour
{
    [SerializeField] AudioClip fastrollingClip;
    [SerializeField] AudioClip slowrollingClip;
    [SerializeField] AudioClip thudClip;
    
    private Vector3 oldPos;
    private int timer = 0;
    private bool recentlyPlayed = false;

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

        if (recentlyPlayed)
            timer++;
        if(timer > 20)
        {
            recentlyPlayed = false;
            timer = 0;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!recentlyPlayed)
        {
            GetComponent<AudioSource>().PlayOneShot(thudClip, 0.8f);
            recentlyPlayed = true;
        }
            
    }
}
