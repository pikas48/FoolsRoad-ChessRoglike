using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PiecePosition
{
    // use prefabName, because that's what GameController expects
    public string prefabName;
    public Vector3 position;
}

[Serializable]
public class BoardLayout
{
    public List<PiecePosition> whitePieces = new();
}
