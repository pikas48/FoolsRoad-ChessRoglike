using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class UpgradeDefinition
{
    [Tooltip("Clean name of the piece on the board (must match prefab name saved/loaded)")]
    public string baseName;                    // e.g., "White Pawn", "White Bishop", "White King"
    public GameObject upgradedPrefab;          // prefab to spawn as the upgrade
    public int cost = 0;                       // 0 for free (e.g., forced king upgrade)
    [Tooltip("Optional tooltip key to fetch details from GameController.TooltipInfoList")]
    public string tooltipKey;                  // if empty, falls back to upgradedPrefab.name
    [Min(1)] public int weight = 1;    // << add this (default 1)

     [Header("Coin Reward (optional)")]
    public int coinRewardOnApply = 0;            // e.g., 10
    public bool rewardEvenWhenChangingType = false;
}