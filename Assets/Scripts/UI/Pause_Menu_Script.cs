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

    void Start()
    {
        ApplyOnScreenButtons();
    }

    // Update is called once per frame
    void Update()
    {
        // The settings overlay handles Escape / B itself.
        if (SettingsMenu.BlocksInput)
            return;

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

        Transform panel = settingsMenu.transform.Find("Panel");
        SettingsMenu.EnsureEntryButton(panel != null ? panel : settingsMenu.transform,
            new Vector2(0f, -170f), new Vector2(420f, 72f), 30f, null);
    }

    /// <summary>
    /// On PC the on-screen pause / reset / audio buttons are hidden by default (Escape, Backspace
    /// and the volume setting replace them). Phones always show them.
    /// </summary>
    public void ApplyOnScreenButtons()
    {
        bool show = Application.isMobilePlatform || PlayerData.save.showOnScreenButtons;
        SetButtonVisible(pauseButton, show);
        SetButtonVisible(resetButton != null ? resetButton : FindChild("ResetBall_Button"), show);
        SetButtonVisible(audioButton != null ? audioButton : FindChild("Audio_Button"), show);
    }

    GameObject FindChild(string childName)
    {
        Transform child = transform.Find(childName);
        return child != null ? child.gameObject : null;
    }

    static void SetButtonVisible(GameObject button, bool visible)
    {
        if (button == null)
            return;
        // A CanvasGroup survives the SetActive calls of the menu logic.
        CanvasGroup group = button.GetComponent<CanvasGroup>();
        if (group == null)
            group = button.AddComponent<CanvasGroup>();
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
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
