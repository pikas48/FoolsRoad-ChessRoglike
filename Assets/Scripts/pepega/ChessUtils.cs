using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public static class ChessUtils
{
    public static float MinFileCoord = -3.5f;
    public static float MinRankCoord = -3.5f;

    public static void InitializeBoardOrigin(Vector3 boardCenter)
    {
        MinFileCoord = boardCenter.x - 3.5f;
        MinRankCoord = boardCenter.y - 3.5f;
    }
    public static string PosToUCI(Vector3 pos)
    {
        int file = Mathf.RoundToInt(pos.x - MinFileCoord); // 0..7
        int rank = Mathf.RoundToInt(pos.y - MinRankCoord) + 1; // 1..8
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
        return new Vector3(c.x + MinFileCoord, c.y + MinRankCoord, z);
    }
    public static Vector2Int WorldToCoord(Vector3 worldPos)
    {
        int file = Mathf.RoundToInt(worldPos.x - MinFileCoord);
        int rank = Mathf.RoundToInt(worldPos.y - MinRankCoord);
        return new Vector2Int(file, rank);
    }

}
