using System.Collections; // For coroutines and collections
using System.Collections.Generic; // For generic collections like List<T>
using System.Linq; // For LINQ query operations
using UnityEngine; // Core Unity functionality
using UnityEngine.SceneManagement; // For scene loading/management
using UnityEngine.UI; // For UI components
using System.Text; // For StringBuilder and text operations
using TMPro; // For TextMeshPro UI components
using static UnityEngine.GraphicsBuffer; // Static import for GraphicsBuffer
using System.Runtime.Serialization.Formatters;
using System.Net.NetworkInformation; // For serialization

// Main game controller class that manages the chess game
public class GameController : MonoBehaviour
{
    #region //REfS// - References and variables section
    //
    #region GAME SETTINGS - Core game configuration
    [Header("Game Settings")] // Inspector header for organization
    public GameObject Board; // Reference to the chess board GameObject
    public GameObject WhitePieces; // Container holding all white pieces
    public GameObject BlackPieces; // Container holding all black pieces
    public GameObject SelectedPiece; // Currently selected piece by player
    public OpeningSequenceController openingSequenceController; // Controls opening/victory sequences
    public GameMusicDirector musicDirector; // Reference to the music director
    public bool WhiteTurn = true; // Tracks whose turn it is (true = white, false = black)
    public bool IsInShopPhase = false; // Flag indicating if game is in shop phase        
    [Tooltip("List of Black piece prefabs used for BattleCount-based spawning")] // Inspector tooltip
    public List<GameObject> BlackPrefabs; // Prefabs for spawning black pieces
    public List<GameObject> WhitePiecePrefabs; // Prefabs for white pieces
    [Header("FX")]
    public GameObject LandFXPrefab;         
    [Tooltip("How long before auto-destroying spawned Land FX")]
    public float LandFXLifetime = 1.2f;
    [Tooltip("Z of the Land FX so it renders behind pieces (board is usually ~-0.5 for highlights)")]
    public float LandFXZ = -0.45f;
    [Tooltip("Offset from the piece/tile center to position the Land FX (XY only, in world units)")]
    public Vector2 LandFXOffset = Vector2.zero;
    [Header("Land FX Lead")]
    [Tooltip("Play Land FX when the moving piece is this close to its destination (world units)")]
    public float LandFXLeadDistance = 0.20f;   // tweak: 0.1–0.3 works well
    [Tooltip("Safety: don't trigger earlier than this after the move starts (sec)")]
    public float MinLeadDelay = 0.05f;         // avoids instant triggers on tiny hops
    [Header("AI FX")]
    public bool EnableAIFX = true;
    // internal pool
    private readonly Queue<GameObject> _landFxPool = new Queue<GameObject>();
    #endregion
    //
    #region AI
    public string StartingFEN { get; private set; } // Current board position in FEN notation
    [Header("Stockfish AI")] // Inspector header
    public StockfishClient StockfishAI; // Reference to Stockfish chess engine
    [Tooltip("If true, Black is controlled by Stockfish; if false, Black moves are manual")]
    public bool BlackIsAI = true; // Whether black side is controlled by AI
    string MoveHistory = ""; // History of moves in UCI notation
    #endregion
    //
    #region RANDOM SETUP - Random board generation settings
    [Header("Random Setup")] // Inspector header
    [Tooltip("If true, will randomly place pieces at Start")]
    public bool RandomizeWhitePieces = false; // Enable random white piece placement
    [Tooltip("If true, will place only a random subset of pieces")]
    public bool RandomizeBlackPieces = false; // Enable random black piece placement
    [Tooltip("If true, Black spawns based on BattleCount value using prefabs")]
    public bool UseBattleValueBlack = false; // Use battle count for black piece spawning
    [Tooltip("How many White pieces to place if RandomSubset is true")]
    public int WhitePiecesCount = 16; // Number of white pieces to place randomly
    [Tooltip("How many Black pieces to place if RandomSubset is true")]
    public int BlackPiecesCount = 16; // Number of black pieces to place randomly
    [Tooltip("If true, will place Black pieces to match White's total material value ±1")]
    public bool RandomizeBlackByValue = false; // Match black material value to white
    #endregion
    //
    #region idk - Miscellaneous variables
    public static bool LastMoveCaptured { get; set; } = false; // Static flag for last move capture
    #endregion
    //
    #region HELPERS - Helper variables and references
    [Header("(Read-only)")] // Inspector header info
    [Tooltip("Mirrors LastMoveCaptured at runtime")]
    [SerializeField] private bool lastMoveCapturedInspector; // Inspector mirror
    [Header("Move Highlight")] // Inspector header
    public GameObject MoveHighlightPrefab; // Prefab for highlighting valid moves
    private List<GameObject> moveHighlights = new List<GameObject>(); // List of active move highlight objects
    [Header("Leyline Highlight")]
    [SerializeField] private GameObject LeylineManaHighlightPrefab; // Optional dedicated highlight prefab for leyline mana rows
    [SerializeField] private float leylineManaHighlightZ = -0.5f;
    private readonly List<GameObject> leylineManaHighlights = new();
    public static bool skipNextAICallToEndTurn = false; // Flag to prevent double end turn calls
    public PieceController LastWhiteMovedPiece; // Reference to last moved white piece
    #endregion
    //
    #region UI - Shop   
    private List<BoardSnapshot> whiteHistory = new(); // History of board states for undo    
    [Header("shop")] // Inspector header for shop system
    [SerializeField] private TMP_Text coinText; // UI text displaying coins
    [SerializeField] private Transform shopPieceHolder; // Container for shop piece displays
    [SerializeField] private List<ShopPieceEntry> shopPiecePool; // Pool of available shop pieces
    [SerializeField] public GameObject shopAreaVisual; // Visual container for shop area
    [SerializeField] private GameObject shopSlotPrefab; // Prefab for shop slots

    [Header("Coin UI Colors")]
    [SerializeField] private Color normalCoinColor = Color.white;
    [SerializeField] private Color insufficientCoinColor = new Color(1f, 0.4f, 0.4f);
    [SerializeField] private Color gainCoinColor = new Color(0.5f, 1f, 0.5f);

    [SerializeField] private GameObject ShopPlacementHighlightPrefab; // optional; if null uses MoveHighlightPrefab
    [SerializeField] private float shopHighlightZ = -0.5f;

    [SerializeField] private ForfeitConfirmUI forfeitConfirmUI;

    public enum ShopMode { Store, Upgrade } // Enum for shop modes
    [SerializeField] private ShopMode currentShopMode = ShopMode.Store; // Current shop mode
    private bool _pendingUpgradeShopRestore = false; // true when loaded in Upgrade mode, waiting for pieces to spawn

    [Header("Shop Tabs")] // Inspector header
    [SerializeField] private UnityEngine.UI.Button shopTabButton; // Button for store tab
    [SerializeField] private UnityEngine.UI.Button upgradeTabButton; // Button for upgrade tab
    [SerializeField] private UnityEngine.UI.Button rerollButton;
    private bool _shopBusy = false;
    public bool IsShopBusy => _shopBusy;

    [Header("Upgrade Tooltip (custom)")] // Inspector header
    public UpgradeTooltipSimple UpgradeTooltipUI; // Custom tooltip for upgrades
    public UpgradeTooltipEntry[] UpgradeTooltipList; // Array of upgrade tooltip entries

    [Header("Upgrade Shop (Unified)")] // Inspector header
    [SerializeField] private List<UpgradePieceEntry> upgradePool = new(); // Normal upgrades with weights
    [SerializeField] private List<UpgradePieceEntry> forcedBattle4Pool = new(); // main class options for battle 4
    [SerializeField] private List<UpgradePieceEntry> forcedBattle9Pool = new(); // subclass options for battle 9
    // Cached shop slots
    private readonly System.Collections.Generic.List<GameObject> shopSlots = new(); // Cached shop slot objects

    [Header("Tooltip")] // Inspector header
    public TooltipUI TooltipUI; // General tooltip UI system
    public List<PieceTooltipInfo> TooltipInfoList; // List of piece tooltip information
    #endregion
    //
    #region BMKing
    [Header("BMKing")]
    public Button TrapOrderButton;     // "Set Traps" main button 
    public Button TrapRootButton;      // option shown always
    public Button TrapKillButton;      // option shown only if HunterBUP exists
    public Button TrapCancelButton;    // cancels trap mode (hides options)
    public Button CageOrderButton;
    public Button ReleaseDoggosButton;     // main button to start release mode
    public Button ReleaseCancelButton;     // cancels release mode and goes back to options
    public Button VetOrderButton;     // main button in first order menu (like Trap/Cage)
    public Button VetHealButton;      // shown inside Vet options
    public Button VetCancelButton;    // shown inside Vet options
    public TMP_Text VetUsesText;
    private int remainingVetHeals = 0;
    private int maxVetHeals = 0;
    private bool isVetMenuOpen = false;
    public TMP_Text AnimalsInCageText;     // "Animals: current/max"
    public GameObject HdogPawnPrefab;      
    private bool isReleaseMode = false;
    private int remainingReleaseUses = 0;
    private int maxReleaseUses = 0;
    private int placementsLeftThisActivation = 0; // 1 if only CageR present; 2 if any CageRUP present
    public TMP_Text TrapUsesText;
    public GameObject RootTrapPrefab;      // small tile marker prefab
    public GameObject KillTrapPrefab;
    public GameObject DeathrattleMarkerPrefab; // X marker shown on deathrattle-tagged pieces
    [SerializeField] private float deathrattleMarkerOffsetY = 0.3f;
    private readonly HashSet<int> deathrattlePieceIds = new HashSet<int>();
    private int remainingTrapUses = 0;
    private int maxTrapUses = 0;
    private bool isTrapPlacementMode = false;
    private enum TrapType { Root, Kill }
    private TrapType _selectedTrapType;
    private readonly List<GameObject> activeRootTraps = new();
    private readonly List<GameObject> activeKillTraps = new();
    // ── Trap placement preview ("ghost") ──
    private GameObject trapGhost;
    [SerializeField] private float trapGhostAlpha = 0.45f;  // transparency
    [SerializeField] private float trapGhostZ = -0.49f;     // render slightly above board
    #endregion
    //
    #region COMMAND KING - CommandKing ability state
    [Header("CommandKing")] // Inspector header for CommandKing UI
    public int CommandPoints = 3; // Available command points for CommandKing abilities
    private int maxCommandPoints = 3; // Max command points this turn (base 3 + vizier bonuses)
    public Button OrderButton; // Button to show command options
    public Button AttackButton; // Button for attack command
    public Button DefendButton; // Button for defend command
    public Button CancelButton; // Button to cancel command mode
    private bool hasUsedCommandThisTurn = false; // Flag if command was used this turn
    private bool isCancellingCommandMode = false; // Flag for cancelling command mode
    public PieceController attackChosenPawn = null; // Pawn selected for attack command
    private List<GameObject> attackHighlights = new List<GameObject>(); // Highlights for attack targets
    private bool isAttackSelectingPawn = false; // Flag for attack pawn selection phase
    public TMP_Text CommandPointsText; // UI text displaying command points
    private bool isAttackPointReserved = false; // Flag if attack point is reserved
    private bool isDefendSelectingPawn = false; // Flag for defend pawn selection phase
    public PieceController defendChosenPawn = null; // Pawn selected for defend command
    private bool isDefendPointReserved = false; // Flag if defend point is reserved
    private List<GameObject> defendHighlights = new List<GameObject>(); // Highlights for defend positions

    #endregion
    //
    #region ILLU PAWN - illuP decoy state
    [Header("illuP")]
    public GameObject IlluDecoyPrefab;   // base decoy prefab (not player-selectable)
    public GameObject IlluDecoyUPPrefab; // UP decoy prefab (player-selectable, moves +1 horizontal)
    #endregion
    //
    #region SORC KING - SorcKing mana state
    [Header("SorcKing")]
    public int Mana = 0;                          // Current mana (battle-level resource)
    private int maxMana = 3;                      // Max mana pool (3 + archmQ bonuses)
    private int spellsUsedThisTurn = 0;           // Resets each turn
    private int maxSpellsPerTurn = 1;             // 1 base, 2 for UPSorcKing
    public Button SorcSpellButton;                // Opens spell hub
    public Button SorcCancelButton;               // Cancels spell hub (back to SorcSpellButton)
    public Button FireSpellButton;                // Cast fire spell (requires FireMB alive)
    public Button FrostSpellButton;               // Cast frost spell (requires FrostMB alive)
    public Button ThundSpellButton;               // Cast thunder spell (requires ThundMB alive)
    public Button PortalButton;                   // Cast portal spell (always available if mana > 0)
    public TMP_Text ManaText;                     // UI text displaying mana
    public GameObject PortalPrefab;               // Visual prefab for portal marker
    private bool isSorcSpellMenuOpen = false;     // Flag for spell hub open state
    private bool isSorcTargeting = false;         // Flag while waiting for spell target click
    private List<GameObject> spellHighlights = new List<GameObject>(); // Reusable highlight list
    private GameObject _portalA;
    private GameObject _portalB;
    private Vector2Int _portalACoord;
    private Vector2Int _portalBCoord;
    #endregion
    //
    #region Surv KING - SurvKing hiding bush state
    [Header("Surv")] // Inspector header for SurvKing UI
    public bool isHidingSpotMode = false; // Flag for hiding spot placement mode
    private int remainingBushUses = 3; // Remaining uses for SurvKing hiding bushes
    private int maxBushUses = 0;
    public TMP_Text BushUsesText; // UI text showing remaining bush uses
    public GameObject HidingBushPrefab; // Prefab for hiding bush objects
    public Button SetHidingSpotButton; // Button to enter hiding spot mode
    public Button CancelHidingButton; // Button to cancel hiding spot placement
    private List<GameObject> activeBushes = new(); // List of placed hiding bushes
    #endregion
    //
    #region UI POPUPS - Popup system for messages
    [Header("UI Popups")] // Inspector header
    [SerializeField] private GameObject popupPanel; // Panel for popup messages
    [SerializeField] private TMPro.TextMeshProUGUI popupText; // Text component for popup
    private int kingMoveAttemptCount = 0; // Counter for king move attempts (for popup messages)
    [SerializeField] private GameObject popupPanel2;
    [SerializeField] private TMPro.TextMeshProUGUI popupText2;

    #endregion
    //
    #region SFX - Sound effects references
    [Header("Piece Click SFX")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip[] sfxSelectFriendlyClips; // size 5
    [SerializeField] private AudioClip[] sfxMoveToEmptyClips;    // size 5
    [SerializeField] private AudioClip[] sfxCaptureEnemyClips;   // size 5
    [SerializeField] private AudioClip[] sfxAIMoveClips;     // 5 clips
    [SerializeField] private AudioClip[] sfxAICaptureClips;  // 5 clips
    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 1f;
    private float _lastSfxTime;
    [SerializeField] private float sfxMinInterval = 0.03f;
    [Header("Shop SFX")]
    [SerializeField] private AudioClip[] sfxShopBuySellClips; // size 5
    [SerializeField] private AudioClip sfxShopUpgrade;
    [SerializeField] private AudioClip sfxShopPieceGenerated; 
    public void PlayShopPieceGeneratedSfx() => PlaySfx(sfxShopPieceGenerated);
    public void PlayShopBuySellSfx() => PlaySfx(PickRandom(sfxShopBuySellClips));
    public void PlayShopUpgradeSfx() => PlaySfx(sfxShopUpgrade);
    [SerializeField] private AudioClip[] sfxShopModeSelectClips; // size 5

    #endregion
    //
    #region ANIMATION - Animation references
    [Header("Animation")]
    public Animator checkmateAnimator;              
    public string checkmateStateName = "CheckmateAnim";
    bool isHandlingCheckmate = false;
    public GameObject Banner;
    public GameObject StaleMate;
    public GameObject WinBanner;
    #endregion
    //
    #endregion
    ///////////////
    #region //NO IDEA// - Data structures for game state
    // Struct to store piece state for undo/history functionality
    private struct PieceState
    {
        public PieceController pc; // Reference to piece controller
        public Vector3 pos; // Position of the piece
        public bool active; // Whether piece is active/alive
    }
    // Class to store complete board snapshot for undo/history
    private class BoardSnapshot
    {
        public List<PieceState> whiteStates = new(); // States of all white pieces
        public List<PieceState> blackStates = new(); // States of all black pieces
    }
    #endregion
    ///////////////
    #region //UI//
    public void ShowThirdRankUnlockedPopup()
    {
        if (popupPanel2 != null && popupText2 != null)
        {
            CancelInvoke(nameof(HideThirdRankUnlockedPopup));
            popupText2.text = "placement on 3rd rank unlocked!!";
            popupPanel2.SetActive(true);
            StartCoroutine(ShakePopup(popupPanel2.transform, 0.3f, 0.3f));
            Invoke(nameof(HideThirdRankUnlockedPopup), 5);
        }
    }
    private void HideThirdRankUnlockedPopup()
    {
        if (popupPanel2 != null)
            popupPanel2.SetActive(false);
    }
    public void ShowPopup()
    {
        if (popupPanel != null && popupText != null)
        {
            CancelInvoke(nameof(HidePopup));
            string message;
            if (kingMoveAttemptCount == 0)
                message = "why are you trying to sell the king?";
            else if (kingMoveAttemptCount == 1)
                message = "trying to break the game?";
            else if (kingMoveAttemptCount == 2)
                message = "nice try bozo";
            else if (kingMoveAttemptCount == 3)
                message = "you can stop now";
            else if (kingMoveAttemptCount == 4)
                message = "im out of ideas";
            else if (kingMoveAttemptCount == 5)
                message = ".......";
            else if (kingMoveAttemptCount == 6)
                message = ".......";
            else
                message = "fk you";

            kingMoveAttemptCount++;
            popupText.text = message;
            popupPanel.SetActive(true);
            StartCoroutine(ShakePopup(popupPanel.transform, 0.3f, 0.3f));

            Invoke(nameof(HidePopup), 5); // hide after seconds
        }
    }
    private IEnumerator ShakePopup(Transform target, float duration, float magnitude)
    {
        Vector3 originalPos = target.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            target.localPosition = originalPos + new Vector3(x, y, 0);
            elapsed += Time.deltaTime;
            yield return null;
        }

        target.localPosition = originalPos;
    }
    private void HidePopup()
    {
        if (popupPanel != null)
            popupPanel.SetActive(false);
    }
    [Header("Turn Counter UI")]
    [SerializeField] private GameObject turnCounterRoot;             // panel or text holder
    [SerializeField] private TMP_Text turnCounterText;               // "Turn 3" label
    private int turnCounter = 1;
    private void UpdateTurnCounterUI()
    {
        bool show = ShouldShowTurnCounter();

        if (turnCounterText)
        {
            turnCounterText.gameObject.SetActive(show);
            if (show)
                turnCounterText.text = $"Turn {turnCounter}";
        }
    }
    public void ResetTurnCounter(int startAt = 1)
    {
        turnCounter = startAt;
        UpdateTurnCounterUI();
    }
    private bool ShouldShowTurnCounter()
    {
        if (IsDurableBattleActive()) return false;
        return ProgressTracker.BattleCount == 4 ||
            ProgressTracker.BattleCount == 9 ||
            ProgressTracker.BattleCount == 14 ||
            ProgressTracker.BattleCount == 19;
    }
    #endregion
    ///////////////
    #region //HELPERS//
    public void SyncEngineNow()
    {
        if (StockfishAI == null) return;

        // Preview what the engine *would* choose based on the active pieces
        string preview = StockfishAI.ComputeVariantForBoard(this) ?? "(none)";

        string fen = GenerateCurrentFEN();
        StockfishAI.ApplyVariantForBoard(this, fenToSync: fen, moveHistory: null);

        DLog.EditorAndDev($"[SyncEngineNow] variantPreview={preview} -> engineNow={StockfishAI.CurrentVariant} | turn={(WhiteTurn ? "w" : "b")} | FEN={fen}");
    }
    private bool IsPawn(PieceController pc)
    {
        if (pc == null) return false;
        var pieceType = pc.GetComponent<PieceType>();
        return pieceType != null && pieceType.TypeName == "Pawn";
    }
    public bool IsTileOccupiedByWhite(Vector2Int coord, GameObject ignore)
    {
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf || t.gameObject == ignore) continue;

