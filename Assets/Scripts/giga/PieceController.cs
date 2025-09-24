using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class PieceController : MonoBehaviour
{
    #region Refs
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
    [HideInInspector]
    public Color OriginalColor;

    private bool retaliateAfterMove = false;
    private PieceController retaliationShieldController = null;
    private Vector3 retaliationTarget;
    [HideInInspector]
    public bool AllowSynergyMove = false;
    [HideInInspector]
    public bool ForceInstantMove = false;
    [HideInInspector]
    public bool IsShielded = false;
    [SerializeField] private GameObject shieldEffectPrefab;
    public GameObject activeShieldFx;
    [SerializeField] private bool isKing;             // tick this on your King prefab in Inspector
    public bool IsKing => isKing || name.Contains("King"); // name fallback if you prefer
    
    #endregion
    void Awake()
    {
        GameController = FindObjectOfType<GameController>();
        WhitePieces = GameController.WhitePieces;
        BlackPieces = GameController.BlackPieces;
        if (!FindObjectOfType<GameController>().IsInShopPhase)
        {
            transform.SetParent(
                (tag == "White" ? WhitePieces : BlackPieces).transform,
                worldPositionStays: true);
        }
        // Store original color
        var sr = GetComponent<SpriteRenderer>();
      
        if (sr != null)
            OriginalColor = sr.color;          
    }    
    Transform GetKingTransform()
    {
        var container = (tag == "White" ? WhitePieces : BlackPieces).transform;
        return container.Cast<Transform>()
                        .FirstOrDefault(t => t.name.Contains("King") && t.tag == tag);
    }
    void Start()
    {
        if (GameController == null) GameController = FindObjectOfType<GameController>();
        if (this.name.Contains("Knight")) MoveSpeed *= 2; 
    }
    void Update()
    {
        if (GameController.IsInShopPhase) return;

        var sr = GetComponent<SpriteRenderer>();
        if (IsShielded)
            sr.color = Color.cyan;
        else if (GameController.SelectedPiece == this.gameObject)
            sr.color = Color.yellow;
        else if ((GameController.attackChosenPawn != null && GameController.attackChosenPawn == this) ||
         (GameController.defendChosenPawn != null && GameController.defendChosenPawn == this))
            sr.color = Color.yellow;
        else
            sr.color = OriginalColor;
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
    public bool MovePiece(Vector3 newPosition, bool castling = false, bool force = false)
    {
        if (GameController.IsInShopPhase) return false;

        GameObject encounteredEnemy = null;
        // keep z constant
        newPosition.z = transform.position.z;
        this.oldPosition = transform.position;
        if (ForceInstantMove)
        {
            // For developer or special cases only
            transform.position = newPosition;
            return true;
        }
        if (this.name.Contains("WardK"))
        {
            ApplyWardKShield(newPosition);
        }
        // validate move (or castle)…
        if (force || castling || ValidateMovement(oldPosition, newPosition, out encounteredEnemy))
        {
            if (force && encounteredEnemy == null)
            {
                // Force mode: manually check if enemy is on target
                encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);
            }
            if (force && encounteredEnemy == this.gameObject)
            {
                Debug.LogWarning($"[MovePiece] Rejecting forced move to own square: {name}");
                return false;
            }
                // ───── KING-SAFETY GUARD ─────
            // Don’t allow a move that leaves our own king in check.
            // We simulate “this piece at newPosition” and, if capturing, ignore the captured enemy during the check test.
            if (!force && !castling)
            {
                // Build ignore list: always ignore THIS moving piece; also ignore the captured target if any
                if (encounteredEnemy != null)
                {
                    var ignored = new GameObject[] { this.gameObject, encounteredEnemy };
                    if (IsInCheck(newPosition, ignored))
                    {
                        // this move would leave our king in check → reject
                        GameController.GetComponent<AudioSource>().Play();
                        return false;
                    }
                }
                else
                {
                    var ignored = new GameObject[] { this.gameObject };
                    if (IsInCheck(newPosition, ignored))
                    {
                        GameController.GetComponent<AudioSource>().Play();
                        return false;
                    }
                }
            }
            // ─────────────────────────────
            // CavalryK special path capture
            if (this.name.Contains("CavalryK"))
            {
                CapturePawnsOnCavalryPath(oldPosition, newPosition);
            }
            // ——— Logging ———
            if (GameController.WhiteTurn)
            {
                string fromSq = ChessUtils.PosToUCI(transform.position);
                string toSq = ChessUtils.PosToUCI(newPosition);
                Debug.Log($"[MovePiece] {name} from {fromSq} to {toSq}");
            }

            // ——— Pawn double-step & promotion & castling ———
            if (name.Contains("Pawn") && Mathf.Abs(oldPosition.y - newPosition.y) == 2)
            {
                DoubleStep = true;
            }
            else if (name.Contains("Pawn") && (newPosition.y == HighestRankY || newPosition.y == LowestRankY))
            {
                Promote(newPosition);
            }
            else if (this.name == "King" && Mathf.Abs(oldPosition.x - newPosition.x) == 2)
            {
                // queenside?
                if (oldPosition.x - newPosition.x == 2)
                {
                    GameObject rook = GetPieceOnPosition(oldPosition.x - 4, oldPosition.y, tag);
                    Vector3 newRookPos = oldPosition; newRookPos.x -= 1;
                    rook.GetComponent<PieceController>().MovePiece(newRookPos, true);
                }
                else // kingside
                {
                    GameObject rook = GetPieceOnPosition(oldPosition.x + 3, oldPosition.y, tag);
                    Vector3 newRookPos = oldPosition; newRookPos.x += 1;
                    rook.GetComponent<PieceController>().MovePiece(newRookPos, true);
                }
            }

            // ——— Start the actual move animation ———
            moved = true;
            newPositionY = newPosition; newPositionY.x = transform.position.x;
            newPositionX = newPosition;
            MovingY = true;
            if (tag == "White" && GameController != null)
                GameController.LastWhiteMovedPiece = this;

            // ——— Special‐capture logic ———
            if (encounteredEnemy != null)
            {
                // DevotP: prevent respawn of DemonBlack
                if (name.Contains("DevotP") && encounteredEnemy.tag == "DemonBlack")
                    encounteredEnemy.GetComponent<PieceController>().CanRespawn = false;

                // ───── SpearP “thorns” ─────
                if (encounteredEnemy.name.Contains("SpearP") &&
                    (name.Contains("Knight") || name.Contains("Bishop")))
                {
                    // pretend both attacker & pawn no longer exist
                    var ignored = new GameObject[] { this.gameObject, encounteredEnemy };

                    // test pawn’s friendly king
                    var spearpPC = encounteredEnemy.GetComponent<PieceController>();
                    Transform friendlyK = spearpPC.GetKingTransform();
                    bool friendlyInCheck = spearpPC.IsInCheck(friendlyK.position, ignored);

                    // test capturer’s own king
                    Transform capturerK = GetKingTransform();
                    bool capturerInCheck = IsInCheck(capturerK.position, ignored);

                    // now do the actual capture
                    DeactivateAndDestroy(encounteredEnemy);
                    if (tag == "White") GameController.LastMoveCaptured = true;

                    // only self-destruct if neither king is left in check
                    if (!friendlyInCheck && !capturerInCheck)
                        destroyAfterMove = true;

                    GameController.skipNextAICallToEndTurn = true;
                    GameController.DeselectPiece();
                    GameController.EndTurn();
                    return true;
                }
                // ───── ShieldWP “retaliation w/ move‐safety” ─────
                var enemyType = encounteredEnemy.GetComponent<PieceType>()?.TypeName;
                if ((enemyType == "Pawn" || encounteredEnemy.name.Contains("Pawn")) &&
                    (name.Contains("Knight") || name.Contains("Bishop") || name.Contains("Pawn")))
                {
                    // 1) destroy the pawn that was just taken
                    DeactivateAndDestroy(encounteredEnemy);
                    if (tag == "White") GameController.LastMoveCaptured = true;

                    // 2) find any ShieldWP immediately left/right of that square
                    int capFile = Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord);
                    int capRank = Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord);
                    foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0) })
                    {
                        var sc = new Vector2Int(capFile + d.x, capRank + d.y);
                        if (sc.x < 0 || sc.x > 7) continue;
                        var world = ChessUtils.CoordToWorld(sc, 0f);
                        var shield = GetPieceOnPosition(world.x, world.y);
                        if (shield == null ||
                            !shield.name.Contains("ShieldWP") ||
                            shield.tag != encounteredEnemy.tag ||
                            this.name.Contains("King"))
                            continue;

                        // 3) simulate that shield moves to the capture‐square
                        var shieldPC = shield.GetComponent<PieceController>();
                        var oldPos = shield.transform.position;
                        var oldParent = shield.transform.parent;
                        shield.transform.position = newPosition;

                        // 4) build ignore‐list for the captured piece (the attacker)
                        var ignored = new GameObject[] { this.gameObject };

                        // 5) test both kings
                        Transform whiteK = shieldPC.GetKingTransform();                                  // white king :contentReference[oaicite:0]{index=0}:contentReference[oaicite:1]{index=1}
                        bool whiteInCheck = shieldPC.IsInCheck(whiteK.position, ignored);                // uses ignore-list overload :contentReference[oaicite:2]{index=2}:contentReference[oaicite:3]{index=3}

                        Transform blackK = GetKingTransform();                                          // black king
                        bool blackInCheck = IsInCheck(blackK.position, ignored);

                        // 6) restore shield
                        shield.transform.position = oldPos;
                        shield.transform.SetParent(oldParent, worldPositionStays: true);

                        // 7) only schedule retaliation if safe for both sides
                        if (!whiteInCheck && !blackInCheck)
                        {
                            destroyAfterMove = true;
                            retaliateAfterMove = true;
                            retaliationShieldController = shieldPC;
                            retaliationTarget = newPosition;

                            GameController.skipNextAICallToEndTurn = true;
                            // end Black’s turn immediately so highlights clear
                            GameController.DeselectPiece();
                            GameController.EndTurn();
                        }
                        return true;
                    }
                }
                // SlaveP “solidarity”
                if (encounteredEnemy.name.Contains("SlaveP"))
                {
                    int capFile = Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord);
                    int capRank = Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord);
                    var dirs = new[] { new Vector2Int(-1, 0), new Vector2Int(1, 0) };
                    var candidates = new List<GameObject>();
                    foreach (var d in dirs)
                    {
                        var sc = new Vector2Int(capFile + d.x, capRank + d.y);
                        if (sc.x < 0 || sc.x > 7) continue;
                        var world = ChessUtils.CoordToWorld(sc, transform.position.z);
                        var pawn = GetPieceOnPosition(world.x, world.y);
                        if (pawn != null &&
                            pawn.name.Contains("SlaveP") &&
                            pawn.tag == encounteredEnemy.tag)
                        {
                            candidates.Add(pawn);
                        }
                    }
                    if (candidates.Count > 0)
                        DeactivateAndDestroy(candidates[Random.Range(0, candidates.Count)]);
                }

                // …and finally, any other capture
                DeactivateAndDestroy(encounteredEnemy);
                if (tag == "White") GameController.LastMoveCaptured = true;
            }
            else if (tag == "White")
            {
                GameController.LastMoveCaptured = false;
            }

            // ——— Record in history & finish ———
            if (!castling)
            {
                string uci = ChessUtils.PosToUCI(oldPosition)
                           + ChessUtils.PosToUCI(newPosition);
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

        // ——— Capture Immunity: MahoBUP only (blocks Bishops & Knights) ———
        if (encounteredEnemy != null && encounteredEnemy.tag != this.tag && encounteredEnemy.name.Contains("MahoBUP"))
        {
            // treat all knight-types (…Knight, CavalryK, KGuardK, etc.) as “knights”
            bool attackerIsKnight = this.name.Contains("Knight") || this.name.EndsWith("K");
            // treat all bishop-types (…Bishop, ElepB, MahoB, etc.) as “bishops”
            bool attackerIsBishop = this.name.Contains("Bishop") || this.name.EndsWith("B");

            if (attackerIsKnight || attackerIsBishop)
                return false; // cannot capture MahoBUP
        }
        // Shield Check
        if (encounteredEnemy != null && encounteredEnemy.tag != this.tag && encounteredEnemy.GetComponent<PieceController>().IsShielded)
        {
            // Cannot capture a shielded piece
            return false;
        }
        // Bush rule: ONLY the King may capture a piece that is in a bush
        if (encounteredEnemy != null)
        {
            var enemyPc = encounteredEnemy.GetComponent<PieceController>();
            if (enemyPc != null && enemyPc.IsInBush() && enemyPc.tag != this.tag)
            {
                if (!IsKing) return false; // non-king cannot capture a bush piece
            }
        }
        // Early return only if not synergy move
        if (!AllowSynergyMove && ((oldPosition.x == newPosition.x && oldPosition.y == newPosition.y) || (encounteredEnemy != null && encounteredEnemy.tag == this.tag)))
        {
            return false;
        }
        if (this.name.Contains("Pawn"))
        {
            bool boosted = IsAdjacentToFriendlyCptK(oldPosition);

            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && (oldPosition.y + 1 == newPosition.y || (boosted && oldPosition.y + 2 == newPosition.y))) ||
                (this.tag == "Black" && (oldPosition.y - 1 == newPosition.y || (boosted && oldPosition.y - 2 == newPosition.y))))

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
                        if (otherPiece.name.Contains("MahoB"))
                        {
                            isValid = false;
                        }
                        else if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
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
                if (GetPieceOnPosition(newPosition.x, newPosition.y) == null &&
                CountPiecesBetweenPoints(oldPosition, newPosition, Direction.Vertical) == 0)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        isValid = true;
                    }
                }
            }
        }
        if (this.name.Contains("King"))
        {
            // 1-square king step (including capture)
            if (Mathf.Abs(oldPosition.x - newPosition.x) <= 1 && Mathf.Abs(oldPosition.y - newPosition.y) <= 1)
            {
                // Never land on a friendly piece
                var occupant = GetPieceOnPosition(newPosition.x, newPosition.y);
                if (occupant != null && occupant.tag == this.tag)
                    return false;

                // Build an ignore set for the attack scan:
                //  - ignore *this* king (we're moving it)
                //  - if capturing, also ignore the captured piece (it would be gone)
                var ignore = new List<GameObject> { this.gameObject };
                if (occupant != null && occupant.tag != this.tag)
                    ignore.Add(occupant);

                // Who could attack this square? The *other* side.
                string enemyTag = (this.tag == "White") ? "Black" : "White";

                // Hard block: king cannot enter an attacked square.
                bool attacked = IsSquareAttackedBy(enemyTag, newPosition, ignore);
                if (attacked)
                    return false;

                // Also keep your existing king-safety (redundant but safe)
                if (excludeCheck || !IsInCheck(newPosition))
                    return true;

                return false;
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
        if (this.name.Contains("CamoufR") || this.name.Contains("WallR") || this.name.Contains("Rook") || this.name.Contains("Queen") || this.name.Contains("Vizier"))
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
        if (this.name.Contains("Bishop") || this.name.Contains("Queen") || this.name.Contains("Vizier"))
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
        //custom bishops
        if (this.name.Contains("MahoB"))
        {
            if (Mathf.Abs(oldPosition.x - newPosition.x) == Mathf.Abs(oldPosition.y - newPosition.y) &&
                CountPiecesBetweenPoints(oldPosition, newPosition, Direction.Diagonal) == 0)
            {
                if (excludeCheck || !IsInCheck(newPosition))
                {
                    isValid = true;
                }
            }
        }
        //custom kings
        if (this.name.Contains("WarKing"))
        {
            bool isKingStep = Mathf.Abs(oldPosition.x - newPosition.x) <= 1 && Mathf.Abs(oldPosition.y - newPosition.y) <= 1;

            if (isKingStep)
            {
                // Always get what's there
                encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

                if (encounteredEnemy != null && encounteredEnemy.tag == this.tag)
                {
                    isValid = false;
                }
                else if (excludeCheck || !IsInCheck(newPosition))
                {
                    isValid = true;
                }
            }
            else
            {
                // Knight-style L-shape
                bool isKnightMove =
                    (Mathf.Abs(oldPosition.x - newPosition.x) == 1 && Mathf.Abs(oldPosition.y - newPosition.y) == 2) ||
                    (Mathf.Abs(oldPosition.x - newPosition.x) == 2 && Mathf.Abs(oldPosition.y - newPosition.y) == 1);

                if (isKnightMove)
                {
                    // Always get what's there
                    encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

                    if (encounteredEnemy != null && encounteredEnemy.tag == this.tag)
                    {
                        // Can't capture own piece
                        isValid = false;
                    }
                    else if (encounteredEnemy != null && encounteredEnemy.tag != this.tag && encounteredEnemy.name.Contains("King"))
                    {
                        // Can't capture enemy king with L-shape
                        isValid = false;
                    }
                    else if (excludeCheck || !IsInCheck(newPosition))
                    {
                        // Only allow L-shape if landing square is safe
                        isValid = true;
                    }
                }
            }
        }
        if (this.name == "UPWarKing")
        {
            int dx = Mathf.Abs(Mathf.RoundToInt(oldPosition.x - newPosition.x));
            int dy = Mathf.Abs(Mathf.RoundToInt(oldPosition.y - newPosition.y));

            bool kingStep = dx <= 1 && dy <= 1 && !(dx == 0 && dy == 0);
            bool l2x1 = (dx == 2 && dy == 1) || (dx == 1 && dy == 2);
            bool l3x1 = (dx == 3 && dy == 1) || (dx == 1 && dy == 3);

            if (!(kingStep || l2x1 || l3x1))
                return false;

            // what's on target?
            encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

            // never land on own team
            if (encounteredEnemy != null && encounteredEnemy.tag == this.tag)
                return false;

            // for ANY L-move (2×1 or 3×1), cannot capture an enemy King
            if ((l2x1 || l3x1) &&
                encounteredEnemy != null &&
                encounteredEnemy.tag != this.tag &&
                encounteredEnemy.name.Contains("King"))
                return false;

            if (excludeCheck || !IsInCheck(newPosition))
                return true;

            return false;
        }
        if (this.name.Contains("BmKing"))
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
        if (this.name.Contains("CommandKing"))
        {
            // Normal king movement, no capture allowed
            if (Mathf.Abs(oldPosition.x - newPosition.x) <= 1 && Mathf.Abs(oldPosition.y - newPosition.y) <= 1)
            {
                if (encounteredEnemy == null)  // cannot capture!
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                    {
                        isValid = true;
                    }
                }
                else
                {
                    isValid = false;  // can't capture at all
                }
            }
        }
        //custom knights
        if (this.name == "KGuardK")
        {
            // Check for normal 2x1 move
            bool normalL =
                (Mathf.Abs(oldPosition.x - newPosition.x) == 1 && Mathf.Abs(oldPosition.y - newPosition.y) == 2) ||
                (Mathf.Abs(oldPosition.x - newPosition.x) == 2 && Mathf.Abs(oldPosition.y - newPosition.y) == 1);

            // Check for extended 3x2 move
            bool extendedL =
                (Mathf.Abs(oldPosition.x - newPosition.x) == 2 && Mathf.Abs(oldPosition.y - newPosition.y) == 3) ||
                (Mathf.Abs(oldPosition.x - newPosition.x) == 3 && Mathf.Abs(oldPosition.y - newPosition.y) == 2);

            if (!normalL && !extendedL)
            {
                isValid = false;
                return isValid;
            }

            // Determine what is on the target square
            GameObject targetPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

            // Can never capture own team
            if (targetPiece != null && targetPiece.tag == this.tag)
            {
                isValid = false;
                return isValid;
            }

            if (extendedL && targetPiece != null && targetPiece.name.Contains("King") && targetPiece.tag != this.tag)
            {
                // Cannot capture enemy king with 3x2 move
                isValid = false;
                return isValid;
            }

            // For normalL or safe extendedL
            if (excludeCheck || !IsInCheck(newPosition))
            {
                isValid = true;
            }
        }
        if (this.name.Contains("KGuardKUP"))
        {
            int dx = Mathf.Abs(Mathf.RoundToInt(oldPosition.x - newPosition.x));
            int dy = Mathf.Abs(Mathf.RoundToInt(oldPosition.y - newPosition.y));

            bool normalL = (dx == 1 && dy == 2) || (dx == 2 && dy == 1); // 2×1
            bool extendedL = (dx == 3 && dy == 2) || (dx == 2 && dy == 3); // 3×2
            bool between = (dx == 3 && dy == 1) || (dx == 1 && dy == 3)  // 3×1
                          || (dx == 2 && dy == 2);                         // 2×2

            if (!(normalL || extendedL || between))
                return false;

            // what's on target?
            GameObject targetPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

            // never land on own team
            if (targetPiece != null && targetPiece.tag == this.tag)
                return false;

            // keep KGuardK rule: any move beyond 2×1 cannot capture enemy King (applies to 3×2 and in-betweens)
            if (!normalL && targetPiece != null && targetPiece.tag != this.tag && targetPiece.name.Contains("King"))
                return false;

            if (excludeCheck || !IsInCheck(newPosition))
                isValid = true;
        }
        if (this.name == "KEmmisK")
        {
            bool normalL =
                (Mathf.Abs(oldPosition.x - newPosition.x) == 1 && Mathf.Abs(oldPosition.y - newPosition.y) == 2) ||
                (Mathf.Abs(oldPosition.x - newPosition.x) == 2 && Mathf.Abs(oldPosition.y - newPosition.y) == 1);

            if (normalL)
            {
                if (excludeCheck || !IsInCheck(newPosition))
                {
                    isValid = true;
                }
            }
            else if (this.tag == "White")
            {
                // Check if moving to one of the 3 special "below the king" tiles
                // 1. Get our king's position
                Transform myKing = GetKingTransform();
                if (myKing != null && myKing.tag == this.tag)
                {
                    int kingFile = Mathf.RoundToInt(myKing.position.x - ChessUtils.MinCoord);
                    int kingRank = Mathf.RoundToInt(myKing.position.y - ChessUtils.MinCoord);

                    // Those 3 target squares are: x -1, x, x+1 @ rank-1
                    int targetFile = Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord);
                    int targetRank = Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord);

                    bool inSpecialRow = targetRank == kingRank - 1;
                    bool inSpecialFile = targetFile >= kingFile - 1 && targetFile <= kingFile + 1;

                    if (inSpecialRow && inSpecialFile)
                    {
                        GameObject targetPiece = GetPieceOnPosition(newPosition.x, newPosition.y);
                        if (targetPiece == null)
                        {
                            // It's empty, allow move
                            if (excludeCheck || !IsInCheck(newPosition))
                            {
                                isValid = true;
                            }
                        }
                    }
                }
            }
        }
        if (this.name == "KEmmisKUP")
        {
            // 1) normal knight L
            bool normalL =
                (Mathf.Abs(oldPosition.x - newPosition.x) == 1 && Mathf.Abs(oldPosition.y - newPosition.y) == 2) ||
                (Mathf.Abs(oldPosition.x - newPosition.x) == 2 && Mathf.Abs(oldPosition.y - newPosition.y) == 1);

            if (normalL)
            {
                if (excludeCheck || !IsInCheck(newPosition))
                    return true;
            }

            // 2) king-adjacent special (both colors)
            Transform myKing = GetKingTransform(); // friendly king
            if (myKing != null && myKing.tag == this.tag)
            {
                int kFile = Mathf.RoundToInt(myKing.position.x - ChessUtils.MinCoord);
                int kRank = Mathf.RoundToInt(myKing.position.y - ChessUtils.MinCoord);
                int tFile = Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord);
                int tRank = Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord);

                int dx = Mathf.Abs(tFile - kFile);
                int dy = Mathf.Abs(tRank - kRank);
                bool adjacent = (dx <= 1 && dy <= 1) && !(dx == 0 && dy == 0);

                if (adjacent)
                {
                    GameObject targetPiece = GetPieceOnPosition(newPosition.x, newPosition.y);
                    if (targetPiece == null) // no capture on adjacency
                    {
                        if (excludeCheck || !IsInCheck(newPosition))
                            return true;
                    }
                }
            }
        }
        if (this.name == "CavalryK")
        {
            // Standard knight move only
            bool normalL =
                (Mathf.Abs(oldPosition.x - newPosition.x) == 1 && Mathf.Abs(oldPosition.y - newPosition.y) == 2) ||
                (Mathf.Abs(oldPosition.x - newPosition.x) == 2 && Mathf.Abs(oldPosition.y - newPosition.y) == 1);

            if (normalL)
            {
                encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

                if (encounteredEnemy != null && encounteredEnemy.tag == this.tag)
                {
                    isValid = false;
                }
                else if (excludeCheck || !IsInCheck(newPosition))
                {
                    isValid = true;
                }
            }
        }
        if (this.name.Contains("CavalryKUP"))
        {
            // convert world -> board to avoid float equality issues
            Vector2Int from = ChessUtils.WorldToCoord(oldPosition);
            Vector2Int to = ChessUtils.WorldToCoord(newPosition);

            int dx = Mathf.Abs(to.x - from.x);
            int dy = Mathf.Abs(to.y - from.y);

            bool patternOK = (dx == 1 && dy == 3) || (dx == 3 && dy == 1); // use OR, not XOR

            if (patternOK)
            {
                // For attack map (excludeCheck == true), accept the pattern outright.
                // For normal legal moves (excludeCheck == false), leave king-safety to the caller if possible.
                // If you must keep a local check, at least guard it behind excludeCheck:
                if (excludeCheck || (!excludeCheck && IsInCheck(newPosition) == false))
                {
                    isValid = true;
                }
            }
        }
        if (this.name.Contains("CptK"))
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
        //customs pawns
        if (this.name.Contains("ArcherP"))
        {
            bool boosted = IsAdjacentToFriendlyCptK(oldPosition);
            int oldFile = Mathf.RoundToInt(oldPosition.x - ChessUtils.MinCoord);
            int oldRank = Mathf.RoundToInt(oldPosition.y - ChessUtils.MinCoord);
            int newFile = Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord);
            int newRank = Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord);
            GameObject target = GetPieceOnPosition(newPosition.x, newPosition.y);
            encounteredEnemy = null; // set only on real capture
            // forward move(s): like a pawn (no capture)
            if (oldFile == newFile && target == null)
            {
                // 1-step forward
                bool oneStep = (this.tag == "White" && newRank == oldRank + 1) ||
                               (this.tag == "Black" && newRank == oldRank - 1);
                // boosted 2-step forward (must have clear intermediate square)
                bool twoStep = false;
                if (boosted)
                {
                    // compute intermediate square world pos
                    int midRank = (this.tag == "White") ? oldRank + 1 : oldRank - 1;
                    Vector3 midWorld = ChessUtils.CoordToWorld(new Vector2Int(oldFile, midRank), oldPosition.z);
                    bool midEmpty = GetPieceOnPosition(midWorld.x, midWorld.y) == null;
                    twoStep = midEmpty &&
                        ((this.tag == "White" && newRank == oldRank + 2) ||
                         (this.tag == "Black" && newRank == oldRank - 2));
                }
                if (oneStep || twoStep)
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                        return true;
                }
            }
            // captures: 1-diagonal or 2-diagonal only if an enemy is on the landing square
            else if (target != null && target.tag != this.tag)
            {
                bool oneDiag =
                    Mathf.Abs(newFile - oldFile) == 1 &&
                    ((this.tag == "White" && newRank == oldRank + 1) ||
                     (this.tag == "Black" && newRank == oldRank - 1));

                bool twoDiag =
                    Mathf.Abs(newFile - oldFile) == 2 &&
                    ((this.tag == "White" && newRank == oldRank + 2) ||
                     (this.tag == "Black" && newRank == oldRank - 2)) &&
                    !target.name.Contains("King");  // can't snipe kings
                if (oneDiag || twoDiag)
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                    {
                        encounteredEnemy = target;  // actually a capture
                        return true;
                    }
                }
            }
            return false;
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
            if (AllowSynergyMove)
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // ignore self
                if (otherPiece == this.gameObject)
                    otherPiece = null;

                // only allow move if the target square is empty
                if (otherPiece == null)
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                    {
                        isValid = true;
                        encounteredEnemy = null;
                    }
                }

                return isValid;
            }


            // Normal pawn-like HdogP movement
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
                (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);                

                // Forward move
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                    {
                        isValid = true;
                    }
                }
                // Diagonal capture
                else if (Mathf.Abs(oldPosition.x - newPosition.x) == 1)
                {
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck || !IsInCheck(newPosition))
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
    // Returns true if `square` is attacked by ANY piece on the given team.
    // Optionally skips some objects (e.g., the king itself, or a piece being captured).
    bool IsSquareAttackedBy(string byTag, Vector3 square, IEnumerable<GameObject> ignore = null)
    {
        var ignored = ignore != null ? new HashSet<GameObject>(ignore) : new HashSet<GameObject>();

        // quick guard: enemy king adjacency (kings cannot be adjacent)
        var enemyKing = (byTag == "White" ? WhitePieces : BlackPieces)
            .GetComponentsInChildren<PieceController>(includeInactive: false)
            .FirstOrDefault(p => p != null && p.gameObject.activeSelf && p.name.Contains("King") && p.tag == byTag);

        if (enemyKing != null)
        {
            if (Mathf.Abs(enemyKing.transform.position.x - square.x) <= 1f &&
                Mathf.Abs(enemyKing.transform.position.y - square.y) <= 1f)
                return true;
        }

        // iterate all attackers on `byTag`
        var container = (byTag == "White" ? WhitePieces : BlackPieces).transform;
        foreach (Transform t in container)
        {
            if (t == null || !t.gameObject.activeSelf) continue;
            if (ignored.Contains(t.gameObject)) continue;

            var pc = t.GetComponent<PieceController>();
            if (pc == null) continue;

            // If we're *capturing* the occupant on `square`, don't let that occupant count as an attacker
            var occupant = GetPieceOnPosition(square.x, square.y);
            if (occupant != null && occupant == t.gameObject) continue;

            // Use excludeCheck=true so their own king-safety logic doesn't recurse
            if (pc.ValidateMovement(pc.transform.position, square, out _, true))
                return true;
        }
        return false;
    }
    public bool IsInBush()
    {
        if (this.tag != "White")
            return false;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 0.1f);
        return hits.Any(h => h.CompareTag("HidingBush"));
    }
    private void ApplyWardKShield(Vector3 center)
    {
        // Remove old shields
        foreach (var piece in GameObject.FindObjectsOfType<PieceController>())
        {
            if (piece.tag == this.tag && piece.IsShielded)
            {
                piece.IsShielded = false;
                if (piece.activeShieldFx != null)
                {
                    Destroy(piece.activeShieldFx);
                    piece.activeShieldFx = null;
                }
            }
        }

        // Protect adjacent knights
        int file = Mathf.RoundToInt(center.x - ChessUtils.MinCoord);
        int rank = Mathf.RoundToInt(center.y - ChessUtils.MinCoord);

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                int nf = file + dx;
                int nr = rank + dy;
                if (nf < 0 || nf > 7 || nr < 0 || nr > 7) continue;

                Vector3 testPos = ChessUtils.CoordToWorld(new Vector2Int(nf, nr), center.z);
                GameObject maybeKnight = GetPieceOnPosition(testPos.x, testPos.y);

                if (maybeKnight != null && maybeKnight.tag == this.tag)
                {
                    var pt = maybeKnight.GetComponent<PieceType>();

                    bool isWardUp = this.name.Contains("WardKnightUP");

                    bool allow =
                        (pt != null && (
                            pt.TypeName == "Knight" ||
                            pt.TypeName == "WardKnight" ||
                            (isWardUp && (pt.TypeName == "Pawn" || pt.TypeName == "Bishop"))
                        ))
                        || maybeKnight.name.Contains("WarKing"); // keep existing special case

                    if (allow)
                    {
                        var pc = maybeKnight.GetComponent<PieceController>();
                        pc.IsShielded = true;

                        // create visual effect if not already
                        if (pc.shieldEffectPrefab != null && pc.activeShieldFx == null)
                        {
                            pc.activeShieldFx = Instantiate(pc.shieldEffectPrefab, pc.transform);
                            pc.activeShieldFx.transform.localPosition = Vector3.zero;
                            pc.activeShieldFx.transform.localScale = Vector3.one;
                        }
                    }

                    if ((pt != null && (pt.TypeName == "Knight" || pt.TypeName == "WardKnight")) ||
                            maybeKnight.name.Contains("WarKing"))
                        {
                            maybeKnight.GetComponent<PieceController>().IsShielded = true;
                        }
                }

            }
        }
    }
    private void CapturePawnsOnCavalryPath(Vector3 from, Vector3 to)
    {
        int startFile = Mathf.RoundToInt(from.x - ChessUtils.MinCoord);
        int startRank = Mathf.RoundToInt(from.y - ChessUtils.MinCoord);
        int endFile = Mathf.RoundToInt(to.x - ChessUtils.MinCoord);
        int endRank = Mathf.RoundToInt(to.y - ChessUtils.MinCoord);

        int currentFile = startFile;
        int currentRank = startRank;

        // 1. Vertical leg first (step by step)
        int dirY = (endRank - startRank) > 0 ? 1 : -1;
        for (int step = 1; step <= Mathf.Abs(endRank - startRank); step++)
        {
            currentRank = startRank + step * dirY;
            Vector3 posWorld = ChessUtils.CoordToWorld(new Vector2Int(currentFile, currentRank), from.z);
            TryDestroyEnemyPawnIfSafe(posWorld);
        }

        // 2. Horizontal leg next (step by step)
        int dirX = (endFile - startFile) > 0 ? 1 : -1;
        for (int step = 1; step <= Mathf.Abs(endFile - startFile); step++)
        {
            currentFile = startFile + step * dirX;
            Vector3 posWorld = ChessUtils.CoordToWorld(new Vector2Int(currentFile, endRank), from.z);
            TryDestroyEnemyPawnIfSafe(posWorld);
        }
    }
    private bool IsAdjacentToFriendlyCptK(Vector3 myPos)
    {
        var container = (tag == "White" ? WhitePieces : BlackPieces).transform;

        foreach (Transform t in container)
        {
            if (!t.gameObject.activeSelf) continue;
            if (!t.name.Contains("CptK")) continue;

            float dx = Mathf.Abs(t.position.x - myPos.x);
            float dy = Mathf.Abs(t.position.y - myPos.y);

            if (dx <= 1 && dy <= 1)
                return true;
        }

        return false;
    }
    private void TryDestroyEnemyPawnIfSafe(Vector3 pos)
    {
        GameObject target = GetPieceOnPosition(pos.x, pos.y);
        if (target == null) return;

        if (target.tag == this.tag) return; // not enemy
        if (!target.name.Contains("Pawn")) return; // only pawns

        // Simulate removing this pawn
        target.SetActive(false);

        // Check if either king is in check without this pawn
        bool whiteKingCheck = false;
        bool blackKingCheck = false;

        Transform whiteKing = WhitePieces.transform.Cast<Transform>()
            .FirstOrDefault(t => t.name.Contains("King") && t.tag == "White");
        if (whiteKing != null)
            whiteKingCheck = whiteKing.GetComponent<PieceController>().IsInCheck(whiteKing.position, new[] { target });

        Transform blackKing = BlackPieces.transform.Cast<Transform>()
            .FirstOrDefault(t => t.name.Contains("King") && t.tag == "Black");
        if (blackKing != null)
            blackKingCheck = blackKing.GetComponent<PieceController>().IsInCheck(blackKing.position, new[] { target });

        if (!whiteKingCheck && !blackKingCheck)
        {
            // Safe to destroy
            DeactivateAndDestroy(target);
            if (tag == "White") GameController.LastMoveCaptured = true;
        }
        else
        {
            // Restore pawn if not safe
            target.SetActive(true);
        }
    }
    private void DeactivateAndDestroy(GameObject piece)
    {
        piece.SetActive(false);
        Destroy(piece);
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
    private int CountPiecesBetweenPoints(Vector3 from, Vector3 to, Direction dir)
    {
        // Convert world → board coords (0..7). We already do this elsewhere with MinCoord.
        int fx = Mathf.RoundToInt(from.x - ChessUtils.MinCoord);
        int fy = Mathf.RoundToInt(from.y - ChessUtils.MinCoord);
        int tx = Mathf.RoundToInt(to.x - ChessUtils.MinCoord);
        int ty = Mathf.RoundToInt(to.y - ChessUtils.MinCoord);

        // Validate alignment
        if (dir == Direction.Horizontal && fy != ty) return int.MaxValue;
        if (dir == Direction.Vertical && fx != tx) return int.MaxValue;
        if (dir == Direction.Diagonal && Mathf.Abs(tx - fx) != Mathf.Abs(ty - fy)) return int.MaxValue;

        int sx = (tx == fx) ? 0 : (tx > fx ? 1 : -1);
        int sy = (ty == fy) ? 0 : (ty > fy ? 1 : -1);

        int x = fx + sx;
        int y = fy + sy;
        int blockers = 0;

        // Walk squares *excluding* the destination
        while (x != tx || y != ty)
        {
            // Reuse your existing Coord→World helper that other code already uses:contentReference[oaicite:3]{index=3}.
            var world = ChessUtils.CoordToWorld(new Vector2Int(x, y), from.z);
            if (GetPieceOnPosition(world.x, world.y) != null)
                blockers++;

            x += sx;
            y += sy;
        }
        return blockers;
    }
    private bool SameCell(Vector3 a, Vector3 b) => Mathf.Abs(a.x - b.x) < 0.01f && Mathf.Abs(a.y - b.y) < 0.01f;
    private GameObject LookupAnyPieceAt(Vector3 pos)
    {
        var gc = GameController; // or however you access it
        if (gc == null) return null;

        foreach (Transform t in gc.WhitePieces.transform)
            if (SameCell(t.position, pos)) return t.gameObject;

        foreach (Transform t in gc.BlackPieces.transform)
            if (SameCell(t.position, pos)) return t.gameObject;

        return null;
    }
    public bool IsInCheck(Vector3 potentialPosition) => IsInCheck(potentialPosition, null);
    public bool IsInCheck(Vector3 potentialPosition, GameObject[] ignore)
    {
        Vector3 original = transform.position;
        var originalZ = original.z;
        transform.position = new Vector3(potentialPosition.x, potentialPosition.y, originalZ);
        var kingT = GetKingTransform();
        if (kingT == null)
        {
            Debug.LogError($"{tag} King not found under {(tag == "White" ? "WhitePieces" : "BlackPieces")}!");
            transform.position = original;
            return false;
        }
        Vector3 kingPos = kingT.position;
        var enemyContainer = (tag == "White" ? BlackPieces : WhitePieces).transform;
        GameObject captured = null;
        bool capturedWasActive = false;
        foreach (Transform enemy in enemyContainer)
        {
            var eg = enemy.gameObject; ///////
            if (!eg.activeSelf) continue;
            if (ignore != null && ignore.Contains(enemy.gameObject)) continue;

            if (Mathf.Approximately(enemy.position.x, potentialPosition.x) &&
                Mathf.Approximately(enemy.position.y, potentialPosition.y))
            {
                captured = eg;
                capturedWasActive = eg.activeSelf;
                eg.SetActive(false); // critical: unblock lines for other enemies
                break;
            }
        }
        // Scan enemy attacks (pseudo-legal)
        foreach (Transform enemy in enemyContainer)
        {
            var eg = enemy.gameObject;
            if (!eg.activeSelf) continue;

            // skip any explicitly ignored pieces
            if (ignore != null && ignore.Contains(eg)) continue;

            var epc = eg.GetComponent<PieceController>();
            if (epc != null && epc.ValidateMovement(enemy.position, kingPos, out _, true))
            {
                // restore and report check
                if (captured != null && capturedWasActive) captured.SetActive(true);
                transform.position = original;
                return true;
            }
        }
        // restore and report safe
        if (captured != null && capturedWasActive) captured.SetActive(true);
        transform.position = original;
        return false;
    }
    void MoveSideBySide()
    {
        if (MovingY == true)
        {
            this.transform.SetPositionAndRotation(Vector3.Lerp(this.transform.position, newPositionY, Time.deltaTime * MoveSpeed), this.transform.rotation);
            if (this.transform.position == newPositionY)
            {
                SnapToGrid();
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
                SnapToGrid();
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
            if (destroyAfterMove) DeactivateAndDestroy(gameObject);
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
                SnapToGrid();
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
                if (destroyAfterMove) DeactivateAndDestroy(gameObject);
            }
        }
    }
    private void SnapToGrid()
    {
        float min = ChessUtils.MinCoord;
        float x = Mathf.Round((transform.position.x - min)) + min;
        float y = Mathf.Round((transform.position.y - min)) + min;


        transform.position = new Vector3(x, y, transform.position.z);
    }
    public void Promote(Vector3 atPosition)
    {
        // only pawns promote
        var pt = GetComponent<PieceType>();
        if (pt != null && pt.TypeName != "Pawn") return;
        if (pt == null && !name.Contains("Pawn")) return;
        // compute board rank (1..8). assumes MinCoord = world Y of rank 1
        int rank = Mathf.RoundToInt(atPosition.y - ChessUtils.MinCoord) + 1;

        // color detection (use name as you asked; tag is a helpful fallback)
        bool isWhite = name.Contains("White") || tag == "White";
        bool isBlack = name.Contains("Black") || tag == "Black";

        // only promote if correct color reached its proper rank
        if ((isWhite && rank == 8) || (isBlack && rank == 1))
        {
            if (name.Contains("Pawn")) name = name.Replace("Pawn", "Queen");
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && QueenSprite != null) sr.sprite = QueenSprite;
            if (pt != null) pt.TypeName = "Queen";

            Debug.Log("Promoted to Queen at " + atPosition);
        }    
    }
    public void Promote() => Promote(transform.position);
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
