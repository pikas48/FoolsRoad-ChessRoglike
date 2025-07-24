using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Text;
using TMPro;

using static UnityEngine.GraphicsBuffer;

public class GameController : MonoBehaviour
{
    #region
    public GameObject Board;
    public GameObject WhitePieces;
    public GameObject BlackPieces;
    public GameObject SelectedPiece;
    public bool WhiteTurn = true;
    public string StartingFEN { get; private set; }
    [Header("Stockfish AI")]
    public StockfishClient StockfishAI;
    [Tooltip("If true, Black is controlled by Stockfish; if false, Black moves are manual")]
    public bool BlackIsAI = true;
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
    [Header("Value-Based Black Setup")]
    [Tooltip("If true, will place Black pieces to match White’s total material value ±1")]
    public bool RandomizeBlackByValue = false;
    public static bool LastMoveCaptured { get; set; } = false;
    [Header("Debug (Read-only)")]
    [Tooltip("Mirrors LastMoveCaptured at runtime")]
    [SerializeField] private bool lastMoveCapturedInspector;
    [Header("Move Highlight")]
    public GameObject MoveHighlightPrefab;
    private List<GameObject> moveHighlights = new List<GameObject>();
    [Header("Undo Testing")]
    public Button UndoWhiteButton;    // assign in Inspector
    // when true, Skip the EndTurn() inside DoAIMove to avoid a second toggle
    public static bool skipNextAICallToEndTurn = false;
    public PieceController LastWhiteMovedPiece;

    public Button OrderButton;
    public Button AttackButton;
    public Button DefendButton;
    public Button CancelButton;
    private bool hasUsedCommandThisTurn = false;
    private bool isCancellingCommandMode = false;
    public PieceController attackChosenPawn = null;
    private List<GameObject> attackHighlights = new List<GameObject>();
    private bool isAttackSelectingPawn = false;
    public int CommandPoints = 3;
    public TMP_Text CommandPointsText;
    private bool isAttackPointReserved = false;

    private bool isDefendSelectingPawn = false;
    public PieceController defendChosenPawn = null;
    private bool isDefendPointReserved = false;
    private List<GameObject> defendHighlights = new List<GameObject>();

    public GameObject HidingBushPrefab;
    public Button SetHidingSpotButton;
    public Button CancelHidingButton;
    public bool isHidingSpotMode = false;
    private List<GameObject> activeBushes = new();

    #endregion

    private struct PieceState
    {
        public PieceController pc;
        public Vector3 pos;
        public bool active;
    }
    private class BoardSnapshot
    {
        public List<PieceState> whiteStates = new();
        public List<PieceState> blackStates = new();
    }
    private List<BoardSnapshot> whiteHistory = new();
    // Use this for initialization
    void Start()
    {
        WhiteTurn = true;
        SelectedPiece = null;
        // find engine component in scene
        StockfishAI = FindObjectOfType<StockfishClient>();

        if (RandomizeWhitePieces || RandomizeBlackPieces || RandomizeBlackByValue)
            InitializeRandomSetup();
        SnapshotBoard();
        StartingFEN = GenerateCurrentFEN();
        MoveHistory = "";
        ShowOrder();
        

        int vizierCount = 0;
        foreach (Transform piece in WhitePieces.transform)
        {
            if (piece.name.Contains("Vizier") && piece.gameObject.activeSelf)
            {
                vizierCount++;
            }
        }
        CommandPoints += vizierCount * 2;

        SetHidingSpotButton.gameObject.SetActive(IsWhiteSurvKing());

        UpdateCommandPointsUI();
    }
    public void UpdateCommandPointsUI()
    {
        if (CommandPointsText == null) return;

        bool hasCommandKing = IsWhiteCommandKing();

        CommandPointsText.gameObject.SetActive(hasCommandKing);

        if (hasCommandKing)
            CommandPointsText.text = $"Command Points: {CommandPoints}";
    }
    public void OnSetHidingSpot()
    {
        var survKing = WhitePieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => p.name.Contains("SurvKing"));

        if (survKing == null || survKing.IsInCheck(survKing.transform.position))
        {
            Debug.Log("Cannot set hiding spot — SurvKing missing or in check.");
            return;
        }

