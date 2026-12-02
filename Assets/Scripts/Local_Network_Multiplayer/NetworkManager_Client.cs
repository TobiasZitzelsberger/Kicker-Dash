using RiptideNetworking;
using RiptideNetworking.Utils;
using System;
using UnityEngine;

public enum ServerToClientId : ushort
{
    playerSpawned = 1,
    serverPositions = 2,
    score = 3,
    sync = 4,
    timer = 5,
    abilityState = 6,
    abilityFired = 7,
}

public enum ClientToServerId : ushort
{
    name = 4,
    clientPositions = 5,
    abilityArm = 6,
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

    private ushort _serverTick;

    public ushort ServerTick
    {
        get => _serverTick;
        set
        {
            _serverTick = value;
            InterpolationTick = (ushort)(value - TicksBetweenPositionUpdates);
        }
    }

    public ushort InterpolationTick{ get; private set; }

    private ushort _ticksBetweenPositionUpdates = 2;
    public ushort TicksBetweenPositionUpdates 
    { 
        get => _ticksBetweenPositionUpdates; 
        private set
        {
            _ticksBetweenPositionUpdates = value;
            InterpolationTick = (ushort)(ServerTick - value);
        } 
    }

    [SerializeField] private ushort tickDivergenceTolerance = 1;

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

        ServerTick = 2;
    }

    private void FixedUpdate()
    {
        Client.Tick();

        ServerTick++;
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

    private void SetTick(ushort serverTick)
    {
        if (Mathf.Abs(ServerTick - serverTick) > tickDivergenceTolerance)
        {
            Debug.Log($"Client tick: {ServerTick} -> {serverTick}");
            ServerTick = serverTick;
        }
    }

    [MessageHandler((ushort)ServerToClientId.sync)]
    public static void Sync(Message message)
    {
        Singleton.SetTick(message.GetUShort());
    }
}
