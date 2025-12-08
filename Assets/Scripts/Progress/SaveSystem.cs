using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class SaveSystem
{
    private const string FileName = "savegame.json";

    private static string GetSavePath()
    {
        return Path.Combine(Application.persistentDataPath, FileName);
    }

    // ---------- PUBLIC API ----------

    public static void SaveGame(GameController gameController)
    {
        if (gameController == null)
        {
            Debug.LogError("[SAVE] GameController is null.");
            return;
        }

        // Only allow saving in shop phase
        if (!gameController.IsInShopPhase)
        {
            Debug.LogWarning("[SAVE] Ignored: not in shop phase.");
            return;
        }

        // Optional: also refresh the per-battle layout file
        gameController.SaveCurrentWhiteLayout(ProgressTracker.BattleCount);

        SaveGameData data = new SaveGameData();

        // ---- Progress (from ProgressTracker) ----
        data.battleCount = ProgressTracker.BattleCount;
        data.coins = ProgressTracker.Coins;
        data.unlockedClassMask = ProgressTracker.UnlockedClassMask;

        // ---- Achievements (from AchievementManager) ----
        data.unlockedAchievementIds = GetUnlockedAchievementIds();

        // ---- Board layout (ask GameController) ----
        data.whiteBoardLayout = gameController.CaptureCurrentWhiteLayout();

        // ---- Write to file ----
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetSavePath(), json);

#if UNITY_EDITOR
        Debug.Log("[SAVE] Game saved to: " + GetSavePath());
#endif
    }

    public static void LoadGame(GameController gameController)
    {
        if (gameController == null)
        {
            Debug.LogError("[LOAD] GameController is null.");
            return;
        }

        // Only allow loading in shop phase
        if (!gameController.IsInShopPhase)
        {
            Debug.LogWarning("[LOAD] Ignored: not in shop phase.");
            return;
        }

        string path = GetSavePath();
        if (!File.Exists(path))
        {
            Debug.LogWarning("[LOAD] No save file found at: " + path);
            return;
        }

        string json = File.ReadAllText(path);
        SaveGameData data = JsonUtility.FromJson<SaveGameData>(json);

        if (data == null)
        {
            Debug.LogError("[LOAD] Failed to deserialize save file.");
            return;
        }

        // ---- Restore Progress ----
        ProgressTracker.BattleCount = data.battleCount;
        ProgressTracker.Coins = data.coins;
        ProgressTracker.UnlockedClassMask = data.unlockedClassMask;

        // ---- Restore Achievements ----
        AchievementManager.ResetAll();
        if (data.unlockedAchievementIds != null)
        {
            foreach (string id in data.unlockedAchievementIds)
            {
                AchievementManager.Unlock(id);
            }
        }

        // ---- Restore Board ----
        if (data.whiteBoardLayout != null)
        {
            gameController.LoadWhiteLayout(data.whiteBoardLayout, data.battleCount);
        }

        // Refresh coin UI so the player sees the restored amount
        gameController.UpdateCoinUI();

#if UNITY_EDITOR
        Debug.Log("[LOAD] Game loaded from: " + path);
#endif
    }

    // ---------- Helpers ----------

    // We don't have direct access to AchievementManager's internal list,
    // so we build it by checking all IDs we know.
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
