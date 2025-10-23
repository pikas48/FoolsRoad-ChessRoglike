using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CamoufRController : MonoBehaviour
{
    public GameObject BushPrefab;
    private GameObject attachedBush;
    private GameObject attachedBushLeft;
    private PieceController pc;

    void OnEnable()
    {
        if (attachedBush != null) attachedBush.SetActive(true);
        if (attachedBushLeft != null) attachedBushLeft.SetActive(true);
    }
    void OnDisable()
    {
        if (attachedBush != null) attachedBush.SetActive(false);
        if (attachedBushLeft != null) attachedBushLeft.SetActive(false);
    }
    void Start()
    {
        pc = GetComponent<PieceController>();
        Vector2Int rookCoord = ChessUtils.WorldToCoord(transform.position);
        Vector2Int rightCoord = new Vector2Int(rookCoord.x + 1, rookCoord.y);
        Vector3 rightPos = ChessUtils.CoordToWorld(rightCoord, -0.5f);
        attachedBush = Instantiate(BushPrefab, rightPos, Quaternion.identity);
        attachedBush.tag = "HidingBush";
        if (CleanName(gameObject.name) == "CamoufRUP")
        {
            Vector2Int leftCoord = new Vector2Int(rookCoord.x - 1, rookCoord.y);
            Vector3 leftPos = ChessUtils.CoordToWorld(leftCoord, -0.5f);
            attachedBushLeft = Instantiate(BushPrefab, leftPos, Quaternion.identity);
            attachedBushLeft.tag = "HidingBush";
        }
    }
    void Update()
    {
        if (pc.IsMoving()) return;
        Vector2Int rookCoord = ChessUtils.WorldToCoord(transform.position);
        Vector2Int rightCoord = new Vector2Int(rookCoord.x + 1, rookCoord.y);
        Vector3 rightPos = ChessUtils.CoordToWorld(rightCoord, -0.5f);
        if (attachedBush != null)
            attachedBush.transform.position = rightPos;
        if (attachedBushLeft != null)
        {
            Vector2Int leftCoord = new Vector2Int(rookCoord.x - 1, rookCoord.y);
            Vector3 leftPos = ChessUtils.CoordToWorld(leftCoord, -0.5f);
            attachedBushLeft.transform.position = leftPos;
        }
    }
    void OnDestroy()
    {
        if (attachedBush != null)
            Destroy(attachedBush);
        if (attachedBushLeft != null)
            Destroy(attachedBushLeft);
    }
    private static string CleanName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw;
        raw = raw.Replace("(Clone)", "").Trim();
        int idx = raw.IndexOf(" (");
        if (idx >= 0) raw = raw.Substring(0, idx).Trim();
        return raw;
    }
}
