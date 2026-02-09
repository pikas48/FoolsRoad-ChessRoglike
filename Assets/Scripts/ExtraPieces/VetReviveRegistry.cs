using System.Collections.Generic;
using UnityEngine;

public class VetReviveRegistry : MonoBehaviour
{
    public static VetReviveRegistry Instance { get; private set; }
    private readonly List<PieceKind> captured = new();

    private void Awake() => Instance = this;

    public void RegisterCaptured(PieceKind kind) => captured.Add(kind);

    public bool TryPop(out PieceKind kind)
    {
        if (captured.Count == 0) { kind = default; return false; }
        int last = captured.Count - 1;
        kind = captured[last];
        captured.RemoveAt(last);
        return true;
    }
}