        StartCoroutine(OrderHidingSpot());
    }
    IEnumerator OrderHidingSpot()
    {
        isHidingSpotMode = true;
        CancelHidingButton.gameObject.SetActive(true);
        SetHidingSpotButton.gameObject.SetActive(false);
        DeselectPiece();

        // Wait for mouse release after activation
        yield return new WaitUntil(() => !Input.GetMouseButton(0));

        while (isHidingSpotMode == true)
        {
            // If cancel is pressed, exit immediately
            if (!isHidingSpotMode)
            {                
                CancelHidingButton.gameObject.SetActive(false);
                SetHidingSpotButton.gameObject.SetActive(IsWhiteSurvKing());
                yield break;
            }

            if (Input.GetMouseButtonDown(0) &&
                !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                Vector3 clickWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                clickWorld.z = -0.5f;

                Vector2Int coord = ChessUtils.WorldToCoord(clickWorld);
                Vector3 snappedPos = ChessUtils.CoordToWorld(coord, -0.5f);

                if (GetPieceOnPosition(snappedPos.x, snappedPos.y) == null)
                {
                    var bush = Instantiate(HidingBushPrefab, snappedPos, Quaternion.identity);
                    activeBushes.Add(bush);

                    isHidingSpotMode = false;                    
                    SetHidingSpotButton.gameObject.SetActive(IsWhiteSurvKing());
                    EndTurn();
                    CancelHidingButton.gameObject.SetActive(false);
                    yield break;
                }
                else
                {
                    Debug.Log("Can't place hiding bush on occupied tile.");
                }
            }
            yield return null;
        }
    }
    public void OnCancelHidingSpot()
    {
        if (!isHidingSpotMode) return;

        isHidingSpotMode = false;
        CancelHidingButton.gameObject.SetActive(false);
        SetHidingSpotButton.gameObject.SetActive(true);
        Debug.Log("Hiding spot mode cancelled.");
    }
    public void ShowOrder()
    {
        if (isAttackPointReserved)
        {
            isAttackPointReserved = false;
            Debug.Log("Attack command cancelled—refunding command point!");
            UpdateCommandPointsUI();
        }
        if (isDefendPointReserved)
        {
            isDefendPointReserved = false;
            Debug.Log("Defend command cancelled—refunding command point!");
            UpdateCommandPointsUI();
        }
        ClearDefendHighlights();
        isDefendSelectingPawn = false;
        if (defendChosenPawn != null)
        {
            var sr = defendChosenPawn.GetComponent<SpriteRenderer>();
            sr.color = defendChosenPawn.OriginalColor;
            defendChosenPawn = null;
        }

        ClearAttackHighlights();
        isAttackSelectingPawn = false;
        if (attackChosenPawn != null)
        {
            attackChosenPawn.GetComponent<SpriteRenderer>().color = attackChosenPawn.OriginalColor;
            attackChosenPawn = null;
        }

        isCancellingCommandMode = true;
        hasUsedCommandThisTurn = false;
        DeselectPiece();       
        
        if (IsWhiteCommandKing())
        {
            OrderButton.gameObject.SetActive(true);
            AttackButton.gameObject.SetActive(false);
            DefendButton.gameObject.SetActive(false);
            CancelButton.gameObject.SetActive(false);
        }
        else
        {
            OrderButton.gameObject.SetActive(false);
            AttackButton.gameObject.SetActive(false);
            DefendButton.gameObject.SetActive(false);
            CancelButton.gameObject.SetActive(false);
        }
    }
    private void ClearAttackHighlights()
    {
        foreach (var h in attackHighlights)
            Destroy(h);
        attackHighlights.Clear();
    }
    private void ClearAttackSelection()
    {
        if (attackChosenPawn != null)
        {
            var sr = attackChosenPawn.GetComponent<SpriteRenderer>();
            sr.color = attackChosenPawn.OriginalColor;
            attackChosenPawn = null;
        }
        ClearMoveHighlights();
    }
    bool IsWhiteCommandKing()
    {
        foreach (Transform piece in WhitePieces.transform)
        {
            if (piece.name.Contains("CommandKing"))
                return true;
        }
        return false;
    }
    public void ShowCommandOptions()
    {
        OrderButton.gameObject.SetActive(false);
        AttackButton.gameObject.SetActive(true);
        DefendButton.gameObject.SetActive(true);
        CancelButton.gameObject.SetActive(true);
        UpdateCommandButtonsInteractable();
    }
    public void UpdateCommandButtonsInteractable()
    {
        // Only allow attack/defend if it's White's turn
        bool enable = WhiteTurn && !hasUsedCommandThisTurn && CommandPoints > 0;
        AttackButton.interactable = enable;
        DefendButton.interactable = enable;
    }
    public void OnCommandAttack()
    {
        if (hasUsedCommandThisTurn || !WhiteTurn) return;
        if (CommandPoints <= 0)
        {
            Debug.Log("No Command Points left!");
            return;
        }

        isAttackPointReserved = true;

        hasUsedCommandThisTurn = true;
        UpdateCommandButtonsInteractable();

        Debug.Log("Attack command selected!");
        StartCoroutine(HandleCommandKingAttack());
    }
    IEnumerator HandleCommandKingAttack()
    {
        isCancellingCommandMode = false;
        isAttackSelectingPawn = true;

        Debug.Log("Attack command started!");
        // Find CommandKing on the white side
        var commandKing = WhitePieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => p.name.Contains("CommandKing"));

        if (commandKing == null)
        {
            Debug.Log("No CommandKing found!");
            yield break;
        }
        PieceController checkingEnemy = null;
        foreach (Transform enemy in BlackPieces.transform)
        {
            var pc = enemy.GetComponent<PieceController>();
            if (pc != null && pc.ValidateMovement(pc.transform.position, commandKing.transform.position, out _, true))
            {
                if (IsAdjacent(commandKing.transform.position, pc.transform.position))
                {
                    checkingEnemy = pc;
                    break;
                }
            }
        }
        // 1. Let player pick a valid pawn
        PieceController chosenPawn = null;
        while (chosenPawn == null && !isCancellingCommandMode)
        {
            Debug.Log("Waiting for player to pick a valid pawn...");

            yield return new WaitUntil(() => SelectedPiece != null || isCancellingCommandMode);
            if (isCancellingCommandMode)
            {
                Debug.Log("Attack cancelled during pawn selection.");
                yield break;
            }

            var pc = SelectedPiece.GetComponent<PieceController>();

            if (pc != null && pc.tag == "White" && pc.name.Contains("P"))
            {
                if (!LeavesKingInCheckAfterRemove(pc) || checkingEnemy != null)

                {
                    chosenPawn = pc;
                    attackChosenPawn = pc;

                    // Confirm final selection → clear board selection, keep highlight
                    SelectedPiece = null;
                    var sr = attackChosenPawn.GetComponent<SpriteRenderer>();
                    sr.color = Color.yellow;

                    Debug.Log($"Chosen Pawn: {pc.name} is locked in for attack!");
                }
                else
                {
                    Debug.Log("Can't pick this pawn—it leaves a king in check!");
                    DeselectPiece();
                }
            }
            else
            {
                DeselectPiece();
            }
        }
        isAttackSelectingPawn = false;

        // Highlight adjacent enemy tiles
        ClearAttackHighlights();

        foreach (Transform enemy in BlackPieces.transform)
        {
            if (enemy == null || !enemy.gameObject.activeSelf) continue;
            if (IsAdjacent(commandKing.transform.position, enemy.position))
            {
                var go = Instantiate(
                    MoveHighlightPrefab,
                    new Vector3(enemy.position.x, enemy.position.y, -0.5f),
                    Quaternion.identity
                );
                attackHighlights.Add(go);
            }
        }
        // 2. Let player pick an enemy adjacent to CommandKing
        PieceController targetEnemy = null;
        while (targetEnemy == null && !isCancellingCommandMode)
        {
            Debug.Log("Waiting for player to pick an enemy adjacent to CommandKing...");

            yield return new WaitUntil(() => SelectedPiece != null || isCancellingCommandMode);
            if (isCancellingCommandMode)
            {
                Debug.Log("Attack cancelled during enemy selection.");
                yield break;
            }

            var pc = SelectedPiece.GetComponent<PieceController>();

            if (pc != null && pc.tag == "Black")
            {
                if (IsAdjacent(commandKing.transform.position, pc.transform.position))
                {
                    Debug.Log($"Testing if moving {attackChosenPawn.name} to {pc.name} leaves King in check...");

                    // Store original states
                    Vector3 pawnOldPos = attackChosenPawn.transform.position;
                    Vector3 enemyOldPos = pc.transform.position;
                    bool enemyWasActive = pc.gameObject.activeSelf;

                    ////////////////////////////////////
                    // Simulate: remove enemy, move pawn
                    pc.gameObject.SetActive(false);
                    attackChosenPawn.transform.position = enemyOldPos;

                    // Build list of ignored pieces (captured enemy)
                    var ignored = new GameObject[] { pc.gameObject };

                    // Check both kings ignoring the captured enemy
                    bool ourKingInCheck = commandKing.IsInCheck(commandKing.transform.position, ignored);

                    // Find enemy king
                    var enemyKing = BlackPieces.GetComponentsInChildren<PieceController>()
                        .FirstOrDefault(p => p.name.Contains("King"));
                    bool enemyKingInCheck = enemyKing != null && enemyKing.IsInCheck(enemyKing.transform.position, ignored);

                    // Restore
                    pc.gameObject.SetActive(enemyWasActive);
                    attackChosenPawn.transform.position = pawnOldPos;

                    if (ourKingInCheck || enemyKingInCheck)
                    {
                        Debug.Log("Move would leave a king in check! Can't pick this enemy!");
                        continue;
                    }

                    // Accept this enemy target
                    targetEnemy = pc;
                }
                else
                {
                    Debug.Log("Enemy not adjacent to CommandKing!");
                }
            }
            DeselectPiece();
        }
        // 3. Capture the enemy with the pawn
        if (chosenPawn != null && targetEnemy != null)
        {
            Debug.Log($">>> Moving pawn {chosenPawn.name} to capture {targetEnemy.name}");

            chosenPawn.MovePiece(targetEnemy.transform.position, force: true);
            if (isAttackPointReserved)
            {
                CommandPoints--;
                isAttackPointReserved = false;
                UpdateCommandPointsUI();
            }
            ClearAttackHighlights();

            if (attackChosenPawn != null)
            {
                attackChosenPawn.GetComponent<SpriteRenderer>().color = attackChosenPawn.OriginalColor;
                attackChosenPawn = null;
            }

        }
        // 4. End turn
        EndTurn();
    }
    private void ShowEnemyAdjacents(PieceController commandKing)
    {
        ClearMoveHighlights();

        foreach (Transform enemy in BlackPieces.transform)
        {
            if (!enemy.gameObject.activeSelf) continue;

            if (IsAdjacent(commandKing.transform.position, enemy.position))
            {
                var go = Instantiate(
                    MoveHighlightPrefab,
                    new Vector3(enemy.position.x, enemy.position.y, -0.5f),
                    Quaternion.identity
                );
                moveHighlights.Add(go);
            }
        }
    }
    public void OnCommandDefend()
    {
        if (hasUsedCommandThisTurn || !WhiteTurn) return;
        if (CommandPoints <= 0)
        {
            Debug.Log("No Command Points left!");
            return;
        }

        isDefendPointReserved = true;

        hasUsedCommandThisTurn = true;
        UpdateCommandButtonsInteractable();

        Debug.Log("Defend command selected!");
        StartCoroutine(HandleCommandKingDefend());
    }
    IEnumerator HandleCommandKingDefend()
    {
        isCancellingCommandMode = false;
        isDefendSelectingPawn = true;

        Debug.Log("Defend mode started!");

        // 1) Find CommandKing
        var commandKing = WhitePieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => p.name.Contains("CommandKing"));
        if (commandKing == null)
        {
            Debug.Log("No CommandKing found!");
            yield break;
        }

        // 2) Find checking enemy (Q/R/B more than 1 tile away)
        PieceController checkingEnemy = null;
        foreach (Transform enemy in BlackPieces.transform)
        {
            var pc = enemy.GetComponent<PieceController>();
            if (pc != null &&
                (pc.name.Contains("Queen") || pc.name.Contains("Rook") || pc.name.Contains("Bishop")) &&
                pc.ValidateMovement(pc.transform.position, commandKing.transform.position, out _, true))
            {
                if (!IsAdjacent(commandKing.transform.position, pc.transform.position))
                {
                    checkingEnemy = pc;
                    break;
                }
            }
        }
        if (checkingEnemy == null)
        {
            Debug.Log("No valid checking enemy found!");
            yield break;
        }

        Debug.Log("Enemy in check detected: " + checkingEnemy.name);

        // 3) Let player pick a pawn
        while (defendChosenPawn == null && !isCancellingCommandMode)
        {
            yield return new WaitUntil(() => SelectedPiece != null || isCancellingCommandMode);
            if (isCancellingCommandMode) yield break;

            var pc = SelectedPiece.GetComponent<PieceController>();
            if (pc != null && pc.tag == "White" && pc.name.Contains("P"))
            {
                defendChosenPawn = pc;
                SelectedPiece = null;
                Debug.Log("Pawn selected for defense: " + pc.name);
            }
            else
            {
                DeselectPiece();
            }
        }
        isDefendSelectingPawn = false;

        // 4) Highlight the tiles between enemy and CommandKing
        ClearDefendHighlights();

        Vector2Int kingCoord = ChessUtils.WorldToCoord(commandKing.transform.position);
        Vector2Int enemyCoord = ChessUtils.WorldToCoord(checkingEnemy.transform.position);
        int dx = enemyCoord.x - kingCoord.x;
        int dy = enemyCoord.y - kingCoord.y;
        int sx = dx == 0 ? 0 : dx / Mathf.Abs(dx);
        int sy = dy == 0 ? 0 : dy / Mathf.Abs(dy);

        Vector2Int pawnCoord = ChessUtils.WorldToCoord(defendChosenPawn.transform.position);
        Vector2Int cursor = kingCoord + new Vector2Int(sx, sy);
        List<Vector2Int> blockCoords = new List<Vector2Int>();

        while (cursor != enemyCoord)
        {
            if (cursor == pawnCoord)
            {
                cursor += new Vector2Int(sx, sy);
                continue;  // skip highlighting the pawn's own tile
            }

            blockCoords.Add(cursor);
            Vector3 world = ChessUtils.CoordToWorld(cursor, -0.5f);
            var go = Instantiate(MoveHighlightPrefab, world, Quaternion.identity);
            defendHighlights.Add(go);

            cursor += new Vector2Int(sx, sy);
        }

        if (blockCoords.Count == 0)
        {
            Debug.Log("No valid blocking squares found.");
            yield break;
        }

        // 5) Let player pick a square
        Vector2Int? selectedCoord = null;
        while (!selectedCoord.HasValue && !isCancellingCommandMode)
        {
            yield return new WaitUntil(() => Input.GetMouseButtonDown(0) || isCancellingCommandMode);
            if (isCancellingCommandMode) yield break;

            Vector3 clickWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            clickWorld.z = -0.5f;
            Vector2Int clickedCoord = ChessUtils.WorldToCoord(clickWorld);

            // Reject selecting own current tile
            if (clickedCoord == pawnCoord)
            {
                Debug.Log("Can't select your own current tile.");
                continue;
            }

            if (blockCoords.Contains(clickedCoord))
            {
                selectedCoord = clickedCoord;
            }
        }

        if (!selectedCoord.HasValue) yield break;

        Debug.Log($"Target square chosen for defense at coord: {selectedCoord.Value}");

        // 6) Check that the target square is empty BEFORE moving
        Vector3 snappedTarget = ChessUtils.CoordToWorld(selectedCoord.Value, defendChosenPawn.transform.position.z);
        var occupant = GetPieceOnPosition(snappedTarget.x, snappedTarget.y);
        if (occupant != null)
        {
            Debug.Log("Defend move target is occupied. Aborting.");
            yield break;
        }

        // Extra safety: prevent moving to own square (redundant but safe)
        if (selectedCoord.Value == pawnCoord)
        {
            Debug.Log("Defend move rejected: can't move to own square!");
            yield break;
        }

        // 7) Validate move does not leave kings in check (simulate move)
        Vector3 pawnOldPos = defendChosenPawn.transform.position;
        defendChosenPawn.transform.position = snappedTarget;

        var ignored = new GameObject[] { };
        bool ourKingInCheck = commandKing.IsInCheck(commandKing.transform.position, ignored);
        var enemyKing = BlackPieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => p.name.Contains("King"));
        bool enemyKingInCheck = enemyKing != null && enemyKing.IsInCheck(enemyKing.transform.position, ignored);

        // NEW: ensure this move doesn't newly check the enemy king
        if (enemyKing != null)
        {
            bool wouldCheckEnemyKing = DoesPawnThreatenEnemyKing(defendChosenPawn, enemyKing, snappedTarget);


            if (wouldCheckEnemyKing)
            {
                Debug.Log("Invalid defend move: would check the enemy king after moving!");
                defendChosenPawn.transform.position = pawnOldPos;
                ShowOrder();
                yield break;
            }
        }

        // Restore pawn position after simulation
        defendChosenPawn.transform.position = pawnOldPos;

        if (ourKingInCheck || enemyKingInCheck)
        {
            Debug.Log("Invalid move: would leave king in check.");
            ShowOrder();
            yield break;
        }

        // 8) Perform the actual move (no teleport!)
        defendChosenPawn.ForceInstantMove = false;
        defendChosenPawn.MovePiece(snappedTarget, force: true);



        if (isDefendPointReserved)
        {
            CommandPoints--;
            isDefendPointReserved = false;
            UpdateCommandPointsUI();
        }

        ClearDefendHighlights();

        if (defendChosenPawn != null)
        {
            var sr = defendChosenPawn.GetComponent<SpriteRenderer>();
            sr.color = defendChosenPawn.OriginalColor;
            defendChosenPawn = null;
        }

        Debug.Log("Defend action completed!");

        EndTurn();
    }
    private bool DoesPawnThreatenEnemyKing(PieceController pawn, PieceController enemyKing, Vector3 targetPosition)
    {
        if (pawn == null || enemyKing == null) return false;

        return pawn.ValidateMovement(targetPosition, enemyKing.transform.position, out _, true);
    }
    private void ClearDefendHighlights()
    {
        foreach (var h in defendHighlights)
            Destroy(h);
        defendHighlights.Clear();
    }
    bool IsAdjacent(Vector3 a, Vector3 b)
    {
        return Mathf.Abs(a.x - b.x) <= 1 && Mathf.Abs(a.y - b.y) <= 1;
    }
    bool LeavesKingInCheckAfterRemove(PieceController pawn)
    {
        // simulate removing this pawn
        Vector3 oldPos = pawn.transform.position;
        pawn.gameObject.SetActive(false);

        bool result = false;
        var whiteKing = WhitePieces.GetComponentsInChildren<PieceController>()
                        .FirstOrDefault(p => p.name.Contains("King"));
        var blackKing = BlackPieces.GetComponentsInChildren<PieceController>()
                        .FirstOrDefault(p => p.name.Contains("King"));
        if (whiteKing != null && whiteKing.IsInCheck(whiteKing.transform.position)) result = true;
        if (blackKing != null && blackKing.IsInCheck(blackKing.transform.position)) result = true;

        // restore
        pawn.gameObject.SetActive(true);
        pawn.transform.position = oldPos;

        return result;
    }    
    void InitializeRandomSetup()
    {
        float min = ChessUtils.MinCoord;
        var allSquares = Board.transform.Cast<Transform>().Select(t => t.position).ToList();
        // White rows (unchanged) …
        var whiteSquares = allSquares
            .Where(p => Mathf.Approximately(p.y, min) || Mathf.Approximately(p.y, min + 1))
            .ToList();
        // Black rows: rank 7 + 8
        var rank7 = allSquares.Where(p => Mathf.Approximately(p.y, min + 6)).ToList();
        var rank8 = allSquares.Where(p => Mathf.Approximately(p.y, min + 7)).ToList();
        // remove e8 so only the King can go there
        Vector3 kingHome = ChessUtils.CoordToWorld(new Vector2Int(4, 7), 0);
        rank8.RemoveAll(p =>
            Mathf.Approximately(p.x, kingHome.x) &&
            Mathf.Approximately(p.y, kingHome.y)
        );
        // —— WHITE ——  
        if (RandomizeWhitePieces)
        {
            var whiteList = WhitePieces.transform
                .Cast<Transform>()
                .Select(t => t.gameObject)
                .Where(go => !go.name.Contains("King"))
                .ToList();
            whiteList = whiteList
                .OrderBy(_ => Random.value)
                .Take(WhitePiecesCount)
                .ToList();
            // disable all non‐king whites
            foreach (Transform t in WhitePieces.transform.Cast<Transform>()
                      .Where(t => !t.name.Contains("King")))
                t.gameObject.SetActive(false);
            // place them on the bottom two ranks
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
        // Build the pool of squares
        var blackSquares = new List<Vector3>(rank7);
        blackSquares.AddRange(rank8);        
        // —— VALUE BASED BLACK SETUP ——
        if (RandomizeBlackByValue)
        {
            //  Build list of white (non-king) that are active
            var whiteActive = WhitePieces.transform
                .Cast<Transform>()
                .Select(t => t.gameObject)
                .Where(go => !go.name.Contains("King") && go.activeSelf)
                .ToList();
            //  Compute target material value
            int target = whiteActive.Sum(go => GetPieceValue(go));
            int lower = Mathf.Max(0, target - 4);
            int upper = target - 2;
            //  Candidate black pieces (non-king)
            var candidates = BlackPieces.transform
                .Cast<Transform>()
                .Select(t => t.gameObject)
                .Where(go => !go.name.Contains("King"))
                .ToList();
            //  Try random subsets until sum ∈ [lower,upper]
            List<GameObject> chosen = null;
            const int MAX_ATTEMPTS = 100;
            for (int i = 0; i < MAX_ATTEMPTS; i++)
            {
                var pool = candidates.OrderBy(_ => Random.value).ToList();
                int sum = 0;
                var temp = new List<GameObject>();
                foreach (var piece in pool)
                {
                    int v = GetPieceValue(piece);
                    if (sum + v <= upper)
                    {
                        temp.Add(piece);
                        sum += v;
                        if (sum >= lower) break;
                    }
                }
                if (sum >= lower && sum <= upper)
                {
                    chosen = temp;
                    break;
                }
            }
            //  Fallback if nothing found
            if (chosen == null)
                chosen = candidates.OrderBy(_ => Random.value).Take(1).ToList();
            //  Destroy unchosen
            foreach (var p in candidates.Except(chosen))
            {
                p.SetActive(false);
                Destroy(p);
            }            
            //  Place and activate chosen pieces
            foreach (var piece in chosen.OrderBy(_ => Random.value))
            {
                if (blackSquares.Count == 0) break;
                int idx = Random.Range(0, blackSquares.Count);
                var pos = blackSquares[idx];
                blackSquares.RemoveAt(idx);
                piece.transform.position = new Vector3(pos.x, pos.y, piece.transform.position.z);
                piece.SetActive(true);
            }
        }
        // —— COUNT BASED BLACK SETUP ——
        else if (RandomizeBlackPieces)
        {
            //  Get all non-king black pieces
            var allNonKingBlack = BlackPieces.transform
                .Cast<Transform>()
                .Select(t => t.gameObject)
                .Where(go => !go.name.Contains("King"))
                .ToList();
            //  Randomly select the subset to keep
            var blackList = allNonKingBlack
                .OrderBy(_ => Random.value)
                .Take(BlackPiecesCount)
                .ToList();
            //  Destroy the unselected pieces
            var toDestroy = allNonKingBlack.Except(blackList).ToList();
            foreach (var piece in toDestroy)
            {                
                Destroy(piece);
            }
            //  Place the selected pieces on random squares
            foreach (var piece in blackList.OrderBy(_ => Random.value))
            {
                if (blackSquares.Count == 0) break;
                int idx = Random.Range(0, blackSquares.Count);
                var pos = blackSquares[idx];
                blackSquares.RemoveAt(idx);
                piece.transform.position = new Vector3(pos.x, pos.y, piece.transform.position.z);
                piece.SetActive(true);
            }
        }
        // —— KINGS ——  
        var whiteKing = WhitePieces.transform.Find("White King");
    if (whiteKing != null)
    {
        whiteKing.gameObject.SetActive(true);
        whiteKing.position = ChessUtils.CoordToWorld(new Vector2Int(4, 0), whiteKing.position.z);
    }
    var blackKing = BlackPieces.transform.Find("Black King");
    if (blackKing != null)
    {
        blackKing.gameObject.SetActive(true);
        blackKing.position = kingHome;
    }
        // —— LOG MATERIAL VALUES ——  
        int whiteMaterial = WhitePieces.transform
            .Cast<Transform>()
            .Where(t => !t.name.Contains("King") && t.gameObject.activeSelf)
            .Sum(t => GetPieceValue(t.gameObject));
        int blackMaterial = BlackPieces.transform
            .Cast<Transform>()
            .Where(t => !t.name.Contains("King") && t.gameObject.activeSelf)
            .Sum(t => GetPieceValue(t.gameObject));
        Debug.Log($"[RandomSetup] White total = {whiteMaterial}, Black total = {blackMaterial}");
        // —— CLEANUP ——  
    DeselectPiece();
    SelectedPiece = null;
    StartingFEN = GenerateCurrentFEN();
    MoveHistory = "";
    WhiteTurn = true;
    }
    string GenerateCurrentFEN()
    {
        // 1) Build an empty 8×8 grid
        char?[,] grid = new char?[8, 8];

        // 2) Place every White piece
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            var pc = t.GetComponent<PieceController>();

            if (pc.IsInBush() && pc.tag == "White" && WhiteTurn == false && !t.name.Contains("King"))
            {
                // White piece hiding from Black's POV — skip unless it's a king
                continue;
            }            

            if (pc.IsShielded && WhiteTurn)
            {
                continue;
            }
            // compute file/rank 0..7
            int file = Mathf.RoundToInt(t.position.x - ChessUtils.MinCoord);
            int rank = Mathf.RoundToInt(t.position.y - ChessUtils.MinCoord);
            char code = GetFENCode(pc);
            if ("prnbqkPRNBQK".IndexOf(code) >= 0)
            {
                grid[rank, file] = code;
            }
            else
            {
                Debug.LogError($"Unrecognized piece “{pc.name}” → dropping from FEN");
                // leave grid[rank,file] null so it becomes an empty square
            }
        }

        // 3) Place every Black piece
        foreach (Transform t in BlackPieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            var pc = t.GetComponent<PieceController>();
            if (pc.IsShielded && WhiteTurn)
            {
                continue;
            }
            int file = Mathf.RoundToInt(t.position.x - ChessUtils.MinCoord);
            int rank = Mathf.RoundToInt(t.position.y - ChessUtils.MinCoord);
            char code = GetFENCode(pc);
            if ("prnbqkPRNBQK".IndexOf(code) >= 0)
            {
                grid[rank, file] = code;
            }
            else
            {
                Debug.LogError($"Unrecognized piece “{pc.name}” → dropping from FEN");
                // leave grid[rank,file] null so it becomes an empty square
            }
        }

        // 4) Build the FEN string
        var sb = new StringBuilder();
        for (int r = 7; r >= 0; r--)
        {
            int empty = 0;
            for (int f = 0; f < 8; f++)
            {
                if (grid[r, f] == null) { empty++; }
                else
                {
                    if (empty > 0) { sb.Append(empty); empty = 0; }
                    sb.Append(grid[r, f]);
                }
            }
            if (empty > 0) sb.Append(empty);
            if (r > 0) sb.Append('/');
        }

        // 5) Side to move + (no castling/en-passant in custom positions) + clocks
        sb.Append(WhiteTurn ? " w " : " b ");
        sb.Append("- - 0 1");

        return sb.ToString();
    }
    // Update is called once per frame
    void Update()
    {        
        if (UndoWhiteButton != null) UndoWhiteButton.interactable = WhiteTurn;
        // keep the inspector field in sync
        lastMoveCapturedInspector = LastMoveCaptured;
        if (!Input.GetMouseButtonDown(0)) return;        

        // Fire a 2D‐ray through the mouse
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit2D[] hits = Physics2D.GetRayIntersectionAll(ray);
        if (hits.Length == 0) return;
        // Sort by distance
        hits = hits.OrderBy(h => h.distance).ToArray();
        // Try to hit a piece first
        var pieceHit = hits.FirstOrDefault(h =>
            h.collider.GetComponentInParent<PieceController>() != null);
        if (pieceHit.collider != null)
        {
            var pc = pieceHit.collider.GetComponentInParent<PieceController>();
            HandlePieceClick(pc.gameObject);
            return;
        }
        // Otherwise try to hit a square
        var boxHit = hits.FirstOrDefault(h =>
            h.collider.GetComponentInParent<BoxController>() != null);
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
        if (attackChosenPawn != null || isAttackSelectingPawn)
        {
            // Phase 1: selecting the pawn
            if (attackChosenPawn == null && isAttackSelectingPawn)
            {
                var pc = clicked.GetComponent<PieceController>();
                if (pc != null && pc.tag == "White" && pc.name.Contains("P"))
                {
                    SelectedPiece = clicked;
                }
            }
            // Phase 2: selecting the enemy
            else if (attackChosenPawn != null)
            {
                var pc = clicked.GetComponent<PieceController>();
                if (pc != null && pc.tag == "Black")
                {
                    SelectedPiece = clicked;
                }
            }
            return;
        }
        if (isDefendSelectingPawn)
        {
            var pc = clicked.GetComponent<PieceController>();
            if (pc != null && pc.tag == "White" && pc.name.Contains("P"))
            {
                SelectedPiece = clicked;
            }
            return;
        }

        // nothing selected select
        if (SelectedPiece == null)
        {
            SelectPiece(clicked);
            return;
        }
        // same piece deselect
        if (clicked == SelectedPiece)
        {
            DeselectPiece();
            return;
        }
        // your own other piece switch
        if (clicked.tag == SelectedPiece.tag)
        {
            SelectPiece(clicked);
            return;
        }
        // enemy capture
        SelectedPiece.GetComponent<PieceController>()
                     .MovePiece(clicked.transform.position);
    }
    public void SelectPiece(GameObject piece)
    {
        bool blackPlayerTurn = !WhiteTurn && !BlackIsAI;

        if (isAttackSelectingPawn)
        {
            // Attack-pawn picking mode: don't show move highlights at all
            if (attackChosenPawn != null)
            {
                // We've already picked the attack pawn - ignore further selections
                return;
            }

            // Only allow selection of White pawns
            var pc = piece.GetComponent<PieceController>();
            if (pc != null && pc.tag == "White" && pc.name.Contains("P"))
            {
                DeselectPiece();
                SelectedPiece = piece;
            }
            return;
        }

        if ((piece.tag == "White" && WhiteTurn) ||
            (piece.tag == "Black" && blackPlayerTurn))
        {
            DeselectPiece();
            SelectedPiece = piece;
            var sr = piece.GetComponent<SpriteRenderer>();
            sr.color = Color.yellow;
            var p = piece.transform.position;
            piece.transform.position = new Vector3(p.x, p.y, -1);
            ShowMoveHighlights();
        }
    }
    public void DeselectPiece()
    {
        if (SelectedPiece == null) return;

        // If the piece being deselected is the chosen attack pawn, don't clear its highlight
        if (attackChosenPawn != null && SelectedPiece == attackChosenPawn.gameObject)
        {
            SelectedPiece = null;
            return;
        }

        var sr = SelectedPiece.GetComponent<SpriteRenderer>();
        var pc = SelectedPiece.GetComponent<PieceController>();

        // Don't reset color if this is the attackChosenPawn
        if (attackChosenPawn == null || SelectedPiece != attackChosenPawn.gameObject)
        {
            sr.color = pc.OriginalColor;
        }

        var p = SelectedPiece.transform.position;
        SelectedPiece.transform.position = new Vector3(p.x, p.y, 0);

        SelectedPiece = null;
        ClearMoveHighlights();
    }
    private void ShowMoveHighlights()
    {
        if (isAttackSelectingPawn) return;
        ClearMoveHighlights();
        var pc = SelectedPiece.GetComponent<PieceController>();
        foreach (Transform square in Board.transform)
        {
            Vector3 target = new Vector3(square.position.x, square.position.y, SelectedPiece.transform.position.z);
            GameObject encountered;
            if (pc.ValidateMovement(SelectedPiece.transform.position, target, out encountered))
            {
                // spawn your highlight slightly above the board
                var go = Instantiate(
                    MoveHighlightPrefab,
                    new Vector3(square.position.x, square.position.y, -0.5f),
                    Quaternion.identity
                );
                moveHighlights.Add(go);
            }
        }
    }
    private void ClearMoveHighlights()
    {
        foreach (var h in moveHighlights)
            Destroy(h);
        moveHighlights.Clear();
    }
    private void ClearAllWardKShields()
    {
        foreach (var pc in WhitePieces.GetComponentsInChildren<PieceController>())
            pc.IsShielded = false;
        foreach (var pc in BlackPieces.GetComponentsInChildren<PieceController>())
            pc.IsShielded = false;
    }
    public void EndTurn()
    {
        // Flip the active side
        WhiteTurn = !WhiteTurn;
        bool wasWhite = WhiteTurn;
        if (WhiteTurn)
        {
            // White's turn about to start → clear shields now
            ClearAllWardKShields();
            SnapshotBoard();
        }
        if (!WhiteTurn && LastWhiteMovedPiece != null && LastWhiteMovedPiece.name.Contains("BmKing"))
        {
            TryHdogPMove();
            LastWhiteMovedPiece = null;
        }

        var container = WhiteTurn ? WhitePieces.transform : BlackPieces.transform;
        Transform kingT = container
            .Cast<Transform>()
            .FirstOrDefault(t => t.name.Contains("King") && t.tag == (WhiteTurn ? "White" : "Black"));
        if (kingT == null)
        {
            Debug.LogError($"EndTurn: {(WhiteTurn ? "White" : "Black")} King not found!");
            return;
        }
        Transform enemyRoot = WhiteTurn ? BlackPieces.transform : WhitePieces.transform;
        //    Locate the first attacker (if any)
        Transform attacker = enemyRoot
            .Cast<Transform>()
            .FirstOrDefault(t =>
                t.GetComponent<PieceController>()
                 .ValidateMovement(t.position, kingT.position, out _, true));
        if (attacker != null)
            Debug.Log($"{(WhiteTurn ? "White" : "Black")} King is in check by: {attacker.name}");
        // If it’s Black’s turn, hand off to AI and skip stalemate logic
        if (!WhiteTurn)
        {
            if (BlackIsAI)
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
                StartCoroutine(DoAIMove());
            }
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
        hasUsedCommandThisTurn = false;
        UpdateCommandButtonsInteractable();
    }
    IEnumerator DoAIMove()
    {
        const int MAX_AI_RETRIES = 50;
        int aiRetries = 0;

        skipNextAICallToEndTurn = false;
        yield return new WaitUntil(() => !AnyPiecesMoving());

        string best, fromSq, toSq;
        Vector2Int[] coords;
        Transform fromT;
        PieceController pc;
        Vector3 target;

        // keep asking until we get a valid move or exhaust retries
        while (true)
        {
            // 1) rebuild exactly-synced FEN
            StartingFEN = GenerateCurrentFEN();

            // 2) ask Stockfish
            best = StockfishAI.GetBestMove("", StartingFEN);
            if (string.IsNullOrEmpty(best))
            {
                Debug.LogWarning("Stockfish failed to return a move");
                EndTurn();
                yield break;
            }
            if (best == "(none)")
            {
                Debug.Log("Black has no legal replies—game over.");
                Checkmate();
                yield break;
            }

            // 3) parse UCI
            coords = ChessUtils.UCIToCoords(best);
            fromSq = best.Substring(0, 2);
            toSq = best.Substring(2, 2);

            // 4) find the piece by UCI
            fromT = BlackPieces.transform
                .Cast<Transform>()
                .FirstOrDefault(t => ChessUtils.PosToUCI(t.position) == fromSq);

            if (fromT == null)
            {
                aiRetries++;
                Debug.LogWarning($"[DoAIMove] engine said “{fromSq}->{toSq}” but no Black piece on {fromSq}; retry #{aiRetries}");
                if (aiRetries >= MAX_AI_RETRIES)
                {
                    Debug.LogError($"[DoAIMove] Stockfish failed {aiRetries}× on FEN {StartingFEN}");
                    EndTurn();
                    yield break;
                }
                yield return null;
                continue;
            }

            // 5) validate movement rules
            pc = fromT.GetComponent<PieceController>();
            target = ChessUtils.CoordToWorld(coords[1], fromT.position.z);

            if (!pc.ValidateMovement(fromT.position, target, out _, true))
            {
                aiRetries++;
                Debug.LogWarning($"Engine returned illegal move {best}, retry #{aiRetries}; retrying…");
                if (aiRetries >= MAX_AI_RETRIES)
                {
                    Debug.LogError($"[DoAIMove] Stockfish invalid after {aiRetries} retries — FEN {StartingFEN}");
                    EndTurn();
                    yield break;
                }
                yield return null;
                continue;
            }

            // 6) finally, execute the move
            bool moved = pc.MovePiece(target);
            if (!moved)
            {
                // force it if ValidateMovement said it was okay (e.g. in-check override)
                GameObject dummy;
                if (pc.ValidateMovement(fromT.position, target, out dummy, true))
                    moved = true;
            }
            if (!moved)
            {
                Debug.LogError($"[DoAIMove] invalid AI move {fromSq}->{toSq} for {fromT.name} — FEN was: {StartingFEN}");
                EndTurn();
                yield break;
            }

            Debug.Log($"[AI Move] {fromT.name} from {fromSq} to {toSq}");
            break;
        }

        // 7) wait for the piece to finish moving
        while (pc.IsMoving())
            yield return null;

        // 8) end turn (unless a special-capture already did)
        if (!skipNextAICallToEndTurn)
            EndTurn();
    }
    private bool AnyPiecesMoving()
    {
        foreach (var pc in WhitePieces.GetComponentsInChildren<PieceController>())
            if (pc.IsMoving()) return true;
        foreach (var pc in BlackPieces.GetComponentsInChildren<PieceController>())
            if (pc.IsMoving()) return true;
        return false;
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
    bool IsWhiteSurvKing()
    {
        foreach (Transform piece in WhitePieces.transform)
        {
            if (piece.name.Contains("SurvKing") && piece.gameObject.activeSelf)
                return true;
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
        //   WhiteTurn == false  it’s Black’s turn → Black was mated 
        //   WhiteTurn == true   it’s White’s turn  → White was mated

        if (!WhiteTurn)
        {
            // White checkmated Black show Victory screen
            SceneManager.LoadScene("VictoryScene");
        }
        else
        {
            // Black checkmated White show You Lost / Retry screen
            SceneManager.LoadScene("GameOverScene");
        }
    }
    // Call at Start and after each White move finishes
    void SnapshotBoard()
    {
        var snap = new BoardSnapshot();
        foreach (Transform t in WhitePieces.transform)
            snap.whiteStates.Add(new PieceState
            {
                pc = t.GetComponent<PieceController>(),
                pos = t.position,
                active = t.gameObject.activeSelf
            });
        foreach (Transform t in BlackPieces.transform)
            snap.blackStates.Add(new PieceState
            {
                pc = t.GetComponent<PieceController>(),
                pos = t.position,
                active = t.gameObject.activeSelf
            });
        whiteHistory.Add(snap);
    }
    public void UndoLastWhiteTurn()
    {
        if (!WhiteTurn || whiteHistory.Count < 2) return;
        // drop the most recent (current) state
        whiteHistory.RemoveAt(whiteHistory.Count - 1);
        var snap = whiteHistory[^1];

            // restore White pieces (skip any that no longer exist)
            foreach (var ps in snap.whiteStates)
            {
                    if (ps.pc != null)               
                    {
                        ps.pc.transform.position = ps.pos;
                        ps.pc.gameObject.SetActive(ps.active);
                    }
            }
            // restore Black pieces
            foreach (var ps in snap.blackStates)
            {
                    if (ps.pc != null)
                    {
                            ps.pc.transform.position = ps.pos;
                            ps.pc.gameObject.SetActive(ps.active);
                    }
            }

        DeselectPiece();
        ClearMoveHighlights();
    }
    char GetFENCode(PieceController pc)
    {
        string name = pc.name.Trim();
        bool white = pc.tag == "White";
        if (pc.name.EndsWith("P")) return white ? 'P' : 'p';        
        if (pc.name.Contains("Pawn")) return white ? 'P' : 'p';

        if (pc.name.Contains("Knight")) return white ? 'N' : 'n';
        if (pc.name.EndsWith("K")) return white ? 'N' : 'n';
        if (pc.name.Contains("WardKnight")) return white ? 'N' : 'n';
        

        if (pc.name.Contains("Bishop")) return white ? 'B' : 'b';
        if (pc.name.EndsWith("B")) return white ? 'B' : 'b';

        if (pc.name.Contains("Rook")) return white ? 'R' : 'r';
        if (pc.name.EndsWith("R")) return white ? 'R' : 'r';

        if (pc.name.Contains("Queen")) return white ? 'Q' : 'q';
        if (pc.name.EndsWith("Q")) return white ? 'Q' : 'q';
        if (pc.name.Contains("Vizier")) return white ? 'Q' : 'q';

        if (pc.name.Contains("King")) return white ? 'K' : 'k';

        /*
        //kings==
        if (pc.name.Contains("CommandK")) return white ? "CK" : "ck";
        if (pc.name.Contains("SorcK")) return white ? "SK" : "sk";
        if (pc.name.Contains("SurvK")) return white ? "SUK" : "suk";
        if (pc.name.Contains("ArtiK")) return white ? "AK" : "ak";
        
        if (pc.name.Contains("NecroK")) return white ? "NK" : "nk";
        if (pc.name.Contains("GodK")) return white ? "GK" : "gk";
        if (pc.name.Contains("DuduK")) return white ? "DUK" : "duk";
        if (pc.name.Contains("BmKing")) return white ? "BMK" : "bmk";
        //pawns==
        if (pc.name.Contains("ArcherP")) return white ? "AP" : "ap";
        if (pc.name.Contains("SpearP")) return white ? "SP" : "sp";
        if (pc.name.Contains("GuardP")) return white ? "GP" : "gp";
        if (pc.name.Contains("ShieldWP")) return white ? "SHP" : "shp";
        if (pc.name.Contains("RoyalP")) return white ? "RP" : "rp";
        if (pc.name.Contains("ScavP")) return white ? "SCPV" : "scvp";
        if (pc.name.Contains("TestSubjP")) return white ? "TSP" : "tsp";
        if (pc.name.Contains("SlaveP")) return white ? "SLP" : "slp";
        if (pc.name.Contains("DevotP")) return white ? "DP" : "dp";
        
        if (pc.name.Contains("WolfP")) return white ? "WP" : "wp";
        if (pc.name.Contains("HdogP")) return white ? "HDP" : "hdp";

        //knights==
        if (pc.name.Contains("DkK")) return white ? "DKK" : "dkk";
        if (pc.name.Contains("TemplarK")) return white ? "TK" : "tk";
        if (pc.name.Contains("CentK")) return white ? "CENK" : "cenk";
        if (pc.name.Contains("WHorsenK")) return white ? "WHK" : "whk";

        //bishops==
        if (pc.name.Contains("ElepB")) return white ? "EB" : "eb";
        if (pc.name.Contains("MahoB")) return white ? "MB" : "mb";
        if (pc.name.Contains("EngiB")) return white ? "EB" : "eb";
        if (pc.name.Contains("FusiB")) return white ? "FB" : "fb";
        if (pc.name.Contains("FireMB")) return white ? "FMB" : "fmb";
        if (pc.name.Contains("FrostMB")) return white ? "FRB" : "frb";
        if (pc.name.Contains("ThundMB")) return white ? "TMB" : "tmb";
        if (pc.name.Contains("NecroB")) return white ? "NB" : "nb";
        if (pc.name.Contains("ArcbB")) return white ? "ARCB" : "arcb";
        if (pc.name.Contains("HunterB")) return white ? "HUB" : "hub";

        //rooks==
        if (pc.name.Contains("WallR")) return white ? "WR" : "wr";
        if (pc.name.Contains("WTowR")) return white ? "WTR" : "wtr";
        if (pc.name.Contains("CanonR")) return white ? "CR" : "cr";
        if (pc.name.Contains("SiegeTR")) return white ? "STR" : "str";
        if (pc.name.Contains("MageTR")) return white ? "MTR" : "mtr";
        if (pc.name.Contains("DgateR")) return white ? "DGR" : "dgr";
        if (pc.name.Contains("GraveR")) return white ? "GR" : "gr";
        if (pc.name.Contains("TempR")) return white ? "TER" : "ter";
        if (pc.name.Contains("CamoufR")) return white ? "CR" : "cr";
        if (pc.name.Contains("BearR")) return white ? "BR" : "br";
        if (pc.name.Contains("CageR")) return white ? "CAGR" : "cagr";

        //queens==
        
        if (pc.name.Contains("DemoQ")) return white ? "DQ" : "dq";
        if (pc.name.Contains("SaintesQ")) return white ? "SQ" : "sq";
        if (pc.name.Contains("HuntresQ")) return white ? "HQ" : "hq";
        if (pc.name.Contains("LionQ")) return white ? "LQ" : "lq";
        if (pc.name.Contains("VetQ")) return white ? "VETQ" : "vetq";*/
        throw new System.NotSupportedException($"No FEN mapping for “{pc.name}”");
    }
    int GetPieceValue(GameObject go)
    {
        if (go.name.Contains("Pawn")) return 1;
        if (go.name.Contains("Knight")) return 3;
        if (go.name.Contains("Bishop")) return 3;
        if (go.name.Contains("Rook")) return 5;
        if (go.name.Contains("Queen")) return 9;
        //kings
        if (go.name.Contains("CommandKing")) return 7;
        if (go.name.Contains("SorcKing")) return 7;
        if (go.name.Contains("SurvKing")) return 7;
        if (go.name.Contains("ArtiKing")) return 12;
        if (go.name.Contains("WarKing")) return 12;
        if (go.name.Contains("NecroKing")) return 12;
        if (go.name.Contains("GodKing")) return 12;
        if (go.name.Contains("DuduKing")) return 12;
        if (go.name.Contains("BmKing")) return 12;
        //pawns
        if (go.name.Contains("ArcherP")) return 2;
        if (go.name.Contains("SpearP")) return 3;
        if (go.name.Contains("GuardP")) return 2;
        if (go.name.Contains("ShieldWP")) return 3;
        if (go.name.Contains("RoyalP")) return 3;
        if (go.name.Contains("ScavP")) return 3;
        if (go.name.Contains("TestSubjP")) return 1;
        if (go.name.Contains("SlaveP")) return 1;
        if (go.name.Contains("DevotP")) return 1;
        if (go.name.Contains("AmbushP")) return 2;
        if (go.name.Contains("WolfP")) return 2;
        if (go.name.Contains("HdogP")) return 1;
        //knights
        if (go.name.Contains("CavalryK")) return 4;
        if (go.name.Contains("CptK")) return 4;
        if (go.name.Contains("WardKnight")) return 5;
        if (go.name.Contains("KGuardK")) return 5;
        if (go.name.Contains("KEmmisK")) return 5;
        if (go.name.Contains("DkK")) return 5;
        if (go.name.Contains("TemplarK")) return 5;
        if (go.name.Contains("CentK")) return 5;
        if (go.name.Contains("WHorsenK")) return 5;
        //bishops
        if (go.name.Contains("ElepB")) return 4;
        if (go.name.Contains("MahoB")) return 4;
        if (go.name.Contains("EngiB")) return 6;
        if (go.name.Contains("FusiB")) return 6;
        if (go.name.Contains("FireMB")) return 5;
        if (go.name.Contains("FrostMB")) return 5;
        if (go.name.Contains("ThundMB")) return 5;
        if (go.name.Contains("NecroB")) return 5;
        if (go.name.Contains("ArcbB")) return 5;
        if (go.name.Contains("HunterB")) return 5;
        //rooks
        if (go.name.Contains("WallR")) return 6;
        if (go.name.Contains("WTowR")) return 6;
        if (go.name.Contains("CanonR")) return 8;
        if (go.name.Contains("SiegeTR")) return 7;
        if (go.name.Contains("MageTR")) return 7;
        if (go.name.Contains("DgateR")) return 7;
        if (go.name.Contains("GraveR")) return 7;
        if (go.name.Contains("TempR")) return 7;
        if (go.name.Contains("CamoufR")) return 6;
        if (go.name.Contains("BearR")) return 7;
        if (go.name.Contains("CageR")) return 7;
        //queens
        if (go.name.Contains("Vizier")) return 10;
        if (go.name.Contains("DemoQ")) return 12;
        if (go.name.Contains("SaintesQ")) return 9;
        if (go.name.Contains("HuntresQ")) return 10;
        if (go.name.Contains("LionQ")) return 11;
        if (go.name.Contains("VetQ")) return 11;

        return 0;
    }
    void TryHdogPMove()
    {
        Debug.Log("[HdogP] Trying to trigger synergy...");
        // 1. Find White BmK
        Transform whiteKing = WhitePieces.transform
            .Cast<Transform>()
            .FirstOrDefault(t => t.name.Contains("BmKing") && t.gameObject.activeSelf);

        if (whiteKing == null)
        {
            // No BmK = no special move
            Debug.Log("[HdogP] No BmKing found on board!");
            return;
        }
        Debug.Log($"[HdogP] Found BmKing at {whiteKing.position}");

        // 2. Find all active HdogP
        var hdogs = WhitePieces.transform
            .Cast<Transform>()
            .Where(t => t.name.Contains("HdogP") && t.gameObject.activeSelf)
            .ToList();

        if (hdogs.Count == 0)
        {
            Debug.Log("[HdogP] No active HdogP pieces found!");
            return;
        }
        Debug.Log($"[HdogP] Found {hdogs.Count} HdogP pieces.");

        // 3. Get king's grid coords
        int kFile = Mathf.RoundToInt(whiteKing.position.x - ChessUtils.MinCoord);
        int kRank = Mathf.RoundToInt(whiteKing.position.y - ChessUtils.MinCoord);

        // 4. List of potential adjacent empty squares
        var potentialSquares = new List<Vector2Int>();
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = kFile + dx;
                int ny = kRank + dy;
                if (nx < 0 || nx > 7 || ny < 0 || ny > 7) continue;

                Vector3 world = ChessUtils.CoordToWorld(new Vector2Int(nx, ny), 0f);
                if (GetPieceOnPosition(world.x, world.y) == null)
                {
                    potentialSquares.Add(new Vector2Int(nx, ny));
                }
            }
        }

        if (potentialSquares.Count == 0)
        {
            Debug.Log("[HdogP] No empty adjacent squares next to BmKing!");
            return;
        }
        Debug.Log($"[HdogP] {potentialSquares.Count} empty squares available next to BmKing.");
        // 5. Randomly select one HdogP
        var chosenHdog = hdogs[Random.Range(0, hdogs.Count)];
        var chosenPC = chosenHdog.GetComponent<PieceController>();

        // 6. Shuffle the empty tiles
        var shuffledSquares = potentialSquares.OrderBy(_ => Random.value).ToList();

        foreach (var targetCoord in shuffledSquares)
        {
            Vector3 targetWorld = ChessUtils.CoordToWorld(targetCoord, chosenHdog.position.z);
            Debug.Log($"[HdogP] Trying move to {targetWorld}");

            // Validate ignoring check
            GameObject dummy;
            chosenPC.AllowSynergyMove = true;
            if (!chosenPC.ValidateMovement(chosenHdog.position, targetWorld, out dummy, excludeCheck: true))
            {
                Debug.Log("[HdogP] Movement not valid (even ignoring check).");
                chosenPC.AllowSynergyMove = false;
                continue;
            }
            chosenPC.AllowSynergyMove = false;
            Debug.Log("[HdogP] Simulating move to test king safety.");
            // Simulate move to test if both kings safe
            Vector3 oldPos = chosenHdog.position;
            chosenHdog.position = targetWorld;

            bool whiteKingInCheck = false;
            bool blackKingInCheck = false;

            // Test for both kings in check
            var whiteKingTransform = WhitePieces.transform
                .Cast<Transform>()
                .FirstOrDefault(t => t.name.Contains("King") && t.gameObject.activeSelf);
            if (whiteKingTransform != null)
            {
                var pc = whiteKingTransform.GetComponent<PieceController>();
                whiteKingInCheck = pc.IsInCheck(whiteKingTransform.position);
            }

            var blackKingTransform = BlackPieces.transform
                .Cast<Transform>()
                .FirstOrDefault(t => t.name.Contains("King") && t.gameObject.activeSelf);
            if (blackKingTransform != null)
            {
                var pc = blackKingTransform.GetComponent<PieceController>();
                blackKingInCheck = pc.IsInCheck(blackKingTransform.position);
            }

            // Undo move
            chosenHdog.position = oldPos;

            if (whiteKingInCheck || blackKingInCheck)
            {
                Debug.Log("[HdogP] Move rejected—would leave a king in check.");
                continue;
            }

            // Only proceed if both kings safe
            if (!whiteKingInCheck && !blackKingInCheck)
            {
                // Execute real move
                /*chosenPC.ForceInstantMove = true;
                chosenPC.MovePiece(targetWorld);
                chosenPC.ForceInstantMove = false;*/
                chosenPC.AllowSynergyMove = true;
                chosenPC.MovePiece(targetWorld);
                chosenPC.AllowSynergyMove = false;
                Debug.Log($"[BmKing Ability] {chosenHdog.name} moved to support its master.");
                return;
            }
        }
    }
    GameObject GetPieceOnPosition(float x, float y)
    {
        // Convert the input position to grid coordinates
        Vector2Int targetCoord = ChessUtils.WorldToCoord(new Vector3(x, y, 0));

        // Check White pieces
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            Vector2Int pieceCoord = ChessUtils.WorldToCoord(t.position);
            if (pieceCoord == targetCoord)
                return t.gameObject;
        }

        // Check Black pieces
        foreach (Transform t in BlackPieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            Vector2Int pieceCoord = ChessUtils.WorldToCoord(t.position);
            if (pieceCoord == targetCoord)
                return t.gameObject;
        }

        return null;
    }

}

/*
 * for the respawner on demonpieces
 * pseudocode inside your respawner
foreach(var dead in toBeRespawned)
{
    var pc = dead.GetComponent<PieceController>();
    if (pc != null && !pc.CanRespawn)
        continue;   // skip DevotP-slain DemonBlack
    // ... otherwise put it back on the board ...
}
*/