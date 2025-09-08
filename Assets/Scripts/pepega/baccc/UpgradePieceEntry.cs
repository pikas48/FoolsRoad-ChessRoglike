using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class UpgradePieceEntry
{
    [Tooltip("Which board piece this upgrades from (clean name, e.g. \"White Pawn\" or \"White King\")")]
    public string baseName;
    [Tooltip("Prefab to spawn as the upgraded piece")]
    public GameObject upgradedPrefab;
    [Tooltip("Spoils cost for this upgrade (0 for free)")]
    public int cost = 0;
    public int rewardCoins = 0;
    [Tooltip("Default weight when no per-king override applies")]
    public int defaultWeight = 10;
    [Tooltip("Optional: require a specific king to allow this entry (Any = no restriction)")]
    public ShopPieceEntry.RequiredKingType requiredKing = ShopPieceEntry.RequiredKingType.Any;
    [System.Serializable]
    public class KingWeightOverride
    {
        public ShopPieceEntry.RequiredKingType kingType;
        public int weight = 10;
    }
    [Tooltip("Optional per-king weight overrides")]
    public List<KingWeightOverride> perKingWeights = new List<KingWeightOverride>();
    public int GetWeightForKing(ShopPieceEntry.RequiredKingType king)
    {
        foreach (var o in perKingWeights)
            if (o.kingType == king) return o.weight;
        return defaultWeight;
    }
}
