using System.Diagnostics;
using System.IO;
using UnityEngine;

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
        var exePath = Path.Combine(Application.dataPath, "stockfish", "stockfish-windows-x86-64-avx2.exe");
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

    public string GetBestMove(string moveHistory)
    {
        // Send the position
        _stdin.Write("position startpos");
        if (!string.IsNullOrEmpty(moveHistory))
            _stdin.Write(" moves " + moveHistory.Trim());
        _stdin.WriteLine();

        // Search exact Depth
        _stdin.WriteLine("go depth " + Depth);

        string best = null;
        string line;
        while ((line = _stdout.ReadLine()) != null)
        {            
            // When the engine announces its move, grab it and exit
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
