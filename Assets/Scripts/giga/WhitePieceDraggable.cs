using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WhitePieceDraggable : MonoBehaviour
{
    private GameController gc;
    private Vector3 offset;
    private Vector3 originalPos;
    private Camera cam;
    bool _dragStartedFromBoard;
    int _previewRefund = 0;
    int GetSellRefund(int fullCost) => Mathf.CeilToInt(fullCost * 0.5f);

    void Start()
    {
        gc = FindObjectOfType<GameController>();
        cam = Camera.main;
    }
    void OnMouseDown()
    {
        if (!gc.IsInShopPhase) return;
        // are we dragging a piece that was on the board?
        _dragStartedFromBoard = (transform.parent == gc.WhitePieces.transform);
        int cost = gc.GetPieceValue(gameObject);
        if (_dragStartedFromBoard)
        {
            
            _previewRefund = GetSellRefund(cost);

            // show Spoils: X (+Y)
            gc.ShowCoinPreview(+_previewRefund);
        }
        else
        {
            // BUY preview
            if (ProgressTracker.Coins >= cost)
            {
                // Example: 6(-2)
                gc.ShowCoinPreview(-cost);
            }
            else
            {
                // Optional: show red text if not enough coins
                gc.ShowCoinPreview(-cost, insufficient:true);
            }
        }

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

        gc.ClearCoinPreview();

        Vector2Int coord = ChessUtils.WorldToCoord(transform.position);

        bool overBoard = coord.x >= 0 && coord.x < 8 && coord.y >= 0 && coord.y < 2;
        bool fromShop = transform.parent != gc.WhitePieces.transform;

        int cost = gc.GetPieceValue(gameObject);
        
        if (gameObject.name.Contains("King"))
        {
            if (/*coord != new Vector2Int(4, 0)*/
            transform.position != new Vector3(0.5f, -3.5f, 0f)) // e1
            {
                transform.position = new Vector3(0.5f, -3.5f, 0f);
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
                int refund = GetSellRefund(cost); // ceil( cost * 0.5 )
                ProgressTracker.Coins += refund;
                gc.UpdateCoinUI();
                Destroy(this.gameObject);
            }
            else
            {
                transform.position = originalPos;
            }
        }
        _dragStartedFromBoard = false;
        _previewRefund = 0;
    }
    const float SELL_LEFT   = -4f;
    const float SELL_RIGHT  =  4f;
    const float SELL_TOP    = -6f; 
    const float SELL_BOTTOM = -10f;
    bool IsOverShopArea()
    {
        Vector3 p = transform.position;
        return (p.x >= SELL_LEFT && p.x <= SELL_RIGHT &&
                p.y <= SELL_TOP && p.y >= SELL_BOTTOM);
                
        /*if (gc == null || gc.shopAreaVisual == null) return false;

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

        return false;*/
    }
    Vector3 GetMouseWorldPos()
    {
        Vector3 mouse = Input.mousePosition;
        mouse.z = Mathf.Abs(cam.transform.position.z);
        return cam.ScreenToWorldPoint(mouse);
    }
}
