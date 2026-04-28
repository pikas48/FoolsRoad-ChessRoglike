using System.Diagnostics;
using System.IO;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class StockfishClient : MonoBehaviour
{
    private Process _proc;
    private StreamWriter _stdin;
    private StreamReader _stdout;
    private string _currentVariant = null;
    [Tooltip("full path to variants.ini; leave blank engine already knows the path")]
    public string VariantsPath = "";
    [Min(1)]
    [Tooltip("Depth to search at each turn. Higher values make the AI tactically stronger.")]
    public int Depth = 3;
    [Tooltip("Use Stockfish's Elo strength limiter. Leave enabled for inspector-driven difficulty tuning.")]
    public bool LimitStrengthByElo = true;
    [Range(1320, 3190)]
    [Tooltip("Target playing strength when Elo limiting is enabled.")]
    public int Elo = 1600;
    public string CurrentVariant => _currentVariant ?? "(unset)";
    [UnityEngine.SerializeField]
    private string variantsIniPathOverride = "";
    private static readonly HashSet<char> BaseFenLetters = new HashSet<char>("prnbqkPRNBQK".ToCharArray());
    private readonly Dictionary<string, HashSet<char>> variantCustomLettersCache =
    new Dictionary<string, HashSet<char>>(System.StringComparer.OrdinalIgnoreCase);
    public IReadOnlyCollection<char> GetAllowedFenLetters()
    {
        var set = new HashSet<char>(BaseFenLetters);
        foreach (var c in GetCustomLettersForVariant(CurrentVariant))
            set.Add(c);
        return set;
    }
    private IEnumerable<char> GetCustomLettersForVariant(string variant)
    {
        if (string.IsNullOrWhiteSpace(variant)) yield break;
        if (!variantCustomLettersCache.TryGetValue(variant, out var letters))
        {
            letters = LoadCustomLettersFromIni(variant);
            variantCustomLettersCache[variant] = letters; // cache even if empty
        }
        foreach (var c in letters) yield return c;
    }
    private HashSet<char> LoadCustomLettersFromIni(string variant)
    {
        var result = new HashSet<char>();

        string iniPath = ResolveVariantsIniPath();
        if (string.IsNullOrEmpty(iniPath) || !System.IO.File.Exists(iniPath))
        {
            DLog.EditorAndDev($"[StockfishClient] variants.ini not found at {iniPath}. Using base FEN set only.");
            return result;
        }
        try
        {
            // find the section [variant:chess],
            // then collect lines like: customPiece1 = j:C
            // add the left letter ('j') in both cases (j/J).
            string[] lines = System.IO.File.ReadAllLines(iniPath);
            string targetHeader = $"[{variant}:chess]";
            bool inSection = false;
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                // Section detection
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    inSection = string.Equals(line, targetHeader, System.StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if (!inSection) continue;
                // Stop when next section begins
                if (line.StartsWith("[") && line.EndsWith("]")) break;
                // Skip comments / blanks
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                // Parse: customPieceX = <letter>:<descriptor>
                // examples: "customPiece1 = j:C", "customPiece2 = k:KC"
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();
                if (!key.StartsWith("customPiece", System.StringComparison.OrdinalIgnoreCase)) continue;
                int colon = val.IndexOf(':');
                if (colon <= 0) continue;
                string letterPart = val.Substring(0, colon).Trim(); // e.g. "j"
                if (letterPart.Length != 1) continue;
                char lower = letterPart[0];
                char upper = char.ToUpperInvariant(lower);
                char lowerCase = char.ToLowerInvariant(lower);
                if (!BaseFenLetters.Contains(lowerCase)) result.Add(lowerCase);
                if (!BaseFenLetters.Contains(upper)) result.Add(upper);
            }
        }
        catch (System.Exception ex)
        {
            DLog.EditorAndDev($"[StockfishClient] Failed to parse variants.ini: {ex.Message}");
        }
        return result;
    }
    private string ResolveVariantsIniPath()
    {
        if (!string.IsNullOrWhiteSpace(variantsIniPathOverride)) return variantsIniPathOverride;
        try
        {
            // actual folder structure: StreamingAssets/stockfish/src/variants
            string p = Path.Combine(Application.streamingAssetsPath, "stockfish", "src", "variants.ini");
            if (File.Exists(p))
                return p;
            p = Path.Combine(Application.streamingAssetsPath, "stockfish", "src", "variants");
            if (File.Exists(p))
                return p;
            p = Path.Combine(Application.streamingAssetsPath, "variants.ini");
            if (File.Exists(p))
                return p;
            // 3) Fallback: StreamingAssets/variants (without extension)
            p = Path.Combine(Application.streamingAssetsPath, "variants");
            if (File.Exists(p))
                return p;
            // Nothing found
            return null;
        }
        catch
        {
            return null;
        }
    }
    public string ComputeVariantForBoard(GameController gc)
    {
        return DecideVariantNameFromBoard(gc);
    }
    void Awake()
    {
        // --- launch Fairy-Stockfish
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
        // --- Always provide VariantPath (Inspector value, else fallback)
        string variantPath = !string.IsNullOrEmpty(VariantsPath) ? VariantsPath : ResolveVariantsIniPath();
        if (!string.IsNullOrEmpty(variantPath))
        {
            _stdin.WriteLine($"setoption name VariantPath value {variantPath}");
            _stdin.WriteLine("isready");
            DLog.DevOnly($"[SF] VariantPath set -> {variantPath}");
        }
        else
        {
            DLog.EditorAndDev("[SF] No VariantPath found. Custom pieces will NOT load.");
        }
        // --- Decide initial variant from the current board and set it
        var gc = FindObjectOfType<GameController>();
        string variantName = DecideVariantNameFromBoard(gc);
        if (!string.IsNullOrEmpty(variantName))
        {
            SetVariantAndReset(variantName);   // sends: setoption name UCI_Variant value <name>, ucinewgame
            DLog.EditorAndDev($"[SF] Initial variant set to {variantName}");
        }
        else
        {
            _currentVariant = null;            // unknown until a king gets activated
            DLog.DevOnly("[SF] Variant deferred: no active kings yet.");
        }
        // --- Strength config
        _stdin.WriteLine($"setoption name UCI_LimitStrength value {LimitStrengthByElo.ToString().ToLowerInvariant()}");
        if (LimitStrengthByElo)
            _stdin.WriteLine($"setoption name UCI_Elo value {Elo}");
        _stdin.WriteLine("isready");
        // --- New game (clean internal tables)
        _stdin.WriteLine("ucinewgame");
        DLog.EditorAndDev($"[SF] Variant={_currentVariant}, Depth={Depth}, LimitStrengthByElo={LimitStrengthByElo}, Elo={Elo}");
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
        if (Has("BmKing") || Has("BmKingUP")) return "bmking";   // e:RN
        if (Has("JesterKing")) return "jesterking";
        return "chess";
    }
    private void SetVariantAndReset(string variantName)
    {
        if (string.IsNullOrEmpty(variantName)) variantName = "chess";
        _stdin.WriteLine($"setoption name UCI_Variant value {variantName}");
        _stdin.WriteLine("isready");
        _stdin.WriteLine("ucinewgame");
        _currentVariant = variantName;
        DLog.EditorAndDev($"[SF] Switched variant -> {variantName} (engine reset)");
    }
    public string GetBestMove(string moveHistory, string fen, System.Collections.Generic.IEnumerable<string> searchMoves,
    int? depth = null, int? movetimeMs = null)
    {
        // Send the current position (fen or startpos + moves)
        string cmd = !string.IsNullOrEmpty(fen) ? $"position fen {fen}" : "position startpos";
        if (!string.IsNullOrEmpty(moveHistory)) cmd += " moves " + moveHistory.Trim();
        DLog.EditorAndDev($"[SF CMD] {cmd}");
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
        // Read lines until 'bestmove ...'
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
        DLog.DevOnly($"[SF SYNC] {cmd}");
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
    public List<string> FilterMovesEngineLegal(string fen, IEnumerable<string> candidateMoves)
    {
        var legal = new List<string>();
        if (candidateMoves == null) return legal;
        foreach (var m in candidateMoves)
        {
            // Ask engine: "is THIS move legal in this FEN/variant?"
            // If it's illegal (e.g., leaves king in check), bestmove will be "(none)".
            _stdin.WriteLine($"position fen {fen}");
            _stdin.WriteLine($"go depth 1 searchmoves {m}");
            _stdin.Flush();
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
            if (!string.IsNullOrEmpty(best) && best != "(none)")
                legal.Add(m);
        }
        return legal;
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
