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
            DLog.EditorAndDev("[Save] No GameController passed to SaveGame.");
            return;
        }
        if (!gameController.IsInShopPhase)
        {
            DLog.EditorAndDev("[Save] Ignored: can only save in shop after a battle.");
            return;
        }
        var data = new SaveGameData();

        // --- Progress ---
        data.battleCount = ProgressTracker.BattleCount;
        data.coins = ProgressTracker.Coins;
        data.unlockedClassMask = ProgressTracker.UnlockedClassMask;

        // --- Board layout ---
        data.whiteBoardLayout = gameController.CaptureCurrentWhiteLayout();

        // --- Shop state (for no-free-reroll) ---
        data.shopState = gameController.CaptureShopStateForSave();

        // --- Route map ---
        data.routeMapState = RouteMapManager.Capture();

        // --- Write file ---
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetSavePath(), json);
        DLog.EditorAndDev($"[SAVE] Game saved to {GetSavePath()}");
    }
    public static void LoadGame(GameController gameController)
    {
        if (gameController == null)
        {
            DLog.EditorAndDev("[Load] No GameController passed to LoadGame.");
            return;
        }
        string path = GetSavePath();
        if (!File.Exists(path))
        {
            DLog.EditorAndDev("[LOAD] No save file found at " + path);
            return;
        }

        string json = File.ReadAllText(path);
        var data = JsonUtility.FromJson<SaveGameData>(json);
        if (data == null)
        {
            DLog.EditorAndDev("[LOAD] Failed to parse save file.");
            return;
        }
        // --- Progress ---
        ProgressTracker.BattleCount = data.battleCount;
        ProgressTracker.Coins = data.coins;
        ProgressTracker.UnlockedClassMask = data.unlockedClassMask;
        // --- Board layout ---
        if (data.whiteBoardLayout != null)
        {
            gameController.LoadWhiteLayout(data.whiteBoardLayout, data.battleCount);
        }
        // --- Coins UI / battle count UI ---
        gameController.UpdateCoinUI();
        if (gameController.openingSequenceController != null)
            gameController.openingSequenceController.UpdateBattleCountDisplay();
        // --- Shop state ---
        gameController.RestoreShopStateFromSave(data.shopState);
        // --- Route map ---
        RouteMapManager.Restore(data.routeMapState);
        DLog.EditorAndDev($"[LOAD] Game loaded from {path}");
    }
    public static bool HasSave()
    {
        string path = GetSavePath();
        return File.Exists(path);
    }
}