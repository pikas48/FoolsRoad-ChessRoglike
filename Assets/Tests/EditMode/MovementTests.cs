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

    // ══════════════════════════════════════════════════════════════
    // 17. SpearP — standard pawn: forward + diagonal capture only
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void SpearP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteSpearP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void SpearP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteSpearP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void SpearP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteSpearP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void SpearP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteSpearP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void SpearP_DiagonalFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteSpearP", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void SpearP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteSpearP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void SpearP_Black_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("BlackSpearP", "Black", 3, 5);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void SpearP_Black_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("BlackSpearP", "Black", 3, 5);
        MakePiece("WhitePawn", "White", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 18. GuardP — standard pawn + can block line-check or capture checker
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void GuardP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteGuardP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void GuardP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteGuardP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void GuardP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteGuardP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void GuardP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteGuardP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void GuardP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteGuardP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    /// <summary>
    /// GuardP special mechanic: when the king is in check from a sliding piece (Rook/Bishop/Queen),
    /// GuardP may move to any intervening square to block the check, even if that square is not
    /// a normal pawn destination.
    /// Setup: White King at a0, Black Rook at h0 checking along rank 0.
    /// GuardP at e3 should be able to "teleport" to e0 to block.
    /// </summary>
    [Test]
    public void GuardP_BlocksLineCheck_WhenKingInCheck_IsLegal()
    {
        MakePiece("WhiteKing", "White", 0, 0);      // king at a1
        var guard = MakePiece("WhiteGuardP", "White", 4, 3); // guard at e4
        MakePiece("BlackRook", "Black", 7, 0);       // rook at h1, gives check along rank 0
        // Square (4,0) is between king (0,0) and rook (7,0) → GuardP can block there
        Assert.IsTrue(CanMove(guard, 4, 0),
            "GuardP should be able to move to a blocking square between the king and the checking rook");
    }

    /// <summary>
    /// GuardP cannot block on a square NOT between the king and the attacker.
    /// </summary>
    [Test]
    public void GuardP_NonBlockingSquare_WhenKingInCheck_IsIllegal()
    {
        MakePiece("WhiteKing", "White", 0, 0);
        var guard = MakePiece("WhiteGuardP", "White", 4, 3);
        MakePiece("BlackRook", "Black", 7, 0);       // check along rank 0
        // Rank 2 is NOT on the check line, so this is an illegal non-pawn move
        Assert.IsFalse(CanMove(guard, 2, 2),
            "GuardP cannot move to a square that does not block the check");
    }

    /// <summary>
    /// UPGuardP: can capture the checking piece directly (the base GuardP can only block).
    /// </summary>
    [Test]
    public void UPGuardP_CapturesChecker_IsLegal()
    {
        MakePiece("WhiteKing", "White", 0, 0);
        var guard = MakePiece("WhiteUPGuardP", "White", 4, 3);
        MakePiece("BlackRook", "Black", 5, 0);       // rook at f1, gives check along rank 0
        // UPGuardP can move directly onto the checker's square to capture it
        Assert.IsTrue(CanMove(guard, 5, 0),
            "UPGuardP can capture the checking piece directly");
    }

    // ══════════════════════════════════════════════════════════════
    // 19. BulP (BulwarkP) — additional coverage
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void BulP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteBulP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void BulP_DiagonalToEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteBulP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4), "BulP cannot capture diagonally");
    }

    [Test]
    public void BulP_Black_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("BlackBulP", "Black", 3, 5);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 20. SkirmP — additional: friendly diagonal, backward, forward blocker
    //     UPSkirmP — horizontal sidestep (non-capture only)
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void SkirmP_DiagonalToFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteSkirmP", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void SkirmP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteSkirmP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void SkirmP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteSkirmP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void SkirmP_Black_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("BlackSkirmP", "Black", 3, 5);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void UPSkirmP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteUPSkirmP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void UPSkirmP_HorizontalToEmpty_IsLegal()
    {
        var p = MakePiece("WhiteUPSkirmP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 4, 3), "UPSkirmP can sidestep one square horizontally");
        Assert.IsTrue(CanMove(p, 2, 3), "UPSkirmP can sidestep left as well");
    }

    [Test]
    public void UPSkirmP_HorizontalToEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteUPSkirmP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 3);
        Assert.IsFalse(CanMove(p, 4, 3), "UPSkirmP horizontal move is non-capture only");
    }

    [Test]
    public void UPSkirmP_HorizontalTwoSquares_IsIllegal()
    {
        var p = MakePiece("WhiteUPSkirmP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 5, 3), "UPSkirmP can only sidestep one square");
    }

    // ══════════════════════════════════════════════════════════════
    // 21. BersP — additional: UPBersP two-step straight
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void UPBersP_OneStepForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteUPBersP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void UPBersP_TwoStepForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteUPBersP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 5), "UPBersP can move 2 squares straight if path is clear");
    }

    [Test]
    public void UPBersP_TwoStepMidBlocked_IsIllegal()
    {
        var p = MakePiece("WhiteUPBersP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4); // blocks intermediate square
        Assert.IsFalse(CanMove(p, 3, 5), "UPBersP two-step is blocked if intermediate square is occupied");
    }

    [Test]
    public void UPBersP_TwoStepCapture_IsLegal()
    {
        var p = MakePiece("WhiteUPBersP", "White", 3, 3);
        // Intermediate empty, enemy at destination
        MakePiece("BlackPawn", "Black", 3, 5);
        Assert.IsTrue(CanMove(p, 3, 5), "UPBersP can capture at 2 squares straight if intermediate is clear");
    }

    [Test]
    public void UPBersP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteUPBersP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4), "UPBersP still cannot move diagonally");
    }

    // ══════════════════════════════════════════════════════════════
    // 22. ArcherP — forward (no capture); diagonal capture 1-2 tiles; no king snipe at 2
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void ArcherP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteArcherP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void ArcherP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteArcherP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4), "ArcherP cannot capture forward");
    }

    [Test]
    public void ArcherP_DiagonalCapture_One_IsLegal()
    {
        var p = MakePiece("WhiteArcherP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void ArcherP_DiagonalToEmpty_One_IsIllegal()
    {
        var p = MakePiece("WhiteArcherP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4), "ArcherP diagonal move requires an enemy on the target square");
    }

    [Test]
    public void ArcherP_DiagonalCapture_Two_IsLegal()
    {
        var p = MakePiece("WhiteArcherP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 5);
        Assert.IsTrue(CanMove(p, 5, 5), "ArcherP can snipe diagonally at 2 squares");
    }

    [Test]
    public void ArcherP_DiagonalTwo_King_IsIllegal()
    {
        var p = MakePiece("WhiteArcherP", "White", 3, 3);
        MakePiece("BlackKing", "Black", 5, 5);
        Assert.IsFalse(CanMove(p, 5, 5), "ArcherP cannot snipe a king at 2 diagonal squares");
    }

    [Test]
    public void ArcherP_DiagonalCapture_Three_IsIllegal()
    {
        var p = MakePiece("WhiteArcherP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 6, 6);
        Assert.IsFalse(CanMove(p, 6, 6), "Base ArcherP cannot snipe at 3 diagonal squares");
    }

    [Test]
    public void ArcherP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteArcherP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void ArcherP_Black_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("BlackArcherP", "Black", 3, 5);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 23. UPArcherP — forward 1 (2 if boosted); diagonal capture 1-2-3; no king snipe
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void UPArcherP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteUPArcherP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void UPArcherP_DiagonalCapture_One_IsLegal()
    {
        var p = MakePiece("WhiteUPArcherP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void UPArcherP_DiagonalCapture_Two_IsLegal()
    {
        var p = MakePiece("WhiteUPArcherP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 5);
        Assert.IsTrue(CanMove(p, 5, 5));
    }

    [Test]
    public void UPArcherP_DiagonalCapture_Three_IsLegal()
    {
        var p = MakePiece("WhiteUPArcherP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 6, 6);
        Assert.IsTrue(CanMove(p, 6, 6), "UPArcherP can snipe diagonally at 3 squares");
    }

    [Test]
    public void UPArcherP_DiagonalThree_King_IsIllegal()
    {
        var p = MakePiece("WhiteUPArcherP", "White", 3, 3);
        MakePiece("BlackKing", "Black", 6, 6);
        Assert.IsFalse(CanMove(p, 6, 6), "UPArcherP cannot snipe a king even at 3 squares");
    }

    [Test]
    public void UPArcherP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteUPArcherP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4), "UPArcherP diagonal move requires an enemy on the target");
    }

    // ══════════════════════════════════════════════════════════════
    // 24. ShieldWP — standard pawn: forward + diagonal capture only
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void ShieldWP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteShieldWP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void ShieldWP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteShieldWP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void ShieldWP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteShieldWP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void ShieldWP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteShieldWP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void ShieldWP_DiagonalFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteShieldWP", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void ShieldWP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteShieldWP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void ShieldWP_Black_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("BlackShieldWP", "Black", 3, 5);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 25. RoyalP — 1 step forward; 2 steps if friendly king is ahead;
    //              UPRoyalP gets 4 steps when king is ahead.
    //              Diagonal: capture only (1 step).
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void RoyalP_ForwardOne_IsLegal()
    {
        var p = MakePiece("WhiteRoyalP", "White", 3, 2);
        Assert.IsTrue(CanMove(p, 3, 3));
    }

    [Test]
    public void RoyalP_ForwardTwo_NoKingAhead_IsIllegal()
    {
        // No king in scene → maxStep stays 1
        var p = MakePiece("WhiteRoyalP", "White", 3, 2);
        Assert.IsFalse(CanMove(p, 3, 4), "RoyalP can only move 2 squares when its king is ahead");
    }

    [Test]
    public void RoyalP_ForwardTwo_KingAhead_IsLegal()
    {
        MakePiece("WhiteKing", "White", 3, 6); // king at higher rank than pawn
        var p = MakePiece("WhiteRoyalP", "White", 3, 2);
        Assert.IsTrue(CanMove(p, 3, 4), "RoyalP can advance 2 squares when its king is ahead");
    }

    [Test]
    public void RoyalP_ForwardTwo_KingBehind_IsIllegal()
    {
        MakePiece("WhiteKing", "White", 3, 0); // king BELOW the pawn → not ahead
        var p = MakePiece("WhiteRoyalP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 5), "RoyalP cannot move 2 squares when king is behind it");
    }

    [Test]
    public void RoyalP_ForwardTwo_PathBlocked_IsIllegal()
    {
        MakePiece("WhiteKing", "White", 3, 6);
        var p = MakePiece("WhiteRoyalP", "White", 3, 2);
        MakePiece("BlackPawn", "Black", 3, 3); // blocks the path
        Assert.IsFalse(CanMove(p, 3, 4), "RoyalP two-step is blocked if intermediate square is occupied");
    }

    [Test]
    public void RoyalP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteRoyalP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void RoyalP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteRoyalP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void RoyalP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteRoyalP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void UPRoyalP_ForwardFour_KingAhead_IsLegal()
    {
        MakePiece("WhiteKing", "White", 3, 7); // king well ahead
        var p = MakePiece("WhiteUPRoyalP", "White", 3, 1);
        Assert.IsTrue(CanMove(p, 3, 5), "UPRoyalP with king ahead can advance up to 4 squares");
    }

    [Test]
    public void UPRoyalP_ForwardFour_PathBlocked_IsIllegal()
    {
        MakePiece("WhiteKing", "White", 3, 7);
        var p = MakePiece("WhiteUPRoyalP", "White", 3, 1);
        MakePiece("BlackPawn", "Black", 3, 3); // blocks at step 2
        Assert.IsFalse(CanMove(p, 3, 5), "UPRoyalP cannot leap over blocking pieces");
    }

    // ══════════════════════════════════════════════════════════════
    // 26. OathP — pawn + captain-king boost + double-step + BulP/MahoB immunity
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void OathP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteOathP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void OathP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteOathP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void OathP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteOathP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void OathP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteOathP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void OathP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteOathP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void OathP_DoubleStep_FirstMove_IsLegal()
    {
        var p = MakePiece("WhiteOathP", "White", 3, 1);
        // moved = false by default
        Assert.IsTrue(CanMove(p, 3, 3));
    }

    [Test]
    public void OathP_DoubleStep_AfterMoved_IsIllegal()
    {
        var p = MakePiece("WhiteOathP", "White", 3, 2);
        SetMoved(PC(p), true);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void OathP_CannotCapture_BulP()
    {
        var p = MakePiece("WhiteOathP", "White", 3, 3);
        MakePiece("BulP", "Black", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void OathP_CannotCapture_MahoB()
    {
        var p = MakePiece("WhiteOathP", "White", 3, 3);
        MakePiece("MahoB", "Black", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 27. AssaP — pawn + captain-king boost + double-step + BulP/MahoB immunity
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void AssaP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteAssaP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void AssaP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteAssaP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void AssaP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteAssaP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void AssaP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteAssaP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void AssaP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteAssaP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void AssaP_DoubleStep_FirstMove_IsLegal()
    {
        var p = MakePiece("WhiteAssaP", "White", 3, 1);
        Assert.IsTrue(CanMove(p, 3, 3));
    }

    [Test]
    public void AssaP_DoubleStep_AfterMoved_IsIllegal()
    {
        var p = MakePiece("WhiteAssaP", "White", 3, 2);
        SetMoved(PC(p), true);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void AssaP_CannotCapture_BulP()
    {
        var p = MakePiece("WhiteAssaP", "White", 3, 3);
        MakePiece("BulP", "Black", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void AssaP_CannotCapture_MahoB()
    {
        var p = MakePiece("WhiteAssaP", "White", 3, 3);
        MakePiece("MahoB", "Black", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void AssaP_Black_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("BlackAssaP", "Black", 3, 5);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 28. ThiefP — pawn + captain-king boost + double-step + BulP/MahoB immunity
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void ThiefP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteThiefP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void ThiefP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteThiefP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void ThiefP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteThiefP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void ThiefP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteThiefP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void ThiefP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteThiefP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void ThiefP_DoubleStep_FirstMove_IsLegal()
    {
        var p = MakePiece("WhiteThiefP", "White", 3, 1);
        Assert.IsTrue(CanMove(p, 3, 3));
    }

    [Test]
    public void ThiefP_DoubleStep_AfterMoved_IsIllegal()
    {
        var p = MakePiece("WhiteThiefP", "White", 3, 2);
        SetMoved(PC(p), true);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void ThiefP_CannotCapture_BulP()
    {
        var p = MakePiece("WhiteThiefP", "White", 3, 3);
        MakePiece("BulP", "Black", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void ThiefP_CannotCapture_MahoB()
    {
        var p = MakePiece("WhiteThiefP", "White", 3, 3);
        MakePiece("MahoB", "Black", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 29. AmbushP — forward + backward diagonal capture
    //     UPAmbushP — adds backward straight capture
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void AmbushP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteAmbushP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void AmbushP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteAmbushP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void AmbushP_DiagonalCapture_Forward_IsLegal()
    {
        var p = MakePiece("WhiteAmbushP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void AmbushP_DiagonalToEmpty_Forward_IsIllegal()
    {
        var p = MakePiece("WhiteAmbushP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void AmbushP_BackwardDiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteAmbushP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 2);
        Assert.IsTrue(CanMove(p, 4, 2), "AmbushP can capture diagonally backward");
    }

    [Test]
    public void AmbushP_BackwardDiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteAmbushP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 2), "AmbushP backward diagonal requires an enemy target");
    }

    [Test]
    public void AmbushP_BackwardStraight_IsIllegal()
    {
        var p = MakePiece("WhiteAmbushP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 2);
        Assert.IsFalse(CanMove(p, 3, 2), "Base AmbushP cannot capture backward straight");
    }

    [Test]
    public void UPAmbushP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteUPAmbushP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void UPAmbushP_BackwardDiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteUPAmbushP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 2);
        Assert.IsTrue(CanMove(p, 4, 2));
    }

    [Test]
    public void UPAmbushP_BackwardStraightCapture_IsLegal()
    {
        var p = MakePiece("WhiteUPAmbushP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 2);
        Assert.IsTrue(CanMove(p, 3, 2), "UPAmbushP can capture backward straight");
    }

    [Test]
    public void UPAmbushP_BackwardStraightToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteUPAmbushP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2), "UPAmbushP backward straight requires an enemy target");
    }

    [Test]
    public void UPAmbushP_BackwardStraightFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteUPAmbushP", "White", 3, 3);
        MakePiece("WhitePawn", "White", 3, 2);
        Assert.IsFalse(CanMove(p, 3, 2), "UPAmbushP cannot capture friendly piece");
    }

    // ══════════════════════════════════════════════════════════════
    // 30. ScavP — pawn + two-square dash forward if team captured last turn
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void ScavP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteScavP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void ScavP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteScavP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void ScavP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteScavP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void ScavP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteScavP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void ScavP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteScavP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void ScavP_TwoStepDash_AfterCapture_IsLegal()
    {
        GameController.LastMoveCaptured = true;
        var p = MakePiece("WhiteScavP", "White", 3, 3);
        // Both intermediate (3,4) and destination (3,5) are empty
        Assert.IsTrue(CanMove(p, 3, 5), "ScavP can dash 2 squares forward when team captured last turn");
        GameController.LastMoveCaptured = false; // restore
    }

    [Test]
    public void ScavP_TwoStepDash_NoCaptureLastTurn_IsIllegal()
    {
        GameController.LastMoveCaptured = false;
        var p = MakePiece("WhiteScavP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 5), "ScavP cannot dash if no capture occurred last turn");
    }

    [Test]
    public void ScavP_TwoStepDash_MidBlocked_IsIllegal()
    {
        GameController.LastMoveCaptured = true;
        var p = MakePiece("WhiteScavP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4); // blocks intermediate square
        Assert.IsFalse(CanMove(p, 3, 5), "ScavP dash is blocked if intermediate square is occupied");
        GameController.LastMoveCaptured = false;
    }

    [Test]
    public void ScavP_TwoStepDash_DestBlocked_IsIllegal()
    {
        GameController.LastMoveCaptured = true;
        var p = MakePiece("WhiteScavP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 5); // destination occupied
        Assert.IsFalse(CanMove(p, 3, 5), "ScavP dash destination must be empty");
        GameController.LastMoveCaptured = false;
    }

    // ══════════════════════════════════════════════════════════════
    // 31. HdogP — pawn-like movement (also processed by standard Pawn/Hdog block)
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void HdogP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteHdogP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void HdogP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteHdogP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void HdogP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteHdogP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void HdogP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteHdogP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void HdogP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteHdogP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void HdogP_DiagonalFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteHdogP", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void HdogP_Black_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("BlackHdogP", "Black", 3, 5);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 32. AlphaP — pawn + alpha-range move (range = active HdogP count)
    //     Basic pawn behavior always applies. Alpha moves require hdogs.
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void AlphaP_ForwardEmpty_IsLegal()
    {
        var p = MakePiece("WhiteAlphaP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 4));
    }

    [Test]
    public void AlphaP_ForwardWithEnemy_IsIllegal()
    {
        var p = MakePiece("WhiteAlphaP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void AlphaP_DiagonalCapture_IsLegal()
    {
        var p = MakePiece("WhiteAlphaP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4));
    }

    [Test]
    public void AlphaP_DiagonalToEmpty_IsIllegal()
    {
        var p = MakePiece("WhiteAlphaP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void AlphaP_Backward_IsIllegal()
    {
        var p = MakePiece("WhiteAlphaP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 2));
    }

    [Test]
    public void AlphaP_DoubleStep_FirstMove_IsLegal()
    {
        var p = MakePiece("WhiteAlphaP", "White", 3, 1);
        Assert.IsTrue(CanMove(p, 3, 3));
    }

    [Test]
    public void AlphaP_DoubleStep_AfterMoved_IsIllegal()
    {
        var p = MakePiece("WhiteAlphaP", "White", 3, 2);
        SetMoved(PC(p), true);
        Assert.IsFalse(CanMove(p, 3, 4));
    }

    [Test]
    public void AlphaP_CannotCapture_BulP()
    {
        var p = MakePiece("WhiteAlphaP", "White", 3, 3);
        MakePiece("BulP", "Black", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    /// <summary>
    /// With no HdogP pieces on the board, GetActiveHdogCount returns 0 and range is 0.
    /// AlphaP should not be able to make any non-pawn alpha-range move.
    /// </summary>
    [Test]
    public void AlphaP_AlphaRangeMove_NoHdogs_IsIllegal()
    {
        var p = MakePiece("WhiteAlphaP", "White", 3, 3);
        // Horizontal move — valid alpha-range direction but no hdogs → range 0
        Assert.IsFalse(CanMove(p, 4, 3), "AlphaP cannot make alpha-range moves with 0 hdogs");
        // Backward diagonal — also blocked
        Assert.IsFalse(CanMove(p, 2, 2), "AlphaP cannot move backward with 0 hdogs");
    }

    // ══════════════════════════════════════════════════════════════
    // 33. EscK (EscortK) — standard L-shape + escort teleport to any
    //     square adjacent to the last moved White piece (non-capture only).
    //     EscKUP: escort can also CAPTURE on that adjacent square.
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void EscK_LShape_IsLegal()
    {
        var p = MakePiece("WhiteEscK", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4)); // +2,+1
        Assert.IsTrue(CanMove(p, 4, 5)); // +1,+2
    }

    [Test]
    public void EscK_LShape_AllEight_IsLegal()
    {
        var p = MakePiece("WhiteEscK", "White", 3, 3);
        int[,] offsets = { {2,1},{2,-1},{-2,1},{-2,-1},{1,2},{1,-2},{-1,2},{-1,-2} };
        for (int i = 0; i < 8; i++)
            Assert.IsTrue(CanMove(p, 3 + offsets[i,0], 3 + offsets[i,1]),
                $"EscK L-shape offset ({offsets[i,0]},{offsets[i,1]}) should be legal");
    }

    [Test]
    public void EscK_LShape_ToEnemy_IsLegal()
    {
        var p = MakePiece("WhiteEscK", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 4);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void EscK_LShape_ToFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteEscK", "White", 3, 3);
        MakePiece("WhitePawn", "White", 5, 4);
        Assert.IsFalse(CanMove(p, 5, 4));
    }

    [Test]
    public void EscK_NonL_NonEscort_IsIllegal()
    {
        var p = MakePiece("WhiteEscK", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 6)); // straight vertical
        Assert.IsFalse(CanMove(p, 6, 3)); // straight horizontal
        Assert.IsFalse(CanMove(p, 5, 5)); // diagonal
    }

    [Test]
    public void EscK_EscortMove_AdjacentToLastMovedPiece_Empty_IsLegal()
    {
        // Last moved piece at (5,5); escort target is (4,4) — adjacent and empty
        var anchor = MakePiece("WhitePawn", "White", 5, 5);
        _gc.LastWhiteMovedPiece = PC(anchor);
        var p = MakePiece("WhiteEscK", "White", 0, 0);
        Assert.IsTrue(CanMove(p, 4, 4),
            "EscK can teleport to any empty square adjacent to the last moved white piece");
    }

    [Test]
    public void EscK_EscortMove_AdjacentToLastMovedPiece_ToEnemy_IsIllegal()
    {
        // EscK escort is non-capture: even with an enemy on the adjacent square, illegal
        var anchor = MakePiece("WhitePawn", "White", 5, 5);
        _gc.LastWhiteMovedPiece = PC(anchor);
        var p  = MakePiece("WhiteEscK", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 4, 4); // enemy on adjacent square
        Assert.IsFalse(CanMove(p, 4, 4),
            "Base EscK escort move is non-capture: cannot land on an enemy");
    }

    [Test]
    public void EscK_EscortMove_NotAdjacent_IsIllegal()
    {
        var anchor = MakePiece("WhitePawn", "White", 5, 5);
        _gc.LastWhiteMovedPiece = PC(anchor);
        var p = MakePiece("WhiteEscK", "White", 0, 0);
        // (3,3) is not adjacent to (5,5) — distance 2 away
        Assert.IsFalse(CanMove(p, 3, 3));
    }

    [Test]
    public void EscKUP_EscortMove_ToEnemy_IsLegal()
    {
        // UPEscK can CAPTURE on the escort square
        var anchor = MakePiece("WhitePawn", "White", 5, 5);
        _gc.LastWhiteMovedPiece = PC(anchor);
        var p = MakePiece("WhiteEscKUP", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(p, 4, 4),
            "EscKUP escort move CAN capture an enemy on the adjacent square");
    }

    [Test]
    public void EscKUP_EscortMove_ToFriendly_IsIllegal()
    {
        var anchor = MakePiece("WhitePawn", "White", 5, 5);
        _gc.LastWhiteMovedPiece = PC(anchor);
        var p = MakePiece("WhiteEscKUP", "White", 0, 0);
        MakePiece("WhiteRook", "White", 4, 4);
        Assert.IsFalse(CanMove(p, 4, 4));
    }

    [Test]
    public void EscKUP_LShape_IsLegal()
    {
        var p = MakePiece("WhiteEscKUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    // ══════════════════════════════════════════════════════════════
    // 34. CavalryK — standard 2×1 L-shape; captures pawns on path (MovePiece only).
    //     CavalryKUP — adds 3×1 extended L; also inherits 2×1 from CavalryK block.
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void CavalryK_LShape_IsLegal()
    {
        var p = MakePiece("WhiteCavalryK", "White", 3, 3);
        int[,] offsets = { {2,1},{2,-1},{-2,1},{-2,-1},{1,2},{1,-2},{-1,2},{-1,-2} };
        for (int i = 0; i < 8; i++)
            Assert.IsTrue(CanMove(p, 3 + offsets[i,0], 3 + offsets[i,1]),
                $"CavalryK L-shape offset ({offsets[i,0]},{offsets[i,1]}) should be legal");
    }

    [Test]
    public void CavalryK_NonL_IsIllegal()
    {
        var p = MakePiece("WhiteCavalryK", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 6)); // straight 3
        Assert.IsFalse(CanMove(p, 5, 5)); // diagonal
        Assert.IsFalse(CanMove(p, 6, 4)); // 3×1
    }

    [Test]
    public void CavalryK_ToFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteCavalryK", "White", 3, 3);
        MakePiece("WhitePawn", "White", 5, 4);
        Assert.IsFalse(CanMove(p, 5, 4));
    }

    [Test]
    public void CavalryK_ToEnemy_IsLegal()
    {
        var p = MakePiece("WhiteCavalryK", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 4);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void CavalryKUP_ThreeOne_IsLegal()
    {
        var p = MakePiece("WhiteCavalryKUP", "White", 3, 3);
        // 3×1 pattern: dx=3,dy=1 or dx=1,dy=3
        Assert.IsTrue(CanMove(p, 6, 4), "CavalryKUP can jump +3 file +1 rank");
        Assert.IsTrue(CanMove(p, 4, 6), "CavalryKUP can jump +1 file +3 rank");
        Assert.IsTrue(CanMove(p, 0, 4), "CavalryKUP can jump -3 file +1 rank");
        Assert.IsTrue(CanMove(p, 4, 0), "CavalryKUP can jump +1 file -3 rank");
    }

    [Test]
    public void CavalryKUP_TwoOne_IsLegal()
    {
        // CavalryKUP inherits standard L-shape from the CavalryK block
        var p = MakePiece("WhiteCavalryKUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4), "CavalryKUP still supports standard 2×1 L");
    }

    [Test]
    public void CavalryKUP_NonPattern_IsIllegal()
    {
        var p = MakePiece("WhiteCavalryKUP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 6));  // straight vertical
        Assert.IsFalse(CanMove(p, 5, 5));  // diagonal
        Assert.IsFalse(CanMove(p, 6, 6));  // 3-diagonal
    }

    // ══════════════════════════════════════════════════════════════
    // 35. KEmmisK (EmmisK) — L-shape + 3 "below-king" squares (White only, empty).
    //     KEmmisKUP — L-shape + any empty square adjacent to friendly king (both colors).
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void KEmmisK_LShape_IsLegal()
    {
        var p = MakePiece("WhiteKEmmisK", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4));
        Assert.IsTrue(CanMove(p, 4, 5));
    }

    [Test]
    public void KEmmisK_NonL_IsIllegal()
    {
        var p = MakePiece("WhiteKEmmisK", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 6)); // straight
        Assert.IsFalse(CanMove(p, 5, 5)); // diagonal
    }

    [Test]
    public void KEmmisK_BelowKing_Empty_IsLegal()
    {
        // White KEmmisK can teleport to empty squares in the 3-square row directly below the friendly king
        MakePiece("WhiteKing", "White", 4, 5); // king at file 4, rank 5
        var p = MakePiece("WhiteKEmmisK", "White", 0, 0);
        // "Below king" = rank 4 (kingRank-1), files 3..5
        Assert.IsTrue(CanMove(p, 3, 4), "KEmmisK can move to (kingFile-1, kingRank-1)");
        Assert.IsTrue(CanMove(p, 4, 4), "KEmmisK can move to (kingFile, kingRank-1)");
        Assert.IsTrue(CanMove(p, 5, 4), "KEmmisK can move to (kingFile+1, kingRank-1)");
    }

    [Test]
    public void KEmmisK_BelowKing_WithEnemy_IsIllegal()
    {
        MakePiece("WhiteKing", "White", 4, 5);
        var p = MakePiece("WhiteKEmmisK", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 4, 4); // enemy on below-king square
        Assert.IsFalse(CanMove(p, 4, 4), "KEmmisK below-king teleport requires an empty square");
    }

    [Test]
    public void KEmmisK_BelowKing_BlackPiece_IsIllegal()
    {
        // The below-king mechanic is White-only; a Black KEmmisK has no special teleport
        MakePiece("BlackKing", "Black", 4, 2); // Black king (rank decreases for Black)
        var p = MakePiece("BlackKEmmisK", "Black", 7, 7);
        // For Black, the special rule requires tag=="White" → will not fire
        Assert.IsFalse(CanMove(p, 3, 3),
            "KEmmisK below-king teleport is White-only and should not fire for Black");
    }

    [Test]
    public void KEmmisKUP_LShape_IsLegal()
    {
        var p = MakePiece("WhiteKEmmisKUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void KEmmisKUP_AdjacentToKing_Empty_IsLegal()
    {
        MakePiece("WhiteKing", "White", 4, 4);
        var p = MakePiece("WhiteKEmmisKUP", "White", 0, 0);
        // Any of the 8 squares adjacent to the king — must be empty
        Assert.IsTrue(CanMove(p, 3, 3), "KEmmisKUP can teleport to any empty adjacent-king square");
        Assert.IsTrue(CanMove(p, 5, 5));
        Assert.IsTrue(CanMove(p, 3, 5));
    }

    [Test]
    public void KEmmisKUP_AdjacentToKing_WithEnemy_IsIllegal()
    {
        MakePiece("WhiteKing", "White", 4, 4);
        var p = MakePiece("WhiteKEmmisKUP", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 3, 3); // enemy on king-adjacent square
        Assert.IsFalse(CanMove(p, 3, 3),
            "KEmmisKUP king-adjacent move is non-capture only");
    }

    [Test]
    public void KEmmisKUP_AdjacentToKing_NoKingPresent_IsIllegal()
    {
        var p = MakePiece("WhiteKEmmisKUP", "White", 0, 0);
        // No king in the scene → GetKingTransform returns null → special move unavailable
        Assert.IsFalse(CanMove(p, 3, 3));
    }

    // ══════════════════════════════════════════════════════════════
    // 36. KGuardK — standard 2×1 L + extended 3×2 L.
    //     Cannot capture enemy King with the 3×2 move.
    //     KGuardKUP — adds 3×1 and 2×2 "between" patterns;
    //     no non-standard move may capture any enemy King.
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void KGuardK_LShape_IsLegal()
    {
        var p = MakePiece("WhiteKGuardK", "White", 3, 3);
        int[,] offsets = { {2,1},{2,-1},{-2,1},{-2,-1},{1,2},{1,-2},{-1,2},{-1,-2} };
        for (int i = 0; i < 8; i++)
            Assert.IsTrue(CanMove(p, 3 + offsets[i,0], 3 + offsets[i,1]),
                $"KGuardK standard L offset ({offsets[i,0]},{offsets[i,1]}) should be legal");
    }

    [Test]
    public void KGuardK_ExtendedL_IsLegal()
    {
        var p = MakePiece("WhiteKGuardK", "White", 3, 3);
        // 3×2 pattern
        Assert.IsTrue(CanMove(p, 6, 5), "+3,+2");
        Assert.IsTrue(CanMove(p, 6, 1), "+3,-2");
        Assert.IsTrue(CanMove(p, 0, 5), "-3,+2");
        Assert.IsTrue(CanMove(p, 5, 6), "+2,+3");
    }

    [Test]
    public void KGuardK_ExtendedL_ToEnemyKing_IsIllegal()
    {
        var p = MakePiece("WhiteKGuardK", "White", 3, 3);
        MakePiece("BlackKing", "Black", 6, 5); // 3×2 away
        Assert.IsFalse(CanMove(p, 6, 5),
            "KGuardK cannot capture enemy King with the 3×2 extended move");
    }

    [Test]
    public void KGuardK_LShape_ToEnemyKing_IsLegal()
    {
        // Standard 2×1 L CAN capture the enemy king
        var p = MakePiece("WhiteKGuardK", "White", 3, 3);
        MakePiece("BlackKing", "Black", 5, 4); // 2×1 away
        Assert.IsTrue(CanMove(p, 5, 4),
            "KGuardK CAN capture enemy King with the standard 2×1 L");
    }

    [Test]
    public void KGuardK_NonPattern_IsIllegal()
    {
        var p = MakePiece("WhiteKGuardK", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 6));  // straight
        Assert.IsFalse(CanMove(p, 5, 5));  // diagonal
        Assert.IsFalse(CanMove(p, 6, 4));  // 3×1 — not allowed in base KGuardK
    }

    [Test]
    public void KGuardK_ToFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteKGuardK", "White", 3, 3);
        MakePiece("WhitePawn", "White", 5, 4);
        Assert.IsFalse(CanMove(p, 5, 4));
    }

    [Test]
    public void KGuardKUP_LShape_IsLegal()
    {
        var p = MakePiece("WhiteKGuardKUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void KGuardKUP_ExtendedL_IsLegal()
    {
        var p = MakePiece("WhiteKGuardKUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 6, 5), "KGuardKUP 3×2");
    }

    /// <summary>
    /// Regression: the KGuardKUP block defines "between" patterns (3×1, 1×3) and sets
    /// isValid=true for them, but does NOT return early. The KGuardK block (line 1488)
    /// always runs immediately after because "KGuardKUP".Contains("KGuardK") is true.
    /// For any move that is neither normalL (2×1) nor extendedL (3×2), KGuardK hits its
    /// early-return guard and overrides back to false. The "between" code is dead.
    /// Fix: add an early return in the KGuardKUP block, or guard KGuardK with !name.Contains("UP").
    /// </summary>
    [Test]
    public void KGuardKUP_BetweenPattern_3x1_IsIllegal_DeadCode()
    {
        var p = MakePiece("WhiteKGuardKUP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 6, 4),
            "REGRESSION: KGuardKUP 3×1 is dead — KGuardK fallthrough overrides isValid and returns false.");
        Assert.IsFalse(CanMove(p, 4, 6),
            "REGRESSION: KGuardKUP 1×3 is dead for the same reason.");
    }

    /// <summary>
    /// Regression: same dead-code issue for the 2×2 "between" pattern.
    /// </summary>
    [Test]
    public void KGuardKUP_BetweenPattern_2x2_IsIllegal_DeadCode()
    {
        var p = MakePiece("WhiteKGuardKUP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 5, 5),
            "REGRESSION: KGuardKUP 2×2 is dead — overridden by KGuardK fallthrough.");
        Assert.IsFalse(CanMove(p, 1, 1),
            "REGRESSION: KGuardKUP 2×2 backward is dead for the same reason.");
    }

    [Test]
    public void KGuardKUP_NonStandardToEnemyKing_IsIllegal()
    {
        var p = MakePiece("WhiteKGuardKUP", "White", 3, 3);
        // Any non-standard-L move to enemy king is blocked
        MakePiece("BlackKing", "Black", 6, 5); // 3×2
        Assert.IsFalse(CanMove(p, 6, 5), "KGuardKUP 3×2 cannot capture enemy King");
        Object.DestroyImmediate(_blackPiecesGO.transform.Find("BlackKing").gameObject);

        MakePiece("BlackKing2", "Black", 6, 4); // 3×1
        Assert.IsFalse(CanMove(p, 6, 4), "KGuardKUP 3×1 cannot capture enemy King");
        Object.DestroyImmediate(_blackPiecesGO.transform.Find("BlackKing2").gameObject);

        MakePiece("BlackKing3", "Black", 5, 5); // 2×2
        Assert.IsFalse(CanMove(p, 5, 5), "KGuardKUP 2×2 cannot capture enemy King");
    }

    [Test]
    public void KGuardKUP_LShape_ToEnemyKing_IsLegal()
    {
        var p = MakePiece("WhiteKGuardKUP", "White", 3, 3);
        MakePiece("BlackKing", "Black", 5, 4);
        Assert.IsTrue(CanMove(p, 5, 4),
            "KGuardKUP standard 2×1 L may still capture enemy King");
    }

    // ══════════════════════════════════════════════════════════════
    // 37. WardK (WardKnight) — pure standard 2×1 knight.
    //     Shield application is a MovePiece side-effect, not movement.
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void WardKnight_LShape_IsLegal()
    {
        var p = MakePiece("WhiteWardKnight", "White", 3, 3);
        int[,] offsets = { {2,1},{2,-1},{-2,1},{-2,-1},{1,2},{1,-2},{-1,2},{-1,-2} };
        for (int i = 0; i < 8; i++)
            Assert.IsTrue(CanMove(p, 3 + offsets[i,0], 3 + offsets[i,1]),
                $"WardKnight L offset ({offsets[i,0]},{offsets[i,1]}) should be legal");
    }

    [Test]
    public void WardKnight_NonL_IsIllegal()
    {
        var p = MakePiece("WhiteWardKnight", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 6)); // straight
        Assert.IsFalse(CanMove(p, 5, 5)); // diagonal
        Assert.IsFalse(CanMove(p, 6, 4)); // 3×1
    }

    [Test]
    public void WardKnight_ToEnemy_IsLegal()
    {
        var p = MakePiece("WhiteWardKnight", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 4);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void WardKnight_ToFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteWardKnight", "White", 3, 3);
        MakePiece("WhitePawn", "White", 5, 4);
        Assert.IsFalse(CanMove(p, 5, 4));
    }

    [Test]
    public void WardKnightUP_LShape_IsLegal()
    {
        var p = MakePiece("WhiteWardKnightUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4));
        Assert.IsTrue(CanMove(p, 4, 5));
    }

    // ══════════════════════════════════════════════════════════════
    // 38. PilK (PillagersK) — plain standard knight (coin reward on 8th
    //     rank is a MovePiece side-effect, not movement-validation).
    //     PilKUP: identical movement pattern.
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void PilK_LShape_IsLegal()
    {
        var p = MakePiece("WhitePilK", "White", 3, 3);
        int[,] offsets = { {2,1},{2,-1},{-2,1},{-2,-1},{1,2},{1,-2},{-1,2},{-1,-2} };
        for (int i = 0; i < 8; i++)
            Assert.IsTrue(CanMove(p, 3 + offsets[i,0], 3 + offsets[i,1]),
                $"PilK L offset ({offsets[i,0]},{offsets[i,1]}) should be legal");
    }

    [Test]
    public void PilK_NonL_IsIllegal()
    {
        var p = MakePiece("WhitePilK", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 6));
        Assert.IsFalse(CanMove(p, 5, 5));
    }

    [Test]
    public void PilK_ToEnemy_IsLegal()
    {
        var p = MakePiece("WhitePilK", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 4);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void PilK_ToFriendly_IsIllegal()
    {
        var p = MakePiece("WhitePilK", "White", 3, 3);
        MakePiece("WhitePawn", "White", 5, 4);
        Assert.IsFalse(CanMove(p, 5, 4));
    }

    [Test]
    public void PilKUP_LShape_IsLegal()
    {
        var p = MakePiece("WhitePilKUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4));
        Assert.IsTrue(CanMove(p, 4, 5));
    }

    [Test]
    public void PilKUP_NonL_IsIllegal()
    {
        var p = MakePiece("WhitePilKUP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 5, 5));
    }

    // ══════════════════════════════════════════════════════════════
    // 39. WHorsenK (WhorseNK) — moves like a Rook AND like a Knight.
    //     WHorsenKUP: same movement; additionally captures pawns on
    //     the cavalry path (MovePiece side-effect only).
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void WHorsenK_LShape_IsLegal()
    {
        var p = MakePiece("WhiteWHorsenK", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4)); // 2×1
        Assert.IsTrue(CanMove(p, 4, 5)); // 1×2
    }

    [Test]
    public void WHorsenK_StraightHorizontal_IsLegal()
    {
        var p = MakePiece("WhiteWHorsenK", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 7, 3));
        Assert.IsTrue(CanMove(p, 0, 3));
    }

    [Test]
    public void WHorsenK_StraightVertical_IsLegal()
    {
        var p = MakePiece("WhiteWHorsenK", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 3, 7));
        Assert.IsTrue(CanMove(p, 3, 0));
    }

    [Test]
    public void WHorsenK_Diagonal_IsIllegal()
    {
        var p = MakePiece("WhiteWHorsenK", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 5, 5)); // pure diagonal
        Assert.IsFalse(CanMove(p, 0, 0));
    }

    [Test]
    public void WHorsenK_StraightBlocked_IsIllegal()
    {
        var p = MakePiece("WhiteWHorsenK", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 3); // blocks horizontal path
        Assert.IsFalse(CanMove(p, 7, 3), "WHorsenK cannot slide through a blocking piece");
    }

    [Test]
    public void WHorsenK_StraightCapturesEnemy_IsLegal()
    {
        var p = MakePiece("WhiteWHorsenK", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 7, 3);
        Assert.IsTrue(CanMove(p, 7, 3));
    }

    [Test]
    public void WHorsenK_JumpsOverPieces_LShape_IsLegal()
    {
        var p = MakePiece("WhiteWHorsenK", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 3); // piece in path — knight jumps over
        MakePiece("WhitePawn2", "White", 3, 4);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void WHorsenKUP_LShape_IsLegal()
    {
        var p = MakePiece("WhiteWHorsenKUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void WHorsenKUP_StraightHorizontal_IsLegal()
    {
        var p = MakePiece("WhiteWHorsenKUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 7, 3));
    }

    // ══════════════════════════════════════════════════════════════
    // 40. ShocK — standard L-shape; on capture, bounces back to origin
    //     (MovePiece side-effect). ValidateMovement: same as a normal knight.
    //     ShocKUP: additionally captures pawns along the cavalry path on capture.
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void ShocK_LShape_ToEmpty_IsLegal()
    {
        var p = MakePiece("WhiteShocK", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4));
        Assert.IsTrue(CanMove(p, 4, 5));
    }

    [Test]
    public void ShocK_LShape_AllEight_IsLegal()
    {
        var p = MakePiece("WhiteShocK", "White", 3, 3);
        int[,] offsets = { {2,1},{2,-1},{-2,1},{-2,-1},{1,2},{1,-2},{-1,2},{-1,-2} };
        for (int i = 0; i < 8; i++)
            Assert.IsTrue(CanMove(p, 3 + offsets[i,0], 3 + offsets[i,1]),
                $"ShocK L offset ({offsets[i,0]},{offsets[i,1]}) should be legal");
    }

    [Test]
    public void ShocK_LShape_ToEnemy_IsLegal()
    {
        var p = MakePiece("WhiteShocK", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 4);
        Assert.IsTrue(CanMove(p, 5, 4),
            "ShocK can validate a capture move (it bounces back only in MovePiece)");
    }

    [Test]
    public void ShocK_LShape_ToFriendly_IsIllegal()
    {
        var p = MakePiece("WhiteShocK", "White", 3, 3);
        MakePiece("WhitePawn", "White", 5, 4);
        Assert.IsFalse(CanMove(p, 5, 4));
    }

    [Test]
    public void ShocK_NonL_IsIllegal()
    {
        var p = MakePiece("WhiteShocK", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 3, 6)); // straight
        Assert.IsFalse(CanMove(p, 5, 5)); // diagonal
        Assert.IsFalse(CanMove(p, 6, 4)); // 3×1
    }

    [Test]
    public void ShocKUP_LShape_ToEmpty_IsLegal()
    {
        var p = MakePiece("WhiteShocKUP", "White", 3, 3);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void ShocKUP_LShape_ToEnemy_IsLegal()
    {
        var p = MakePiece("WhiteShocKUP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 4);
        Assert.IsTrue(CanMove(p, 5, 4));
    }

    [Test]
    public void ShocKUP_NonL_IsIllegal()
    {
        var p = MakePiece("WhiteShocKUP", "White", 3, 3);
        Assert.IsFalse(CanMove(p, 5, 5));
        Assert.IsFalse(CanMove(p, 3, 6));
    }

    // ══════════════════════════════════════════════════════════════
    // 42. Capture-immunity edge cases for custom knights
    //     Pieces whose name ends with 'K' are treated as knights by the
    //     global immunity check (line 623) and cannot capture MahoBUP/UPBulP.
    //     UP variants (name ends with 'P') are NOT caught by that check.
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void PilK_CannotCapture_MahoBUP()
    {
        var p = MakePiece("WhitePilK", "White", 3, 3);
        MakePiece("MahoBUP", "Black", 5, 4);
        Assert.IsFalse(CanMove(p, 5, 4),
            "PilK (ends with K) is treated as a knight and cannot capture MahoBUP");
    }

    [Test]
    public void ShocK_CannotCapture_MahoBUP()
    {
        var p = MakePiece("WhiteShocK", "White", 3, 3);
        MakePiece("MahoBUP", "Black", 5, 4);
        Assert.IsFalse(CanMove(p, 5, 4));
    }

    [Test]
    public void KGuardK_CannotCapture_UPBulP()
    {
        var p = MakePiece("WhiteKGuardK", "White", 3, 3);
        MakePiece("UPBulP", "Black", 5, 4);
        Assert.IsFalse(CanMove(p, 5, 4),
            "KGuardK is treated as a knight and cannot capture UPBulP");
    }

    /// <summary>
    /// Regression: UP-variant custom knights (name ends with 'P', not 'K')
    /// are NOT classified as knights by the global capture immunity check.
    /// They CAN capture MahoBUP/UPBulP via an L-shape move.
    /// This test documents the actual current behavior.
    /// </summary>
    [Test]
    public void PilKUP_CAN_Capture_MahoBUP_CurrentBehavior()
    {
        var p = MakePiece("WhitePilKUP", "White", 3, 3);
        MakePiece("MahoBUP", "Black", 5, 4);
        Assert.IsTrue(CanMove(p, 5, 4),
            "REGRESSION: PilKUP ends with 'P', so the global knight-immunity check " +
            "does not treat it as a knight — it CAN currently capture MahoBUP. " +
            "If this is unintended, update the attackerIsKnight check to include 'KUP'.");
    }

    // ══════════════════════════════════════════════════════════════
    // 43. MahoB — custom bishop (diagonal identical to standard bishop)
    //     MahoB has its own diagonal block (line 1155) separate from
    //     the Bishop/Queen block. No extra capture restrictions inside
    //     its own block, but it ends with 'B' so the global capture
    //     immunity treats it as a bishop-attacker: cannot capture
    //     MahoBUP or UPBulP.
    //     MahoBUP shares the same movement block (Contains("MahoB")).
    //     MahoBUP ends with 'P' so it is NOT a bishop-attacker and
    //     CAN capture MahoBUP/UPBulP.
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void MahoB_Diagonal_ClearPath_IsLegal()
    {
        var b = MakePiece("WhiteMahoB", "White", 3, 3);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    [Test]
    public void MahoB_Diagonal_Blocked_IsIllegal()
    {
        var b = MakePiece("WhiteMahoB", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 4); // friendly on path
        Assert.IsFalse(CanMove(b, 5, 5));
    }

    [Test]
    public void MahoB_Diagonal_CaptureEnemy_IsLegal()
    {
        var b = MakePiece("WhiteMahoB", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 5);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    [Test]
    public void MahoB_Diagonal_FriendlyAtDestination_IsIllegal()
    {
        var b = MakePiece("WhiteMahoB", "White", 3, 3);
        MakePiece("WhitePawn", "White", 5, 5);
        Assert.IsFalse(CanMove(b, 5, 5));
    }

    [Test]
    public void MahoB_Straight_IsIllegal()
    {
        var b = MakePiece("WhiteMahoB", "White", 3, 3);
        Assert.IsFalse(CanMove(b, 3, 5)); // vertical
        Assert.IsFalse(CanMove(b, 5, 3)); // horizontal
    }

    [Test]
    public void MahoB_CannotCapture_MahoBUP()
    {
        // MahoB ends with 'B' → classified as bishop-attacker → cannot capture MahoBUP
        var b = MakePiece("WhiteMahoB", "White", 3, 3);
        MakePiece("MahoBUP", "Black", 5, 5);
        Assert.IsFalse(CanMove(b, 5, 5));
    }

    [Test]
    public void MahoB_CannotCapture_UPBulP()
    {
        // MahoB ends with 'B' → bishop-attacker → cannot capture UPBulP
        var b = MakePiece("WhiteMahoB", "White", 3, 3);
        MakePiece("UPBulP", "Black", 5, 5);
        Assert.IsFalse(CanMove(b, 5, 5),
            "MahoB ends with 'B' so the global bishop-attacker immunity blocks capture of UPBulP");
    }

    [Test]
    public void MahoBUP_Diagonal_ClearPath_IsLegal()
    {
        // MahoBUP.Contains("MahoB") = true → same movement block as MahoB
        var b = MakePiece("WhiteMahoBUP", "White", 3, 3);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    [Test]
    public void MahoBUP_Diagonal_CaptureEnemy_IsLegal()
    {
        var b = MakePiece("WhiteMahoBUP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 5);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    // ══════════════════════════════════════════════════════════════
    // 44. SurB additions — capture & immunity edge cases
    //     (section 14 covers diagonal/through-friendly/blocked/straight)
    //     SurBUP passes through EVERYTHING to reach an empty square,
    //     but enemies still block the path when the destination holds
    //     an enemy (i.e. when capturing). Neither variant can capture
    //     BulP or MahoB (internal check at line 1236-1237).
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void SurB_CaptureEnemy_IsLegal()
    {
        var b = MakePiece("WhiteSurB", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 3, 3);
        Assert.IsTrue(CanMove(b, 3, 3));
    }

    [Test]
    public void SurB_CannotCapture_BulP()
    {
        var b = MakePiece("WhiteSurB", "White", 0, 0);
        MakePiece("BlackBulP", "Black", 3, 3);
        Assert.IsFalse(CanMove(b, 3, 3),
            "SurB internal check prevents capturing BulP");
    }

    [Test]
    public void SurB_CannotCapture_MahoB()
    {
        var b = MakePiece("WhiteSurB", "White", 0, 0);
        MakePiece("BlackMahoB", "Black", 3, 3);
        Assert.IsFalse(CanMove(b, 3, 3),
            "SurB internal check prevents capturing MahoB");
    }

    [Test]
    public void SurBUP_ToEmpty_ThroughEnemy_IsLegal()
    {
        var b = MakePiece("WhiteSurBUP", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 2, 2); // enemy on path; destination (4,4) is empty
        Assert.IsTrue(CanMove(b, 4, 4),
            "SurBUP passes through enemies when landing on an empty square");
    }

    [Test]
    public void SurBUP_ToEmpty_ThroughFriendly_IsLegal()
    {
        var b = MakePiece("WhiteSurBUP", "White", 0, 0);
        MakePiece("WhitePawn", "White", 2, 2); // friendly on path; destination (4,4) is empty
        Assert.IsTrue(CanMove(b, 4, 4),
            "SurBUP passes through friendlies when landing on an empty square");
    }

    [Test]
    public void SurBUP_CaptureEnemy_IsLegal()
    {
        var b = MakePiece("WhiteSurBUP", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 3, 3);
        Assert.IsTrue(CanMove(b, 3, 3));
    }

    [Test]
    public void SurBUP_Capture_BlockedByIntermediateEnemy_IsIllegal()
    {
        var b = MakePiece("WhiteSurBUP", "White", 0, 0);
        MakePiece("BlackPawn", "Black", 2, 2); // blocker on path
        MakePiece("BlackRook", "Black", 3, 3); // capture target
        Assert.IsFalse(CanMove(b, 3, 3),
            "SurBUP is blocked by intermediate enemies when the destination is also an enemy");
    }

    [Test]
    public void SurBUP_CannotCapture_BulP()
    {
        var b = MakePiece("WhiteSurBUP", "White", 0, 0);
        MakePiece("BlackBulP", "Black", 3, 3);
        Assert.IsFalse(CanMove(b, 3, 3));
    }

    [Test]
    public void SurBUP_CannotCapture_MahoB()
    {
        var b = MakePiece("WhiteSurBUP", "White", 0, 0);
        MakePiece("BlackMahoB", "Black", 3, 3);
        Assert.IsFalse(CanMove(b, 3, 3));
    }

    // ══════════════════════════════════════════════════════════════
    // 45. HopB / HopBUP — bishop diagonal + non-capture orthogonal step
    //     White-only piece: Black HopB returns false immediately.
    //     Orthogonal step fires only when the destination is empty
    //     (encounteredEnemy == null at line 1268).
    //     HopB: one step south (backward for White, dy = -1, dx = 0).
    //     HopBUP: one step in any orthogonal direction (|dx|+|dy| == 1).
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void HopB_Diagonal_ClearPath_IsLegal()
    {
        var b = MakePiece("WhiteHopB", "White", 3, 3);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    [Test]
    public void HopB_Diagonal_Blocked_IsIllegal()
    {
        var b = MakePiece("WhiteHopB", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 4);
        Assert.IsFalse(CanMove(b, 5, 5));
    }

    [Test]
    public void HopB_Diagonal_CaptureEnemy_IsLegal()
    {
        var b = MakePiece("WhiteHopB", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 5);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    [Test]
    public void HopB_Straight_IsIllegal()
    {
        var b = MakePiece("WhiteHopB", "White", 3, 3);
        Assert.IsFalse(CanMove(b, 3, 6)); // vertical (not hop, not diagonal)
        Assert.IsFalse(CanMove(b, 6, 3)); // horizontal
    }

    [Test]
    public void HopB_BackwardStep_ToEmpty_IsLegal()
    {
        // dx=0, dy=-1 → one step south; destination empty → hop fires
        var b = MakePiece("WhiteHopB", "White", 3, 3);
        Assert.IsTrue(CanMove(b, 3, 2),
            "HopB can hop one step backward (south for White) to an empty square");
    }

    [Test]
    public void HopB_BackwardStep_ToEnemy_IsIllegal()
    {
        // Hop requires encounteredEnemy == null (empty destination).
        // Enemy present → encounteredEnemy != null → hop block skipped.
        // (dx=0,dy=-1) fails the diagonal check → return false.
        var b = MakePiece("WhiteHopB", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 2);
        Assert.IsFalse(CanMove(b, 3, 2),
            "HopB backward step is non-capture only; enemy at destination prevents the hop");
    }

    [Test]
    public void HopB_Black_IsIllegal()
    {
        // HopB returns false immediately for non-White pieces
        var b = MakePiece("BlackHopB", "Black", 3, 3);
        Assert.IsFalse(CanMove(b, 5, 5),
            "HopB is White-only; a Black HopB cannot make any move");
    }

    [Test]
    public void HopBUP_Diagonal_ClearPath_IsLegal()
    {
        var b = MakePiece("WhiteHopBUP", "White", 3, 3);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    [Test]
    public void HopBUP_AnyOrthogonalStep_ToEmpty_IsLegal()
    {
        // HopBUP: any 1-step orthogonal to empty square is legal
        var b = MakePiece("WhiteHopBUP", "White", 3, 3);
        Assert.IsTrue(CanMove(b, 3, 4), "forward");
        Assert.IsTrue(CanMove(b, 3, 2), "backward");
        Assert.IsTrue(CanMove(b, 4, 3), "right");
        Assert.IsTrue(CanMove(b, 2, 3), "left");
    }

    [Test]
    public void HopBUP_OrthogonalStep_ToEnemy_IsIllegal()
    {
        // Non-capture only: enemy present → encounteredEnemy != null → hop skipped.
        // Orthogonal is not diagonal → return false.
        var b = MakePiece("WhiteHopBUP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 3, 4);
        Assert.IsFalse(CanMove(b, 3, 4),
            "HopBUP orthogonal step is non-capture only");
    }

    [Test]
    public void HopBUP_Black_IsIllegal()
    {
        var b = MakePiece("BlackHopBUP", "Black", 3, 3);
        Assert.IsFalse(CanMove(b, 5, 5),
            "HopBUP is White-only; a Black HopBUP cannot make any move");
    }

    // ══════════════════════════════════════════════════════════════
    // 46. HunterB / HunterBUP — standard bishop diagonal only
    //     Uses the same diagonal block as Bishop/Queen (line 1130)
    //     via name.Contains("HunterB"). The root/kill trap placement
    //     system lives entirely in GameController and is triggered
    //     post-move, not inside ValidateMovement — traps are untestable
    //     in EditMode and are not covered here.
    //     HunterB ends with 'B' → bishop-attacker → cannot capture
    //     MahoBUP or UPBulP (global check).
    //     HunterBUP ends with 'P' → NOT a bishop-attacker → CAN
    //     capture them (regression documented below).
    // ══════════════════════════════════════════════════════════════

    [Test]
    public void HunterB_Diagonal_ClearPath_IsLegal()
    {
        var b = MakePiece("WhiteHunterB", "White", 3, 3);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    [Test]
    public void HunterB_Diagonal_Blocked_IsIllegal()
    {
        var b = MakePiece("WhiteHunterB", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 4);
        Assert.IsFalse(CanMove(b, 5, 5));
    }

    [Test]
    public void HunterB_Diagonal_CaptureEnemy_IsLegal()
    {
        var b = MakePiece("WhiteHunterB", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 5);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    [Test]
    public void HunterB_Diagonal_FriendlyAtDestination_IsIllegal()
    {
        var b = MakePiece("WhiteHunterB", "White", 3, 3);
        MakePiece("WhitePawn", "White", 5, 5);
        Assert.IsFalse(CanMove(b, 5, 5));
    }

    [Test]
    public void HunterB_Straight_IsIllegal()
    {
        var b = MakePiece("WhiteHunterB", "White", 3, 3);
        Assert.IsFalse(CanMove(b, 3, 5));
        Assert.IsFalse(CanMove(b, 5, 3));
    }

    [Test]
    public void HunterB_CannotCapture_MahoBUP()
    {
        // HunterB ends with 'B' → bishop-attacker → cannot capture MahoBUP
        var b = MakePiece("WhiteHunterB", "White", 3, 3);
        MakePiece("MahoBUP", "Black", 5, 5);
        Assert.IsFalse(CanMove(b, 5, 5));
    }

    [Test]
    public void HunterBUP_Diagonal_ClearPath_IsLegal()
    {
        // HunterBUP.Contains("HunterB") = true → same movement block
        var b = MakePiece("WhiteHunterBUP", "White", 3, 3);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    [Test]
    public void HunterBUP_Diagonal_CaptureEnemy_IsLegal()
    {
        var b = MakePiece("WhiteHunterBUP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 5, 5);
        Assert.IsTrue(CanMove(b, 5, 5));
    }

    /// <summary>
    /// Regression: HunterBUP ends with 'P', not 'B', so the global bishop-attacker
    /// immunity check does not apply. HunterBUP CAN currently capture MahoBUP.
    /// </summary>
    [Test]
    public void HunterBUP_CAN_Capture_MahoBUP_CurrentBehavior()
    {
        var b = MakePiece("WhiteHunterBUP", "White", 3, 3);
        MakePiece("MahoBUP", "Black", 5, 5);
        Assert.IsTrue(CanMove(b, 5, 5),
            "REGRESSION: HunterBUP ends with 'P' not 'B', so the global bishop-attacker " +
            "immunity check does not treat it as a bishop — it CAN currently capture MahoBUP. " +
            "If unintended, update the attackerIsBishop check to also include 'BUP'.");
    }
    [Test]
    public void IlluDecoyUP_OrthogonalStep_ToEmpty_IsLegal()
    {
        var decoy = MakePiece("WhiteIlluDecoyUP", "White", 3, 3);
        Assert.IsTrue(CanMove(decoy, 4, 3));
        Assert.IsTrue(CanMove(decoy, 2, 3));
        Assert.IsTrue(CanMove(decoy, 3, 4));
        Assert.IsTrue(CanMove(decoy, 3, 2));
    }

    [Test]
    public void IlluDecoyUP_DiagonalStep_IsIllegal()
    {
        var decoy = MakePiece("WhiteIlluDecoyUP", "White", 3, 3);
        Assert.IsFalse(CanMove(decoy, 4, 4));
    }

    [Test]
    public void IlluDecoyUP_CannotCapture()
    {
        var decoy = MakePiece("WhiteIlluDecoyUP", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 3);
        MakePiece("BlackPawn2", "Black", 3, 4);
        Assert.IsFalse(CanMove(decoy, 4, 3));
        Assert.IsFalse(CanMove(decoy, 3, 4));
    }

    [Test]
    public void IlluDecoyUP_CannotLandOnFriendly()
    {
        var decoy = MakePiece("WhiteIlluDecoyUP", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 3);
        Assert.IsFalse(CanMove(decoy, 4, 3));
    }

    [Test]
    public void UPLeylineR_CanMove_OneStep_Orthogonally_And_Diagonally()
    {
        var rook = MakePiece("WhiteUPLeylineR", "White", 3, 3);
        Assert.IsTrue(CanMove(rook, 4, 3));
        Assert.IsTrue(CanMove(rook, 3, 4));
        Assert.IsTrue(CanMove(rook, 4, 4));
        Assert.IsTrue(CanMove(rook, 2, 2));
    }

    [Test]
    public void UPLeylineR_CannotMove_MoreThanOneTile()
    {
        var rook = MakePiece("WhiteUPLeylineR", "White", 3, 3);
        Assert.IsFalse(CanMove(rook, 5, 3));
        Assert.IsFalse(CanMove(rook, 3, 5));
        Assert.IsFalse(CanMove(rook, 5, 5));
    }

    [Test]
    public void UPLeylineR_CanCapture_AdjacentEnemy()
    {
        var rook = MakePiece("WhiteUPLeylineR", "White", 3, 3);
        MakePiece("BlackPawn", "Black", 4, 4);
        Assert.IsTrue(CanMove(rook, 4, 4));
    }

    [Test]
    public void UPLeylineR_CannotLandOnFriendly()
    {
        var rook = MakePiece("WhiteUPLeylineR", "White", 3, 3);
        MakePiece("WhitePawn", "White", 4, 3);
        Assert.IsFalse(CanMove(rook, 4, 3));
    }

    [Test]
    public void IlluP_Promotes_To_Queen_On_Back_Rank()
    {
        var pawn = MakePiece("illuP", "White", 3, 6);
        var type = pawn.AddComponent<PieceType>();
        type.TypeName = "Pawn";

        PC(pawn).Promote(Sq(3, 7));

        Assert.AreEqual("White Queen", pawn.name);
        Assert.AreEqual("Queen", type.TypeName);
    }

    [Test]
    public void UPCrysP_Promotes_To_Queen_On_Back_Rank()
    {
        var pawn = MakePiece("UPCrysP", "White", 3, 6);
        var type = pawn.AddComponent<PieceType>();
        type.TypeName = "Pawn";

        PC(pawn).Promote(Sq(3, 7));

        Assert.AreEqual("White Queen", pawn.name);
        Assert.AreEqual("Queen", type.TypeName);
    }
}
