// Movement rule tests for FoolsRoad (Unity chess roguelike).
// These are EditMode tests: no Play-mode lifecycle, no UI, no audio, no AI.
// ValidateMovement is called directly on PieceController instances.
//
// Board coordinate system (ChessUtils):
//   MinCoord = -3.5f
//   world.x = file + MinCoord  (file 0..7 = a..h)
//   world.y = rank + MinCoord  (rank 0..7 = ranks 1..8)
//
// Helper: Sq(file, rank) converts to world Vector3.

using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

public class MovementTests
{
    // ── scene objects ──────────────────────────────────────────
    private GameObject _gcGO;
    private GameController _gc;
    private GameObject _whitePiecesGO;
    private GameObject _blackPiecesGO;

    // Reflection handle for the private `moved` field on PieceController
    private static readonly FieldInfo s_movedField =
        typeof(PieceController).GetField("moved",
            BindingFlags.NonPublic | BindingFlags.Instance);

    // ── helpers ────────────────────────────────────────────────
    /// <summary>World position for board square (file, rank), each 0..7.</summary>
    static Vector3 Sq(int file, int rank) =>
        new Vector3(file + ChessUtils.MinCoord, rank + ChessUtils.MinCoord, 0f);

    /// <summary>
    /// Creates a piece GameObject, tags it, positions it, and manually wires
    /// all PieceController fields. Awake() does NOT fire in EditMode tests,
    /// so every required reference must be set explicitly here.
    /// </summary>
    GameObject MakePiece(string pieceName, string tag, int file, int rank)
    {
        var go = new GameObject(pieceName);
        go.tag = tag;
        go.transform.position = Sq(file, rank);

        var pc = go.AddComponent<PieceController>();
        // Awake() does not run in EditMode — wire refs manually.
        pc.GameController = _gc;
        pc.WhitePieces    = _whitePiecesGO;
        pc.BlackPieces    = _blackPiecesGO;

        // Parent into the correct container so GetPieceOnPosition can find it.
        go.transform.SetParent(
            (tag == "White" ? _whitePiecesGO : _blackPiecesGO).transform,
            worldPositionStays: true);

        return go;
    }

    PieceController PC(GameObject go) => go.GetComponent<PieceController>();

    void SetMoved(PieceController pc, bool val) => s_movedField.SetValue(pc, val);
    bool GetMoved(PieceController pc) => (bool)s_movedField.GetValue(pc);

    /// <summary>Calls ValidateMovement with excludeCheck=true (tests move pattern only).</summary>
    bool CanMove(GameObject piece, int toFile, int toRank)
    {
        var pc = PC(piece);
        return pc.ValidateMovement(piece.transform.position, Sq(toFile, toRank),
            out _, excludeCheck: true);
    }

    /// <summary>Calls ValidateMovement with excludeCheck=false (includes check detection).</summary>
    bool CanMoveChecked(GameObject piece, int toFile, int toRank)
    {
        var pc = PC(piece);
        return pc.ValidateMovement(piece.transform.position, Sq(toFile, toRank),
            out _, excludeCheck: false);
    }

    // ── SetUp / TearDown ───────────────────────────────────────
    [SetUp]
    public void SetUp()
    {
        _gcGO = new GameObject("GameController");
        _gc = _gcGO.AddComponent<GameController>();

        // Create piece containers and wire them up.
        _whitePiecesGO = new GameObject("WhitePieces");
        _blackPiecesGO = new GameObject("BlackPieces");
        _gc.WhitePieces = _whitePiecesGO;
        _gc.BlackPieces = _blackPiecesGO;
    }

    [TearDown]
    public void TearDown()
    {
        // Destroy all scene objects created during the test
        foreach (Transform t in _whitePiecesGO.transform)
            Object.DestroyImmediate(t.gameObject);
        foreach (Transform t in _blackPiecesGO.transform)
            Object.DestroyImmediate(t.gameObject);

        Object.DestroyImmediate(_whitePiecesGO);
        Object.DestroyImmediate(_blackPiecesGO);
        Object.DestroyImmediate(_gcGO);
    }

