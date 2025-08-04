using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShopDraggable : MonoBehaviour
{
    private Vector3 offset;
    private Vector3 originalPos;
    private GameController gc;
    private Camera cam;

    private void Start()
    {
        gc = FindObjectOfType<GameController>();
        cam = Camera.main;
    }

    void OnMouseDown()
    {
        originalPos = transform.position;
        offset = transform.position - GetMouseWorldPos();
    }

    void OnMouseDrag()
    {
        transform.position = GetMouseWorldPos() + offset;
    }

    void OnMouseUp()
    {
        Vector2Int dropCoord = ChessUtils.WorldToCoord(transform.position);

        bool overBoard = dropCoord.x >= 0 && dropCoord.x < 8 && dropCoord.y >= 0 && dropCoord.y < 2;

        int cost = gc.GetPieceValue(this.gameObject);

        if (overBoard)
        {
            if (gc.IsTileOccupiedByWhite(dropCoord, null))
            {
                transform.position = originalPos; return;
            }

            if (ProgressTracker.Coins >= cost)
            {
                ProgressTracker.Coins -= cost;
                gc.UpdateCoinUI();
                transform.position = ChessUtils.CoordToWorld(dropCoord, transform.position.z);
                transform.SetParent(gc.WhitePieces.transform);
                gameObject.AddComponent<WhitePieceDraggable>();
                Destroy(this); // stop being a shop piece
            }
            else
            {
                transform.position = originalPos; // not enough coins
            }
        }
        else // selling
        {
            if (transform.parent == gc.WhitePieces.transform)
            {
                ProgressTracker.Coins += cost;
                gc.UpdateCoinUI();
                Destroy(this.gameObject);
            }
            else
            {
                transform.position = originalPos;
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
