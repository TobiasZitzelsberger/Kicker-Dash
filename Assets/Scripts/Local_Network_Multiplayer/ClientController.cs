using RiptideNetworking;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ClientController : MonoBehaviour
{
    [SerializeField] GameObject ball;
    [SerializeField] GameObject goal;
    [SerializeField] GameObject middle;
    [SerializeField] GameObject offense;

    [SerializeField]
    List<GameObject> enemy_list;

    static Vector3 ballVector = new Vector3(0, 0, 0);
    static Quaternion ballRotation = new Quaternion();
    static Vector3 goalVector;
    static Vector3 middleVector;
    static Vector3 offenseVector;
    static Quaternion goalRotation;
    static Quaternion middleRotation;
    static Quaternion offenseRotation;

    [SerializeField] TextMeshProUGUI rightScore;
    [SerializeField] TextMeshProUGUI leftScore;
    static string rScore = "0";
    static string lScore = "0";

    [SerializeField] GameObject gameoverButton;

    // Start is called before the first frame update
    void Start()
    {
        goalVector = enemy_list[0].transform.position;
        middleVector = enemy_list[1].transform.position;
        offenseVector = enemy_list[2].transform.position;
        goalRotation = enemy_list[0].transform.rotation;
        middleRotation = enemy_list[1].transform.rotation;
        offenseRotation = enemy_list[2].transform.rotation;
    }

    void Update()
    {
        rightScore.text = rScore;
        leftScore.text = lScore;

        if (rScore == "5" || lScore == "5")
        {
            Time.timeScale = 0.0f;
            gameoverButton.SetActive(true);
        } 
    }


    void FixedUpdate()
    {
        Message message = Message.Create(MessageSendMode.unreliable, (ushort)ClientToServerId.clientPositions);
        message.AddVector3(goal.transform.position);
        message.AddQuaternion(goal.transform.rotation);
        message.AddVector3(middle.transform.position);
        message.AddQuaternion(middle.transform.rotation);
        message.AddVector3(offense.transform.position);
        message.AddQuaternion(offense.transform.rotation);
        NetworkManager_Client.Singleton.Client.Send(message);

        ball.transform.position = Vector3.MoveTowards(ball.transform.position, ballVector, 8f);
        ball.transform.rotation = ballRotation;
        enemy_list[0].transform.position = goalVector;
        enemy_list[0].transform.rotation = goalRotation;
        enemy_list[1].transform.position = middleVector;
        enemy_list[1].transform.rotation = middleRotation;
        enemy_list[2].transform.position = offenseVector;
        enemy_list[2].transform.rotation = offenseRotation;
    }

    #region Messages
    [MessageHandler((ushort)ServerToClientId.serverPositions)]
    private static void setPositionsClient(Message msg)
    {
        ballVector = msg.GetVector3();
        ballRotation = msg.GetQuaternion();
        goalVector = msg.GetVector3();
        goalRotation = msg.GetQuaternion();
        middleVector = msg.GetVector3();
        middleRotation = msg.GetQuaternion();
        offenseVector = msg.GetVector3();
        offenseRotation = msg.GetQuaternion();
    }

    [MessageHandler((ushort)ServerToClientId.score)]
    private static void setScoreClient(Message msg)
    {
        lScore = msg.GetString().ToString();
        rScore = msg.GetString().ToString();
    }

    #endregion
}