    // ══════════════════════════════════════════════════════════════
    // 1. STANDARD PAWN (White, forward = +rank)
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void Pawn_White_ForwardOne_IsLegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        Assert.IsTrue(CanMove(pawn, 3, 2));
    }

    [Test]
    public void Pawn_White_ForwardOne_BlockedByFriendly_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        MakePiece("WhitePawn2", "White", 3, 2); // blocker
        Assert.IsFalse(CanMove(pawn, 3, 2));
    }

    [Test]
    public void Pawn_White_ForwardOne_BlockedByEnemy_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        MakePiece("BlackPawn", "Black", 3, 2); // blocker
        Assert.IsFalse(CanMove(pawn, 3, 2));
    }

    [Test]
    public void Pawn_White_DiagonalCapture_IsLegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        MakePiece("BlackPawn", "Black", 4, 2); // diagonal enemy
        Assert.IsTrue(CanMove(pawn, 4, 2));
    }

    [Test]
    public void Pawn_White_DiagonalToEmpty_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        Assert.IsFalse(CanMove(pawn, 4, 2));
    }

    [Test]
    public void Pawn_White_DiagonalCaptureFriendly_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        MakePiece("WhiteKnight", "White", 4, 2);
        Assert.IsFalse(CanMove(pawn, 4, 2));
    }

    [Test]
    public void Pawn_White_Backward_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 3);
        Assert.IsFalse(CanMove(pawn, 3, 2));
    }

    [Test]
    public void Pawn_White_SideStep_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 3);
        Assert.IsFalse(CanMove(pawn, 4, 3));
    }

    [Test]
    public void Pawn_Black_ForwardOne_IsLegal()
    {
        var pawn = MakePiece("BlackPawn", "Black", 3, 5);
        Assert.IsTrue(CanMove(pawn, 3, 4));
    }

    [Test]
    public void Pawn_Black_DiagonalCapture_IsLegal()
    {
        var pawn = MakePiece("BlackPawn", "Black", 3, 5);
        MakePiece("WhitePawn", "White", 4, 4);
        Assert.IsTrue(CanMove(pawn, 4, 4));
    }

    // ── Double-step ──
    [Test]
    public void Pawn_White_DoubleStep_FirstMove_IsLegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        // moved = false by default
        Assert.IsTrue(CanMove(pawn, 3, 3));
    }

    [Test]
    public void Pawn_White_DoubleStep_AfterMove_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 2);
        SetMoved(PC(pawn), true);
        Assert.IsFalse(CanMove(pawn, 3, 4));
    }

    [Test]
    public void Pawn_White_DoubleStep_PathBlocked_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        MakePiece("BlackPawn", "Black", 3, 2); // blocks path
        Assert.IsFalse(CanMove(pawn, 3, 3));
    }

    [Test]
    public void Pawn_White_DoubleStep_DestinationOccupied_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        MakePiece("BlackPawn", "Black", 3, 3); // occupied destination
        Assert.IsFalse(CanMove(pawn, 3, 3));
    }

    // ── En passant ──
    [Test]
    public void Pawn_White_EnPassant_IsLegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 4);
        var enemy = MakePiece("BlackPawn", "Black", 4, 4); // beside white pawn
        PC(enemy).DoubleStep = true; // just did double-step
        Assert.IsTrue(CanMove(pawn, 4, 5));
    }

    [Test]
    public void Pawn_White_EnPassant_NoDoubleStep_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 4);
        var enemy = MakePiece("BlackPawn", "Black", 4, 4);
        PC(enemy).DoubleStep = false; // did NOT just double-step
        Assert.IsFalse(CanMove(pawn, 4, 5));
    }

    // ── Cannot capture BulP ──
    [Test]
    public void Pawn_White_CannotCapture_BulP()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        MakePiece("BulP", "Black", 4, 2);
        Assert.IsFalse(CanMove(pawn, 4, 2));
    }

    // ── Cannot capture MahoB (base) ──
    [Test]
    public void Pawn_White_CannotCapture_MahoB()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 1);
        MakePiece("MahoB", "Black", 4, 2);
        Assert.IsFalse(CanMove(pawn, 4, 2));
    }

    // ══════════════════════════════════════════════════════════════
    // 2. KNIGHT
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void Knight_LShape_2x1_IsLegal()
    {
        var knight = MakePiece("WhiteKnight", "White", 3, 3);
        Assert.IsTrue(CanMove(knight, 5, 4)); // +2 file, +1 rank
    }

    [Test]
    public void Knight_LShape_1x2_IsLegal()
    {
        var knight = MakePiece("WhiteKnight", "White", 3, 3);
        Assert.IsTrue(CanMove(knight, 4, 5)); // +1 file, +2 rank
    }

    [Test]
    public void Knight_LShape_AllEight_Legal()
    {
        var knight = MakePiece("WhiteKnight", "White", 3, 3);
        int[,] offsets = { {2,1},{2,-1},{-2,1},{-2,-1},{1,2},{1,-2},{-1,2},{-1,-2} };
        for (int i = 0; i < 8; i++)
        {
            int tf = 3 + offsets[i, 0];
            int tr = 3 + offsets[i, 1];
            Assert.IsTrue(CanMove(knight, tf, tr),
                $"Knight should reach offset ({offsets[i,0]},{offsets[i,1]})");
        }
    }

    [Test]
    public void Knight_NonLShape_IsIllegal()
    {
        var knight = MakePiece("WhiteKnight", "White", 3, 3);
        Assert.IsFalse(CanMove(knight, 5, 5)); // diagonal
        Assert.IsFalse(CanMove(knight, 4, 3)); // horizontal
        Assert.IsFalse(CanMove(knight, 3, 5)); // straight vertical
    }

    [Test]
    public void Knight_JumpsOverPieces_IsLegal()
    {
        var knight = MakePiece("WhiteKnight", "White", 3, 3);
        // Place pieces in the knight's path (knights jump)
        MakePiece("WhitePawn", "White", 4, 3);
        MakePiece("WhitePawn2", "White", 3, 4);
        Assert.IsTrue(CanMove(knight, 5, 4));
    }

    [Test]
    public void Knight_FriendlyOnDestination_IsIllegal()
    {
        var knight = MakePiece("WhiteKnight", "White", 3, 3);
        MakePiece("WhitePawn", "White", 5, 4); // friendly on target
        Assert.IsFalse(CanMove(knight, 5, 4));
    }

    [Test]
    public void Knight_CapturesEnemy_IsLegal()
    {
        var knight = MakePiece("WhiteKnight", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 4); // enemy on target
        Assert.IsTrue(CanMove(knight, 5, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 3. BISHOP
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void Bishop_Diagonal_ClearPath_IsLegal()
    {
        var bishop = MakePiece("WhiteBishop", "White", 0, 0);
        Assert.IsTrue(CanMove(bishop, 4, 4));
    }

    [Test]
    public void Bishop_Diagonal_BlockedPath_IsIllegal()
    {
        var bishop = MakePiece("WhiteBishop", "White", 0, 0);
        MakePiece("WhitePawn", "White", 2, 2); // blocks at (2,2)
        Assert.IsFalse(CanMove(bishop, 4, 4));
    }

    [Test]
    public void Bishop_Straight_IsIllegal()
    {
        var bishop = MakePiece("WhiteBishop", "White", 0, 0);
        Assert.IsFalse(CanMove(bishop, 4, 0)); // horizontal
        Assert.IsFalse(CanMove(bishop, 0, 4)); // vertical
    }

    [Test]
    public void Bishop_CapturesEnemy_Diagonal_IsLegal()
    {
        var bishop = MakePiece("WhiteBishop", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 3, 3);
        Assert.IsTrue(CanMove(bishop, 3, 3));
    }

    [Test]
    public void Bishop_CannotCapture_MahoBUP_IsIllegal()
    {
        var bishop = MakePiece("WhiteBishop", "White", 0, 0);
        MakePiece("MahoBUP", "Black", 3, 3);
        Assert.IsFalse(CanMove(bishop, 3, 3));
    }

    // ══════════════════════════════════════════════════════════════
    // 4. ROOK
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void Rook_Horizontal_ClearPath_IsLegal()
    {
        var rook = MakePiece("WhiteRook", "White", 0, 0);
        Assert.IsTrue(CanMove(rook, 7, 0));
    }

    [Test]
    public void Rook_Vertical_ClearPath_IsLegal()
    {
        var rook = MakePiece("WhiteRook", "White", 0, 0);
        Assert.IsTrue(CanMove(rook, 0, 7));
    }

    [Test]
    public void Rook_Horizontal_Blocked_IsIllegal()
    {
        var rook = MakePiece("WhiteRook", "White", 0, 0);
        MakePiece("WhitePawn", "White", 3, 0); // blocker
        Assert.IsFalse(CanMove(rook, 7, 0));
    }

    [Test]
    public void Rook_Diagonal_IsIllegal()
    {
        var rook = MakePiece("WhiteRook", "White", 0, 0);
        Assert.IsFalse(CanMove(rook, 3, 3));
    }

    [Test]
    public void Rook_CapturesEnemy_IsLegal()
    {
        var rook = MakePiece("WhiteRook", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 0, 5);
        Assert.IsTrue(CanMove(rook, 0, 5));
    }

    // ══════════════════════════════════════════════════════════════
    // 5. QUEEN
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void Queen_Straight_IsLegal()
    {
        var queen = MakePiece("WhiteQueen", "White", 3, 3);
        Assert.IsTrue(CanMove(queen, 7, 3)); // horizontal
        Assert.IsTrue(CanMove(queen, 3, 7)); // vertical
    }

    [Test]
    public void Queen_Diagonal_IsLegal()
    {
        var queen = MakePiece("WhiteQueen", "White", 3, 3);
        Assert.IsTrue(CanMove(queen, 6, 6));
        Assert.IsTrue(CanMove(queen, 0, 0));
    }

    [Test]
    public void Queen_LShape_IsIllegal()
    {
        var queen = MakePiece("WhiteQueen", "White", 3, 3);
        Assert.IsFalse(CanMove(queen, 5, 4)); // L-shape
    }

    [Test]
    public void Queen_BlockedDiagonal_IsIllegal()
    {
        var queen = MakePiece("WhiteQueen", "White", 0, 0);
        MakePiece("WhitePawn", "White", 2, 2);
        Assert.IsFalse(CanMove(queen, 5, 5));
    }

    // ══════════════════════════════════════════════════════════════
    // 6. KING — movement
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void King_OneSquareAllDirections_IsLegal()
    {
        var king = MakePiece("WhiteKing", "White", 3, 3);
        int[,] dirs = {{1,0},{-1,0},{0,1},{0,-1},{1,1},{1,-1},{-1,1},{-1,-1}};
        for (int i = 0; i < 8; i++)
        {
            int tf = 3 + dirs[i, 0];
            int tr = 3 + dirs[i, 1];
            Assert.IsTrue(CanMove(king, tf, tr),
                $"King should move to offset ({dirs[i,0]},{dirs[i,1]})");
        }
    }

    [Test]
    public void King_TwoSquaresWithoutCastling_IsIllegal()
    {
        var king = MakePiece("WhiteKing", "White", 4, 0);
        SetMoved(PC(king), true); // has moved — no castling
        Assert.IsFalse(CanMove(king, 6, 0)); // 2 squares right
        Assert.IsFalse(CanMove(king, 2, 0)); // 2 squares left
    }

    [Test]
    public void King_FriendlyOnTarget_IsIllegal()
    {
        var king = MakePiece("WhiteKing", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 3);
        Assert.IsFalse(CanMove(king, 4, 3));
    }

    [Test]
    public void King_CapturesEnemy_IsLegal()
    {
        var king = MakePiece("WhiteKing", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 3);
        Assert.IsTrue(CanMove(king, 4, 3));
    }

    // ── Castling ──
    // Standard King kingside:
    // King starts at file 4, Rook at file 7, King moves to file 6 (+2).
    [Test]
    public void King_Castling_Kingside_IsLegal()
    {
        var king = MakePiece("WhiteKing", "White", 4, 0);
        var rook = MakePiece("WhiteRook", "White", 7, 0);
        // Both haven't moved (default), path is clear
        Assert.IsTrue(CanMove(king, 6, 0));
    }

    [Test]
    public void King_Castling_Queenside_IsLegal()
    {
        var king = MakePiece("WhiteKing", "White", 4, 0);
        var rook = MakePiece("WhiteRook", "White", 0, 0);
        Assert.IsTrue(CanMove(king, 2, 0));
    }

    [Test]
    public void King_Castling_KingMoved_IsIllegal()
    {
        var king = MakePiece("WhiteKing", "White", 4, 0);
        var rook = MakePiece("WhiteRook", "White", 7, 0);
        SetMoved(PC(king), true); // king already moved
        Assert.IsFalse(CanMove(king, 6, 0));
    }

    [Test]
    public void King_Castling_RookMoved_IsIllegal()
    {
        var king = MakePiece("WhiteKing", "White", 4, 0);
        var rook = MakePiece("WhiteRook", "White", 7, 0);
        SetMoved(PC(rook), true); // rook already moved
        Assert.IsFalse(CanMove(king, 6, 0));
    }

    [Test]
    public void King_Castling_PathBlocked_IsIllegal()
    {
        var king = MakePiece("WhiteKing", "White", 4, 0);
        var rook = MakePiece("WhiteRook", "White", 7, 0);
        MakePiece("WhiteBishop", "White", 5, 0); // blocks path
        Assert.IsFalse(CanMove(king, 6, 0));
    }

    // ══════════════════════════════════════════════════════════════
    // 7. STATE MODIFIERS
    // ══════════════════════════════════════════════════════════════

    // ── Rooted ──
    [Test]
    public void Rooted_Pawn_CannotMove()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 3);
        PC(pawn).ApplyRoot(2);
        Assert.IsFalse(CanMove(pawn, 3, 4));
    }

    [Test]
    public void Rooted_Rook_CannotMove()
    {
        var rook = MakePiece("WhiteRook", "White", 3, 3);
        PC(rook).ApplyRoot(1);
        Assert.IsFalse(CanMove(rook, 3, 7));
    }

    [Test]
    public void Rooted_King_CanStillMove()
    {
        // Kings are exempt from the IsRooted movement block.
        // Root traps already cannot root Kings (TryTriggerRootTrapAt checks IsKing),
        // and ValidateMovement skips the rooted check for Kings too.
        var king = MakePiece("WhiteKing", "White", 3, 3);
        PC(king).ApplyRoot(1);
        Assert.IsTrue(CanMove(king, 4, 3),
            "A rooted King must still be able to move — Kings are immune to root");
    }

    [Test]
    public void NotRooted_AfterTickRoot_CanMove()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 3);
        PC(pawn).ApplyRoot(1);
        PC(pawn).TickRoot();
        Assert.IsTrue(CanMove(pawn, 3, 4), "After tick, root should expire and pawn can move");
    }

    // ── Shielded ──
    [Test]
    public void Shielded_Enemy_CannotBeCaptured()
    {
        var attacker = MakePiece("WhiteRook", "White", 0, 5);
        var defender = MakePiece("BlackPawn", "Black", 7, 5);
        PC(defender).IsShielded = true;
        Assert.IsFalse(CanMove(attacker, 7, 5));
    }

    [Test]
    public void Shielded_Friendly_StillBlocksMovement()
    {
        // Shielded friendly should still block (friendly-fire rule applies first)
        var rook = MakePiece("WhiteRook", "White", 0, 5);
        var blocker = MakePiece("WhitePawn", "White", 7, 5);
        PC(blocker).IsShielded = true;
        Assert.IsFalse(CanMove(rook, 7, 5));
    }

    // ══════════════════════════════════════════════════════════════
    // 8. CAPTURE IMMUNITY
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void Knight_CannotCapture_MahoBUP()
    {
        var knight = MakePiece("WhiteKnight", "White", 3, 3);
        MakePiece("MahoBUP", "Black", 5, 4);
        Assert.IsFalse(CanMove(knight, 5, 4));
    }

    [Test]
    public void Knight_CannotCapture_UPBulP()
    {
        var knight = MakePiece("WhiteKnight", "White", 3, 3);
        MakePiece("UPBulP", "Black", 5, 4);
        Assert.IsFalse(CanMove(knight, 5, 4));
    }

    [Test]
    public void Bishop_CannotCapture_UPBulP()
    {
        var bishop = MakePiece("WhiteBishop", "White", 0, 0);
        MakePiece("UPBulP", "Black", 3, 3);
        Assert.IsFalse(CanMove(bishop, 3, 3));
    }

    [Test]
    public void Rook_CAN_Capture_UPBulP()
    {
        // Rook is NOT a knight or bishop, so global immunity does not apply
        var rook = MakePiece("WhiteRook", "White", 0, 5);
        MakePiece("UPBulP", "Black", 7, 5);
        Assert.IsTrue(CanMove(rook, 7, 5));
    }

    // ══════════════════════════════════════════════════════════════
    // 9. CommandKing — cannot capture
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void CommandKing_MoveToEmpty_IsLegal()
    {
        var ck = MakePiece("CommandKing", "White", 3, 3);
        Assert.IsTrue(CanMove(ck, 4, 3));
    }

    [Test]
    public void CommandKing_MoveToEnemy_IsIllegal()
    {
        var ck = MakePiece("CommandKing", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 3);
        Assert.IsFalse(CanMove(ck, 4, 3),
            "CommandKing cannot capture — any occupied square is illegal");
    }

    [Test]
    public void CommandKing_MoveToFriendly_IsIllegal()
    {
        var ck = MakePiece("CommandKing", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 3);
        Assert.IsFalse(CanMove(ck, 4, 3));
    }

    [Test]
    public void CommandKing_TwoSquares_IsIllegal()
    {
        var ck = MakePiece("CommandKing", "White", 3, 3);
        Assert.IsFalse(CanMove(ck, 5, 3));
    }

    // ══════════════════════════════════════════════════════════════
    // 10. WarKing
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void WarKing_OneSquare_IsLegal()
    {
        var wk = MakePiece("WarKing", "White", 3, 3);
        Assert.IsTrue(CanMove(wk, 4, 3));
        Assert.IsTrue(CanMove(wk, 3, 4));
        Assert.IsTrue(CanMove(wk, 4, 4));
    }

    [Test]
    public void WarKing_LShape_IsLegal()
    {
        var wk = MakePiece("WarKing", "White", 3, 3);
        Assert.IsTrue(CanMove(wk, 5, 4)); // 2×1
        Assert.IsTrue(CanMove(wk, 4, 5)); // 1×2
    }

    [Test]
    public void WarKing_LShape_CannotCapture_EnemyKing()
    {
        var wk = MakePiece("WarKing", "White", 3, 3);
        MakePiece("BlackKing", "Black", 5, 4);
        Assert.IsFalse(CanMove(wk, 5, 4),
            "WarKing cannot capture enemy King via L-move");
    }

    [Test]
    public void WarKing_LShape_CAN_Capture_EnemyPawn()
    {
        var wk = MakePiece("WarKing", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 4);
        Assert.IsTrue(CanMove(wk, 5, 4));
    }

    [Test]
    public void WarKing_ThreeSquaresStraight_IsIllegal()
    {
        var wk = MakePiece("WarKing", "White", 3, 3);
        Assert.IsFalse(CanMove(wk, 6, 3));
    }

    // ══════════════════════════════════════════════════════════════
    // 11. BersP — can move AND capture forward; cannot move diagonally
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void BersP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteBersP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void BersP_ForwardCapture_IsLegal()
    {
        var p = MakePiece("WhiteBersP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsTrue(CanMove(p, 3, 4),
            "BersP should be able to capture straight forward (unlike standard pawn)");
    }

    [Test]
    public void BersP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteBersP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void BersP_DiagonalWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteBersP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4),
            "BersP diagonal capture is not allowed");
    }

    [Test]
    public void BersP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteBersP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    // ══════════════════════════════════════════════════════════════
    // 12. BulP — can only move straight forward; cannot capture
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void BulP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteBulP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void BulP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteBulP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4),
            "BulP cannot capture — forward must be empty");
    }

    [Test]
    public void BulP_Diagonal_IsIllegal()
    {
        var p = MakePiece("WhiteBulP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 13. SkirmP — captures diagonally OR on empty diagonals (unlike standard pawn)
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void SkirmP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteSkirmP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void SkirmP_DiagonalToEmpty_IsLegal()
    {
        var p = MakePiece("WhiteSkirmP", "White", 3, 3);
        // SkirmP can move diagonally even without enemy
        Assert.IsTrue(CanMove(p, 4, 4),
            "SkirmP can move diagonally to an empty square");
    }

    [Test]
    public void SkirmP_DiagonalToEnemy_IsLegal()
    {
        var p = MakePiece("WhiteSkirmP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 14. SurB — diagonal, passes through friendlies
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void SurB_Diagonal_ClearPath_IsLegal()
    {
        var b = MakePiece("WhiteSurB", "White", 0, 0);
        Assert.IsTrue(CanMove(b, 4, 4));
    }

    [Test]
    public void SurB_Diagonal_ThroughFriendly_IsLegal()
    {
        var b = MakePiece("WhiteSurB", "White", 0, 0);
        MakePiece("WhitePawn", "White", 2, 2); // friendly in path
        // Base SurB ignores friendly pieces along the path
        Assert.IsTrue(CanMove(b, 4, 4),
            "SurB passes through friendly pieces on diagonal");
    }

    [Test]
    public void SurB_Diagonal_BlockedByEnemy_IsIllegal()
    {
        var b = MakePiece("WhiteSurB", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 2, 2); // enemy in path
        Assert.IsFalse(CanMove(b, 4, 4),
            "Base SurB is blocked by enemies along the path");
    }

    [Test]
    public void SurB_Straight_IsIllegal()
    {
        var b = MakePiece("WhiteSurB", "White", 0, 0);
        Assert.IsFalse(CanMove(b, 4, 0));
    }

    // ══════════════════════════════════════════════════════════════
    // 15. BOARD EDGE CASES
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void Pawn_OnRank7_MovesToRank8_IsLegal()
    {
        // White pawn on rank 6 (index) can move to rank 7 (the last rank)
        var pawn = MakePiece("WhitePawn", "White", 3, 6);
        Assert.IsTrue(CanMove(pawn, 3, 7));
    }

    [Test]
    public void Rook_FileEdge_IsLegal()
    {
        var rook = MakePiece("WhiteRook", "White", 0, 3);
        Assert.IsTrue(CanMove(rook, 7, 3)); // full horizontal sweep
    }

    [Test]
    public void Knight_EdgeOfBoard_ValidLShape_IsLegal()
    {
        var knight = MakePiece("WhiteKnight", "White", 0, 0);
        Assert.IsTrue(CanMove(knight, 2, 1));
        Assert.IsTrue(CanMove(knight, 1, 2));
    }

    // ══════════════════════════════════════════════════════════════
    // 16. REGRESSION — identified edge cases
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Regression: BersP does NOT skip the BulP capture immunity that standard
    /// pawns check. A base BulP should not be capturable by BersP either.
    /// This test documents the ACTUAL current behavior (BersP CAN capture BulP).
    /// If this is a bug, the test will alert when the behavior changes.
    /// </summary>
    [Test]
    public void BersP_VsBulP_CaptureForward_CurrentBehavior()
    {
        var bersp = MakePiece("WhiteBersP", "White", 3, 3);
        MakePiece("BulP", "Black", 3, 4); // base BulP (not UPBulP)
        bool result = CanMove(bersp, 3, 4);
        // Document current behavior:
        // BersP code does not check BulP immunity for base BulP.
        // If this is intentional, result is true; if a bug, this test finds it.
        Assert.IsTrue(result,
            "REGRESSION: BersP currently CAN capture base BulP because BersP has no BulP-immunity check. " +
            "If BulP should be immune, add the BulP check to BersP's ValidateMovement branch.");
    }

    /// <summary>
    /// Regression: SkirmP has no BulP immunity check either.
    /// </summary>
    [Test]
    public void SkirmP_VsBulP_CurrentBehavior()
    {
        var skirmp = MakePiece("WhiteSkirmP", "White", 3, 3);
        MakePiece("BulP", "Black", 4, 4); // diagonal from skirmP
        bool result = CanMove(skirmp, 4, 4);
        Assert.IsTrue(result,
            "REGRESSION: SkirmP currently CAN capture base BulP. " +
            "Standard Pawn cannot. Inconsistency documented here.");
    }

    /// <summary>
    /// Regression: King move-to-same-square (dx==0, dy==0) must return false.
    /// </summary>
    [Test]
    public void King_NoMove_SameSquare_IsIllegal()
    {
        var king = MakePiece("WhiteKing", "White", 3, 3);
        Assert.IsFalse(CanMove(king, 3, 3));
    }

    /// <summary>
    /// Regression: Pawn same-square is also illegal.
    /// </summary>
    [Test]
    public void Pawn_NoMove_SameSquare_IsIllegal()
    {
        var pawn = MakePiece("WhitePawn", "White", 3, 3);
        Assert.IsFalse(CanMove(pawn, 3, 3));
    }

    /// <summary>
    /// Regression: Standard King castling requires the rook to have "Rook" in its name.
    /// A piece at the rook position with a different name must NOT enable castling.
    /// </summary>
    [Test]
    public void King_Castling_NonRookAtCorner_IsIllegal()
    {
        var king = MakePiece("WhiteKing", "White", 4, 0);
        MakePiece("WhitePawn", "White", 7, 0); // NOT a Rook
        Assert.IsFalse(CanMove(king, 6, 0),
            "Castling requires a Rook at the corner, not just any piece");
    }
}
