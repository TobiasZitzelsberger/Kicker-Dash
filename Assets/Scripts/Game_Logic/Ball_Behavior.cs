using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using RiptideNetworking;

public class Ball_Behavior : MonoBehaviour
{
    private Vector3 old_pos;
    private bool timer_is_running = false;
    private float timeLeft;

    [SerializeField]
    GameObject ballspawn;
    [SerializeField]
    public TextMeshProUGUI timer_text;
    [SerializeField]
    private GameObject camera;
    [SerializeField]
    public float addedForce;
    [Tooltip("World units per second. The old value was 0.2 per frame, i.e. 12 at 60 FPS (independent of the frame rate now).")]
    [SerializeField]
    private float cameraFollowSpeed = 12f;

    private BallContactModel contactModel;

    // Start is called before the first frame update
    void Start()
    {
        old_pos = transform.position;

        // Angle from sliding, soft receiving and pinning (see BallContactModel).
        contactModel = GetComponent<BallContactModel>();
        if (contactModel == null)
            contactModel = gameObject.AddComponent<BallContactModel>();
    }

    // Update is called once per frame
    void Update()
    {
        var vel = GetComponent<Rigidbody>().velocity;
        var speed = vel.magnitude;
        if (speed < 0.3F)
        {
            if (!timer_is_running)
            {
                timer_is_running = true;
                timeLeft = 4.0F;
            }
            else if (timeLeft > 0)
            {
                timeLeft -= Time.deltaTime;
                timer_text.text = "" + (int)timeLeft;
            }
            else
            {
                transform.position = ballspawn.transform.position;
                float x = Random.Range(-1.0f, 1.0f);
                float z = Random.Range(-1.0f, 1.0f);
                x /= Mathf.Abs(x);
                z /= Mathf.Abs(z);
                GetComponent<Rigidbody>().AddForce(new Vector3(x*1000, 0.0F, z*1000));
                timer_is_running = false;
                timer_text.text = "";
            }
        }
        else
        {
            timeLeft = 0;
            timer_is_running = false;
            timer_text.text = "";
        }

        if(NetworkManager_Server.Singleton != null)
        {
            Message message = Message.Create(MessageSendMode.reliable, (ushort)ServerToClientId2.timer);
            message.AddString(timer_text.text);
            NetworkManager_Server.Singleton.Server.SendToAll(message);
        }
        
        old_pos = transform.position;

        Vector3 camPos = camera.transform.position;
        //camPos.x = transform.position.x;
        camPos.z = transform.position.z;
        camera.transform.position = Vector3.MoveTowards(camera.transform.position, camPos, cameraFollowSpeed * Time.deltaTime);
    }

    void OnCollisionEnter(Collision col)
    {
        // The player is controlling the ball (soft reception / pin): no extra push.
        if (contactModel != null && contactModel.ShouldSkipBumper(col))
            return;

        // Calculate Angle Between the collision point and the player
        Vector3 dir = col.contacts[0].point - transform.position;
        // We then get the opposite (-Vector3) and normalize it
        dir = -dir.normalized;

        if (Mathf.Abs(dir.x) < 0.1F)
            dir.x = dir.x * 10;
        if (Mathf.Abs(dir.z) < 0.1F)
            dir.z = dir.z * 10;
        dir.y = 0;
        if(col.gameObject.tag == "Wall")
        {
            GetComponent<Rigidbody>().AddForce(dir * (addedForce/4));
        } else
            GetComponent<Rigidbody>().AddForce(dir * addedForce);
    }

    void OnTriggerEnter(Collider col)
    {

    }
}