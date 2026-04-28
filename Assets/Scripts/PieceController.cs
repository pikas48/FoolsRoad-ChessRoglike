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
    public Vector3 MoveFrom => oldPosition; // departure square of last move attempt
    private Vector3 newPositionY;
    private Vector3 newPositionX;
    private bool moved = false;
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
    private bool suppressEndTurnThisMove = false;

    [HideInInspector]
    public bool IsShielded = false;
    [SerializeField] private GameObject shieldEffectPrefab;
    public GameObject activeShieldFx;
    [SerializeField] private bool isKing;
    public bool IsKing => isKing || name.Contains("King");
    public int RootedTurns = 0;
    public int ThunderStunVisualTurns = 0;
    public bool IsRooted => RootedTurns > 0;
    public bool ShouldShowFrozenTint
    {
        get
        {
            if (ThunderStunVisualTurns > 0) return false;
            if (RootedTurns <= 0) return false;
            if (RootedTurns > 1) return true;
            if (GameController == null) return true;

            bool pieceSideToMove = (tag == "White" && GameController.WhiteTurn)
                                || (tag == "Black" && !GameController.WhiteTurn);
            return pieceSideToMove;
        }
    }
    public bool ShouldShowThunderStunTint
    {
        get
        {
            if (ThunderStunVisualTurns <= 0) return false;
            if (ThunderStunVisualTurns > 1) return true;
            if (GameController == null) return true;

            bool pieceSideToMove = (tag == "White" && GameController.WhiteTurn)
                                || (tag == "Black" && !GameController.WhiteTurn);
            return pieceSideToMove;
        }
    }
    public void ApplyRoot(int turns = 1) { RootedTurns = Mathf.Max(RootedTurns, turns); }
    public void ApplyThunderStun(int turns = 1)
    {
        RootedTurns = Mathf.Max(RootedTurns, turns);
        ThunderStunVisualTurns = Mathf.Max(ThunderStunVisualTurns, turns);
    }
    public void TickRoot()
    {
        if (RootedTurns > 0) RootedTurns--;
        if (ThunderStunVisualTurns > 0) ThunderStunVisualTurns--;
        if (RootedTurns <= 0) ThunderStunVisualTurns = 0;
    }
    // SorcKing — fire state (applied by FireMB spell)
    public bool IsOnFire = false;
    public int StationaryFireTurns = 0;
    public bool MovedThisTurn = false;
    // SorcKing — electrify state (applied by ThundMB spell)
    public bool IsElectrified = false;
    public bool ElectrifyDestroys = false; // true when applied by UPThundMB
    public int AssaPMovesMade = 0;     // counts THIS pawn's own moves
    public bool AssaPRevealed = false; // becomes true when it captures (or after 3 moves for base)
    public bool IsAssaPUndetectable()
    {
        if (!name.Contains("AssaP")) return false;
        if (AssaPRevealed) return false;

        // Upgrade stays undetectable until it captures (promotion replaces it anyway)
        if (name.Contains("UPAssaP")) return true;

        // Base: first 3 moves only
        return AssaPMovesMade < 3;
    }
    public bool ThiefPRewardedSixth = false;
    private bool _thiefPromotionRewarded = false;
    public int PilKRankRewardCount = 0; // tracks 8th-rank base rewards; capped at 3
    private int GetBoardRankY(Vector3 worldPos)
    {
        return Mathf.RoundToInt(worldPos.y - ChessUtils.MinCoord) + 1; // 1..8
    }
    public int UPAlphaP_InitialHdogCount = -1; // locked at spawn for UPAlphaP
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
        if (GameMenuOverlay.InputLocked) return;
        if (GameController.IsInShopPhase) return;

        var sr = GetComponent<SpriteRenderer>();
        if (IsShielded)
            sr.color = Color.cyan;
        else if (GameController.SelectedPiece == this.gameObject)
            sr.color = Color.yellow;
        else if ((GameController.attackChosenPawn != null && GameController.attackChosenPawn == this) ||
         (GameController.defendChosenPawn != null && GameController.defendChosenPawn == this))
            sr.color = Color.yellow;
        else if (ShouldShowThunderStunTint)
            sr.color = new Color(1f, 0.55f, 0f); // orange for thunder-stunned pieces
        else if (ShouldShowFrozenTint)
            sr.color = new Color(0.25f, 0.75f, 1f); // bright blue for frozen/rooted pieces
        else if (IsOnFire)
            sr.color = new Color(1f, 0.4f, 0f);  // orange
        else if (IsElectrified)
            sr.color = new Color(1f, 0.95f, 0.2f); // bright yellow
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
        if (!force && IsRooted && !this.name.Contains("King")) return false;
        GameObject encounteredEnemy = null;
        newPosition.z = transform.position.z;
        this.oldPosition = transform.position;
        if (ForceInstantMove)
        {
            transform.position = newPosition;
            return true;
        }
        // validate move (or castle)…
        if (force || castling || ValidateMovement(oldPosition, newPosition, out encounteredEnemy))
        {
            //   Assassin Pawn stealth — enemy cannot capture while undetectable
            if (encounteredEnemy != null && encounteredEnemy.tag != this.tag)
            {
                var victimPC = encounteredEnemy.GetComponent<PieceController>();
                if (victimPC != null && victimPC.IsAssaPUndetectable())
                {
                    return false; // treat as illegal capture attempt
                }
            }
            if (force && encounteredEnemy == null)
            {
                encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);
            }
            if (force && encounteredEnemy == this.gameObject)
            {
                DLog.EditorAndDev($"[MovePiece] Rejecting forced move to own square: {name}");
                return false;
            }
            // ───── Shock Cavalry Knight capture (ShocK / ShocavKUP / ShocKUP) ─────
            if (!force && !castling &&
                encounteredEnemy != null && encounteredEnemy.tag != this.tag &&
                (name.Contains("ShocK") || name.Contains("ShocavKUP") || name.Contains("ShocKUP")))
            {
                // Extra pawn captures on the "path" for UP version (does NOT change the bounce rule)
                if (name.Contains("ShocavKUP") || name.Contains("ShocKUP"))
                {
                    CapturePawnsOnCavalryPath(oldPosition, newPosition);
                }

                // Do the actual main capture now
                if (GameController != null)
                {
                    GameController.RegisterLastCapture(this.gameObject, encounteredEnemy);
                }

                DeactivateAndDestroy(encounteredEnemy);
                if (tag == "White") GameController.LastMoveCaptured = true;

                // Record the attempted capture square in history (even though we bounce back)
                string uci = ChessUtils.PosToUCI(oldPosition) + ChessUtils.PosToUCI(newPosition);
                GameController.AppendToHistory(uci);

                // IMPORTANT: piece stays on oldPosition (bounce-back end state)
                transform.position = oldPosition;

                return true;
            }
            // ───── KING-SAFETY GUARD ─────
            if (!force && !castling)
            {
                var ignored = (encounteredEnemy != null)
                    ? new GameObject[] { this.gameObject, encounteredEnemy }
                    : new GameObject[] { this.gameObject };

                if (IsInCheck(newPosition, ignored))
                {
                    GameController.GetComponent<AudioSource>().Play();
                    return false;
                }
            }
            // ───── Savior Knight swap (SavK / SavKUP) ─────
            if (!castling && !force && encounteredEnemy != null && encounteredEnemy.tag == this.tag && name.Contains("SavK"))
            {
                // swap positions instantly
                Vector3 savFrom = oldPosition;                 // already set at top of MovePiece
                Vector3 friendFrom = encounteredEnemy.transform.position;

                // Move the friendly piece to savior's start square
                encounteredEnemy.transform.position = new Vector3(savFrom.x, savFrom.y, encounteredEnemy.transform.position.z);

                // Move savior to destination
                transform.position = new Vector3(newPosition.x, newPosition.y, transform.position.z);

                // history entry (same style you already do later)
                string uci = ChessUtils.PosToUCI(oldPosition) + ChessUtils.PosToUCI(newPosition);
                GameController.AppendToHistory(uci);

                // end the move successfully (skip capture logic + animation)
                return true;
            }
            // CavalryK special path capture
            if (this.name.Contains("CavalryK") || this.name.Contains("WHorsenKUP"))
            {
                CapturePawnsOnCavalryPath(oldPosition, newPosition);
            }
            // ——— Logging ———
            if (GameController.WhiteTurn)
            {
                string fromSq = ChessUtils.PosToUCI(transform.position);
                string toSq = ChessUtils.PosToUCI(newPosition);
                DLog.EditorAndDev($"[MovePiece] {name} from {fromSq} to {toSq}");
            }
            // ThiefP rank-6 reward (+1 coin, once per piece)
            if (name.Contains("ThiefP") && !ThiefPRewardedSixth)
            {
                int rank = GetBoardRankY(newPosition);
                bool isWhite = (tag == "White") || name.Contains("White");
                bool reachedThiefRank = (isWhite && rank == 6) || (!isWhite && rank == 3);

                if (reachedThiefRank)
                {
                    ThiefPRewardedSixth = true;
                    ProgressTracker.Coins += 1;
                    if (GameController != null) GameController.UpdateCoinUI();
                    if (GameController != null) GameController.ShowCoinPopupOnPiece(gameObject, 1);
                }
            }
            bool isPawnLikeForMoveFlags = name.Contains("ThiefP") || name.Contains("AssaP") || name.Contains("BersP")
                                       || name.Contains("BulP") || name.Contains("OathP") || name.Contains("SkirmP")
                                       || name.Contains("illuP") || name.Contains("CrysP");
            // PilK / PilKUP: White-only coin reward for reaching 8th rank
            if (tag == "White" && (name.Contains("PilK") || name.Contains("PilKUP")))
            {
                // You can use either rank check or HighestRankY check; this matches your existing rank helper usage.
                int rank = GetBoardRankY(newPosition);
                bool reached8th = (rank == 8); // "8th rank" for White

                if (reached8th)
                {
                    int reward = 0;

                    if (PilKRankRewardCount < 3)
                    {
                        reward += 1;
                        PilKRankRewardCount++;
                    }

                    // UP version: +1 extra if this move to 8th was a capture (no cap)
                    bool isCapture = (encounteredEnemy != null && encounteredEnemy.tag != this.tag);
                    if (name.Contains("PilKUP") && isCapture)
                        reward += 1;

                    if (reward > 0)
                    {
                        ProgressTracker.Coins += reward;
                        if (GameController != null) GameController.UpdateCoinUI();
                        if (GameController != null) GameController.ShowCoinPopupOnPiece(gameObject, reward);
                    }
                }
            }
            // ——— Pawn double-step & promotion & castling ———
            if (name.Contains("Pawn") && Mathf.Abs(oldPosition.y - newPosition.y) == 2)
            {
                DoubleStep = true;
            }
            else if ((name.Contains("Pawn") || isPawnLikeForMoveFlags) && (newPosition.y == HighestRankY || newPosition.y == LowestRankY))
            {
                Promote(newPosition);
            }
            //
            else if (this.name == "King" && Mathf.Abs(oldPosition.x - newPosition.x) == 2)
            {
                // queenside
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
            if (this.name.Contains("WardK"))
                ApplyWardKShield(newPosition);
            //Assassin Pawn move counter (base reveals after 3 moves)
            if (name.Contains("AssaP")) // ForceInstantMove moves shouldn't count as "real turns"
            {
                AssaPMovesMade++;

                if (!name.Contains("UPAssaP") && AssaPMovesMade >= 3)
                    AssaPRevealed = true;
            }
            newPositionY = newPosition; newPositionY.x = transform.position.x;
            newPositionX = newPosition;
            MovingY = true;
            MovedThisTurn = true;
            if (tag == "White" && GameController != null) GameController.LastWhiteMovedPiece = this;
            // ——— Special‐capture logic ———
            if (encounteredEnemy != null)
            {
                // DevotP: prevent respawn of DemonBlack
                if (name.Contains("DevotP") && encounteredEnemy.tag == "DemonBlack")
                    encounteredEnemy.GetComponent<PieceController>().CanRespawn = false;

                // UPGuardP: if captured the checking piece, sacrifice self after the move completes
                if (name.Contains("UPGuardP"))
                {
                    Transform kingT = GetKingTransform();
                    if (kingT != null && IsInCheck(kingT.position))
                    {
                        var epc = encounteredEnemy.GetComponent<PieceController>();
                        if (epc != null && epc.ValidateMovement(encounteredEnemy.transform.position, kingT.position, out _, true))
                        {
                            destroyAfterMove = true;
                            GameController.ClearMoveHighlights(); 
                            GameController.EndTurn();
                        }
                    }
                }
                // ───── SpearP “thorns” ─────
                if (encounteredEnemy.name.Contains("SpearP") && (name.Contains("Knight") || name.Contains("Bishop")) || (encounteredEnemy.name.Contains("UPSpearP") && (name.Contains("Knight") || name.Contains("Queen") || name.Contains("Bishop") || name.Contains("Rook"))))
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
                        Transform whiteK = shieldPC.GetKingTransform();
                        bool whiteInCheck = shieldPC.IsInCheck(whiteK.position, ignored);

                        Transform blackK = GetKingTransform();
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

                            GameController.DeselectPiece();
                        }
                        return true;
                    }
                }
                // ───── ShieldWPUP “retaliation w/ move‐safety” (all friendly pieces; can also capture Rook) ─────
                if (encounteredEnemy.tag != this.tag &&
                    (name.Contains("Knight") || name.Contains("Bishop") || name.Contains("Pawn") || name.Contains("Rook")))
                {
                    int capFile = Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord);
                    int capRank = Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord);
                    foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0) })
                    {
                        var sc = new Vector2Int(capFile + d.x, capRank + d.y);
                        if (sc.x < 0 || sc.x > 7) continue;
                        var world = ChessUtils.CoordToWorld(sc, 0f);
                        var shield = GetPieceOnPosition(world.x, world.y);
                        if (shield == null ||
                            !shield.name.Contains("UPShieldWP") ||
                            shield.tag != encounteredEnemy.tag ||
                            this.name.Contains("King"))
                            continue;

                        // simulate that shield moves to the capture‐square
                        var shieldPC = shield.GetComponent<PieceController>();
                        var oldPos = shield.transform.position;
                        var oldParent = shield.transform.parent;
                        shield.transform.position = newPosition;

                        // pretend both the attacker and the captured piece no longer exist
                        var ignored = new GameObject[] { this.gameObject, encounteredEnemy };

                        // test both kings
                        Transform whiteK = shieldPC.GetKingTransform();
                        bool whiteInCheck = shieldPC.IsInCheck(whiteK.position, ignored);

                        Transform blackK = GetKingTransform();
                        bool blackInCheck = IsInCheck(blackK.position, ignored);

                        // restore shield
                        shield.transform.position = oldPos;
                        shield.transform.SetParent(oldParent, worldPositionStays: true);

                        // only schedule retaliation if safe for both sides
                        if (!whiteInCheck && !blackInCheck)
                        {
                            // do the actual capture now (since we're going to early‐return)
                            DeactivateAndDestroy(encounteredEnemy);
                            if (tag == "White") GameController.LastMoveCaptured = true;

                            destroyAfterMove = true;
                            retaliateAfterMove = true;
                            retaliationShieldController = shieldPC;
                            retaliationTarget = newPosition;

                            GameController.DeselectPiece();
                            return true;
                        }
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
                if (GameController != null && encounteredEnemy != null && encounteredEnemy.tag != this.tag)
                {
                    GameController.RegisterLastCapture(this.gameObject, encounteredEnemy);
                }
                //Assassin Pawn reveals when it captures anything
                if (name.Contains("AssaP"))
                {
                    AssaPRevealed = true;
                }
                // any other capture
                DeactivateAndDestroy(encounteredEnemy);
                if (tag == "White") GameController.LastMoveCaptured = true;
            }
            else if (tag == "White")
            {
                GameController.LastMoveCaptured = false;
            }
            // ───── Trap triggers ─────
            if (GameController != null)
            {
                // check kill traps first; if one triggers, skip root
                if (!GameController.TryTriggerKillTrapAt(newPosition, this))
                {
                    GameController.TryTriggerRootTrapAt(newPosition, this);
                }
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
    public bool IsInCheck(Vector3 potentialPosition) => IsInCheck(potentialPosition, null);
    public bool IsInCheck(Vector3 potentialPosition, GameObject[] ignore)
    {
        Vector3 original = transform.position;
        var originalZ = original.z;
        transform.position = new Vector3(potentialPosition.x, potentialPosition.y, originalZ);
        var kingT = GetKingTransform();
        if (kingT == null)
        {
            DLog.EditorAndDev($"{tag} King not found under {(tag == "White" ? "WhitePieces" : "BlackPieces")}!");
            transform.position = original;
            return false;
        }
        Vector3 kingPos = kingT.position;
        var enemyContainer = (tag == "White" ? BlackPieces : WhitePieces).transform;
        GameObject captured = null;
        bool capturedWasActive = false;

        foreach (Transform enemy in enemyContainer)
        {
            var eg = enemy.gameObject;
            if (!eg.activeSelf) continue;
            if (ignore != null && ignore.Contains(enemy.gameObject)) continue;

            if (Mathf.Approximately(enemy.position.x, potentialPosition.x) &&
                Mathf.Approximately(enemy.position.y, potentialPosition.y))
            {
                captured = eg;
                capturedWasActive = eg.activeSelf;
                eg.SetActive(false);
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
    public bool ValidateMovement(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck = false)
    {
        bool isValid = false;
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);
        if (IsRooted && !IsKing)
        {
            encounteredEnemy = null;
            return false;
        }
        // IlluDecoyUP moves 1 square orthogonally; cannot capture or land on occupied squares
        if (name.Contains("IlluDecoyUP"))
        {
            int dx = Mathf.RoundToInt(Mathf.Abs(newPosition.x - oldPosition.x));
            int dy = Mathf.RoundToInt(Mathf.Abs(newPosition.y - oldPosition.y));
            bool isOrthogonalStep = dx + dy == 1;
            if (!isOrthogonalStep) { encounteredEnemy = null; return false; }
            if (encounteredEnemy != null) { encounteredEnemy = null; return false; }
            return excludeCheck || !IsInCheck(newPosition);
        }
        // LeylineR is fully immoveable; UPLeylineR moves only 1 square in any direction (like a king)
        if (name.Contains("LeylineR") && !name.Contains("UP"))
        {
            encounteredEnemy = null;
            return false;
        }
        if (name.Contains("UPLeylineR"))
        {
            int dx = Mathf.RoundToInt(Mathf.Abs(newPosition.x - oldPosition.x));
            int dy = Mathf.RoundToInt(Mathf.Abs(newPosition.y - oldPosition.y));
            if (dx > 1 || dy > 1) { encounteredEnemy = null; return false; }
        }
        // Capture Immunity: MahoBUP UPBulP (blocks Bishops & Knights) ———
        if (encounteredEnemy != null && encounteredEnemy.tag != this.tag && (encounteredEnemy.name.Contains("MahoBUP") || encounteredEnemy.name.Contains("UPBulP")))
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
        if (this.name.Contains("UPLeylineR"))
        {
            int dx = Mathf.RoundToInt(Mathf.Abs(newPosition.x - oldPosition.x));
            int dy = Mathf.RoundToInt(Mathf.Abs(newPosition.y - oldPosition.y));
            bool isSingleStep = dx <= 1 && dy <= 1 && (dx + dy > 0);
            if (!isSingleStep)
            {
                encounteredEnemy = null;
                return false;
            }
            return excludeCheck || !IsInCheck(newPosition);
        }
        if (this.name.Contains("OathP"))
        {
            bool isUp = this.name.Contains("UPOathP");
            bool boosted = IsAdjacentToFriendlyCptK(oldPosition);

            int dir = (this.tag == "White") ? 1 : -1;

            float dx = newPosition.x - oldPosition.x;
            float dy = newPosition.y - oldPosition.y;

            GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);
            if (otherPiece != null && otherPiece.tag != this.tag)
            {
                bool revengeOk = (GameController != null) &&
                                GameController.IsOathPRevengeTargetFor(this.tag, otherPiece, isUp);

                if (revengeOk)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        encounteredEnemy = otherPiece;
                        isValid = true;
                    }
                    // important: don't also fall through into normal pawn checks
                    return isValid;
                }
            }
            // Standard pawn-like forward (1) and boosted forward (2) handling
            if ((this.tag == "White" && (oldPosition.y + 1 == newPosition.y || (boosted && oldPosition.y + 2 == newPosition.y))) ||
                (this.tag == "Black" && (oldPosition.y - 1 == newPosition.y || (boosted && oldPosition.y - 2 == newPosition.y))))
            {
                // Forward move (must be empty)
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        isValid = true;
                }
                // Diagonal capture (or en passant)
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        // Normal pawn-style restrictions (mirror your Pawn rules)
                        if (!otherPiece.name.Contains("BulP"))
                        {
                            if (otherPiece.name.Contains("MahoB"))
                            {
                                isValid = false;
                            }
                            else if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                            {
                                encounteredEnemy = otherPiece;
                                isValid = true;
                            }
                        }
                    }
                }
            }
            // Double-step (same as Pawn)
            else if ((!moved && this.tag == "White" && oldPosition.x == newPosition.x && oldPosition.y + 2 == newPosition.y) ||
                    (!moved && this.tag == "Black" && oldPosition.x == newPosition.x && oldPosition.y - 2 == newPosition.y))
            {
                if (GetPieceOnPosition(newPosition.x, newPosition.y) == null &&
                    CountPiecesBetweenPoints(oldPosition, newPosition, Direction.Vertical) == 0)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        isValid = true;
                }
            }
        }
        if (this.name.Contains("AssaP"))
        {
            bool boosted = IsAdjacentToFriendlyCptK(oldPosition);

            // If the new position is on the rank above (White) or below (Black)
            if ((this.tag == "White" && (oldPosition.y + 1 == newPosition.y || (boosted && oldPosition.y + 2 == newPosition.y))) ||
                (this.tag == "Black" && (oldPosition.y - 1 == newPosition.y || (boosted && oldPosition.y - 2 == newPosition.y))))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // Forward move (must be empty)
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        isValid = true;
                }
                // Diagonal capture (or en passant — same as your Pawn unless you remove it)
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    // Enemy piece encountered
                    if (otherPiece != null && otherPiece.tag != this.tag && !otherPiece.name.Contains("BulP"))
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
                        isValid = true;
                }
            }
        }
        if (this.name.Contains("ThiefP"))
        {
            bool boosted = IsAdjacentToFriendlyCptK(oldPosition);

            if ((this.tag == "White" && (oldPosition.y + 1 == newPosition.y || (boosted && oldPosition.y + 2 == newPosition.y))) ||
                (this.tag == "Black" && (oldPosition.y - 1 == newPosition.y || (boosted && oldPosition.y - 2 == newPosition.y))))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // Forward move (must be empty)
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        isValid = true;
                }
                // Diagonal capture (keep same restrictions you use for Pawn)
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                   if (otherPiece != null && otherPiece.tag != this.tag && !otherPiece.name.Contains("BulP"))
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
                        isValid = true;
                }
            }
        }
        if (this.name.Contains("AlphaP"))
        {
            bool isUp = this.name.Contains("UPAlphaP");
            bool boosted = IsAdjacentToFriendlyCptK(oldPosition);

            if (GameController == null) GameController = FindObjectOfType<GameController>();
            GameObject revengeTarget = GetPieceOnPosition(newPosition.x, newPosition.y);
            if (revengeTarget != null && revengeTarget.tag != this.tag)
            {
                if (GameController != null && GameController.IsBaitPRevengeTargetFor(this.tag, this.name, revengeTarget))
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        encounteredEnemy = revengeTarget;
                        return true; // don't fall through to normal pawn / alpha-range rules
                    }
                }
            }

            // First: normal pawn rules (same structure as your other custom pawns)
            if ((this.tag == "White" && (oldPosition.y + 1 == newPosition.y || (boosted && oldPosition.y + 2 == newPosition.y))) ||
                (this.tag == "Black" && (oldPosition.y - 1 == newPosition.y || (boosted && oldPosition.y - 2 == newPosition.y))))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // Forward move (must be empty)
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        isValid = true;
                }
                // Diagonal capture
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    if (otherPiece != null && otherPiece.tag != this.tag && !otherPiece.name.Contains("BulP"))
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
            // Double-step (same as pawn)
            else if ((!moved && this.tag == "White" && oldPosition.x == newPosition.x && oldPosition.y + 2 == newPosition.y) ||
                    (!moved && this.tag == "Black" && oldPosition.x == newPosition.x && oldPosition.y - 2 == newPosition.y))
            {
                if (GetPieceOnPosition(newPosition.x, newPosition.y) == null &&
                    CountPiecesBetweenPoints(oldPosition, newPosition, Direction.Vertical) == 0)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        isValid = true;
                }
            }

            // Second: extra Alpha move (only if pawn move wasn't already valid)
            if (!isValid)
            {
                if (GameController == null) GameController = FindObjectOfType<GameController>();

                int range = 0;
                if (GameController != null)
                {
                    if (isUp)
                        range = GameController.GetUPAlphaRange(tag);          // floor = battle start, can grow above
                    else
                        range = GameController.GetActiveHdogCount(tag);       // purely current (can shrink)
                }

                range = Mathf.Max(0, range);

                // No extra move if no Hdogs
                if (range > 0)
                {
                    int dx = Mathf.RoundToInt(newPosition.x - oldPosition.x);
                    int dy = Mathf.RoundToInt(newPosition.y - oldPosition.y);

                    int adx = Mathf.Abs(dx);
                    int ady = Mathf.Abs(dy);

                    // must be one of 8 directions, up to 'range' tiles
                    bool isStraight = (dx == 0 && dy != 0) || (dy == 0 && dx != 0);
                    bool isDiagonal = (adx == ady && adx != 0);

                    int steps = Mathf.Max(adx, ady);

                    if ((isStraight || isDiagonal) && steps >= 1 && steps <= range)
                    {
                        int stepX = (dx == 0) ? 0 : (dx / adx);
                        int stepY = (dy == 0) ? 0 : (dy / ady);

                        // Path must be clear (no jumping)
                        bool blocked = false;
                        for (int i = 1; i < steps; i++)
                        {
                            float cx = oldPosition.x + stepX * i;
                            float cy = oldPosition.y + stepY * i;
                            if (GetPieceOnPosition(cx, cy) != null)
                            {
                                blocked = true;
                                break;
                            }
                        }

                        if (!blocked)
                        {
                            GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                            // Non-capture extra move: destination must be empty
                            if (otherPiece == null)
                            {
                                if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                                    isValid = true;
                            }
                            // Capture with extra move: only Pawns / Knights / Bishops
                            else if (otherPiece.tag != this.tag && !otherPiece.name.Contains("BulP") && !otherPiece.name.Contains("King"))
                            {
                                if (!otherPiece.name.Contains("MahoB"))
                                {
                                    bool isPawnType =
                                        otherPiece.name.Contains("Pawn") ||
                                        otherPiece.name.Contains("Hdog") ||
                                        otherPiece.name.Contains("OathP") ||
                                        otherPiece.name.Contains("AssaP") ||
                                        otherPiece.name.Contains("ThiefP") ||
                                        otherPiece.name.Contains("AlphaP");

                                    bool isKnightType = otherPiece.name.Contains("Knight") || otherPiece.name.EndsWith("K");
                                    bool isBishopType = otherPiece.name.Contains("Bishop") || otherPiece.name.EndsWith("B");

                                    if (isPawnType || isKnightType || isBishopType)
                                    {
                                        if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                                            isValid = true;
                                    }
                                }

                                if (isValid)
                                    encounteredEnemy = otherPiece;
                            }
                        }
                    }
                }
            }
        }
        if (this.name.Contains("BaitP"))
        {
            bool boosted = IsAdjacentToFriendlyCptK(oldPosition);

            if ((this.tag == "White" && (oldPosition.y + 1 == newPosition.y || (boosted && oldPosition.y + 2 == newPosition.y))) ||
                (this.tag == "Black" && (oldPosition.y - 1 == newPosition.y || (boosted && oldPosition.y - 2 == newPosition.y))))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // Forward move (must be empty)
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        isValid = true;
                }
                // Diagonal capture (NO en passant, per your preference)
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    if (otherPiece != null && otherPiece.tag != this.tag && !otherPiece.name.Contains("BulP"))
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
                        isValid = true;
                }
            }
        }
        if (this.name.Contains("Pawn") || this.name.Contains("Hdog") || this.name.Contains("illuP") || this.name.Contains("CrysP"))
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
                    if (otherPiece != null && otherPiece.tag != this.tag && !otherPiece.name.Contains("BulP"))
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
        if (this.name.Contains("King") && !this.name.Contains("CommandKing"))
        {
            if (Mathf.Abs(oldPosition.x - newPosition.x) <= 1 && Mathf.Abs(oldPosition.y - newPosition.y) <= 1)
            {
                var occupant = GetPieceOnPosition(newPosition.x, newPosition.y);
                if (occupant != null && occupant.tag == this.tag) return false;

                if (excludeCheck) return true;
                
                var ignore = (occupant != null && occupant.tag != this.tag)
                    ? new GameObject[] { this.gameObject, occupant }
                    : new GameObject[] { this.gameObject };
                return !IsInCheck(newPosition, ignore);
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
        if (this.name.Contains("CamoufR") || this.name.Contains("WallR") || this.name.Contains("Rook") || this.name.Contains("Queen") || this.name.Contains("Vizier") || this.name.Contains("WHorsenK") || this.name.Contains("CageR") || this.name.Contains("VetQ") || this.name.Contains("ArchmQ"))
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
        if (this.name.Contains("Bishop") || this.name.Contains("Queen") || this.name.Contains("Vizier") || this.name.Contains("HunterB") || this.name.Contains("VetQ") || this.name.Contains("ArchmQ") || this.name.Contains("MB"))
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
        if (this.name.Contains("Knight") || this.name.Contains("WHorsenK"))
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
        if (this.name.Contains("SurB"))
        {
            bool isUp = this.name.Contains("SurBUP");

            int dx = Mathf.RoundToInt(newPosition.x - oldPosition.x);
            int dy = Mathf.RoundToInt(newPosition.y - oldPosition.y);

            int adx = Mathf.Abs(dx);
            int ady = Mathf.Abs(dy);

            // Must move diagonally
            if (adx == ady && adx > 0)
            {
                int stepX = dx / adx;
                int stepY = dy / ady;

                GameObject destinationPiece = GetPieceOnPosition(newPosition.x, newPosition.y);
                bool landingOnEnemy = destinationPiece != null && destinationPiece.tag != this.tag;

                bool blocked = false;

                // Scan path excluding destination
                for (int i = 1; i < adx; i++)
                {
                    float cx = oldPosition.x + stepX * i;
                    float cy = oldPosition.y + stepY * i;

                    GameObject p = GetPieceOnPosition(cx, cy);
                    if (p == null) continue;

                    if (!isUp)
                    {
                        // Base SurB:
                        // Friendly = ignore
                        // Enemy = blocks
                        if (p.tag != this.tag)
                        {
                            blocked = true;
                            break;
                        }
                    }
                    else
                    {
                        // SurBUP logic:
                        if (landingOnEnemy)
                        {
                            // If trying to capture, enemies block normally
                            if (p.tag != this.tag)
                            {
                                blocked = true;
                                break;
                            }
                        }
                        else
                        {
                            // If landing on empty square:
                            // Jump over EVERYTHING (friendly + enemy)
                            continue;
                        }
                    }
                }

                if (!blocked)
                {
                    // Cannot land on friendly piece
                    if (destinationPiece == null || destinationPiece.tag != this.tag)
                    {
                        // Capture case
                        if (landingOnEnemy)
                        {
                            if (!destinationPiece.name.Contains("BulP") &&
                                !destinationPiece.name.Contains("MahoB"))
                            {
                                if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                                {
                                    encounteredEnemy = destinationPiece;
                                    isValid = true;
                                }
                            }
                        }
                        else
                        {
                            // Empty tile move
                            if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                                isValid = true;
                        }
                    }
                }
            }
        }
        if (this.name.Contains("HopB"))
        {
            // Only white can use this piece
            if (this.tag != "White")
                return false;

            bool isUp = this.name.Contains("HopBUP");

            int dx = Mathf.RoundToInt(newPosition.x - oldPosition.x);
            int dy = Mathf.RoundToInt(newPosition.y - oldPosition.y);

            // Special hop moves: NON-CAPTURE only (destination must be empty)
            if (encounteredEnemy == null)
            {
                bool hopOk = false;

                if (!isUp)
                {
                    // HopB: one step backward for White (y - 1)
                    hopOk = (dx == 0 && dy == -1);
                }
                else
                {
                    // HopBUP: one step orthogonal in any direction
                    hopOk = (Mathf.Abs(dx) + Mathf.Abs(dy) == 1);
                }

                if (hopOk)
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                        return true;
                }
            }

            // Otherwise: regular bishop diagonal (like your Bishop/Queen diagonal block)
            if (Mathf.Abs(oldPosition.x - newPosition.x) == Mathf.Abs(oldPosition.y - newPosition.y) &&
                CountPiecesBetweenPoints(oldPosition, newPosition, Direction.Diagonal) == 0)
            {
                if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    return true;
            }

            // If neither hop nor diagonal, invalid
            return false;
        }
        //custom kings
        if (this.name.Contains("UPWarKing"))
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
                var occupant = GetPieceOnPosition(newPosition.x, newPosition.y);
                if (occupant != null) return false;

                // Same as base: optionally skip check validation
                if (excludeCheck) return true;

                // Check safety with the king considered moved to newPosition
                var ignore = new GameObject[] { this.gameObject };
                return !IsInCheck(newPosition, ignore);
            }
        }
        //custom knights
        if (name.Contains("SaKUP"))
            return ValidateSaKUP(oldPosition, newPosition, out encounteredEnemy, excludeCheck);
        if (name.Contains("SavK"))
            return ValidateSavK(oldPosition, newPosition, out encounteredEnemy, excludeCheck);
        if (name.Contains("EscKUP"))
            return ValidateEscKUP(oldPosition, newPosition, out encounteredEnemy, excludeCheck);
        if (name.Contains("EscK"))
            return ValidateEscK(oldPosition, newPosition, out encounteredEnemy, excludeCheck);
        if (name.Contains("ShocKUP"))
            return ValidateShocKUP(oldPosition, newPosition, out encounteredEnemy, excludeCheck);
        if (name.Contains("ShocK"))
            return ValidateShocK(oldPosition, newPosition, out encounteredEnemy, excludeCheck);
        if (name.Contains("PilKUP"))
            return ValidatePilKUP(oldPosition, newPosition, out encounteredEnemy, excludeCheck);
        if (name.Contains("PilK"))
            return ValidatePilK(oldPosition, newPosition, out encounteredEnemy, excludeCheck);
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
        if (this.name.Contains("KGuardK"))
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
        if (this.name.Contains("KEmmisKUP"))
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
        if (this.name.Contains("KEmmisK"))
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
                if (excludeCheck || (!excludeCheck && IsInCheck(newPosition) == false))
                {
                    isValid = true;
                }
            }
        }
        if (this.name.Contains("CavalryK"))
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
        if (this.name.Contains("BersP"))
        {
            int dir = (this.tag == "White") ? 1 : -1;

            float dx = newPosition.x - oldPosition.x;
            float dy = newPosition.y - oldPosition.y;

            GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

            // 1 tile forward non-capture
            if (Mathf.Approximately(dx, 0) && Mathf.Approximately(dy, dir) && otherPiece == null)
            {
                if (excludeCheck || !IsInCheck(newPosition))
                    isValid = true;

                encounteredEnemy = null;
            }
            // diagonal moves are NOT allowed at all (so no diagonal capture)
            else if (Mathf.Abs(dx) == 1 && Mathf.Approximately(dy, dir))
            {
                isValid = false;
                encounteredEnemy = null;
            }
            // 1 tile straight capture (only if occupied by enemy)
            else if (Mathf.Approximately(dx, 0) && Mathf.Approximately(dy, dir) && otherPiece != null && otherPiece.tag != this.tag)
            {
                if (excludeCheck || !IsInCheck(newPosition))
                    isValid = true;

                encounteredEnemy = otherPiece;
            }
            // UPBersP: always can move 2 tiles straight, and capture 2 tiles straight if path clear
            if (!isValid && this.name.Contains("UPBersP"))
            {
                if (Mathf.Approximately(dx, 0) && Mathf.Approximately(dy, dir * 2))
                {
                    Vector2 mid = new Vector2(oldPosition.x, oldPosition.y + dir);

                    bool midEmpty = GetPieceOnPosition(mid.x, mid.y) == null;

                    if (midEmpty)
                    {
                        // move 2 (destination empty)
                        if (otherPiece == null)
                        {
                            if (excludeCheck || !IsInCheck(newPosition))
                                isValid = true;

                            encounteredEnemy = null;
                        }
                        // capture 2 (destination enemy)
                        else if (otherPiece.tag != this.tag)
                        {
                            if (excludeCheck || !IsInCheck(newPosition))
                                isValid = true;

                            encounteredEnemy = otherPiece;
                        }
                    }
                }
            }
        }
        if (this.name.Contains("BulP"))
        {
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
                (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                        isValid = true;
                }

                encounteredEnemy = null;
            }
        }
        if (this.name.Contains("SkirmP"))
        {
            if ((this.tag == "White" && oldPosition.y + 1 == newPosition.y) ||
                (this.tag == "Black" && oldPosition.y - 1 == newPosition.y))
            {
                GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                // forward
                if (oldPosition.x == newPosition.x && otherPiece == null)
                {
                    if (excludeCheck || !IsInCheck(newPosition))
                        isValid = true;
                }
                // diagonal (capture OR empty)
                else if (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1)
                {
                    if (otherPiece == null || otherPiece.tag != this.tag)
                    {
                        if (excludeCheck || !IsInCheck(newPosition))
                            isValid = true;
                    }
                }

                encounteredEnemy = (otherPiece != null && otherPiece.tag != this.tag) ? otherPiece : null;
            }
            // UPSkirmP horizontal move
            if (this.name.Contains("UPSkirmP"))
            {
                if (oldPosition.y == newPosition.y &&
                    (oldPosition.x + 1 == newPosition.x || oldPosition.x - 1 == newPosition.x))
                {
                    GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                    if (otherPiece == null && (excludeCheck || !IsInCheck(newPosition)))
                        isValid = true;

                    encounteredEnemy = null;
                }
            }
        }
        if (this.name.Contains("UPArcherP"))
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
                bool threeDiag =
                    Mathf.Abs(newFile - oldFile) == 3 &&
                    ((this.tag == "White" && newRank == oldRank + 3) ||
                     (this.tag == "Black" && newRank == oldRank - 3)) &&
                    !target.name.Contains("King");  // can't snipe kings
                if (oneDiag || twoDiag || threeDiag)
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
                    bool isUPGuard = this.name.Contains("UPGuardP");

                    // target coord once (used for both block + capture-checker)
                    Vector2Int target = new Vector2Int(
                        Mathf.RoundToInt(newPosition.x - ChessUtils.MinCoord),
                        Mathf.RoundToInt(newPosition.y - ChessUtils.MinCoord));

                    var enemyContainer = (tag == "White" ? BlackPieces : WhitePieces).transform;
                    foreach (Transform enemy in enemyContainer)
                    {
                        if (enemy == null || !enemy.gameObject.activeSelf) continue;

                        var enemyPC = enemy.GetComponent<PieceController>();
                        if (enemyPC == null) continue;

                        // Is THIS enemy currently checking our king?
                        bool givesCheck = enemyPC.ValidateMovement(enemy.position, kingT.position, out _, true);
                        if (!givesCheck) continue;

                        // ── UPGuardP: can capture the checking piece directly, then sacrifice later in MovePiece ──
                        if (isUPGuard)
                        {
                            Vector2Int eC = new Vector2Int(
                                Mathf.RoundToInt(enemy.position.x - ChessUtils.MinCoord),
                                Mathf.RoundToInt(enemy.position.y - ChessUtils.MinCoord));

                            if (target == eC)
                            {
                                if (excludeCheck || (!excludeCheck && !IsInCheck(newPosition, new GameObject[] { enemy.gameObject })))
                                {
                                    isValid = true;
                                    encounteredEnemy = enemy.gameObject;
                                }
                                break;
                            }
                        }
                        // ── Base GuardP behavior: block line checks (R/B/Q) by moving onto an intervening square ──
                        string en = enemy.name;
                        if ((en.Contains("Rook") || en.Contains("Bishop") || en.Contains("Queen")))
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
                            if (between.Contains(target))
                            {
                                // ensure that, *after* moving, the king is not in check
                                if (excludeCheck || (!excludeCheck && !IsInCheck(newPosition)))
                                {
                                    isValid = true;
                                    encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y); // should be null (block squares)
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
            if (!this.name.Contains("UP"))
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
            else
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
                else if (this.tag == "White" && oldPosition.y - 1 == newPosition.y && (oldPosition.x == newPosition.x - 1 || oldPosition.x == newPosition.x + 1))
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
                else if (this.tag == "White"
                && oldPosition.y - 1 == newPosition.y
                && oldPosition.x == newPosition.x) 
                {
                    GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

                    if (otherPiece != null && otherPiece.tag != this.tag)
                    {
                        if (excludeCheck || !IsInCheck(newPosition))
                            isValid = true;
                    }

                    // only mark capture target if valid capture
                    if (isValid) encounteredEnemy = otherPiece;
                }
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
                if (isWhite && kingY > oldY && this.name.Contains("UPRoyalP"))
                    maxStep = 4;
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
                if (this.name.Contains("UP"))
                {
                    ProgressTracker.Coins += 1;
                    if (GameController != null) GameController.ShowCoinPopupOnPiece(gameObject, 1);
                }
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
            GameObject otherPiece = GetPieceOnPosition(newPosition.x, newPosition.y);

            // BaitP revenge capture from anywhere (teleport)
            if (otherPiece != null && otherPiece.tag != this.tag)
            {
                if (GameController != null && GameController.IsBaitPRevengeTargetFor(this.tag, this.name, otherPiece))
                {
                    if (excludeCheck == true || (excludeCheck == false && IsInCheck(newPosition) == false))
                    {
                        encounteredEnemy = otherPiece;
                        return true; // don't fall through to normal movement
                    }
                }
            }
            if (AllowSynergyMove)
            {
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
    private bool IsSquareThreatenedByEnemy(Vector3 squareWorldPos, GameObject[] ignoreEnemyPieces = null)
    {
        var enemyRoot = (tag == "White" ? BlackPieces : WhitePieces)?.transform;
        if (enemyRoot == null) return false;

        foreach (Transform enemy in enemyRoot)
        {
            if (enemy == null || !enemy.gameObject.activeSelf) continue;
            if (ignoreEnemyPieces != null && ignoreEnemyPieces.Contains(enemy.gameObject)) continue;

            var epc = enemy.GetComponent<PieceController>();
            if (epc == null) continue;

            // "excludeCheck:true" avoids recursive king-safety constraints
            if (epc.ValidateMovement(enemy.position, squareWorldPos, out _, true))
                return true;
        }
        return false;
    }
    private bool IsKnightL(Vector3 oldPosition, Vector3 newPosition)
    {
        float dx = Mathf.Abs(oldPosition.x - newPosition.x);
        float dy = Mathf.Abs(oldPosition.y - newPosition.y);
        return (dx == 1f && dy == 2f) || (dx == 2f && dy == 1f);
    }
    private bool ValidateSavK(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck)
    {
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

        // Regular knight move
        if (IsKnightL(oldPosition, newPosition))
        {
            if (encounteredEnemy != null && encounteredEnemy.tag == tag) return false;
            if (!excludeCheck && IsInCheck(newPosition)) return false;
            return true;
        }

        // Swap move (any distance) — must land on a FRIENDLY piece that is THREATENED
        if (encounteredEnemy != null && encounteredEnemy.tag == tag)
        {
            // prevent swapping with your own king 
            if (encounteredEnemy.name.Contains("King")) return false;

            Vector3 friendPos = encounteredEnemy.transform.position;
            bool threatened = IsSquareThreatenedByEnemy(friendPos);

            if (!threatened) return false;

            // King safety after the swap (board state changes because friend vacates its square)
            if (!excludeCheck && WouldSaviorSwapLeaveKingInCheck(encounteredEnemy, newPosition))
                return false;

            return true;
        }

        return false;
    }
    private bool ValidateSaKUP(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck)
    {
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

        // Regular knight move
        if (IsKnightL(oldPosition, newPosition))
        {
            if (encounteredEnemy != null && encounteredEnemy.tag == tag) return false;
            if (!excludeCheck && IsInCheck(newPosition)) return false;
            return true;
        }

        // Swap move (any distance) — can land on ANY friendly piece
        if (encounteredEnemy != null && encounteredEnemy.tag == tag)
        {
            // prevent swapping with your own king 
            if (encounteredEnemy.name.Contains("King")) return false;

            if (!excludeCheck && WouldSaviorSwapLeaveKingInCheck(encounteredEnemy, newPosition))
                return false;

            return true;
        }

        return false;
    }
    private bool IsAdjacentToLastWhiteMovedPiece(Vector3 newPosition)
    {
        if (GameController == null) return false;
        if (tag != "White") return false; // White-only piece rule

        var last = GameController.LastWhiteMovedPiece;
        if (last == null) return false;

        Vector3 lp = last.transform.position;

        float dx = Mathf.Abs(newPosition.x - lp.x);
        float dy = Mathf.Abs(newPosition.y - lp.y);

        // Adjacent 8-neighborhood, not the same square
        return (dx <= 1f && dy <= 1f) && !(dx == 0f && dy == 0f);
    }
    private bool ValidateEscK(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck)
    {
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

        // Regular knight move (own validate)
        if (IsKnightL(oldPosition, newPosition))
        {
            if (encounteredEnemy != null && encounteredEnemy.tag == tag) return false;
            if (!excludeCheck && IsInCheck(newPosition)) return false;
            return true;
        }

        // Escort move: must land adjacent to last moved white piece; NON-capture only
        if (IsAdjacentToLastWhiteMovedPiece(newPosition))
        {
            if (encounteredEnemy != null) return false; // must be empty
            if (!excludeCheck && IsInCheck(newPosition)) return false;
            return true;
        }

        return false;
    }
    private bool ValidateEscKUP(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck)
    {
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

        // Regular knight move (own validate)
        if (IsKnightL(oldPosition, newPosition))
        {
            if (encounteredEnemy != null && encounteredEnemy.tag == tag) return false;
            if (!excludeCheck && IsInCheck(newPosition)) return false;
            return true;
        }

        // Escort move: adjacent to last moved white piece; CAN capture (but not friendlies)
        if (IsAdjacentToLastWhiteMovedPiece(newPosition))
        {
            if (encounteredEnemy != null && encounteredEnemy.tag == tag) return false;
            if (!excludeCheck && IsInCheck(newPosition)) return false;
            return true;
        }

        return false;
    }
    private bool WouldSaviorSwapLeaveKingInCheck(GameObject friendlyPieceOnTarget, Vector3 targetSquare)
    {
        Vector3 savFrom = transform.position;
        Vector3 friendFrom = friendlyPieceOnTarget.transform.position;

        // perform temporary swap
        transform.position = new Vector3(targetSquare.x, targetSquare.y, savFrom.z);
        friendlyPieceOnTarget.transform.position = new Vector3(savFrom.x, savFrom.y, friendFrom.z);

        // check king safety on the swapped board
        bool inCheck = IsInCheck(transform.position);

        // revert
        friendlyPieceOnTarget.transform.position = friendFrom;
        transform.position = savFrom;

        return inCheck;
    }
    private bool TryExecuteSaviorSwapIfNeeded(GameObject encounteredOnTarget, Vector3 newPosition)
    {
        if (encounteredOnTarget == null) return false;
        if (encounteredOnTarget.tag != tag) return false;

        // only our Savior Knights do this
        if (!name.Contains("SavK")) return false; // matches SavK and SavKUP
        if (!name.Contains("SaKUP")) return false;
        // swap positions instantly (works with your current move system without needing the other piece to animate)
        Vector3 savFrom = oldPosition; // oldPosition is already set in your MovePiece()
        Vector3 friendFrom = encounteredOnTarget.transform.position;

        // Move the friendly piece to savior's starting square
        encounteredOnTarget.transform.position = new Vector3(savFrom.x, savFrom.y, encounteredOnTarget.transform.position.z);

        // Place savior on the target square
        transform.position = new Vector3(newPosition.x, newPosition.y, transform.position.z);

        return true;
    }
    private bool ShockCaptureLeavesKingSafe(GameObject targetToBeCaptured)
    {
        // Final board: THIS piece stays at oldPosition (doesn't vacate),
        // but the captured enemy is gone. We test check in that final state.
        if (targetToBeCaptured == null) return true;

        bool wasActive = targetToBeCaptured.activeSelf;
        if (wasActive) targetToBeCaptured.SetActive(false);

        bool inCheck = IsInCheck(oldPosition); // keep this piece on its original square

        if (wasActive) targetToBeCaptured.SetActive(true);

        return !inCheck;
    }
    private bool ValidateShocK(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck)
    {
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

        // Must be a knight L move
        if (!IsKnightL(oldPosition, newPosition))
            return false;

        // Can't land on friendly piece
        if (encounteredEnemy != null && encounteredEnemy.tag == tag)
            return false;

        if (!excludeCheck)
        {
            // If it's a capture, king safety should be checked in the "bounce-back" final state.
            if (encounteredEnemy != null && encounteredEnemy.tag != tag)
            {
                if (!ShockCaptureLeavesKingSafe(encounteredEnemy))
                    return false;
            }
            else
            {
                // Non-capture behaves like a normal knight move (ends on newPosition)
                if (IsInCheck(newPosition))
                    return false;
            }
        }

        return true;
    }
    private bool ValidateShocKUP(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck)
    {
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

        // Must be a knight L move
        if (!IsKnightL(oldPosition, newPosition))
            return false;

        // Can't land on friendly piece
        if (encounteredEnemy != null && encounteredEnemy.tag == tag)
            return false;

        if (!excludeCheck)
        {
            if (encounteredEnemy != null && encounteredEnemy.tag != tag)
            {
                if (!ShockCaptureLeavesKingSafe(encounteredEnemy))
                    return false;
            }
            else
            {
                if (IsInCheck(newPosition))
                    return false;
            }
        }

        return true;
    }
    private bool ValidatePilK(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck)
    {
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

        if (!IsKnightL(oldPosition, newPosition)) return false;
        if (encounteredEnemy != null && encounteredEnemy.tag == tag) return false;

        if (!excludeCheck && IsInCheck(newPosition)) return false;
        return true;
    }
    private bool ValidatePilKUP(Vector3 oldPosition, Vector3 newPosition, out GameObject encounteredEnemy, bool excludeCheck)
    {
        encounteredEnemy = GetPieceOnPosition(newPosition.x, newPosition.y);

        if (!IsKnightL(oldPosition, newPosition)) return false;
        if (encounteredEnemy != null && encounteredEnemy.tag == tag) return false;

        if (!excludeCheck && IsInCheck(newPosition)) return false;
        return true;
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
        if (piece == null) return;
        piece.SetActive(false);
        Destroy(piece);
    }
    private string CleanName(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        name = name.Replace("(Clone)", "").Trim();
        int idx = name.IndexOf(" (");
        if (idx >= 0) name = name.Substring(0, idx).Trim();
        return name;
    }
    GameObject GetPieceOnPosition(float positionX, float positionY, string color = null)
    {
        if (color == null || color.ToLower() == "white")
        {
            foreach (Transform piece in WhitePieces.transform)
            {
                // Added !piece.gameObject.activeSelf check
                if (!piece.gameObject.activeSelf) continue;

                if (Mathf.Abs(piece.position.x - positionX) < 0.05f && Mathf.Abs(piece.position.y - positionY) < 0.05f)
                {
                    return piece.gameObject;
                }
            }
        }
        if (color == null || color.ToLower() == "black")
        {
            foreach (Transform piece in BlackPieces.transform)
            {
                // Added !piece.gameObject.activeSelf check
                if (!piece.gameObject.activeSelf) continue;

                if (Mathf.Abs(piece.position.x - positionX) < 0.05f && Mathf.Abs(piece.position.y - positionY) < 0.05f)
                {
                    return piece.gameObject;
                }
            }
        }
        return null;
    }
    private int CountPiecesBetweenPoints(Vector3 from, Vector3 to, Direction dir)
    {
        // Convert world board coords (0..7)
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
        var gc = GameController;
        if (gc == null) return null;

        foreach (Transform t in gc.WhitePieces.transform)
            if (SameCell(t.position, pos)) return t.gameObject;

        foreach (Transform t in gc.BlackPieces.transform)
            if (SameCell(t.position, pos)) return t.gameObject;

        return null;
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
            // ───── execute scheduled ShieldWP retaliation ─────
            if (retaliateAfterMove && retaliationShieldController != null)
            {
                retaliationShieldController.suppressEndTurnThisMove = true;
                retaliationShieldController.MovePiece(retaliationTarget, true);
                retaliateAfterMove = false;
                retaliationShieldController = null;
            }
            if (destroyAfterMove) DeactivateAndDestroy(gameObject);
            if (this.transform.position == newPositionX)
            {                
                this.transform.SetPositionAndRotation(newPositionX, this.transform.rotation);
                SnapToGrid();
                MovingX = false;
                if (GameController.SelectedPiece != null)
                {
                    GameController.DeselectPiece();
                    if (!suppressEndTurnThisMove)
                        GameController.EndTurn();
                }
                suppressEndTurnThisMove = false;
            }            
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
                // ───── execute scheduled ShieldWP retaliation ─────
                if (retaliateAfterMove && retaliationShieldController != null)
                {
                    retaliationShieldController.suppressEndTurnThisMove = true;
                    retaliationShieldController.MovePiece(retaliationTarget, true);
                    retaliateAfterMove = false;
                    retaliationShieldController = null;
                }
                if (destroyAfterMove) DeactivateAndDestroy(gameObject);
                if (GameController.SelectedPiece != null)
                {
                    GameController.DeselectPiece();

                    if (!suppressEndTurnThisMove)
                        GameController.EndTurn();
                }
                suppressEndTurnThisMove = false;                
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
    private bool _promotionLogged = false;
    public void Promote(Vector3 atPosition)
    {
        if (name.Contains("TEMP")) return; // skip temporary pieces used in testing
        if (name.Contains("Alpha")) return;
        // only pawns promote
        var pt = GetComponent<PieceType>();
        bool isTypedPawn = pt != null &&
                           string.Equals(pt.TypeName, "Pawn", System.StringComparison.OrdinalIgnoreCase);
        bool isNamedPawnLike = name.Contains("Pawn") || name.Contains("AssaP") || name.Contains("BersP")
                             || name.Contains("BulP") || name.Contains("OathP") || name.Contains("SkirmP")
                             || name.Contains("ThiefP") || name.Contains("illuP")
                             || name.Contains("CrysP");
        if (!isTypedPawn && !isNamedPawnLike) return;
        
        // compute board rank (1..8). assumes MinCoord = world Y of rank 1
        int rank = Mathf.RoundToInt(atPosition.y - ChessUtils.MinCoord) + 1;

        // color detection
        bool isWhite = name.Contains("White") || tag == "White";
        bool isBlack = name.Contains("Black") || tag == "Black";

        // only promote if correct color reached its proper rank
        if ((isWhite && rank == 8) || (isBlack && rank == 1))
        {
            if (name.Contains("UPThiefP") && !_thiefPromotionRewarded)
            {
                _thiefPromotionRewarded = true;
                ProgressTracker.Coins += 2;
                var gc = FindObjectOfType<GameController>();
                if (gc != null) gc.UpdateCoinUI();
                if (gc != null) gc.ShowCoinPopupOnPiece(gameObject, 2);
            }
            name = isWhite ? "White Queen" : "Black Queen";
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && QueenSprite != null) sr.sprite = QueenSprite;
            if (pt != null) pt.TypeName = "Queen";
            GetComponent<IlluPController>()?.OnPromote();

            DLog.EditorAndDev("Promoted to Queen at " + atPosition);
            if (isWhite && !_promotionLogged)
            {
                _promotionLogged = true; // prevent double-counting in any edge cases
                var gc = FindObjectOfType<GameController>();
                if (gc != null) gc.RegisterPromotion("Queen", isWhite: true);
            }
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
