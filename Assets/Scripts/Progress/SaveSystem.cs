using System.IO;
using System.Collections.Generic;
using UnityEngine;

public static class SaveSystem
{
    private const string SaveFileName = "savegame.json";

    private static string GetSavePath()
    {
        return Path.Combine(Application.persistentDataPath, SaveFileName);
    }

    public static void SaveGame(GameController gameController)
    {
        if (gameController == null)
        {
            Debug.LogWarning("[Save] No GameController passed to SaveGame.");
            return;
        }
        if (!gameController.IsInShopPhase)
        {
            Debug.Log("[Save] Ignored: can only save in shop after a battle.");
            return;
        }
        var data = new SaveGameData();

        // --- Progress ---
        data.battleCount = ProgressTracker.BattleCount;
        data.coins = ProgressTracker.Coins;
        data.unlockedClassMask = ProgressTracker.UnlockedClassMask;

        // --- Achievements ---
        data.unlockedAchievementIds.Clear();
        var fields = typeof(AchievementIds).GetFields();
        foreach (var f in fields)
        {
            string id = (string)f.GetValue(null);
            if (AchievementManager.IsUnlocked(id))
                data.unlockedAchievementIds.Add(id);
        }

        // --- Board layout ---
        data.whiteBoardLayout = gameController.CaptureCurrentWhiteLayout();

        // --- Shop state (for no-free-reroll) ---
        data.shopState = gameController.CaptureShopStateForSave();

        // --- Write file ---
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetSavePath(), json);

        Debug.Log($"[SAVE] Game saved to {GetSavePath()}");
    }

    public static void LoadGame(GameController gameController)
    {
        if (gameController == null)
        {
            Debug.LogWarning("[Load] No GameController passed to LoadGame.");
            return;
        }
        if (!gameController.IsInShopPhase)
        {
            Debug.Log("[Save] Ignored: can only save in shop after a battle.");
            return;
        }
        string path = GetSavePath();
        if (!File.Exists(path))
        {
            Debug.LogWarning("[LOAD] No save file found at " + path);
            return;
        }

        string json = File.ReadAllText(path);
        var data = JsonUtility.FromJson<SaveGameData>(json);
        if (data == null)
        {
            Debug.LogWarning("[LOAD] Failed to parse save file.");
            return;
        }

        // --- Progress ---
        ProgressTracker.BattleCount = data.battleCount;
        ProgressTracker.Coins = data.coins;
        ProgressTracker.UnlockedClassMask = data.unlockedClassMask;

        // --- Achievements: reset then re-apply ---
        var fields = typeof(AchievementIds).GetFields();
        HashSet<string> keep = new HashSet<string>(data.unlockedAchievementIds);

        foreach (var f in fields)
        {
            string id = (string)f.GetValue(null);
            string key = "achv_" + id;
            if (!keep.Contains(id))
                PlayerPrefs.DeleteKey(key);
        }
        PlayerPrefs.Save();

        foreach (string id in data.unlockedAchievementIds)
            AchievementManager.Unlock(id);

        // --- Board layout ---
        if (data.whiteBoardLayout != null)
        {
            gameController.LoadWhiteLayout(data.whiteBoardLayout, data.battleCount);
        }

        // --- Coins UI / battle count UI ---
        gameController.UpdateCoinUI();
        if (gameController.openingSequenceController != null)
            gameController.openingSequenceController.UpdateBattleCountDisplay();

        // --- Shop state (this is what prevents free rerolls) ---
        gameController.RestoreShopStateFromSave(data.shopState);

        Debug.Log($"[LOAD] Game loaded from {path}");
    }
    // ---------- Helpers ----------
    public static bool HasSave()
    {
        string path = GetSavePath();
        return File.Exists(path);
    }

    // don't have direct access to AchievementManager's internal list,
    // build it by checking all IDs
    private static List<string> GetUnlockedAchievementIds()
    {
        var result = new List<string>();

        string[] allIds = new[]
        {
            AchievementIds.START_WITH_BASICS,
            AchievementIds.COMMANDER_MOMENT,
            AchievementIds.PICK_UP_THE_BLADE,
            AchievementIds.STEALTH_OPTION_BEST_OPTION,
            AchievementIds.DOG_PERSON,
            AchievementIds.IS_THIS_A_BUG,
            AchievementIds.NO_MAN_LEFT_BEHIND,
            AchievementIds.KNIGHT_ARMY,
            AchievementIds.THEY_KNOW_WHAT_TO_DO,
            AchievementIds.TOOK_THE_BLADE,
            AchievementIds.POWER_OF_MANY,
            AchievementIds.STEALTH_YOUR_WAY_TO_VICTORY,
            AchievementIds.CLOWNING_TIME,
            AchievementIds.THE_END,
            AchievementIds.BUSHMASTER,
            AchievementIds.RELEASE_THE_HOUNDS,
            AchievementIds.VET_CLINIC
        };

        foreach (string id in allIds)
        {
            if (AchievementManager.IsUnlocked(id))
                result.Add(id);
        }

        return result;
    }
}
