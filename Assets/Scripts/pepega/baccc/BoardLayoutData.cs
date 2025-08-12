using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PiecePosition
{
    public string name;
    public Vector3 position;
}

[Serializable]
public class BoardLayout
{
    public List<PiecePosition> whitePieces = new();
}
