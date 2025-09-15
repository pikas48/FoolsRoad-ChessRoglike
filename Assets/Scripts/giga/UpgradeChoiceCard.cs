using System.Linq;
using UnityEngine;
using System.Collections.Generic;

public class UpgradeChoiceCard : MonoBehaviour
{
    [SerializeField] private GameController gc;
    [SerializeField] private SimpleConfirmUI confirmUI;
    [SerializeField] private UpgradeTooltipSimple tooltipUI; // optional override; falls back to gc.UpgradeTooltipUI
    private bool isDisabled = false;
    private Dictionary<Renderer, Color[]> _originalColors;
    private GameObject targetPiece;   // board piece we�ll replace
    private UpgradeDefinition def;    // upgrade data
    private bool isFree;
    public bool HasValidTarget() => ResolveTargetPiece() != null;

    // Call this right after you Instantiate the preview in the slot
    public void Setup(GameController gameController, GameObject pieceOnBoard, UpgradeDefinition definition, bool free)
    {
        gc = gameController;
        confirmUI = FindObjectOfType<SimpleConfirmUI>(true);
        tooltipUI = tooltipUI ? tooltipUI : gc?.UpgradeTooltipUI;

        targetPiece = pieceOnBoard;
        def = definition;
        isFree = free;

        EnsureClickableCollider();
    }
    void EnsureClickableCollider()
    {
        // Make sure we have a trigger BoxCollider2D sized roughly to the sprite so clicks land here
        if (!TryGetComponent<Collider2D>(out var col) || !(col is BoxCollider2D))
            col = gameObject.AddComponent<BoxCollider2D>();

        col.isTrigger = true;

        var bc = col as BoxCollider2D;
        var sr = GetComponentInChildren<SpriteRenderer>();
        if (bc != null && sr != null)
        {
            var world = sr.bounds.size;
            var ls = transform.lossyScale;
            float w = ls.x != 0 ? world.x / ls.x : world.x;
            float h = ls.y != 0 ? world.y / ls.y : world.y;
            bc.size = new Vector2(Mathf.Max(0.1f, w), Mathf.Max(0.1f, h));
            bc.offset = Vector2.zero;
        }
    }
    void OnMouseDown()
    {
        if (gc == null || def == null) return;
        if (gc.IsShopBusy)
        {
            Debug.Log("[UpgradeCard] Shop is busy, ignoring click.");
            return;
        }

        // Resolve (or re-resolve) the target at click time fixes forced-king cards after combat
        targetPiece = ResolveTargetPiece();
        if (targetPiece == null)
        {
            Debug.LogWarning("[UpgradeCard] Target piece missing and could not be resolved.");
            return;
        }

        gc.ShowUpgradeSelectionHighlight(targetPiece.transform);
        gc.ShowUpgradeSlotHighlight(transform);

        // Build tooltip content from your UpgradeTooltipEntry list
        var (title, body, icon) = BuildTooltip();
        (tooltipUI ?? gc.UpgradeTooltipUI)?.Show(title, body, icon);

        int cost = isFree ? 0 : Mathf.Max(0, def.cost);
        string msg = cost == 0
            ? $"Upgrade for free?"
            : $"Train for the cost of {cost}$$?";
            
        if (confirmUI != null)
        {
            confirmUI.Show(
                msg,
                yes: () =>
                {
                    gc.ClearUpgradeSelectionHighlight();  // board
                    gc.ClearUpgradeSlotHighlight();       // slot

                    SafeApply(cost);
                    gc.ValidateRemainingUpgradeCards();
                    (tooltipUI ?? gc.UpgradeTooltipUI)?.Hide();
                },
            no: () =>
            {
                gc.ClearUpgradeSelectionHighlight();
                gc.ClearUpgradeSlotHighlight();
                (tooltipUI ?? gc.UpgradeTooltipUI)?.Hide();
            }
            );
        }
        else
        {
            Debug.LogWarning("[UpgradeCard] Confirm UI missing � applying immediately.");
            gc.ClearUpgradeSelectionHighlight();
            gc.ClearUpgradeSlotHighlight();
            SafeApply(cost);
            (tooltipUI ?? gc.UpgradeTooltipUI)?.Hide();
        }
    }
    (string title, string body, Sprite icon) BuildTooltip()
    {
        string key = string.IsNullOrEmpty(def.tooltipKey) ? CleanName(def.upgradedPrefab.name) : def.tooltipKey;
        var list = gc?.UpgradeTooltipList;
        var info = list != null ? list.FirstOrDefault(x => x.key == key) : null;

        string title = info != null ? info.title : CleanName(def.upgradedPrefab.name);
        string body = info != null ? info.body : "No details available.";
        Sprite icon = info != null ? info.icon : null;
        return (title, body, icon);
    }
    private GameObject ResolveTargetPiece()
    {
        // still-valid cached
        if (targetPiece && targetPiece.activeInHierarchy) return targetPiece;        
        // only allow king fallback when the upgrade is truly a King upgrade
        bool isKingUpgrade =
            (def != null && !string.IsNullOrEmpty(def.baseName) && def.baseName.Contains("King")) ||
            (def != null && def.upgradedPrefab && def.upgradedPrefab.name.Contains("King"));

        if (isKingUpgrade && gc != null)
        {
            var kingT = gc.WhitePieces.transform
                .Cast<Transform>()
                .FirstOrDefault(t => t && t.gameObject.activeSelf && t.name.Contains("King"));
            if (kingT) return kingT.gameObject;
        }
        return null;
    }
    void SafeApply(int cost)
    {
        if (isDisabled)
        {
            Debug.Log("[Upgrade] Card disabled (no valid target).");
            return;
        }
        targetPiece = ResolveTargetPiece();

        if (targetPiece == null)
        {
            Debug.LogWarning("[Upgrade] Target piece vanished; aborting.");
            return;
        }

        if (!isFree && ProgressTracker.Coins < cost)
        {
            Debug.Log("[Upgrade] Not enough coins.");
            return;
        }

        if (!isFree)
        {
            ProgressTracker.Coins -= cost;
            gc?.UpdateCoinUI();
        }
        // reward coins
        if (def.rewardCoins > 0)
        {
            ProgressTracker.Coins += def.rewardCoins;
            gc?.UpdateCoinUI();
            Debug.Log($"[UpgradeReward] Gained {def.rewardCoins} coins from upgrade.");
        }

        // Replace at the same spot
        Vector3 pos = targetPiece.transform.position;
        float z = pos.z;
        string tag = targetPiece.tag;

        // Make the target immediately invalid for other cards this frame
        if (targetPiece) targetPiece.SetActive(false);
        var doomed = targetPiece;
        targetPiece = null;
        if (doomed) Destroy(doomed);

        var prefab = def.upgradedPrefab;
        if (prefab == null)
        {
            Debug.LogError("[Upgrade] Upgraded prefab is null.");
            return;
        }

        var parent = gc ? gc.WhitePieces.transform : null;
        var newObj = Instantiate(prefab, new Vector3(pos.x, pos.y, z), Quaternion.identity, parent);
        newObj.name = prefab.name;  // keep clean prefab name for save/load
        newObj.tag = tag;          // keep "White"

        gc?.UpdateCommandPointsUI();
        gc?.UpdateBushUsesUI();

        Debug.Log($"[Upgrade] Upgraded to {newObj.name} at {pos}. Cost: {cost}");
        try
        {
            var holder = transform.parent;               // "PieceHolder"
            var slot = holder != null ? holder.parent : null; // the slot object
            if (slot != null) Destroy(slot.gameObject);
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[UpgradeCard] Failed to remove slot: {ex.Message}");
        }
        gc?.OnUpgradeApplied(newObj);
        gc?.RefreshShopAreaAfterUpgrade();
        try
        {
            // require: GameController.GenerateCurrentFEN() must be public
            if (gc != null && gc.StockfishAI != null)
            {
                string fen = gc.GenerateCurrentFEN(); // make this method public in GameController
                                                      // We don’t need move history here; engine gets exact position via FEN.
                gc.StockfishAI.ApplyVariantForBoard(gc, fenToSync: fen, moveHistory: null);
                Debug.Log("[Upgrade] Synced engine variant/position after upgrade.");
            }
            else
            {
                Debug.Log("[Upgrade] Skipped engine sync (gc or StockfishAI missing).");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[Upgrade] Engine sync failed after upgrade: {ex.Message}");
        }
    }
    public bool TryRebindFromBase()
    {
        if (gc == null || def == null || string.IsNullOrEmpty(def.baseName))
            return false;

        string baseClean = CleanName(def.baseName);

        var candidates = gc.WhitePieces.transform
            .Cast<Transform>()
            .Select(t => t ? t.gameObject : null)
            .Where(go => go && go.activeSelf && CleanName(go.name) == baseClean)
            .ToList();

        if (candidates.Count == 0)
            return false;

        // Pick any alive candidate. (We allow reuse when pool size is 1.)
        targetPiece = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        return true;
    }
    static string CleanName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw;
        raw = raw.Replace("(Clone)", "").Trim();
        int idx = raw.IndexOf(" (");
        if (idx >= 0) raw = raw.Substring(0, idx).Trim();
        return raw;
    }
}

