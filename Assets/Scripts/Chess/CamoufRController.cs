using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CamoufRController : MonoBehaviour
{
    public GameObject BushPrefab;
    private GameObject attachedBush;

    private PieceController pc;

    void Start()
    {
        pc = GetComponent<PieceController>();

        Vector2Int rookCoord = ChessUtils.WorldToCoord(transform.position);
        Vector2Int bushCoord = new Vector2Int(rookCoord.x + 1, rookCoord.y);
        Vector3 bushPos = ChessUtils.CoordToWorld(bushCoord, -0.5f);

        attachedBush = Instantiate(BushPrefab, bushPos, Quaternion.identity);
        attachedBush.tag = "HidingBush";
    }

    void Update()
    {
        if (pc.IsMoving()) return;

        Vector2Int rookCoord = ChessUtils.WorldToCoord(transform.position);
        Vector2Int bushCoord = new Vector2Int(rookCoord.x + 1, rookCoord.y);
        Vector3 bushPos = ChessUtils.CoordToWorld(bushCoord, -0.5f);

        if (attachedBush != null)
            attachedBush.transform.position = bushPos;
    }

    void OnDestroy()
    {
        if (attachedBush != null)
            Destroy(attachedBush);
    }
}
