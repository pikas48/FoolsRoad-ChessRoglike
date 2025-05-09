using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

using static UnityEngine.GraphicsBuffer;

public class GameController : MonoBehaviour
{
    public GameObject Board;
    public GameObject WhitePieces;
    public GameObject BlackPieces;
    public GameObject SelectedPiece;
    public bool WhiteTurn = true;

    public string StartingFEN { get; private set; }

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
    [Header("Value-Based Black Setup")]
    [Tooltip("If true, will place Black pieces to match White’s total material value ±1")]
    public bool RandomizeBlackByValue = false;

    // Use this for initialization
    void Start()
    {
        WhiteTurn = true;
        SelectedPiece = null;
        // find engine component in scene
        StockfishAI = FindObjectOfType<StockfishClient>();

        if (RandomizeWhitePieces || RandomizeBlackPieces || RandomizeBlackByValue)
            InitializeRandomSetup();
    }
    string GetFENCode(PieceController pc)
    {
        bool white = pc.tag == "White";
        if (pc.name.Contains("Pawn")) return white ? "P" : "p";
        if (pc.name.Contains("Knight")) return white ? "N" : "n";
        if (pc.name.Contains("Bishop")) return white ? "B" : "b";
        if (pc.name.Contains("Rook")) return white ? "R" : "r";
        if (pc.name.Contains("Queen")) return white ? "Q" : "q";
        if (pc.name.Contains("King")) return white ? "K" : "k";
        //kings==
        if (pc.name.Contains("CommandK")) return white ? "CK" : "ck";
        if (pc.name.Contains("SorcK")) return white ? "SK" : "sk";
        if (pc.name.Contains("SurvK")) return white ? "SUK" : "suk";
        if (pc.name.Contains("ArtiK")) return white ? "AK" : "ak";
        if (pc.name.Contains("WarK")) return white ? "WK" : "wk";
        if (pc.name.Contains("NecroK")) return white ? "NK" : "nk";
        if (pc.name.Contains("GodK")) return white ? "GK" : "gk";
        if (pc.name.Contains("DuduK")) return white ? "DUK" : "duk";
        if (pc.name.Contains("BmK")) return white ? "BMK" : "bmk";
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

        if (pc.name.Contains("AmbushP")) return white ? "AMP" : "amp";

        if (pc.name.Contains("WolfP")) return white ? "WP" : "wp";

        if (pc.name.Contains("HdogP")) return white ? "HDP" : "hdp";
        if (pc.name.Contains("HuntP")) return white ? "HP" : "HP";
        //knights==
        if (pc.name.Contains("CavalryK")) return white ? "CAVK" : "cavk";
        if (pc.name.Contains("CptK")) return white ? "CPTK" : "cptk";

        if (pc.name.Contains("WardK")) return white ? "WDK" : "wdk";
        if (pc.name.Contains("KGuardK")) return white ? "KGK" : "kgk";
        if (pc.name.Contains("KEmmisK")) return white ? "KEK" : "kek";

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
        if (pc.name.Contains("Vizier")) return white ? "V" : "v";

        if (pc.name.Contains("DemoQ")) return white ? "DQ" : "dq";

        if (pc.name.Contains("SaintesQ")) return white ? "SQ" : "sq";

        if (pc.name.Contains("HuntresQ")) return white ? "HQ" : "hq";

        if (pc.name.Contains("LionQ")) return white ? "LQ" : "lq";

        if (pc.name.Contains("VetQ")) return white ? "VETQ" : "vetq";

        return "1";
    }
    int GetPieceValue(GameObject go)
    {
        if (go.name.Contains("Pawn")) return 1;
        if (go.name.Contains("Knight")) return 3;
        if (go.name.Contains("Bishop")) return 3;
        if (go.name.Contains("Rook")) return 5;
        if (go.name.Contains("Queen")) return 9;
        if (go.name.Contains("CommandK")) return 7;
        if (go.name.Contains("SorcK")) return 7;
        if (go.name.Contains("SurvK")) return 7;
        if (go.name.Contains("ArtiK")) return 15;
        if (go.name.Contains("WarK")) return 15;
        if (go.name.Contains("NecroK")) return 15;
        if (go.name.Contains("GodK")) return 15;
        if (go.name.Contains("DuduK")) return 15;
        if (go.name.Contains("BmK")) return 15;
        if (go.name.Contains("ArcherP")) return 2;
        if (go.name.Contains("SpearP")) return 2;
        if (go.name.Contains("GuardP")) return 2;
        if (go.name.Contains("CavalryK")) return 4;
        if (go.name.Contains("CptK")) return 4;
        if (go.name.Contains("ElepB")) return 4;
        if (go.name.Contains("MahoB")) return 4;
        if (go.name.Contains("WallR")) return 6;
        if (go.name.Contains("WTowR")) return 6;
        if (go.name.Contains("Vizier")) return 10;
        if (go.name.Contains("ShieldWP")) return 3;
        if (go.name.Contains("RoyalP")) return 3;
        if (go.name.Contains("ScavP")) return 3;
        if (go.name.Contains("WardK")) return 5;
        if (go.name.Contains("KGuardK")) return 5;
        if (go.name.Contains("KEmmisK")) return 5;
        if (go.name.Contains("TestSubjP")) return 1;
        if (go.name.Contains("EngiB")) return 6;
        if (go.name.Contains("FusiB")) return 6;
        if (go.name.Contains("CanonR")) return 8;
        if (go.name.Contains("SiegeTR")) return 7;
        if (go.name.Contains("FireMB")) return 5;
        if (go.name.Contains("FrostMB")) return 5;
        if (go.name.Contains("ThundMB")) return 5;
        if (go.name.Contains("MageTR")) return 7;
        if (go.name.Contains("SlaveP")) return 1;
        if (go.name.Contains("DkK")) return 5;
        if (go.name.Contains("NecroB")) return 5;
        if (go.name.Contains("DgateR")) return 7;
        if (go.name.Contains("GraveR")) return 7;
        if (go.name.Contains("DemoQ")) return 12;
        if (go.name.Contains("DevotP")) return 1;
        if (go.name.Contains("TemplarK")) return 5;
        if (go.name.Contains("ArcbB")) return 5;
        if (go.name.Contains("TempR")) return 7;
        if (go.name.Contains("SaintesQ")) return 9;
        if (go.name.Contains("AmbushP")) return 2;
        if (go.name.Contains("CamoufR")) return 6;
        if (go.name.Contains("HuntresQ")) return 10;
        if (go.name.Contains("WolfP")) return 2;
        if (go.name.Contains("CentK")) return 5;
        if (go.name.Contains("BearR")) return 7;
        if (go.name.Contains("LionQ")) return 11;
        if (go.name.Contains("HdogP")) return 1;
        if (go.name.Contains("HuntP")) return 3;
        if (go.name.Contains("WHorsenK")) return 5;
        if (go.name.Contains("CageR")) return 7;
        if (go.name.Contains("VetQ")) return 11;
        return 0;
    }
        /*      
         *      
         *      T1 8x8 T2 12x12 T3 16x16               
         *      
         * t1 Basic Start
         * enemy type = bandits - bandithideout
         * recruit any
         * 
         * T1>T2 as you grow stronger you 
         *
         * !!!learned advanced tactics!!!
         * --t2,1+ Commander playthrough--
         * enemy type = bandit outpost, army
         * recruit any, train any          
         * king skills = command(-1Mdef,+1Mattack)
         * pawns = archers(take2),spear(tradeKnight-Bishops),guardsman(canmovetoblockcheck)
         * knight = cavalry(takepawnsonpath),captain(+1movetileaura)
         * bishops = Elephantry(Takes3tilesExceptking),mahout(cantGetCapturedbyPawns)
         * rook = wall(cantPassExceptKinght)watchtower(+1rangeforCaptures)
         * queen = vizier(+1command)
         * 
         * T2 -> T3 tactics alone arent enoguh
         *
         * !!!take the matter to hand!!!
         * --t3,1 KnightKing playthrough --
         * convert none pawns&knight into >
         * enemy type = army adnvanced
         * recruit 2pawn&1knigth, train          
         * king skills = canActasKnight,canOnlyHvaePawn&Knight
         * pawn = shieldwall(tradeAdjacent),RoyalEscort(canmove+2ifKingisAhead),Scavanger(+1moveifKingcapture)
         * knight =  cavalry,captain, ward(adjacentCantCapturedfor1turn), kingsguard(basic&+1+1L), kingEmmisary(canrushbehindking)
         * bishop = none
         * rook = none
         * queen = none
         * 
         * !!!you need tools!!!
         * --t3,2+ Artificier--
         * enemy = army adnvanced
         * invent, recruit any          
         * king skills = inventNewTypeUnit, turnpawns>subject
         * pawns = test subjects(can sacrifice for +1 invent)
         * knights = basic
         * bishop = engineers(sets traps,blockade), fusilier(can capture 1 unit behind)
         * rook = canons(captures2unitsStraight), siegeTowers(back2unitsCantcaptured)
         * queen = none
         * 
         * T1>T2 as you grow stronger you 
         * 
         * !!!step into land of magic!!!
         * --t2,2+ Sorcererking--
         * enemy = bandit outpost, army
         * recruit pawns&rook, train mages          
         * king skills = set warpwaysmax2, summon limited turn 2pawnillisiuon
         *  pawns = basic
         *  kknights = basic
         *  bishops = firemage(canBurnKillsAfter5turns), icemage(freezesUnitsfor2turns), thundermage(zapAdjacentUnit+1capture)
         *  rook = magetower(empowerMages)
         *  queen = basic
         *  
         *  T2>T3 sorcery isnt enough
         *  
         *  !!!embrace the darkness!!!
         * --t3,3+ MadKing playthrough = --
         * enemy type = demon army
         * trainKnight&Bishop&Rook, enslavePawns 
         * 
         * king skills = turnpawns2peasents,+1MforeachLostPeasent,SummonDemonifSacrificeXnumber
         * pawn = slaves(loose+1Adjacent)
         * knight = deathknight(sumoncapturedPawn)
         * bishop = necromancer(revivePawns)
         * rook = demongate(spawnPawns/demonlings), graveyard(cannotmoveCanPlaceSummonedNear)
         * queen = OnlyDemon(ClawsTake1+Adjacesntpawn,FearPushPieces+1)
         * 
         * !!!follow the lights path!!!
         * --t3,4+ GodKing playthrough--
         * enemy type = demon army
         * recruitPawns, UpgradePawn>Knight>Bishop>Rook>Queen
         * 
         * king skills = blessfor+1MforAllor+1ATKforAll)
         * pawn = Devotee(reviveOnChurchOnce)
         * knight = templar(PermaKillDemon,reviveOnce)
         * bishop = archbishop(convertCapturedEnemyPawn)
         * rook = temple(revivePointStationary)
         * queen = Saintess(PermaKildemon,BlessAdjacent)
         * 
         * T1>T2 as you grow stronger you 
         * 
         * !!!learn to adapt and survive!!!
         * --t2,3 RangerKing--
         * enemy=
         * recruit any, train any
         * 
         * king = setBushAmbushSpot(stealth), canUseTerrain+1M
         * pawn = archer, ambusher(canCaptureBackwards)
         * knight = basic
         * bishop = basic
         * rook = Camouflage(adjacentsBush)
         * queen = Huntress(CanMoveBacktoSameAfterCapture)
         * 
         * T2>T3 to survive ahead you need to
         * 
         *  !!!become one with nature!!!
         *  --t3,5+ KingOfTheJungle--
         *  enemy = 
         *  recruit any
         *  
         *  king = Druid(canMoveAsAllTypes)
         *  pawns = wolfs(bleedKillAfter3)
         *  knights = Centaur(KillUnitBehindIfleft)
         *  bishop = Elephant(Capture2Adjacent)
         *  rook = Bear(2lives)
         *  queen = Liones
         *  
         *  !!!command the nature!!!
         *  --t3,6+ BeastMaster--
         *  enemy = 
         *  
         *  king = Moves2getherwith2Dogs
         *  pawns = HuntingDogs, Hunter(settrapBear&Net), 
         *  knights = CombatHorses(rook&knight)
         *  bishop = Mahout(CantCapturedPawns)
         *  rook = Cage(CanSpawn2Dogs)
         *  queen = veterinerian(canResAnimalType)
         *  
         */
    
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
        
