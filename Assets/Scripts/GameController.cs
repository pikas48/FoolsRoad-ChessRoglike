using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class GameController : MonoBehaviour
{
    public GameObject Board;
    public GameObject WhitePieces;
    public GameObject BlackPieces;
    public GameObject SelectedPiece;
    public bool WhiteTurn = true;

    [Header("Stockfish AI")]
    public StockfishClient StockfishAI;
    string MoveHistory = "";

    [Header("Random Setup")]
    [Tooltip("If true, will randomly place pieces at Start")]
    public bool RandomizeWhitePieces = false;
    [Tooltip("If true, will place only a random subset of pieces")]
    public bool RandomizeBlackPieces = false;
    [Tooltip("How many White pieces to place if RandomSubset is true")]
    public int WhitePiecesCount = 16;
    [Tooltip("How many Black pieces to place if RandomSubset is true")]
    public int BlackPiecesCount = 16;

    // Use this for initialization
    void Start()
    {
        WhiteTurn = true;
        SelectedPiece = null;
        // find engine component in scene
        StockfishAI = FindObjectOfType<StockfishClient>();

        if (RandomizeWhitePieces || RandomizeBlackPieces)
            InitializeRandomSetup();
    }
    void InitializeRandomSetup()
    {
        float min = ChessUtils.MinCoord;  // –3.5
                                          // 1) grab *all* board‐square world positions
        var allSquares = Board.transform
            .Cast<Transform>()
            .Select(t => t.position)
            .ToList();

        // 2) split out bottom‐2 (for White) and top‐2 (for Black) rows
        var whiteSquares = allSquares
            .Where(p => Mathf.Approximately(p.y, min)
                      || Mathf.Approximately(p.y, min + 1))
            .ToList();
        var blackSquares = allSquares
            .Where(p => Mathf.Approximately(p.y, min + 6)
                      || Mathf.Approximately(p.y, min + 7))
            .ToList();

        // —— WHITE ——  
        if (RandomizeWhitePieces)
        {
            // 3a) collect all non-king white pieces
            var whiteList = WhitePieces.transform
                .Cast<Transform>()
                .Select(t => t.gameObject)
                .Where(go => !go.name.Contains("King"))
                .ToList();

            // 4a) optionally trim count
            if (RandomizeWhitePieces)
                whiteList = whiteList
                    .OrderBy(_ => Random.value)
                    .Take(WhitePiecesCount)
                    .ToList();

            // 5a) disable them all first
            foreach (Transform t in WhitePieces.transform
                                      .Cast<Transform>()
                                      .Where(t => !t.name.Contains("King")))
                t.gameObject.SetActive(false);

            // 6a) randomly place & re-enable
            foreach (var piece in whiteList.OrderBy(_ => Random.value))
            {
                if (whiteSquares.Count == 0) break;
                int idx = Random.Range(0, whiteSquares.Count);
                var pos = whiteSquares[idx];
                whiteSquares.RemoveAt(idx);

                piece.SetActive(true);
                piece.transform.position = new Vector3(
                    pos.x, pos.y, piece.transform.position.z
                );
            }
        }

        // —— BLACK ——  
        if (RandomizeBlackPieces)
        {
            // 3b) collect all non-king black pieces
            var blackList = BlackPieces.transform
                .Cast<Transform>()
                .Select(t => t.gameObject)
                .Where(go => !go.name.Contains("King"))
                .ToList();

            // 4b) optionally trim count
            if (RandomizeBlackPieces)
                blackList = blackList
                    .OrderBy(_ => Random.value)
                    .Take(BlackPiecesCount)
                    .ToList();

            // 5b) disable them all first
            foreach (Transform t in BlackPieces.transform
                                      .Cast<Transform>()
                                      .Where(t => !t.name.Contains("King")))
                t.gameObject.SetActive(false);

            // 6b) randomly place & re-enable
            foreach (var piece in blackList.OrderBy(_ => Random.value))
            {
                if (blackSquares.Count == 0) break;
                int idx = Random.Range(0, blackSquares.Count);
                var pos = blackSquares[idx];
                blackSquares.RemoveAt(idx);

                piece.SetActive(true);
                piece.transform.position = new Vector3(
                    pos.x, pos.y, piece.transform.position.z
                );
            }
        }

        // —— KINGS ——  
        // always re-enable & snap to e1/e8
        var whiteKing = WhitePieces.transform.Find("White King");
        if (whiteKing != null)
        {
            whiteKing.gameObject.SetActive(true);
            whiteKing.position = ChessUtils.CoordToWorld(new Vector2Int(4, 0),
                                                         whiteKing.position.z);
        }
        var blackKing = BlackPieces.transform.Find("Black King");
        if (blackKing != null)
        {
            blackKing.gameObject.SetActive(true);
            blackKing.position = ChessUtils.CoordToWorld(new Vector2Int(4, 7),
                                                         blackKing.position.z);
        }

        // —— CLEANUP ——  
        DeselectPiece();
        SelectedPiece = null;
        MoveHistory = "";
        WhiteTurn = true;
    }
    // Update is called once per frame
    void Update()
    {
        if (!Input.GetMouseButtonDown(0)) return;

        // 1) Fire a 2D‐ray through the mouse
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit2D[] hits = Physics2D.GetRayIntersectionAll(ray);

        if (hits.Length == 0) return;

        // 2) Sort by distance
        hits = hits.OrderBy(h => h.distance).ToArray();

        // 3) Try to hit a piece first
        var pieceHit = hits.FirstOrDefault(h =>
            h.collider.GetComponentInParent<PieceController>() != null
        );
        if (pieceHit.collider != null)
        {
            var pc = pieceHit.collider.GetComponentInParent<PieceController>();
            HandlePieceClick(pc.gameObject);
            return;
        }

        // 4) Otherwise try to hit a square
        var boxHit = hits.FirstOrDefault(h =>
            h.collider.GetComponentInParent<BoxController>() != null
        );
        if (boxHit.collider != null
            && SelectedPiece != null
            && !SelectedPiece.GetComponent<PieceController>().IsMoving())
        {
            var box = boxHit.collider.GetComponentInParent<BoxController>();
            SelectedPiece.GetComponent<PieceController>()
                         .MovePiece(box.transform.position);
        }
    }
    void HandlePieceClick(GameObject clicked)
    {
        // nothing selected → select
        if (SelectedPiece == null)
        {
            SelectPiece(clicked);
            return;
        }
        // same piece → deselect
        if (clicked == SelectedPiece)
        {
            DeselectPiece();
            return;
        }
        // your own other piece → switch
        if (clicked.tag == SelectedPiece.tag)
        {
            SelectPiece(clicked);
            return;
        }
        // enemy → capture
        SelectedPiece.GetComponent<PieceController>()
                     .MovePiece(clicked.transform.position);
    }
    public void SelectPiece(GameObject piece)
    {
        if (piece.tag == "White" && WhiteTurn)
        {
            DeselectPiece();
            SelectedPiece = piece;
            var sr = piece.GetComponent<SpriteRenderer>();
            sr.color = Color.yellow;
            var p = piece.transform.position;
            piece.transform.position = new Vector3(p.x, p.y, -1);
        }
    }

    public void DeselectPiece()
    {
        if (SelectedPiece == null) return;
        var sr = SelectedPiece.GetComponent<SpriteRenderer>();
        sr.color = Color.white;
        var p = SelectedPiece.transform.position;
        SelectedPiece.transform.position = new Vector3(p.x, p.y, 0);
        SelectedPiece = null;
    }
    public void EndTurn()
    {
        // Flip the active side
        WhiteTurn = !WhiteTurn;

        //  Always log a single “in check” if the side to move is attacked
        //  Find the king transform and the enemy pieces container
        Transform kingT = WhiteTurn
            ? WhitePieces.transform.Find("White King")
            : BlackPieces.transform.Find("Black King");
        Transform enemyRoot = WhiteTurn ? BlackPieces.transform : WhitePieces.transform;

        //    Locate the first attacker (if any)
        Transform attacker = enemyRoot
            .Cast<Transform>()
            .FirstOrDefault(t =>
                t.GetComponent<PieceController>()
                 .ValidateMovement(t.position, kingT.position, out _, true)
            );

        if (attacker != null)
            Debug.Log($"{(WhiteTurn ? "White" : "Black")} King is in check by: {attacker.name}");

        // If it’s Black’s turn, hand off to AI and skip stalemate logic
        if (!WhiteTurn)
        {
            bool blackInCheck = false;
            bool hasBlackMoves = false;
            foreach (Transform piece in BlackPieces.transform)
            {
                var pc = piece.GetComponent<PieceController>();
                if (!hasBlackMoves && HasValidMoves(piece.gameObject))
                    hasBlackMoves = true;
                if (piece.name.Contains("King") && pc.IsInCheck(piece.position))
                    blackInCheck = true;
            }
            if (!hasBlackMoves)
            {
                if (blackInCheck) Checkmate();
                else Stalemate();
                return;
            }

            // otherwise let Stockfish play
            StartCoroutine(DoAIMove());
            return;
        }
        // Otherwise (White’s turn), clear double‐step flags, check for stalemate/checkmate
        bool kingIsInCheck = false;
        bool hasValidMoves = false;

        foreach (Transform piece in WhitePieces.transform)
        {
            var pc = piece.GetComponent<PieceController>();
            if (!hasValidMoves && HasValidMoves(piece.gameObject))
                hasValidMoves = true;

            if (piece.name.Contains("Pawn"))
                pc.DoubleStep = false;
            else if (piece.name.Contains("King") && pc.IsInCheck(piece.position))
                kingIsInCheck = true;
        }
        if (!hasValidMoves)
        {
            if (kingIsInCheck) Checkmate();
            else Stalemate();
        }
    }
    IEnumerator DoAIMove()
    {
        yield return new WaitForSeconds(0.3f);

        string best = StockfishAI.GetBestMove(MoveHistory);

        if (string.IsNullOrEmpty(best))
        {
            Debug.LogWarning("Stockfish failed to return a move");
            EndTurn();
            yield break;
        }
        //  Engine says “(none)” when it’s been mated / has no legal reply
        if (best == "(none)")
        {
            Debug.Log("Black has no legal replies—game over.");            
            yield break;
        }

        var coords = ChessUtils.UCIToCoords(best);
        float fromX = coords[0].x + ChessUtils.MinCoord;
        float fromY = coords[0].y + ChessUtils.MinCoord;
        
        const float tol = 0.05f;  // a few centimeters of slack
        var fromT = BlackPieces.transform
            .Cast<Transform>()
            .FirstOrDefault(t =>
                Mathf.Abs(t.position.x - fromX) < tol &&
                Mathf.Abs(t.position.y - fromY) < tol
            );

        if (fromT == null)
        {
            Debug.LogError(
            $"[DoAIMove] couldn’t find Black piece “{best.Substring(0, 2)}” at ({fromX:F2}, {fromY:F2})"
            );
            EndTurn();
            yield break;
        }

        var pc = fromT.GetComponent<PieceController>();
        Vector3 target = ChessUtils.CoordToWorld(coords[1], fromT.position.z);

        // parse UCI into from/to
        string fromSq = best.Substring(0, 2);
        string toSq = best.Substring(2, 2);
        // grab the piece’s GameObject name
        string pieceName = fromT.name;
        // log it
        Debug.Log($"[AI Move] {pieceName} from {fromSq} to {toSq}");

        pc.MovePiece(target);

        while (pc.IsMoving())
            yield return null;

        EndTurn();
    }    
    public void AppendToHistory(string uciMove)
    {        
        MoveHistory += uciMove + " ";
    }
    bool HasValidMoves(GameObject piece)
    {
        PieceController pieceController = piece.GetComponent<PieceController>();
        GameObject encounteredEnemy;

        foreach (Transform square in Board.transform)
        {
            if (pieceController.ValidateMovement(piece.transform.position, new Vector3(square.position.x, square.position.y, piece.transform.position.z), out encounteredEnemy))
            {                
                return true;
            }
        }
        return false;
    }
    void Stalemate()
    {
        Debug.Log("Stalemate!");
    }
    void Checkmate()
    {
        Debug.Log("Checkmate!");
    }
}
