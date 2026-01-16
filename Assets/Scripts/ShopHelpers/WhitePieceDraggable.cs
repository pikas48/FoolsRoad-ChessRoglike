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
        gc.ShowShopPlacementHighlights(ignorePiece: this.gameObject);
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
                // 6(-2)
                gc.ShowCoinPreview(-cost);
            }
            else
            {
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
        Vector2Int coord = ChessUtils.WorldToCoord(transform.position);
        gc.UpdateShopPlacementHover(coord, ignorePiece: this.gameObject);
    }
    void OnMouseUp()
    {
        if (!gc.IsInShopPhase) return;
        gc.ClearShopPlacementHighlights();
        gc.ClearCoinPreview();
        Vector2Int coord = ChessUtils.WorldToCoord(transform.position);
        bool overBoard =
        coord.x >= 0 && coord.x < 8 &&
        coord.y >= 0 && coord.y < gc.GetShopPlacementRankLimit();
        bool fromShop = transform.parent != gc.WhitePieces.transform;
        int cost = gc.GetPieceValue(gameObject);
        if (overBoard)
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
                    gc.PlayShopBuySellSfx();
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
            if(name.Contains("King") && overShopArea)
            {
                // Prevent selling the king
                transform.position = originalPos;
                gc.ShowPopup();
                return;
            }
            if (!fromShop && overShopArea)
            {
                int refund = GetSellRefund(cost); // ceil( cost * 0.5 )
                ProgressTracker.Coins += refund;
                gc.UpdateCoinUI();
                gc.PlayShopBuySellSfx();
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
    }
    Vector3 GetMouseWorldPos()
    {
        Vector3 mouse = Input.mousePosition;
        mouse.z = Mathf.Abs(cam.transform.position.z);
        return cam.ScreenToWorldPoint(mouse);
    }
}
