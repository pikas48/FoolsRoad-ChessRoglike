using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WhitePieceDraggable : MonoBehaviour
{
    private GameController gc;
    private Vector3 offset;
    private Vector3 originalPos;
    private Camera cam;

    void Start()
    {
        gc = FindObjectOfType<GameController>();
        cam = Camera.main;
    }

    void OnMouseDown()
    {
        if (!gc.IsInShopPhase) return;
        originalPos = transform.position;
        offset = originalPos - GetMouseWorldPos();
    }

    void OnMouseDrag()
    {
        if (!gc.IsInShopPhase) return;
        transform.position = GetMouseWorldPos() + offset;
    }

    void OnMouseUp()
    {
        if (!gc.IsInShopPhase) return;

        Vector2Int coord = ChessUtils.WorldToCoord(transform.position);
        if (gameObject.name.Contains("King"))
        {
            if (coord != new Vector2Int(4, 0)) // e1
            {
                transform.position = originalPos;
                gc.ShowPopup();
                return;
            }
        }
        else
        {
            if (coord.x < 0 || coord.x > 7 || coord.y < 0 || coord.y > 1)
            {
                transform.position = originalPos; // cancel move
                return;
            }

            if (gc.IsTileOccupiedByWhite(coord, this.gameObject))
            {
                transform.position = originalPos; // go back if occupied
            }
            else
            {
                transform.position = ChessUtils.CoordToWorld(coord, transform.position.z);
            }
        }        
    }

    Vector3 GetMouseWorldPos()
    {
        Vector3 mouse = Input.mousePosition;
        mouse.z = Mathf.Abs(cam.transform.position.z);
        return cam.ScreenToWorldPoint(mouse);
    }
}
