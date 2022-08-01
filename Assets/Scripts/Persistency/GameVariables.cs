using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System;

public static class GameVariables
{
    public static float difficulty = 1f;

    public static int invertedRotation = -1; //-1 = no, 1 = yes
    public static int invertedMovement = 1; // 1 = ne, -1 = yes
    public static bool rightHandedControls = true;
    public static bool oneHandedControls = false;

    public static string iPAddress;


    public static string GetLocalIPAddress()
    {
        var host = Dns.GetHostEntry(Dns.GetHostName());
        foreach (var ip in host.AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                return ip.ToString();
            }
        }
        throw new Exception("No network adapters with an IPv4 address in the system!");
    }
}
