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

        bool overBoard = coord.x >= 0 && coord.x < 8 && coord.y >= 0 && coord.y < 2;
        bool fromShop = transform.parent != gc.WhitePieces.transform;

        int cost = gc.GetPieceValue(gameObject);

        if (gameObject.name.Contains("King"))
        {
            if (coord != new Vector2Int(4, 0)) // e1
            {
                transform.position = originalPos;
                gc.ShowPopup();
                return;
            }
        }
        else if (overBoard)
        {
            if (gc.IsTileOccupiedByWhite(coord, this.gameObject))
            {
                transform.position = originalPos;
            }
            else if (fromShop)
            {
                if (ProgressTracker.Coins >= cost)
                {
                    ProgressTracker.Coins -= cost;
                    gc.UpdateCoinUI();
                    transform.position = ChessUtils.CoordToWorld(coord, transform.position.z);
                    gameObject.tag = "White";
                    transform.SetParent(gc.WhitePieces.transform);
                }
                else
                {
                    transform.position = originalPos;
                }
            }
            else
            {
                transform.position = ChessUtils.CoordToWorld(coord, transform.position.z);
            }
        }
        else
        {
            // SELL ONLY IF dropped on the shop area visual
            bool overShopArea = IsOverShopArea();
            if (!fromShop && overShopArea)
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
    bool IsOverShopArea()
    {
        if (gc == null || gc.shopAreaVisual == null) return false;

        // 1) World objects: use a Collider2D on the shop area (recommended)
        var col2D = gc.shopAreaVisual.GetComponentInChildren<Collider2D>();
        if (col2D != null)
        {
            Vector3 world = GetMouseWorldPos(); // or use transform.position; mouse feels nicer
            return col2D.OverlapPoint(world);
        }

        // 2) UI (Canvas): use RectTransform hit-test
        var rect = gc.shopAreaVisual.GetComponentInChildren<RectTransform>();
        if (rect != null)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            Camera uiCam = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                uiCam = canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, uiCam);
        }

        // Fallback: try sprite bounds
        var sr = gc.shopAreaVisual.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
            return sr.bounds.Contains(GetMouseWorldPos());

        return false;
    }
    Vector3 GetMouseWorldPos()
    {
        Vector3 mouse = Input.mousePosition;
        mouse.z = Mathf.Abs(cam.transform.position.z);
        return cam.ScreenToWorldPoint(mouse);
    }
}
