using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ShopPieceEntry
{
    public GameObject prefab;
    public int defaultWeight = 10;
    [Min(0)]
    public int minBattleToAppear = 0;
    public enum RequiredKingType
    {
        Any,
        RegularKing,
        SurvKing,
        CommandKing,
        WarKing,
        SorcKing,
        NecroKing,
        ArtiKing,
        GodKing,
        DuduKing,
        BmKing,
        JesterKing
    }
    public RequiredKingType requiredKing = RequiredKingType.Any;
    [Tooltip("If set (non-empty), this overrides 'requiredKing' and allows multiple kings.")]
    public List<RequiredKingType> allowedKings = new List<RequiredKingType>();
    [System.Serializable]
    public class KingWeightOverride
    {
        public RequiredKingType kingType;
        public int weight;
    }
    public List<KingWeightOverride> perKingWeights;
    public int GetWeightForKing(RequiredKingType king)
    {
        foreach (var overrideEntry in perKingWeights)
        {
            if (overrideEntry.kingType == king)
                return overrideEntry.weight;
        }
        return defaultWeight;
    }
     public bool MatchesKing(RequiredKingType king)
    {
        if (king == RequiredKingType.JesterKing)
        return true;
        // If user filled the multi-select list, use that
        if (allowedKings != null && allowedKings.Count > 0)
        {
            // Treat Any as universal pass if someone adds it
            if (allowedKings.Contains(RequiredKingType.Any)) return true;
            return allowedKings.Contains(king);
        }

        // Otherwise fall back to legacy single field
        return requiredKing == RequiredKingType.Any || requiredKing == king;
    }
}
