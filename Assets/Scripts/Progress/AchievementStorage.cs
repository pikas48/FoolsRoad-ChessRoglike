using System.IO;
using UnityEngine;

public static class AchievementStorage
{
    private const string FileName = "achievements.json";

    private static string GetPath()
    {
        return Path.Combine(Application.persistentDataPath, FileName);
    }

    public static void Save(AchievementSaveData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetPath(), json);
#if UNITY_EDITOR
        DLog.EditorAndDev("[ACHV] Saved achievements to: " + GetPath());
#endif
    }

    public static AchievementSaveData Load()
    {
        string path = GetPath();

        if (!File.Exists(path))
        {
#if UNITY_EDITOR
            DLog.EditorAndDev("[ACHV] No achievements file, creating new.");
#endif
            var data = new AchievementSaveData();
            Save(data);
            return data;
        }

        string json = File.ReadAllText(path);
        var loaded = JsonUtility.FromJson<AchievementSaveData>(json);
        if (loaded == null)
            loaded = new AchievementSaveData();

        return loaded;
    }

    public static bool SaveExists()
    {
        return File.Exists(GetPath());
    }
}
