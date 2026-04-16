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
        var route = new Route();

        // Build a pool of pre-boss nodes. Guarantee at least 1 Recruit and 1 Training.
        var pool = new List<NodeType>();
        pool.Add(NodeType.Recruit);
        pool.Add(NodeType.Training);

        // Fill remaining slots with NormalBattle.
        for (int i = 2; i < preNodeCount; i++)
            pool.Add(NodeType.NormalBattle);

        // Shuffle.
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        route.Nodes.AddRange(pool);
        route.Nodes.Add(NodeType.Boss);
        return route;
    }
}
