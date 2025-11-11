using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class UpgradeDefinition
{
    public string baseName;
    public GameObject upgradedPrefab;
    public int cost = 0;
    public int rewardCoins = 0;
    public string tooltipKey;
    [Min(1)] public int weight = 1;
}