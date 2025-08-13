using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CamoufRController : MonoBehaviour
{
    public GameObject BushPrefab;

    // Right bush = original attachedBush
    private GameObject attachedBush;        // right (+x)
    // Extra for UP: left (-x)
    private GameObject attachedBushLeft;    // left (-x)

    private PieceController pc;

    void Start()
    {
        pc = GetComponent<PieceController>();

        Vector2Int rookCoord = ChessUtils.WorldToCoord(transform.position);

        // — right bush (all variants) —
        Vector2Int rightCoord = new Vector2Int(rookCoord.x + 1, rookCoord.y);
        Vector3 rightPos = ChessUtils.CoordToWorld(rightCoord, -0.5f);
        attachedBush = Instantiate(BushPrefab, rightPos, Quaternion.identity);
        attachedBush.tag = "HidingBush";

        // — left bush (UP only) —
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

        // keep right bush aligned
        Vector2Int rightCoord = new Vector2Int(rookCoord.x + 1, rookCoord.y);
        Vector3 rightPos = ChessUtils.CoordToWorld(rightCoord, -0.5f);
        if (attachedBush != null)
            attachedBush.transform.position = rightPos;

        // keep left bush aligned (only exists for UP)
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

    // exact-name helper (strips Unity suffixes like “(Clone)”)
    private static string CleanName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw;
        raw = raw.Replace("(Clone)", "").Trim();
        int idx = raw.IndexOf(" (");
        if (idx >= 0) raw = raw.Substring(0, idx).Trim();
        return raw;
    }
}
