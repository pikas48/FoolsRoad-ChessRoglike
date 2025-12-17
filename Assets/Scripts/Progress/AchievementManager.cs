using UnityEngine;
using System;

public static class AchievementManager
{
    private static AchievementSaveData _data;
    public static event Action<string> OnAchievementUnlocked;

    private static AchievementSaveData Data
    {
        get
        {
            if (_data == null)
                Load();
            return _data;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    private static void Init()
    {
        Load();
    }

    private static void Load()
    {
        if (AchievementStorage.SaveExists())
        {
            _data = AchievementStorage.Load();
        }
        else
        {
            _data = new AchievementSaveData();
            AchievementStorage.Save(_data);
        }
    }

    private static void Save()
    {
        if (_data == null)
            _data = new AchievementSaveData();

        AchievementStorage.Save(_data);
    }

    // Reset all achievements (lock everything)
    public static void ResetAll()
    {
        Data.Reset();
        Save();
        Debug.Log("[ACHV] All achievements reset");
    }

    public static bool IsUnlocked(string id)
    {
        return Data.IsUnlocked(id);
    }

    public static void Unlock(string id)
    {
        if (IsUnlocked(id)) return;

        Data.Unlock(id);
        Save();
        Debug.Log($"[ACHV] Unlocked: {id}");
        OnAchievementUnlocked?.Invoke(id);
    }
}

public static class AchievementIds
{
    public const string START_WITH_BASICS = "START_WITH_BASICS";
    public const string COMMANDER_MOMENT = "COMMANDER_MOMENT";
     public const string PICK_UP_THE_BLADE     = "PICK_UP_THE_BLADE";
    public const string STEALTH_OPTION_BEST_OPTION = "STEALTH_OPTION_BEST_OPTION";
    public const string DOG_PERSON = "DOG_PERSON";
    public const string IS_THIS_A_BUG = "IS_THIS_A_BUG";
    public const string NO_MAN_LEFT_BEHIND    = "NO_MAN_LEFT_BEHIND";
    public const string KNIGHT_ARMY = "KNIGHT_ARMY";
    public const string THEY_KNOW_WHAT_TO_DO  = "THEY_KNOW_WHAT_TO_DO";
    public const string TOOK_THE_BLADE = "TOOK_THE_BLADE";
    public const string POWER_OF_MANY = "POWER_OF_MANY";
    public const string STEALTH_YOUR_WAY_TO_VICTORY = "STEALTH_YOUR_WAY_TO_VICTORY";
    public const string CLOWNING_TIME = "CLOWNING_TIME";
    public const string THE_END = "THE_END";
    public const string BUSHMASTER = "BUSHMASTER";
    public const string RELEASE_THE_HOUNDS = "RELEASE_THE_HOUNDS";
    public const string VET_CLINIC = "VET_CLINIC";
}

