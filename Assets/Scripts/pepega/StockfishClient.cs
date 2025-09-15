using System.Diagnostics;
using System.IO;
using UnityEngine;
using System.Linq;

public class StockfishClient : MonoBehaviour
{
    private Process _proc;
    private StreamWriter _stdin;
    private StreamReader _stdout;

    // Track what variant the engine is currently set to (so we only switch when needed)
    private string _currentVariant = null;

    // Optional: point to your variants.ini in the Inspector (leave empty if not needed)
    [Tooltip("Optional full path to variants.ini; leave blank if engine already knows the path")]
    public string VariantsPath = "";

    //min 1 max infinite
    [Tooltip("Depth to search at each turn")]
    public int Depth = 1;

    //min 1320 max 3190
    [Tooltip("Target playing strength, in Elo (e.g. 1350)")]
    public int Elo = 1320;

    [Tooltip("Skill Level (0 = weakest … 20 = strongest)")]
    public int SkillLevel = 0;
    public string CurrentVariant => _currentVariant ?? "(unset)";

    // Let other scripts ask "what variant would you choose right now?" without changing anything
    public string ComputeVariantForBoard(GameController gc)
    {
        return DecideVariantNameFromBoard(gc);
    }
    void Awake()
    {
        // --- launch Fairy-Stockfish
        // var exePath = Path.Combine(Application.dataPath, "stockfish", "stockfish-windows-x86-64-avx2.exe");
        var exePath = Path.Combine(Application.streamingAssetsPath, "stockfish", "fairy-stockfish-largeboard_x86-64.exe");
        _proc = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            }
        };
        _proc.Start();
        _stdin = _proc.StandardInput;
        _stdout = _proc.StandardOutput;

        // --- UCI handshake
        _stdin.WriteLine("uci");
        _stdin.WriteLine("isready");

        // (Optional) provide variants.ini path
        if (!string.IsNullOrEmpty(VariantsPath))
            _stdin.WriteLine($"setoption name VariantPath value {VariantsPath}");

        // --- Decide initial variant from the current board and set it
        var gc = FindObjectOfType<GameController>();
        string variantName = DecideVariantNameFromBoard(gc);
        // DEFER: if no active kings yet, skip setting the variant now
        if (!string.IsNullOrEmpty(variantName))
        {
            SetVariantAndReset(variantName);
            UnityEngine.Debug.Log($"[SF] Initial variant set to {variantName}");
        }
        else
        {
            _currentVariant = null; // unknown until a king gets activated
            UnityEngine.Debug.Log("[SF] Variant deferred: no active kings yet.");
        }

        // --- Skill / strength config
        _stdin.WriteLine("setoption name UCI_LimitStrength value true");
        _stdin.WriteLine($"setoption name UCI_Elo value {Elo}");  // e.g., 1320…3190
        _stdin.WriteLine($"setoption name Skill Level value {SkillLevel}"); // 0…20
        _stdin.WriteLine("isready");

        // --- New game (clean internal tables)
        _stdin.WriteLine("ucinewgame");

        UnityEngine.Debug.Log($"[SF] Variant={_currentVariant}, Elo={Elo}, SkillLevel={SkillLevel}");
    }
    public void ApplyVariantForBoard(GameController gc, string fenToSync = null, string moveHistory = null)
    {
        string want = DecideVariantNameFromBoard(gc);
        if (string.IsNullOrEmpty(want))
        {
            // still no active king — nothing to set yet
            return;
        }

        if (_currentVariant == want)
        {
            if (!string.IsNullOrEmpty(fenToSync)) SendPositionOnly(fenToSync, moveHistory);
            return;
        }

        SetVariantAndReset(want);
        if (!string.IsNullOrEmpty(fenToSync)) SendPositionOnly(fenToSync, moveHistory);
    }
    private string DecideVariantNameFromBoard(GameController gc)
    {
        if (gc == null) return null;

        static string CleanName(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            int i = n.IndexOf('(');
            if (i >= 0) n = n.Substring(0, i);
            return n.Trim();
        }
        // any active king at all?
        bool anyActiveKing =
        gc.WhitePieces.transform.Cast<Transform>().Any(t => t && t.gameObject.activeSelf && t.name.Contains("King")) ||
        gc.BlackPieces.transform.Cast<Transform>().Any(t => t && t.gameObject.activeSelf && t.name.Contains("King"));

        if (!anyActiveKing) return null;  // <--- defer until a king is alive

        bool Has(string name) =>
            gc.WhitePieces.transform.Cast<Transform>().Any(t => t && t.gameObject.activeSelf && CleanName(t.name) == name) ||
            gc.BlackPieces.transform.Cast<Transform>().Any(t => t && t.gameObject.activeSelf && CleanName(t.name) == name);

        if (Has("UPWarKing") || Has("UPWarK")) return "upwarking";   // k = K+C
        if (Has("WarKing") || Has("WarK")) return "warking";      // k = K+N
        if (Has("CommandKing") || Has("UPCommandKing")) return "commandking"; // k = K, j = C

        return "chess";
    }
    private void SetVariantAndReset(string variantName)
    {
        if (string.IsNullOrEmpty(variantName)) variantName = "chess";

        _stdin.WriteLine($"setoption name UCI_Variant value {variantName}");
        _stdin.WriteLine("isready");
        _stdin.WriteLine("ucinewgame");

        _currentVariant = variantName;
        UnityEngine.Debug.Log($"[SF] Switched variant -> {variantName} (engine reset)");
    }
    public string GetBestMove(string moveHistory, string fen, System.Collections.Generic.IEnumerable<string> searchMoves,
                              int? depth = null, int? movetimeMs = null)
    {
        // Send the current position (fen or startpos + moves)
        string cmd = !string.IsNullOrEmpty(fen) ? $"position fen {fen}" : "position startpos";
        if (!string.IsNullOrEmpty(moveHistory)) cmd += " moves " + moveHistory.Trim();

        UnityEngine.Debug.Log($"[SF CMD] {cmd}");
        _stdin.WriteLine(cmd);

        // Build the 'go' line
        string go = "go";
        if (depth.HasValue) go += $" depth {depth.Value}";
        else if (movetimeMs.HasValue) go += $" movetime {movetimeMs.Value}";
        else go += $" depth {Depth}";

        if (searchMoves != null && searchMoves.Any())
            go += " searchmoves " + string.Join(" ", searchMoves);

        _stdin.WriteLine(go);
        _stdin.Flush();

        // Read lines until we get 'bestmove ...'
        string best = null, line;
        while ((line = _stdout.ReadLine()) != null)
        {
            if (line.StartsWith("bestmove"))
            {
                var parts = line.Split(' ');
                if (parts.Length >= 2) best = parts[1];
                break;
            }
        }
        return best;
    }
    private void SendPositionOnly(string fen, string moveHistory)
    {
        string cmd = !string.IsNullOrEmpty(fen) ? $"position fen {fen}" : "position startpos";
        if (!string.IsNullOrEmpty(moveHistory)) cmd += " moves " + moveHistory.Trim();

        UnityEngine.Debug.Log($"[SF SYNC] {cmd}");
        _stdin.WriteLine(cmd);
        _stdin.Flush();
    }
    private static string CleanName(string n)
    {
        if (string.IsNullOrEmpty(n)) return "";
        int i = n.IndexOf('(');
        if (i >= 0) n = n.Substring(0, i);
        return n.Trim();
    }

    void OnApplicationQuit()
    {
        if (_proc != null && !_proc.HasExited)
        {
            _stdin.WriteLine("quit");
            _proc.WaitForExit();
        }
    }
}

