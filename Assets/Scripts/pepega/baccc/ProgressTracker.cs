using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public static class ProgressTracker
{
    private const string UnlockedMaskKey = "UnlockedClassMask";
    private const int DefaultUnlockedMask = (1 << 2); // only class index 2
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    private static void EnsureUnlockDefaults()
    {
        if (!PlayerPrefs.HasKey(UnlockedMaskKey))
        {
            PlayerPrefs.SetInt(UnlockedMaskKey, DefaultUnlockedMask);
            PlayerPrefs.Save();
        }
    }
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
    
    // Persistent bitmask of unlocked start classes (bit i -> class i)
    public static int UnlockedClassMask
    {
        get => PlayerPrefs.GetInt(UnlockedMaskKey, DefaultUnlockedMask);
        set { PlayerPrefs.SetInt(UnlockedMaskKey, value); PlayerPrefs.Save(); }
    }


    public static bool IsClassUnlocked(int index)
    {
        if (index < 0 || index >= 31) return false;
        return (UnlockedClassMask & (1 << index)) != 0;
    }

    public static void UnlockClass(int index)
    {
        if (index < 0 || index >= 31) return;
        UnlockedClassMask = UnlockedClassMask | (1 << index);
        PlayerPrefs.Save();
        Debug.Log($"[Unlocks] Class {index} unlocked. Mask={UnlockedClassMask}");
    }

    // (optional helper if you ever need to wipe)
    public static void ResetUnlocksToDefault()
    {
        UnlockedClassMask = DefaultUnlockedMask;
        PlayerPrefs.Save();
    }
}


