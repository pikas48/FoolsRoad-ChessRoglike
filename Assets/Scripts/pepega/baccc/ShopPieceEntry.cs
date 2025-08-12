using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ShopPieceEntry
{
    public GameObject prefab;
    public int defaultWeight = 10;
    public RequiredKingType requiredKing = RequiredKingType.Any;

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
        BmKing
    }
}
