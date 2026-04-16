using UnityEngine;

// Attach to illuP and UPilluP prefabs.
// Tracks this piece's single active decoy; destroys it when the piece is captured or promotes.
public class IlluPController : MonoBehaviour
{
    [HideInInspector] public GameObject Decoy; // managed by GameController.HandleIlluPDecoy

    // Called by Promote() in PieceController when this pawn reaches the back rank
    public void OnPromote()
    {
        DestroyDecoy();
    }

    private void OnDisable() => DestroyDecoy();
    private void OnDestroy() => DestroyDecoy();

    private void DestroyDecoy()
    {
        if (Decoy == null) return;
        Destroy(Decoy);
        Decoy = null;
    }
}
