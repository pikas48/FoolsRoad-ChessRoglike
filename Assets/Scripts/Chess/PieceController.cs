using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class PieceController : MonoBehaviour
{
    public GameController GameController;
    public GameObject WhitePieces;
    public GameObject BlackPieces;
    public Sprite QueenSprite;
    public float MoveSpeed = 20;
    public float HighestRankY = 3.5f;
    public float LowestRankY = -3.5f;
    [HideInInspector]
    public bool DoubleStep = false;
    [HideInInspector]
    public bool MovingY = false;
    [HideInInspector]
    public bool MovingX = false;
    private Vector3 oldPosition;
    private Vector3 newPositionY;
    private Vector3 newPositionX;
    private bool moved = false;    
    // When false, GameController’s respawn logic will skip this piece
    public bool CanRespawn { get; set; } = true;
    private bool destroyAfterMove = false;

    private bool retaliateAfterMove = false;
    private PieceController retaliationShieldController = null;
    private Vector3 retaliationTarget;
    void Awake()
    {
        GameController = FindObjectOfType<GameController>();
        WhitePieces = GameController.WhitePieces;
        BlackPieces = GameController.BlackPieces;
        transform.SetParent(
            (tag == "White" ? WhitePieces : BlackPieces).transform, worldPositionStays: true);
    }
    Transform GetKingTransform()
    {
        var container = (tag == "White" ? WhitePieces : BlackPieces).transform;
        return container.Cast<Transform>()
                        .FirstOrDefault(t => t.name.Contains("King") && t.tag == tag);
    }
    // Use this for initialization
    void Start()
    {
        if (GameController == null) GameController = FindObjectOfType<GameController>();
        if (this.name.Contains("Knight")) MoveSpeed *= 2;        
    }
    // Update is called once per frame
    void Update()
    {
        if (MovingY || MovingX)
        {
            if (Mathf.Abs(oldPosition.x - newPositionX.x) == Mathf.Abs(oldPosition.y - newPositionX.y))
            {
                MoveDiagonally();
            }
            else
            {
                MoveSideBySide();
            }
        }
    }    
    public bool MovePiece(Vector3 newPosition, bool castling = false)
    {
        
        GameObject encounteredEnemy = null;
        newPosition.z = this.transform.position.z;
        this.oldPosition = this.transform.position;
        if (castling || ValidateMovement(oldPosition, newPosition, out encounteredEnemy))
        {
            // only log if it’s the player's move
            if (GameController.WhiteTurn)
            {
                string fromSq = ChessUtils.PosToUCI(this.transform.position);
                string toSq = ChessUtils.PosToUCI(newPosition);
                Debug.Log($"[MovePiece] {this.name} from {fromSq} to {toSq}");
            }
            // Double-step
            if (this.name.Contains("Pawn") && Mathf.Abs(oldPosition.y - newPosition.y) == 2)
            {
                this.DoubleStep = true;
            }
            // Promotion
            else if (this.name.Contains("Pawn") && (newPosition.y == HighestRankY || newPosition.y == LowestRankY))
            {
                this.Promote();
            }
            // Castling
            else if (this.name.Contains("King") && Mathf.Abs(oldPosition.x - newPosition.x) == 2)
            {
                if (oldPosition.x - newPosition.x == 2) // queenside castling
                {
                    GameObject rook = GetPieceOnPosition(oldPosition.x - 4, oldPosition.y, this.tag);
                    Vector3 newRookPosition = oldPosition;
                    newRookPosition.x -= 1;
                    rook.GetComponent<PieceController>().MovePiece(newRookPosition, true);
                }
                else if (oldPosition.x - newPosition.x == -2) // kingside castling
                {
                    GameObject rook = GetPieceOnPosition(oldPosition.x + 3, oldPosition.y, this.tag);
                    Vector3 newRookPosition = oldPosition;
                    newRookPosition.x += 1;
                    rook.GetComponent<PieceController>().MovePiece(newRookPosition, true);
                }
            }
            this.moved = true;
            this.newPositionY = newPosition;
            this.newPositionY.x = this.transform.position.x;
            this.newPositionX = newPosition;
            MovingY = true; // Start movement
            if (encounteredEnemy != null)
            {
                // ───── DevotP “no resurrection” ─────
                // If DevotP captured DemonBlack
                if (this.name.Contains("DevotP") && encounteredEnemy.tag == "DemonBlack")
                {
                    var pc = encounteredEnemy.GetComponent<PieceController>();
                    if (pc != null)
                        pc.CanRespawn = false;
                }
                Destroy(encounteredEnemy);
                if (this.tag == "White") GameController.LastMoveCaptured = true;
            }
            if (this.tag == "White" && encounteredEnemy == null) GameController.LastMoveCaptured = false;
            // ───── ShieldWP “retaliation” ─────
            // If enemy captured ANY pawn
            // see if friendly ShieldWP was sitting immediately left or right
            // If so, destroy the capturing piece.
            if (encounteredEnemy != null && (encounteredEnemy.name.EndsWith("P") || 
                encounteredEnemy.name.Contains("Pawn")) && (this.name.Contains("Pawn") || 
                this.name.Contains("Knight") || this.name.Contains("Bishop")))
            {
                // Convert the pawn’s square to file/rank:
                int capFile = Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord);
                int capRank = Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord);
                // only check left/right
                var dirs = new Vector2Int[] 
                {
                    new Vector2Int( 1,  0),
                    new Vector2Int(-1,  0),
                };
                foreach (var d in dirs)
                {
                    var sc = new Vector2Int(capFile + d.x, capRank + d.y);
                    if (sc.x < 0 || sc.x > 7) continue;           // off-board skip

                    var world = ChessUtils.CoordToWorld(sc, 0f);
                    var shield = GetPieceOnPosition(world.x, world.y);

                    if (shield != null
                     && shield.name.Contains("ShieldWP")
                     && shield.tag == encounteredEnemy.tag)
                    {
                        // don’t punish king captures
                        if (!this.name.Contains("King"))
                        {
                            destroyAfterMove = true;
                            retaliateAfterMove = true;
                            retaliationShieldController = shield.GetComponent<PieceController>();
                            retaliationTarget = newPosition;                            
                            return true;
                        }
                        break;
                    }
                }
            }
            // if captured a SpearP with a Knight or Bishop, destroy the capturer too
            if (encounteredEnemy != null && encounteredEnemy.name.Contains("SpearP")
                && (this.name.Contains("Knight") || this.name.Contains("Bishop")))
            {
                // 1) destroy the capturer
                destroyAfterMove = true;

                // 2) clear any stale selection/highlights
                GameController.DeselectPiece();

                // 3) flip the turn so control returns to the other side
                GameController.EndTurn();

                // 4) bail out early to avoid any further movement logic
                return true;
            }

            // ───── SlaveP “solidarity” ─────
            // If captured a SlaveP, also destroy one adjacent SlaveP (left or right) at random.
            if (encounteredEnemy != null && encounteredEnemy.name.Contains("SlaveP"))
            {
                // compute file/rank of the square where the SlaveP died
                int capFile = Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord);
                int capRank = Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord);
                // check left (-1) and right (+1)
                var dirs = new Vector2Int[] 
                {
                    new Vector2Int(-1, 0),
                    new Vector2Int( 1, 0)
                };
                var candidates = new List<GameObject>();
                foreach (var d in dirs)
                {
                    var sc = new Vector2Int(capFile + d.x, capRank + d.y);
                    // skip off-board
                    if (sc.x < 0 || sc.x > 7) continue;
                    // world position of that square
                    var world = ChessUtils.CoordToWorld(sc, this.transform.position.z);
                    var pawn = GetPieceOnPosition(world.x, world.y);
                    // if there’s a SlaveP of the same color, queue it
                    if (pawn != null
                     && pawn.name.Contains("SlaveP")
                     && pawn.tag == encounteredEnemy.tag)
                    {
                        candidates.Add(pawn);
                    }
                }
                if (candidates.Count > 0)
                {
                    // randomly pick one to destroy
                    int idx = Random.Range(0, candidates.Count);
                    Destroy(candidates[idx]);
                }
            }
            // only add to MoveHistory if this is *not* the rook's secondary castling move
            if (!castling)
                {
                    string uci = ChessUtils.PosToUCI(oldPosition) + ChessUtils.PosToUCI(newPosition);
                    GameController.AppendToHistory(uci);
                }
            return true;
        }
        else
        {
            GameController.GetComponent<AudioSource>().Play();
            return false;
        }
    }
    public bool ValidateMovement(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck = false)
    {
        bool isValid = false;
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);
        if ((oldPosition.x == newPosition.x && oldPosition.y == newPosition.y) || encounteredEnemy != null && encounteredEnemy.tag == this.tag)
        {
            return false;
        }
        if (this.name.Contains("King"))
        {
            // If the path is 1 square away in any direction
            if (Mathf.Abs(oldPosition.x - newPosition.x) <= 1 && Mathf.Abs(oldPosition.y - newPosition.y) <= 1)
            {
                if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                {
                    isValid = true;
                }
            }
            // Check for castling
            else if (Mathf.Abs(oldPosition.x - newPosition.x) == 2 && oldPosition.y == newPosition.y && this.moved == false)
            {
                if (oldPosition.x - newPosition.x == 2) // queenside castling
                {
                    GameObject rook = GetPieceOnPosition(oldPosition.x - 4, oldPosition.y, this.tag);
                    if (rook != null && rook.name.Contains("Rook") && rook.GetComponent<PieceController>().moved == false &&
                        CountPiecesBetweenPoints(oldPosition, rook.transform.position, Direction.Horizontal) == 0)
                    {
                        if (excludeCheck == true ||
                            (excludeCheck == false &&
                             IsInCheck(new Vector3(oldPosition.x - 0, oldPosition.y)) == false &&
                             IsInCheck(new Vector3(oldPosition.x - 1, oldPosition.y)) == false &&
                             IsInCheck(new Vector3(oldPosition.x - 2, oldPosition.y)) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                else if (oldPosition.x - newPosition.x == -2) // kingside castling
                {
                    GameObject rook = GetPieceOnPosition(oldPosition.x + 3, oldPosition.y, this.tag);
                    if (rook != null && rook.name.Contains("Rook") && rook.GetComponent<PieceController>().moved == false &&
                        CountPiecesBetweenPoints(oldPosition, rook.transform.position, Direction.Horizontal) == 0)
                    {
                        if (excludeCheck == true ||
                            (excludeCheck == false &&
                             IsInCheck(new Vector3(oldPosition.x + 0, oldPosition.y)) == false &&
                             IsInCheck(new Vector3(oldPosition.x + 1, oldPosition.y)) == false &&
                             IsInCheck(new Vector3(oldPosition.x + 2, oldPosition.y)) == false))
                        {
                            isValid = true;
                        }
                    }
                }
            }
        }
        if (this.name.Contains("Rook") || this.name.Contains("Queen"))
        {
            // If the path is a straight horizontal or vertical line
            if ((oldPosition.x == newPosition.x && CountPiecesBetweenPoints(oldPosition, newPosition, Direction.Vertical) == 0) ||
                (oldPosition.y == newPosition.y && CountPiecesBetweenPoints(oldPosition, newPosition, Direction.Horizontal) == 0))
            {
                if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                {
                    isValid = true;
                }
            }
        }
        if (this.name.Contains("Bishop") || this.name.Contains("Queen"))
        {
            // If the path is a straight diagonal line
            if (Mathf.Abs(oldPosition.x - newPosition.x) == Mathf.Abs(oldPosition.y - newPosition.y) &&
                CountPiecesBetweenPoints(oldPosition, newPosition, Direction.Diagonal) == 0)
            {
                if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                {
                    isValid = true;
                }
            }
        }
        if (this.name.Contains("Knight"))
        {            
                // If the path is an 'L' shape
                if ((Mathf.Abs(oldPosition.x - newPosition.x) == 1 && Mathf.Abs(oldPosition.y - newPosition.y) == 2) ^
                    (Mathf.Abs(oldPosition.x - newPosition.x) == 2 && Mathf.Abs(oldPosition.y - newPosition.y) == 1))
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }                   
        }
        //custom knights

        if (this.name.Contains("Pawn"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // Check if en passant is available
                    if (otherPiece == null)
                    {
                        otherPiece = GetPieceOnPosition(newPosition.x, oldPosition.y);
                        if (otherPiece != null && otherPiece.GetComponent<PieceController>().DoubleStep == false)
                        {
                            otherPiece = null;
                        }
                    }
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
            // Double-step
            else if ((!moved && this.tag == "White" && oldPosition.x == newPosition.x && oldPosition.y + 2 == newPosition.y) ||
                     (!moved && this.tag == "Black" && oldPosition.x == newPosition.x && oldPosition.y - 2 == newPosition.y))
            {
                if (GetPieceOnPosition(newPosition.x, newPosition.y) == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
            }
        }
        //customs pawns
        if (this.name.Contains("ArcherP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {                    
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
            else if (this.tag == "White" && oldPosition.y + 2 == newPosition.y)
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);
                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 2 || oldPosition.x == newPosition.x + 2)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag && !otherPiece.name.Contains("King"))
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
        }
        if (this.name.Contains("SpearP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }            
        }
        if (this.name.Contains("GuardP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
            else if (!isValid)
            {
                // only consider block‐moves when the king is already in check
                Transform kingT = GetKingTransform();
                if (kingT != null && IsInCheck(kingT.position))
                {
                    var enemyContainer = (tag == "White" ? BlackPieces : WhitePieces).transform;
                    foreach (Transform enemy in enemyContainer)
                    {
                        string en = enemy.name;
                        if ((en.Contains("Rook") || en.Contains("Bishop") || en.Contains("Queen")) &&
                            enemy.GetComponent<PieceController>()
                                 .ValidateMovement(enemy.position, kingT.position, out _, true))
                        {
                            // compute all intervening squares
                            Vector2Int kC = new Vector2Int(
                                Mathf.RoundToInt(kingT.position.x - ChessUtils.MinCoord),
                                Mathf.RoundToInt(kingT.position.y - ChessUtils.MinCoord));
                            Vector2Int eC = new Vector2Int(
                                Mathf.RoundToInt(enemy.position.x - ChessUtils.MinCoord),
                                Mathf.RoundToInt(enemy.position.y - ChessUtils.MinCoord));
                            int dx = eC.x - kC.x, dy = eC.y - kC.y;
                            int sx = dx == 0 ? 0 : dx / Mathf.Abs(dx);
                            int sy = dy == 0 ? 0 : dy / Mathf.Abs(dy);
                            var between = new List<Vector2Int>();
                            var cursor = kC + new Vector2Int(sx, sy);
                            while (cursor != eC)
                            {
                                between.Add(cursor);
                                cursor += new Vector2Int(sx, sy);
                            }

                            // only allow block if we land on one of those squares
                            Vector2Int target = new Vector2Int(
                                Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord),
                                Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord));
                            if (between.Contains(target))
                            {
                                // **new**: ensure that, *after* moving, the king is not in check
                                if (excludeCheck || (!excludeCheck && !IsInCheck(newPosition)))
                                {
                                    isValid = true;
                                    encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);
                                }
                            }
                            break;
                        }
                    }
                }
            }
        }
        if (this.name.Contains("AmbushP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if (this.tag == "White" && oldPosition.y + 1 == newPosition.y)
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
            // **backward‐diagonal capture**
            else if (this.tag == "White" && oldPosition.y - 1 == newPosition.y
            && (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);
                // only capture if there's an enemy there
                if (otherPiece != null && otherPiece.tag != this.tag)
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                        isValid = true;
                }
                encounteredEnemy = otherPiece;
            }
        }
        if (this.name.Contains("TestSubjP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
        }
        if (this.name.Contains("ShieldWP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
        }
        if (this.name.Contains("RoyalP"))
        {
            bool isWhite = this.tag == "White";
            int dir = isWhite ? 1 : -1;// +1 for White, –1 for Black
            float oldY = oldPosition.y;
            float newY = newPosition.y;
            // 1) figure out max forward steps (1 or 2)
            int maxStep = 1;
            Transform kingT = GetKingTransform();
            if (kingT != null && kingT.tag == this.tag)
            {
                float kingY = kingT.position.y;
                // for White: king above pawn → allow 2; for Black: king below pawn → allow 2
                if ((isWhite && kingY > oldY) || (!isWhite && kingY < oldY))
                    maxStep = 2;
            }
            // 2) forward movement (1 or 2 squares)
            if (oldPosition.x == newPosition.x)
            {
                int dy = Mathf.RoundToInt((newY - oldY) * dir);  // positive if moving “forward”
                if (dy >= 1 && dy <= maxStep)
                {
                    // must be empty all the way
                    bool pathClear = true;
                    for (int step = 1; step <= dy; step++)
                    {
                        var testPos = new Vector2(oldPosition.x, oldY + step * dir);
                        if (GetPieceOnPosition(testPos.x, testPos.y) != null)
                        {
                            pathClear = false;
                            break;
                        }
                    }
                    if (pathClear)
                    {
                        if (excludeCheck || (!excludeCheck && !IsInCheck(newPosition)))
                            isValid = true;
                    }
                }
            }
            // 3) single-step diagonal capture
            else if (Mathf.Abs(newPosition.x - oldPosition.x) == 1
                     && newY == oldY + dir)
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);
                if (otherPiece != null && otherPiece.tag != this.tag)
                {
                    if (excludeCheck || (!excludeCheck && !IsInCheck(newPosition)))
                        isValid = true;
                    encounteredEnemy = otherPiece;
                }
            }
        }
        if (this.name.Contains("ScavP"))
        {
            // ───── ScavP “scavenger dash” ─────
            // 1) Standard pawn-like move: one forward or diagonal capture
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
                (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);
                // 1a) single-square forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                        isValid = true;
                }
                // 1b) one-square diagonal capture
                else if (Mathf.Abs(oldPosition.x - newPosition.x) == 1
                         && otherPiece != null && otherPiece.tag != this.tag)
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                        isValid = true;
                }
                encounteredEnemy = otherPiece;
            }
            // 2) Extra two-square dash if White and last turn captured an enemy
            else if (this.tag == "White" && GameController.LastMoveCaptured
                     && oldPosition.x == newPosition.x
                     && oldPosition.y + 2 == newPosition.y)
            {
                // both intermediate and destination squares must be empty
                bool pathClear =
                    GetPieceOnPosition(newPosition.x, oldPosition.y + 1) == null &&
                    GetPieceOnPosition(newPosition.x, newPosition.y) == null;
                if (pathClear && (excludeCheck || !IsInCheck(newPosition)))
                    isValid = true;
                // no capture on a dash
                encounteredEnemy = null;
            }
        }
        if (this.name.Contains("SlaveP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
        }
        if (this.name.Contains("DevotP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
        }
        if (this.name.Contains("HdogP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
        }        
        if (this.name.Contains("WolfP"))
        {
            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
               (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // If moving forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
                // If moving diagonally
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // If an enemy piece is encountered
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        {
                            isValid = true;
                        }
                    }
                }
                encounteredEnemy = otherPiece;
            }
        }
        return isValid;
    }
    GameObject GetPieceOnPosition(float positionX, float positionY, string color = null)
    {
        if (color == null || color.ToLower() == "white")
        {
            foreach (Transform piece in WhitePieces.transform)
            {
                if (piece.position.x == positionX && piece.position.y == positionY)
                {
                    return piece.gameObject;
                }
            }
        }
        if (color == null || color.ToLower() == "black")
        {
            foreach (Transform piece in BlackPieces.transform)
            {
                if (piece.position.x == positionX && piece.position.y == positionY)
                {
                    return piece.gameObject;
                }
            }
        }
        return null;
    }
    int CountPiecesBetweenPoints(Vector3 pointA, Vector3 pointB, Direction direction)
    {
        int count = 0;
        foreach (Transform piece in WhitePieces.transform)
        {
            if ((direction == Direction.Horizontal && piece.position.x > Mathf.Min(pointA.x, pointB.x) && piece.position.x < Mathf.Max(pointA.x, pointB.x) && piece.position.y == pointA.y) ||
                (direction == Direction.Vertical && piece.position.y > Mathf.Min(pointA.y, pointB.y) && piece.position.y < Mathf.Max(pointA.y, pointB.y) && piece.position.x == pointA.x))
            {
                count++;
            }
            else if (direction == Direction.Diagonal && piece.position.x > Mathf.Min(pointA.x, pointB.x) && piece.position.x < Mathf.Max(pointA.x, pointB.x) &&
                     ((pointA.y - pointA.x == pointB.y - pointB.x && piece.position.y - piece.position.x == pointA.y - pointA.x) ||
                      (pointA.y + pointA.x == pointB.y + pointB.x && piece.position.y + piece.position.x == pointA.y + pointA.x)))
            {
                count++;
            }
        }
        foreach (Transform piece in BlackPieces.transform)
        {
            if ((direction == Direction.Horizontal && piece.position.x > Mathf.Min(pointA.x, pointB.x) && piece.position.x < Mathf.Max(pointA.x, pointB.x) && piece.position.y == pointA.y) ||
                (direction == Direction.Vertical && piece.position.y > Mathf.Min(pointA.y, pointB.y) && piece.position.y < Mathf.Max(pointA.y, pointB.y) && piece.position.x == pointA.x))
            {
                count++;
            }
            else if (direction == Direction.Diagonal && piece.position.x > Mathf.Min(pointA.x, pointB.x) && piece.position.x < Mathf.Max(pointA.x, pointB.x) &&
                     ((pointA.y - pointA.x == pointB.y - pointB.x && piece.position.y - piece.position.x == pointA.y - pointA.x) ||
                      (pointA.y + pointA.x == pointB.y + pointB.x && piece.position.y + piece.position.x == pointA.y + pointA.x)))
            {
                count++;
            }
        }
        return count;
    }        
    public bool IsInCheck(Vector3 potentialPosition)
    {
        bool isInCheck = false;
        Vector3 original = transform.position;
        transform.position = potentialPosition;
        var kingT = GetKingTransform();
        if (kingT == null)
        {
            Debug.LogError($"{tag} King not found under {(tag == "White" ? "WhitePieces" : "BlackPieces")}!");
            transform.position = original;
            return false;
        }
        Vector3 kingPos = kingT.position;
        var enemyContainer = (tag == "White" ? BlackPieces : WhitePieces).transform;
        foreach (Transform enemy in enemyContainer)
        {
            // skip the piece that would be captured
            if (enemy.position.x == potentialPosition.x
             && enemy.position.y == potentialPosition.y)
                continue;
            if (enemy.GetComponent<PieceController>()
                     .ValidateMovement(enemy.position, kingPos, out _, true))
            {
                isInCheck = true;
                break;
            }
        }
        transform.position = original;
        return isInCheck;        
    }
    void MoveSideBySide()
    {
        if (MovingY == true)
        {
            this.transform.SetPositionAndRotation(Vector3.Lerp(this.transform.position, newPositionY, Time.deltaTime * MoveSpeed), this.transform.rotation);
            if (this.transform.position == newPositionY)
            {
                MovingY = false;
                MovingX = true;
            }
        }
        if (MovingX == true)
        {
            this.transform.SetPositionAndRotation(Vector3.Lerp(this.transform.position, newPositionX, Time.deltaTime * MoveSpeed), this.transform.rotation);
            if (this.transform.position == newPositionX)
            {
                this.transform.SetPositionAndRotation(newPositionX, this.transform.rotation);
                MovingX = false;
                if (GameController.SelectedPiece != null)
                {
                    GameController.DeselectPiece();
                    GameController.EndTurn();
                }
            }
            // ───── execute scheduled ShieldWP retaliation ─────
            if (retaliateAfterMove && retaliationShieldController != null)
            {
                retaliationShieldController.MovePiece(retaliationTarget, true);
                retaliateAfterMove = false;
                retaliationShieldController = null;
            }
            if (destroyAfterMove) Destroy(gameObject);
        }
    }
    void MoveDiagonally()
    {
        if (MovingY == true)
        {
            this.transform.SetPositionAndRotation(Vector3.Lerp(this.transform.position, newPositionX, Time.deltaTime * MoveSpeed), this.transform.rotation);
            if (this.transform.position == newPositionX)
            {
                this.transform.SetPositionAndRotation(newPositionX, this.transform.rotation);
                MovingY = false;
                MovingX = false;
                if (GameController.SelectedPiece != null)
                {
                    GameController.DeselectPiece();
                    GameController.EndTurn();
                }
                // ───── execute scheduled ShieldWP retaliation ─────
                if (retaliateAfterMove && retaliationShieldController != null)
                {
                    retaliationShieldController.MovePiece(retaliationTarget, true);
                    retaliateAfterMove = false;
                    retaliationShieldController = null;
                }
                if (destroyAfterMove) Destroy(gameObject);
            }
        }
    }
    void Promote()
    {
        this.name = this.name.Replace("Pawn", "Queen");
        this.GetComponent<SpriteRenderer>().sprite = QueenSprite;
    }
    public bool IsMoving()
    {
        return MovingX || MovingY;
    }
    enum Direction
    {
        Horizontal,
        Vertical,
        Diagonal
    }
}
