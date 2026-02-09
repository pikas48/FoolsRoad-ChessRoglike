using UnityEngine;

public class CapturedPieceReporter : MonoBehaviour
{
    private bool reported;
    private PieceId id;

    private void Awake() => id = GetComponent<PieceId>();

    private void OnDisable() => ReportIfNeeded();
    private void OnDestroy() => ReportIfNeeded();

    private void ReportIfNeeded()
    {
        if (reported) return;
        if (id == null || !id.isWhite) return;

        reported = true;
        VetReviveRegistry.Instance?.RegisterCaptured(id.kind);
    }
}
