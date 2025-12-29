using UnityEngine;

[CreateAssetMenu(fileName = "PieceTooltipInfo", menuName = "Chess/Piece Tooltip Info")]
public class PieceTooltipInfo : ScriptableObject
{
    public string Keyword; 
    public Sprite Sprite;
    [TextArea(2, 4)] public string Description;
}