#region 
/*  OLD VERSION - using stockfish directly
using System.Diagnostics;
using System.IO;
using UnityEngine;
using System.Linq;

public class StockfishClient : MonoBehaviour
{
    Process _proc;
    StreamWriter _stdin;
    StreamReader _stdout;

    //min 1 max infinite
    [Tooltip("Depth to search at each turn")]
    public int Depth = 1;

    //min 1320 max 3190
    [Tooltip("Target playing strength, in Elo (e.g. 1350)")]
    public int Elo = 1320;

    [Tooltip("Skill Level (0 = weakest … 20 = strongest)")]
    public int SkillLevel = 0;

    void Awake()
    {
        //var exePath = Path.Combine(Application.dataPath, "stockfish", "stockfish-windows-x86-64-avx2.exe");
        var exePath = Path.Combine(Application.streamingAssetsPath, "stockfish", "fairy-stockfish-largeboard_x86-64.exe");
        _proc = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            }
        };
        _proc.Start();
        _stdin = _proc.StandardInput;
        _stdout = _proc.StandardOutput;

        _stdin.WriteLine("uci");
        _stdin.WriteLine("isready");

        // explicit default variant:
        //_stdin.WriteLine("setoption name Protocol value uci");
        _stdin.WriteLine("setoption name UCI_Variant value chess");
        _stdin.WriteLine("isready");

        //  Configure Skill Level
        _stdin.WriteLine("setoption name UCI_LimitStrength value true");
        _stdin.WriteLine($"setoption name UCI_Elo value {Elo}");      // e.g. 1320…3190

        //   Set Skill Level (0 … 20)
        _stdin.WriteLine($"setoption name Skill Level value {SkillLevel}");
        _stdin.WriteLine("isready");

        //   New game
        _stdin.WriteLine("ucinewgame");

        UnityEngine.Debug.Log($"[SF] Elo limited to {Elo}, Skill Level {SkillLevel}");
    }
    public string GetBestMove(string moveHistory, string fen, System.Collections.Generic.IEnumerable<string> searchMoves,
    int? depth = null, int? movetimeMs = null)
    {
        // 1) position
        string cmd = !string.IsNullOrEmpty(fen) ? $"position fen {fen}" : "position startpos";
        if (!string.IsNullOrEmpty(moveHistory)) cmd += " moves " + moveHistory.Trim();

        UnityEngine.Debug.Log($"[SF CMD] {cmd}");
        _stdin.WriteLine(cmd);

        // 2) go line
        string go = "go";
        if (depth.HasValue) go += $" depth {depth.Value}";
        else if (movetimeMs.HasValue) go += $" movetime {movetimeMs.Value}";
        else go += $" depth {Depth}";

        if (searchMoves != null && searchMoves.Any())
            go += " searchmoves " + string.Join(" ", searchMoves);

        _stdin.WriteLine(go);
        _stdin.Flush();

        // 3) read until bestmove
        string best = null, line;
        while ((line = _stdout.ReadLine()) != null)
        {
            if (line.StartsWith("bestmove"))
            {
                best = line.Split(' ')[1];
                break;
            }
        }
        return best;
    }

    
    void OnApplicationQuit()
    {
        if (!_proc.HasExited)
        {
            _stdin.WriteLine("quit");
            _proc.WaitForExit();
        }
    }
}
*/
#endregion