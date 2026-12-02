using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RiptideNetworking;
using RiptideNetworking.Utils;
using System;

public enum ServerToClientId2 : ushort
{
    playerSpawned = 1,
    serverPositions = 2,
    score = 3,
    sync = 4,
    timer = 5,
    abilityState = 6,
    abilityFired = 7,
}

public enum ClientToServerId2 : ushort
{
    name = 4,
    clientPositions = 5,
    abilityArm = 6,
}

public class NetworkManager_Server : MonoBehaviour
{
    private static NetworkManager_Server _singleton;
    public static NetworkManager_Server Singleton
    {
        get => _singleton;
        private set
        {
            if (_singleton == null)
                _singleton = value;
            else if (_singleton != value)
            {
                Debug.Log($"{nameof(NetworkManager_Server)} instance already exists, destroying duplicate!");
                Destroy(value);
            }
        }
    }

    public Server Server { get; private set; }

    public ushort CurrentTick { get; private set; } = 0;

    private ushort port = 8043;
    [SerializeField] private ushort maxClientCount = 1;

    private void Awake()
    {
        Singleton = this;
    }

    private void Start()
    {
        Application.targetFrameRate = 60;

        RiptideLogger.Initialize(Debug.Log, Debug.Log, Debug.LogWarning, Debug.LogError, false);

        Server = new Server();
        Server.Start(port, maxClientCount);
        Server.ClientDisconnected += PlayerLeft;
       
    }

    private void FixedUpdate()
    {
        Server.Tick();

        if(CurrentTick % 300 == 0)
        {
            SendSync();
        }

        CurrentTick++;
    }

    private void SendSync()
    {
        Message message = Message.Create(MessageSendMode.unreliable, (ushort)ServerToClientId.sync);
        message.AddUShort(CurrentTick);

        Server.SendToAll(message);
    }

    private void OnApplicationQuit()
    {
        Server.Stop();
    }

    private void PlayerLeft(object sender, ClientDisconnectedEventArgs e)
    {
        Message msg = Message.Create(MessageSendMode.unreliable, (ushort)ServerToClientId2.sync);
        msg.Add(CurrentTick);
        Server.SendToAll(msg);
    }
}
