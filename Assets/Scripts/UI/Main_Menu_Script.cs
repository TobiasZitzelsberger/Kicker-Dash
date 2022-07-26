using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Net;

public class Main_Menu_Script : MonoBehaviour
{
    
    [SerializeField]
    private GameObject gameModeMenu;
    [SerializeField]
    private GameObject difficultyMenu;
    [SerializeField]
    private GameObject arenaSizeMenu;
    [SerializeField]
    private GameObject multiplayerMenu;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Load3v3()
    {
        SceneManager.LoadScene("3v3");
    }

    public void Load4v4()
    {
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
        GameVariables.difficulty = 2;
        difficultyMenu.SetActive(false);
        arenaSizeMenu.SetActive(true);
    }

    public void HardDifficultyClick()
    {
        GameVariables.difficulty = 3;
        difficultyMenu.SetActive(false);
        arenaSizeMenu.SetActive(true);
    }

    public void ActivateDifficultyMenu()
    {
        gameModeMenu.SetActive(false);
        difficultyMenu.SetActive(true);
    }

    public void ActivateMuliplayerMenu()
    {
        gameModeMenu.SetActive(false);
        multiplayerMenu.SetActive(true);
    }

    public void LoadHostMultiplayer()
    {
        SceneManager.LoadScene("Multiplayer_Host");
    }

    public void LoadClientMultiplayer()
    {
        SceneManager.LoadScene("Multiplayer_Client");
    }
}
