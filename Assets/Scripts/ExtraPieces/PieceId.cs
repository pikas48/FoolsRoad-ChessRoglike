using UnityEngine;

public enum PieceKind { HdogPawn, UPHdogPawn, WhorsenK, WhorsenKUP, AlphaP, UPAlphaP }

public class PieceId : MonoBehaviour
{
    public bool isWhite = true;
    public PieceKind kind;
}
