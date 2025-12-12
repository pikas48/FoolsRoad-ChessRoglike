using System.IO;
using UnityEngine;

public static class WhiteLayoutStorage
{
    private const string FolderName = "layouts";

    private static string GetFolderPath()
    {
        return Path.Combine(Application.persistentDataPath, FolderName);
    }

    private static string GetFilePath(int battleNumber)
    {
        return Path.Combine(GetFolderPath(), $"white_layout_{battleNumber}.json");
    }

    public static void SaveLayout(int battleNumber, BoardLayout layout)
    {
        // Make sure folder exists
        string folder = GetFolderPath();
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        string json = JsonUtility.ToJson(layout, true);
        File.WriteAllText(GetFilePath(battleNumber), json);

#if UNITY_EDITOR
        Debug.Log($"[SAVE] White layout {battleNumber} saved to {GetFilePath(battleNumber)}");
#endif
    }

    public static bool TryLoadLayout(int battleNumber, out BoardLayout layout)
    {
        string path = GetFilePath(battleNumber);

        if (!File.Exists(path))
        {
            layout = null;
#if UNITY_EDITOR
            Debug.LogWarning($"[LOAD] White layout file missing for battle {battleNumber}: {path}");
#endif
            return false;
        }

        string json = File.ReadAllText(path);
        layout = JsonUtility.FromJson<BoardLayout>(json);
        return layout != null;
        
    }
}
