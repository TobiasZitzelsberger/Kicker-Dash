using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Camera_Behaviior : MonoBehaviour
{
    

    private UnityEngine.AI.NavMeshAgent agent;
    // Start is called before the first frame update
    void Start()
    {
        agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
