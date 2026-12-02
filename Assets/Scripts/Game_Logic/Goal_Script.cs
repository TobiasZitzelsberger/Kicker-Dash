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

    /// <summary>Goals counted by this goal trigger.</summary>
    public int Score
    {
        get { return score; }
    }

    void OnEnable()
    {
        MatchScore.Register(this);
    }

    void OnDisable()
    {
        MatchScore.Unregister(this);
    }

    void OnTriggerEnter(Collider col)
    {
        if (col.gameObject.name == "Ball")
        {
            score++;
            scoreboard.text = score.ToString();
            col.gameObject.transform.position = ballspawn.transform.position;
            col.gameObject.GetComponent<Rigidbody>().velocity = new Vector3(0.0F, 0.0F, 0.0F);
            MatchScore.NotifyGoal(this);
        }
    }
}
