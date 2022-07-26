using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class IP_Script : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI ipText;
    // Start is called before the first frame update
    void Start()
    {
        ipText.text = "IP: " + GameVariables.GetLocalIPAddress();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
