using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Lightweight Fairy-Stockfish UCI client for Unity.
/// 
/// Changes in this version:
/// - Added EvaluateSingleMoveCp(...) which evaluates a single candidate move by forcing
///   Stockfish to search only that move (via "searchmoves <uci>") and returns a centipawn score.
/// - GetBestMove(...) kept intact but tidied to share the same UCI plumbing.
/// - Non-breaking: does NOT modify Fairy-Stockfish itself.
/// </summary>
public class StockfishClient : MonoBehaviour
{
    private Process _proc;
    private StreamWriter _stdin;
    private StreamReader _stdout;

    [Header("Engine Path / Options")]
    [Tooltip("Path to the Fairy-Stockfish executable. Example: Assets/Plugins/fairy-stockfish.exe or just 'fairy-stockfish' if on PATH.")]
    public string EnginePath =  "fairy-stockfish-largeboard_x86-64.exe";

    [Tooltip("UCI variant name to use. Keep 'chess' unless you intentionally run a fairy variant.")]
    public string UCIVariant = "chess"; // we keep the engine in standard chess; we compensate on the Unity side

    [Header("Search Controls")]
    [Tooltip("Depth to search when no movetime is provided.")]
    [Min(1)] public int Depth = 1;

    [Header("Strength Limiting (optional)")]
    [Tooltip("When true, uses UCI_LimitStrength with UCI_Elo to cap engine strength.")]
    public bool LimitStrength = true;

    [Range(1320, 3190)]
    [Tooltip("Target Elo used when LimitStrength is true.")]
    public int Elo = 1320;

    [Range(0, 20)]
    [Tooltip("Built-in Stockfish " + "Skill Level" + " option (0..20). Not the same as Elo.")]
    public int SkillLevel = 5;

    [Header("Debug")] public bool LogIO = false;

    #region Unity lifecycle
    private void Awake()
    {
        EnsureEngineStarted();
    }

    private void OnApplicationQuit()
    {
        try
        {
            if (_proc != null && !_proc.HasExited)
            {
                SafeWriteLine("quit");
                _proc.WaitForExit(250);
            }
        }
        catch { /* ignore */ }
        finally
        {
            Cleanup();
        }
    }
    #endregion

    #region Public API
    /// <summary>
    /// Ask the engine for the best move from the given position.
    /// You can pass either a FEN, or null/empty to use startpos. Provide moveHistory as space-separated UCI moves.
    /// Optionally restrict the search to specific moves via searchmoves.
    /// Either set depth or movetimeMs (if both null, uses this.Depth).
    /// Returns a UCI move string (e.g., "e2e4") or null if not found.
    /// </summary>
    public string GetBestMove(
        string moveHistory = null,
        string fen = null,
        IList<string> searchmoves = null,
        int? depth = null,
        int? movetimeMs = null)
    {
        EnsureEngineStarted();

        // Build position command
        var pos = BuildPositionCommand(moveHistory, fen);
        SafeWriteLine(pos);

        // Build 'go' command
        var go = new StringBuilder("go");
        if (depth.HasValue) go.Append(" depth ").Append(depth.Value);
        else if (movetimeMs.HasValue) go.Append(" movetime ").Append(movetimeMs.Value);
        else go.Append(" depth ").Append(Mathf.Max(1, Depth));

        if (searchmoves != null && searchmoves.Count > 0)
        {
            go.Append(" searchmoves");
            foreach (var m in searchmoves)
            {
                if (!string.IsNullOrWhiteSpace(m)) go.Append(' ').Append(m.Trim());
            }
        }

        SafeWriteLine(go.ToString());
        _stdin.Flush();

        // Parse until bestmove
        string best = null;
        string line;
        while ((line = _stdout.ReadLine()) != null)
        {
            if (LogIO) Debug.Log("[SF<-] " + line);
            if (line.StartsWith("bestmove"))
            {
                // "bestmove e2e4 ponder e7e5" or just "bestmove e2e4"
                var parts = line.Split(' ');
                if (parts.Length >= 2) best = parts[1];
                break;
            }
        }

        return best;
    }

