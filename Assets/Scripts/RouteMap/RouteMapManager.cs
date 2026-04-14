using UnityEngine;

/// <summary>
/// Runtime singleton for the current act's route data.
/// Mirrors the pattern of ProgressTracker — holds in-memory state and
/// delegates serialisation to RouteMapState (stored inside SaveGameData).
/// </summary>
public static class RouteMapManager
{
    // ── Constants ────────────────────────────────────────────────────────────

    public const int RouteCount   = 3;
    public const int PreNodeCount = 8; // 4×(NB+Shop) before the Boss

    // ── Runtime state ────────────────────────────────────────────────────────

    /// <summary>The 3 routes generated for the current act. Null until generated.</summary>
    private static Route[] _routes;

    private static RouteMapState _state = new RouteMapState();

    // ── Public read-only accessors ───────────────────────────────────────────

    /// <summary>True when the player must choose a route before the next battle.</summary>
    public static bool SelectionPending => _state.SelectionPending;

    /// <summary>Which route index the player chose. -1 = not yet chosen.</summary>
    public static int SelectedRouteIndex => _state.SelectedRouteIndex;

    /// <summary>Which node index we are about to enter (0 = first pre-boss node).</summary>
    public static int CurrentNodeIndex => _state.CurrentNodeIndex;

    /// <summary>The 3 generated routes for the current act.</summary>
    public static Route[] CurrentRoutes => _routes;

    /// <summary>
    /// NodeType the current node resolves to on the chosen route.
    /// Returns NormalBattle if no route is selected yet.
    /// </summary>
    public static NodeType CurrentNodeType => _state.CurrentNodeType(_routes);

    // ── Act lifecycle ────────────────────────────────────────────────────────

    /// <summary>
    /// Call at the start of each new act (after a boss is beaten and
    /// BattleCount advances to the first battle of the next act).
    /// Generates 3 fresh routes and sets SelectionPending = true.
    /// </summary>
    public static void BeginNewAct()
    {
        _routes = RouteGenerator.Generate(RouteCount, PreNodeCount);
        _state.StoreRoutes(_routes, PreNodeCount);
        _state.SelectedRouteIndex = -1;
        _state.CurrentNodeIndex   = 0;
        _state.SelectionPending   = true;
        DLog.EditorAndDev("[RouteMap] New act — 3 routes generated, awaiting selection.");
    }

    /// <summary>Record the player's route choice (0-2). Clears SelectionPending.</summary>
    public static void SelectRoute(int routeIndex)
    {
        if (routeIndex < 0 || routeIndex >= RouteCount)
        {
            DLog.EditorAndDev($"[RouteMap] Invalid route index {routeIndex}.");
            return;
        }
        _state.SelectedRouteIndex = routeIndex;
        _state.SelectionPending   = false;
        DLog.EditorAndDev($"[RouteMap] Route {routeIndex} selected. " +
                           $"First node: {CurrentNodeType}");
    }

    /// <summary>
    /// Advance to the next node after the shop phase is complete.
    /// Call from OnNextBattleClicked (after the player leaves the shop).
    /// </summary>
    public static void AdvanceNode()
    {
        _state.CurrentNodeIndex++;
        DLog.EditorAndDev($"[RouteMap] Node advanced → {_state.CurrentNodeIndex} " +
                           $"({CurrentNodeType})");
    }

    /// <summary>True when the next battle is the Boss (CurrentNodeIndex reached PreNodeCount).</summary>
    public static bool IsAtBoss => _state.CurrentNodeIndex >= PreNodeCount;

    // ── Save / Load ──────────────────────────────────────────────────────────

    /// <summary>Returns a serialisable snapshot for SaveGameData.</summary>
    public static RouteMapState Capture()
    {
        // Ensure flat node list is up to date before capturing.
        if (_routes != null)
            _state.StoreRoutes(_routes, PreNodeCount);
        return _state;
    }

    /// <summary>Restores runtime state from a loaded SaveGameData.</summary>
    public static void Restore(RouteMapState saved)
    {
        if (saved == null)
        {
            _state = new RouteMapState();
            _routes = null;
            return;
        }
        _state  = saved;
        _routes = saved.RestoreRoutes();
        DLog.EditorAndDev($"[RouteMap] Restored — route {_state.SelectedRouteIndex}, " +
                           $"node {_state.CurrentNodeIndex}, pending={_state.SelectionPending}");
    }

    /// <summary>Hard reset — call when starting a fresh run.</summary>
    public static void ResetForNewRun()
    {
        _state  = new RouteMapState();
        _routes = null;
        DLog.EditorAndDev("[RouteMap] Reset for new run.");
    }
}
