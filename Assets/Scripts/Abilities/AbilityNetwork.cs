using RiptideNetworking;

/// <summary>
/// Ability messages between host and client. The host is authoritative: the client only asks
/// to arm an ability, the host checks the energy, applies the effect to the ball and reports
/// energy / armed state and fired abilities back.
/// </summary>
public static class AbilityNetwork
{
    /// <summary>Client -> host: arm the ability with this id (empty = disarm).</summary>
    public static void SendArmRequest(string abilityId)
    {
        NetworkManager_Client manager = NetworkManager_Client.Singleton;
        if (manager == null || manager.Client == null || !manager.Client.IsConnected)
        {
            return;
        }
        Message message = Message.Create(MessageSendMode.reliable, (ushort)ClientToServerId.abilityArm);
        message.AddString(abilityId ?? string.Empty);
        manager.Client.Send(message);
    }

    /// <summary>Host -> client: energy and armed ability of the client, armed ability of the host.</summary>
    public static void SendState(float clientEnergy, string clientArmedId, string hostArmedId)
    {
        NetworkManager_Server manager = NetworkManager_Server.Singleton;
        if (manager == null || manager.Server == null)
        {
            return;
        }
        Message message = Message.Create(MessageSendMode.unreliable, (ushort)ServerToClientId2.abilityState);
        message.AddFloat(clientEnergy);
        message.AddString(clientArmedId ?? string.Empty);
        message.AddString(hostArmedId ?? string.Empty);
        manager.Server.SendToAll(message);
    }

    /// <summary>Host -> client: an ability fired (for trail, tint, text and rumble on the client).</summary>
    public static void SendFired(bool byClient, string abilityId)
    {
        NetworkManager_Server manager = NetworkManager_Server.Singleton;
        if (manager == null || manager.Server == null)
        {
            return;
        }
        Message message = Message.Create(MessageSendMode.reliable, (ushort)ServerToClientId2.abilityFired);
        message.AddBool(byClient);
        message.AddString(abilityId ?? string.Empty);
        manager.Server.SendToAll(message);
    }

    [MessageHandler((ushort)ClientToServerId2.abilityArm)]
    private static void OnArmRequest(ushort fromClientId, Message message)
    {
        string abilityId = message.GetString();
        if (AbilityController.Instance != null)
        {
            AbilityController.Instance.OnRemoteArmRequest(abilityId);
        }
    }

    [MessageHandler((ushort)ServerToClientId.abilityState)]
    private static void OnState(Message message)
    {
        float clientEnergy = message.GetFloat();
        string clientArmedId = message.GetString();
        string hostArmedId = message.GetString();
        if (AbilityController.Instance != null)
        {
            AbilityController.Instance.OnHostState(clientEnergy, clientArmedId, hostArmedId);
        }
    }

    [MessageHandler((ushort)ServerToClientId.abilityFired)]
    private static void OnFired(Message message)
    {
        bool byClient = message.GetBool();
        string abilityId = message.GetString();
        if (AbilityController.Instance != null)
        {
            AbilityController.Instance.OnHostFired(byClient, abilityId);
        }
    }
}
