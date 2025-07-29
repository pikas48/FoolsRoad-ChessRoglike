using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoxController : MonoBehaviour
{
    public GameController GameController;
    
    // Use this for initialization
    void Start()
    {
        if (GameController == null) GameController = FindObjectOfType<GameController>();

        float fileMin = ChessUtils.MinFileCoord;
        float rankMin = ChessUtils.MinRankCoord;

        string algebraicName = "";
        algebraicName += (char)(this.transform.position.x - fileMin + 'A');
        algebraicName += Mathf.RoundToInt(this.transform.position.y - rankMin + 1);

        this.transform.parent.name = algebraicName;
    }
    // Update is called once per frame
    void Update()
    {

    }

}
