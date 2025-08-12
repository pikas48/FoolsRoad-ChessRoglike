using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public static class ProgressTracker
{
    public static int BattleCount
    {
        get => PlayerPrefs.GetInt("BattleCount", 0);
        set => PlayerPrefs.SetInt("BattleCount", value);
    }

    public static void IncrementBattle()
    {
        BattleCount++;
    }

    public static void ResetBattleCount()
    {
        PlayerPrefs.SetInt("BattleCount", 0);
    }

    public static int Coins = 0;

}
