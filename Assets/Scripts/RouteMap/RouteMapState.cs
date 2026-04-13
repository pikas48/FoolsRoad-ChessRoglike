using System;
using System.Collections.Generic;

/// <summary>
/// Serialisable snapshot of the route map for save/load.
/// Stored inside SaveGameData.
/// </summary>
[Serializable]
public class RouteMapState
{
    /// <summary>True when the player must select a route before the next battle.</summary>
    public bool SelectionPending;

    /// <summary>Which of the 3 routes was chosen. -1 = none chosen yet.</summary>
    public int SelectedRouteIndex = -1;

    /// <summary>
    /// Index of the node the player is about to enter (0 = first pre-boss node).
    /// Advances after each shop phase. When it equals preNodeCount the next battle is the Boss.
    /// </summary>
    public int CurrentNodeIndex;

    /// <summary>
    /// Flat serialisation of the generated routes.
    /// Layout: [route0.node0, route0.node1, ..., route1.node0, ...] as ints.
    /// Length = routeCount * nodesPerRoute (excluding Boss which is always last).
    /// </summary>
    public List<int> GeneratedNodeTypes = new List<int>();

    public int RouteCount;
    public int PreNodeCount;

    // ── Helpers ──────────────────────────────────────────────────────────────

    public void StoreRoutes(Route[] routes, int preNodeCount)
    {
        RouteCount  = routes.Length;
        PreNodeCount = preNodeCount;
        GeneratedNodeTypes.Clear();
        foreach (var route in routes)
            for (int i = 0; i < preNodeCount; i++)
                GeneratedNodeTypes.Add((int)route.GetNode(i));
    }

    public Route[] RestoreRoutes()
    {
        if (RouteCount == 0 || PreNodeCount == 0) return null;
        var routes = new Route[RouteCount];
        for (int r = 0; r < RouteCount; r++)
        {
            routes[r] = new Route();
            for (int n = 0; n < PreNodeCount; n++)
            {
                int flatIndex = r * PreNodeCount + n;
                routes[r].Nodes.Add((NodeType)GeneratedNodeTypes[flatIndex]);
            }
            routes[r].Nodes.Add(NodeType.Boss);
        }
        return routes;
    }

    /// <summary>Returns the NodeType for the current node on the selected route.</summary>
    public NodeType CurrentNodeType(Route[] routes)
    {
        if (SelectedRouteIndex < 0 || routes == null) return NodeType.NormalBattle;
        return routes[SelectedRouteIndex].GetNode(CurrentNodeIndex);
    }

    public void Reset()
    {
        SelectionPending   = false;
        SelectedRouteIndex = -1;
        CurrentNodeIndex   = 0;
        GeneratedNodeTypes.Clear();
        RouteCount   = 0;
        PreNodeCount = 0;
    }
}
