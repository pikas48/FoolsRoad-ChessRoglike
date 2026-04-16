using UnityEngine;

// Attach to CrysP and UPCrysP prefabs.
// Grants +1 mana when this piece is captured/destroyed.
// UPCrysP also grants +1 mana when it captures (handled in GameController.OnPieceCaptured).
public class CrysPController : MonoBehaviour
{
    private bool reported;
    private GameController gc;

    private void Awake() => gc = FindObjectOfType<GameController>();

    private void OnDisable() => ReportIfNeeded();
    private void OnDestroy() => ReportIfNeeded();

    private void ReportIfNeeded()
    {
        if (reported) return;
        if (tag != "White") return;
        if (gc == null) return;

        reported = true;
        gc.AddMana(1);
        DLog.EditorAndDev("[CrysP] Captured — +1 mana.");
    }
}
