using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Player_Controller : MonoBehaviour
{
    [SerializeField] List<GameObject> kicker_list;

    [SerializeField] TextMeshProUGUI lScore;
    [SerializeField] TextMeshProUGUI rScore;
    [SerializeField] GameObject gameoverButton;

    // Start is called before the first frame update
    void Start()
    {
        //Input.multiTouchEnabled = false;
        //Cursor.visible = false;
        if (Display.displays.Length > 1)
        {
            // Activate the display 1 (second monitor connected to the system).
            Display.displays[1].Activate();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKey("escape"))
        {
            Application.Quit();
        } 
        
        if(lScore.text == "5" || rScore.text == "5")
        {
            Time.timeScale = 0f;
            gameoverButton.SetActive(true);
        }
    }

    public void endGame()
    {
        Application.Quit();
    }
}
