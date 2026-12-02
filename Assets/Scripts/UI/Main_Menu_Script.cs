using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Net;
using UnityEngine.UI;

public class Main_Menu_Script : MonoBehaviour
{
    [SerializeField]
    private GameObject challengeMenu;
    [SerializeField]
    private GameObject gameModeMenu;
    [SerializeField]
    private GameObject difficultyMenu;
    [SerializeField]
    private GameObject arenaSizeMenu;
    [SerializeField]
    private GameObject multiplayerMenu;
    [SerializeField]
    private GameObject backButton;
    [SerializeField]
    private GameObject settingsButton;
    [SerializeField]
    private GameObject settingsMenu;


    [SerializeField]
    private GameObject invertedButton;
    [SerializeField]
    private GameObject onehandedButton;
    [SerializeField]
    private GameObject lefthandedButton;

    // Start is called before the first frame update
    void Start()
    {
        GameVariables.invertedMovement = 1;
        PlayerData.LoadSavedData();
    }

    // Update is called once per frame
    void Update()
    {
        // Escape / B: back to the game mode selection (the settings overlay handles it itself).
        if (KickerInput.BackPressedThisFrame && !SettingsMenu.BlocksInput)
            GoBack();
    }

    public void Load3v3()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("3v3");
    }

    public void Load4v4()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("4v4");
    }

    public void EasyDifficultyClick()
    {
        GameVariables.difficulty = 1;
        difficultyMenu.SetActive(false);
        arenaSizeMenu.SetActive(true);
    }
    public void NormalDifficultyClick()
    {
        GameVariables.difficulty = 1.5f;
        difficultyMenu.SetActive(false);
        arenaSizeMenu.SetActive(true);
    }

    public void HardDifficultyClick()
    {
        GameVariables.difficulty = 2.5f;
        difficultyMenu.SetActive(false);
        arenaSizeMenu.SetActive(true);
    }

    public void ActivateDifficultyMenu()
    {
        settingsButton.SetActive(false);
        backButton.SetActive(true);
        gameModeMenu.SetActive(false);
        difficultyMenu.SetActive(true);
    }

    public void ActivateMuliplayerMenu()
    {
        settingsButton.SetActive(false);
        backButton.SetActive(true);
        gameModeMenu.SetActive(false);
        multiplayerMenu.SetActive(true);
    }

    public void ActivateChallengeMenu()
    {
        settingsButton.SetActive(false);
        gameModeMenu.SetActive(false);
        challengeMenu.SetActive(true);
        backButton.SetActive(true);
    }

    public void LoadHostMultiplayer()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Multiplayer_Host");
    }

    public void LoadClientMultiplayer()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Multiplayer_Client");
    }

    public void GoBack()
    {
        backButton.SetActive(false);
        multiplayerMenu.SetActive(false);
        challengeMenu.SetActive(false);
        difficultyMenu.SetActive(false);
        settingsMenu.SetActive(false);
        arenaSizeMenu.SetActive(false);
        settingsMenu.SetActive(false);
        gameModeMenu.SetActive(true);
        settingsButton.SetActive(true);
    }

    public void ActivateSettingsMenu()
    {
        backButton.SetActive(true);
        gameModeMenu.SetActive(false);
        settingsMenu.SetActive(true);

        // PC settings (sensitivity, graphics, key bindings) as an overlay; refresh this panel afterwards.
        SettingsMenu.EnsureEntryButton(settingsMenu.transform, new Vector2(0f, -230f), new Vector2(520f, 80f), 34f, ActivateSettingsMenu);

        if (GameVariables.invertedRotation == -1)
        {
            invertedButton.GetComponent<Image>().color = Color.white;
        }
        else
        {
            invertedButton.GetComponent<Image>().color = Color.black;
        }

        if (!GameVariables.oneHandedControls)
        {
            onehandedButton.GetComponent<Image>().color = Color.white;
        }
        else
        {
            onehandedButton.GetComponent<Image>().color = Color.black;
        }

        if (GameVariables.rightHandedControls)
        {
            lefthandedButton.GetComponent<Image>().color = Color.white;
        }
        else
        {
            lefthandedButton.GetComponent<Image>().color = Color.black;
        }
    }

    public void InvertedControlsClick()
    {
        if (GameVariables.invertedRotation == 1)
        {
            invertedButton.GetComponent<Image>().color = Color.white;
            GameVariables.invertedRotation = -1;
        }
        else
        {
            invertedButton.GetComponent<Image>().color = Color.black;
            GameVariables.invertedRotation = 1;
        }
        PlayerData.NewData();
    }

    public void OneHandedClick()
    {
        if (GameVariables.oneHandedControls)
        {
            onehandedButton.GetComponent<Image>().color = Color.white;
            GameVariables.oneHandedControls = false;
        }
        else
        {
            onehandedButton.GetComponent<Image>().color = Color.black;
            GameVariables.oneHandedControls = true;
        }
        PlayerData.NewData();
    }

    public void LeftHandedClick()
    {
        if (!GameVariables.rightHandedControls)
        {
            lefthandedButton.GetComponent<Image>().color = Color.white;
            GameVariables.rightHandedControls = true;
        }
        else
        {
            lefthandedButton.GetComponent<Image>().color = Color.black;
            GameVariables.rightHandedControls = false;
        }
        PlayerData.NewData();
    }

    public void LoadChallengeOne()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Challenge_One");
    }

    public void LoadChallengeTwo()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Challenge_Two");
    }

    public void LoadChallengeThree()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Challenge_Three");
    }

    public void LoadChallengeFour()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Challenge_Four");
    }

    public void LoadChallengeFive()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Challenge_Five");
    }
}
