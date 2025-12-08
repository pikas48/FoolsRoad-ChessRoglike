using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class ProgressTracker
{
    private const string UnlockedMaskKey = "UnlockedClassMask"; // legacy key
    private const int DefaultUnlockedMask = (1 << 2); // only class index 2
    public const int JesterIndex = 5;
    public const int JesterUnlockBattle = 20;

    // in-memory data
    private static ProgressData _data;

    private static ProgressData Data
    {
        get
        {
            if (_data == null)
            {
                LoadProgress();
            }
            return _data;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    private static void InitProgress()
    {
        LoadProgress();
        CheckAndApplyProgressUnlocks();
    }

    private static void LoadProgress()
    {
        // If JSON file exists
        if (ProgressStorage.SaveExists())
        {
            _data = ProgressStorage.Load();
        }
        else
        {            
            // fresh player, just defaults
            _data = new ProgressData();
            ProgressStorage.Save(_data);            
        }
    }

    private static void SaveProgress()
    {
        if (_data == null)
            _data = new ProgressData();

        ProgressStorage.Save(_data);
    }

    // ---- Public API ----

    public static int BattleCount
    {
        get => Data.battleCount;
        set
        {
            Data.battleCount = value;
            SaveProgress();
        }
    }

    public static void IncrementBattle()
    {
        Data.battleCount++;
        CheckAndApplyProgressUnlocks();
        SaveProgress();
    }

    public static void ResetBattleCount()
    {
        Data.battleCount = 0;
        SaveProgress();
    }

    public static int Coins
    {
        get => Data.coins;
        set
        {
            Data.coins = value;
            SaveProgress();
        }
    }

    public static int UnlockedClassMask
    {
        get => Data.unlockedClassMask;
        set
        {
            Data.unlockedClassMask = value;
            SaveProgress();
        }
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
        SaveProgress();
        Debug.Log($"[Unlocks] Class {index} unlocked. Mask={UnlockedClassMask}");
    }

    public static void ResetUnlocksToDefault()
    {
        UnlockedClassMask = DefaultUnlockedMask;
        SaveProgress();
    }

    public static void CheckAndApplyProgressUnlocks()
    {
        if (BattleCount >= JesterUnlockBattle && !IsClassUnlocked(JesterIndex))
            UnlockClass(JesterIndex);
    }
}
