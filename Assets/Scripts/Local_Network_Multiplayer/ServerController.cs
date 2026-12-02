using RiptideNetworking;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ServerController : MonoBehaviour
{
    [SerializeField] private GameObject goal;
    [SerializeField] private GameObject middle;
    [SerializeField] private GameObject offense;
    [SerializeField] private GameObject ball;

    /// <summary>The ball of this scene (used by the abilities).</summary>
    public GameObject Ball { get { return ball; } }

    [SerializeField]
    List<GameObject> enemy_list;

    static Vector3 goalVector;
    static Vector3 middleVector;
    static Vector3 offenseVector;
    static Quaternion goalRotation;
    static Quaternion middleRotation;
    static Quaternion offenseRotation;

    [SerializeField] private GameObject ipText;
    private static GameObject ipText2;

    [SerializeField] TextMeshProUGUI rightScore;
    [SerializeField] TextMeshProUGUI leftScore;

    [SerializeField] GameObject gameoverButton;

    private bool isTeleport = false;

    // Start is called before the first frame update
    void Start()
    {
        Time.timeScale = 1.0f;
        gameoverButton.SetActive(false);
        goalVector = enemy_list[0].transform.position;
        middleVector = enemy_list[1].transform.position;
        offenseVector = enemy_list[2].transform.position;
        goalRotation = enemy_list[0].transform.rotation;
        middleRotation = enemy_list[1].transform.rotation;
        offenseRotation = enemy_list[2].transform.rotation;

        ipText2 = ipText;

        // The other player's rods: measured for shots, abilities and the "armed" glow.
        foreach (GameObject rod in enemy_list)
        {
            if (rod != null && rod.GetComponent<RodVelocityTracker>() == null)
                rod.AddComponent<RodVelocityTracker>();
        }
    }

    void FixedUpdate()
    {
        Message message = Message.Create(MessageSendMode.unreliable, (ushort)ServerToClientId2.serverPositions);
        message.AddUShort(NetworkManager_Server.Singleton.CurrentTick);
        message.AddBool(false);
        message.AddVector3(ball.transform.position);
        message.AddVector3(goal.transform.position);
        message.AddQuaternion(goal.transform.rotation);
        message.AddVector3(middle.transform.position);
        message.AddQuaternion(middle.transform.rotation);
        message.AddVector3(offense.transform.position);
        message.AddQuaternion(offense.transform.rotation);
        NetworkManager_Server.Singleton.Server.SendToAll(message);

        enemy_list[0].transform.position = goalVector;
        enemy_list[0].transform.rotation = goalRotation;
        enemy_list[1].transform.position = middleVector;
        enemy_list[1].transform.rotation = middleRotation;
        enemy_list[2].transform.position = offenseVector;
        enemy_list[2].transform.rotation = offenseRotation;

        Message message2 = Message.Create(MessageSendMode.unreliable, (ushort)ServerToClientId2.score);
        message2.AddString(leftScore.text);
        message2.AddString(rightScore.text);
        NetworkManager_Server.Singleton.Server.SendToAll(message2);

        if (MatchScore.LimitReached)
        {
            Time.timeScale = 0.0f;
            NetworkManager_Server.Singleton.Server.Stop();
            gameoverButton.SetActive(true);
        }
    }

    #region Messages
    [MessageHandler((ushort)ClientToServerId2.clientPositions)]
    private static void setPositionsServer(ushort fromClientId, Message msg)
    {
        goalVector = msg.GetVector3();
        goalRotation = msg.GetQuaternion();
        middleVector = msg.GetVector3();
        middleRotation = msg.GetQuaternion();
        offenseVector = msg.GetVector3();
        offenseRotation = msg.GetQuaternion();

        if (ipText2.active)
            ipText2.SetActive(false);

    }

    #endregion
}