        // —— VALUE-BASED BLACK SETUP ——
        if (RandomizeBlackByValue)
        {
            // 1) Build list of white (non-king) that are active
            var whiteActive = WhitePieces.transform
                .Cast<Transform>()
                .Select(t => t.gameObject)
                .Where(go => !go.name.Contains("King") && go.activeSelf)
                .ToList();

            // 2) Compute target material value
            int target = whiteActive.Sum(go => GetPieceValue(go));
            int lower = Mathf.Max(0, target - 4);
            int upper = target - 2;

            // 3) Candidate black pieces (non-king)
            var candidates = BlackPieces.transform
                .Cast<Transform>()
                .Select(t => t.gameObject)
                .Where(go => !go.name.Contains("King"))
                .ToList();

            // 4) Try random subsets until sum ∈ [lower,upper]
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
            // 5) Fallback if nothing found
            if (chosen == null)
                chosen = candidates.OrderBy(_ => Random.value).Take(1).ToList();

            // 6) Destroy unchosen
            foreach (var p in candidates.Except(chosen))
            {
                p.SetActive(false);
                Destroy(p);
            }
            
            // 7) Place and activate chosen pieces
            foreach (var piece in chosen.OrderBy(_ => Random.value))
            {
                if (blackSquares.Count == 0) break;
                int idx = Random.Range(0, blackSquares.Count);
                var pos = blackSquares[idx];
                blackSquares.RemoveAt(idx);

                piece.transform.position = new Vector3(
                    pos.x, pos.y, piece.transform.position.z
                );
                piece.SetActive(true);
            }
        }
        // —— COUNT BASED BLACK SETUP ——
        else if (RandomizeBlackPieces)
        {
            // 2) Get all non-king black pieces
            var allNonKingBlack = BlackPieces.transform
                .Cast<Transform>()
                .Select(t => t.gameObject)
                .Where(go => !go.name.Contains("King"))
                .ToList();

            // 3) Randomly select the subset to keep
            var blackList = allNonKingBlack
                .OrderBy(_ => Random.value)
                .Take(BlackPiecesCount)
                .ToList();

            // 4) Destroy the unselected pieces
            var toDestroy = allNonKingBlack.Except(blackList).ToList();
            foreach (var piece in toDestroy)
            {                
                Destroy(piece);
            }

            // 5) Place the selected pieces on random squares
            foreach (var piece in blackList.OrderBy(_ => Random.value))
            {
                if (blackSquares.Count == 0) break;
                int idx = Random.Range(0, blackSquares.Count);
                var pos = blackSquares[idx];
                blackSquares.RemoveAt(idx);

                piece.transform.position = new Vector3(
                    pos.x,
                    pos.y,
                    piece.transform.position.z
                );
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
        var sb = new System.Text.StringBuilder();
        // ranks 8 down to 1
        for (int rank = 7; rank >= 0; rank--)
        {
            int empty = 0;

            for (int file = 0; file < 8; file++)
            {
                // world‐space center of this square
                Vector3 world = ChessUtils.CoordToWorld(new Vector2Int(file, rank), 0);

                // get *all* colliders here
                var hits = Physics2D.OverlapPointAll(world);

                // pick the first PieceController, if any
                PieceController pc = hits
                    .Select(h => h.GetComponentInParent<PieceController>())
                    .FirstOrDefault(p => p != null);

                if (pc == null)
                {
                    empty++;
                }
                else
                {
                    // flush any empty‐count
                    if (empty > 0) { sb.Append(empty); empty = 0; }

                    // append the appropriate FEN char
                    sb.Append(GetFENCode(pc));
                }
            }
            if (empty > 0) sb.Append(empty);
            if (rank > 0) sb.Append('/');
        }
        // side to move, castling, en passant, half/full move clocks:
        sb.Append(" w - - 0 1");
        return sb.ToString();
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
        /* Transform kingT = WhiteTurn
             ? WhitePieces.transform.Find("White King")
             : BlackPieces.transform.Find("Black King");
         Transform enemyRoot = WhiteTurn ? BlackPieces.transform : WhitePieces.transform;*/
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

        string best = StockfishAI.GetBestMove(MoveHistory, StartingFEN);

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
            Checkmate();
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

        // —— GUARD THE MOVE & LOG ONLY ON SUCCESS ——  
        bool moved = pc.MovePiece(target);
        if (!moved)
        {
            Debug.LogError($"[DoAIMove] invalid AI move {fromSq}->{toSq} for {pieceName}");
            EndTurn();
            yield break;
        }

        Debug.Log($"[AI Move] {pieceName} from {fromSq} to {toSq}");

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
        // In EndTurn(), WhiteTurn has already been flipped to indicate
        // whose turn it is — so:
        //   WhiteTurn == false  → it’s Black’s turn → Black was mated → White wins
        //   WhiteTurn == true   → it’s White’s turn  → White was mated → Black wins

        if (!WhiteTurn)
        {
            // White checkmated Black → show Victory screen
            SceneManager.LoadScene("VictoryScene");
        }
        else
        {
            // Black checkmated White → show You Lost / Retry screen
            SceneManager.LoadScene("GameOverScene");
        }
    }
}
