using System.Linq;
using UnityEngine;
using System.Collections.Generic;

public class UpgradeChoiceCard : MonoBehaviour
{
    [SerializeField] private GameController gc;
    [SerializeField] private SimpleConfirmUI confirmUI;
    [SerializeField] private UpgradeTooltipSimple tooltipUI;
    private bool isDisabled = false;
    private Dictionary<Renderer, Color[]> _originalColors;
    private GameObject targetPiece;
    private UpgradeDefinition def;    // upgrade data
    private bool isFree;
    public bool HasValidTarget() => ResolveTargetPiece() != null;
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
        // Ignore clicks that are over a UI element (e.g. the confirm dialog Yes button)
        // so the physics raycast doesn't also fire when the player is clicking UI.
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;
        // Don't re-show the dialog if one is already open (prevents swapping the pending
        // action mid-frame when two cards' hitboxes overlap the confirm buttons).
        if (confirmUI != null && confirmUI.gameObject.activeSelf) return;
        // Resolve (or re-resolve) the target at click time fixes forced-king cards after combat
        targetPiece = ResolveTargetPiece();
        if (targetPiece == null)
        {
            DLog.EditorAndDev("[UpgradeCard] Target piece missing and could not be resolved.");
            return;
        }
        gc.ShowUpgradeSelectionHighlight(targetPiece.transform);
        gc.ShowUpgradeSlotHighlight(transform);
        var (title, body, icon) = BuildTooltip();
        (tooltipUI ?? gc.UpgradeTooltipUI)?.Show(title, body, icon);

        int cost = isFree ? 0 : Mathf.Max(0, def.cost);
        string msg = cost == 0
            ? $"Upgrade for free?"
            : $"Train for -{cost}";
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
            DLog.EditorAndDev("[UpgradeCard] Confirm UI missing applying immediately.");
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
            DLog.EditorAndDev("[Upgrade] Card disabled (no valid target).");
            return;
        }
        targetPiece = ResolveTargetPiece();
        if (targetPiece == null)
        {
            DLog.EditorAndDev("[Upgrade] Target piece vanished; aborting.");
            return;
        }
        if (!isFree && ProgressTracker.Coins < cost)
        {
            DLog.EditorAndDev("[Upgrade] Not enough coins.");
            return;
        }
        if (!isFree)
        {
            ProgressTracker.Coins -= cost;
            gc?.PlayShopUpgradeSfx();
            gc?.UpdateCoinUI();
        }
        // reward coins
        if (def.rewardCoins > 0)
        {
            ProgressTracker.Coins += def.rewardCoins;
            gc?.UpdateCoinUI();
            DLog.EditorAndDev($"[UpgradeReward] Gained {def.rewardCoins} coins from upgrade.");
        }
        // Replace at the same spot
        Vector3 pos = targetPiece.transform.position;
        float z = pos.z;
        string tag = targetPiece.tag;
        if (targetPiece) targetPiece.SetActive(false);
        var doomed = targetPiece;
        targetPiece = null;
        if (doomed) Destroy(doomed);
        var prefab = def.upgradedPrefab;
        if (prefab == null)
        {
            DLog.EditorAndDev("[Upgrade] Upgraded prefab is null.");
            return;
        }
        var parent = gc ? gc.WhitePieces.transform : null;
        var newObj = Instantiate(prefab, new Vector3(pos.x, pos.y, z), Quaternion.identity, parent);
        gc?.PlayShopPieceGeneratedSfx();
        newObj.name = prefab.name;  // keep clean prefab name for save/load
        newObj.tag = tag;          // keep "White"
        gc?.UpdateCommandPointsUI();
        gc?.UpdateBushUsesUI();
        DLog.DevOnly($"[Upgrade] Upgraded to {newObj.name} at {pos}. Cost: {cost}");
        try
        {
            var holder = transform.parent;               // "PieceHolder"
            var slot = holder != null ? holder.parent : null; // the slot object
            if (slot != null) Destroy(slot.gameObject);
        }
        catch (System.Exception ex)
        {
            DLog.EditorAndDev($"[UpgradeCard] Failed to remove slot: {ex.Message}");
        }
        gc?.OnUpgradeApplied(newObj);
        gc?.RefreshShopAreaAfterUpgrade();
        try
        {
            if (gc != null && gc.StockfishAI != null)
            {
                string fen = gc.GenerateCurrentFEN();
                gc.StockfishAI.ApplyVariantForBoard(gc, fenToSync: fen, moveHistory: null);
                DLog.EditorAndDev("[Upgrade] Synced engine variant/position after upgrade.");
            }
            else
            {
                DLog.EditorAndDev("[Upgrade] Skipped engine sync (gc or StockfishAI missing).");
            }
        }
        catch (System.Exception ex)
        {
            DLog.EditorAndDev($"[Upgrade] Engine sync failed after upgrade: {ex.Message}");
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

