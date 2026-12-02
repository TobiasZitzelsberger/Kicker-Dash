using RiptideNetworking;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ClientController : MonoBehaviour
{
    [SerializeField] Interpolator interpolator;

    [SerializeField] GameObject ball;

    /// <summary>The ball of this scene (used by the abilities).</summary>
    public GameObject Ball { get { return ball; } }
    [SerializeField] GameObject goal;
    [SerializeField] GameObject middle;
    [SerializeField] GameObject offense;

    [SerializeField]
    List<GameObject> enemy_list;

    static bool isTeleport = false;
    static ushort tick = 1;
    static Vector3 ballVector = new Vector3(0, 0, 0);
    static Quaternion ballRotation = new Quaternion();
    static Vector3 goalVector;
    static Vector3 middleVector;
    static Vector3 offenseVector;
    static Quaternion goalRotation;
    static Quaternion middleRotation;
    static Quaternion offenseRotation;

    [SerializeField] TextMeshProUGUI timerText;
    static string timer = "";

    [SerializeField] TextMeshProUGUI rightScore;
    [SerializeField] TextMeshProUGUI leftScore;
    static string rScore = "0";
    static string lScore = "0";

    [SerializeField] GameObject gameoverButton;

    // Start is called before the first frame update
    void Start()
    {
        GameVariables.invertedMovement = -1; // because of flipped camera

        Time.timeScale = 1.0f;
        gameoverButton.SetActive(false);
        goalVector = enemy_list[0].transform.position;
        middleVector = enemy_list[1].transform.position;
        offenseVector = enemy_list[2].transform.position;
        goalRotation = enemy_list[0].transform.rotation;
        middleRotation = enemy_list[1].transform.rotation;
        offenseRotation = enemy_list[2].transform.rotation;

        // The other player's rods: measured for shots, abilities and the "armed" glow.
        foreach (GameObject rod in enemy_list)
        {
            if (rod != null && rod.GetComponent<RodVelocityTracker>() == null)
                rod.AddComponent<RodVelocityTracker>();
        }
    }

    void FixedUpdate()
    {
        Time.timeScale = 1.0f;
        gameoverButton.SetActive(false);

        Message message = Message.Create(MessageSendMode.unreliable, (ushort)ClientToServerId.clientPositions);
        message.AddVector3(goal.transform.position);
        message.AddQuaternion(goal.transform.rotation);
        message.AddVector3(middle.transform.position);
        message.AddQuaternion(middle.transform.rotation);
        message.AddVector3(offense.transform.position);
        message.AddQuaternion(offense.transform.rotation);
        NetworkManager_Client.Singleton.Client.Send(message);

        interpolator.NewUpdate(tick, isTeleport, ballVector);
        ball.transform.position = Vector3.MoveTowards(ball.transform.position, ballVector, 8f);
        ball.transform.rotation = ballRotation;
        enemy_list[0].transform.position = goalVector;
        enemy_list[0].transform.rotation = goalRotation;
        enemy_list[1].transform.position = middleVector;
        enemy_list[1].transform.rotation = middleRotation;
        enemy_list[2].transform.position = offenseVector;
        enemy_list[2].transform.rotation = offenseRotation;

        rightScore.text = rScore;
        leftScore.text = lScore;

        if (MatchScore.LimitReachedByText(rScore, lScore))
        {
            GameVariables.invertedMovement = 1;
            Time.timeScale = 0.0f;
            rScore = "0";
            lScore = "0";
            NetworkManager_Client.Singleton.Client.Disconnect();
            gameoverButton.SetActive(true);
        }

        timerText.text = timer;
    }

    #region Messages
    [MessageHandler((ushort)ServerToClientId.serverPositions)]
    private static void setPositionsClient(Message msg)
    {
        tick = msg.GetUShort();
        isTeleport = msg.GetBool();
        ballVector = msg.GetVector3();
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

    [MessageHandler((ushort)ServerToClientId.timer)]
    private static void setTimer(Message msg)
    {
        timer = msg.GetString().ToString();
    }

    #endregion
}