    /// <summary>
    /// Evaluate a single candidate move in centipawns from the side-to-move's perspective by
    /// forcing Stockfish to search only that move (via "searchmoves <uci>").
    /// If mate is reported, returns +/-32000.
    /// </summary>
    public int EvaluateSingleMoveCp(
        string moveHistory,
        string fen,
        string uci,
        int? depth = null,
        int? movetimeMs = null)
    {
        EnsureEngineStarted();

        // Build position
        var pos = BuildPositionCommand(moveHistory, fen);
        SafeWriteLine(pos);

        // Force search of just this move
        var go = new StringBuilder("go");
        if (depth.HasValue) go.Append(" depth ").Append(depth.Value);
        else if (movetimeMs.HasValue) go.Append(" movetime ").Append(movetimeMs.Value);
        else go.Append(" depth ").Append(Mathf.Max(1, Depth));
        go.Append(" searchmoves ").Append(uci);

        SafeWriteLine(go.ToString());
        _stdin.Flush();

        int cp = 0; // last seen cp score prior to bestmove
        string line;
        while ((line = _stdout.ReadLine()) != null)
        {
            if (LogIO) Debug.Log("[SF<-] " + line);

            if (line.StartsWith("info "))
            {
                // Parse score fields: "info ... score cp <X>" or "info ... score mate <M>"
                var toks = line.Split(' ');
                for (int i = 0; i + 2 < toks.Length; i++)
                {
                    if (toks[i] == "score")
                    {
                        if (toks[i + 1] == "cp" && int.TryParse(toks[i + 2], out int v)) cp = v;
                        else if (toks[i + 1] == "mate" && int.TryParse(toks[i + 2], out int m))
                            cp = (m > 0) ? 32000 : -32000;
                    }
                }
            }
            else if (line.StartsWith("bestmove"))
            {
                break;
            }
        }
        return cp;
    }
    #endregion

    #region Internals
    private void EnsureEngineStarted()
    {
        if (_proc != null && !_proc.HasExited) return;
        
        // Build absolute path to the engine inside StreamingAssets
        // Assumes EnginePath is just the filename, e.g. "fairy-stockfish-largeboard_x86-64.exe"
        var exePath = Path.Combine(Application.streamingAssetsPath, "stockfish", EnginePath);

        if (!File.Exists(exePath))
        {
            Debug.LogError($"[SF] Engine not found at: {exePath}\n" +
                        "Make sure the file exists under Assets/StreamingAssets/stockfish/ in the project.");
            return;
        }

        // Start new process
        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(exePath)
        };

        _proc = new Process { StartInfo = psi, EnableRaisingEvents = false };
        _proc.Start();

        _stdin = _proc.StandardInput;
        _stdout = _proc.StandardOutput;

        // UCI handshake
        SafeWriteLine("uci");
        WaitForToken("uciok");

        // Options
        if (!string.IsNullOrEmpty(UCIVariant))
        {
            SafeWriteLine($"setoption name UCI_Variant value {UCIVariant}");
        }

        SafeWriteLine($"setoption name Skill Level value {Mathf.Clamp(SkillLevel, 0, 20)}");
        SafeWriteLine($"setoption name UCI_LimitStrength value {(LimitStrength ? "true" : "false")}");
        if (LimitStrength)
        {
            SafeWriteLine($"setoption name UCI_Elo value {Mathf.Clamp(Elo, 1320, 3190)}");
        }

        // Ready + newgame
        WaitReady();
        SafeWriteLine("ucinewgame");
        WaitReady();

        if (LogIO) Debug.Log($"[SF] Started {EnginePath} | Variant={UCIVariant} | Skill={SkillLevel} | Limit={LimitStrength} Elo={Elo}");
    }

    private void Cleanup()
    {
        try { _stdin?.Dispose(); } catch { }
        try { _stdout?.Dispose(); } catch { }
        try { if (_proc != null && !_proc.HasExited) _proc.Kill(); } catch { }
        _stdin = null; _stdout = null; _proc = null;
    }

    private void WaitReady()
    {
        SafeWriteLine("isready");
        WaitForToken("readyok");
    }

    private void WaitForToken(string token)
    {
        string line;
        while ((line = _stdout.ReadLine()) != null)
        {
            if (LogIO) Debug.Log("[SF<-] " + line);
            if (line.StartsWith(token)) break;
        }
    }

    private string BuildPositionCommand(string moveHistory, string fen)
    {
        if (!string.IsNullOrEmpty(fen))
        {
            if (string.IsNullOrWhiteSpace(moveHistory))
                return $"position fen {fen}";
            else
                return $"position fen {fen} moves {moveHistory.Trim()}";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(moveHistory))
                return "position startpos";
            else
                return $"position startpos moves {moveHistory.Trim()}";
        }
    }

    private void SafeWriteLine(string s)
    {
        if (LogIO) Debug.Log("[SF->] " + s);
        _stdin.WriteLine(s);
    }
    #endregion
}