            Vector2Int other = ChessUtils.WorldToCoord(t.position);
            if (other == coord) return true;
        }
        return false;
    }
    private bool DoesPawnThreatenEnemyKing(PieceController pawn, PieceController enemyKing, Vector3 targetPosition)
    {
        if (pawn == null || enemyKing == null) return false;

        return pawn.ValidateMovement(targetPosition, enemyKing.transform.position, out _, true);
    }
    // Destroy all defend highlights
    private void ClearDefendHighlights()
    {
        foreach (var h in defendHighlights)
            Destroy(h);
        defendHighlights.Clear();
    }
    // Check if two positions are adjacent
    bool IsAdjacent(Vector3 a, Vector3 b)
    {
        return Mathf.Abs(a.x - b.x) <= 1 && Mathf.Abs(a.y - b.y) <= 1;
    }
    // Simulate removing pawn and check if king is left in check
    bool LeavesKingInCheckAfterRemove(PieceController pawn)
    {
        Vector3 oldPos = pawn.transform.position;
        pawn.gameObject.SetActive(false);

        bool result = false;
        var whiteKing = WhitePieces.GetComponentsInChildren<PieceController>()
                        .FirstOrDefault(p => p.name.Contains("King"));
        var blackKing = BlackPieces.GetComponentsInChildren<PieceController>()
                        .FirstOrDefault(p => p.name.Contains("King"));
        if (whiteKing != null && whiteKing.IsInCheck(whiteKing.transform.position)) result = true;
        if (blackKing != null && blackKing.IsInCheck(blackKing.transform.position)) result = true;

        pawn.gameObject.SetActive(true);
        pawn.transform.position = oldPos;

        return result;
    }
    private void ClearAllWardKShields()
    {
        foreach (var pc in WhitePieces.GetComponentsInChildren<PieceController>())
        {
            pc.IsShielded = false;

            if (pc.activeShieldFx != null)
            {
                Destroy(pc.activeShieldFx);
                pc.activeShieldFx = null;
            }
        }
        foreach (var pc in BlackPieces.GetComponentsInChildren<PieceController>())
        {
            pc.IsShielded = false;

            if (pc.activeShieldFx != null)
            {
                Destroy(pc.activeShieldFx);
                pc.activeShieldFx = null;
            }
        }
    }
    // Check if any pieces are currently moving
    private bool AnyPiecesMoving()
    {
        foreach (var pc in WhitePieces.GetComponentsInChildren<PieceController>())
            if (pc.IsMoving()) return true;
        foreach (var pc in BlackPieces.GetComponentsInChildren<PieceController>())
            if (pc.IsMoving()) return true;
        return false;
    }
    // Add move to history
    public void AppendToHistory(string uciMove)
    {
        MoveHistory += uciMove + " ";
    }
    Transform FindKingForSide(string sideTag)
    {
        var root = sideTag == "White" ? WhitePieces : BlackPieces;
        if (root == null) return null;

        foreach (Transform t in root.transform)
            if (t != null && t.tag == sideTag && t.name.Contains("King"))
                return t;

        return null;
    }
    // Show move highlights for selected piece
    private void ShowMoveHighlights()
    {
        if (IsInShopPhase) return;
        if (isAttackSelectingPawn) return;
        if (SelectedPiece == null) return;

        ClearMoveHighlights();

        var pc = SelectedPiece.GetComponent<PieceController>();
        var sideTag = pc.tag;

        // Are we in check? Only if our King actually exists.
        bool mustResolveCheck = false;
        var ourKing = FindKingForSide(sideTag);
        if (ourKing != null)
        {
            var kpc = ourKing.GetComponent<PieceController>();
            if (kpc != null)
                mustResolveCheck = kpc.IsInCheck(ourKing.position);
        }

        Vector3 from = SelectedPiece.transform.position;

        foreach (Transform square in Board.transform)
        {
            Vector3 target = new Vector3(square.position.x, square.position.y, from.z);
            if (!square.CompareTag("Board")) continue;
            // First: is the move shape/rules-valid?
            if (!pc.ValidateMovement(from, target, out _)) continue;

            // If we're currently in check, only show moves that actually resolve it.
            if (mustResolveCheck && pc.IsInCheck(target)) continue;

            var go = Instantiate(
                MoveHighlightPrefab,
                new Vector3(square.position.x, square.position.y, -0.5f),
                Quaternion.identity);
            moveHighlights.Add(go);
        }
    }
    // Check if a piece has any valid moves
    bool HasValidMoves(GameObject piece)
    {
        if (IsPieceRooted(piece)) return false;
        //GameObject encounteredEnemy;
        var pc = piece.GetComponent<PieceController>();
        bool mustResolveCheck = IsKingInCheckFor(pc.tag);

        foreach (Transform square in Board.transform)
        {
            Vector3 from   = piece.transform.position;
            Vector3 target = new Vector3(square.position.x, square.position.y, from.z);

            if (pc.ValidateMovement(from, target, out _))
                {
                    // If we are currently in check, only a move that leaves us NOT in check counts.
                    if (!mustResolveCheck || !pc.IsInCheck(target))
                        return true;
                }
        }
        return false;
    }
    bool IsPieceRooted(GameObject go)
    {
        var pc = go ? go.GetComponent<PieceController>() : null;
        return pc != null && pc.IsRooted;
    }
    private bool IsKingInCheckFor(string teamTag)
    {
        var container = teamTag == "White" ? WhitePieces : BlackPieces;
        var king = container.GetComponentsInChildren<PieceController>()
                            .FirstOrDefault(p => p.name.Contains("King") && p.tag == teamTag);
        if (king == null) return false;
        // Ask the king-piece if, at its current square, the side is in check
        return king.IsInCheck(king.transform.position);
    }
    // Check if only black king remains
    bool IsBlackOnlyKingRemaining()
    {
        foreach (Transform piece in BlackPieces.transform)
        {
            if (piece.name.Contains("King")) continue;
            if (piece.gameObject.activeSelf)
                return false;
        }
        return true;
    }
    // Check if only white king remains
    bool IsWhiteOnlyKingRemaining()
    {
        foreach (Transform piece in WhitePieces.transform)
        {
            if (piece.name.Contains("King")) continue;
            if (piece.gameObject.activeSelf)
                return false;
        }
        return true;
    }
    struct DogCandidate
    {
        public Transform dog;
        public bool isUp;
        public List<Vector2Int> legalTargets; // targets adjacent to the anchor (BmKing or moved dog)
    }
    bool InBounds(Vector2Int c) => c.x >= 0 && c.x <= 7 && c.y >= 0 && c.y <= 7;
    List<Vector2Int> GetEmptyAdjacents(Vector2Int center, Vector2Int? treatAsEmpty = null, Vector2Int? treatAsOccupied = null)
    {
        var list = new List<Vector2Int>();
        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
            if (dx == 0 && dy == 0) continue;
            var c = new Vector2Int(center.x + dx, center.y + dy);
            if (!InBounds(c)) continue;
            // Virtual overrides for "same-frame" multi-move logic
            if (treatAsOccupied.HasValue && c == treatAsOccupied.Value)
                continue;
            if (treatAsEmpty.HasValue && c == treatAsEmpty.Value)
            {
                list.Add(c);
                continue;
            }
            // occupancy check (ignore z)
            Vector3 w = ChessUtils.CoordToWorld(c, 0f);
            if (GetPieceOnPosition(w.x, w.y) == null)
                list.Add(c);
        }
        return list;
    }
    bool WouldEitherKingBeInCheckAfterMove(Transform mover, Vector3 targetWorld)
    {
        Vector3 oldPos = mover.position;
        mover.position = targetWorld;
        bool whiteKingInCheck = false;
        bool blackKingInCheck = false;
        var whiteKingTransform = WhitePieces.transform
            .Cast<Transform>()
            .FirstOrDefault(t => t.name.Contains("King") && t.gameObject.activeSelf);
        if (whiteKingTransform != null)
        {
            var pc = whiteKingTransform.GetComponent<PieceController>();
            if (pc != null) whiteKingInCheck = pc.IsInCheck(whiteKingTransform.position);
        }
        var blackKingTransform = BlackPieces.transform
            .Cast<Transform>()
            .FirstOrDefault(t => t.name.Contains("King") && t.gameObject.activeSelf);
        if (blackKingTransform != null)
        {
            var pc = blackKingTransform.GetComponent<PieceController>();
            if (pc != null) blackKingInCheck = pc.IsInCheck(blackKingTransform.position);
        }
        mover.position = oldPos;
        return whiteKingInCheck || blackKingInCheck;
    }
    List<Vector2Int> GetLegalSynergyTargets(
    Transform mover,
    Vector2Int anchorCoord,
    Vector2Int? treatAsEmpty = null,
    Vector2Int? treatAsOccupied = null
    )
    {
        var legal = new List<Vector2Int>();
        if (mover == null) return legal;
        if (!mover.gameObject.activeSelf) return legal;
        if (IsPieceRooted(mover.gameObject)) return legal;

        var pc = mover.GetComponent<PieceController>();
        if (pc == null) return legal;

        var empties = GetEmptyAdjacents(anchorCoord, treatAsEmpty, treatAsOccupied);

        foreach (var c in empties)
        {
            Vector3 targetWorld = ChessUtils.CoordToWorld(c, mover.position.z);

            pc.AllowSynergyMove = true;
            bool ok = pc.ValidateMovement(mover.position, targetWorld, out _, excludeCheck: true);
            pc.AllowSynergyMove = false;
            if (!ok) continue;

            if (WouldEitherKingBeInCheckAfterMove(mover, targetWorld)) continue;

            legal.Add(c);
        }

        return legal;
    }
    bool TryDoSynergyMove(Transform mover, Vector2Int targetCoord)
    {
        if (mover == null) return false;
        var pc = mover.GetComponent<PieceController>();
        if (pc == null) return false;
        Vector3 targetWorld = ChessUtils.CoordToWorld(targetCoord, mover.position.z);
        pc.AllowSynergyMove = true;
        pc.MovePiece(targetWorld);
        pc.AllowSynergyMove = false;
        return true;
    }
    bool TryMoveRandomUpHdogAdjacentTo(
    Vector2Int anchorCoord,
    Transform excludeUpDog,
    Vector2Int? treatAsEmpty = null,
    Vector2Int? treatAsOccupied = null
    )
    {
        var upDogs = WhitePieces.transform
            .Cast<Transform>()
            .Where(t => t.gameObject.activeSelf && t.name.Contains("UPHdogP"))
            .Where(t => excludeUpDog == null || t != excludeUpDog)
            .ToList();

        if (upDogs.Count == 0) return false;

        var candidates = new List<DogCandidate>();
        foreach (var up in upDogs)
        {
            var legal = GetLegalSynergyTargets(up, anchorCoord, treatAsEmpty, treatAsOccupied);
            if (legal.Count > 0)
            {
                candidates.Add(new DogCandidate
                {
                    dog = up,
                    isUp = true,
                    legalTargets = legal
                });
            }
        }

        if (candidates.Count == 0) return false;

        var chosen = candidates[Random.Range(0, candidates.Count)];
        var target = chosen.legalTargets[Random.Range(0, chosen.legalTargets.Count)];

        TryDoSynergyMove(chosen.dog, target);
        DLog.EditorAndDev($"[UPHdogP] {chosen.dog.name} chased next to anchorCoord {anchorCoord}.");
        return true;
    }
    void TryHdogPMove()
    {
        DLog.EditorAndDev("[HdogP] Trying to trigger synergy.");
        // 1) Find White BmKing
        Transform bmKing = WhitePieces.transform
            .Cast<Transform>()
            .FirstOrDefault(t => t.gameObject.activeSelf && t.name.Contains("BmKing"));
        if (bmKing == null)
        {
            DLog.EditorAndDev("[HdogP] No BmKing found on board!");
            return;
        }
        // 2) Gather ALL dogs: HdogP + UPHdogP
        var allDogs = WhitePieces.transform
        .Cast<Transform>()
        .Where(t => t.gameObject.activeSelf)
        .Where(t =>
            (t.name.Contains("UPHdogP")) || (t.name.Contains("HdogP") && !t.name.Contains("UPHdogP"))
        )
        .ToList();
        if (allDogs.Count == 0)
        {
            DLog.EditorAndDev("[HdogP] No active HdogP/UPHdogP pieces found!");
            return;
        }
        // 3) Build candidates = dogs that can ACTUALLY move to an empty square adjacent to BmKing
        var candidates = new List<DogCandidate>();
        Vector2Int bmKingCoord = ChessUtils.WorldToCoord(bmKing.position);
        foreach (var dog in allDogs)
        {
            bool isUp = dog.name.Contains("UPHdogP");
            var legal = GetLegalSynergyTargets(dog, bmKingCoord);
            if (legal.Count > 0)
            {
                candidates.Add(new DogCandidate
                {
                    dog = dog,
                    isUp = isUp,
                    legalTargets = legal
                });
            }
        }
        if (candidates.Count == 0)
        {
            DLog.EditorAndDev("[HdogP] No dog has a legal move adjacent to BmKing.");
            return;
        }
        // 4) Choose 1 of the available dogs at random and move it next to BmKing
        var first = candidates[Random.Range(0, candidates.Count)];
        var firstTarget = first.legalTargets[Random.Range(0, first.legalTargets.Count)];
        var firstOldCoord = ChessUtils.WorldToCoord(first.dog.position);
        TryDoSynergyMove(first.dog, firstTarget);
        DLog.EditorAndDev($"[BmKing Ability] {first.dog.name} moved to support its master.");
        // 5) Follow-up rule:
        //    - If first mover was HdogP: move ONE random UPHdog adjacent to the moved HdogP
        //    - If first mover was UPHdogP: move the OTHER UPHdog adjacent to the moved UPHdogP
        if (first.isUp)
        {
            // second UPHdog chases the square the first UPHdog LANDED on
            TryMoveRandomUpHdogAdjacentTo(
                anchorCoord: firstTarget,
                excludeUpDog: first.dog,
                treatAsEmpty: firstOldCoord,
                treatAsOccupied: firstTarget
            );
        }
        else
        {
            // a UPHdog chases the square the Hdog LANDED on
            TryMoveRandomUpHdogAdjacentTo(
                anchorCoord: firstTarget,
                excludeUpDog: null,
                treatAsEmpty: firstOldCoord,
                treatAsOccupied: firstTarget
            );
        }
    }
    // Get piece at given board position
    GameObject GetPieceOnPosition(float x, float y)
    {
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
    // Save current board state for undo/history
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
    const float BoardMin = -3.5f;
    const float BoardMax = 3.5f;
    bool IsWhiteJesterKing()
    {
        foreach (Transform piece in WhitePieces.transform)
        {
            if (!piece.gameObject.activeSelf) continue;

            string n = CleanName(piece.name);
            if (n == "JesterKing" || n == "UPJesterKing") // adapt names if needed
                return true;
        }
        return false;
    }
    bool IsWithinBoardBounds(Vector3 worldPos)
    {
        return worldPos.x >= BoardMin && worldPos.x <= BoardMax
            && worldPos.y >= BoardMin && worldPos.y <= BoardMax;
    }
    public bool UsedAnyCommandAction { get; private set; } = false;
    public int BlackMovesMade { get; private set; } = 0;
    private int initialWhiteAlive = -1;
    private int whiteQueenPromotions = 0;
    private int whiteBushesPlaced = 0;
    private int whiteDogsReleased = 0;
    private void ResetMoveCounters() //CALLED ON EXIT SHOP METHOD IN SHOP REGION
    {
        BlackMovesMade = 0;
        initialWhiteAlive = CountActivePieces(WhitePieces.transform);
        UsedAnyCommandAction = false;
        whiteQueenPromotions = 0;
        whiteBushesPlaced = 0;
        whiteDogsReleased = 0;
    }
    private int CountActivePieces(Transform root)
    {
        int c = 0;
        foreach (Transform t in root)
            if (t.gameObject.activeSelf) c++;
        return c;
    }
    private int CountActiveTypePieces(Transform root, string typeName)
    {
        int c = 0;
        foreach (Transform t in root)
        {
            if (!t.gameObject.activeSelf) continue;

            // Prefer the PieceType component if present
            var pt = t.GetComponent<PieceType>();
            if (pt != null)
            {
                if (string.Equals(pt.TypeName, typeName, System.StringComparison.OrdinalIgnoreCase))
                    c++;
                continue;
            }

            // Fallback to name check
            string n = CleanName(t.name);
            if (n.IndexOf(typeName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                c++;
        }
        return c;
    }
    private bool HasActiveWhitePieceByKeywords(params string[] keywords)
    {
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;

            string n = CleanName(t.name);
            if (string.IsNullOrEmpty(n)) continue;

            string lower = n.ToLowerInvariant();
            if (lower.EndsWith("up")) lower = lower.Substring(2); // treat "UPX" same as "X"

            bool allMatch = true;
            for (int i = 0; i < keywords.Length; i++)
            {
                if (!lower.Contains(keywords[i].ToLowerInvariant()))
                {
                    allMatch = false;
                    break;
                }
            }
            if (allMatch) return true;
        }
        return false;
    }
    public void RegisterPromotion(string newTypeName, bool isWhite)
    {
        if (!isWhite) return;

        // Be tolerant about casing/source (PieceType.TypeName or cleaned name)
        if (!string.IsNullOrEmpty(newTypeName) &&
            newTypeName.Trim().Equals("Queen", System.StringComparison.OrdinalIgnoreCase))
        {
            whiteQueenPromotions++;
            // DLog.EditorAndDev($"[Promo] White promoted to Queen. Count={whiteQueenPromotions}");
        }
    }
    public void RegisterDogRelease(bool isWhite)
    {
        if (!isWhite) return;
        whiteDogsReleased++;
        // DLog.EditorAndDev($"[Dogs] Released = {whiteDogsReleased}");
    }
    public void RegisterBushPlacement(bool isWhite)
    {
        if (!isWhite) return;
        whiteBushesPlaced++;
        // DLog.EditorAndDev($"Bush placed! Total: {whiteBushesPlaced}");
    }
    // Look up a shop prefab by its name in shopPiecePool
    GameObject FindShopPrefabByName(string prefabName)
    {
        if (string.IsNullOrEmpty(prefabName)) return null;
        foreach (var entry in shopPiecePool)
        {
            if (entry == null || entry.prefab == null) continue;
            if (entry.prefab.name == prefabName)
                return entry.prefab;
        }
        return null;
    }
    public ShopStateData CaptureShopStateForSave()
    {
        var state = new ShopStateData();
        state.isInShopPhase = IsInShopPhase;
        state.shopMode = (int)currentShopMode;

        // If we are not in shop, nothing more to do
        if (!IsInShopPhase || shopSlots == null || shopSlots.Count == 0)
            return state;

        // Only serialize the STORE offers here (the pieces in the 3 slots)
        foreach (var slot in shopSlots)
        {
            if (!slot) continue;

            Transform holder = slot.transform.Find("PieceHolder");
            if (!holder || holder.childCount == 0) continue;

            // Take the first child as the piece
            var piece = holder.GetChild(0);
            if (!piece) continue;

            string name = piece.name;
            name = name.Replace("(Clone)", "").Trim();

            state.storeSlotPrefabNames.Add(name);
        }

        return state;
    }
    public void RestoreShopStateFromSave(ShopStateData state)
    {
        if (state == null) return;

        // If save says we were not in shop, don’t force shop open
        IsInShopPhase = state.isInShopPhase;

        if (!IsInShopPhase)
        {
            // Make sure shop visuals are off
            if (shopAreaVisual) shopAreaVisual.SetActive(false);
            return;
        }

        // We ARE in shop according to the save show shop area
        if (shopAreaVisual) shopAreaVisual.SetActive(true);

        // Restore mode — if Upgrade, defer until InstantiateWhitePieces_Co finishes
        if ((ShopMode)state.shopMode == ShopMode.Upgrade)
        {
            currentShopMode = ShopMode.Upgrade;
            _pendingUpgradeShopRestore = true;
            return;
        }

        // Clear existing slots/UI
        ClearShopSlotsUI();

        if (state.storeSlotPrefabNames == null || state.storeSlotPrefabNames.Count == 0)
            return;

        // Rebuild slots with exact same prefabs as when saved
        float spacing = 2.3f;
        Vector3 center = shopAreaVisual.transform.position;
        int pieceCount = state.storeSlotPrefabNames.Count;
        float startX = center.x - ((pieceCount - 1) * spacing / 2f);

        shopSlots.Clear();

        for (int i = 0; i < state.storeSlotPrefabNames.Count; i++)
        {
            string prefabName = state.storeSlotPrefabNames[i];
            GameObject prefab = FindShopPrefabByName(prefabName);

            if (!prefab)
            {
                DLog.EditorAndDev($"[SaveLoad] Shop prefab '{prefabName}' not found in pool – skipping this slot.");
                continue;
            }

            GameObject slot = Instantiate(shopSlotPrefab, shopPieceHolder);
            slot.transform.localPosition = new Vector3(startX + i * spacing, center.y, center.z);
            shopSlots.Add(slot);

            Transform holder = slot.transform.Find("PieceHolder");
            if (!holder)
            {
                DLog.EditorAndDev("[SaveLoad] PieceHolder child missing on shop slot.");
                continue;
            }

            GameObject newPiece = Instantiate(prefab, holder);
            newPiece.name = prefab.name;
            newPiece.SetActive(true);
            newPiece.transform.localPosition = Vector3.zero;
            newPiece.transform.localScale = prefab.transform.localScale;
        }

        // Make sure reroll button is visible & correct
        if (rerollButton)
        {
            rerollButton.gameObject.SetActive(true);
            UpdateRerollButtonLabel();
        }

        // Ensure coin UI uses the shop-style label
        UpdateCoinUI();
    }
    [System.Serializable]
    public class PiecePrefabEntry
    {
        public PieceKind kind;
        public GameObject prefab; // THIS must be a prefab asset
    }
    public List<PiecePrefabEntry> whitePiecePrefabs;
    private Dictionary<PieceKind, GameObject> prefabMap;
    private void BuildPrefabMap()
    {
        prefabMap = new Dictionary<PieceKind, GameObject>();
        if (whitePiecePrefabs == null) return;
        foreach (var e in whitePiecePrefabs)
            if (e.prefab != null) prefabMap[e.kind] = e.prefab;
    }
    public static int TurnIndex { get; private set; } = 0;
    public static GameObject LastCaptureCapturer { get; private set; } = null;
    public static string LastCaptureVictimName { get; private set; } = null;
    public static string LastCaptureVictimTag { get; private set; } = null;
    public static int LastCaptureTurnIndex { get; private set; } = -999;
    public void RegisterLastCapture(GameObject capturer, GameObject victim)
    {
        if (capturer == null || victim == null) return;

        LastCaptureCapturer = capturer;
        LastCaptureVictimName = victim.name;
        LastCaptureVictimTag = victim.tag;
        LastCaptureTurnIndex = TurnIndex;

        OnPieceCaptured(victim, capturer);
    }
    public bool IsOathPRevengeTargetFor(string attackerTag, GameObject target, bool attackerIsUp)
    {
        if (target == null) return false;

        // must be from the immediately previous ply
        if (LastCaptureTurnIndex != TurnIndex - 1) return false;

        // the captured piece must have been friendly to this attacker
        if (LastCaptureVictimTag != attackerTag) return false;

        // revenge only works if the captured friendly piece was also an OathP (includes UPOathP because it contains "OathP")
        if (string.IsNullOrEmpty(LastCaptureVictimName) || !LastCaptureVictimName.Contains("OathP")) return false;

        // must be capturing the actual capturer
        if (LastCaptureCapturer == null) return false;
        if (target != LastCaptureCapturer) return false;

        // cannot revenge-capture a king
        var tpc = target.GetComponent<PieceController>();
        bool targetIsKing = (tpc != null && tpc.IsKing) || target.name.Contains("King");
        if (targetIsKing) return false;

        // UP: can revenge-capture any piece except king
        if (attackerIsUp) return true;

        // Base OathP: only if the capturer is a knight-type or pawn-type
        bool targetIsKnight = target.name.Contains("Knight") || target.name.EndsWith("K");
        bool targetIsPawn = target.name.Contains("Pawn") || target.name.Contains("Hdog");
        return targetIsKnight || targetIsPawn;
    }
    public bool IsBaitPRevengeTargetFor(string attackerTag, string attackerName, GameObject target)
    {
        if (target == null) return false;

        // only Hdogs and AlphaP can do this revenge
        bool attackerAllowed =
            attackerName.Contains("Hdog") || attackerName.Contains("AlphaP");
        if (!attackerAllowed) return false;

        // must be from immediately previous ply
        if (LastCaptureTurnIndex != TurnIndex - 1) return false;

        // captured piece must have been friendly to attacker
        if (LastCaptureVictimTag != attackerTag) return false;

        // captured piece must have been BaitP (or UPBaitP)
        if (string.IsNullOrEmpty(LastCaptureVictimName) || !LastCaptureVictimName.Contains("BaitP"))
            return false;

        // must be capturing the actual capturer
        if (LastCaptureCapturer == null) return false;
        if (target != LastCaptureCapturer) return false;

        // never allow capturing a king
        var tpc = target.GetComponent<PieceController>();
        bool targetIsKing = (tpc != null && tpc.IsKing) || target.name.Contains("King");
        if (targetIsKing) return false;

        // allowed target types depend on whether the captured bait was upgraded
        bool baitWasUpgraded = LastCaptureVictimName.Contains("UPBaitP");

        bool isPawnType =
            target.name.Contains("Pawn") ||
            target.name.Contains("Hdog") ||
            target.name.Contains("OathP") ||
            target.name.Contains("AssaP") ||
            target.name.Contains("ThiefP") ||
            target.name.Contains("AlphaP") ||
            target.name.Contains("BaitP");

        bool isKnightType = target.name.Contains("Knight") || target.name.EndsWith("K");
        bool isBishopType = target.name.Contains("Bishop") || target.name.EndsWith("B");
        bool isRookType   = target.name.Contains("Rook")   || target.name.EndsWith("R");
        bool isQueenType  = target.name.Contains("Queen")  || target.name.EndsWith("Q");

        if (isPawnType || isKnightType || isBishopType) return true;
        if (baitWasUpgraded && (isRookType || isQueenType)) return true;

        return false;
    }
    #endregion
    ///////////////
    #region //COMMAND KING//
    public void ResetCommandPointsToBase()
    {
        // If don't have a CommandKing, there are no command points to use.
        if (!IsWhiteCommandKing())
        {
            CommandPoints = 0;
            hasUsedCommandThisTurn = false;
            isAttackPointReserved = false;
            isDefendPointReserved = false;
            UpdateCommandButtonsInteractable();
            UpdateCommandPointsUI();
            DLog.EditorAndDev("[CP] Reset to 0 (no CommandKing).");
            return;
        }

        int vizierBase = 0, vizierUp = 0;
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);          // strips “(Clone)” etc.
            if (n == "Vizier") vizierBase++;
            else if (n == "VizierUP") vizierUp++;  // upgraded vizier
        }

        maxCommandPoints = 3 + vizierBase * 2 + vizierUp * 4;
        CommandPoints = maxCommandPoints;

        // Clear command-mode flags for a fresh round
        hasUsedCommandThisTurn = false;
        isAttackPointReserved = false;
        isDefendPointReserved = false;

        UpdateCommandButtonsInteractable();
        UpdateCommandPointsUI();
    }
    public void UpdateCommandPointsUI()
    {
        if (CommandPointsText == null) return;

        bool hasCommandKing = IsWhiteCommandKing(); // Check for CommandKing

        CommandPointsText.gameObject.SetActive(hasCommandKing); // Show/hide UI

        if (hasCommandKing)
            CommandPointsText.text = $"Commands {CommandPoints} /{maxCommandPoints}";
    }
    // Show command order UI and reset command state
    public void ShowOrder()
    {
        if (isAttackPointReserved)
        {
            isAttackPointReserved = false;
            DLog.EditorAndDev("Attack command cancelled—refunding command point!");
            UpdateCommandPointsUI();
        }
        if (isDefendPointReserved)
        {
            isDefendPointReserved = false;
            DLog.EditorAndDev("Defend command cancelled—refunding command point!");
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

        // Show/hide command buttons based on CommandKing presence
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
    // Destroy all attack highlights
    private void ClearAttackHighlights()
    {
        foreach (var h in attackHighlights)
            Destroy(h);
        attackHighlights.Clear();
    }
    // Clear attack pawn selection and highlights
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
    // Check if white has a CommandKing
    public bool IsWhiteCommandKing()
    {
        foreach (Transform piece in WhitePieces.transform)
        {
            if (!piece.gameObject.activeSelf) continue;
            string n = CleanName(piece.name);
            if (n == "CommandKing" || n == "UPCommandKing")
                return true;
        }
        return false;
    }
    #region //SORC KING//
    public bool IsWhiteSorcKing()
    {
        foreach (Transform piece in WhitePieces.transform)
        {
            if (!piece.gameObject.activeSelf) continue;
            string n = CleanName(piece.name);
            if (n == "SorcKing" || n == "UPSorcKing")
                return true;
        }
        return false;
    }
    public void ResetManaToBase()
    {
        if (!IsWhiteSorcKing())
        {
            Mana = 0;
            spellsUsedThisTurn = 0;
            UpdateManaUI();
            DLog.EditorAndDev("[Mana] Reset to 0 (no SorcKing).");
            return;
        }

        // Max spells per turn: 2 if UPSorcKing, else 1
        bool isUP = false;
        int archmQBase = 0, archmQUp = 0;
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n == "UPSorcKing") isUP = true;
            else if (n == "ArchmQ") archmQBase++;
            else if (n == "ArchmQUP") archmQUp++;
        }
        maxSpellsPerTurn = isUP ? 2 : 1;
        maxMana = 3 + archmQBase + archmQUp * 2;
        Mana = maxMana;

        spellsUsedThisTurn = 0;
        UpdateManaUI();
        ShowSorcSpellButton();
    }
    public void UpdateManaUI()
    {
        if (ManaText == null) return;
        bool hasSorcKing = IsWhiteSorcKing();
        ManaText.gameObject.SetActive(hasSorcKing);
        if (hasSorcKing)
            ManaText.text = $"Mana {Mana} /{maxMana}";
    }
    public void ShowSorcSpellButton()
    {
        if (SorcSpellButton == null) return;
        bool canCast = IsWhiteSorcKing() && WhiteTurn && !IsInShopPhase
                       && Mana > 0 && spellsUsedThisTurn < maxSpellsPerTurn
                       && !isSorcSpellMenuOpen;
        SorcSpellButton.gameObject.SetActive(canCast);
    }
    // Called each turn start to reset per-turn spell counter
    private void ResetSorcTurnState()
    {
        spellsUsedThisTurn = 0;
        isSorcTargeting = false;
        ClearSpellHighlights();
        CloseSorcSpellHub();
        ShowSorcSpellButton();
    }
    // Spend 1 mana for a spell; returns false if not enough mana or spell limit reached
    public bool TrySpendMana()
    {
        if (!IsWhiteSorcKing() || Mana <= 0 || spellsUsedThisTurn >= maxSpellsPerTurn) return false;
        Mana--;
        spellsUsedThisTurn++;
        UpdateManaUI();
        ShowSorcSpellButton();
        return true;
    }
    // Add mana (from crysP, leylineR, etc.), clamped to max
    public void AddMana(int amount)
    {
        if (!IsWhiteSorcKing()) return;
        Mana = Mathf.Min(Mana + amount, maxMana);
        UpdateManaUI();
    }
    // ── Bishop presence checks ──
    private bool HasFireMB()
    {
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n == "FireMB" || n == "UPFireMB") return true;
        }
        return false;
    }
    private bool HasFrostMB()
    {
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n == "FrostMB" || n == "UPFrostMB") return true;
        }
        return false;
    }
    private bool HasThundMB()
    {
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n == "ThundMB" || n == "UPThundMB") return true;
        }
        return false;
    }
    private bool HasUPFireMB()
    {
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            if (CleanName(t.name) == "UPFireMB") return true;
        }
        return false;
    }
    private bool HasUPFrostMB()
    {
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            if (CleanName(t.name) == "UPFrostMB") return true;
        }
        return false;
    }
    private bool HasUPThundMB()
    {
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            if (CleanName(t.name) == "UPThundMB") return true;
        }
        return false;
    }
    // ── Spell availability guards ──
    private bool CanCastSpell() =>
        IsWhiteSorcKing() && WhiteTurn && !IsInShopPhase
        && Mana > 0 && spellsUsedThisTurn < maxSpellsPerTurn && !isSorcTargeting;
    public bool CanUseFireSpell()   => CanCastSpell() && HasFireMB();
    public bool CanUseFrostSpell()  => CanCastSpell() && HasFrostMB();
    public bool CanUseThundSpell()  => CanCastSpell() && HasThundMB();
    public bool CanUsePortalSpell() => CanCastSpell(); // no bishop required
    // ── Spell hub UI ──
    public void OnSorcSpell()
    {
        if (!CanCastSpell()) return;
        ShowSorcSpellHub();
    }
    private void ShowSorcSpellHub()
    {
        isSorcSpellMenuOpen = true;
        if (SorcSpellButton)  SorcSpellButton.gameObject.SetActive(false);
        if (FireSpellButton)  FireSpellButton.gameObject.SetActive(CanUseFireSpell());
        if (FrostSpellButton) FrostSpellButton.gameObject.SetActive(CanUseFrostSpell());
        if (ThundSpellButton) ThundSpellButton.gameObject.SetActive(CanUseThundSpell());
        if (PortalButton)     PortalButton.gameObject.SetActive(CanUsePortalSpell());
        if (SorcCancelButton) SorcCancelButton.gameObject.SetActive(true);
    }
    private void CloseSorcSpellHub()
    {
        isSorcSpellMenuOpen = false;
        if (FireSpellButton)  FireSpellButton.gameObject.SetActive(false);
        if (FrostSpellButton) FrostSpellButton.gameObject.SetActive(false);
        if (ThundSpellButton) ThundSpellButton.gameObject.SetActive(false);
        if (PortalButton)     PortalButton.gameObject.SetActive(false);
        if (SorcCancelButton) SorcCancelButton.gameObject.SetActive(false);
    }
    public void OnSorcCancelSpell()
    {
        CloseSorcSpellHub();
        ShowSorcSpellButton();
    }
    // Clears temporary spell targeting highlights
    private void ClearSpellHighlights()
    {
        foreach (var h in spellHighlights) if (h) Destroy(h);
        spellHighlights.Clear();
    }
    // Called after a spell fully resolves; refreshes spell UI without consuming the turn
    private void OnSpellResolved()
    {
        ClearSpellHighlights();
        isSorcTargeting = false;
        CloseSorcSpellHub();
        if (spellsUsedThisTurn >= maxSpellsPerTurn)
        {
            ShowSorcSpellButton();
        }
        else
        {
            ShowSorcSpellHub(); // UPSorcKing: show hub again for second spell
        }
    }
    // ── FireMB spell ──
    public void OnFireSpell()
    {
        if (!CanUseFireSpell()) return;
        CloseSorcSpellHub();
        StartCoroutine(HandleFireSpell());
    }
    IEnumerator HandleFireSpell()
    {
        isSorcTargeting = true;
        // Highlight all active enemy pieces as valid targets
        foreach (Transform t in BlackPieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            var go = Instantiate(MoveHighlightPrefab,
                new Vector3(t.position.x, t.position.y, -0.5f), Quaternion.identity);
            spellHighlights.Add(go);
        }
        yield return new WaitUntil(() => !Input.GetMouseButton(0));
        while (isSorcTargeting)
        {
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) break;
            if (Input.GetMouseButtonDown(0))
            {
                Vector3 clickWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                GameObject hit = GetPieceOnPosition(clickWorld.x, clickWorld.y);
                if (hit != null && hit.tag == "Black" && hit.activeSelf)
                {
                    var pc = hit.GetComponent<PieceController>();
                    if (pc != null && !pc.IsKing)
                    {
                        pc.IsOnFire = true;
                        pc.StationaryFireTurns = 0;
                        pc.MovedThisTurn = false;
                        TrySpendMana();
                        DLog.EditorAndDev($"[FireMB] {hit.name} set on fire.");
                        OnSpellResolved();
                        yield break;
                    }
                }
            }
            yield return null;
        }
        // Cancelled
        ClearSpellHighlights();
        isSorcTargeting = false;
        ShowSorcSpellHub();
    }
    // ── FrostMB spell ──
    public void OnFrostSpell()
    {
        if (!CanUseFrostSpell()) return;
        CloseSorcSpellHub();
        StartCoroutine(HandleFrostSpell());
    }
    IEnumerator HandleFrostSpell()
    {
        isSorcTargeting = true;
        bool isUP = HasUPFrostMB();
        if (isUP)
        {
            foreach (Transform t in BlackPieces.transform)
            {
                if (!t.gameObject.activeSelf) continue;
                var pc = t.GetComponent<PieceController>();
                if (pc == null || pc.IsKing) continue;
                pc.ApplyRoot(2);
            }

            TrySpendMana();
            DLog.EditorAndDev("[UPFrostMB] Full enemy board frozen.");
            OnSpellResolved();
            yield break;
        }

        List<GameObject> areaHighlights = new List<GameObject>(); // 3x3 preview highlights
        yield return new WaitUntil(() => !Input.GetMouseButton(0));
        Vector2Int lastHoverCoord = new Vector2Int(-99, -99);
        while (isSorcTargeting)
        {
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) break;
            Vector3 hoverWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2Int hoverCoord = ChessUtils.WorldToCoord(hoverWorld);
            // Rebuild 3x3 preview highlights when hovered tile changes
            if (hoverCoord != lastHoverCoord && IsWithinBoardBounds(ChessUtils.CoordToWorld(hoverCoord, -0.5f)))
            {
                foreach (var h in areaHighlights) if (h) Destroy(h);
                areaHighlights.Clear();
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    Vector2Int c = hoverCoord + new Vector2Int(dx, dy);
                    Vector3 w = ChessUtils.CoordToWorld(c, -0.5f);
                    if (!IsWithinBoardBounds(w)) continue;
                    var h = Instantiate(MoveHighlightPrefab, w, Quaternion.identity);
                    areaHighlights.Add(h);
                }
                lastHoverCoord = hoverCoord;
            }
            if (Input.GetMouseButtonDown(0) && IsWithinBoardBounds(ChessUtils.CoordToWorld(hoverCoord, -0.5f)))
            {
                // Apply freeze to all pieces in the 3x3
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    Vector2Int c = hoverCoord + new Vector2Int(dx, dy);
                    Vector3 w = ChessUtils.CoordToWorld(c, -0.5f);
                    if (!IsWithinBoardBounds(w)) continue;
                    GameObject piece = GetPieceOnPosition(w.x, w.y);
                    if (piece == null || !piece.activeSelf) continue;
                    var pc = piece.GetComponent<PieceController>();
                    if (pc == null || pc.IsKing) continue;
                    // Root counters tick down when that side's turn starts,
                    // so 2 means "skip the next full turn" in gameplay terms.
                    pc.ApplyRoot(2);
                }
                foreach (var h in areaHighlights) if (h) Destroy(h);
                areaHighlights.Clear();
                TrySpendMana();
                DLog.EditorAndDev("[FrostMB] 3x3 freeze applied.");
                OnSpellResolved();
                yield break;
            }
            yield return null;
        }
        // Cancelled
        foreach (var h in areaHighlights) if (h) Destroy(h);
        areaHighlights.Clear();
        ClearSpellHighlights();
        isSorcTargeting = false;
        ShowSorcSpellHub();
    }
    // ── ThundMB spell ──
    public void OnThundSpell()
    {
        if (!CanUseThundSpell()) return;
        CloseSorcSpellHub();
        StartCoroutine(HandleThundSpell());
    }
    IEnumerator HandleThundSpell()
    {
        isSorcTargeting = true;
        bool isUP = HasUPThundMB();
        // Highlight all friendly non-king pieces as valid targets
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            var pc = t.GetComponent<PieceController>();
            if (pc == null || pc.IsKing) continue;
            var go = Instantiate(MoveHighlightPrefab,
                new Vector3(t.position.x, t.position.y, -0.5f), Quaternion.identity);
            spellHighlights.Add(go);
        }
        yield return new WaitUntil(() => !Input.GetMouseButton(0));
        while (isSorcTargeting)
        {
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) break;
            if (Input.GetMouseButtonDown(0))
            {
                Vector3 clickWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                GameObject hit = GetPieceOnPosition(clickWorld.x, clickWorld.y);
                if (hit != null && hit.tag == "White" && hit.activeSelf)
                {
                    var pc = hit.GetComponent<PieceController>();
                    if (pc != null && !pc.IsKing)
                    {
                        pc.IsElectrified = true;
                        pc.ElectrifyDestroys = isUP;
                        TrySpendMana();
                        DLog.EditorAndDev($"[ThundMB] {hit.name} electrified (destroys={isUP}).");
                        OnSpellResolved();
                        yield break;
                    }
                }
            }
            yield return null;
        }
        // Cancelled
        ClearSpellHighlights();
        isSorcTargeting = false;
        ShowSorcSpellHub();
    }
    // ── Portal spell ──
    public void OnPortalSpell()
    {
        if (!CanUsePortalSpell()) return;
        CloseSorcSpellHub();
        StartCoroutine(HandlePortalSpell());
    }
    IEnumerator HandlePortalSpell()
    {
        isSorcTargeting = true;
        // Highlight all white non-king pieces (real + decoys) as sacrifice candidates
        void RefreshSacrificeHighlights(GameObject exclude)
        {
            ClearSpellHighlights();
            foreach (Transform t in WhitePieces.transform)
            {
                if (!t.gameObject.activeSelf) continue;
                if (t.gameObject == exclude) continue;
                var pc = t.GetComponent<PieceController>();
                if (pc != null && pc.IsKing) continue;
                var go = Instantiate(MoveHighlightPrefab,
                    new Vector3(t.position.x, t.position.y, -0.5f), Quaternion.identity);
                spellHighlights.Add(go);
            }
        }
        RefreshSacrificeHighlights(null);
        yield return new WaitUntil(() => !Input.GetMouseButton(0));

        // Phase 1 — select first sacrifice
        GameObject first = null;
        Vector2Int firstCoord = default;
        SpriteRenderer firstSR = null;
        Color firstOrigColor = Color.white;
        while (isSorcTargeting)
        {
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) break;
            if (Input.GetMouseButtonDown(0))
            {
                Vector3 w = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                GameObject hit = GetPieceOnPosition(w.x, w.y);
                if (hit != null && hit.tag == "White" && hit.activeSelf)
                {
                    var pc = hit.GetComponent<PieceController>();
                    if (pc == null || !pc.IsKing)
                    {
                        first = hit;
                        firstCoord = ChessUtils.WorldToCoord(hit.transform.position);
                        firstSR = hit.GetComponent<SpriteRenderer>();
                        if (firstSR != null) { firstOrigColor = firstSR.color; firstSR.color = Color.red; }
                        break;
                    }
                }
            }
            yield return null;
        }
        if (first == null) { ClearSpellHighlights(); isSorcTargeting = false; ShowSorcSpellHub(); yield break; }

        // Phase 2 — select second sacrifice (exclude first)
        RefreshSacrificeHighlights(first);
        yield return new WaitUntil(() => !Input.GetMouseButton(0));
        GameObject second = null;
        Vector2Int secondCoord = default;
        while (isSorcTargeting)
        {
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                // Restore first piece tint and cancel
                if (firstSR != null) firstSR.color = firstOrigColor;
                break;
            }
            if (Input.GetMouseButtonDown(0))
            {
                Vector3 w = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                GameObject hit = GetPieceOnPosition(w.x, w.y);
                if (hit != null && hit != first && hit.tag == "White" && hit.activeSelf)
                {
                    var pc = hit.GetComponent<PieceController>();
                    if (pc == null || !pc.IsKing)
                    {
                        second = hit;
                        secondCoord = ChessUtils.WorldToCoord(hit.transform.position);
                        break;
                    }
                }
            }
            yield return null;
        }
        if (second == null) { ClearSpellHighlights(); isSorcTargeting = false; ShowSorcSpellHub(); yield break; }

        // Sacrifice both pieces and place portals
        first.SetActive(false);  Destroy(first);
        second.SetActive(false); Destroy(second);
        SpawnPortals(firstCoord, secondCoord);
        TrySpendMana();
        DLog.EditorAndDev($"[Portal] Portals placed at {firstCoord} and {secondCoord}.");
        OnSpellResolved();
    }
    private void SpawnPortals(Vector2Int coordA, Vector2Int coordB)
    {
        ClearPortals();
        _portalACoord = coordA;
        _portalBCoord = coordB;
        if (PortalPrefab == null) return;
        Vector3 posA = ChessUtils.CoordToWorld(coordA, -0.3f);
        Vector3 posB = ChessUtils.CoordToWorld(coordB, -0.3f);
        // Parent to Board so they are NOT children of WhitePieces/BlackPieces
        // and are therefore invisible to GetPieceOnPosition
        _portalA = Instantiate(PortalPrefab, posA, Quaternion.identity, Board.transform);
        _portalB = Instantiate(PortalPrefab, posB, Quaternion.identity, Board.transform);
    }
    public void ClearPortals()
    {
        if (_portalA != null) { Destroy(_portalA); _portalA = null; }
        if (_portalB != null) { Destroy(_portalB); _portalB = null; }
        _portalACoord = default;
        _portalBCoord = default;
    }
    // Called at the start of EndTurn; if white just stepped onto a portal, snap to the exit
    private void TryPortalTeleport()
    {
        if (_portalA == null || _portalB == null) return;
        if (LastWhiteMovedPiece == null) return;
        Vector2Int pieceCoord = ChessUtils.WorldToCoord(LastWhiteMovedPiece.transform.position);
        Vector2Int exitCoord;
        if      (pieceCoord == _portalACoord) exitCoord = _portalBCoord;
        else if (pieceCoord == _portalBCoord) exitCoord = _portalACoord;
        else return;
        Vector3 exitWorld = ChessUtils.CoordToWorld(exitCoord, LastWhiteMovedPiece.transform.position.z);
        // Don't teleport if exit square is occupied
        GameObject occupant = GetPieceOnPosition(exitWorld.x, exitWorld.y);
        if (occupant != null && occupant != LastWhiteMovedPiece.gameObject) return;
        LastWhiteMovedPiece.transform.position = exitWorld;
        DLog.EditorAndDev($"[Portal] {LastWhiteMovedPiece.name} teleported to {exitCoord}.");
    }
    // ── LeylineR tick — called each time white's turn starts ──
    private void TickLeylineR()
    {
        if (turnCounter % 3 != 0) return;

        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n != "LeylineR" && n != "UPLeylineR") continue;

            int leyRank = Mathf.RoundToInt(t.position.y); // world-space y of this rook
            bool mageOnRank = false;
            foreach (Transform m in WhitePieces.transform)
            {
                if (!m.gameObject.activeSelf || m == t) continue;
                string mn = CleanName(m.name);
                if (mn != "FireMB" && mn != "UPFireMB"
                 && mn != "FrostMB" && mn != "UPFrostMB"
                 && mn != "ThundMB" && mn != "UPThundMB") continue;
                if (Mathf.RoundToInt(m.position.y) == leyRank)
                {
                    mageOnRank = true;
                    break;
                }
            }
            if (mageOnRank)
            {
                AddMana(1);
                DLog.EditorAndDev($"[LeylineR] Mage on rank on turn {turnCounter} — +1 mana.");
            }
        }
    }
    private void ClearLeylineManaHighlights()
    {
        foreach (var h in leylineManaHighlights)
            if (h) Destroy(h);
        leylineManaHighlights.Clear();
    }
    private void RefreshLeylineManaHighlights()
    {
        ClearLeylineManaHighlights();

        GameObject prefab = LeylineManaHighlightPrefab != null ? LeylineManaHighlightPrefab : MoveHighlightPrefab;
        if (prefab == null || Board == null || WhitePieces == null) return;

        var highlightedCoords = new HashSet<Vector2Int>();
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;

            string n = CleanName(t.name);
            if (n != "LeylineR" && n != "UPLeylineR") continue;

            int rank = ChessUtils.WorldToCoord(t.position).y;
            if (rank < 0 || rank > 7) continue;

            for (int file = 0; file < 8; file++)
                highlightedCoords.Add(new Vector2Int(file, rank));
        }

        foreach (var coord in highlightedCoords)
        {
            Vector3 world = ChessUtils.CoordToWorld(coord, leylineManaHighlightZ);
            var go = Instantiate(prefab, world, Quaternion.identity, Board.transform);
            leylineManaHighlights.Add(go);
        }
    }
    // ── Fire tick — called each time white's turn starts (black just moved) ──
    public void TickFireForBlackPieces()
    {
        List<GameObject> toDestroy = new List<GameObject>();
        foreach (Transform t in BlackPieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            var pc = t.GetComponent<PieceController>();
            if (pc == null || !pc.IsOnFire) { if (pc != null) pc.MovedThisTurn = false; continue; }
            if (pc.MovedThisTurn)
            {
                // Piece moved — fire cancelled
                pc.IsOnFire = false;
                pc.StationaryFireTurns = 0;
                DLog.EditorAndDev($"[FireMB] {t.name} moved — fire extinguished.");
            }
            else
            {
                pc.StationaryFireTurns++;
                DLog.EditorAndDev($"[FireMB] {t.name} stationary ({pc.StationaryFireTurns}/3).");
                if (pc.StationaryFireTurns >= 3)
                {
                    DLog.EditorAndDev($"[FireMB] {t.name} burned down — destroying.");
                    toDestroy.Add(t.gameObject);
                }
            }
            pc.MovedThisTurn = false;
        }
        foreach (var go in toDestroy)
        {
            OnFireDestroySpread(go); // spread before destroying so position is still valid
            go.SetActive(false);
            Destroy(go);
        }
    }
    // ── illuP decoy spawn — called in EndTurn after white moves illuP/UPilluP ──
    private void HandleIlluPDecoy(PieceController illuP)
    {
        var controller = illuP.GetComponent<IlluPController>();
        if (controller == null) return;

        // Destroy the previous decoy if it still exists
        if (controller.Decoy != null)
        {
            Destroy(controller.Decoy);
            controller.Decoy = null;
        }

        bool isUP = CleanName(illuP.name).StartsWith("UP");
        GameObject prefab = isUP ? IlluDecoyUPPrefab : IlluDecoyPrefab;
        if (prefab == null) return;

        // Spawn at the departure square
        Vector3 spawnPos = illuP.MoveFrom;
        spawnPos.z = illuP.transform.position.z;
        var decoy = Instantiate(prefab, spawnPos, Quaternion.identity);
        // Parent to WhitePieces so it's visible but separate from real pieces
        decoy.transform.SetParent(WhitePieces.transform, worldPositionStays: true);
        controller.Decoy = decoy;
        DLog.EditorAndDev($"[illuP] Decoy spawned at {spawnPos} (UP={isUP}).");
    }
    // Called from OnPieceCaptured / fire destroy path for UPFireMB spread
    private void OnFireDestroySpread(GameObject destroyed)
    {
        if (!HasUPFireMB()) return;
        Vector2Int center = ChessUtils.WorldToCoord(destroyed.transform.position);
        // Find the closest adjacent enemy (non-king) and spread fire to it
        float closest = float.MaxValue;
        PieceController spreadTarget = null;
        foreach (Transform t in BlackPieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            var pc = t.GetComponent<PieceController>();
            if (pc == null || pc.IsKing || pc.IsOnFire) continue;
            Vector2Int tc = ChessUtils.WorldToCoord(t.position);
            int dist = Mathf.Max(Mathf.Abs(tc.x - center.x), Mathf.Abs(tc.y - center.y));
            if (dist <= 1 && dist < closest)
            {
                closest = dist;
                spreadTarget = pc;
            }
        }
        if (spreadTarget != null)
        {
            spreadTarget.IsOnFire = true;
            spreadTarget.StationaryFireTurns = 0;
            spreadTarget.MovedThisTurn = false;
            DLog.EditorAndDev($"[UPFireMB] Fire spread to {spreadTarget.name}.");
        }
    }
    // ── Thunder chain — triggered from OnPieceCaptured ──
    private void ApplyThunderChain(Vector3 capturePos, bool destroys)
    {
        Vector2Int center = ChessUtils.WorldToCoord(capturePos);
        // Step 1: find first adjacent enemy (non-king) to capture position
        PieceController first = FindAdjacentEnemy(center, null);
        if (first == null) return;
        if (destroys)
        {
            Vector3 pos1 = first.transform.position;
            first.gameObject.SetActive(false);
            Destroy(first.gameObject);
            // Step 2: find adjacent enemy to where first was
            PieceController second = FindAdjacentEnemy(ChessUtils.WorldToCoord(pos1), null);
            if (second != null) { second.gameObject.SetActive(false); Destroy(second.gameObject); }
        }
        else
        {
            first.ApplyThunderStun(2);
            // Step 2: find adjacent enemy to first's position
            PieceController second = FindAdjacentEnemy(ChessUtils.WorldToCoord(first.transform.position), first);
            if (second != null) second.ApplyThunderStun(2);
        }
    }
    private PieceController FindAdjacentEnemy(Vector2Int center, PieceController exclude)
    {
        int[] d = { -1, 0, 1 };
        foreach (int dx in d) foreach (int dy in d)
        {
            if (dx == 0 && dy == 0) continue;
            Vector3 w = ChessUtils.CoordToWorld(center + new Vector2Int(dx, dy), 0f);
            GameObject piece = GetPieceOnPosition(w.x, w.y);
            if (piece == null || !piece.activeSelf || piece.tag != "Black") continue;
            var pc = piece.GetComponent<PieceController>();
            if (pc == null || pc.IsKing || pc == exclude) continue;
            return pc;
        }
        return null;
    }
    #endregion
    // Show command options UI
    public void ShowCommandOptions()
    {
        OrderButton.gameObject.SetActive(false);
        AttackButton.gameObject.SetActive(true);
        DefendButton.gameObject.SetActive(true);
        CancelButton.gameObject.SetActive(true);
        UpdateCommandButtonsInteractable();
    }
    // Enable/disable command buttons based on turn and points
    public void UpdateCommandButtonsInteractable()
    {
        bool enable = WhiteTurn && !hasUsedCommandThisTurn && CommandPoints > 0;
        AttackButton.interactable = enable;
        DefendButton.interactable = enable;
    }
    // Called when attack command is chosen
    public void OnCommandAttack()
    {
        if (hasUsedCommandThisTurn || !WhiteTurn) return;
        if (CommandPoints <= 0)
        {
            DLog.EditorAndDev("No Command Points left!");
            return;
        }

        isAttackPointReserved = true;

        hasUsedCommandThisTurn = true;
        UpdateCommandButtonsInteractable();

        DLog.EditorAndDev("Attack command selected!");
        StartCoroutine(HandleCommandKingAttack());
    }
    // Coroutine for handling attack command
    IEnumerator HandleCommandKingAttack()
    {
        FindObjectOfType<GameController>().UsedAnyCommandAction = true;
        isCancellingCommandMode = false;
        isAttackSelectingPawn = true;

        DLog.EditorAndDev("Attack command started!");
        // Find CommandKing on the white side
        var commandKing = WhitePieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => p.name.Contains("CommandKing"));

        if (commandKing == null)
        {
            DLog.EditorAndDev("No CommandKing found!");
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
            DLog.EditorAndDev("Waiting for player to pick a valid pawn...");

            yield return new WaitUntil(() => SelectedPiece != null || isCancellingCommandMode);
            if (isCancellingCommandMode)
            {
                DLog.EditorAndDev("Attack cancelled during pawn selection.");
                yield break;
            }

            var pc = SelectedPiece.GetComponent<PieceController>();

            if (pc != null && pc.tag == "White" && IsPawn(pc))
            {
                if (!LeavesKingInCheckAfterRemove(pc) || checkingEnemy != null)
                {
                    chosenPawn = pc;
                    attackChosenPawn = pc;
                    PlaySfx(PickRandom(sfxSelectFriendlyClips));

                    SelectedPiece = null;
                    var sr = attackChosenPawn.GetComponent<SpriteRenderer>();
                    sr.color = Color.yellow;

                    DLog.EditorAndDev($"Chosen Pawn: {pc.name} is locked in for attack!");
                }
                else
                {
                    DLog.EditorAndDev("Can't pick this pawn—it leaves a king in check!");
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
            DLog.EditorAndDev("Waiting for player to pick an enemy adjacent to CommandKing...");

            yield return new WaitUntil(() => SelectedPiece != null || isCancellingCommandMode);
            if (isCancellingCommandMode)
            {
                DLog.EditorAndDev("Attack cancelled during enemy selection.");
                yield break;
            }

            var pc = SelectedPiece.GetComponent<PieceController>();

            if (pc != null && pc.tag == "Black")
            {
                if (IsAdjacent(commandKing.transform.position, pc.transform.position))
                {
                    DLog.EditorAndDev($"Testing if moving {attackChosenPawn.name} to {pc.name} leaves King in check...");

                    // Store original states
                    Vector3 pawnOldPos = attackChosenPawn.transform.position;
                    Vector3 enemyOldPos = pc.transform.position;
                    bool enemyWasActive = pc.gameObject.activeSelf;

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
                        DLog.EditorAndDev("Move would leave a king in check! Can't pick this enemy!");
                        continue;
                    }

                    // Accept this enemy target
                    targetEnemy = pc;
                }
                else
                {
                    DLog.EditorAndDev("Enemy not adjacent to CommandKing!");
                }
            }
            DeselectPiece();
        }
        // 3. Capture the enemy with the pawn
        if (chosenPawn != null && targetEnemy != null)
        {
            DLog.EditorAndDev($">>> Moving pawn {chosenPawn.name} to capture {targetEnemy.name}");

            chosenPawn.MovePiece(targetEnemy.transform.position, force: true);
            PlayCommandAttackSfx();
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
    // Show highlights for enemy pieces adjacent to CommandKing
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
    // Called when defend command is chosen
    public void OnCommandDefend()
    {
        if (hasUsedCommandThisTurn || !WhiteTurn) return;
        if (CommandPoints <= 0)
        {
            DLog.EditorAndDev("No Command Points left!");
            return;
        }

        isDefendPointReserved = true;

        hasUsedCommandThisTurn = true;
        UpdateCommandButtonsInteractable();

        DLog.EditorAndDev("Defend command selected!");
        StartCoroutine(HandleCommandKingDefend());
    }
    // Coroutine for handling defend command
    IEnumerator HandleCommandKingDefend()
    {
        FindObjectOfType<GameController>().UsedAnyCommandAction = true;
        isCancellingCommandMode = false;
        isDefendSelectingPawn = true;

        DLog.EditorAndDev("Defend mode started!");

        // 1) Find CommandKing (exact names; includes UP variant)
        var commandKing = WhitePieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p =>
            {
                string n = CleanName(p.name);
                return n == "CommandKing" || n == "UPCommandKing";
            });
        if (commandKing == null)
        {
            DLog.EditorAndDev("No CommandKing found!");
            yield break;
        }
        bool isUPCmd = CleanName(commandKing.name) == "UPCommandKing";

        // 2) (Base only) Find checking enemy (Q/R/B more than 1 tile away)
        PieceController checkingEnemy = null;
        if (!isUPCmd)
        {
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
                DLog.EditorAndDev("No valid checking enemy found!");
                yield break;
            }
            DLog.EditorAndDev("Enemy in check detected: " + checkingEnemy.name);
        }

        // 3) Let player pick a pawn 
        while (defendChosenPawn == null && !isCancellingCommandMode)
        {
            yield return new WaitUntil(() => SelectedPiece != null || isCancellingCommandMode);
            if (isCancellingCommandMode) yield break;

            var pc = SelectedPiece.GetComponent<PieceController>();
            if (pc != null && pc.tag == "White" && IsPawn(pc))
            {
                defendChosenPawn = pc;
                PlaySfx(PickRandom(sfxSelectFriendlyClips));
                SelectedPiece = null;
                DLog.EditorAndDev("Pawn selected for defense: " + pc.name);
            }
            else
            {
                DeselectPiece();
            }
        }
        isDefendSelectingPawn = false;

        // 4) Build & show allowed target squares
        ClearDefendHighlights();

        Vector2Int pawnCoord = ChessUtils.WorldToCoord(defendChosenPawn.transform.position);
        List<Vector2Int> allowedCoords = new List<Vector2Int>();

        if (isUPCmd)
        {
            // NEW (UP): any EMPTY adjacent square around the CommandKing
            int kFile = Mathf.RoundToInt(commandKing.transform.position.x - ChessUtils.MinCoord);
            int kRank = Mathf.RoundToInt(commandKing.transform.position.y - ChessUtils.MinCoord);

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;

                    int nx = kFile + dx;
                    int ny = kRank + dy;
                    if (nx < 0 || nx > 7 || ny < 0 || ny > 7) continue;

                    Vector2Int c = new Vector2Int(nx, ny);
                    if (c == pawnCoord) continue; // don't “select” the pawn’s own square

                    Vector3 world = ChessUtils.CoordToWorld(c, -0.5f);
                    if (GetPieceOnPosition(world.x, world.y) != null) continue; // must be empty

                    allowedCoords.Add(c);
                    var go = Instantiate(MoveHighlightPrefab, world, Quaternion.identity);
                    defendHighlights.Add(go);
                }
            }

            if (allowedCoords.Count == 0)
            {
                DLog.EditorAndDev("No adjacent empty squares around UPCommandKing.");
                yield break;
            }
        }
        else
        {
            Vector2Int kingCoord = ChessUtils.WorldToCoord(commandKing.transform.position);
            Vector2Int enemyCoord = ChessUtils.WorldToCoord(checkingEnemy.transform.position);
            int dx = enemyCoord.x - kingCoord.x;
            int dy = enemyCoord.y - kingCoord.y;
            int sx = dx == 0 ? 0 : dx / Mathf.Abs(dx);
            int sy = dy == 0 ? 0 : dy / Mathf.Abs(dy);

            Vector2Int cursor = kingCoord + new Vector2Int(sx, sy);
            while (cursor != enemyCoord)
            {
                if (cursor != pawnCoord) // skip pawn’s own tile
                {
                    allowedCoords.Add(cursor);
                    Vector3 world = ChessUtils.CoordToWorld(cursor, -0.5f);
                    var go = Instantiate(MoveHighlightPrefab, world, Quaternion.identity);
                    defendHighlights.Add(go);
                }
                cursor += new Vector2Int(sx, sy);
            }

            if (allowedCoords.Count == 0)
            {
                DLog.EditorAndDev("No valid blocking squares found.");
                yield break;
            }
        }

        // 5) Let player pick a square from allowed set
        Vector2Int? selectedCoord = null;
        while (!selectedCoord.HasValue && !isCancellingCommandMode)
        {
            yield return new WaitUntil(() => Input.GetMouseButtonDown(0) || isCancellingCommandMode);
            if (isCancellingCommandMode) yield break;

            Vector3 clickWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            clickWorld.z = -0.5f;
            Vector2Int clickedCoord = ChessUtils.WorldToCoord(clickWorld);

            if (clickedCoord == pawnCoord)
            {
                DLog.EditorAndDev("Can't select your own current tile.");
                continue;
            }

            if (allowedCoords.Contains(clickedCoord))
                selectedCoord = clickedCoord;
        }
        if (!selectedCoord.HasValue) yield break;

        DLog.EditorAndDev($"Target square chosen for defense at coord: {selectedCoord.Value}");

        // 6) Ensure target is empty (redundant for UP branch, but safe)
        Vector3 snappedTarget = ChessUtils.CoordToWorld(selectedCoord.Value, defendChosenPawn.transform.position.z);
        var occupant = GetPieceOnPosition(snappedTarget.x, snappedTarget.y);
        if (occupant != null)
        {
            DLog.EditorAndDev("Defend move target is occupied. Aborting.");
            yield break;
        }

        // 7) Simulate to ensure no illegal checks are introduced
        Vector3 pawnOldPos = defendChosenPawn.transform.position;
        defendChosenPawn.transform.position = snappedTarget;

        var ignored = new GameObject[] { };
        bool ourKingInCheck = commandKing.IsInCheck(commandKing.transform.position, ignored);
        var enemyKing = BlackPieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => p.name.Contains("King"));
        bool enemyKingInCheck = enemyKing != null && enemyKing.IsInCheck(enemyKing.transform.position, ignored);

        if (enemyKing != null)
        {
            bool wouldCheckEnemyKing = DoesPawnThreatenEnemyKing(defendChosenPawn, enemyKing, snappedTarget);
            if (wouldCheckEnemyKing)
            {
                DLog.EditorAndDev("Invalid defend move: would check the enemy king after moving!");
                defendChosenPawn.transform.position = pawnOldPos;
                ShowOrder();
                yield break;
            }
        }

        // Restore after simulation
        defendChosenPawn.transform.position = pawnOldPos;

        if (ourKingInCheck || enemyKingInCheck)
        {
            DLog.EditorAndDev("Invalid move: would leave king in check.");
            ShowOrder();
            yield break;
        }

        // 8) Perform the actual move (no teleport!)
        defendChosenPawn.ForceInstantMove = false;
        defendChosenPawn.MovePiece(snappedTarget, force: true);
        PlayCommandDefendSfx();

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

        DLog.EditorAndDev("Defend action completed!");
        EndTurn();
    }
    #endregion
    ///////////////
    #region //SURV KING//
    bool HasSurvKingNow()
    {
        return WhitePieces.GetComponentsInChildren<PieceController>(true)
            .Any(p => p.gameObject.activeSelf && (CleanName(p.name) == "SurvKing" || CleanName(p.name) == "UPSurvKing"));
    }
    bool HasSurvUPNow()
    {
        return WhitePieces.GetComponentsInChildren<PieceController>(true)
            .Any(p => p.gameObject.activeSelf && CleanName(p.name) == "UPSurvKing");
    }
    void RecomputeBushUses(bool refill)
    {
        if (!HasSurvKingNow())
        {
            maxBushUses = 0;
            remainingBushUses = 0;
        }
        else
        {
        maxBushUses = HasSurvUPNow() ? 5 : 3;
            remainingBushUses = refill ? maxBushUses : Mathf.Min(remainingBushUses, maxBushUses);
        }
        UpdateBushUsesUI();            // refresh text and button visibility
    }
    bool CanUseBushNow()
    {
        return WhiteTurn
            && !IsInShopPhase
            && HasSurvKingNow()
            && remainingBushUses > 0
            && !isHidingSpotMode;
    }
    public void UpdateBushUsesUI()
    {
        bool hasSurv = HasSurvKingNow();

        if (BushUsesText != null)
        {
            BushUsesText.gameObject.SetActive(hasSurv);
            if (hasSurv)
                BushUsesText.text = $"Bushes {remainingBushUses} /{maxBushUses}";
        }

        if (SetHidingSpotButton != null)
            SetHidingSpotButton.gameObject.SetActive(CanUseBushNow());

        if (CancelHidingButton != null && !isHidingSpotMode)
            CancelHidingButton.gameObject.SetActive(false);
    }
    // Check if SurvKing exists for white
    bool IsWhiteSurvKing()
    {
        foreach (Transform piece in WhitePieces.transform)
        {
            string n = CleanName(piece.name);
            if ((n == "SurvKing" || n == "UPSurvKing") && piece.gameObject.activeSelf)
                return true;
        }
        return false;
    }
    public void OnSetHidingSpot()
    {
        if (!CanUseBushNow())
        {
            DLog.EditorAndDev("Cannot set hiding spot now (turn/shop/uses/class gate).");
            UpdateBushUsesUI();
            return;
        }

        var survKing = WhitePieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => { string n = CleanName(p.name); return n == "SurvKing" || n == "UPSurvKing"; });

        if (survKing == null || survKing.IsInCheck(survKing.transform.position))
        {
            DLog.EditorAndDev("Cannot set hiding spot — SurvKing missing or in check.");
            return;
        }

        StartCoroutine(OrderHidingSpot());
    }
    IEnumerator OrderHidingSpot()
    {
        isHidingSpotMode = true; // Enable hiding spot mode
        CancelHidingButton.gameObject.SetActive(true); // Show cancel button
        SetHidingSpotButton.gameObject.SetActive(false); // Hide set button
        DeselectPiece(); // Deselect any selected piece

        yield return new WaitUntil(() => !Input.GetMouseButton(0)); // Wait for mouse release

        while (isHidingSpotMode == true)
        {
            // If cancel is pressed, exit immediately
            if (!isHidingSpotMode)
            {
                CancelHidingButton.gameObject.SetActive(false);
                SetHidingSpotButton.gameObject.SetActive(IsWhiteSurvKing());
                yield break;
            }

            // On left mouse click, place bush if tile is empty
            if (Input.GetMouseButtonDown(0) &&
                !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                Vector3 clickWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                clickWorld.z = -0.5f;

                Vector2Int coord = ChessUtils.WorldToCoord(clickWorld);
                Vector3 snappedPos = ChessUtils.CoordToWorld(coord, -0.5f);
                if (!IsWithinBoardBounds(snappedPos))
                {
                    DLog.EditorAndDev("Clicked outside board bounds for hiding bush.");
                    yield return null;
                    continue;
                }        

                if (GetPieceOnPosition(snappedPos.x, snappedPos.y) == null)
                {
                    var bush = Instantiate(HidingBushPrefab, snappedPos, Quaternion.identity);
                    activeBushes.Add(bush);
                    FindObjectOfType<GameController>()?.RegisterBushPlacement(isWhite: true);
                    isHidingSpotMode = false;
                    SetHidingSpotButton.gameObject.SetActive(IsWhiteSurvKing());
                    CancelHidingButton.gameObject.SetActive(false);
                    remainingBushUses--;
                    UpdateBushUsesUI();
                    yield break;
                }
                else
                {
                    DLog.EditorAndDev("Can't place hiding bush on occupied tile.");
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
        DLog.EditorAndDev("Hiding spot mode cancelled.");
    }
    public void ClearHidingBushesOnShop(bool resetUses = false)
    {
        // exit placement UI
        isHidingSpotMode = false;
        if (CancelHidingButton) CancelHidingButton.gameObject.SetActive(false);
        if (SetHidingSpotButton) SetHidingSpotButton.gameObject.SetActive(IsWhiteSurvKing());

        // destroy all bushes
        for (int i = activeBushes.Count - 1; i >= 0; i--)
            if (activeBushes[i] != null) Destroy(activeBushes[i]);
        activeBushes.Clear();

        // optionally refill uses
        if (resetUses)
        {
            if (IsWhiteSurvKing())
            {
                bool hasUP = WhitePieces.GetComponentsInChildren<PieceController>()
                    .Any(p => p.gameObject.activeSelf && CleanName(p.name) == "UPSurvKing");
                remainingBushUses = hasUP ? 5 : 3;
            }
            else
            {
                remainingBushUses = 0;
            }
            UpdateBushUsesUI();
        }
    }
   #endregion
    ///////////////
    #region //SFX//
    public void PlayPlayerMoveSfx()
    {
        PlaySfx(PickRandom(sfxMoveToEmptyClips));
    }
    public void PlayPlayerCaptureSfx()
    {
        PlaySfx(PickRandom(sfxCaptureEnemyClips));
    }
    public void PlayCommandAttackSfx()
    {
        // reuse your normal player capture sound
        PlayPlayerCaptureSfx();
    }
    public void PlayCommandDefendSfx()
    {
        // reuse your normal player move sound
        PlayPlayerMoveSfx();
    }
    #endregion
    ///////////////
    #region //BMKING//
    private Coroutine _releaseCR;
    private GameObject dogGhost;
    [SerializeField] private float dogGhostAlpha = 0.45f;  // same as trap ghost
    [SerializeField] private float dogGhostZ = -0.49f; // render above board
    private readonly List<SpriteRenderer> dogGhostRenderers = new List<SpriteRenderer>();
    private static readonly Color GhostValid = new Color(1f, 1f, 1f, 0.45f);
    private static readonly Color GhostInvalid = new Color(1f, 0.4f, 0.4f, 0.20f);
    private bool _ghostLastValid = false;
    private int _ghostStableCount = 0;
    private Vector2Int _ghostLastCoord = new Vector2Int(int.MinValue, int.MinValue);
    public void ShowFirstOrderHub()
    {
        bool hasHunter = IsWhiteHunterB() || IsWhiteHunterBUP();
        // Main three buttons visible only if they’re usable now
        if (TrapOrderButton) TrapOrderButton.gameObject.SetActive(CanUseTrapsNow());
        if (CageOrderButton) CageOrderButton.gameObject.SetActive(CanReleaseNow());
        if (VetOrderButton) VetOrderButton.gameObject.SetActive(CanUseVetNow());

        // Hide sub-option panels
        if (ReleaseDoggosButton) ReleaseDoggosButton.gameObject.SetActive(false);
        if (ReleaseCancelButton) ReleaseCancelButton.gameObject.SetActive(false);
        if (TrapRootButton) TrapRootButton.gameObject.SetActive(false);
        if (TrapKillButton) TrapKillButton.gameObject.SetActive(false);
        if (TrapCancelButton) TrapCancelButton.gameObject.SetActive(false);
        if (VetHealButton) VetHealButton.gameObject.SetActive(false);
        if (VetCancelButton) VetCancelButton.gameObject.SetActive(false);
        isReleaseMode = false;
        isVetMenuOpen = false;
        isTrapPlacementMode = false;
    }
    int CountVets()
    {
        int c = 0;
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n == "VetQ") c++;
        }
        return c;
    }
    int CountVetsUP()
    {
        int c = 0;
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n == "VetQUP") c++;
        }
        return c;
    }
    bool HasAnyVetNow() => CountVets() + CountVetsUP() > 0;
    bool HasAnyVetUPNow() => CountVetsUP() > 0;
    void RecomputeVetUses(bool refill)
    {
        if (!HasAnyVetNow())
        {
            maxVetHeals = 0;
            remainingVetHeals = 0;
        }
        else
        {
            maxVetHeals = HasAnyVetUPNow() ? 2 : 1;
            remainingVetHeals = refill ? maxVetHeals : Mathf.Min(remainingVetHeals, maxVetHeals);
        }
        UpdateVetUI();
    }
    bool CanUseVetNow()
    {
        return WhiteTurn
            && !IsInShopPhase
            && HasAnyVetNow()
            && remainingVetHeals > 0
            && !isReleaseMode
            && !isTrapPlacementMode
            && !isHidingSpotMode
            && !isVetMenuOpen;   // don’t re-open while already open
    }
    public void UpdateVetUI()
    {
        bool hasVet = HasAnyVetNow();

        if (VetUsesText != null)
        {
            VetUsesText.gameObject.SetActive(hasVet);
            if (hasVet)
                VetUsesText.text = (maxVetHeals > 0)
                    ? $"Heals: {remainingVetHeals}/{maxVetHeals}"
                    : "Heals: 0/0";
        }
    }
    public void ShowVetOrder()
    {
        isVetMenuOpen = false;

        // Only show the main Vet button if we can use it right now.
        if (VetOrderButton) VetOrderButton.gameObject.SetActive(CanUseVetNow());

        if (VetHealButton) VetHealButton.gameObject.SetActive(false);
        if (VetCancelButton) VetCancelButton.gameObject.SetActive(false);
    }
    public void ShowVetOptions()
    {
        if (!HasAnyVetNow())
        {
            ShowVetOrder();
            return;
        }

        isVetMenuOpen = true;

        if (VetOrderButton) VetOrderButton.gameObject.SetActive(false);
        if (VetHealButton) { VetHealButton.gameObject.SetActive(true); VetHealButton.interactable = remainingVetHeals > 0; }
        if (VetCancelButton) VetCancelButton.gameObject.SetActive(true);

        // Hide other first-order menus while Vet options are open
        if (TrapOrderButton) TrapOrderButton.gameObject.SetActive(false);
        if (CageOrderButton) CageOrderButton.gameObject.SetActive(false);
        if (ReleaseDoggosButton) ReleaseDoggosButton.gameObject.SetActive(false);

        DeselectPiece();
    }
    public void OnVetCancel()
    {
        isVetMenuOpen = false;
        if (VetHealButton) VetHealButton.gameObject.SetActive(false);
        if (VetCancelButton) VetCancelButton.gameObject.SetActive(false);
        ShowFirstOrderHub();
    }
    public void OnVetHeal()
    {
        if (!HasAnyVetNow() || remainingVetHeals <= 0 || !WhiteTurn)
            return;

        int spawned = 0;

        while (VetReviveRegistry.Instance.TryPop(out PieceKind kind))
        {
            if (!prefabMap.TryGetValue(kind, out var prefab) || prefab == null)
            {
                DLog.EditorAndDev($"[VetQ] Missing prefab for {kind}");
                continue;
            }

            if (!TryGetNextVetSpawn(out Vector3 spawnWorld))
            {
                // put it back if you want
                VetReviveRegistry.Instance.RegisterCaptured(kind);
                break;
            }

            var go = Instantiate(prefab, WhitePieces.transform);
            go.transform.position = new Vector3(spawnWorld.x, spawnWorld.y, go.transform.position.z);
            go.SetActive(true);
            ShowBanditPopupOnPiece(go, "!");
            spawned++;
        }

        if (spawned == 0) { OnVetCancel(); return; }

        remainingVetHeals = Mathf.Max(remainingVetHeals - 1, 0);
        UpdateVetUI();
        isVetMenuOpen = false;
        ShowFirstOrderHub();
        EndTurn();
    }
    private int _vetSpawnCursor = 0;
    bool TryGetNextVetSpawn(out Vector3 world)
    {
        // Two ranks (r = 0, 1), eight files each (f = 0..7) => 16 slots
        for (int i = 0; i < 16; i++)
        {
            int idx = (_vetSpawnCursor + i) % 16;
            int rankOffset = idx / 8;    // 0 or 1
            int file = idx % 8;    // 0..7

            var coord = new Vector2Int(file, 0 + rankOffset); // 0..7, ranks 0 and 1 from MinCoord
                                                              
            world = ChessUtils.CoordToWorld(coord, -0.5f);

            if (!IsWithinBoardBounds(world)) continue;
            if (GetPieceOnPosition(world.x, world.y) != null) continue;

            _vetSpawnCursor = idx + 1; // next call continues
            return true;
        }
        world = Vector3.zero;
        return false;
    }
    void CacheDogGhostRenderers()
    {
        dogGhostRenderers.Clear();
        if (!dogGhost) return;
        dogGhostRenderers.AddRange(dogGhost.GetComponentsInChildren<SpriteRenderer>(true));
    }
    void SetDogGhostVisible(bool v)
    {
        for (int i = 0; i < dogGhostRenderers.Count; i++)
            dogGhostRenderers[i].enabled = v;
    }
    void TintDogGhostValid(bool valid)
    {
        var c = valid ? GhostValid : GhostInvalid;
        for (int i = 0; i < dogGhostRenderers.Count; i++)
            dogGhostRenderers[i].color = c;
    }
    int CountCagers()
    {
        int c = 0;
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n == "CageR") c++;
        }
        return c;
    }
    int CountCagersUP()
    {
        int c = 0;
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n == "CageRUP") c++;
        }
        return c;
    }
    bool HasAnyCagerNow()   => CountCagers() + CountCagersUP() > 0;
    bool HasAnyCagerUPNow() => CountCagersUP() > 0;
    void RecomputeReleaseUses(bool refill)
    {
        int baseC = CountCagers();
        int upC = CountCagersUP();
        maxReleaseUses = baseC * 2 + upC * 4;  // 2 per CageR, 4 per CageRUP
        remainingReleaseUses = refill
            ? maxReleaseUses
            : Mathf.Min(remainingReleaseUses, maxReleaseUses);
        UpdateReleaseUI();
    }
    bool CanReleaseNow()
    {
        return WhiteTurn
            && !IsInShopPhase
            && HasAnyCagerNow()
            && remainingReleaseUses > 0
            && !isReleaseMode
            && !isTrapPlacementMode  // don't overlap with traps UI
            && !isHidingSpotMode;    // don't overlap with bushes
    }
    public void UpdateReleaseUI()
    {
        bool hasCager = HasAnyCagerNow();
        if (AnimalsInCageText != null)
        {
            AnimalsInCageText.gameObject.SetActive(hasCager);
            if (hasCager)
                AnimalsInCageText.text = (maxReleaseUses > 0)
                    ? $"Doggos: {remainingReleaseUses}/{maxReleaseUses}"
                    : "Doggos: 0/0";
        }
        if (ReleaseCancelButton && !isReleaseMode)
            ReleaseCancelButton.gameObject.SetActive(false);
    }
    public void ShowCageOrder()
    {
        ShowFirstOrderHub();
    }
    public void ShowCageOptions()
    {
        isReleaseMode = false;
        DestroyDogGhost();                         // if a ghost was left hanging
        if (ReleaseCancelButton) ReleaseCancelButton.gameObject.SetActive(false);
        if (TrapOrderButton) TrapOrderButton.gameObject.SetActive(false);
        if (CageOrderButton) CageOrderButton.gameObject.SetActive(false);
        if (VetOrderButton) VetOrderButton.gameObject.SetActive(false);
        if (ReleaseDoggosButton)
        {
            ReleaseDoggosButton.gameObject.SetActive(true);
            ReleaseDoggosButton.interactable = CanReleaseNow(); // enable/disable instead of bouncing
        }
        if (ReleaseCancelButton) ReleaseCancelButton.gameObject.SetActive(true);
        DeselectPiece();
    }
    public void OnCancelReleaseOrOptions()
    {
        // If placing, exit placement first; then always return to MAIN.
        if (isReleaseMode) OnCancelRelease();
        ShowFirstOrderHub();
    }
    public void OnCancelRelease()
    {
        if (_releaseCR != null) { StopCoroutine(_releaseCR); _releaseCR = null; }
        if (!isReleaseMode) return;
        isReleaseMode = false;
        DestroyDogGhost();
        if (ReleaseCancelButton) ReleaseCancelButton.gameObject.SetActive(false);
        DLog.EditorAndDev("[CageR] Release mode cancelled.");
    }
    public void OnReleaseDoggos()
    {
        if (!CanReleaseNow())
        {
            DebugWhyCantRelease("OnReleaseDoggos");
            // stay in the options view; don't snap to main
            if (ReleaseDoggosButton) ReleaseDoggosButton.interactable = false;
            return;
        }
        placementsLeftThisActivation = HasAnyCagerUPNow() ? 2 : 1;
        if (_releaseCR != null) { StopCoroutine(_releaseCR); _releaseCR = null; } // safety
        _releaseCR = StartCoroutine(OrderReleasePlacement());
    }
    bool DebugWhyCantRelease(string ctx)
    {
        bool ok = true;
        if (!WhiteTurn) { DLog.EditorAndDev($"[{ctx}] blocked: not White turn."); ok = false; }
        if (IsInShopPhase) { DLog.EditorAndDev($"[{ctx}] blocked: in shop."); ok = false; }
        if (!HasAnyCagerNow()) { DLog.EditorAndDev($"[{ctx}] blocked: no cager alive."); ok = false; }
        if (remainingReleaseUses <= 0) { DLog.EditorAndDev($"[{ctx}] blocked: no remaining uses."); ok = false; }
        if (isReleaseMode) { DLog.EditorAndDev($"[{ctx}] blocked: already in release mode."); ok = false; }
        if (isTrapPlacementMode) { DLog.EditorAndDev($"[{ctx}] blocked: trap placement active."); ok = false; }
        if (isHidingSpotMode) { DLog.EditorAndDev($"[{ctx}] blocked: bush placement active."); ok = false; }
        return ok;
    }
    bool IsAdjacentToAnyCager(Vector2Int coord)
    {
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n != "CageR" && n != "CageRUP") continue;

            Vector2Int c = ChessUtils.WorldToCoord(t.position);
            if (Mathf.Abs(c.x - coord.x) <= 1 && Mathf.Abs(c.y - coord.y) <= 1 && !(c == coord))
                return true;
        }
        return false;
    }
    GameObject BuildDogGhostFromPrefab(GameObject prefab)
    {
        var g = Instantiate(prefab);

        // PieceController.Awake auto-parents to WhitePieces/BlackPieces — undo that so
        // the ghost stays at scene root and is invisible to GetPieceOnPosition.
        g.transform.SetParent(null, worldPositionStays: true);

        // park off-screen; consistent Z for previews
        g.transform.position = new Vector3(9999, 9999, dogGhostZ);

        // 1) VISUALS — semi-transparent & slightly above pieces (same idea as traps)
        foreach (var sr in g.GetComponentsInChildren<SpriteRenderer>(true))
        {
            var c = sr.color; c.a = dogGhostAlpha; sr.color = c;
            sr.sortingOrder += 1; // render above normal piece
        }

        // 2) PHYSICS — no collisions
        foreach (var col in g.GetComponentsInChildren<Collider2D>(true))
            col.enabled = false;

        // 3) INPUT — put whole hierarchy on Ignore Raycast so UI/events never “touch” it
        int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreRaycast >= 0)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = ignoreRaycast;
        }

        // 4) LOGIC — disable ALL behaviours so nothing updates the ghost (animators, piece scripts, etc.)
        //    (Keep SpriteRenderers enabled so it still renders)
        var animator = g.GetComponentInChildren<Animator>(true);
        if (animator) animator.enabled = false;

        foreach (var mb in g.GetComponentsInChildren<MonoBehaviour>(true))
        {
            // don’t disable the SpriteRenderer or Transform (they aren’t MonoBehaviours anyway)
            // but do disable any gameplay/FX scripts on the prefab
            mb.enabled = false;
        }

        // safety: make sure it won’t be picked up by any tag-based queries
        g.tag = "Untagged";

        return g;
    }
    void ShowDogGhost(bool show)
    {
        if (dogGhost) dogGhost.SetActive(show);
    }
    void MoveDogGhost(Vector3 worldPos)
    {
        if (dogGhost) dogGhost.transform.position = new Vector3(worldPos.x, worldPos.y, dogGhostZ);
    }
    void DestroyDogGhost()
    {
        if (dogGhost) Destroy(dogGhost);
        dogGhost = null;
    }
    IEnumerator OrderReleasePlacement()
    {
        isReleaseMode = true;
        if (ReleaseCancelButton) ReleaseCancelButton.gameObject.SetActive(true);
        if (ReleaseDoggosButton) ReleaseDoggosButton.gameObject.SetActive(false);

        DeselectPiece();

        // Avoid catching an already-held click
        yield return new WaitUntil(() => !Input.GetMouseButton(0));

        if (remainingReleaseUses <= 0 || placementsLeftThisActivation <= 0)
        {
            DLog.EditorAndDev("[CageR] Preflight failed: no uses or placements.");
            isReleaseMode = false;
            if (ReleaseCancelButton) ReleaseCancelButton.gameObject.SetActive(false);
            ShowCageOptions();
            yield break;
        }

        // Build/prepare ghost
        DestroyDogGhost();
        dogGhost = BuildDogGhostFromPrefab(HdogPawnPrefab);
        CacheDogGhostRenderers();
        SetDogGhostVisible(true);     // control visibility via renderers per-frame
        TintDogGhostValid(false);     // start as invalid until evaluated

        _ghostLastValid = false;
        _ghostStableCount = 0;
        _ghostLastCoord = new Vector2Int(int.MinValue, int.MinValue);

        while (isReleaseMode)
        {
            // Mouse -> board coord + snapped world
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = -0.5f;
            Vector2Int coord = ChessUtils.WorldToCoord(mouseWorld);
            Vector3 snap = ChessUtils.CoordToWorld(coord, -0.5f);

            bool overUI = (UnityEngine.EventSystems.EventSystem.current != null) &&
                          UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

            // Board bounds check
            bool onBoard = IsWithinBoardBounds(snap);

            // Preview validity (UI is not considered here—only for click gate)
            bool ghostValidNoUI =
                onBoard &&
                GetPieceOnPosition(snap.x, snap.y) == null &&
                IsAdjacentToAnyCager(coord);

            // Move ghost when grid cell changes
            if (coord != _ghostLastCoord)
            {
                _ghostLastCoord = coord;
                MoveDogGhost(snap);
            }

            // Show ghost only when over the board and not over UI
            SetDogGhostVisible(onBoard && !overUI);

            // Debounce validity for tint stability
            if (ghostValidNoUI == _ghostLastValid)
            {
                _ghostStableCount = Mathf.Min(_ghostStableCount + 1, 3);
            }
            else
            {
                _ghostStableCount = 0;
                _ghostLastValid = ghostValidNoUI;
            }

            if (_ghostStableCount >= 2)
                TintDogGhostValid(_ghostLastValid);

            // Left-click to place (must be on board, not over UI, and valid)
            if (Input.GetMouseButtonDown(0) && !overUI && onBoard)
            {
                if (!ghostValidNoUI)
                {
                    // Ignore clicks while invalid
                    yield return null;
                    continue;
                }

                if (HdogPawnPrefab == null)
                {
                    DLog.EditorAndDev("[CageR] HdogPawnPrefab not assigned!");
                    DestroyDogGhost();
                    if (ReleaseCancelButton) ReleaseCancelButton.gameObject.SetActive(false);
                    ShowCageOptions();
                    yield break;
                }

                // Place the Hdog on the board
                GameObject dog = Instantiate(HdogPawnPrefab, snap, Quaternion.identity, WhitePieces.transform);
                dog.name = "HdogPawnTEMP";
                dog.tag = "White";
                FindObjectOfType<GameController>()?.RegisterDogRelease(isWhite: true);

                remainingReleaseUses--;
                placementsLeftThisActivation--;
                UpdateReleaseUI();

                if (placementsLeftThisActivation <= 0 || remainingReleaseUses <= 0)
                {
                    isReleaseMode = false;
                    DestroyDogGhost();
                    if (ReleaseCancelButton) ReleaseCancelButton.gameObject.SetActive(false);
                    ShowFirstOrderHub();// back to Trap + Cage
                    EndTurn();
                    yield break;
                }
            }

            // Right-click / ESC to cancel without spending turn
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                DestroyDogGhost();
                OnCancelReleaseOrOptions();
                yield break;
            }

            yield return null;
        }
    }
    int CountHunters()
    {
        int c = 0;
        foreach (Transform t in WhitePieces.transform)
        {
            if (!t.gameObject.activeSelf) continue;
            string n = CleanName(t.name);
            if (n == "HunterB" || n == "HunterBUP") c++;
        }
        return c;
    }
    void RecomputeTrapUses(bool refill)
    {
        maxTrapUses = 2 * CountHunters();
        if (refill) remainingTrapUses = maxTrapUses;
        else remainingTrapUses = Mathf.Min(remainingTrapUses, maxTrapUses);
        UpdateTrapUsesUI();
    }
    bool CanUseTrapsNow()
    {
        return WhiteTurn
            && !IsInShopPhase
            && remainingTrapUses > 0
            && (IsWhiteHunterB() || IsWhiteHunterBUP())
            && !isTrapPlacementMode; // no re-entry while already placing
    }
    bool IsWhiteHunterB()
    {
        foreach (Transform piece in WhitePieces.transform)
        {
            if (!piece.gameObject.activeSelf) continue;
            string n = CleanName(piece.name);
            if (n == "HunterB") return true;
        }
        return false;
    }
    bool IsWhiteHunterBUP()
    {
        foreach (Transform piece in WhitePieces.transform)
        {
            if (!piece.gameObject.activeSelf) continue;
            string n = CleanName(piece.name);
            if (n == "HunterBUP") return true;
        }
        return false;
    }
    bool IsTrapOnTile(Vector3 worldPos)
    {
        // compare by grid coord so tiny float diffs don't matter
        Vector2Int target = ChessUtils.WorldToCoord(worldPos);

        for (int i = 0; i < activeRootTraps.Count; i++)
        {
            var t = activeRootTraps[i];
            if (t && ChessUtils.WorldToCoord(t.transform.position) == target)
                return true;
        }
        for (int i = 0; i < activeKillTraps.Count; i++)
        {
            var t = activeKillTraps[i];
            if (t && ChessUtils.WorldToCoord(t.transform.position) == target)
                return true;
        }
        return false;
    }
    public void UpdateTrapUsesUI()
    {
        bool hasHunter = IsWhiteHunterB() || IsWhiteHunterBUP();
        if (TrapUsesText != null)
        {
            TrapUsesText.gameObject.SetActive(hasHunter);
            if (hasHunter)
            {
                // e.g. "Traps: 3/6"
                TrapUsesText.text = (maxTrapUses > 0)
                    ? $"traps: {remainingTrapUses}/{maxTrapUses}"
                    : "traps: 0/0";
            }
        }
        if (TrapOrderButton) TrapOrderButton.gameObject.SetActive(CanUseTrapsNow());
    }
    public void ShowTrapOrder()
    {
        ShowFirstOrderHub();
    }
    public void ShowTrapOptions()
    {
        if (!CanUseTrapsNow()) { ShowFirstOrderHub(); return; }
        if (TrapOrderButton) TrapOrderButton.gameObject.SetActive(false);
        if (VetOrderButton) VetOrderButton.gameObject.SetActive(false);
        if (CageOrderButton) CageOrderButton.gameObject.SetActive(false);
        if (TrapRootButton) TrapRootButton.gameObject.SetActive(true);
        if (TrapKillButton) TrapKillButton.gameObject.SetActive(IsWhiteHunterBUP());
        if (TrapCancelButton) TrapCancelButton.gameObject.SetActive(true);
        ReleaseDoggosButton.gameObject.SetActive(false);
        DeselectPiece();
    }
    void SetTrapButtonsForPlacement(bool placing)
    {
        // During placement: hide order/options, show only Cancel
        if (TrapOrderButton) TrapOrderButton.gameObject.SetActive(!placing);
        if (TrapRootButton) TrapRootButton.gameObject.SetActive(!placing);
        if (TrapKillButton) TrapKillButton.gameObject.SetActive(!placing || IsWhiteHunterBUP());
        if (TrapCancelButton) TrapCancelButton.gameObject.SetActive(placing);

        // also lock clicks on any that remain visible
        if (TrapOrderButton) TrapOrderButton.interactable = !placing;
        if (TrapRootButton) TrapRootButton.interactable = !placing;
        if (TrapKillButton) TrapKillButton.interactable = !placing;
    }
    GameObject BuildGhostFromPrefab(GameObject prefab)
    {
        var g = Instantiate(prefab);
        g.transform.position = new Vector3(9999, 9999, trapGhostZ); // park off-screen
                                                                    // make semi-transparent & ignore raycasts
        foreach (var sr in g.GetComponentsInChildren<SpriteRenderer>(true))
        {
            var c = sr.color; c.a = trapGhostAlpha; sr.color = c;
            sr.sortingOrder += 1; // render above normal trap if needed
        }
        // ensure it doesn't interact
        foreach (var col in g.GetComponentsInChildren<Collider2D>(true))
            col.enabled = false;
        return g;
    }
    void ShowTrapGhost(bool show)
    {
        if (trapGhost) trapGhost.SetActive(show);
    }
    void MoveTrapGhost(Vector3 worldPos)
    {
        if (trapGhost) trapGhost.transform.position = new Vector3(worldPos.x, worldPos.y, trapGhostZ);
    }
    void DestroyTrapGhost()
    {
        if (trapGhost) Destroy(trapGhost);
        trapGhost = null;
    }
    public void OnTrapRoot()
    {
        if (!CanUseTrapsNow()) return;
        _selectedTrapType = TrapType.Root;
        StartCoroutine(OrderTrapPlacement());
    }
    public void OnTrapKill()
    {
        if (!CanUseTrapsNow() || !IsWhiteHunterBUP()) return;
        _selectedTrapType = TrapType.Kill;
        StartCoroutine(OrderTrapPlacement());
    }
    public void OnCancelTrapMode()
    {
        isTrapPlacementMode = false;
        DestroyTrapGhost();
        SetTrapButtonsForPlacement(false);
        ShowFirstOrderHub();
        CageOrderButton.gameObject.SetActive(CanReleaseNow());
    }
    IEnumerator OrderTrapPlacement()
    {
        isTrapPlacementMode = true;
        SetTrapButtonsForPlacement(true);   // hide options, show only Cancel
        // Build ghost based on selected trap type
        var sourcePrefab = (_selectedTrapType == TrapType.Root) ? RootTrapPrefab : KillTrapPrefab;
        DestroyTrapGhost();
        trapGhost = BuildGhostFromPrefab(sourcePrefab);
        ShowTrapGhost(false);
        yield return new WaitUntil(() => !Input.GetMouseButton(0));
        while (isTrapPlacementMode)
        {
            // Update ghost every frame
            Vector3 clickWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            clickWorld.z = -0.5f;
            Vector2Int coord = ChessUtils.WorldToCoord(clickWorld);
            Vector3 snappedPos = ChessUtils.CoordToWorld(coord, -0.5f);
            bool valid =
                IsWithinBoardBounds(snappedPos) &&
                GetPieceOnPosition(snappedPos.x, snappedPos.y) == null &&
                !IsTrapOnTile(snappedPos) &&
                (UnityEngine.EventSystems.EventSystem.current == null ||
                 !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject());
            if (valid)
            {
                MoveTrapGhost(snappedPos);
                ShowTrapGhost(true);
            }
            else
            {
                ShowTrapGhost(false);
            }
            // Place on click only if valid
            if (valid && Input.GetMouseButtonDown(0))
            {
                if (remainingTrapUses <= 0)
                {
                    DLog.EditorAndDev("No trap uses left.");
                    break;
                }
                if (_selectedTrapType == TrapType.Root)
                {
                    var trap = Instantiate(RootTrapPrefab, snappedPos, Quaternion.identity);
                    activeRootTraps.Add(trap);
                }
                else
                {
                    var trap = Instantiate(KillTrapPrefab, snappedPos, Quaternion.identity);
                    activeKillTraps.Add(trap);
                }
                remainingTrapUses--;
                UpdateTrapUsesUI();
                isTrapPlacementMode = false;
                DestroyTrapGhost();
                SetTrapButtonsForPlacement(false); // restore buttons
                ShowFirstOrderHub();                  // go back to the main "Set Traps" button
                yield break;
            }
            // Right-click (or Escape) to cancel quickly
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                break;
            }
            yield return null;
        }
        // Cleanup if cancelled or exited without placing
        isTrapPlacementMode = false;
        DestroyTrapGhost();
        SetTrapButtonsForPlacement(false);
        ShowFirstOrderHub();
        ShowFirstOrderHub();
    }
    public void ClearRootTraps(bool resetUses = false)
    {
        isTrapPlacementMode = false;
        // hide options, show main button if hunter exists
        ShowFirstOrderHub();
        for (int i = activeRootTraps.Count - 1; i >= 0; i--)
            if (activeRootTraps[i] != null) Destroy(activeRootTraps[i]);
        activeRootTraps.Clear();

        for (int i = activeKillTraps.Count - 1; i >= 0; i--)
            if (activeKillTraps[i] != null) Destroy(activeKillTraps[i]);
        activeKillTraps.Clear();
        if (resetUses)
        RecomputeTrapUses(refill: true);
        else
        UpdateTrapUsesUI();
    }
    public bool TryTriggerRootTrapAt(Vector3 worldTarget, PieceController mover)
    {
        // Only trigger if mover just ended on the tile and it’s an enemy to White
        if (mover == null || mover.tag != "Black") return false;          // traps are placed during White turn
        if (mover.IsKing) return false;                                    // kings ignore traps

        // match by board coord
        Vector2Int target = ChessUtils.WorldToCoord(worldTarget);
        for (int i = 0; i < activeRootTraps.Count; i++)
        {
            var t = activeRootTraps[i];
            if (!t) continue;
            if (ChessUtils.WorldToCoord(t.transform.position) == target)
            {
                // trigger: root for 1 full turn of the trapped side
                mover.ApplyRoot(2);
                Destroy(t);
                activeRootTraps.RemoveAt(i);
                DLog.EditorAndDev($"Root trap triggered on {mover.name} for 1 turn.");
                return true;
            }
        }
        return false;
    }
    public bool TryTriggerKillTrapAt(Vector3 worldTarget, PieceController mover)
    {
        // Only Black pieces (enemy). Don't kill kings.
        if (mover == null || mover.tag != "Black") return false;
        if (mover.IsKing) return false;

        Vector2Int target = ChessUtils.WorldToCoord(worldTarget);
        for (int i = 0; i < activeKillTraps.Count; i++)
        {
            var t = activeKillTraps[i];
            if (!t) continue;
            if (ChessUtils.WorldToCoord(t.transform.position) == target)
            {
                // "Destroy" the mover like a capture
                mover.gameObject.SetActive(false);
                LastMoveCaptured = true;
                Destroy(t);
                activeKillTraps.RemoveAt(i);
                skipNextAICallToEndTurn = true;
                DeselectPiece();
                EndTurn();
                DLog.EditorAndDev($"Kill trap triggered: {mover.name} removed.");
                return true;
            }
        }
        return false;
    }
    public int GetActiveHdogCount(string tag)
    {
        int count = 0;
        foreach (var pc in GameObject.FindObjectsOfType<PieceController>())
        {
            if (pc == null) continue;
            if (!pc.gameObject.activeInHierarchy) continue;
            if (pc.tag != tag) continue;

            // Matches both Hdog and UPHdog naming
            if (pc.name.Contains("Hdog"))
                count++;
        }
        return count;
    }
    public int BattleStartHdogsWhite { get; private set; } = 0;
    public int BattleStartHdogsBlack { get; private set; } = 0;
    // Call this at the start of each battle AFTER the board/pieces are activated.
    public void SnapshotBattleStartHdogs()
    {
        BattleStartHdogsWhite = GetActiveHdogCount("White");
        BattleStartHdogsBlack = GetActiveHdogCount("Black");
    }
    public int GetUPAlphaRange(string tag)
    {
        int current = GetActiveHdogCount(tag);
        int floor = (tag == "White") ? BattleStartHdogsWhite : BattleStartHdogsBlack;
        return Mathf.Max(floor, current);
    }
    #endregion
    ///////////////
    #region //CLICKS//
    void HandlePieceClick(GameObject clicked)
    {
        if (isHidingSpotMode) return;
        if (ForfeitConfirmUI.InputLocked) return;
        if (attackChosenPawn != null || isAttackSelectingPawn)
        {
            if (attackChosenPawn == null && isAttackSelectingPawn)
            {
                var pc = clicked.GetComponent<PieceController>();
                if (pc != null && pc.tag == "White" && IsPawn(pc))
                {
                    SelectedPiece = clicked;
                }
            }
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
        if (defendChosenPawn != null)
        {
            var pc = clicked.GetComponent<PieceController>();

            // allow switching to a different white pawn during defend mode
            if (pc != null && pc.tag == "White" && IsPawn(pc))
            {
                if (defendChosenPawn != pc)
                {
                    defendChosenPawn = pc;
                    PlaySfx(PickRandom(sfxSelectFriendlyClips));
                    DLog.EditorAndDev("Defend pawn changed to: " + pc.name);
                }

                SelectedPiece = null;
                return;
            }
        }
        if (isDefendSelectingPawn)
        {
            var pc = clicked.GetComponent<PieceController>();
            if (pc != null && pc.tag == "White" && IsPawn(pc))
            {
                SelectedPiece = clicked;
            }
            return;
        }
        if (SelectedPiece == null)
        {
            SelectPiece(clicked);
            return;
        }
        if (clicked == SelectedPiece)
        {
            DeselectPiece();
            return;
        }
        if (clicked.tag == SelectedPiece.tag)
        {
            SelectPiece(clicked);
            return;
        }
        GameObject captured = clicked;
        var mover = SelectedPiece.GetComponent<PieceController>();
        Vector3 dest = clicked.transform.position;
        int blackBefore = CountActivePieces(BlackPieces.transform);
        bool moved = mover.MovePiece(dest);
        int blackAfter = CountActivePieces(BlackPieces.transform);
        if (moved)
        {
            PlaySfx(PickRandom(sfxCaptureEnemyClips));
            StartCoroutine(PlayLandFXNearArrival(mover, dest));
            TryQueueDeathrattleOnWhiteCapture(dest, blackBefore, blackAfter, captured);
            QueueDurableRespawnForCapturedBlack(captured);
        }
    }
    public void SelectPiece(GameObject piece)
    {
        if (ForfeitConfirmUI.InputLocked) return;
        if (IsInShopPhase) return;

        bool blackPlayerTurn = !WhiteTurn && !BlackIsAI;

        if (isAttackSelectingPawn)
        {
            // Attack-pawn picking mode: don't show move highlights at all
            if (attackChosenPawn != null)
            {
                // already picked the attack pawn - ignore further selections
                return;
            }

            // Only allow selection of White pawns
            var pc = piece.GetComponent<PieceController>();
            if (pc != null && pc.tag == "White" && IsPawn(pc))
            {
                DeselectPiece();
                SelectedPiece = piece;
            }
            return;
        }
        
        string CleanPieceName(string name)
        {
            // Remove everything from first '(' onward
            int parenIndex = name.IndexOf('(');
            if (parenIndex >= 0)
                name = name.Substring(0, parenIndex);

            return name.Trim();
        }

        // Base IlluDecoy is not selectable by the player (UP version is)
        if (piece.name.Contains("IlluDecoy") && !piece.name.Contains("UP")) return;

        if ((piece.tag == "White" && WhiteTurn) ||
            (piece.tag == "Black" && blackPlayerTurn))
        {
            DeselectPiece();
            SelectedPiece = piece;
            var sr = piece.GetComponent<SpriteRenderer>();
            sr.color = Color.yellow;
            PlaySfx(PickRandom(sfxSelectFriendlyClips));
            PlayLandFXAt(piece.transform.position);
            var p = piece.transform.position;
            piece.transform.position = new Vector3(p.x, p.y, p.z); // -1 z changed
            ShowMoveHighlights();

            // Show tooltip if available
            var pc = piece.GetComponent<PieceController>();
            if (pc != null && TooltipUI != null)
            {
                string cleanedName = CleanPieceName(pc.name);
                var info = TooltipInfoList.FirstOrDefault(i => cleanedName == i.Keyword);
                if (info != null)
                    TooltipUI.ShowTooltip(info.Sprite, info.Description);
                else
                    TooltipUI.HideTooltip();
            }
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
    public void ClearMoveHighlights()
    {
        foreach (var h in moveHighlights)
            Destroy(h);
        moveHighlights.Clear();
    }
    void PlayLandFXAt(Vector3 worldPos)
    {
        if (LandFXPrefab == null) return;

        // Apply offset
        Vector3 posWithOffset = new Vector3(
            worldPos.x + LandFXOffset.x,
            worldPos.y + LandFXOffset.y,
            LandFXZ
        );

        // get or create
        GameObject fx = _landFxPool.Count > 0 ? _landFxPool.Dequeue() : Instantiate(LandFXPrefab);
        fx.transform.position = posWithOffset;
        fx.SetActive(true);

        // trigger animation if Animator is present
        var anim = fx.GetComponent<Animator>();
        if (anim != null) anim.SetTrigger("Land");

        StartCoroutine(ReturnLandFX(fx, LandFXLifetime));
    }
    IEnumerator ReturnLandFX(GameObject fx, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (fx != null)
        {
            fx.SetActive(false);
            _landFxPool.Enqueue(fx);
        }
    }
    IEnumerator PlayLandFXWhenStopped(PieceController pc, Vector3 destWorld)
    {
        if (pc == null) yield break;
        // Wait until movement begins (in case MovePiece is instant)
        yield return null;
        // Wait while moving
        while (pc != null && pc.IsMoving())
            yield return null;

        // Snap Z to board layer and play once
        destWorld.z = LandFXZ;
        PlayLandFXAt(destWorld);
    }
    IEnumerator PlayLandFXNearArrival(PieceController pc, Vector3 destWorld)
    {
        if (pc == null) yield break;

        // Wait 1 frame so movement can begin
        yield return null;

        if (MinLeadDelay > 0f) yield return new WaitForSeconds(MinLeadDelay);

        // Wait until close enough to the destination OR movement ends (fallback)
        while (pc != null && pc.IsMoving())
        {
            float dist = Vector3.Distance(pc.transform.position, destWorld);
            if (dist <= LandFXLeadDistance) break;
            yield return null;
        }

        // Play slightly before the final snap/stop
        PlayLandFXAt(destWorld);
    }
    #endregion
    ///////////////
    #region //AI//    
    public string GenerateCurrentFEN()
    {
        // rank, file
        char?[,] grid = new char?[8, 8];

        // --- helpers ---
        bool TryWorldToBoard(Vector3 p, out int file, out int rank)
        {
            file = Mathf.RoundToInt(p.x - ChessUtils.MinCoord);
            rank = Mathf.RoundToInt(p.y - ChessUtils.MinCoord);
            return file >= 0 && file < 8 && rank >= 0 && rank < 8;
        }

        void PlacePiece(Transform t)
        {
            if (!t.gameObject.activeSelf) return;

            if (!TryWorldToBoard(t.position, out int f, out int r))
            {
                DLog.EditorAndDev($"FEN: {t.name} at {t.position} is off-board skipped.");
                return;
            }
            var pc = t.GetComponent<PieceController>();
            if (pc == null)
            {
                DLog.EditorAndDev($"FEN: {t.name} has no PieceController skipped.");
                return;
            }
            char code;
            try
            {
                code = GetFENCode(pc);
            }
            catch (System.Exception ex)
            {
                DLog.EditorAndDev($"FEN: Unrecognized piece “{pc.name}” {ex.Message} skipped.");
                return;
            }
            if (!IsAllowedFenPiece(code))
            {
                DLog.EditorAndDev($"FEN: Mapper returned invalid code '{code}' for {pc.name} skipped.");
                return;
            }
            if (grid[r, f] != null)
            {
                DLog.EditorAndDev($"FEN: Square conflict at {f},{r} overwriting {grid[r, f]} with {code}.");
            }
            grid[r, f] = code;
        }
        // --- end helpers ---

        foreach (Transform t in WhitePieces.transform) PlacePiece(t);
        foreach (Transform t in BlackPieces.transform) PlacePiece(t);

        var sb = new StringBuilder(64);
        for (int r = 7; r >= 0; r--)
        {
            int empty = 0;
            for (int f = 0; f < 8; f++)
            {
                var c = grid[r, f];
                if (c == null) { empty++; }
                else
                {
                    if (empty > 0) { sb.Append(empty); empty = 0; }
                    sb.Append(c.Value);
                }
            }
            if (empty > 0) sb.Append(empty);
            if (r > 0) sb.Append('/');
        }

        sb.Append(WhiteTurn ? " w " : " b ");
        sb.Append("- - 0 1");
        return sb.ToString();
    }
    char GetFENCode(PieceController pc)
    {
        string type = pc.GetComponent<PieceType>()?.TypeName;
        bool white = pc.tag == "White";

        if (type == "Pawn") return white ? 'P' : 'p';
        if (type == "Rook") return white ? 'R' : 'r';
        if (pc.name.Contains("CavalryKUP")) return white ? 'J' : 'j';
        if (type == "WHorsenK" || pc.name.Contains("WHorsenK")) return white ? 'E' : 'e';
        if (type == "Knight" && !pc.name.Contains("CavalryKUP")) return white ? 'N' : 'n';
        if (type == "Bishop") return white ? 'B' : 'b';
        if (type == "Queen") return white ? 'Q' : 'q';
        if (type == "King" || pc.name.Contains("King")) return white ? 'K' : 'k';
        

        throw new System.NotSupportedException($"No FEN mapping for “{type}”");
        throw new System.NotSupportedException($"No FEN mapping for “{pc.name}”");
    }
    private bool IsAllowedFenPiece(char code)
    {
        // Base letters if engine not ready
        const string baseAllowed = "prnbqkPRNBQK";

        if (StockfishAI == null)
            return baseAllowed.IndexOf(code) >= 0;

        // Ask engine client for full set (base + custom from variants.ini)
        var allowed = StockfishAI.GetAllowedFenLetters();
        return allowed.Contains(code);
    }
    public int GetPieceValue(GameObject go)
    {
        if (go.name.Contains("Pawn")) return 1;
        if (go.name.Contains("Knight")) return 3;
        if (go.name.Contains("Bishop")) return 3;
        if (go.name.Contains("Rook")) return 5;
        if (go.name.Contains("Queen")) return 9;
        //kings
        if (go.name == "JesterKing") return 7;
        if (go.name == "CommandKing") return 7;
        if (go.name.Contains("UPCommandKing")) return 12;
        if (go.name.Contains("UPSorcKing")) return 11;
        if (go.name.Contains("SorcKing")) return 7;
        if (go.name.Contains("SurvKing")) return 7;
        if (go.name.Contains("UPSurvKing")) return 12;
        if (go.name.Contains("ArtiKing")) return 12;
        if (go.name == "WarKing") return 12;
        if (go.name.Contains("UPWarKing")) return 15;
        if (go.name.Contains("NecroKing")) return 12;
        if (go.name.Contains("GodKing")) return 12;
        if (go.name.Contains("DuduKing")) return 12;
        if (go.name.Contains("BmKing")) return 12;
        if (go.name.Contains("BmKingUP")) return 15;
        //pawns
        if (go.name.Contains("ArcherP")) return 2;
        if (go.name.Contains("SpearP")) return 2;
        if (go.name.Contains("GuardP")) return 2;
        if (go.name.Contains("ShieldWP")) return 2;
        if (go.name.Contains("RoyalP")) return 2;
        if (go.name.Contains("ScavP")) return 2;
        if (go.name.Contains("TestSubjP")) return 1;
        if (go.name.Contains("SlaveP")) return 2;
        if (go.name.Contains("DevotP")) return 1;
        if (go.name.Contains("AmbushP")) return 2;
        if (go.name.Contains("WolfP")) return 2;
        if (go.name.Contains("HdogP")) return 2;
        if (go.name.Contains("AlphaP")) return 2;
        if (go.name.Contains("AssaP")) return 2;
        if (go.name.Contains("BaitP")) return 2;
        if (go.name.Contains("BerP")) return 2;
        if (go.name.Contains("BulP")) return 2;
        if (go.name.Contains("OathP")) return 2;
        if (go.name.Contains("SkirmP")) return 2;
        if (go.name.Contains("ThiefP")) return 2;
        if (go.name.Contains("illuP")) return 2;
        if (go.name.Contains("UPilluP")) return 2;
        if (go.name.Contains("CrysP")) return 2;
        if (go.name.Contains("UPCrysP")) return 2;
        //knights
        if (go.name == "CavalryK") return 4;
        if (go.name.Contains("CavalryKUP")) return 6;
        if (go.name.Contains("CptK")) return 4;
        if (go.name == "WardKnight") return 4;
        if (go.name.Contains("WardKnightUP")) return 8;
        if (go.name == "KGuardK") return 4;
        if (go.name.Contains("KGuardKUP")) return 8;
        if (go.name == "KEmmisK") return 4;
        if (go.name.Contains("KEmmisKUP")) return 8;
        if (go.name.Contains("DkK")) return 4;
        if (go.name.Contains("TemplarK")) return 5;
        if (go.name.Contains("CentK")) return 5;
        if (go.name == "WHorsenK") return 4;
        if (go.name.Contains("WHorsenKUP")) return 9;
        if (go.name.Contains("EscKUP")) return 8;
        if (go.name.Contains("EscK")) return 4;
        if (go.name.Contains("PilKUP")) return 8;
        if (go.name.Contains("PilK")) return 4;
        if (go.name.Contains("SaKUP")) return 8;
        if (go.name.Contains("SavK")) return 4;
        if (go.name.Contains("ShocKUP")) return 8;
        if (go.name.Contains("ShocK")) return 4;
        //bishops
        if (go.name.Contains("ElepB")) return 4;
        if (go.name == "MahoB") return 4;
        if (go.name.Contains("MahoBUP")) return 7;
        if (go.name.Contains("EngiB")) return 6;
        if (go.name.Contains("UPFusiB")) return 6;
        if (go.name.Contains("UPFireMB")) return 7;
        if (go.name.Contains("UPFrostMB")) return 7;
        if (go.name.Contains("UPThundMB")) return 7;
        if (go.name.Contains("FireMB")) return 5;
        if (go.name.Contains("FrostMB")) return 5;
        if (go.name.Contains("ThundMB")) return 5;
        if (go.name.Contains("NecroB")) return 5;
        if (go.name.Contains("ArcbB")) return 5;
        if (go.name.Contains("HopBUP")) return 6;
        if (go.name.Contains("HopB")) return 4;
        if (go.name.Contains("SurBUP")) return 6;
        if (go.name.Contains("SurB")) return 4;
        if (go.name.Contains("HunterBUP")) return 6;
        if (go.name.Contains("HunterB")) return 4;
        //rooks
        if (go.name.Contains("WallR")) return 6;
        if (go.name.Contains("WTowR")) return 6;
        if (go.name.Contains("CanonR")) return 8;
        if (go.name.Contains("SiegeTR")) return 7;
        if (go.name.Contains("UPLeylineR")) return 9;
        if (go.name.Contains("LeylineR")) return 7;
        if (go.name.Contains("DgateR")) return 7;
        if (go.name.Contains("GraveR")) return 7;
        if (go.name.Contains("TempR")) return 7;
        if (go.name == "CamoufR") return 5;
        if (go.name.Contains("CamoufRUP")) return 9;
        if (go.name.Contains("BearR")) return 7;
        if (go.name == "CageR") return 5;
        if (go.name.Contains("CageRUP")) return 10;
        //queens
        if (go.name == "Vizier") return 10;
        if (go.name.Contains("VizierUP")) return 12;
        if (go.name.Contains("DemoQ")) return 12;
        if (go.name.Contains("SaintesQ")) return 9;
        if (go.name.Contains("HuntresQ")) return 10;
        if (go.name.Contains("LionQ")) return 11;
        if (go.name == "VetQ") return 10;
        if (go.name.Contains("VetQUP")) return 15;
        if (go.name.Contains("ArchmQUP")) return 13;
        if (go.name.Contains("ArchmQ")) return 11;

        return 0;
    }
    IEnumerator DoAIMove()
    {
        const int MAX_AI_RETRIES = 10;
        int aiRetries = 0;
        var bannedMoves = new HashSet<string>(); // persists across retries so we never re-pick a failed move
        skipNextAICallToEndTurn = false;
        yield return new WaitUntil(() => !AnyPiecesMoving());
        while (true)
        {
            // 1) Truthful, in-sync FEN
            StartingFEN = GenerateCurrentFEN();
            StockfishAI.ApplyVariantForBoard(this, fenToSync: StartingFEN, moveHistory: null);
            // 2) Restrict engine to moves that obeyUnity rules (bush/shield etc.)
            var allowed = BuildAllowedBlackMoves();
            if (allowed.Count == 0)
            {
                DLog.EditorAndDev("Black has no legal replies—game over.");
                Checkmate(); // or stalemate
                yield break;
            }
            allowed = StockfishAI.FilterMovesEngineLegal(StartingFEN, allowed);
            if (allowed.Count == 0)
            {
                DLog.EditorAndDev("No engine-legal replies from this FEN—game over.");
                Checkmate(); // or stalemate
                yield break;
            }
            // Strip any moves that failed in a previous iteration (e.g. stealth captures)
            allowed.RemoveAll(m => bannedMoves.Contains(m));
            if (allowed.Count == 0)
            {
                DLog.EditorAndDev("[DoAIMove] All available moves were banned — ending turn.");
                EndTurn();
                yield break;
            }
            // 3) Ask Stockfish (restricted search)
            string best;
            try
            {
                best = StockfishAI.GetBestMove("", StartingFEN, allowed, depth: null, movetimeMs: null); // searchmoves
            }
            catch (System.Exception ex)
            {
                DLog.EditorAndDev($"Stockfish exception: {ex.Message}");
                EndTurn();
                yield break;
            }
            if (string.IsNullOrEmpty(best) || best == "(none)")
            {
                DLog.EditorAndDev("Black has no legal replies—game over.");
                Checkmate();
                yield break;
            }
            // 4) Parse UCI (handle promotion like e7e8q)
            string coreUci = best.Length >= 4 ? best.Substring(0, 4) : best; // e7e8q -> e7e8
            string fromSq = best.Substring(0, 2);
            string toSq = best.Substring(2, 2);
            char promo = (best.Length >= 5) ? char.ToLowerInvariant(best[4]) : '\0';
            var fromT = FindByUCI(BlackPieces.transform, fromSq);
            if (fromT == null)
            {
                aiRetries++;
                bannedMoves.Add(best);
                DLog.EditorAndDev($"[DoAIMove] Engine said {fromSq}->{toSq} but no Black piece on {fromSq}; banning move, retry #{aiRetries}");
                if (aiRetries >= MAX_AI_RETRIES)
                {
                    DLog.EditorAndDev($"[DoAIMove] Too many failures on FEN {StartingFEN}");
                    EndTurn();
                    yield break;
                }
                yield return null;
                continue;
            }
            var pc = fromT.GetComponent<PieceController>();
            var coords = ChessUtils.UCIToCoords(coreUci);
            var target = ChessUtils.CoordToWorld(coords[1], fromT.position.z);
            // 5) Final safety check (shape + king safety)
            bool pseudoLegal = pc.ValidateMovement(fromT.position, target, out _, true);
            bool kingSafe = !LeavesOwnKingInCheck(fromT, target);
            if (!pseudoLegal || !kingSafe)
            {
                DLog.EditorAndDev($"[DoAIMove] Engine returned illegal/unsafe move {best}, banning and retrying…");
                bannedMoves.Add(best);
                yield return null;
                continue;
            }

            if (EnableAIFX)
            PlayLandFXAt(fromT.position);
            // 6) Execute the move
            Transform enemyRoot = (pc.tag == "White") ? BlackPieces.transform : WhitePieces.transform;
            GameObject capturedBeforeMove = GetPieceOnPosition(target.x, target.y);
            int enemyBefore = CountActivePieces(enemyRoot);
            bool moved = pc.MovePiece(target);
            int enemyAfter = CountActivePieces(enemyRoot);
            bool didCapture = enemyAfter < enemyBefore;
            if (moved && didCapture && capturedBeforeMove != null && capturedBeforeMove.tag == "White")
            {
                TryZealotsConvertOnBlackBishopCapture(pc.gameObject, capturedBeforeMove);
            }
            if (moved)
            {
                PlaySfx(PickRandom(didCapture ? sfxAICaptureClips : sfxAIMoveClips));
                // if it was a pawn and landed on last rank, run default promotion
                var pt = pc.GetComponent<PieceType>();
                bool wasPawn = (pt != null && pt.TypeName == "Pawn") || pc.name.Contains("Pawn");
                if (wasPawn)
                    pc.Promote(target); // will no-op unless it’s actually on rank 8/1
            }
            if (!moved)
            {
                DLog.EditorAndDev($"[DoAIMove] MovePiece failed for {fromSq}->{toSq} ({fromT.name}). Banning move and retrying.");
                bannedMoves.Add(best);
                yield return null;
                continue;
            }
            if (EnableAIFX)
            {
                StartCoroutine(PlayLandFXNearArrival(pc, target));
                StartCoroutine(AIFXTeleportFallback(pc, target));
            }
            DLog.EditorAndDev($"[AI Move] {fromT.name} {fromSq} - {toSq}");
            // 7) Wait until the piece finishes moving (guard null if the piece can be replaced, e.g., promotion)
            while (pc != null && pc.IsMoving())
                yield return null;
            BlackMovesMade++;
            // Consume 1 of Black's allowed moves this turn (Tempo may set this to 2)
            aiMovesRemainingThisBlackTurn = Mathf.Max(aiMovesRemainingThisBlackTurn - 1, 0);
            // If Tempo gave Black extra moves, chain another AI move WITHOUT flipping turn
            if (!WhiteTurn && aiMovesRemainingThisBlackTurn > 0)
            {
                // Safety: wait until everything is settled before next move
                yield return new WaitUntil(() => !AnyPiecesMoving());

                StartCoroutine(DoAIMove());
                yield break;
            }
            // 8) End turn (unless a special capture already flipped it)
            if (!skipNextAICallToEndTurn) EndTurn();
            yield break;
        }
    }
    Transform FindByUCI(Transform root, string uci)
    {
        foreach (Transform t in root)
            if (ChessUtils.PosToUCI(t.position) == uci)
                return t;
        // Fallback: tolerant match via board indices if PosToUCI depends on exact rounding
        foreach (Transform t in root)
        {
            int tf = Mathf.RoundToInt(t.position.x - ChessUtils.MinCoord);
            int tr = Mathf.RoundToInt(t.position.y - ChessUtils.MinCoord);
            string guess = ChessUtils.FileRankToUCI(tf, tr);
            if (guess == uci) return t;
        }
        return null;
    }
    public List<string> BuildAllowedBlackMoves()
    {
        var legal = new HashSet<string>();                  // de-dup cheaply

        foreach (Transform child in BlackPieces.transform)
        {
            if (child == null || !child.gameObject.activeSelf) continue;
            var pc = child.GetComponent<PieceController>();
            if (pc == null) continue;

            Vector3 from = child.position;
            Vector2Int fromC = ChessUtils.WorldToCoord(from);
            string fromUci = CoordsToUCI(fromC);

            foreach (Transform square in Board.transform)
            {
                if (!square.CompareTag("Board")) continue;

                var to = new Vector3(square.position.x, square.position.y, from.z);
                if (!pc.ValidateMovement(from, to, out _, true)) continue;

                // If currently in check, only allow moves that actually resolve it
                if (LeavesOwnKingInCheck(child, to)) continue;

                Vector2Int toC = ChessUtils.WorldToCoord(to);
                string uci = fromUci + CoordsToUCI(toC);

                // simple promotion handling for Black pawns hitting rank 0
                var type = pc.GetComponent<PieceType>()?.TypeName;
                if (type == "Pawn" && toC.y == 0) uci += "q";

                legal.Add(uci);
            }
        }
        return legal.ToList();
    }
    bool LeavesOwnKingInCheck(Transform mover, Vector3 toWorld)
    {
        // Locate own king (after move, the king might be the mover)
        bool moverIsWhite = mover.tag == "White";
        Transform ownKing = mover.name.Contains("King")
            ? mover
            : (moverIsWhite
                ? WhitePieces.transform.Cast<Transform>().FirstOrDefault(t => t.name.Contains("King") && t.gameObject.activeSelf)
                : BlackPieces.transform.Cast<Transform>().FirstOrDefault(t => t.name.Contains("King") && t.gameObject.activeSelf));

        // Find any enemy piece occupying the destination (capture)
        Transform enemyRoot = moverIsWhite ? BlackPieces.transform : WhitePieces.transform;
        Transform captured = FindByWorld(enemyRoot, toWorld);

        // --- simulate on board (non-visual, single frame) ---
        Vector3 from = mover.position;
        bool capturedWasActive = captured != null && captured.gameObject.activeSelf;
        mover.position = toWorld;
        if (capturedWasActive) captured.gameObject.SetActive(false);

        // After-move king square to test (if the king moved, use its new square)
        Vector3 kingPos = ownKing.position;

        // “Square attacked?” must look at ALL enemy piece types, including J
        bool attacked = IsSquareAttackedByEnemy(kingPos, enemyRoot);

        // --- revert ---
        mover.position = from;
        if (capturedWasActive) captured.gameObject.SetActive(true);

        return attacked;
    }
    // helper to find a piece exactly on a board square
    Transform FindByWorld(Transform root, Vector3 w)
    {
        foreach (Transform t in root)
            if (Mathf.Approximately(t.position.x, w.x) &&
                Mathf.Approximately(t.position.y, w.y)) return t;
        return null;
    }
    // generic “attack map” that uses each piece’s capture logic
    bool IsSquareAttackedByEnemy(Vector3 target, Transform enemyRoot)
    {
        foreach (Transform enemy in enemyRoot)
        {
            if (enemy == null || !enemy.gameObject.activeSelf) continue;
            var epc = enemy.GetComponent<PieceController>();
            if (epc == null) continue;

            // IMPORTANT: this must treat it as a capture check, not quiet move
            if (epc.ValidateMovement(enemy.position, target, out _, true))
                return true;
        }
        return false;
    }
    private static string CoordsToUCI(Vector2Int c)
    {
        char file = (char)('a' + c.x);
        char rank = (char)('1' + c.y);
        return $"{file}{rank}";
    }
    public void RefreshKingDrivenUI()
    {
        ResetCommandPointsToBase();                 // Recomputes CP; hides text if no CommandKing
        RecomputeVetUses(true);
        RecomputeReleaseUses(true);
        RecomputeBushUses(true);
        RecomputeTrapUses(true);
        ResetManaToBase();                          // Recomputes mana pool; hides text if no SorcKing
        RefreshLeylineManaHighlights();
        ShowOrder();                                // Shows only Order button if CommandKing exists
        // Surv King UI
        if (SetHidingSpotButton) SetHidingSpotButton.gameObject.SetActive(IsWhiteSurvKing());
        // Bm King UI
        ShowFirstOrderHub();                     // Show/Hide + update remaining count texts
        UpdateBushUsesUI();                         // Show/Hide + update remaining count text
    }
    public void ApplyAIMoveWithFX(GameObject pieceGO, Vector3 destWorld, bool useLead = true)
    {
        if (pieceGO == null) return;

        var pc = pieceGO.GetComponent<PieceController>();
        if (pc == null) return;

        // 1) AI "select" feel – play once at the FROM square (behind piece)
        if (EnableAIFX)
            PlayLandFXAt(pieceGO.transform.position);

        // 2) Start the movement the same way
        pc.MovePiece(destWorld);

        // 3) Destination FX (near-arrival or on-stop)
        if (EnableAIFX)
        {
            if (useLead)
            {
                // plays a little earlier
                StartCoroutine(PlayLandFXNearArrival(pc, destWorld));
            }
            else
            {
                // plays exactly when movement ends
                StartCoroutine(PlayLandFXWhenStopped(pc, destWorld));
            }
        }

        // 4) Fallback for instant teleports (if any AI moves snap with no IsMoving())
        //    If the piece didn't start moving by next frame, just fire at dest.
        StartCoroutine(AIFXTeleportFallback(pc, destWorld));
    }
    public void SyncVariantAfterClassSelection()
    {
        // fire-and-forget
        StartCoroutine(SyncVariantNextFrame());
    }
    private System.Collections.IEnumerator SyncVariantNextFrame()
    {
        // Wait a frame (and end-of-frame) so the selected king is definitely active in the hierarchy
        yield return null;
        yield return new WaitForEndOfFrame();

        // Now push FEN and variant into the engine
        SyncEngineNow();  // calls GenerateCurrentFEN + ApplyVariantForBoard
    }
    IEnumerator AIFXTeleportFallback(PieceController pc, Vector3 destWorld)
    {
        yield return null; // wait a frame to see if movement actually begins
        if (pc != null && !pc.IsMoving() && EnableAIFX)
        {
            PlayLandFXAt(destWorld);
        }
    }
    #endregion
    ///////////////
    #region //ENDERS//
    public void EndTurn()
    {
        // Portal: if white just stepped onto a portal tile, teleport before resolving the turn
        if (WhiteTurn) TryPortalTeleport();

        if (WhiteTurn && IsBlackOnlyKingRemaining())
        {
            DLog.EditorAndDev("Black has only the King left — triggering checkmate.");
            CheckmateByValue(true); // White wins
            return;
        }
        if (!WhiteTurn)
        {
            TryBanditsSpawnBeforeBlackPlays();
            TryDisarmBeforeBlackPlays();
        }
        if (!WhiteTurn && IsWhiteOnlyKingRemaining())
        {
            DLog.EditorAndDev("White has only the King left — triggering checkmate.");
            CheckmateByValue(false); // Black wins
            return;
        }
        if (IsBossBattleActive())
        OnTurnEnded(whiteJustMoved: WhiteTurn);
        TurnIndex++;
        // Flip the active side
        WhiteTurn = !WhiteTurn;
        RefreshLeylineManaHighlights();
        if (IsBossBattleActive())
        OnTurnStarted(whiteToMove: WhiteTurn);
        // Tick rooting for the side that is about to move
        void TickRootsFor(Transform sideRoot)
        {
            foreach (Transform t in sideRoot)
            {
                var pc = t.GetComponent<PieceController>();
                if (!pc || !t.gameObject.activeSelf) continue;
                pc.TickRoot();
            }
        }
        TickRootsFor(WhiteTurn ? WhitePieces.transform : BlackPieces.transform);
        bool wasWhite = WhiteTurn;
        if (WhiteTurn)
        {
            // White's turn about to start clear shields now
            ClearAllWardKShields();
            SnapshotBoard();
            turnCounter++;
            UpdateTurnCounterUI();
            ProcessDurableRespawnsIfAny();
            TryMoraleAfterBlackTurn();
            TickLeylineR();
            TickFireForBlackPieces();
        }
        if (!WhiteTurn && LastWhiteMovedPiece != null && LastWhiteMovedPiece.name.Contains("BmKing"))
        {
            TryHdogPMove();
            LastWhiteMovedPiece = null;
        }
        if (!WhiteTurn && LastWhiteMovedPiece != null && LastWhiteMovedPiece.name.Contains("illuP"))
        {
            HandleIlluPDecoy(LastWhiteMovedPiece);
        }
        var container = WhiteTurn ? WhitePieces.transform : BlackPieces.transform;
        Transform kingT = container
            .Cast<Transform>()
            .FirstOrDefault(t => t.name.Contains("King") && t.tag == (WhiteTurn ? "White" : "Black"));
        if (kingT == null)
        {
            DLog.EditorAndDev($"EndTurn: {(WhiteTurn ? "White" : "Black")} King not found!");
            return;
        }
        Transform enemyRoot = WhiteTurn ? BlackPieces.transform : WhitePieces.transform;
        //    Locate the first attacker (if any)
        Transform attacker = enemyRoot
            .Cast<Transform>()
            .FirstOrDefault(t =>
            {
                var pc = t.GetComponent<PieceController>();
                return pc != null && pc.ValidateMovement(t.position, kingT.position, out _, true);
            });
        if (attacker != null)
            DLog.EditorAndDev($"{(WhiteTurn ? "White" : "Black")} King is in check by: {attacker.name}");
        // If it’s Black’s turn, hand off to AI and skip stalemate logic
        if (!WhiteTurn)
        {
            if (BlackIsAI)
            {
                bool blackInCheck = false;
                bool hasBlackMoves = false;
                aiMovesRemainingThisBlackTurn = (IsTempoBattleActive() && (turnCounter % 5 == 0)) ? 2 : 1;
                foreach (Transform piece in BlackPieces.transform)
                {
                    var pc = piece.GetComponent<PieceController>();
                    if (pc == null) continue;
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
            if (pc == null) continue;
            if (!hasValidMoves && HasValidMoves(piece.gameObject))
                hasValidMoves = true;
            if (piece.name.Contains("Pawn"))
                pc.DoubleStep = false;
            else if (piece.name.Contains("King") && pc.IsInCheck(piece.position))
                kingIsInCheck = true;
        }
        if (!hasValidMoves)
        {
            if (kingIsInCheck)
            {
                // if Defend can legally resolve the check, don't call Checkmate yet
                if (WhiteTurn && CanResolveCheckWithDefend())
                {
                    DLog.EditorAndDev("[Defend] Check detected, but Defend order can resolve it — not checkmate.");
                }
                else
                {
                    Checkmate();
                    return;
                }
            }
            else
            {
                Stalemate();
                return;
            }
        }
        hasUsedCommandThisTurn = false;
        UpdateCommandButtonsInteractable();
        ResetSorcTurnState();
        ShowFirstOrderHub();
        UpdateTrapUsesUI();
        UpdateBushUsesUI();
        UpdateReleaseUI();
    }
    private bool CanResolveCheckWithDefend()
    {
        var whiteKing = WhitePieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => p != null && p.tag == "White" && p.name.Contains("King"));
        if (whiteKing == null) return false;
        if (!whiteKing.IsInCheck(whiteKing.transform.position)) return false;
        bool hasCommandKing = WhitePieces.GetComponentsInChildren<PieceController>()
            .Any(p => p != null && p.tag == "White" &&
                (p.name.Contains("CommandKing") || p.name.Contains("UPCommandKing")));
        bool isUPCmd = WhitePieces.GetComponentsInChildren<PieceController>()
            .Any(p => p != null && p.tag == "White" && p.name.Contains("UPCommandKing"));
        var enemyKing = BlackPieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => p != null && p.name.Contains("King"));
        bool InBounds(Vector2Int c) => c.x >= 0 && c.x <= 7 && c.y >= 0 && c.y <= 7;
        Vector2Int KC() => ChessUtils.WorldToCoord(whiteKing.transform.position);
        bool Adj(Vector2Int a, Vector2Int b) =>
            Mathf.Abs(a.x - b.x) <= 1 && Mathf.Abs(a.y - b.y) <= 1 && (a != b);
        bool SimPlacement(PieceController unit, Vector2Int c, GameObject victim = null, bool allowCheckingBlack = false)
        {
            Vector3 oldPos = unit.transform.position;
            var target = ChessUtils.CoordToWorld(c, oldPos.z);
            if (victim == null && GetPieceOnPosition(target.x, target.y) != null) return false; 
            bool victimWasActive = false;
            if (victim != null) { victimWasActive = victim.activeSelf; victim.SetActive(false); }
            unit.transform.position = target;
            var ignore = (victim != null) ? new[] { victim } : System.Array.Empty<GameObject>();
            bool ourKingInCheck   = whiteKing.IsInCheck(whiteKing.transform.position, ignore);
            bool theirKingInCheck = (enemyKing != null) && enemyKing.IsInCheck(enemyKing.transform.position, ignore);
            unit.transform.position = oldPos;
            if (victim != null) victim.SetActive(victimWasActive);
            return !ourKingInCheck && (allowCheckingBlack || !theirKingInCheck);
        }
        var betweenSquares = new List<Vector2Int>();
        {
            PieceController checkingSlider = null;
            foreach (Transform enemy in BlackPieces.transform)
            {
                var epc = enemy.GetComponent<PieceController>();
                if (epc == null) continue;
                bool slider = enemy.name.Contains("Queen") || enemy.name.Contains("Rook") || enemy.name.Contains("Bishop");
                if (!slider) continue;
                if (epc.ValidateMovement(epc.transform.position, whiteKing.transform.position, out _, true) &&
                    !Adj(ChessUtils.WorldToCoord(whiteKing.transform.position), ChessUtils.WorldToCoord(enemy.transform.position)))
                {
                    checkingSlider = epc;
                    break;
                }
            }
            if (checkingSlider != null)
            {
                Vector2Int kC = KC();
                Vector2Int aC = ChessUtils.WorldToCoord(checkingSlider.transform.position);
                int dx = aC.x - kC.x, dy = aC.y - kC.y;
                int sx = dx == 0 ? 0 : (dx > 0 ? 1 : -1);
                int sy = dy == 0 ? 0 : (dy > 0 ? 1 : -1);
                var c = new Vector2Int(kC.x + sx, kC.y + sy);
                while (c != aC)
                {
                    var world = ChessUtils.CoordToWorld(c, whiteKing.transform.position.z);
                    if (GetPieceOnPosition(world.x, world.y) == null)
                        betweenSquares.Add(c);
                    c = new Vector2Int(c.x + sx, c.y + sy);
                }
            }
        }
        var adjacentEnemies = new List<(Vector2Int c, GameObject victim)>();
        {
            var kC = KC();
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var c = new Vector2Int(kC.x + dx, kC.y + dy);
                    if (!InBounds(c)) continue;
                    var world = ChessUtils.CoordToWorld(c, whiteKing.transform.position.z);
                    var victim = GetPieceOnPosition(world.x, world.y);
                    if (victim != null && victim.tag == "Black")
                        adjacentEnemies.Add((c, victim));
                }
        }
        var kemmisKTargets = new List<Vector2Int>();
        {
            var kC = KC();
            foreach (var c in new[] { new Vector2Int(kC.x + 1, kC.y - 1), new Vector2Int(kC.x - 1, kC.y - 1) })
                if (InBounds(c)) kemmisKTargets.Add(c);
        }
        var kemmisKUPEmpty = new List<Vector2Int>();
        var kemmisKUPCapt  = new List<(Vector2Int c, GameObject victim)>();
        {
            var kC = KC();
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var c = new Vector2Int(kC.x + dx, kC.y + dy);
                    if (!InBounds(c)) continue;
                    var world = ChessUtils.CoordToWorld(c, whiteKing.transform.position.z);
                    var piece = GetPieceOnPosition(world.x, world.y);
                    if (piece == null) kemmisKUPEmpty.Add(c);
                    else if (piece.tag == "Black") kemmisKUPCapt.Add((c, piece));
                }
        }
        foreach (Transform t in WhitePieces.transform)
        {
            var pc = t.GetComponent<PieceController>();
            if (pc == null) continue;
            string n = pc.name;
            if (n.Contains("GuardP"))
            {
                foreach (var c in betweenSquares)
                    if (SimPlacement(pc, c, victim: null, allowCheckingBlack: false)) return true;
            }
            if (n.Contains("KEmmisK") && !n.Contains("UP"))
            {
                foreach (var c in kemmisKTargets)
                {
                    var w = ChessUtils.CoordToWorld(c, pc.transform.position.z);
                    if (GetPieceOnPosition(w.x, w.y) != null) continue;
                    if (SimPlacement(pc, c, victim: null, allowCheckingBlack: false)) return true;
                }
            }
            if (n.Contains("KEmmisKUP"))
            {
                foreach (var c in kemmisKUPEmpty)
                    if (SimPlacement(pc, c, victim: null, allowCheckingBlack: false)) return true;
                foreach (var (c, victim) in kemmisKUPCapt)
                    if (SimPlacement(pc, c, victim, allowCheckingBlack: false)) return true;
            }
            if (hasCommandKing && CommandPoints > 0)
            {
                if (IsPawn(pc))
                {
                    foreach (var c in betweenSquares)
                        if (SimPlacement(pc, c, victim: null, allowCheckingBlack: false)) return true;
                }
                if (IsPawn(pc))
                {
                    foreach (var (c, victim) in adjacentEnemies)
                        if (SimPlacement(pc, c, victim, allowCheckingBlack: false)) return true;
                }
                if (IsPawn(pc) && isUPCmd)
                {
                    var kC = KC();
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            var c = new Vector2Int(kC.x + dx, kC.y + dy);
                            if (!InBounds(c)) continue;
                            var w = ChessUtils.CoordToWorld(c, pc.transform.position.z);
                            if (GetPieceOnPosition(w.x, w.y) != null) continue;
                            if (SimPlacement(pc, c, victim: null, allowCheckingBlack: false)) return true;
                        }
                }
            }
        }
        return false;
    }
    void Checkmate()
    {
        DLog.EditorAndDev("Checkmate!");
        int MateReward = GetMateReward(ProgressTracker.BattleCount);
        ProgressTracker.Coins += MateReward;
        if (!WhiteTurn)
        {
            if (ProgressTracker.BattleCount < 19)
            {
                openingSequenceController.OnGoToShopClicked();
            }
            if (ProgressTracker.BattleCount >= 19)
            {
                if (WinBanner != null) WinBanner.SetActive(true);
                musicDirector?.EnterWin();
                if (!isHandlingCheckmate)  // prevent double calls
                {
                    isHandlingCheckmate = true;
                    StartCoroutine(PlayCheckmateThenLoad("Main x2 size"));
                }
            }
        }
        else
        {
            HandleLose();
        }
    }
    void CheckmateByValue(bool whiteWins)
    {
        DLog.EditorAndDev("Checkmate (explicit)!");

        if (whiteWins)
        {
            if (ProgressTracker.BattleCount < 19)
            {
                openingSequenceController.OnGoToShopClicked();
            }
            if(ProgressTracker.BattleCount >= 19)
            {
                if (WinBanner != null) WinBanner.SetActive(true);
                musicDirector?.EnterWin();
                if (!isHandlingCheckmate)  // prevent double calls
                {
                    isHandlingCheckmate = true;
                    StartCoroutine(PlayCheckmateThenLoad("Main x2 size"));
                }
            }
        }
        else
        {
            HandleLose();
        }
    }
    void Stalemate()
    {
        if (WhiteTurn)
        {
            if (ProgressTracker.BattleCount < 19)
            {
                openingSequenceController.OnGoToShopClicked();
            }
            if(ProgressTracker.BattleCount >= 19)
            {
                if (WinBanner != null) WinBanner.SetActive(true);
                musicDirector?.EnterWin();
                if (!isHandlingCheckmate)  // prevent double calls
                {
                    isHandlingCheckmate = true;
                    StartCoroutine(PlayCheckmateThenLoad("Main x2 size"));
                }
            }
        }
        else
        {
            if (StaleMate != null) StaleMate.SetActive(true);
            HandleLose();
        }
        DLog.EditorAndDev("Stalemate!");
    }
    void HandleLose()
    {
        DLog.EditorAndDev("[Forfeit] HandleLose called");

        musicDirector?.EnterLose();
        if (Banner != null) Banner.SetActive(true);

        if (!isHandlingCheckmate)
        {
            DLog.EditorAndDev("[Forfeit] Starting lose coroutine");
            isHandlingCheckmate = true;
            StartCoroutine(PlayCheckmateThenLoad("Main x2 size"));
        }
        else
        {
            DLog.EditorAndDev("[Forfeit] isHandlingCheckmate was already TRUE, coroutine not started");
        }
    }
    void backtomenufromsequence()
    {
        SceneManager.LoadScene("Main x2 size");
        ProgressTracker.ResetBattleCount();
        ProgressTracker.Coins = 0;
    }
    public void OnForfeitPressed()
    {
        if (!forfeitConfirmUI)
        {
            DLog.EditorAndDev("[Forfeit] forfeitConfirmUI not assigned!");
            return;
        }

        forfeitConfirmUI.Show(
            "Want to forfeit?",
            yes: () =>
            {
                backtomenufromsequence();
            },
            no: () =>
            {
                
            }
        );
        DeselectPiece();
        ClearMoveHighlights();
    }
    IEnumerator PlayCheckmateThenLoad(string sceneName)
    {
        DeactivateOnBanner();
        if (checkmateAnimator == null)
        {
            ProgressTracker.ResetBattleCount();
            yield break;
        }
        checkmateAnimator.Play(checkmateStateName, 0, 0f);
        float clipLength = 0.1f;
        var controller = checkmateAnimator.runtimeAnimatorController;
        var clip = controller.animationClips.FirstOrDefault(c => c.name == checkmateStateName);
        if (clip != null) clipLength = clip.length;
        yield return new WaitForSeconds(clipLength);
        ProgressTracker.ResetBattleCount();
    }
    public void DeactivateOnBanner()
    {
        if (BlackPieces != null)
            foreach (Transform t in BlackPieces.transform) t.gameObject.SetActive(false);

        if (WhitePieces != null)
            foreach (Transform t in WhitePieces.transform) t.gameObject.SetActive(false);

        if (SetHidingSpotButton != null) SetHidingSpotButton.gameObject.SetActive(false);
        if (OrderButton != null) OrderButton.gameObject.SetActive(false);
        if (CancelButton != null) CancelButton.gameObject.SetActive(false);
        if (CancelHidingButton != null) CancelHidingButton.gameObject.SetActive(false);
        if (DefendButton != null) DefendButton.gameObject.SetActive(false);
        if (AttackButton != null) AttackButton.gameObject.SetActive(false);
        if (TrapOrderButton != null) TrapOrderButton.gameObject.SetActive(false);
        if (TrapRootButton != null) TrapRootButton.gameObject.SetActive(false);
        if (TrapKillButton != null) TrapKillButton.gameObject.SetActive(false);
        if (TrapCancelButton != null) TrapCancelButton.gameObject.SetActive(false);
        if (CageOrderButton != null) CageOrderButton.gameObject.SetActive(false);
        if (ReleaseDoggosButton != null) ReleaseDoggosButton.gameObject.SetActive(false);
        if (ReleaseCancelButton != null) ReleaseCancelButton.gameObject.SetActive(false);
        if (VetOrderButton != null) VetOrderButton.gameObject.SetActive(false);
        if (VetHealButton != null) VetHealButton.gameObject.SetActive(false);
        if (VetCancelButton != null) VetCancelButton.gameObject.SetActive(false);
        if (CommandPointsText != null) CommandPointsText.gameObject.SetActive(false);
        if (TrapUsesText != null) TrapUsesText.gameObject.SetActive(false);
        if (BushUsesText != null) BushUsesText.gameObject.SetActive(false);
        if (AnimalsInCageText != null) AnimalsInCageText.gameObject.SetActive(false);
        if (VetUsesText != null) VetUsesText.gameObject.SetActive(false);
        if (SorcSpellButton != null) SorcSpellButton.gameObject.SetActive(false);
        if (SorcCancelButton != null) SorcCancelButton.gameObject.SetActive(false);
        if (FireSpellButton != null) FireSpellButton.gameObject.SetActive(false);
        if (FrostSpellButton != null) FrostSpellButton.gameObject.SetActive(false);
        if (ThundSpellButton != null) ThundSpellButton.gameObject.SetActive(false);
        if (PortalButton != null) PortalButton.gameObject.SetActive(false);
        if (ManaText != null) ManaText.gameObject.SetActive(false);
    }
    public void GoToShop()
    {
        TryUnlockWinAchievements();
        IsInShopPhase = true;
        activeBossBattles.Clear();
        durableQueue.Clear();
        RefreshDurableBench();
        if(ProgressTracker.BattleCount == 14)
        {
            ShowThirdRankUnlockedPopup();
        }
        DLog.DevOnly("Going to shop phase...");
        ClearPortals();
        ClearHidingBushesOnShop(true);
        ClearRootTraps(true);
        RecomputeTrapUses(refill: true);
        RecomputeBushUses(refill: true);
        RecomputeReleaseUses(refill: true);
        RecomputeVetUses(true);
        UpdateTrapUsesUI();
        UpdateBushUsesUI();
        UpdateReleaseUI();
        if (shopAreaVisual != null) shopAreaVisual.SetActive(true);
        int reward = GetBattleReward(ProgressTracker.BattleCount);
        if (IsWhiteJesterKing())
        {
            reward *= 2; // Double coins for Jester King
        }
        ProgressTracker.Coins += reward;
        UpdateCoinUI();
        foreach (Transform black in BlackPieces.transform)
        {
            if (!black.gameObject.activeSelf) continue;

            Vector2Int coord = ChessUtils.WorldToCoord(black.position);
            if (coord.y <= 2) // Ranks 1 and 2
            {
                Vector3 newPos = black.position;
                newPos.y += 3f; // Move upward by 3 tiles
                black.position = newPos;
            }
        }
        ClearShopSlotsUI();
        bool isRegularKing = GetCurrentKingName() == "RegularKing";
        bool isJester = GetCurrentKingName() == "JesterKing";
        // Forced upgrade round: Battle 4 shows only forced entries (100%)
        bool isForcedUpgradeRound = !isJester
                                    && (ProgressTracker.BattleCount == 4)
                                    && forcedBattle4Pool != null
                                    && forcedBattle4Pool.Count > 0;
        bool isForcedSubclassRound = !isJester
                                    && (ProgressTracker.BattleCount == 9)
                                    && forcedBattle9Pool != null
                                    && forcedBattle9Pool.Count > 0;

        if (isRegularKing && !isForcedUpgradeRound && !isForcedSubclassRound)
        {
            SwitchShopMode(ShopMode.Store);
        }
        else if (isForcedUpgradeRound || isForcedSubclassRound)
        {
            // Hide tabs and go straight to Upgrade; GenerateUpgradePieces() will use forcedBattle4Pool
            if (shopTabButton) shopTabButton.gameObject.SetActive(false);
            if (upgradeTabButton) upgradeTabButton.gameObject.SetActive(false);

            SwitchShopMode(ShopMode.Upgrade);
            if (rerollButton) rerollButton.gameObject.SetActive(false);
        }
        else
        {
            if (!HasAnyUpgradeAvailable())
            {
                // No valid upgrades -> hide tabs and go to Store automatically
                if (shopTabButton) shopTabButton.gameObject.SetActive(false);
                if (upgradeTabButton) upgradeTabButton.gameObject.SetActive(false);
                SwitchShopMode(ShopMode.Store);
            }
            else
            {
                // Upgrades are possible -> let the player choose
                if (shopTabButton) shopTabButton.gameObject.SetActive(true);
                if (upgradeTabButton) upgradeTabButton.gameObject.SetActive(true);
            }
        }
    }
    private void TryUnlockWinAchievements()
    {
        string king = GetCurrentKingName();
        // --- Start With Basics ---
        if (king == "RegularKing" && ProgressTracker.BattleCount == 9)
        {
            AchievementManager.Unlock(AchievementIds.START_WITH_BASICS);
        }
        // --- Commander Moment ---
        if (IsWhiteCommandKing())
        {
            AchievementManager.Unlock(AchievementIds.COMMANDER_MOMENT);
        }
        // --- Pick Up The Blade ---
        if (king == "WarKing" || king == "UPWarKing")
            AchievementManager.Unlock(AchievementIds.PICK_UP_THE_BLADE);
        // --- Stealth Option Best Option ---
        if (king == "SurvKing" || king == "UPSurvKing")
            AchievementManager.Unlock(AchievementIds.STEALTH_OPTION_BEST_OPTION);
        // --- Dog Person ---
        if (king == "BmKing" || king == "UPBmKing")
            AchievementManager.Unlock(AchievementIds.DOG_PERSON);
        // --- is this a bug? ---
        if (BlackMovesMade == 0)
            AchievementManager.Unlock(AchievementIds.IS_THIS_A_BUG);
        // --- No Man Left Behind ---
        if (initialWhiteAlive >= 0 &&
            CountActivePieces(WhitePieces.transform) == initialWhiteAlive)
        {
            AchievementManager.Unlock(AchievementIds.NO_MAN_LEFT_BEHIND);
        }
        // --- Knight Army ---
        if ((king == "WarKing" || king == "UPWarKing") &&
            CountActiveTypePieces(WhitePieces.transform, "Knight") >= 6)
        {
            AchievementManager.Unlock(AchievementIds.KNIGHT_ARMY);
        }
        // --- They Know What To Do ---
        if (IsWhiteCommandKing() && !UsedAnyCommandAction)
            AchievementManager.Unlock(AchievementIds.THEY_KNOW_WHAT_TO_DO);
        // --- Took the Blade ---
        if ((king == "WarKing" || king == "UPWarKing") &&
            CountActiveTypePieces(WhitePieces.transform, "Knight") == 0)
        {
            AchievementManager.Unlock(AchievementIds.TOOK_THE_BLADE);
        }
        // --- Power of Many ---
        if (IsWhiteCommandKing() &&
            CountActiveTypePieces(WhitePieces.transform, "Pawn") >= 8)
        {
            AchievementManager.Unlock(AchievementIds.POWER_OF_MANY);
        }
        // --- Stealth your way to victory ---
        if ((king == "SurvKing" || king == "UPSurvKing") && whiteQueenPromotions >= 3)
        {
            AchievementManager.Unlock(AchievementIds.STEALTH_YOUR_WAY_TO_VICTORY);
        }
        // --- Clowning Time ---
        if (ProgressTracker.BattleCount == 19)
        {
            AchievementManager.Unlock(AchievementIds.CLOWNING_TIME);
        }
        // --- The End ---
        if (ProgressTracker.BattleCount == 29)
        {
            AchievementManager.Unlock(AchievementIds.THE_END);
        }
        // --- Bushmaster ---
        if ((king == "SurvKing" || king == "UPSurvKing") && whiteBushesPlaced >= 5)
        {
            AchievementManager.Unlock(AchievementIds.BUSHMASTER);
        }
        // --- Release the Hounds ---
        if ((king == "BmKing" || king == "UPBmKing") && whiteDogsReleased >= 4)
        {
            AchievementManager.Unlock(AchievementIds.RELEASE_THE_HOUNDS);
        }
        // --- Vet Clinic ---
        if ((king == "BmKing" || king == "UPBmKing") &&
            HasActiveWhitePieceByKeywords("VetQ") &&
            HasActiveWhitePieceByKeywords("WHorsenK") &&
            HasActiveWhitePieceByKeywords("HdogPawn"))
        {
            AchievementManager.Unlock(AchievementIds.VET_CLINIC);
        }
    }
    #endregion
    ///////////////
    #region //START & UPDATE//
    bool ShouldInitialize()
    {
        return RandomizeWhitePieces || RandomizeBlackPieces || RandomizeBlackByValue || UseBattleValueBlack;
    }
    private void Awake()
    {
        BuildPrefabMap();
    }
    void Start()
    { 
        UpdateCoinUI();
        EnsureSfxSource();
        WhiteTurn = true; // Set white's turn
        SelectedPiece = null; // No piece selected
        StockfishAI = FindObjectOfType<StockfishClient>(); // Find Stockfish AI in scene
        if (ShouldInitialize() && SceneManager.GetActiveScene().name != "test1")
        {
            //InitializeRandomSetup();
        }
        RecomputeTrapUses(refill: true);
        RecomputeVetUses(true);
        RecomputeBushUses(refill: true);
        RecomputeReleaseUses(refill: true);
        UpdateReleaseUI();
        SnapshotBoard(); // Save initial board state
        StartingFEN = GenerateCurrentFEN(); // Generate FEN for current position
        MoveHistory = ""; // Clear move history
        ShowOrder(); // Show command order UI
        ShowFirstOrderHub();
        SetHidingSpotButton.gameObject.SetActive(IsWhiteSurvKing()); // Enable hiding spot button if SurvKing exists
        UpdateCommandPointsUI(); // Update command points UI
        UpdateBushUsesUI(); // Update bush uses UI
        UpdateTrapUsesUI(); // Update trap uses UI
        if (shopTabButton)
        {
            shopTabButton.onClick.RemoveAllListeners();
            shopTabButton.onClick.AddListener(() =>
            {
                HideShopTabs();                 // <— hide as soon as user picks Store
                SwitchShopMode(ShopMode.Store);
            });
        }
        if (upgradeTabButton)
        {
            upgradeTabButton.onClick.RemoveAllListeners();
            upgradeTabButton.onClick.AddListener(() =>
            {
                HideShopTabs();                 // <— hide as soon as user picks Upgrade
                SwitchShopMode(ShopMode.Upgrade);
            });
        }
        if (rerollButton)
        {
            rerollButton.onClick.RemoveAllListeners();
            rerollButton.onClick.AddListener(() =>
            {
                HideShopTabs();                 // <— hide as soon as user picks Reroll
                RerollShop();
            });
        }
        HideShopTabs();
        RefreshLeylineManaHighlights();
    }
    public void InitializeRandomSetup()
    {
        SyncEngineNow();
        ResetTurnCounter(1);
        UpdateTurnCounterUI();
        EnsurePieceControllerRefsAssigned();
        float min = ChessUtils.MinCoord;
        var allSquares = Board.transform.Cast<Transform>().Select(t => t.position).ToList();
        var whiteSquares = allSquares
        .Where(p => Mathf.Approximately(p.y, min) || Mathf.Approximately(p.y, min + 1)).ToList();
        var rank7 = allSquares.Where(p => Mathf.Approximately(p.y, min + 6)).ToList();
        var rank8 = allSquares.Where(p => Mathf.Approximately(p.y, min + 7)).ToList();
        Vector3 kingHome = ChooseSafeBlackKingHome(rank8, rank7, WhitePieces.transform);
        rank8.RemoveAll(p =>
            Mathf.Approximately(p.x, kingHome.x) &&
            Mathf.Approximately(p.y, kingHome.y));
        var blackSquares = new List<Vector3>(rank7);
        blackSquares.AddRange(rank8);
        if (UseBattleValueBlack)
        {
            SetupBlackByBattleValue();
        }
        else if (RandomizeBlackByValue)
        {
            RandomizeBlackSetupByValue();
        }
        else if (RandomizeBlackPieces)
        {
            CountBasedBlack();
        }
        SnapshotBattleStartHdogs();
        InitDeathrattlePieces();
        var whiteKing = WhitePieces.transform.Find("White King");
        if (whiteKing != null)
        {
            whiteKing.gameObject.SetActive(true);
        }
        var blackKing = BlackPieces.transform.Find("Black King");
        if (!UseBattleValueBlack && blackKing != null)
        {
            blackKing.gameObject.SetActive(true);
            blackKing.position = kingHome;
        }  
        int whiteMaterial = WhitePieces.transform
            .Cast<Transform>()
            .Where(t => !t.name.Contains("King") && t.gameObject.activeSelf)
            .Sum(t => GetPieceValue(t.gameObject));
        int blackMaterial = BlackPieces.transform
            .Cast<Transform>()
            .Where(t => !t.name.Contains("King") && t.gameObject.activeSelf)
            .Sum(t => GetPieceValue(t.gameObject));
        DLog.EditorAndDev($"[RandomSetup] White total = {whiteMaterial}, Black total = {blackMaterial}");
        DeselectPiece();
        SelectedPiece = null;
        StartingFEN = GenerateCurrentFEN();
        MoveHistory = "";
        WhiteTurn = true;
        RefreshKingDrivenUI();
    }
    void SetupBlackByBattleValue()
    {
        foreach (Transform child in BlackPieces.transform)
        {
            if (!child.name.Contains("King"))
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
        
        int battleCount = ProgressTracker.BattleCount;
        SelectBossBattleIfNeeded(battleCount);
        int targetValue = GetTargetValue(battleCount);
        if (HasBoss(BossBattleType.Durable)) targetValue = 14;

        float min = ChessUtils.MinCoord;
        var allSquares = Board.transform.Cast<Transform>().Select(t => t.position).ToList();
        var rank8 = allSquares.Where(p => Mathf.Approximately(p.y, min + 7)).ToList();
        var rank7 = allSquares.Where(p => Mathf.Approximately(p.y, min + 6)).ToList();
        var rank6 = allSquares.Where(p => Mathf.Approximately(p.y, min + 5)).ToList();
        var rank5 = allSquares.Where(p => Mathf.Approximately(p.y, min + 4)).ToList();

        Vector3 kingHome = ChooseSafeBlackKingHome(rank8, rank7, WhitePieces.transform);
        rank8.RemoveAll(p => Mathf.Approximately(p.x, kingHome.x) && Mathf.Approximately(p.y, kingHome.y));
        
        var blackKing = BlackPieces.transform.Find("Black King");
        if (blackKing != null)
        {
            blackKing.gameObject.SetActive(true);
            blackKing.position = kingHome;
        }
        if (HasBoss(BossBattleType.Zerg))
        {
            SetupZergBlack(21, rank6, rank7, rank8, kingHome);
            return;
        }
        if (HasBoss(BossBattleType.Zealots))
        {
            SetupZealotsBlack(rank6, rank7, rank8, kingHome, targetValueOverride: 36, zealotBishops: 6);
            return;
        }
        var blackSquares = new List<Vector3>();
        if (battleCount <= 14)
        {
            blackSquares.AddRange(rank7);
            blackSquares.AddRange(rank8);
        }
        if (battleCount <= 22 && battleCount >= 15)
        {
            blackSquares.AddRange(rank6);
            blackSquares.AddRange(rank7);
            blackSquares.AddRange(rank8);
        }
        if (battleCount >= 23)
        {
            blackSquares.AddRange(rank5);
            blackSquares.AddRange(rank6);
            blackSquares.AddRange(rank7);
            blackSquares.AddRange(rank8);
        }
        // --- Safeguard square: same file as king, on rank 7 (e.g., b8 -> b7) ---
        var guardMatches = rank7.Where(p => Mathf.Approximately(p.x, kingHome.x)).ToList();
        bool hasGuardSquare = guardMatches.Count > 0;
        Vector3 guardSquare = hasGuardSquare ? guardMatches[0] : Vector3.zero;

        if (hasGuardSquare)
        {
            blackSquares.RemoveAll(p =>
                Mathf.Approximately(p.x, guardSquare.x) &&
                Mathf.Approximately(p.y, guardSquare.y));
        }
        var nonKingPrefabs = BlackPrefabs.Where(p => !p.name.Contains("King")).ToList();
        if (nonKingPrefabs.Count == 0)
        {
            DLog.EditorAndDev("[SetupBlackByBattleValue] No non-king prefabs available.");
            return;
        }
        int maxPieces = Mathf.Min(blackSquares.Count, 64); // don't place more pieces than open squares
        int minVal = nonKingPrefabs
            .Select(p => Mathf.Max(1, GetPieceValue(p))) // guard against 0/negative
            .Min();
        
        const int MAX_ATTEMPTS = 200;
        System.Random rnd = new System.Random();

        List<GameObject> bestCombo = null;
        int bestSumSoFar = 0;

        for (int attempt = 0; attempt < MAX_ATTEMPTS; attempt++)
        {
            var shuffled = nonKingPrefabs.OrderBy(_ => rnd.Next()).ToList();
            List<GameObject> pool = new List<GameObject>();

            int theoreticalMinNeeded = Mathf.CeilToInt(targetValue / (float)minVal);
            int repeats = Mathf.Clamp(theoreticalMinNeeded, 8, maxPieces + 8);

            const int PAWN_WEIGHT = 4; // 2 = mild, 4 = pawn-heavy, 6+ = very pawn-heavy
            const float QUEEN_EARLY_CHANCE = 0.1f;
            const float ROOK_EARLY_CHANCE = 0.1f;

            bool IsPawnPrefab(GameObject prefab)
            {
                var pt = prefab.GetComponent<PieceType>();
                return pt != null && pt.TypeName.Equals("Pawn", System.StringComparison.OrdinalIgnoreCase);
            }
            bool IsQueenPrefab(GameObject prefab)
            {
                var pt = prefab.GetComponent<PieceType>();
                return pt != null && pt.TypeName.Equals("Queen", System.StringComparison.OrdinalIgnoreCase);
            }
            bool IsRookPrefab(GameObject prefab)
            {
                var pt = prefab.GetComponent<PieceType>();
                return pt != null && pt.TypeName.Equals("Rook", System.StringComparison.OrdinalIgnoreCase);
            }

            for (int i = 0; i < repeats; i++)
            {
                foreach (var prefab in shuffled)
                {
                    // Reduce queen probability
                    if (battleCount < 15 && IsQueenPrefab(prefab))
                    {
                        if (rnd.NextDouble() > QUEEN_EARLY_CHANCE) continue; 
                    }
                    if (battleCount < 15 && IsRookPrefab(prefab))
                    {
                        if (rnd.NextDouble() > ROOK_EARLY_CHANCE) continue;
                    }
                    int copies = IsPawnPrefab(prefab) ? PAWN_WEIGHT : 1;
                    for (int c = 0; c < copies; c++)
                        pool.Add(prefab);
                }
            }

            var poolShuffled = pool.OrderBy(_ => rnd.Next()).ToList();
            var temp = new List<GameObject>();
            int sum = 0;
            foreach (var prefab in poolShuffled)
            {
                int v = GetPieceValue(prefab);
                if (v <= 0) continue;                  // skip non-positive values, just in case
                if (sum + v > targetValue) continue;   // don't exceed target
                temp.Add(prefab);
                sum += v;
                if (sum == targetValue) break;         // perfect hit, done
                if (temp.Count >= maxPieces) break;    // can't place more than open squares
            }
            if (sum > bestSumSoFar && sum <= targetValue)
            {
                bestSumSoFar = sum;
                bestCombo = new List<GameObject>(temp);
                if (bestSumSoFar == targetValue) break; // early exit on perfect hit
            }
        }
        if (bestCombo == null || bestSumSoFar <= 0)
        {
            DLog.EditorAndDev($"[SetupBlackByBattleValue] No piece combo found for value {targetValue} (best ≤ target was {bestSumSoFar}).");
            return;
        }
        // Place the first generated non-king piece at the safeguard square (in front of king)
        List<GameObject> remaining = bestCombo;
        if (hasGuardSquare && bestCombo.Count > 0)
        {
            var firstPrefab = bestCombo[0];
            var firstInst = Instantiate(firstPrefab, guardSquare, Quaternion.identity, BlackPieces.transform);
            firstInst.SetActive(true);
            remaining = bestCombo.Skip(1).ToList();
        }
        // Place the rest randomized
        foreach (var prefab in remaining.OrderBy(_ => Random.value))
        {
            if (blackSquares.Count == 0) break;
            int idx = Random.Range(0, blackSquares.Count);
            var pos = blackSquares[idx];
            blackSquares.RemoveAt(idx);

            var inst = Instantiate(prefab, pos, Quaternion.identity, BlackPieces.transform);
            inst.SetActive(true);
        }
    }
    void RandomizeBlackSetupByValue()
    {
        float min = ChessUtils.MinCoord;
        var allSquares = Board.transform.Cast<Transform>().Select(t => t.position).ToList();
        var whiteSquares = allSquares
        .Where(p => Mathf.Approximately(p.y, min) || Mathf.Approximately(p.y, min + 1)).ToList();
        // Black rows: rank 7 + 8
        var rank7 = allSquares.Where(p => Mathf.Approximately(p.y, min + 6)).ToList();
        var rank8 = allSquares.Where(p => Mathf.Approximately(p.y, min + 7)).ToList();
        // Build the pool of squares for non-king blacks
        var blackSquares = new List<Vector3>(rank7);
        blackSquares.AddRange(rank8);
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
        //  Try random subsets until sum [lower,upper]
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
    void CountBasedBlack()
    {
        float min = ChessUtils.MinCoord;
        var allSquares = Board.transform.Cast<Transform>().Select(t => t.position).ToList();
        var whiteSquares = allSquares
        .Where(p => Mathf.Approximately(p.y, min) || Mathf.Approximately(p.y, min + 1)).ToList();
        var rank7 = allSquares.Where(p => Mathf.Approximately(p.y, min + 6)).ToList();
        var rank8 = allSquares.Where(p => Mathf.Approximately(p.y, min + 7)).ToList();
        Vector3 kingHome = ChooseSafeBlackKingHome(rank8, rank7, WhitePieces.transform);
        rank8.RemoveAll(p =>
            Mathf.Approximately(p.x, kingHome.x) &&
            Mathf.Approximately(p.y, kingHome.y));
        var blackSquares = new List<Vector3>(rank7);
        blackSquares.AddRange(rank8);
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
    Vector3 ChooseSafeBlackKingHome(List<Vector3> rank8, List<Vector3> rank7, Transform whiteRoot)
    {
        float min = ChessUtils.MinCoord;
        // Only allow files b..g on rank 8 (never a8 or h8)
        var allowed8 = rank8
            .Where(pos =>
            {
                int file = Mathf.RoundToInt(pos.x - min); // 0=a, 7=h
                return file >= 2 && file <= 5;            // b..g
            })
            .ToList();
        // Safety filter, but still MUST stay on rank 8 and within b..g
        var safe8 = allowed8.Where(pos => !IsSquareAttackedByEnemy(pos, whiteRoot)).ToList();
        if (safe8.Count > 0) return safe8[Random.Range(0, safe8.Count)];
        // If none are safe, still pick from b8..g8 anyway (never fall back to rank7)
        if (allowed8.Count > 0) return allowed8[Random.Range(0, allowed8.Count)];
        // Ultra-fallback (shouldn't happen): pick any rank8
        return rank8[Random.Range(0, rank8.Count)];
    }
    int GetTargetValue(int battleCount)
    {
        var table = new Dictionary<int, int>
        {
        { 0, 3 },
         { 1, 5 },
          { 2, 7 },
           { 3, 9 },
            { 4, 11 },
        { 5, 13 },
         { 6, 15 },
          { 7, 17 },
           { 8, 19 },
            { 9, 21 },
        {10, 24 },
         {11, 27 },
          {12, 30 },
           {13, 33 },
            {14, 36 },
        {15, 39 },
        };
        if (battleCount <= 15) return table[battleCount];
        if (battleCount <= 24 && battleCount >=16) return 39 + (battleCount - 15) * 3;
        if (battleCount <= 34 && battleCount >=25) return 66 + (battleCount - 23) * 4;
        return 120 + (battleCount - 34) * 5;
    }
    int GetBattleReward(int battleCount)
    {
        if (battleCount >= 0 && battleCount <= 4)
            return 2;
        else if (battleCount >= 5 && battleCount <= 9)
            return 3;
        else if (battleCount >= 10 && battleCount <= 14)
            return 3;
        else if (battleCount >= 15 && battleCount <= 19)
            return 4;
        else if (battleCount >= 20 && battleCount <= 24)
            return 4;
        else if (battleCount >= 25 && battleCount <= 34)
            return 5;
        else
            return 6;
    }
    int GetMateReward(int battleCount)
    {
        if (battleCount >= 0 && battleCount <= 4)
            return 2;
        else if (battleCount >= 5 && battleCount <= 9)
            return 2;
        else if (battleCount >= 10 && battleCount <= 14)
            return 3;
        else if (battleCount >= 15 && battleCount <= 19)
            return 3;
        else if (battleCount >= 20 && battleCount <= 24)
            return 4;
        else if (battleCount >= 25 && battleCount <= 34)
            return 5;
        else
            return 5;
    }
    void Update()
    {
        if (GameMenuOverlay.InputLocked) return;
        if (AnyPiecesMoving()) return;
        lastMoveCapturedInspector = LastMoveCaptured; // Sync inspector field
        if (Input.GetMouseButtonDown(1))
        {
            if (!IsInShopPhase && !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                DeselectPiece();
            }
            return; // stop further click handling this frame
        }
        if (!Input.GetMouseButtonDown(0)) return;
        if (IsInShopPhase) return;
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

            var mover = SelectedPiece.GetComponent<PieceController>();
            Vector3 target = new Vector3(box.transform.position.x, box.transform.position.y, SelectedPiece.transform.position.z);

            bool moved = mover.MovePiece(target); // uses default castling=false, force=false

            if (moved)
            {
                PlaySfx(PickRandom(sfxMoveToEmptyClips));
                StartCoroutine(PlayLandFXNearArrival(mover, target));
            }
        }
    }
    public void SaveCurrentWhiteLayout(int battleNumber)
    {
        var layout = new BoardLayout();

        foreach (Transform piece in WhitePieces.transform)
        {
            if (!piece.gameObject.activeSelf) continue;

            string rawName = piece.name.Replace("(Clone)", "").Trim();
            int parenIndex = rawName.IndexOf(" (");
            if (parenIndex != -1)
                rawName = rawName.Substring(0, parenIndex).Trim();

            layout.whitePieces.Add(new PiecePosition
            {
                prefabName = rawName,
                position = piece.position
            });
        }

        WhiteLayoutStorage.SaveLayout(battleNumber, layout);

        DLog.DevOnly($"[SAVE] Layout_{battleNumber} saved with {layout.whitePieces.Count} pieces.");
    }
    private Coroutine instantiateWhiteCo;
    public void LoadWhiteLayout(BoardLayout layout, int battleNumber)
    {
        if (layout == null)
        {
            DLog.EditorAndDev("[LOAD] Provided BoardLayout is null.");
            return;
        }

        // Destroy all existing white pieces
        foreach (Transform child in WhitePieces.transform)
            Destroy(child.gameObject);

        if (instantiateWhiteCo != null)
            StopCoroutine(instantiateWhiteCo);

        instantiateWhiteCo = StartCoroutine(InstantiateWhitePieces_Co(layout, battleNumber));
    }
    public void LoadWhiteLayout(int battleNumber)
    {
        if (!WhiteLayoutStorage.TryLoadLayout(battleNumber, out var layout) || layout == null)
        {
            DLog.EditorAndDev($"[LOAD] Layout_{battleNumber} is empty or missing.");
            return;
        }

        LoadWhiteLayout(layout, battleNumber);
    }
    public BoardLayout CaptureCurrentWhiteLayout()
    {
        var layout = new BoardLayout();

        foreach (Transform piece in WhitePieces.transform)
        {
            if (!piece.gameObject.activeSelf) continue;

            string rawName = piece.name.Replace("(Clone)", "").Trim();
            int parenIndex = rawName.IndexOf(" (");
            if (parenIndex != -1)
                rawName = rawName.Substring(0, parenIndex).Trim();

            layout.whitePieces.Add(new PiecePosition
            {
                prefabName = rawName,
                position = piece.position
            });
        }

        return layout;
    }
    private IEnumerator InstantiateWhitePieces_Co(BoardLayout layout, int battleNumber)
    {
        // Let Destroy() complete
        yield return null;
        
        int placed = 0;
        foreach (var data in layout.whitePieces)
        {
            GameObject prefab = WhitePiecePrefabs.FirstOrDefault(p => p.name == data.prefabName);
            if (prefab != null)
            {
                GameObject piece = Instantiate(prefab, data.position, Quaternion.identity, WhitePieces.transform);
                piece.name = prefab.name;

                piece.tag = "White";

                var c = ChessUtils.WorldToCoord(piece.transform.position);
                piece.transform.position = ChessUtils.CoordToWorld(c, piece.transform.position.z);
                                
                placed++;
            }
            else
            {
                DLog.EditorAndDev($"[LOAD] Missing prefab: {data.prefabName}");
            }
        }

        DLog.DevOnly($"[LOAD] Layout_{battleNumber} loaded. {placed} pieces placed.");
        RefreshLeylineManaHighlights();

        if (_pendingUpgradeShopRestore)
        {
            _pendingUpgradeShopRestore = false;
            SwitchShopMode(ShopMode.Upgrade);
        }
    }
    void EnsurePieceControllerRefsAssigned()
    {
        if (WhitePieces != null)
        {
            foreach (var pc in WhitePieces.GetComponentsInChildren<PieceController>(true))
            {
                if (pc == null) continue;
                if (pc.GameController == null) pc.GameController = this;
                if (pc.WhitePieces == null) pc.WhitePieces = WhitePieces;
                if (pc.BlackPieces == null) pc.BlackPieces = BlackPieces;
            }
        }
        if (BlackPieces != null)
        {
            foreach (var pc in BlackPieces.GetComponentsInChildren<PieceController>(true))
            {
                if (pc == null) continue;
                if (pc.GameController == null) pc.GameController = this;
                if (pc.WhitePieces == null) pc.WhitePieces = WhitePieces;
                if (pc.BlackPieces == null) pc.BlackPieces = BlackPieces;
            }
        }
    }
    public void OnSaveButtonClicked()
    {
        if (!IsInShopPhase)
        {
            DLog.EditorAndDev("[Save] Only save during the shop phase.");
            return;
        }

        SaveSystem.SaveGame(this);
    }
    public void OnLoadButtonClicked()
    {
        if (!IsInShopPhase)
        {
            DLog.EditorAndDev("[Load] Only load from menu.");
            return;
        }

        SaveSystem.LoadGame(this);
    }
    private void EnsureSfxSource()
    {
        if (sfxSource != null) return;

        var go = new GameObject("SFX_Source");
        go.transform.SetParent(transform, false);

        sfxSource = go.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f; // 2D
    }
    private void PlaySfx(AudioClip clip, float volMul = 1f)
    {
        if (clip == null) return;

        // tiny debounce so double-click / multi-hit raycasts don't spam
        if (Time.unscaledTime - _lastSfxTime < sfxMinInterval) return;
        _lastSfxTime = Time.unscaledTime;

        EnsureSfxSource();
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume) * volMul);
    }
    private AudioClip PickRandom(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;

        return clips[Random.Range(0, clips.Length)];
    }
    #endregion
    ///////////////
    #region //Bosses//
    [SerializeField] private TMP_FontAsset banditPopupFont;
    [SerializeField] private float banditPopupFontSize = 6f;
    [SerializeField] private Vector3 banditPopupOffset = new Vector3(0f, 0.5f, -0.5f);
    [SerializeField] private float banditPopupLifetime = 1f;
    [SerializeField] private float banditPopupRiseSpeed = 0.4f;
    [SerializeField] private TMP_FontAsset bossPopupFont;
    [SerializeField] private float bossPopupFontSize = 6f;
    [SerializeField] private Vector3 bossPopupOffset = new Vector3(0f, 0.5f, -0.5f);
    [SerializeField] private float bossPopupLifetime = 2f;
    [SerializeField] private float bossPopupRiseSpeed = 0.45f;
    [Tooltip("World-space bench UI that displays queued Durable pieces and their comeback countdowns")]
    [SerializeField] private DurableBenchUI durableBenchUI;
    private int aiMovesRemainingThisBlackTurn = 0;
    public enum BossBattleType
    {
        None,
        Bandits,
        Tempo,
        Deathrattle,
        Disarm,
        Zerg,
        Durable,
        Morale,
        Zealots
    }
    [SerializeField] private bool enableBossBattles = true;
    [Tooltip("Background sprite prefab instantiated as a child of each zealot bishop during the Zealots boss battle")]
    [SerializeField] private GameObject zealotBishopBackgroundPrefab;
    [Tooltip("Local Y offset of the background prefab relative to the bishop (positive = above)")]
    [SerializeField] private float zealotBishopBackgroundOffsetY = 0f;
    private readonly List<BossBattleType> activeBossBattles = new List<BossBattleType>();
    private bool HasBoss(BossBattleType boss) => activeBossBattles.Contains(boss);
    private bool AnyBossActive() => activeBossBattles.Count > 0 && !IsInShopPhase;
    private readonly Dictionary<int, List<BossBattleType>> bossPicksByBattleCount
    = new Dictionary<int, List<BossBattleType>>();
    public IReadOnlyList<BossBattleType> ActiveBosses => activeBossBattles;
    public event System.Action<int, IReadOnlyList<BossBattleType>> OnBossesSelected;
    public bool BossBattleActive => IsBossBattleActive();
    public int CurrentBattleCount => ProgressTracker.BattleCount;
    private bool IsBossBattleActive()
    {
        return activeBossBattles.Count > 0
            && !IsInShopPhase;
    }
    private void OnBossBattleStarted(int battleCount, List<BossBattleType> bosses)
    {
        if (bosses.Contains(BossBattleType.Morale))
        {
            morale_LastWhitePieceCount = CountActivePieces(WhitePieces.transform);
            morale_ConsecutiveWhiteLossTurns = 0;
            DLog.EditorAndDev("[Morale] Initialized.");
        }
    }
    private void OnTurnStarted(bool whiteToMove)
    {
        
    }
    private void OnTurnEnded(bool whiteJustMoved)
    {
        
    }
    private void OnPieceCaptured(GameObject capturedPiece, GameObject capturerPiece)
    {
        // UPCrysP gains +1 mana each time it captures an enemy
        if (capturerPiece != null && capturerPiece.tag == "White"
            && CleanName(capturerPiece.name) == "UPCrysP")
        {
            AddMana(1);
            DLog.EditorAndDev("[UPCrysP] Captured an enemy — +1 mana.");
        }
        // ThundMB: electrified piece captures → chain zap
        if (capturerPiece != null && capturerPiece.tag == "White" && capturedPiece != null)
        {
            var capturerPC = capturerPiece.GetComponent<PieceController>();
            if (capturerPC != null && capturerPC.IsElectrified)
            {
                capturerPC.IsElectrified = false;
                bool destroys = capturerPC.ElectrifyDestroys;
                capturerPC.ElectrifyDestroys = false;
                DLog.EditorAndDev($"[ThundMB] Chain zap triggered by {capturerPiece.name} (destroys={destroys}).");
                ApplyThunderChain(capturedPiece.transform.position, destroys);
            }
        }
    }
    private bool IsBoss(BossBattleType boss)
    {
        return IsBossBattleActive() && activeBossBattles.Contains(boss);
    }
    private void SelectBossBattleIfNeeded(int battleCount)
    {
        if (!enableBossBattles)
        {
            activeBossBattles.Clear();
            return;
        }
        var pool = GetBossPoolForBattleCount(battleCount);
        if (pool == null || pool.Count == 0)
        {
            activeBossBattles.Clear();
            return;
        }
        if (bossPicksByBattleCount.TryGetValue(battleCount, out var picked) && picked != null && picked.Count > 0)
        {
            activeBossBattles.Clear();
            activeBossBattles.AddRange(picked);

            OnBossesSelected?.Invoke(battleCount, activeBossBattles);

            return;
        }
        int picksNeeded = (battleCount == 19) ? 2 : 1;
        picksNeeded = Mathf.Clamp(picksNeeded, 1, pool.Count);

        // pick distinct bosses
        var temp = new List<BossBattleType>(pool);
        for (int i = 0; i < temp.Count; i++)
        {
            int j = Random.Range(i, temp.Count);
            (temp[i], temp[j]) = (temp[j], temp[i]);
        }

        var chosen = temp.Take(picksNeeded).ToList();

        bossPicksByBattleCount[battleCount] = chosen;

        activeBossBattles.Clear();
        activeBossBattles.AddRange(chosen);

        DLog.EditorAndDev($"[BossBattle] BattleCount={battleCount} selected: {string.Join(", ", chosen)}");

        OnBossBattleStarted(battleCount, chosen);
        OnBossesSelected?.Invoke(battleCount, activeBossBattles);
    }
    private List<BossBattleType> GetBossPoolForBattleCount(int battleCount)
    {
        switch (battleCount)
        {
            case 4:
                return new List<BossBattleType> { BossBattleType.Bandits, BossBattleType.Tempo, BossBattleType.Deathrattle };

            case 9:
                return new List<BossBattleType> { BossBattleType.Disarm, BossBattleType.Zerg, BossBattleType.Durable };

            case 14:
                return new List<BossBattleType> { BossBattleType.Morale, BossBattleType.Zealots };

            case 19:
                return new List<BossBattleType>
                {
                    BossBattleType.Bandits,
                    BossBattleType.Tempo,
                    BossBattleType.Deathrattle,
                    BossBattleType.Disarm,
                    BossBattleType.Durable,
                    BossBattleType.Morale,
                    BossBattleType.Zealots
                };
            default:
                return null;
        }
    }
    private bool IsTempoBattleActive() => HasBoss(BossBattleType.Tempo) && !IsInShopPhase;
    private bool IsBanditsBattleActive() => HasBoss(BossBattleType.Bandits) && !IsInShopPhase;
    private bool IsDurableBattleActive() => HasBoss(BossBattleType.Durable) && !IsInShopPhase;
    private bool IsDeathrattleBattleActive() => HasBoss(BossBattleType.Deathrattle) && !IsInShopPhase;
    private bool IsDisarmBattleActive() => HasBoss(BossBattleType.Disarm) && !IsInShopPhase;
    private bool IsMoraleBattleActive() => HasBoss(BossBattleType.Morale) && !IsInShopPhase;
    private bool IsZealotsBattleActive() => HasBoss(BossBattleType.Zealots) && !IsInShopPhase;
    private void InitDeathrattlePieces()
    {
        deathrattlePieceIds.Clear();
        if (!IsDeathrattleBattleActive()) return;

        var candidates = BlackPieces.GetComponentsInChildren<PieceController>()
            .Where(pc => pc.gameObject.activeSelf && !pc.IsKing && !pc.gameObject.name.Contains("King"))
            .Select(pc => pc.gameObject)
            .ToList();

        // Fisher-Yates shuffle then pick up to 3
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            var tmp = candidates[i];
            candidates[i] = candidates[j];
            candidates[j] = tmp;
        }

        int count = Mathf.Min(3, candidates.Count);
        for (int i = 0; i < count; i++)
        {
            deathrattlePieceIds.Add(candidates[i].GetInstanceID());
            if (DeathrattleMarkerPrefab != null)
            {
                var marker = Instantiate(DeathrattleMarkerPrefab, candidates[i].transform);
                marker.transform.localPosition = new Vector3(0f, deathrattleMarkerOffsetY, 0f);
            }
            DLog.EditorAndDev($"[Deathrattle] Marked piece: {candidates[i].name}");
        }
    }
    private void TryQueueDeathrattleOnWhiteCapture(Vector3 destinationWorld, int blackBefore, int blackAfter, GameObject capturedPiece)
    {
        if (!IsDeathrattleBattleActive()) return;
        bool didCaptureBlack = blackAfter < blackBefore;
        if (!didCaptureBlack) return;
        if (capturedPiece == null) return;
        if (!deathrattlePieceIds.Contains(capturedPiece.GetInstanceID())) return;
        StartCoroutine(DeathrattleKillCapturer_Co(destinationWorld));
    }
    private IEnumerator DeathrattleKillCapturer_Co(Vector3 destinationWorld)
    {
        yield return new WaitUntil(() => !AnyPiecesMoving());
        GameObject occupier = GetPieceOnPosition(destinationWorld.x, destinationWorld.y);
        if (occupier == null) yield break;
        if (!occupier.activeSelf) yield break;
        if (occupier.tag != "White") yield break;
        var pc = occupier.GetComponent<PieceController>();
        // Don't kill kings
        bool isKing = (pc != null && pc.IsKing) || occupier.name.Contains("King");
        if (isKing) yield break;
        // "Destroy" capturer
        occupier.SetActive(false);
        Destroy(occupier);
        LastMoveCaptured = true;
        // Clean selection if the player had that piece selected
        if (SelectedPiece == occupier)
            DeselectPiece();
        DLog.EditorAndDev($"[Deathrattle] Capturer {occupier.name} died on capture.");
    }
    private void TryBanditsSpawnBeforeBlackPlays()
    {
        if (!IsBanditsBattleActive()) return;
        if (WhiteTurn) return;
        if (turnCounter < 8) return;
        if (turnCounter % 8 != 0) return;
        bool spawned = SpawnBanditPieceRank7Or8_NoCheckOnWhiteKing();
        if (spawned)
        {
            SyncEngineNow();
        }
    }
    private bool SpawnBanditPieceRank7Or8_NoCheckOnWhiteKing()
    {
        var whiteKingPc = WhitePieces.GetComponentsInChildren<PieceController>()
            .FirstOrDefault(p => p != null && p.gameObject.activeSelf && p.tag == "White" && p.name.Contains("King"));
        if (whiteKingPc == null) return false;
        Vector3 whiteKingPos = whiteKingPc.transform.position;
        var banditPrefabs = new List<GameObject>();
        bool IsType(GameObject p, string typeName)
        {
            if (p == null) return false;

            var pt = p.GetComponent<PieceType>();
            if (pt != null && pt.TypeName != null &&
                pt.TypeName.Equals(typeName, System.StringComparison.OrdinalIgnoreCase))
                return true;
            return p.name.IndexOf(typeName, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
        foreach (var prefab in BlackPrefabs)
        {
            if (IsType(prefab, "Pawn") || IsType(prefab, "Knight") || IsType(prefab, "Bishop"))
        banditPrefabs.Add(prefab);
        }
        if (banditPrefabs.Count == 0)
        {
            DLog.EditorAndDev("[Bandits] No Pawn/Knight/Bishop prefabs found in BlackPrefabs.");
            return false;
        }
        float min = ChessUtils.MinCoord;
        var allSquares = Board.transform.Cast<Transform>().Select(t => t.position).ToList();
        var rank7or8 = allSquares
            .Where(p => Mathf.Approximately(p.y, min + 6) || Mathf.Approximately(p.y, min + 7))
            .ToList();
        if (rank7or8.Count == 0) return false;
        float z = 0f;
        var blackKingT = BlackPieces.transform.Find("Black King");
        if (blackKingT != null) z = blackKingT.position.z;
        int attempts = Mathf.Min(60, rank7or8.Count * 3);
        for (int i = 0; i < attempts; i++)
        {
            var prefab = banditPrefabs[Random.Range(0, banditPrefabs.Count)];
            var tile = rank7or8[Random.Range(0, rank7or8.Count)];
            if (GetPieceOnPosition(tile.x, tile.y) != null)
                continue;
            Vector3 spawnPos = new Vector3(tile.x, tile.y, z);
            // Spawn, then validate "does NOT give check"
            var piece = Instantiate(prefab, spawnPos, Quaternion.identity, BlackPieces.transform);
            piece.tag = "Black";
            piece.name = prefab.name;
            EnsurePieceControllerRefsAssigned();
            var pc = piece.GetComponent<PieceController>();
            if (pc != null)
            {
                if (pc.ValidateMovement(spawnPos, whiteKingPos, out _, excludeCheck: true))
                {
                    Destroy(piece);
                    continue;
                }
            }
            DLog.EditorAndDev($"[Bandits] Spawned {piece.name} at {ChessUtils.WorldToCoord(spawnPos)} on Black's turn.");
            ShowBanditPopupOnPiece(piece, "!");
            return true;
        }
        DLog.EditorAndDev("[Bandits] Could not find a valid spawn tile (empty + no check).");
        return false;
    }
    private void ShowBossPopupText(string text, Vector3 worldPos, Transform parent = null)
    {
        var go = new GameObject($"BossPopup_{text}");
        go.transform.position = worldPos + bossPopupOffset;
        if (parent != null)
            go.transform.SetParent(parent, worldPositionStays: true);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.font = (bossPopupFont != null) ? bossPopupFont : banditPopupFont;
        tmp.fontSize = bossPopupFontSize > 0 ? bossPopupFontSize : banditPopupFontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        if (tmp.fontSharedMaterial != null)
            tmp.fontSharedMaterial = new Material(tmp.fontSharedMaterial);
        var mr = tmp.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 1000;
        StartCoroutine(AnimateAndDestroyPopup(go.transform, bossPopupLifetime, bossPopupRiseSpeed));
    }
    public void ShowCoinPopupOnPiece(GameObject piece, int coins)
    {
        ShowBanditPopupOnPiece(piece, "+" + coins);
    }
    private void ShowBanditPopupOnPiece(GameObject piece, string text = "!")
    {
        if (piece == null) return;
        var go = new GameObject($"BanditPopup_{text}");
        go.transform.position = piece.transform.position + banditPopupOffset;
        go.transform.SetParent(piece.transform, worldPositionStays: true);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.font = banditPopupFont;
        tmp.fontSize = banditPopupFontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        if (tmp.fontSharedMaterial != null)
            tmp.fontSharedMaterial = new Material(tmp.fontSharedMaterial);
        var mr = tmp.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 1000;
        StartCoroutine(AnimateAndDestroyPopup(go.transform, banditPopupLifetime, banditPopupRiseSpeed));
    }
    private void ShowBanditPopupAtPosition(Vector3 worldPos, string text = "!")
    {
        var go = new GameObject($"BanditPopup_{text}");
        go.transform.position = worldPos + banditPopupOffset;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.font = banditPopupFont;
        tmp.fontSize = banditPopupFontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        if (tmp.fontSharedMaterial != null)
            tmp.fontSharedMaterial = new Material(tmp.fontSharedMaterial);
        var mr = tmp.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 1000;
        StartCoroutine(AnimateAndDestroyPopup(go.transform, banditPopupLifetime, banditPopupRiseSpeed));
    }
    private System.Collections.IEnumerator AnimateAndDestroyPopup(Transform t, float lifetime, float riseSpeed)
    {
        if (t == null) yield break;
        float elapsed = 0f;
        Vector3 start = t.position;
        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;
            if (t == null) yield break;
            t.position = start + new Vector3(0f, riseSpeed * elapsed, 0f);
            yield return null;
        }
        if (t != null)
            Destroy(t.gameObject);
    }
    private GameObject FindBlackPawnPrefab()
    {
        foreach (var p in BlackPrefabs)
        {
            if (p == null) continue;
            if (p.name.Contains("King")) continue;

            var pt = p.GetComponent<PieceType>();
            if (pt != null && !string.IsNullOrEmpty(pt.TypeName) &&
                pt.TypeName.Equals("Pawn", System.StringComparison.OrdinalIgnoreCase))
                return p;

            // fallback to prefab name: "Black Pawn"
            string n = CleanName(p.name);
            if (!string.IsNullOrEmpty(n) &&
                n.IndexOf("Pawn", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return p;
        }
        return null;
    }
    private void SetupZergBlack(int pawnCount, List<Vector3> rank6, List<Vector3> rank7, List<Vector3> rank8, Vector3 kingHome)
    {
        var pawnPrefab = FindBlackPawnPrefab();
        if (pawnPrefab == null)
        {
            DLog.EditorAndDev("[Zerg] No Black Pawn prefab found in BlackPrefabs.");
            return;
        }

        // Build the 3-rank pool (rank6/7/8)
        var squares = new List<Vector3>();
        squares.AddRange(rank6);
        squares.AddRange(rank7);
        squares.AddRange(rank8);

        // Never place on the king square
        squares.RemoveAll(p => Mathf.Approximately(p.x, kingHome.x) && Mathf.Approximately(p.y, kingHome.y));

        // Optional: keep your existing "guard square" empty (same file as king, on rank7)
        var guardMatches = rank7.Where(p => Mathf.Approximately(p.x, kingHome.x)).ToList();
        if (guardMatches.Count > 0)
        {
            Vector3 guardSquare = guardMatches[0];
            squares.RemoveAll(p => Mathf.Approximately(p.x, guardSquare.x) && Mathf.Approximately(p.y, guardSquare.y));
        }

        // Filter to currently-empty squares (should be empty after cleanup, but safe)
        squares = squares.Where(p => GetPieceOnPosition(p.x, p.y) == null).ToList();

        if (squares.Count < pawnCount)
        {
            DLog.EditorAndDev($"[Zerg] Not enough empty squares for {pawnCount} pawns. Available={squares.Count}");
            pawnCount = squares.Count;
        }

        // Use king's Z for consistent layering
        float z = 0f;
        var blackKing = BlackPieces.transform.Find("Black King");
        if (blackKing != null) z = blackKing.position.z;

        // Randomly choose pawnCount squares, spawn pawns
        for (int i = 0; i < pawnCount; i++)
        {
            int idx = Random.Range(0, squares.Count);
            Vector3 pos = squares[idx];
            squares.RemoveAt(idx);

            var go = Instantiate(pawnPrefab, new Vector3(pos.x, pos.y, z), Quaternion.identity, BlackPieces.transform);
            go.tag = "Black";
            go.name = pawnPrefab.name;
            go.SetActive(true);
        }

        EnsurePieceControllerRefsAssigned();
        DLog.EditorAndDev($"[Zerg] Spawned {pawnCount} pawns across ranks 6-8.");
    }
    private class DurableRespawnEntry
    {
        public GameObject pieceRef;   // if the captured object still exists (likely SetActive(false))
        public string prefabKey;      // fallback key if pieceRef is destroyed later
        public int dueWhiteTurn;      // turnCounter value when it should return
        public Sprite cachedSprite;   // captured at queue time; pieceRef may be destroyed later
    }
    private readonly List<DurableRespawnEntry> durableQueue = new List<DurableRespawnEntry>();
    private void QueueDurableRespawnForCapturedBlack(GameObject capturedBlackPiece)
    {
        if (!IsDurableBattleActive()) return;
        if (capturedBlackPiece == null) return;
        if (capturedBlackPiece.tag != "Black") return;
        var pc = capturedBlackPiece.GetComponent<PieceController>();
        bool isKing = (pc != null && pc.IsKing) || capturedBlackPiece.name.Contains("King");
        if (isKing) return;
        int delay = Random.Range(5, 10); // 5..9 inclusive
        int due = turnCounter + delay;
        ShowBossPopupText($"{delay}", capturedBlackPiece.transform.position, Board.transform);
        durableQueue.Add(new DurableRespawnEntry
        {
            pieceRef = capturedBlackPiece,
            prefabKey = CleanName(capturedBlackPiece.name),
            dueWhiteTurn = due,
            cachedSprite = capturedBlackPiece.GetComponent<SpriteRenderer>()?.sprite
        });
        DLog.EditorAndDev($"[Durable] Queued {capturedBlackPiece.name} to return on white turn {due} (delay {delay}).");
        RefreshDurableBench();
    }
    private void ProcessDurableRespawnsIfAny()
    {
        if (!IsDurableBattleActive()) return;
        if (durableQueue.Count == 0) return;
        // Try to respawn anything due now (or overdue)
        for (int i = durableQueue.Count - 1; i >= 0; i--)
        {
            var e = durableQueue[i];
            if (e == null) { durableQueue.RemoveAt(i); continue; }
            if (turnCounter < e.dueWhiteTurn) continue;

            bool success = TryRespawnDurableEntry(e);
            if (success)
            {
                durableQueue.RemoveAt(i);
                SyncEngineNow(); // keep Stockfish/FEN in sync
            }
            else
            {
                // If ranks 8/7/6 are full, try again next turn instead of losing the piece
                e.dueWhiteTurn += 1;
                DLog.EditorAndDev($"[Durable] No space to respawn {e.prefabKey}. Delaying to white turn {e.dueWhiteTurn}.");
            }
        }
        RefreshDurableBench();
    }
    private void RefreshDurableBench()
    {
        if (durableBenchUI == null) return;
        if (!IsDurableBattleActive())
        {
            durableBenchUI.Refresh(null);
            return;
        }
        var slots = new List<DurableBenchUI.SlotData>();
        foreach (var e in durableQueue)
        {
            if (e == null) continue;
            Sprite spr = e.cachedSprite;
            slots.Add(new DurableBenchUI.SlotData
            {
                sprite = spr,
                turnsLeft = Mathf.Max(0, e.dueWhiteTurn - turnCounter)
            });
        }
        durableBenchUI.Refresh(slots);
    }
    private bool TryRespawnDurableEntry(DurableRespawnEntry e)
    {
        // Find an empty square, prioritizing rank 8 then 7 then 6
        if (!TryGetDurableSpawnSquare(out Vector3 spawnSquare))
            return false;
        float z = 0f;
        var blackKing = BlackPieces.transform.Find("Black King");
        if (blackKing != null) z = blackKing.position.z;
        Vector3 spawnPos = new Vector3(spawnSquare.x, spawnSquare.y, z);
        if (e.pieceRef != null)
        {
            e.pieceRef.transform.SetParent(BlackPieces.transform);
            e.pieceRef.transform.position = spawnPos;
            e.pieceRef.tag = "Black";
            e.pieceRef.SetActive(true);
            EnsurePieceControllerRefsAssigned();
            DLog.EditorAndDev($"[Durable] Respawned existing {e.prefabKey} at {ChessUtils.WorldToCoord(spawnPos)}.");
            ShowBanditPopupOnPiece(e.pieceRef, "!");
            return true;
        }
        var prefab = FindBlackPrefabByKey(e.prefabKey);
        if (prefab == null)
        {
            DLog.EditorAndDev($"[Durable] Could not find prefab for key '{e.prefabKey}'. Dropping respawn.");
            return true; // treat as handled to avoid infinite retry
        }
        var go = Instantiate(prefab, spawnPos, Quaternion.identity, BlackPieces.transform);
        go.tag = "Black";
        go.name = prefab.name;
        go.SetActive(true);
        EnsurePieceControllerRefsAssigned();
        DLog.EditorAndDev($"[Durable] Respawned NEW {go.name} at {ChessUtils.WorldToCoord(spawnPos)}.");
        ShowBanditPopupOnPiece(go, "!");
        return true;
    }
    private bool TryGetDurableSpawnSquare(out Vector3 square)
    {
        square = default;
        // Ranks are Y = MinCoord + (rank-1)
        // rank8 => +7, rank7 => +6, rank6 => +5
        var candidates8 = GetEmptySquaresOnRank(8);
        if (candidates8.Count > 0) { square = candidates8[Random.Range(0, candidates8.Count)]; return true; }
        var candidates7 = GetEmptySquaresOnRank(7);
        if (candidates7.Count > 0) { square = candidates7[Random.Range(0, candidates7.Count)]; return true; }
        var candidates6 = GetEmptySquaresOnRank(6);
        if (candidates6.Count > 0) { square = candidates6[Random.Range(0, candidates6.Count)]; return true; }
        return false;
    }
    private List<Vector3> GetEmptySquaresOnRank(int rank)
    {
        float min = ChessUtils.MinCoord;
        float targetY = min + (rank - 1);
        var squares = Board.transform.Cast<Transform>()
            .Select(t => t.position)
            .Where(p => Mathf.Approximately(p.y, targetY))
            .ToList();
        squares = squares
            .Where(p => GetPieceOnPosition(p.x, p.y) == null)
            .ToList();
        return squares;
    }
    private GameObject FindBlackPrefabByKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        foreach (var p in BlackPrefabs)
        {
            if (p == null) continue;
            if (CleanName(p.name) == key) return p;
        }
        return null;
    }
    private void TryDisarmBeforeBlackPlays()
    {
        if (!IsDisarmBattleActive()) return;
        if (WhiteTurn) return;
        if (turnCounter < 3) return;
        if (turnCounter % 3 != 0) return;
        bool changed = DisarmRandomCustomWhitePiece();
        if (changed)
            SyncEngineNow();
    }
    private GameObject FindRegularWhitePrefabForType(string typeName)
    {
        if (string.IsNullOrEmpty(typeName)) return null;
        string wanted = NormalizePieceName("White " + typeName); // e.g. "whitepawn"
        foreach (var p in WhitePiecePrefabs)
        {
            if (p == null) continue;
            var pt = p.GetComponent<PieceType>();
            if (pt == null || string.IsNullOrEmpty(pt.TypeName)) continue;
            if (!pt.TypeName.Equals(typeName, System.StringComparison.OrdinalIgnoreCase))
                continue;
            if (NormalizePieceName(p.name) == wanted)
                return p;
        }
        foreach (var p in WhitePiecePrefabs)
        {
            if (p == null) continue;
            var pt = p.GetComponent<PieceType>();
            if (pt != null && pt.TypeName != null &&
                pt.TypeName.Equals(typeName, System.StringComparison.OrdinalIgnoreCase))
                return p;
        }
        return null;
    }
    private bool DisarmRandomCustomWhitePiece()
    {
        var candidates = new List<PieceController>();
        foreach (Transform child in WhitePieces.transform)
        {
            if (child == null || !child.gameObject.activeSelf) continue;
            if (child.tag != "White") continue;
            var pc = child.GetComponent<PieceController>();
            if (pc == null) continue;
            if (pc.IsKing || child.name.Contains("King")) continue;
            var pt = child.GetComponent<PieceType>();
            if (pt == null || string.IsNullOrEmpty(pt.TypeName)) continue;
            string typeName = pt.TypeName;
            bool supported =
                typeName.Equals("Pawn", System.StringComparison.OrdinalIgnoreCase) ||
                typeName.Equals("Bishop", System.StringComparison.OrdinalIgnoreCase) ||
                typeName.Equals("Knight", System.StringComparison.OrdinalIgnoreCase) ||
                typeName.Equals("Rook", System.StringComparison.OrdinalIgnoreCase) ||
                typeName.Equals("Queen", System.StringComparison.OrdinalIgnoreCase);
            if (!supported) continue;
            if (IsRegularWhitePieceInstanceName(child.name, typeName)) continue;
            candidates.Add(pc);
        }
        if (candidates.Count == 0)
        {
            DLog.EditorAndDev("[Disarm] No custom white pieces found to disarm.");
            return false;
        }
        var victim = candidates[Random.Range(0, candidates.Count)];
        var victimGO = victim.gameObject;
        var victimType = victimGO.GetComponent<PieceType>();
        string typeNameVictim = victimType != null ? victimType.TypeName : null;
        var regular = FindRegularWhitePrefabForType(typeNameVictim);
        if (regular == null) return false;
        Vector3 pos = victimGO.transform.position;
        Quaternion rot = victimGO.transform.rotation;
        if (SelectedPiece == victimGO)
        DeselectPiece();
        victimGO.SetActive(false);
        Destroy(victimGO);
        var newGO = Instantiate(regular, pos, rot, WhitePieces.transform);
        newGO.tag = "White";
        newGO.name = regular.name;
        newGO.SetActive(true);
        EnsurePieceControllerRefsAssigned();
        ShowBanditPopupOnPiece(newGO, "x");
        DLog.EditorAndDev($"[Disarm] Replaced custom {typeNameVictim} with regular {regular.name} at {ChessUtils.WorldToCoord(pos)}.");
        return true;
    }
    private bool IsRegularWhiteName(string objName, string typeName)
    {
        if (string.IsNullOrEmpty(objName) || string.IsNullOrEmpty(typeName))
            return false;
        bool hasWhite = objName.IndexOf("White", System.StringComparison.OrdinalIgnoreCase) >= 0;
        bool hasType  = objName.IndexOf(typeName, System.StringComparison.OrdinalIgnoreCase) >= 0;
        return hasWhite && hasType;
    }
    private string NormalizePieceName(string n)
    {
        if (string.IsNullOrEmpty(n)) return "";
        n = n.Replace("(Clone)", "");
        n = n.Replace(" ", "");
        n = n.Replace("_", "");
        return n.Trim().ToLowerInvariant();
    }
    private bool IsRegularWhitePieceInstanceName(string instanceName, string typeName)
    {
        string n = NormalizePieceName(instanceName);
        string t = NormalizePieceName(typeName);
        return n == ("white" + t);
    }
    private int morale_LastWhitePieceCount = -1;
    private int morale_ConsecutiveWhiteLossTurns = 0;
    private void TryMoraleAfterBlackTurn()
    {
        if (!IsMoraleBattleActive()) return;
        int current = CountActivePieces(WhitePieces.transform);
        if (morale_LastWhitePieceCount < 0)
        {
            morale_LastWhitePieceCount = current;
            morale_ConsecutiveWhiteLossTurns = 0;
            return;
        }
        bool whiteLostThisTurn = current < morale_LastWhitePieceCount;
        if (whiteLostThisTurn)
            morale_ConsecutiveWhiteLossTurns++;
        else
            morale_ConsecutiveWhiteLossTurns = 0;
        morale_LastWhitePieceCount = current;
        if (morale_ConsecutiveWhiteLossTurns >= 2)
        {
            bool removed = RemoveRandomWhitePieceExceptKing();
            DLog.EditorAndDev($"[Morale] Triggered. Extra white piece removed = {removed}");
            morale_ConsecutiveWhiteLossTurns = 0;
            morale_LastWhitePieceCount = CountActivePieces(WhitePieces.transform);
            SyncEngineNow();
        }
    }
    private bool RemoveRandomWhitePieceExceptKing()
    {
        var candidates = new List<GameObject>();
        foreach (Transform child in WhitePieces.transform)
        {
            if (child == null) continue;
            if (!child.gameObject.activeSelf) continue;
            if (child.tag != "White") continue;
            var pc = child.GetComponent<PieceController>();
            bool isKing = (pc != null && pc.IsKing) || child.name.Contains("King");
            if (isKing) continue;
            candidates.Add(child.gameObject);
        }
        if (candidates.Count == 0)
            return false;
        var victim = candidates[Random.Range(0, candidates.Count)];
        ShowBanditPopupAtPosition(victim.transform.position, "x");
        if (SelectedPiece == victim)
            DeselectPiece();
        victim.SetActive(false);
        LastMoveCaptured = true;
        return true;
    }
    private void SetupZealotsBlack(List<Vector3> rank6, List<Vector3> rank7, List<Vector3> rank8, Vector3 kingHome, int targetValueOverride, int zealotBishops)
    {
        GameObject bishopPrefab = FindRegularBlackPrefabForType("Bishop");
        if (bishopPrefab == null)
        {
            DLog.EditorAndDev("[Zealots] Could not find regular Black Bishop prefab.");
            return;
        }
        int bishopValue = Mathf.Max(1, GetPieceValue(bishopPrefab));
        int totalTarget = targetValueOverride;
        int bishopsToPlace = Mathf.Max(0, zealotBishops);
        var squares = new List<Vector3>();
        squares.AddRange(rank8);
        squares.AddRange(rank7);
        squares.AddRange(rank6);
        squares.RemoveAll(p => Mathf.Approximately(p.x, kingHome.x) && Mathf.Approximately(p.y, kingHome.y));
        squares = squares.Where(p => GetPieceOnPosition(p.x, p.y) == null).ToList();
        float z = 0f;
        var blackKing = BlackPieces.transform.Find("Black King");
        if (blackKing != null) z = blackKing.position.z;
        int placedBishops = 0;
        for (int i = 0; i < bishopsToPlace && squares.Count > 0; i++)
        {
            int idx = Random.Range(0, squares.Count);
            Vector3 pos = squares[idx];
            squares.RemoveAt(idx);
            var go = Instantiate(bishopPrefab, new Vector3(pos.x, pos.y, z), Quaternion.identity, BlackPieces.transform);
            go.tag = "Black";
            go.name = bishopPrefab.name; // keep it "regular bishop" name
            go.SetActive(true);
            AttachZealotBishopBackground(go);
            placedBishops++;
        }
        int valueUsedByBishops = placedBishops * bishopValue;
        int remainingValue = Mathf.Max(0, totalTarget - valueUsedByBishops);
        EnsurePieceControllerRefsAssigned();
        FillBlackPiecesToValue(remainingValue, excludeTypeName: "Bishop");
        EnsurePieceControllerRefsAssigned();
        DLog.EditorAndDev($"[Zealots] Setup: {placedBishops} bishops + filled to target {totalTarget} (remaining {remainingValue}).");
    }
    private GameObject FindRegularBlackPrefabForType(string typeName)
    {
        if (string.IsNullOrEmpty(typeName)) return null;
        string wanted = NormalizePieceName("Black " + typeName); // e.g. "blackbishop"
        foreach (var p in BlackPrefabs)
        {
            if (p == null) continue;
            var pt = p.GetComponent<PieceType>();
            if (pt == null || string.IsNullOrEmpty(pt.TypeName)) continue;
            if (!pt.TypeName.Equals(typeName, System.StringComparison.OrdinalIgnoreCase))
                continue;
            if (NormalizePieceName(p.name) == wanted)
                return p;
        }
        foreach (var p in BlackPrefabs)
        {
            if (p == null) continue;
            var pt = p.GetComponent<PieceType>();
            if (pt != null && pt.TypeName != null &&
                pt.TypeName.Equals(typeName, System.StringComparison.OrdinalIgnoreCase))
                return p;
        }
        return null;
    }
    private void FillBlackPiecesToValue(int targetValue, string excludeTypeName = null)
    {
        if (targetValue <= 0) return;
        var squares = Board.transform.Cast<Transform>().Select(t => t.position).ToList();
        float min = ChessUtils.MinCoord;
        var homeSquares = squares.Where(p =>
            Mathf.Approximately(p.y, min + 5) || // rank 6
            Mathf.Approximately(p.y, min + 6) || // rank 7
            Mathf.Approximately(p.y, min + 7))   // rank 8
            .Where(p => GetPieceOnPosition(p.x, p.y) == null)
            .ToList();
        if (homeSquares.Count == 0) return;
        // Use king z
        float z = 0f;
        var blackKing = BlackPieces.transform.Find("Black King");
        if (blackKing != null) z = blackKing.position.z;
        int safety = 500;
        while (targetValue > 0 && homeSquares.Count > 0 && safety-- > 0)
        {
            var prefab = BlackPrefabs[Random.Range(0, BlackPrefabs.Count)];
            if (prefab == null) continue;
            var pt = prefab.GetComponent<PieceType>();
            if (pt == null) continue;
            if (pt.TypeName == "King") continue;
            if (!string.IsNullOrEmpty(excludeTypeName) &&
                pt.TypeName.Equals(excludeTypeName, System.StringComparison.OrdinalIgnoreCase))
                continue;
            int cost = Mathf.Max(1, GetPieceValue(prefab));
            if (cost <= 0) cost = 1;
            if (cost > targetValue) continue;
            int idx = Random.Range(0, homeSquares.Count);
            Vector3 pos = homeSquares[idx];
            homeSquares.RemoveAt(idx);
            var go = Instantiate(prefab, new Vector3(pos.x, pos.y, z), Quaternion.identity, BlackPieces.transform);
            go.tag = "Black";
            go.name = prefab.name;
            go.SetActive(true);
            targetValue -= cost;
        }
    }
    private void TryZealotsConvertOnBlackBishopCapture(GameObject blackCapturer, GameObject capturedWhite)
    {
        if (!IsZealotsBattleActive()) return;
        if (blackCapturer == null || capturedWhite == null) return;
        if (blackCapturer.tag != "Black") return;
        if (capturedWhite.tag != "White") return;
        var capType = blackCapturer.GetComponent<PieceType>();
        if (capType == null || !capType.TypeName.Equals("Bishop", System.StringComparison.OrdinalIgnoreCase))
            return;
        var capturedPC = capturedWhite.GetComponent<PieceController>();
        if ((capturedPC != null && capturedPC.IsKing) || capturedWhite.name.Contains("King"))
            return;
        var capturedPT = capturedWhite.GetComponent<PieceType>();
        if (capturedPT == null || string.IsNullOrEmpty(capturedPT.TypeName))
            return;
        string typeName = capturedPT.TypeName;
        var regularBlack = FindRegularBlackPrefabForType(typeName);
        if (regularBlack == null)
        {
            DLog.EditorAndDev($"[Zealots] No regular black prefab for captured type {typeName}.");
            return;
        }
        if (!TryGetZealotsSpawnSquare(out Vector3 spawnSquare))
        {
            DLog.EditorAndDev("[Zealots] No spawn space on ranks 8/7/6 for conversion.");
            return;
        }
        float z = 0f;
        var blackKing = BlackPieces.transform.Find("Black King");
        if (blackKing != null) z = blackKing.position.z;
        Vector3 spawnPos = new Vector3(spawnSquare.x, spawnSquare.y, z);
        var go = Instantiate(regularBlack, spawnPos, Quaternion.identity, BlackPieces.transform);
        go.tag = "Black";
        go.name = regularBlack.name;
        go.SetActive(true);
        EnsurePieceControllerRefsAssigned();
        ShowBanditPopupOnPiece(go, "!");
        DLog.EditorAndDev($"[Zealots] Converted captured {typeName} into {go.name} at {ChessUtils.WorldToCoord(spawnPos)}.");
    }
    private bool TryGetZealotsSpawnSquare(out Vector3 square)
    {
        square = default;
        // rank 8 preferred, then 7, then 6
        var r8 = GetEmptySquaresOnRank(8);
        if (r8.Count > 0) { square = r8[Random.Range(0, r8.Count)]; return true; }
        var r7 = GetEmptySquaresOnRank(7);
        if (r7.Count > 0) { square = r7[Random.Range(0, r7.Count)]; return true; }
        var r6 = GetEmptySquaresOnRank(6);
        if (r6.Count > 0) { square = r6[Random.Range(0, r6.Count)]; return true; }
        return false;
    }
    private void AttachZealotBishopBackground(GameObject bishop)
    {
        if (zealotBishopBackgroundPrefab == null || bishop == null) return;
        var bg = Instantiate(zealotBishopBackgroundPrefab, bishop.transform.position, Quaternion.identity, bishop.transform);
        bg.transform.localPosition = new Vector3(0f, zealotBishopBackgroundOffsetY, 0f);
    }
    #endregion
    ///////////////
    #region //SHOP//
    private readonly List<GameObject> _shopPlacementHighlights = new List<GameObject>();
    private GameObject _shopHoverHighlight;
    private Vector2Int _shopHoverCoord = new Vector2Int(int.MinValue, int.MinValue);
    GameObject GetShopHighlightPrefab()
    {
        return ShopPlacementHighlightPrefab != null ? ShopPlacementHighlightPrefab : MoveHighlightPrefab;
    }
    public void ShowShopPlacementHighlights(GameObject ignorePiece = null)
    {
        if (!IsInShopPhase) return;

        ClearShopPlacementHighlights();

        var prefab = GetShopHighlightPrefab();
        if (prefab == null) return;

        // Shop placement area: files 0..7, ranks 0..1
        for (int y = 0; y < GetShopPlacementRankLimit(); y++)
        {
            for (int x = 0; x < 8; x++)
            {
                var c = new Vector2Int(x, y);
                if (IsTileOccupiedByWhite(c, ignorePiece)) continue;

                Vector3 w = ChessUtils.CoordToWorld(c, shopHighlightZ);
                var h = Instantiate(prefab, w, Quaternion.identity);
                _shopPlacementHighlights.Add(h);
            }
        }
    }
    public void UpdateShopPlacementHover(Vector2Int coord, GameObject ignorePiece = null)
    {
        if (!IsInShopPhase) return;

        bool inPlacement =
            coord.x >= 0 && coord.x < 8 &&
            coord.y >= 0 && coord.y < GetShopPlacementRankLimit();

        bool valid = inPlacement && !IsTileOccupiedByWhite(coord, ignorePiece);

        if (!valid)
        {
            ClearShopHoverHighlight();
            return;
        }

        if (coord == _shopHoverCoord && _shopHoverHighlight != null) return;

        _shopHoverCoord = coord;

        var prefab = GetShopHighlightPrefab();
        if (prefab == null) return;

        Vector3 w = ChessUtils.CoordToWorld(coord, shopHighlightZ - 0.01f); // slightly above other highlights

        if (_shopHoverHighlight == null)
        {
            _shopHoverHighlight = Instantiate(prefab, w, Quaternion.identity);

            // optional emphasis
            _shopHoverHighlight.transform.localScale *= 1.15f;
        }
        else
        {
            _shopHoverHighlight.transform.position = w;
        }
    }
    public void ClearShopPlacementHighlights()
    {
        for (int i = _shopPlacementHighlights.Count - 1; i >= 0; i--)
        {
            if (_shopPlacementHighlights[i] != null) Destroy(_shopPlacementHighlights[i]);
        }
        _shopPlacementHighlights.Clear();
        ClearShopHoverHighlight();
    }
    void ClearShopHoverHighlight()
    {
        if (_shopHoverHighlight != null) Destroy(_shopHoverHighlight);
        _shopHoverHighlight = null;
        _shopHoverCoord = new Vector2Int(int.MinValue, int.MinValue);
    }
    private int _coinPreviewDelta = 0;
    public void PlayShopModeSelectSfx()
    {
        PlaySfx(PickRandom(sfxShopModeSelectClips));
    }
    private bool _coinPreviewInsufficient = false;
    bool IsForcedUpgradeRoundNow()
    {
        bool f4 = (ProgressTracker.BattleCount == 4) && forcedBattle4Pool != null && forcedBattle4Pool.Count > 0;
        bool f9 = (ProgressTracker.BattleCount == 9) && forcedBattle9Pool != null && forcedBattle9Pool.Count > 0;
        return f4 || f9;
    }
    public void ResetPerBattlePieceTrackers()
    {
        foreach (var pc in WhitePieces.GetComponentsInChildren<PieceController>(includeInactive: true))
            pc.PilKRankRewardCount = 0;
    }
    public void UpdateCoinUI()
    {
        if (coinText == null) return;

        int current = ProgressTracker.Coins;
        if (_coinPreviewDelta != 0)
        {
            int after = current + _coinPreviewDelta;
            string sign = _coinPreviewDelta > 0 ? "+" : "";
            coinText.text = $"{current} ({sign}{_coinPreviewDelta})";

              // color: green for gain, red for insufficient cost, otherwise normal
            coinText.color = (_coinPreviewDelta > 0)
            ? gainCoinColor
            : (_coinPreviewInsufficient ? insufficientCoinColor : Color.black);
        }
        else
        {
            coinText.text = current.ToString();
            coinText.color = Color.black;
        }

        if (!IsInShopPhase)
        {
            coinText.text = "";
            return;
        }

        // _coinPreviewDelta is set by ShowCoinPreview(..) / cleared by ClearCoinPreview()
        if (_coinPreviewDelta != 0)
        {
            string sign = _coinPreviewDelta > 0 ? "+" : "";
            coinText.text = $"Spoils {ProgressTracker.Coins} ({sign}{_coinPreviewDelta})";
            coinText.color = (_coinPreviewDelta > 0)
            ? gainCoinColor
            : (_coinPreviewInsufficient ? insufficientCoinColor : Color.black);
        }
        else
        {
            coinText.text = $"Spoils {ProgressTracker.Coins}";
            coinText.color = Color.black;
        }
    }
    public void ShowCoinPreview(int delta, bool insufficient = false)
    {
        _coinPreviewDelta = delta;
        _coinPreviewInsufficient = insufficient;
        UpdateCoinUI();
    }
    public void ClearCoinPreview()
    {
        if (_coinPreviewDelta != 0 || _coinPreviewInsufficient)
        {
            _coinPreviewDelta = 0;
            _coinPreviewInsufficient = false;
            UpdateCoinUI();
        }
    }
    public void OnShopTabClicked()
    {
        if (shopTabButton) shopTabButton.gameObject.SetActive(false);
        if (upgradeTabButton) upgradeTabButton.gameObject.SetActive(false);
        PlayShopModeSelectSfx();
        SwitchShopMode(ShopMode.Store);
    }
    public void OnUpgradeTabClicked()
    {
        if (shopTabButton) shopTabButton.gameObject.SetActive(false);
        if (upgradeTabButton) upgradeTabButton.gameObject.SetActive(false);
        PlayShopModeSelectSfx();
        SwitchShopMode(ShopMode.Upgrade);
    }
    public void SwitchShopMode(ShopMode mode)
    {
        currentShopMode = mode;
        ClearShopSlotsUI();
        rerollButton.gameObject.SetActive(true);
        UpdateRerollButtonLabel();

        if (mode == ShopMode.Store)
        {
            GenerateShopPieces();
        }
        else
        {
            GenerateUpgradePieces();
            if (currentShopMode == ShopMode.Upgrade && (shopSlots == null || shopSlots.Count == 0))
            rerollButton.gameObject.SetActive(false);
        }
    }
    public void RerollShop()
    {
        if (!IsInShopPhase || _shopBusy) return;
        if (UpgradeTooltipUI) UpgradeTooltipUI.Hide();
        var confirm = FindObjectOfType<SimpleConfirmUI>(false);
        if (confirm) confirm.Hide();

        int cost = 0;

        // Decide reroll cost based on current shop mode
        if (currentShopMode == ShopMode.Store)
            cost = 1;
        else if (currentShopMode == ShopMode.Upgrade)
            cost = 1;
        else
            return; // No reroll in other modes

        // Check coins
        if (ProgressTracker.Coins < cost)
        {
            DLog.EditorAndDev("[Shop] Not enough coins to reroll.");
            return;
        }

        // Spend coins
        ProgressTracker.Coins -= cost;

        // Refresh shop depending on mode
        if (currentShopMode == ShopMode.Store)
            SwitchShopMode(ShopMode.Store);
        else if (currentShopMode == ShopMode.Upgrade)
            SwitchShopMode(ShopMode.Upgrade);

        UpdateCoinUI();

        DLog.EditorAndDev($"[Shop] Rerolled {currentShopMode} shop for {cost} coins.");
    }
    [SerializeField] public TMPro.TextMeshProUGUI rerollButtonText;
    public void UpdateRerollButtonLabel()
    {
        if (currentShopMode == ShopMode.Store)
            rerollButtonText.text = "Reroll -1";
        else if (currentShopMode == ShopMode.Upgrade)
            rerollButtonText.text = "Reroll -1";
        else
            rerollButtonText.text = "Reroll";
    }
    public void RefreshShopAreaAfterUpgrade()
    {
        // After a pick, just clear offers; player can press Next Battle or switch tabs

        ClearUpgradeSelectionHighlight();
        ClearUpgradeSlotHighlight();
        if (currentShopMode == ShopMode.Upgrade && IsForcedUpgradeRoundNow())
        {
            foreach (var slot in shopSlots)
                if (slot) Destroy(slot);
            shopSlots.Clear();

            if (rerollButton) rerollButton.gameObject.SetActive(false);
            return; // done
        }

        if (currentShopMode == ShopMode.Upgrade)
            ValidateRemainingUpgradeCards();
    }
    static string CleanName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw;
        raw = raw.Replace("(Clone)", "").Trim();
        int idx = raw.IndexOf(" (");
        if (idx >= 0) raw = raw.Substring(0, idx).Trim();
        return raw;
    }
    private void ClearShopSlotsUI()
    {
        foreach (Transform child in shopPieceHolder)
            Destroy(child.gameObject);

        shopSlots.Clear();
    }
    public void ExitShop()
    {
        ShowOrder(); // restore command order UI
        RecomputeTrapUses(refill: true);
        RecomputeVetUses(true);
        RecomputeReleaseUses(refill: true);
        ResetManaToBase();
        ShowFirstOrderHub();
        deathrattlePieceIds.Clear();
        IsInShopPhase = false;
        if (shopAreaVisual) shopAreaVisual.SetActive(false);
        if (shopTabButton) shopTabButton.gameObject.SetActive(false);
        if (upgradeTabButton) upgradeTabButton.gameObject.SetActive(false);
        if (rerollButton) rerollButton.gameObject.SetActive(false);
        ClearShopSlotsUI();
        UpdateTrapUsesUI();
        RecomputeBushUses(refill: true);
        UpdateBushUsesUI();
        UpdateCommandPointsUI();
        ResetMoveCounters();
    }
    public void GenerateShopPieces()
    {
        foreach (Transform child in shopPieceHolder)
        {
            Destroy(child.gameObject); // clear old pieces
        }
        float spacing = 2.3f;
        int pieceCount = 3;
        Vector3 center = shopAreaVisual.transform.position;
        float startX = center.x - ((pieceCount - 1) * spacing / 2f);
        shopSlots.Clear();
        for (int i = 0; i < 3; i++)
        {
            ShopPieceEntry entry = GetRandomShopPiece();
            GameObject prefab = entry.prefab;
            GameObject slot = Instantiate(shopSlotPrefab, shopPieceHolder);
            slot.transform.localPosition = new Vector3(startX + i * spacing, center.y, center.z);
            shopSlots.Add(slot);
            Transform holder = slot.transform.Find("PieceHolder");
            if (holder == null)
            {
                DLog.EditorAndDev("PieceHolder child not found in shopSlotPrefab!");
                continue;
            }
            GameObject newPiece = Instantiate(prefab, holder);
            newPiece.name = prefab.name;
            newPiece.SetActive(true);
            newPiece.transform.localPosition = Vector3.zero;
            newPiece.transform.localScale = prefab.transform.localScale;
            newPiece.SetActive(false);
            DLog.DevOnly("Shop piece: " + newPiece.name);
        }
        StartCoroutine(PlayBurnRevealSequence());
    }
    private IEnumerator PlayBurnRevealSequence()
    {
        _shopBusy = true;
        if (rerollButton) rerollButton.interactable = false;
        float burnDuration = 0.4f;
        float initialDelay = 0.4f;
        yield return new WaitForSeconds(initialDelay);

        foreach (GameObject slot in shopSlots)
        {
            Transform burn = slot.transform.Find("BurnOverlay");
            Transform pieceHolder = slot.transform.Find("PieceHolder");

            if (burn != null)
            {
                Animator burnAnim = burn.GetComponent<Animator>();
                if (burnAnim != null)
                    burnAnim.Play("SlotBurnReveal", 0, 0f);
            }
            if (pieceHolder != null)
            {
                foreach (Transform piece in pieceHolder)
                    piece.gameObject.SetActive(true);
                    PlayShopPieceGeneratedSfx();
            }
            // Reveal piece after delay
            yield return new WaitForSeconds(burnDuration);
        }
        _shopBusy = false;
        if (rerollButton) rerollButton.interactable = true;
        int bc = ProgressTracker.BattleCount;
        if (bc == 4 || bc == 9 || bc == 14 || bc == 19)
            SaveSystem.SaveGame(this);
    }
    ShopPieceEntry GetRandomShopPiece()
    {        
        string kingName = GetCurrentKingName();

        ShopPieceEntry.RequiredKingType currentKing = ShopPieceEntry.RequiredKingType.RegularKing;

        if (kingName.Contains("SurvKing")) currentKing = ShopPieceEntry.RequiredKingType.SurvKing;
        else if (kingName.Contains("CommandKing")) currentKing = ShopPieceEntry.RequiredKingType.CommandKing;
        else if (kingName.Contains("WarKing")) currentKing = ShopPieceEntry.RequiredKingType.WarKing;
        else if (kingName.Contains("SorcKing")) currentKing = ShopPieceEntry.RequiredKingType.SorcKing;
        else if (kingName.Contains("NecroKing")) currentKing = ShopPieceEntry.RequiredKingType.NecroKing;
        else if (kingName.Contains("ArtiKing")) currentKing = ShopPieceEntry.RequiredKingType.ArtiKing;
        else if (kingName.Contains("GodKing")) currentKing = ShopPieceEntry.RequiredKingType.GodKing;
        else if (kingName.Contains("DuduKing")) currentKing = ShopPieceEntry.RequiredKingType.DuduKing;
        else if (kingName.Contains("BmKing")) currentKing = ShopPieceEntry.RequiredKingType.BmKing;
        else if (kingName.Contains("JesterKing")) currentKing = ShopPieceEntry.RequiredKingType.JesterKing;

        bool jesterMode = (currentKing == ShopPieceEntry.RequiredKingType.JesterKing);

        List<(ShopPieceEntry entry, int weight)> validEntries = new();

        foreach (var entry in shopPiecePool)
        {
            // Jester ignores BOTH battle locks and king restrictions
            if (!jesterMode)
            {
                if (ProgressTracker.BattleCount < entry.minBattleToAppear)
                    continue;
                if (!entry.MatchesKing(currentKing))
                    continue;
            }

            // Weight: for Jester use a safe fallback to default
            int weight = jesterMode
                ? entry.GetWeightForKing(ShopPieceEntry.RequiredKingType.Any)
                : entry.GetWeightForKing(currentKing);

            if (weight > 0)
                validEntries.Add((entry, weight));
        }

        int totalWeight = validEntries.Sum(e => e.weight);
        if (totalWeight == 0)
            return shopPiecePool[0]; // fallback

        int rand = Random.Range(0, totalWeight);
        int current = 0;

        foreach (var (entry, weight) in validEntries)
        {
            current += weight;
            if (rand < current)
                return entry;
        }

        return validEntries[0].entry; // fallback
    }
    private ShopPieceEntry.RequiredKingType GetCurrentKingType()
    {
        var k = WhitePieces.transform.Cast<Transform>()
            .FirstOrDefault(t => t.gameObject.activeSelf && t.name.Contains("King"));
        if (k == null) return ShopPieceEntry.RequiredKingType.RegularKing;

        // Map by substring in name
        string n = k.name;
        if (n.Contains("JesterKing")) return ShopPieceEntry.RequiredKingType.JesterKing;
        if (n.Contains("SurvKing")) return ShopPieceEntry.RequiredKingType.SurvKing;
        if (n.Contains("CommandKing")) return ShopPieceEntry.RequiredKingType.CommandKing;
        if (n.Contains("WarKing")) return ShopPieceEntry.RequiredKingType.WarKing;
        if (n.Contains("SorcKing")) return ShopPieceEntry.RequiredKingType.SorcKing;
        if (n.Contains("NecroKing")) return ShopPieceEntry.RequiredKingType.NecroKing;
        if (n.Contains("ArtiKing")) return ShopPieceEntry.RequiredKingType.ArtiKing;
        if (n.Contains("GodKing")) return ShopPieceEntry.RequiredKingType.GodKing;
        if (n.Contains("DuduKing")) return ShopPieceEntry.RequiredKingType.DuduKing;
        if (n.Contains("BmKing")) return ShopPieceEntry.RequiredKingType.BmKing;
        // default
        return ShopPieceEntry.RequiredKingType.RegularKing;
    }
    private class WeightedPick<T>
    {
        public T item;
        public int weight;
    }
    private static List<T> WeightedSampleNoReplacement<T>(List<WeightedPick<T>> pool, int k)
    {
        var result = new List<T>(k);
        for (int pick = 0; pick < k && pool.Count > 0; pick++)
        {
            int total = 0;
            foreach (var p in pool) total += Mathf.Max(1, p.weight);

            int r = Random.Range(0, total); // [0,total)
            int acc = 0, chosen = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                acc += Mathf.Max(1, pool[i].weight);
                if (r < acc) { chosen = i; break; }
            }
            result.Add(pool[chosen].item);
            pool.RemoveAt(chosen);
        }
        return result;
    }
    private void GenerateUpgradePieces()
    {
        // Clear old UI
        foreach (Transform child in shopPieceHolder) Destroy(child.gameObject);
        shopSlots.Clear();
        // Normal weighted upgrade shop
        var king = GetCurrentKingType();

        // Forced Battle 4 show exactly these, ignore gates/weights
        bool isRegularKing = GetCurrentKingName() == "RegularKing";
        if (ProgressTracker.BattleCount == 4 && forcedBattle4Pool != null && forcedBattle4Pool.Count > 0)
        {
            var filtered = forcedBattle4Pool
            .Where(e => e == null || e.upgradedPrefab == null ? false
            : e.requiredKing == ShopPieceEntry.RequiredKingType.Any || e.requiredKing == king)
            .ToList();

            BuildUpgradeSlotsFromEntries(filtered, forceKingTargets: true, free: true);
            StartCoroutine(PlayBurnRevealSequence());
            return;
        }
        if (ProgressTracker.BattleCount == 9 && forcedBattle9Pool != null && forcedBattle9Pool.Count > 0)
        {
            var filtered = forcedBattle9Pool
            .Where(e => e == null || e.upgradedPrefab == null ? false
            : e.requiredKing == ShopPieceEntry.RequiredKingType.Any || e.requiredKing == king)
            .ToList();

            BuildUpgradeSlotsFromEntries(filtered, forceKingTargets: true, free: true);

            StartCoroutine(PlayBurnRevealSequence());
            return;
        }        

        // 1) Build candidate list from upgradePool, gated by requiredKing and by presence of a matching piece on board
        var candidates = new List<(UpgradePieceEntry entry, List<GameObject> targets)>();
        bool isJesterUpgrade = (king == ShopPieceEntry.RequiredKingType.JesterKing);
        foreach (var e in upgradePool)
        {
            if (e == null || e.upgradedPrefab == null) continue;
            if (!isJesterUpgrade && e.requiredKing != ShopPieceEntry.RequiredKingType.Any && e.requiredKing != king) continue;

            // Find all matching pieces on board that can upgrade FROM (by clean name)
            string baseClean = CleanName(e.baseName);
            var targets = WhitePieces.transform.Cast<Transform>()
                .Where(t => t.gameObject.activeSelf && CleanName(t.name) == baseClean)
                .Select(t => t.gameObject)
                .ToList();

            if (targets.Count == 0) continue; // no target on board, skip
            candidates.Add((e, targets));
        }

        if (candidates.Count == 0)
        {
            DLog.EditorAndDev("[UpgradeShop] No eligible upgrade entries for current board/king.");
            if (rerollButton) rerollButton.gameObject.SetActive(false);
            return;
        }

        // 2) Build weighted pool (per entry) using current king
        var pool = candidates
            .Select(c => new WeightedPick<(UpgradePieceEntry entry, List<GameObject> targets)>
            {
                item = c,
                weight = c.entry.GetWeightForKing(king)
            })
            .ToList();

        // 3) Pick up to 3 entries with weights
        var picks = WeightedSampleNoReplacement(pool, 3);
        // 4) Build slots from those picks
        BuildUpgradeSlotsFromEntries(picks.Select(p => p.entry).ToList(), forceKingTargets: false, free: false, preResolvedTargets: picks.Select(p => p.targets).ToList());

        StartCoroutine(PlayBurnRevealSequence());
    }
    public void OnUpgradeApplied(GameObject newObj)
    {
        if (!newObj) return;
        RefreshLeylineManaHighlights();

        // Only care when the player upgraded a King (main or subclass)
        string n = CleanName(newObj.name);
        if (!n.Contains("King")) return;

        int idx = -1;
        if (openingSequenceController != null)
            idx = openingSequenceController.FindClassIndexByKingName(n);

        if (idx >= 0)
        {
            ProgressTracker.UnlockClass(idx);
            DLog.EditorAndDev($"[Unlocks] Unlocked start class index {idx} by choosing {n}.");

            // Design note:
            // - At BattleCount == 4 (end of Act I), this unlocks their chosen MAIN class.
            // - At BattleCount == 9, it unlocks the chosen SUBCLASS.
            // The current run already has the upgraded King; this unlock just affects future runs’ start screen.
        }
    }
    private void BuildUpgradeSlotsFromEntries(
    List<UpgradePieceEntry> entries,
    bool forceKingTargets,
    bool free,
    List<List<GameObject>> preResolvedTargets = null)
    {
        if (entries == null || entries.Count == 0) return;

        float spacing = 2.3f;
        Vector3 center = shopAreaVisual.transform.position;
        const float shopZFront = -2f;
        int want = Mathf.Min(3, entries.Count);

        // Track which exact board objects are already assigned this build
        var takenTargets = new HashSet<GameObject>();

        var baseAllocations = new Dictionary<string, int>(System.StringComparer.Ordinal);

        // Helper: normalize base key
        string BaseKey(UpgradePieceEntry e)
        {
            if (forceKingTargets) return "King";
            var raw = string.IsNullOrEmpty(e.baseName) && e.upgradedPrefab ? e.upgradedPrefab.name : e.baseName;
            return CleanName(raw ?? "");
        }

        // Helper: pick a target with “unique‑until‑exhausted” rule
        GameObject PickTarget(List<GameObject> candidates, string baseKey, out int aliveCount)
        {
            var alive = (candidates ?? new List<GameObject>())
                .Where(c => c && c.activeSelf)
                .ToList();

            aliveCount = alive.Count;
            if (aliveCount == 0) return null;

            // How many cards for this base have already placed?
            baseAllocations.TryGetValue(baseKey, out int already);

            if (already < aliveCount)
            {
                foreach (var c in alive.OrderBy(_ => UnityEngine.Random.value))
                    if (!takenTargets.Contains(c))
                        return c;
            }

            return alive.OrderBy(_ => UnityEngine.Random.value).First();
        }

        int slotIndex = 0;

        for (int i = 0; i < want; i++)
        {
            var e = entries[i];
            if (e == null || e.upgradedPrefab == null) continue;

            string baseKey = BaseKey(e);
            GameObject targetPiece = null;
            int alivePoolSize = 0;

            if (forceKingTargets)
            {
                var kings = WhitePieces.transform.Cast<Transform>()
                    .Select(t => t ? t.gameObject : null)
                    .Where(go => go && go.activeSelf && go.name.Contains("King"))
                    .ToList();

                targetPiece = PickTarget(kings, baseKey, out alivePoolSize);
            }
            else if (preResolvedTargets != null && i < preResolvedTargets.Count)
            {
                targetPiece = PickTarget(preResolvedTargets[i], baseKey, out alivePoolSize);
            }
            else
            {
                string baseClean = CleanName(e.baseName);
                var candidates = WhitePieces.transform.Cast<Transform>()
                    .Select(t => t.gameObject)
                    .Where(go => go && go.activeSelf && CleanName(go.name) == baseClean)
                    .ToList();

                targetPiece = PickTarget(candidates, baseKey, out alivePoolSize);
            }

            if (targetPiece == null)
            {
                DLog.EditorAndDev($"[UpgradeShop] No target piece on board for entry {e.baseName} skipping card.");
                continue;
            }

            // Reserve ONLY if still have unique pieces left to allocate for this base
            baseAllocations.TryGetValue(baseKey, out int usedForBase);
            if (usedForBase < alivePoolSize) takenTargets.Add(targetPiece);
            baseAllocations[baseKey] = usedForBase + 1;

            // layout (packed/centered across up to 3)
            float startX = center.x - ((Mathf.Min(3, want) - 1) * spacing / 2f);

            var slot = Instantiate(shopSlotPrefab, shopPieceHolder);
            slot.transform.localPosition = new Vector3(startX + slotIndex * spacing, center.y, shopZFront);
            shopSlots.Add(slot);
            slotIndex++;

            var holder = slot.transform.Find("PieceHolder");
            if (!holder)
            {
                DLog.EditorAndDev("PieceHolder missing in shopSlotPrefab!");
                continue;
            }

            var preview = Instantiate(e.upgradedPrefab, holder);
            preview.name = e.upgradedPrefab.name;
            preview.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            preview.transform.localScale = e.upgradedPrefab.transform.localScale;
            preview.SetActive(false);

            PrepareUpgradePreview(preview);

            var def = new UpgradeDefinition
            {
                baseName = e.baseName,
                upgradedPrefab = e.upgradedPrefab,
                cost = free ? 0 : e.cost,
                rewardCoins = e.rewardCoins,
                tooltipKey = string.IsNullOrEmpty(e.baseName) ? CleanName(e.upgradedPrefab.name) : null
            };

            var card = preview.AddComponent<UpgradeChoiceCard>();
            card.Setup(this, targetPiece, def, free: free);
        }

        // Cull any that somehow lost target during build and recenter
        ValidateRemainingUpgradeCards();
    }
    public void ValidateRemainingUpgradeCards()
    {
        // 0) purge nulls from previous destroys
        for (int i = shopSlots.Count - 1; i >= 0; i--)
            if (shopSlots[i] == null) shopSlots.RemoveAt(i);

        // 1) collect slots to remove
        var toRemove = new List<GameObject>();

        foreach (var slot in shopSlots)
        {
            if (!slot) continue;

            // be tolerant about the holder name
            Transform holder = slot.transform.Find("PieceHolder");
            if (!holder)
            {
                // fallback: first child
                holder = slot.transform.childCount > 0 ? slot.transform.GetChild(0) : null;
                if (!holder) continue;
            }

            var card = holder.GetComponentInChildren<UpgradeChoiceCard>(true);
            if (!card) continue;

            // if card lost its target, mark for removal
            if (!card.HasValidTarget())
            {
                bool rebound = card.TryRebindFromBase();

                if (!rebound || !card.HasValidTarget())
                {
                    DLog.EditorAndDev("[UpgradeShop] Despawning card with no valid target (no rebind available).");
                    toRemove.Add(slot);
                }
            }
        }

        // 2) destroy marked slots + prune list
        if (toRemove.Count > 0)
        {
            foreach (var slot in toRemove)
            {
                shopSlots.Remove(slot);
                if (slot) Destroy(slot);
            }
        }

        // 3) recenter remaining slots (nice UX)
        if (shopSlots.Count > 0 && shopAreaVisual)
        {
            float spacing = 2.3f;
            Vector3 center = shopAreaVisual.transform.position;
            const float shopZFront = -2f;
            int count = Mathf.Min(3, shopSlots.Count);
            float startX = center.x - ((count - 1) * spacing / 2f);

            for (int i = 0; i < count; i++)
            {
                var slot = shopSlots[i];
                if (!slot) continue;
                slot.transform.localPosition = new Vector3(startX + i * spacing, center.y, shopZFront);
            }
        }
        if (currentShopMode == ShopMode.Upgrade && (shopSlots == null || shopSlots.Count == 0))
        {
            if (rerollButton) rerollButton.gameObject.SetActive(false);
        }
    }
    string GetCurrentKingName()
    {
        foreach (Transform child in WhitePieces.transform)
        {
            if (child.name.Contains("King"))
            {
                string cleanedName = child.name.Replace("(Clone)", "").Trim();

                if (cleanedName.Contains("White King"))
                {
                    DLog.DevOnly("King type detected: RegularKing");
                    return "RegularKing";
                }                    
                DLog.DevOnly("King type detected: " + cleanedName);
                return cleanedName;
            }
        }
        DLog.DevOnly("No King found — defaulting to RegularKing");
        return "RegularKing"; // fallback
    }
    public void ShowShopTabs()
    {
        if (shopTabButton) shopTabButton.gameObject.SetActive(true);
        if (upgradeTabButton)
        {
            upgradeTabButton.gameObject.SetActive(true);
            upgradeTabButton.interactable = HasAnyUpgradeAvailable();
        }
    }
    private bool HasAnyUpgradeAvailable()
    {
        var king = GetCurrentKingType();

        // Forced rounds first (these ignore the board state)
        if (ProgressTracker.BattleCount == 4 && forcedBattle4Pool != null && forcedBattle4Pool.Count > 0)
            return forcedBattle4Pool.Any(e => e != null && e.upgradedPrefab != null &&
                                              (e.requiredKing == ShopPieceEntry.RequiredKingType.Any || e.requiredKing == king));

        if (ProgressTracker.BattleCount == 9 && forcedBattle9Pool != null && forcedBattle9Pool.Count > 0)
            return forcedBattle9Pool.Any(e => e != null && e.upgradedPrefab != null &&
                                              (e.requiredKing == ShopPieceEntry.RequiredKingType.Any || e.requiredKing == king));

        // Normal weighted upgrade round: require a matching base piece on the board
        bool isJesterUpgrade = (king == ShopPieceEntry.RequiredKingType.JesterKing);
        foreach (var e in upgradePool)
        {
            if (e == null || e.upgradedPrefab == null) continue;
            if (!isJesterUpgrade && e.requiredKing != ShopPieceEntry.RequiredKingType.Any && e.requiredKing != king) continue;

            string baseClean = CleanName(e.baseName);
            bool anyTarget = WhitePieces.transform.Cast<Transform>()
                             .Any(t => t.gameObject.activeSelf && CleanName(t.name) == baseClean);
            if (anyTarget) return true;
        }
        return false;
    }
    private void HideShopTabs()
    {
        if (shopTabButton) shopTabButton.gameObject.SetActive(false);
        if (upgradeTabButton) upgradeTabButton.gameObject.SetActive(false);
        rerollButton.gameObject.SetActive(false);
    }
    private void PrepareUpgradePreview(GameObject previewRoot)
    {
        RemoveCamoufrControllers(previewRoot);
        // Remove behaviours that can intercept input or move the piece
        foreach (var d in previewRoot.GetComponentsInChildren<WhitePieceDraggable>(true)) Destroy(d);
        foreach (var pc in previewRoot.GetComponentsInChildren<PieceController>(true)) Destroy(pc);
        foreach (var rb2 in previewRoot.GetComponentsInChildren<Rigidbody2D>(true)) Destroy(rb2);
        foreach (var rb3 in previewRoot.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb3);
        foreach (var c in previewRoot.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var c in previewRoot.GetComponentsInChildren<Collider2D>(true)) Destroy(c);

        // Single click collider for the card
        var bc = previewRoot.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;

        // Try to size to sprite bounds (approx)
        var sr = previewRoot.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            var world = sr.bounds.size;
            var ls = previewRoot.transform.lossyScale;
            float w = ls.x != 0f ? world.x / ls.x : world.x;
            float h = ls.y != 0f ? world.y / ls.y : world.y;
            bc.size = new Vector2(Mathf.Max(0.1f, w), Mathf.Max(0.1f, h));
        }
    }
    private void RemoveCamoufrControllers(GameObject root)
        {
        if (!root) return;

        // 1) Exact object names: "camoufr" / "camoufrup" (case-insensitive)
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            var ln = (t.name ?? "").ToLowerInvariant();
            if (ln == "camoufr" || ln == "camoufrup")
            {
                var mbs = t.GetComponents<MonoBehaviour>();
                for (int i = 0; i < mbs.Length; i++)
                {
                    var mb = mbs[i];
                    if (!mb) continue;
                    var ltn = (mb.GetType().Name ?? "").ToLowerInvariant();
                    if (ltn.Contains("controller"))
                        Destroy(mb);
                }
            }
        }

        // 2) Fallback anywhere: types like *Camoufr*Controller*
        var all = root.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < all.Length; i++)
        {
            var mb = all[i];
            if (!mb) continue;
            var ltn = (mb.GetType().Name ?? "").ToLowerInvariant();
            if (ltn.Contains("camoufr") && ltn.Contains("controller"))
                Destroy(mb);
        }
    }
    private class WeightedCandidate
    {
        public GameObject piece;          // piece on the board to upgrade
        public UpgradeDefinition def;     // its upgrade data (contains weight)
        public int weight;                // >= 1
    }
    private List<WeightedCandidate> WeightedSampleNoReplacement(List<WeightedCandidate> pool, int k)
    {
        var result = new List<WeightedCandidate>(k);
        for (int pick = 0; pick < k && pool.Count > 0; pick++)
        {
            int total = 0;
            for (int i = 0; i < pool.Count; i++) total += Mathf.Max(1, pool[i].weight);

            int r = Random.Range(0, total); // [0, total)
            int acc = 0;
            int chosen = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                acc += Mathf.Max(1, pool[i].weight);
                if (r < acc) { chosen = i; break; }
            }

            result.Add(pool[chosen]);
            pool.RemoveAt(chosen); // no replacement
        }
        return result;
    }
    private GameObject upgradeSelectionHighlight;
    public void ShowUpgradeSelectionHighlight(Transform target)
    {
        ClearUpgradeSelectionHighlight();
        if (MoveHighlightPrefab == null || target == null) return;

        var p = target.position;
        p.z = -0.5f;                    // same Z as other highlights so it renders above board
        upgradeSelectionHighlight = Instantiate(MoveHighlightPrefab, p, Quaternion.identity);
    }
    public void ClearUpgradeSelectionHighlight()
    {
        if (upgradeSelectionHighlight != null)
        {
            Destroy(upgradeSelectionHighlight);
            upgradeSelectionHighlight = null;
        }
    }
    private GameObject upgradeSlotHighlight;
    public void ShowUpgradeSlotHighlight(Transform slotPreview)
    {
        ClearUpgradeSlotHighlight();
        if (MoveHighlightPrefab == null || slotPreview == null) return;

        // Parent to the same holder so it follows the card; nudge in front of the preview
        var h = Instantiate(MoveHighlightPrefab, slotPreview.parent);
        h.transform.position = slotPreview.position;

        var lp = h.transform.localPosition;
        lp.z = slotPreview.localPosition.z - 0.02f; // slightly closer to camera than the preview (-2.02 vs -2.01)
        h.transform.localPosition = lp;

        upgradeSlotHighlight = h;
    }
    public void ClearUpgradeSlotHighlight()
    {
        if (upgradeSlotHighlight != null)
        {
            Destroy(upgradeSlotHighlight);
            upgradeSlotHighlight = null;
        }
    }
    public void HideUpgradeTooltip()
    {
        if (UpgradeTooltipUI != null)
        {
            UpgradeTooltipUI.Hide();
        }
    }
    public int GetShopPlacementRankLimit()
    {
        return (ProgressTracker.BattleCount >= 14) ? 3 : 2;
    }
    #endregion
}
