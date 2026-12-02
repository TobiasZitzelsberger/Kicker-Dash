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

    [Header("PC / Arcade")]
    [Tooltip("Opens the game on a second display if one is connected (e.g. for a cabinet). On a normal PC with two monitors this only shows a black second window, so it is off by default.")]
    [SerializeField] bool activateSecondDisplay = false;

    [Tooltip("Abilities with energy bar, loadout and AI usage.")]
    [SerializeField] bool enableAbilities = true;

    [Tooltip("On phones the HUD slots are the touch buttons.")]
    [SerializeField] bool enableAbilitiesOnMobile = true;

    [Tooltip("Abilities in multiplayer (the host decides, the client sends requests).")]
    [SerializeField] bool enableAbilitiesInMultiplayer = true;

    // Start is called before the first frame update
    void Start()
    {
        //Input.multiTouchEnabled = false;
        //Cursor.visible = false;  -> cursor is handled by KickerInput now
        if (activateSecondDisplay && Display.displays.Length > 1)
        {
            // Activate the display 1 (second monitor connected to the system).
            Display.displays[1].Activate();
        }

        if(GameVariables.oneHandedControls && GameVariables.rightHandedControls)
        {
            foreach(GameObject kicker in kicker_list)
            {
                kicker.GetComponent<Kicker_Controls_Left>().enabled = false;
                kicker.GetComponent<Kicker_Controls_Right>().enabled = true;
            }
        }else if(GameVariables.oneHandedControls && !GameVariables.rightHandedControls)
        {
            foreach (GameObject kicker in kicker_list)
            {
                kicker.GetComponent<Kicker_Controls_Left>().enabled = true;
                kicker.GetComponent<Kicker_Controls_Right>().enabled = false;
            }
        }
        else if(!GameVariables.oneHandedControls && GameVariables.rightHandedControls)
        {
            int i = 0;
            foreach (GameObject kicker in kicker_list)
            {
                if(i % 2 == 0)
                {
                    kicker.GetComponent<Kicker_Controls_Left>().enabled = false;
                    kicker.GetComponent<Kicker_Controls_Right>().enabled = true;
                }
                else
                {
                    kicker.GetComponent<Kicker_Controls_Left>().enabled = true;
                    kicker.GetComponent<Kicker_Controls_Right>().enabled = false;
                }
                i++;
            }
        }
        else if (!GameVariables.oneHandedControls && !GameVariables.rightHandedControls)
        {
            int i = 0;
            foreach (GameObject kicker in kicker_list)
            {
                if (i % 2 == 0)
                {
                    kicker.GetComponent<Kicker_Controls_Left>().enabled = true;
                    kicker.GetComponent<Kicker_Controls_Right>().enabled = false;
                }
                else
                {
                    kicker.GetComponent<Kicker_Controls_Left>().enabled = false;
                    kicker.GetComponent<Kicker_Controls_Right>().enabled = true;
                }
                i++;
            }
        }

        bool abilitiesAllowedHere = (enableAbilitiesOnMobile || !Application.isMobilePlatform)
                                    && (enableAbilitiesInMultiplayer || !IsNetworkGame());
        if (enableAbilities && abilitiesAllowedHere)
        {
            AbilityController.CreateForMatch();
        }
    }

    // Update is called once per frame
    void Update()
    {
        // Escape no longer quits the application: it opens the pause menu (Pause_Menu_Script).

        // On the multiplayer client the score only exists as text (sent by the host).
        bool decided = NetworkManager_Client.Singleton != null
            ? MatchScore.LimitReachedByText(lScore.text, rScore.text)
            : MatchScore.LimitReached;
        if (decided)
        {
            Time.timeScale = 0f;
            gameoverButton.SetActive(true);
        }
    }

    public void endGame()
    {
        Application.Quit();
    }

    static bool IsNetworkGame()
    {
        return NetworkManager_Server.Singleton != null || NetworkManager_Client.Singleton != null;
    }
}
