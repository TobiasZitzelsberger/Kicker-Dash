using RiptideNetworking;
using RiptideNetworking.Utils;
using System;
using UnityEngine;

public enum ServerToClientId : ushort
{
    playerSpawned = 1,
    serverPositions = 2,
    score = 3,
}

public enum ClientToServerId : ushort
{
    name = 4,
    clientPositions = 5,
}

public class NetworkManager_Client : MonoBehaviour
{
    private static NetworkManager_Client _singleton;
    public static NetworkManager_Client Singleton
    {
        get => _singleton;
        private set
        {
            if (_singleton == null)
                _singleton = value;
            else if (_singleton != value)
            {
                Debug.Log($"{nameof(NetworkManager_Client)} instance already exists, destroying duplicate!");
                Destroy(value);
            }
        }
    }

    public Client Client { get; private set; }

    [SerializeField] private string ip;

    private void Awake()
    {
        Singleton = this;
    }

    private void Start()
    {
        RiptideLogger.Initialize(Debug.Log, Debug.Log, Debug.LogWarning, Debug.LogError, false);

        Client = new Client();
        Client.Connected += DidConnect;
        Client.ConnectionFailed += FailedToConnect;
        Client.ClientDisconnected += PlayerLeft;
        Client.Disconnected += DidDisconnect;
    }

    private void FixedUpdate()
    {
        Client.Tick();
    }

    private void OnApplicationQuit()
    {
        Client.Disconnect();
    }

    public void Connect()
    {
        ip = GameVariables.iPAddress;
        Client.Connect(GameVariables.iPAddress + ":8043");
    }

    private void DidConnect(object sender, EventArgs e)
    {
        UI_Manager_Multiplayer.Singleton.SendName();
    }

    private void FailedToConnect(object sender, EventArgs e)
    {
        UI_Manager_Multiplayer.Singleton.BackToMain();
    }

    private void PlayerLeft(object sender, ClientDisconnectedEventArgs e)
    {
        //Destroy(Player.list[e.Id].gameObject);
    }

    private void DidDisconnect(object sender, EventArgs e)
    {
        UI_Manager_Multiplayer.Singleton.BackToMain();
    }
}
