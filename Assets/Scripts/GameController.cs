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
    public bool RandomSetup = false;
    [Tooltip("If true, will place only a random subset of pieces")]
    public bool RandomSubset = false;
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

        if (RandomSetup)
            InitializeRandomSetup();
    }
    void InitializeRandomSetup()
    {
        // 1) Grab every square on the board
        List<Vector3> squares = Board.transform
            .Cast<Transform>()
            .Select(t => t.position)
            .ToList();

        // 2) Gather your piece objects
        var whiteList = WhitePieces.transform.Cast<Transform>()
            .Select(t => t.gameObject)
            .ToList();
        var blackList = BlackPieces.transform.Cast<Transform>()
            .Select(t => t.gameObject)
            .ToList();

        // 3) Optionally pick only a subset
        if (RandomSubset)
        {
            whiteList = whiteList.OrderBy(_ => Random.value)
                                 .Take(WhitePiecesCount)
                                 .ToList();
            blackList = blackList.OrderBy(_ => Random.value)
                                 .Take(BlackPiecesCount)
                                 .ToList();
        }

        // 4) Disable all pieces to start clean
        foreach (Transform t in WhitePieces.transform) t.gameObject.SetActive(false);
        foreach (Transform t in BlackPieces.transform) t.gameObject.SetActive(false);

        // 5) Combine and shuffle, so white/black don’t clump
        var allPieces = whiteList.Concat(blackList)
                                 .OrderBy(_ => Random.value)
                                 .ToList();

        // 6) Place each piece on a random remaining square
        foreach (var piece in allPieces)
        {
            int idx = Random.Range(0, squares.Count);
            Vector3 squarePos = squares[idx];
            squares.RemoveAt(idx);

            piece.SetActive(true);
            // preserve its original z so sprites stay on top
            piece.transform.position = new Vector3(
                squarePos.x,
                squarePos.y,
                piece.transform.position.z
            );
        }
        DeselectPiece();
        SelectedPiece = null;
        // reset move history so AI starts from scratch
        MoveHistory = "";
        WhiteTurn = true;
    }
    // Update is called once per frame
    void Update()
    {

    }
    public void SelectPiece(GameObject piece)
    {
        if (piece.tag == "White" && WhiteTurn == true)
        {
            DeselectPiece();
            SelectedPiece = piece;

            // Highlight
            SelectedPiece.GetComponent<SpriteRenderer>().color = Color.yellow;

            // Put above other pieces
            Vector3 newPosition = SelectedPiece.transform.position;
            newPosition.z = -1;
            SelectedPiece.transform.SetPositionAndRotation(newPosition, SelectedPiece.transform.rotation);
        }
    }
    public void DeselectPiece()
    {
        if (SelectedPiece != null)
        {
            // Remove highlight
            SelectedPiece.GetComponent<SpriteRenderer>().color = Color.white;

            // Put back on the same level as other pieces
            Vector3 newPosition = SelectedPiece.transform.position;
            newPosition.z = 0;
            SelectedPiece.transform.SetPositionAndRotation(newPosition, SelectedPiece.transform.rotation);

            SelectedPiece = null;
        }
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
