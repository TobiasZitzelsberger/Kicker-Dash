using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Challenge_Goal_Behavior : MonoBehaviour
{
    [SerializeField] public GameObject goalText;
    [SerializeField] public GameObject gameoverButton;
    [SerializeField]
    GameObject pauseButton;
    [SerializeField]
    GameObject resetButton;

    void Start()
    {
        
    }

    void Update()
    {
        
    }

    void OnTriggerEnter(Collider col)
    {
        if (col.gameObject.name == "Ball")
        {
            col.gameObject.transform.position = new Vector3(-3f, -3f, -3f);
            goalText.SetActive(true);
            gameoverButton.SetActive(true);
            pauseButton.SetActive(false);
            resetButton.SetActive(false);
            Time.timeScale = 0.0f;
        }
    }
}
