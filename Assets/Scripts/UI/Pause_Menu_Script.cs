using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Pause_Menu_Script : MonoBehaviour
{
    [SerializeField]
    private GameObject resetButton;
    [SerializeField]
    private GameObject pauseButton;
    [SerializeField]
    private GameObject audioButton;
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

    [SerializeField]
    private GameObject ball;
    [SerializeField]
    private GameObject ballSpawn;

    /// <summary>The pause menu of the loaded scene (used by KickerInput for the cursor).</summary>
    public static Pause_Menu_Script Current { get; private set; }

    public bool IsMenuOpen
    {
        get { return IsShown(pauseMenu) || IsShown(quitMenu) || IsShown(settingsMenu); }
    }

    void Awake()
    {
        Current = this;
    }

    void OnDestroy()
    {
        if (Current == this)
            Current = null;
    }

    // Update is called once per frame
    void Update()
    {
        // Escape / Start toggles the menu, B / Circle closes it.
        if (KickerInput.PausePressedThisFrame)
            TogglePause();
        else if (KickerInput.BackPressedThisFrame && IsMenuOpen)
            ContinueGame();

        if (KickerInput.ResetBallPressedThisFrame && !IsMenuOpen && Time.timeScale > 0f && !IsNetworkGame())
            ResetBall();
    }

    public void TogglePause()
    {
        if (IsMenuOpen)
        {
            ContinueGame();
            return;
        }

        if (IsNetworkGame())
        {
            OpenMultiplayerMenu();
        }
        else
        {
            // Game over or finished challenge: time is frozen on purpose, keep it that way.
            if (Time.timeScale <= 0f)
                return;
            OpenPauseMenu();
        }

        // Give controller players something to navigate from.
        if (EventSystem.current != null && KickerInput.ActiveScheme == InputScheme.Gamepad)
            EventSystem.current.SetSelectedGameObject(resumeButton);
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
        AudioListener.pause = false;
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

        // Otherwise Space / Enter / A would "click" the last selected button during the match.
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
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

    public void ToggleAudio()
    {
        AudioListener.pause = !AudioListener.pause;

        if (AudioListener.pause)
            audioButton.GetComponent<Image>().color = Color.gray;
        else
            audioButton.GetComponent<Image>().color = Color.white;
    }

    public void ResetBall()
    {
        if (ball == null || ballSpawn == null)
            return;
        ball.gameObject.GetComponent<Rigidbody>().velocity = new Vector3(0.0F, 0.0F, 0.0F);
        ball.transform.position = ballSpawn.transform.position;
    }

    static bool IsShown(GameObject menu)
    {
        return menu != null && menu.activeSelf;
    }

    static bool IsNetworkGame()
    {
        return NetworkManager_Server.Singleton != null || NetworkManager_Client.Singleton != null;
    }
}
