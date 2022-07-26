using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RestartButton_Script : MonoBehaviour
{
    public void restartGame()
    {
        SceneManager.LoadScene("SampleScene");
    }
}
