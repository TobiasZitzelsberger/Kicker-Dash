using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using TMPro;

public class Goal_Script : MonoBehaviour
{
    int score = 0;
    [SerializeField]
    public TextMeshProUGUI scoreboard;
    [SerializeField]
    private GameObject ballspawn;

    // Update is called once per frame
    void Start()
    {
    }

    private void Update()
    {
        
    }

    void OnTriggerEnter(Collider col)
    {
        if (col.gameObject.name == "Ball")
        {
            score++;
            scoreboard.text = score.ToString();
            col.gameObject.transform.position = ballspawn.transform.position;
            col.gameObject.GetComponent<Rigidbody>().velocity = new Vector3(0.0F, 0.0F, 0.0F);
        }
    }
}
