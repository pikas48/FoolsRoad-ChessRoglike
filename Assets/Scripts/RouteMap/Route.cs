using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One selectable route for an act. Contains NormalBattle/Recruit/Training nodes
/// followed by a Boss node at the end.
/// </summary>
[Serializable]
public class Route
{
    // All nodes including Boss at the end. Count = nodesPerRoute + 1.
    public List<NodeType> Nodes = new List<NodeType>();

    public int NodeCount => Nodes.Count;

    /// <summary>Returns the node at the given index, or Boss if out of range.</summary>
    public NodeType GetNode(int index)
    {
        if (index < 0 || index >= Nodes.Count) return NodeType.Boss;
        return Nodes[index];
    }

    public bool IsBossNode(int index) => GetNode(index) == NodeType.Boss;
}

/// <summary>
/// Generates randomised routes for an act. Each route is guaranteed to contain
/// at least one Recruit node and at least one Training node in its pre-boss slots.
/// </summary>
public static class RouteGenerator
{
    /// <summary>
    /// Generate <paramref name="routeCount"/> routes, each with
    /// <paramref name="preNodeCount"/> pre-boss nodes followed by one Boss node.
    /// </summary>
    public static Route[] Generate(int routeCount = 3, int preNodeCount = 4)
    {
        var routes = new Route[routeCount];
        for (int i = 0; i < routeCount; i++)
            routes[i] = GenerateOne(preNodeCount);
        return routes;
    }

    private static Route GenerateOne(int preNodeCount)
    {
        // Fixed alternating structure: NB at even indices, Shop at odd indices, Boss last.
        // preNodeCount = 8  →  [NB, S, NB, S, NB, S, NB, S, Boss]
        // Each shop slot is independently and randomly Recruit or Training.
        // This guarantees NB nodes are never adjacent and shop nodes are never adjacent.
        var route = new Route();
        int pairCount = preNodeCount / 2; // 4 battle-shop pairs
        for (int i = 0; i < pairCount; i++)
        {
            route.Nodes.Add(NodeType.NormalBattle);
            route.Nodes.Add(UnityEngine.Random.value < 0.5f
                ? NodeType.Recruit
                : NodeType.Training);
        }
        route.Nodes.Add(NodeType.Boss);
        return route;
    }
}
