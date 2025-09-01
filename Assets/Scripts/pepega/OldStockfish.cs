// removed , true after out_ in step 5 of doaimove
#region // step 3OLD VERSION of doAimove in gamecontroller.cs
            /*             
            // 3) Ask Stockfish (restricted search) -- OLD VERSION
            string best;
            try
            {
                // If your client is still GetBestMove("", fen), change it to use the new overload.
                best = StockfishAI.GetBestMove("", StartingFEN, allowed, depth: null, movetimeMs: null); // searchmoves
                                                                      // best = StockfishAI.GetBestMove("", StartingFEN, allowed); // if your client expects path param first
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"Stockfish exception: {ex.Message}");
                EndTurn();
                yield break;
            }

            if (string.IsNullOrEmpty(best) || best == "(none)")
            {
                Debug.Log("Black has no legal replies—game over.");
                Checkmate();
                yield break;
            }
            */
            #endregion
#region //old stockfishclient
/*
using System.Diagnostics;
using System.IO;
using UnityEngine;
using System.Linq;

public class StockfishClient : MonoBehaviour
{
    Process _proc;
    StreamWriter _stdin;
    StreamReader _stdout;

    [Header("Search Controls")]
    [Tooltip("Depth to search when no movetime is provided.")]
    [Min(1)] public int Depth = 1;

    [Range(1320, 3190)]
    [Tooltip("Target Elo used when LimitStrength is true.")]
    public int Elo = 1320;

    [Range(0, 20)]
    [Tooltip("Built-in Stockfish " + "Skill Level" + " option (0..20). Not the same as Elo.")]
    public int SkillLevel = 20;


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