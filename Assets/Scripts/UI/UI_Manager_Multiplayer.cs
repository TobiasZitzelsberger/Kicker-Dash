using RiptideNetworking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Manager_Multiplayer : MonoBehaviour
{
    private static UI_Manager_Multiplayer _singleton;
    public static UI_Manager_Multiplayer Singleton
    {
        get => _singleton;
        private set
        {
            if (_singleton == null)
                _singleton = value;
            else if (_singleton != value)
            {
                Debug.Log($"{nameof(UI_Manager_Multiplayer)} instance already exists, destroying duplicate!");
                Destroy(value);
            }
        }
    }
    [SerializeField] private GameObject ipInputfield;
    [Header("Connect")]
    [SerializeField] private GameObject connectUI;
    //[SerializeField] private InputField usernameField;

    private void Awake()
    {
        Singleton = this;
    }

    public void ConnectClicked()
    {
        //usernameField.interactable = false;
        connectUI.SetActive(false);
        GameVariables.iPAddress = ipInputfield.GetComponent<TMP_InputField>().text; ;
        Debug.Log(GameVariables.iPAddress);
        NetworkManager_Client.Singleton.Connect();
    }

    public void BackToMain()
    {
        //usernameField.interactable = true;
        connectUI.SetActive(true);
    }

    public void SendName()
    {
        Message message = Message.Create(MessageSendMode.reliable, (ushort)ClientToServerId.name);
        //message.AddString(usernameField.text);
        NetworkManager_Client.Singleton.Client.Send(message);
    }
}
