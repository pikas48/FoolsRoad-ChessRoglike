using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public static class ChessUtils
{
    public const float MinCoord = -3.5f;  // LowestRankY / LowestFileX
    // (x=-3.5,y=-3.5) → "a1"
    
    public static string PosToUCI(Vector3 pos)
    {
        int file = Mathf.RoundToInt(pos.x - MinCoord); // 0..7
        int rank = Mathf.RoundToInt(pos.y - MinCoord) + 1; // 1..8
        char fileChar = (char)('a' + file);
        return $"{fileChar}{rank}";
    }
    // e7e5 [(4,6),(4,4)]
    public static Vector2Int[] UCIToCoords(string uci)
    {
        Vector2Int[] outp = new Vector2Int[2];
        outp[0] = new Vector2Int(uci[0] - 'a', uci[1] - '1');
        outp[1] = new Vector2Int(uci[2] - 'a', uci[3] - '1');
        return outp;
    }
    // Board‐space (Vector3) from file/rank
    public static Vector3 CoordToWorld(Vector2Int c, float z)
    {
        return new Vector3(c.x + MinCoord, c.y + MinCoord, z);
    }
    public static string FileRankToUCI(int file, int rank)
    {
        // file: 0..7 (a..h), rank: 0..7 (→ 1..8)
        return $"{(char)('a' + file)}{rank + 1}";
    }
    public static Vector2Int WorldToCoord(Vector3 worldPos)
    {
        int file = Mathf.RoundToInt(worldPos.x - MinCoord);
        int rank = Mathf.RoundToInt(worldPos.y - MinCoord);
        return new Vector2Int(file, rank);
    }

}
