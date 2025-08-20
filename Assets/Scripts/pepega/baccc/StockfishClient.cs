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

    /*public string GetBestMove(string moveHistory, string fen = null)
    {
        // build the entire position+move command in one go
        string cmd = !string.IsNullOrEmpty(fen) ? $"position fen {fen}" : "position startpos";
        if (!string.IsNullOrEmpty(moveHistory)) cmd += " moves " + moveHistory.Trim();

        UnityEngine.Debug.Log($"[SF CMD] {cmd}");
        // send it
        _stdin.WriteLine(cmd);
        _stdin.WriteLine("go depth " + Depth);
        _stdin.Flush();              // <— make absolutely sure it goes out

        // now read until we see bestmove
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
    }*/

    void OnApplicationQuit()
    {
        if (!_proc.HasExited)
        {
            _stdin.WriteLine("quit");
            _proc.WaitForExit();
        }
    }
}
