using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Pause_Menu_Script : MonoBehaviour
{
    [SerializeField]
    private GameObject pauseButton;
    [SerializeField]
    private GameObject quitMenu;
    [SerializeField]
    private GameObject pauseMenu;
    [SerializeField]
    private GameObject settingsMenu;
    [SerializeField]
    private GameObject invertButton;
    [SerializeField]
    private GameObject resumeButton;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OpenPauseMenu()
    {
        Time.timeScale = 0.0f;
        pauseButton.SetActive(false);
        pauseMenu.SetActive(true);
        resumeButton.SetActive(true);
    }

    public void OpenMultiplayerMenu()
    {
        pauseButton.SetActive(false);
        pauseMenu.SetActive(true);
        resumeButton.SetActive(true);
    }

    public void OpenQuitGameMenu()
    {
        quitMenu.SetActive(true);
        pauseMenu.SetActive(false);
    }

    public void QuitGame()
    {
        pauseButton.SetActive(true);
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Main_Menu");
    }

    public void QuitGameMultiplayer()
    {
        pauseButton.SetActive(false);
        if (NetworkManager_Client.Singleton.Client.IsConnected)
            NetworkManager_Client.Singleton.Client.Disconnect();
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Main_Menu");
    }

    public void ContinueGame()
    {
        pauseButton.SetActive(true);
        quitMenu.SetActive(false);
        pauseMenu.SetActive(false);
        settingsMenu.SetActive(false);
        resumeButton.SetActive(false);
        Time.timeScale = 1.0f;
    }
    public void OpenSettingsGameMenu()
    {
        settingsMenu.SetActive(true);
        pauseMenu.SetActive(false);
    }

    public void InvertControls()
    {
        if(GameVariables.invertedRotation == 1)
        {
            invertButton.GetComponent<Image>().color = Color.white;
            GameVariables.invertedRotation = -1;
        }
        else
        {
            invertButton.GetComponent<Image>().color = Color.black;
            GameVariables.invertedRotation = 1;
        }
        PlayerData.NewData();
    }
    
}
