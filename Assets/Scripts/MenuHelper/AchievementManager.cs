using UnityEngine;

public static class AchievementManager
{
    public static void ResetAll()
    {
        // Iterate all achievement IDs and delete their saved keys
        var fields = typeof(AchievementIds).GetFields();
        foreach (var f in fields)
        {
            string id = (string)f.GetValue(null);
            string key = "achv_" + id;
            PlayerPrefs.DeleteKey(key);
        }
        PlayerPrefs.Save();
        Debug.Log("[ACHV] All achievements reset");
    }
    private static string Key(string id) => "achv_" + id;

    public static bool IsUnlocked(string id) => PlayerPrefs.GetInt(Key(id), 0) == 1;

    public static void Unlock(string id)
    {
        if (IsUnlocked(id)) return;
        PlayerPrefs.SetInt(Key(id), 1);
        PlayerPrefs.Save();
        Debug.Log($"[ACHV] Unlocked: {id}");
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

